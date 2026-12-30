using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — le royaume (phase 4, 2026-12-28 ; design des segments, §6 bis).
    ///
    /// Autour de la pierre, chaque peuple accueilli porte une part égale du royaume et reçoit une tâche :
    /// capter le mana, bâtir l'ouvrage en chantier, veiller, ou purifier (verser droit dans la réserve). Chaque
    /// ouvrage bâti demande qu'on veille sur lui ; sans assez de veilleurs, tout le monde travaille moins bien.
    /// La réserve, une fois pleine, franchit un palier. Au huitième, c'est l'eau pure.
    ///
    /// Tâches, réserve, chantier et ouvrages passent les vies. Dans une vie où la pierre n'est pas encore
    /// rejointe, tous captent comme avant : une tâche ne peut donc jamais arrêter la descente.
    /// </summary>
    public static class Royaume
    {
        public static EtatRoyaume Lire(EtatJeu etat) => Acquis(etat).Royaume ?? EtatRoyaume.VIDE;
        static EtatJeu Poser(EtatJeu etat, EtatRoyaume royaume) => Avec(etat, Acquis(etat) with { Royaume = royaume });

        /// Les peuples travaillent : la phase est ouverte et la pierre est rejointe dans cette vie.
        public static bool AuTravail(EtatJeu etat) => Active(etat) && Pierre.Atteinte(etat);

        public static bool Acheve(EtatJeu etat) => etat.Permanent.Offrandes >= Constantes.PALIERS_DU_ROYAUME;

        /* ─── Les peuples et leurs tâches ────────────────────────────────────── */

        /// Un peuple de la mare vit au royaume dès qu'une de ses tribus est accueillie dans cette vie.
        static IReadOnlyList<string> PeuplesDeLaMare(EtatJeu etat) => Assises.Toutes.Where(a => Especes.DeLAssise(a.Id)
            .Any(e => etat.Cycle.Especes.TryGetValue(e.Id, out var v) && v.Debloquee && v.Niveau > 0)).Select(a => a.Id).ToList();

        /// Les identifiants des peuples : les lieux de la mare, puis l'eau basse si son représentant est accueilli.
        public static IReadOnlyList<string> Peuples(EtatJeu etat) =>
            PeuplesDeLaMare(etat).Concat(Eaux.Toutes.Where(e => Eaux.Accueillie(etat, e))).ToList();

        public static Tache TacheDe(EtatJeu etat, string lieu) => Lire(etat).Taches.TryGetValue(lieu, out var t) ? t : Tache.Capter;

        /// Ce qu'il fait vraiment : sans chantier, ou une fois l'eau pure, il capte en attendant.
        public static Tache TacheTenue(EtatJeu etat, string lieu)
        {
            var tache = TacheDe(etat, lieu);
            return tache == Tache.Batir && Chantier(etat) == null || tache == Tache.Purifier && Acheve(etat) ? Tache.Capter : tache;
        }

        /// Confier une tâche. Se change quand on veut, sans rien coûter ni rien perdre.
        public static EtatJeu Confier(EtatJeu etat, string lieu, Tache tache)
        {
            if (!Phases.Ouverte(etat, PhaseDeJeu.Fonder) || !RegistreDesOuvrages.PEUPLES.Contains(lieu) || Eaux.Toutes.Contains(lieu) && !Eaux.Accueillie(etat, lieu) || !Enum.IsDefined(typeof(Tache), tache) || TacheDe(etat, lieu) == tache) return etat;
            var royaume = Lire(etat);
            return Poser(etat, royaume with { Taches = Pose(royaume.Taches, lieu, tache) });
        }

        /* ─── Les ouvrages ───────────────────────────────────────────────────── */

        static double Effet(EtatJeu etat, EffetDOuvrage effet) =>
            RegistreDesOuvrages.Tous.Where(o => o.Effet == effet && Lire(etat).Ouvrages.Contains(o.Id)).Aggregate(1.0, (p, o) => p * o.Facteur);

        /// L'ouvrage que les bâtisseurs élèvent : le premier qui manque, si son palier est franchi. Null sinon.
        public static Ouvrage Chantier(EtatJeu etat)
        {
            var rang = Lire(etat).Ouvrages.Count;
            return rang < RegistreDesOuvrages.Tous.Count && rang <= etat.Permanent.Offrandes ? RegistreDesOuvrages.Tous[rang] : null;
        }

        /// Ce que l'ouvrage demande : une part du palier qui l'a ouvert.
        public static Decimal PrixDeLOuvrage(EtatJeu etat, Ouvrage ouvrage) =>
            PrixDuPalier(etat, RegistreDesOuvrages.Tous.ToList().IndexOf(ouvrage)).Mul(Constantes.PART_DU_PALIER_POUR_UN_OUVRAGE)
                .Fois(1 - CorailNourri.Somme(etat, EffetDeCorail.OuvragesMoinsChers));

        /* ─── Les paliers ────────────────────────────────────────────────────── */

        /// <summary>
        /// L'échelle des prix : ce que la mare produisait en arrivant à la pierre la première fois, sans compter ce
        /// qui passe (un voyage, une fouille, le réveil). Un prix fixe donnait une phase d'une heure ou de cinquante,
        /// selon la vie qui menait au fond (2026-12-29).
        /// </summary>
        static Decimal Mesure(EtatJeu etat)
        {
            if (Lire(etat).Mesure is Decimal mesure) return mesure;
            var calme = etat with { Cycle = etat.Cycle with { Expedition = null, Boucle = BoucleDeVie.VIDE } };
            return Economie.ProductionTotaleParSeconde(calme).Div(Representants.ForceDuReveil(etat) * ForceDesSeuils(etat));
        }

        /// La pierre prend la mesure de la mare, une fois pour toutes.
        public static EtatJeu Mesurer(EtatJeu etat) =>
            !AuTravail(etat) || Lire(etat).Mesure != null ? etat : Poser(etat, Lire(etat) with { Mesure = Mesure(etat) });

        static Decimal PrixDuPalier(EtatJeu etat, int franchis) =>
            Mesure(etat).Mul(Constantes.PREMIER_PALIER_DU_ROYAUME_SECONDES).Mul(Decimal.Pow(Constantes.PROGRESSION_DU_ROYAUME, franchis));

        /// Ce que demande le palier en cours.
        public static Decimal PrixDuPalier(EtatJeu etat) => PrixDuPalier(etat, Math.Min(etat.Permanent.Offrandes, Constantes.PALIERS_DU_ROYAUME - 1));

        public static Decimal ResteADedier(EtatJeu etat) => Decimal.Max(Decimal.Zero, PrixDuPalier(etat).Sub(Lire(etat).Reserve));

        /// Le mana qui manque jusqu'à l'eau pure : le palier en cours et tous les suivants.
        public static Decimal ResteEnTout(EtatJeu etat)
        {
            if (Acheve(etat)) return Decimal.Zero;
            var reste = ResteADedier(etat);
            for (var i = etat.Permanent.Offrandes + 1; i < Constantes.PALIERS_DU_ROYAUME; i++) reste = reste.Add(PrixDuPalier(etat, i));
            return reste;
        }

        /// Dédier son mana à la réserve : jamais plus que ce que le palier demande encore.
        public static EtatJeu Dedier(EtatJeu etat)
        {
            if (!AuTravail(etat) || Acheve(etat) || !etat.Cycle.ManaCourant.Gt(0)) return etat;
            etat = Mesurer(etat);
            var reste = ResteADedier(etat);
            var suffit = etat.Cycle.ManaCourant.Gte(reste);
            var don = suffit ? reste : etat.Cycle.ManaCourant;
            var royaume = Lire(etat);
            var donne = Poser(etat with { Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(don) } },
                royaume with { Reserve = royaume.Reserve.Add(don) });
            return suffit ? Franchir(donne) : donne;
        }

        static EtatJeu Franchir(EtatJeu etat)
        {
            etat = Poser(etat, Lire(etat) with { Reserve = Decimal.Zero });
            return etat with { Permanent = etat.Permanent with { Offrandes = etat.Permanent.Offrandes + 1 } };
        }

        /* ─── Ce que le travail rend ─────────────────────────────────────────── */

        /// La force d'un peuple à la tâche qu'il tient.
        static double Force(EtatJeu etat, string lieu) => RegistreDesOuvrages.DonDuPeuple(lieu) != TacheTenue(etat, lieu) ? 1
            : Lire(etat).Ouvrages.Any(id => RegistreDesOuvrages.ParId(id).Effet == EffetDOuvrage.Dons) ? Constantes.FORCE_D_UN_DON_CULTIVE : Constantes.FORCE_D_UN_DON;

        static double ForceA(EtatJeu etat, Tache tache) => Peuples(etat).Where(a => TacheTenue(etat, a) == tache).Sum(a => Force(etat, a)) * CorailNourri.ForceDeLaTache(etat, tache);

        /// Sur combien d'ouvrages les veilleurs veillent.
        public static double OuvragesVeilles(EtatJeu etat) => ForceA(etat, Tache.Veiller) * Constantes.OUVRAGES_PAR_VEILLEUR * Effet(etat, EffetDOuvrage.Veiller);

        /// Ce que rend le travail de tous : 1 quand chaque ouvrage est veillé, moins sinon. Jamais zéro.
        public static double Entente(EtatJeu etat) =>
            1 / (1 + Constantes.PEINE_PAR_OUVRAGE_SANS_VEILLEUR * Math.Max(0, Lire(etat).Ouvrages.Count - OuvragesVeilles(etat)));

        /// La part de la production de toute la mare qui va à cette tâche. Tout au mana hors du royaume.
        public static double Part(EtatJeu etat, Tache tache)
        {
            if (!AuTravail(etat)) return tache == Tache.Capter ? 1 : 0;
            // L'eau basse vient en plus : elle ajoute ses bras, elle ne prend la part de personne.
            var peuples = PeuplesDeLaMare(etat).Count;
            if (peuples == 0) return tache == Tache.Capter ? 1 : 0;
            var effet = tache == Tache.Capter ? Effet(etat, EffetDOuvrage.Capter)
                : tache == Tache.Batir ? Effet(etat, EffetDOuvrage.Batir)
                : tache == Tache.Purifier ? Effet(etat, EffetDOuvrage.Purifier) * Constantes.FORCE_DE_LA_PURIFICATION : 0;
            return ForceA(etat, tache) / peuples * effet * Entente(etat);
        }

        /// Le mana qui arrive vraiment, par seconde : ce que montre l'écran.
        public static Decimal ManaParSeconde(EtatJeu etat) => ManaParSeconde(etat, Economie.ProductionTotaleParSeconde(etat));

        /// Le même, pour une production déjà calculée.
        public static Decimal ManaParSeconde(EtatJeu etat, Decimal production)
        {
            if (AuTravail(etat)) production = production.Mul(Part(etat, Tache.Capter));
            var gardee = Representants.PartGardee(etat);
            return gardee == 1 ? production : production.Mul(gardee);
        }

        /// Ce que les seuils franchis font à toute la mare, autour de la pierre.
        public static double ForceDesSeuils(EtatJeu etat) =>
            AuTravail(etat) ? Math.Pow(Constantes.FORCE_D_UN_SEUIL, Math.Min(etat.Permanent.Offrandes, Constantes.PALIERS_DU_ROYAUME)) : 1;

        /// Ce que ses niveaux donnent en plus à une tribu, autour de la pierre.
        public static double ForceDuNiveau(EtatJeu etat, int niveau) => !AuTravail(etat) || niveau <= Constantes.NIVEAU_DU_ROYAUME ? 1
            : Math.Pow(1 + Constantes.FORCE_PAR_NIVEAU_AU_ROYAUME, niveau - Constantes.NIVEAU_DU_ROYAUME);

        /* ─── Le temps ───────────────────────────────────────────────────────── */

        static double Attente(Decimal reste, Decimal debit) =>
            !reste.Gt(0) ? 0 : debit.Gt(0) ? Math.Max(0, reste.Div(debit).ToNumber()) : double.PositiveInfinity;

        static Decimal Debit(EtatJeu etat, Tache tache) => Economie.ProductionTotaleParSeconde(etat).Mul(Part(etat, tache));

        /// Les secondes avant que l'ouvrage soit debout ; infini sans bâtisseur ou sans chantier.
        public static double SecondesDuChantier(EtatJeu etat) => !AuTravail(etat) || Chantier(etat) is not Ouvrage o ? double.PositiveInfinity
            : Attente(PrixDeLOuvrage(etat, o).Sub(Lire(etat).Avancee), Debit(etat, Tache.Batir));

        /// Les secondes avant que les purificateurs seuls franchissent le palier.
        public static double SecondesDuPalier(EtatJeu etat) => !AuTravail(etat) || Acheve(etat) ? double.PositiveInfinity
            : Attente(ResteADedier(etat), Debit(etat, Tache.Purifier));

        /// <summary>
        /// Ce que les peuples ont fait pendant `secondes`, lu sur l'état d'avant le morceau : la production
        /// y est constante. `ouvrageFini` et `palierFini` : l'événement tombe à la fin exacte du morceau.
        /// </summary>
        public static EtatJeu Avancer(EtatJeu avant, EtatJeu etat, double secondes, bool ouvrageFini, bool palierFini)
        {
            if (!AuTravail(avant)) return etat;
            var bati = Debit(avant, Tache.Batir).Mul(secondes);
            var purifie = Debit(avant, Tache.Purifier).Mul(secondes);
            var royaume = Lire(etat);
            if (ouvrageFini) royaume = royaume with { Avancee = Decimal.Zero, Ouvrages = Avec(royaume.Ouvrages, Chantier(avant).Id) };
            else if (bati.Gt(0)) royaume = royaume with { Avancee = royaume.Avancee.Add(bati) };
            if (purifie.Gt(0)) royaume = royaume with { Reserve = royaume.Reserve.Add(purifie) };
            if (!ReferenceEquals(royaume, Lire(etat))) etat = Poser(etat, royaume);
            return palierFini ? Franchir(etat) : etat;
        }
    }
}
