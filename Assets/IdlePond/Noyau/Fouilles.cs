using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — fouiller une cavité (étape 2, 2026-12-27).
    ///
    /// Le joueur paie des travaux en mana, la fouille avance avec le temps, le lieu se tait pendant
    /// qu'elle dure, et une relique en sort. Un geste refusé rend la MÊME référence. Une fouille
    /// se termine à un instant exact, que le pas du noyau découpe : huit heures d'un coup ou minute par
    /// minute donnent le même état.
    /// </summary>
    public static class Fouilles
    {
        /* ─── Ce qu'une cavité est ───────────────────────────────────────────── */

        /// Les cavités n'existent pour le joueur qu'à la deuxième phase, devant le mur de l'Aven.
        public static bool Visibles(EtatJeu etat) => Phases.Ouverte(etat, PhaseDeJeu.Explorer);

        public static bool Decouverte(EtatJeu etat, CaviteAFouiller c) => Visibles(etat) && Acquis(etat).CreuxDeDecouverte.ContainsKey(c.Id);

        /// Sa relique a été trouvée un jour : la cavité reste ouverte, et se reprend plus vite.
        public static bool Connue(EtatJeu etat, CaviteAFouiller c) => etat.Permanent.ReliquesTrouvees.Contains(c.Relique);

        static bool Tenue(EtatJeu etat, CaviteAFouiller c) => Tient(etat, c.Relique);

        /// La cavité, sa relique tenue, peut encore être creusée plus profond dans cette vie.
        public static bool SeRecreuse(EtatJeu etat, CaviteAFouiller c) =>
            Tenue(etat, c) && Sait(etat, RegleDeSavoir.Recreuser) && !DeLaVie(etat).Recreusees.Contains(c.Id);

        public static EtatFouille EnCours(EtatJeu etat, string cavite) => DeLaVie(etat).Fouilles.FirstOrDefault(f => f.Cavite == cavite);
        public static EtatFouille DuLieu(EtatJeu etat, string lieu) =>
            DeLaVie(etat).Fouilles.FirstOrDefault(f => RegistreDesFouilles.ParId(f.Cavite).Lieu == lieu);

        static bool Vit(EtatJeu etat, Espece e) => etat.Cycle.Especes.TryGetValue(e.Id, out var v) && v.Debloquee && v.Niveau > 0;
        static bool LieuVivant(EtatJeu etat, string lieu) => Especes.DeLAssise(lieu).Any(e => Vit(etat, e));

        /* ─── Les travaux ────────────────────────────────────────────────────── */

        public static int Rangs(EtatJeu etat, CaviteAFouiller c) => DeLaVie(etat).Travaux.TryGetValue(c.Id, out var r) ? r : 0;

        /// Le prix du rang suivant. Il ne dépend que du creux de la découverte : il ne change plus.
        public static Decimal PrixDuRang(EtatJeu etat, CaviteAFouiller c)
        {
            Acquis(etat).CreuxDeDecouverte.TryGetValue(c.Id, out var creux);
            return Economie.CoutBaseDuPalier(Math.Max(1, Math.Min(creux, Constantes.NOMBRE_DE_PALIERS - 1)))
                .Mul(Constantes.PART_DU_CREUX_POUR_LES_TRAVAUX).Mul(Decimal.Pow(Constantes.RATIO_DES_TRAVAUX, Rangs(etat, c)))
                .Fois(1 - CorailNourri.Somme(etat, EffetDeCorail.TravauxMoinsChers));
        }

        public static bool AFouiller(EtatJeu etat, CaviteAFouiller c) =>
            Decouverte(etat, c) && Acquis(etat).DansLaGlace != c.Relique && (!Tenue(etat, c) || SeRecreuse(etat, c));

        /// Payer un rang de travaux.
        public static EtatJeu Travailler(EtatJeu etat, string id)
        {
            var c = RegistreDesFouilles.ParId(id);
            if (c == null || !AFouiller(etat, c) || !LieuVivant(etat, c.Lieu) || Rangs(etat, c) >= Constantes.RANGS_DE_TRAVAUX) return etat;
            var prix = PrixDuRang(etat, c);
            if (etat.Cycle.ManaCourant.Lt(prix)) return etat;
            var vie = DeLaVie(etat);
            var paye = etat with { Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(prix) } };
            return Avec(paye, vie with { Travaux = Pose(vie.Travaux, c.Id, Rangs(etat, c) + 1) });
        }

        /* ─── La fouille ─────────────────────────────────────────────────────── */

        /// Ce que demande la fouille, première ou reprise.
        public static double Travail(EtatJeu etat, CaviteAFouiller c) => Connue(etat, c)
            ? c.Travail / Constantes.VITESSE_DE_REPRISE * (1 - CorailNourri.Somme(etat, EffetDeCorail.ReprisesPlusCourtes)) : c.Travail;

        /// Ce qui est déjà fait. La première fouille passe les vies ; une reprise appartient à la sienne.
        public static double Avancee(EtatJeu etat, CaviteAFouiller c)
        {
            double fait;
            if (Connue(etat, c)) DeLaVie(etat).Reprises.TryGetValue(c.Id, out fait);
            else Acquis(etat).Avancees.TryGetValue(c.Id, out fait);
            return fait;
        }

        /// Ce que la fouille fait par seconde.
        public static double Vitesse(EtatJeu etat, CaviteAFouiller c, bool uneSeuleTribu)
        {
            double rangs = Rangs(etat, c);
            if (c.Lieu == "noue" && Joue(etat, RegleDeRelique.TravauxDuGourPourLaNoue))
                rangs += RegistreDesFouilles.DuLieu("gour").Sum(g => Rangs(etat, g));
            return rangs * Constantes.FOUILLE_PAR_RANG * (1 + CorailNourri.Somme(etat, EffetDeCorail.VitesseDeFouille)) * (uneSeuleTribu ? Constantes.VITESSE_D_UNE_SEULE_TRIBU : 1);
        }

        /// Les secondes qui restent, à la vitesse d'aujourd'hui ; infini sans travaux.
        public static double SecondesRestantes(EtatJeu etat, CaviteAFouiller c, bool uneSeuleTribu)
        {
            var vitesse = Vitesse(etat, c, uneSeuleTribu);
            return vitesse > 0 ? Math.Max(0, Travail(etat, c) - Avancee(etat, c)) / vitesse : double.PositiveInfinity;
        }

        public static double SecondesRestantes(EtatJeu etat, EtatFouille f) => SecondesRestantes(etat, RegistreDesFouilles.ParId(f.Cavite), f.Tribu != null);

        /// Combien de fouilles le joueur mène à la fois. Les reprises qui partent seules n'en prennent pas.
        public static int FouillesPermises(EtatJeu etat) => 1 + (int)CorailNourri.Somme(etat, EffetDeCorail.FouilleDePlus);

        static bool SeCompte(EtatJeu etat, CaviteAFouiller c) =>
            !(Connue(etat, c) && !Tenue(etat, c) && CorailNourri.Porte(etat, EffetDeCorail.ReprisesSeules));

        public static int FouillesMenees(EtatJeu etat) => DeLaVie(etat).Fouilles.Count(f => SeCompte(etat, RegistreDesFouilles.ParId(f.Cavite)));

        public enum Refus { Aucun, Inconnue, LieuVide, SansTravaux, LieuDejaFouille, TribuEnVoyage, TropDeFouilles, TribuInconnue }

        /// Pourquoi la fouille ne peut pas commencer : l'écran le dit, le noyau s'y tient.
        public static Refus Raison(EtatJeu etat, CaviteAFouiller c, string tribu = null)
        {
            if (c == null || !AFouiller(etat, c)) return Refus.Inconnue;
            if (!LieuVivant(etat, c.Lieu)) return Refus.LieuVide;
            if (DuLieu(etat, c.Lieu) != null) return Refus.LieuDejaFouille;
            if (Especes.DeLAssise(c.Lieu).Any(e => Expeditions.EnVoyage(etat, e.Id))) return Refus.TribuEnVoyage;
            if (Rangs(etat, c) == 0) return Refus.SansTravaux;
            if (tribu != null)
            {
                var espece = Especes.ParId(tribu);
                if (!Sait(etat, RegleDeSavoir.UneSeuleTribuFouille) || espece == null || espece.Assise != c.Lieu || !Vit(etat, espece)) return Refus.TribuInconnue;
            }
            return SeCompte(etat, c) && FouillesMenees(etat) >= FouillesPermises(etat) ? Refus.TropDeFouilles : Refus.Aucun;
        }

        /// Commencer, ou reprendre où elle en était. `tribu` : elle seule fouille.
        public static EtatJeu Commencer(EtatJeu etat, string id, string tribu = null)
        {
            var c = RegistreDesFouilles.ParId(id);
            if (Raison(etat, c, tribu) != Refus.Aucun) return etat;
            var vie = DeLaVie(etat);
            var elan = vie.Elan;
            etat = Avec(etat, vie with
            {
                Fouilles = vie.Fouilles.Append(new EtatFouille(id, tribu)).ToList(), Retenues = Sans(vie.Retenues, id),
                Elan = false, Suivante = vie.Suivante == id ? null : vie.Suivante,
            });
            return elan ? Avancer(etat, c, Travail(etat, c) * Constantes.ELAN_DE_FOUILLE) : etat;
        }

        /// Arrêter. Rien de ce qui est fait ne se perd, et rien ne la relance à la place du joueur.
        public static EtatJeu Arreter(EtatJeu etat, string id)
        {
            if (EnCours(etat, id) == null) return etat;
            var vie = DeLaVie(etat);
            return Avec(etat, vie with { Fouilles = vie.Fouilles.Where(f => f.Cavite != id).ToList(), Retenues = Avec(vie.Retenues, id) });
        }

        /// « Rentrer à l'heure » : la cavité qui commencera quand une fouille finira. Null l'oublie.
        public static EtatJeu ChoisirLaSuivante(EtatJeu etat, string id)
        {
            if (!Habitude(etat, RENTRER_A_L_HEURE) || DeLaVie(etat).Suivante == id) return etat;
            var c = RegistreDesFouilles.ParId(id);
            if (id != null && (c == null || !AFouiller(etat, c) || EnCours(etat, id) != null)) return etat;
            return Avec(etat, DeLaVie(etat) with { Suivante = id });
        }

        /* ─── Le temps ───────────────────────────────────────────────────────── */

        static EtatJeu Avancer(EtatJeu etat, CaviteAFouiller c, double unites)
        {
            var fait = Math.Min(Travail(etat, c), Avancee(etat, c) + unites);
            if (Connue(etat, c)) { var vie = DeLaVie(etat); return Avec(etat, vie with { Reprises = Pose(vie.Reprises, c.Id, fait) }); }
            var acquis = Acquis(etat);
            return Avec(etat, acquis with { Avancees = Pose(acquis.Avancees, c.Id, fait) });
        }

        /// Toutes les fouilles en cours avancent de `secondes`.
        public static EtatJeu Avancer(EtatJeu etat, double secondes)
        {
            var depart = etat;
            foreach (var f in DeLaVie(depart).Fouilles)
            {
                var c = RegistreDesFouilles.ParId(f.Cavite);
                var unites = Vitesse(depart, c, f.Tribu != null) * secondes;
                if (unites > 0) etat = Avancer(etat, c, unites);
            }
            return etat;
        }

        /// La fouille est finie : la relique est là, dès cet instant.
        public static EtatJeu Terminer(EtatJeu etat, string id)
        {
            var c = RegistreDesFouilles.ParId(id);
            var recreusee = Tenue(etat, c);
            var vie = DeLaVie(etat);
            var acquis = Acquis(etat);
            vie = vie with { Fouilles = vie.Fouilles.Where(f => f.Cavite != id).ToList(), Reprises = Sans(vie.Reprises, id) };
            if (recreusee)
            {
                vie = vie with { Recreusees = Avec(vie.Recreusees, id) };
                acquis = acquis with { Fragments = acquis.Fragments + Constantes.FRAGMENTS_EN_RECREUSANT };
            }
            else
            {
                acquis = acquis with { Avancees = Sans(acquis.Avancees, id) };
                etat = etat with
                {
                    Cycle = etat.Cycle with { Reliques = Avec(etat.Cycle.Reliques, c.Relique) },
                    Permanent = etat.Permanent with { ReliquesTrouvees = Avec(etat.Permanent.ReliquesTrouvees, c.Relique) },
                };
            }
            etat = Avec(Avec(etat, vie), acquis);
            if (Joue(etat, RegleDeRelique.ElanDeLaFouilleSuivante)) etat = Avec(etat, DeLaVie(etat) with { Elan = true });
            return Habitude(etat, RENTRER_A_L_HEURE) && vie.Suivante != null ? Commencer(etat, vie.Suivante) : etat;
        }

        /* ─── Ce qui se fait seul ────────────────────────────────────────────── */

        /// <summary>
        /// Avant chaque morceau de pas : les cavités que l'état fait découvrir, les tribus de la Noue que la
        /// « Coquille épaisse » accueille, et les reprises qui partent seules. Ces conditions ne changent
        /// que par un geste ou un événement, jamais au milieu d'un morceau.
        /// </summary>
        public static EtatJeu Preparer(EtatJeu etat)
        {
            if (Habitude(etat, COQUILLE_EPAISSE))
                foreach (var e in Especes.DeLAssise("noue"))
                    if (e.Palier < etat.Cycle.PaliersOuverts && !Vit(etat, e)) etat = Reducteur.Debloquer(etat, e.Id);
            if (!Visibles(etat)) return etat;
            foreach (var c in RegistreDesFouilles.Toutes)
            {
                if (Acquis(etat).CreuxDeDecouverte.ContainsKey(c.Id) || !SeDecouvre(etat, c)) continue;
                var acquis = Acquis(etat);
                etat = Avec(etat, acquis with { CreuxDeDecouverte = Pose(acquis.CreuxDeDecouverte, c.Id, etat.Cycle.PaliersOuverts) });
            }
            if (CorailNourri.Porte(etat, EffetDeCorail.ReprisesSeules))
                foreach (var c in RegistreDesFouilles.Toutes)
                    if (Connue(etat, c) && !Tenue(etat, c) && !DeLaVie(etat).Retenues.Contains(c.Id)
                        && Raison(etat, c) == Refus.Aucun && PartDuLieu(etat, c.Lieu) <= Constantes.PART_POUR_REPRENDRE_SEUL)
                        etat = Commencer(etat, c.Id);
            return etat;
        }

        /// Cavité 1 : une tribu du lieu. Cavité 2 : tout son peuple assez haut. Cavité 3 : une relique d'un autre lieu.
        static bool SeDecouvre(EtatJeu etat, CaviteAFouiller c)
        {
            if (!LieuVivant(etat, c.Lieu)) return false;
            switch (c.Rang)
            {
                case 1: return true;
                case 2: return Especes.DeLAssise(c.Lieu).All(e => Vit(etat, e) && etat.Cycle.Especes[e.Id].Niveau >= Constantes.NIVEAU_DE_LA_DEUXIEME_CAVITE);
                default: return etat.Cycle.Reliques.Any(id => Reliques.ParId(id) is Relique r && r.Assise != c.Lieu);
            }
        }

        /* ─── Ce que cela coûte ──────────────────────────────────────────────── */

        /// Ce que la fouille laisse à une tribu : 1, sauf dans un lieu fouillé.
        public static double PartQuiReste(EtatJeu etat, Espece espece)
        {
            if (!Active(etat)) return 1;
            var fouille = DuLieu(etat, espece.Assise);
            if (fouille == null) return 1;
            if (fouille.Tribu != null) return fouille.Tribu == espece.Id ? 0 : 1;
            return CorailNourri.Somme(etat, EffetDeCorail.ManaPendantLaFouille);
        }

        /// La part du mana que donne ce lieu quand rien ne le fouille : ce que coûte de le fouiller.
        public static double PartDuLieu(EtatJeu etat, string lieu)
        {
            var sans = Avec(etat, DeLaVie(etat) with { Fouilles = Array.Empty<EtatFouille>() });
            var total = Economie.ProductionTotaleParSeconde(sans);
            if (total.Lte(0)) return 0;
            var duLieu = Decimal.Zero;
            foreach (var e in Especes.DeLAssise(lieu)) duLieu = duLieu.Add(Economie.ProductionDeLEspece(sans, e));
            return duLieu.Div(total).ToNumber();
        }
    }
}
