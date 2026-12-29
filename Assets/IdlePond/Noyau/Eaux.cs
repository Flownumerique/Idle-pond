using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — les cinq eaux et leurs représentants (2026-12-29 ; design des segments, §0 bis et §6).
    ///
    /// Chacun arrive au retour d'une expédition, quand ses conditions cachées sont réunies, et demande un geste :
    /// l'eau basse, céder (`Representants`) ; l'eau d'orage, attendre ; l'eau prise, tenir parole ; l'eau rouge,
    /// renoncer ; l'eau close, se rappeler. Accueilli, il reste pour toujours. Aucun n'est nécessaire pour finir.
    /// </summary>
    public static class Eaux
    {
        /// Ces identifiants entrent dans les saves, et nomment aussi leurs peuples au royaume.
        public const string BASSE = Representants.EAU_BASSE;
        public const string ORAGE = "eau-d-orage";
        public const string PRISE = "eau-prise";
        public const string ROUGE = "eau-rouge";
        public const string CLOSE = "eau-close";

        public static readonly IReadOnlyList<string> Toutes = new[] { BASSE, ORAGE, PRISE, ROUGE, CLOSE };
        /// Les quatre qui comptent des gestes ; l'eau basse compte du mana.
        public static readonly IReadOnlyList<string> DeGestes = new[] { ORAGE, PRISE, ROUGE, CLOSE };

        static EtatDesEaux Lire(EtatJeu etat) => Acquis(etat).Eaux ?? EtatDesEaux.VIDE;
        static EtatJeu Poser(EtatJeu etat, EtatDesEaux eaux) => Avec(etat, Acquis(etat) with { Eaux = eaux });

        /// Combien de fois faire le geste demandé.
        public static int Demande(string eau)
        {
            switch (eau)
            {
                case ORAGE: return Constantes.DEPARTS_SOUS_L_ORAGE;
                case PRISE: return Constantes.VIES_D_UNE_PROMESSE;
                case ROUGE: return Constantes.RELIQUES_SACRIFIEES;
                default: return 1;
            }
        }

        public static int Avancee(EtatJeu etat, string eau) => Active(etat) && Lire(etat).Avancees.TryGetValue(eau, out var n) ? n : 0;

        public static bool Rencontree(EtatJeu etat, string eau) =>
            eau == BASSE ? Representants.Rencontre(etat) : Active(etat) && Lire(etat).Avancees.ContainsKey(eau);

        public static bool Accueillie(EtatJeu etat, string eau) =>
            eau == BASSE ? Representants.Accueilli(etat) : Rencontree(etat, eau) && Avancee(etat, eau) >= Demande(eau);

        /// Il est là, et attend encore.
        public static bool Attend(EtatJeu etat, string eau) => Rencontree(etat, eau) && !Accueillie(etat, eau);

        public static int Accueillies(EtatJeu etat) => Active(etat) ? Toutes.Count(e => Accueillie(etat, e)) : 0;

        static EtatJeu Compter(EtatJeu etat, string eau, int n) => Poser(etat, Lire(etat) with { Avancees = Pose(Lire(etat).Avancees, eau, n) });

        /* ─── Les rencontres ─────────────────────────────────────────────────── */

        static int Trouvees(EtatJeu etat, string lieu) => etat.Permanent.ReliquesTrouvees.Count(r => Reliques.ParId(r)?.Assise == lieu);
        static int Tenues(EtatJeu etat, string lieu) => etat.Cycle.Reliques.Count(r => Reliques.ParId(r)?.Assise == lieu);
        static int Evoluees(EtatJeu etat, string lieu, int stade) => Especes.DeLAssise(lieu).Count(t => StadeAchete(etat, t.Id) >= stade);
        static IEnumerable<string> CinqPremiersLieux => Assises.Toutes.Take(5).Select(a => a.Id);

        /// Ce qui les fait venir. Caché, sans indice : décision de l'auteur, 2026-12-29.
        public static bool Attiree(EtatJeu etat, string eau)
        {
            bool Visite(string lieu) => Acquis(etat).LieuxVisites.Contains(lieu);
            switch (eau)
            {
                case BASSE: return Representants.Attire(etat);
                case ORAGE: return Visite("aven") && Evoluees(etat, "aven", 4) >= 1 && Trouvees(etat, "aven") >= Constantes.RELIQUES_DE_L_AVEN_POUR_L_EAU_D_ORAGE;
                case PRISE: return Visite("fosse") && Evoluees(etat, "fosse", 3) >= 2 && Trouvees(etat, "fosse") >= Constantes.RELIQUES_DE_LA_FOSSE_POUR_L_EAU_PRISE
                    && Acquis(etat).Eveils.Count > 0;
                case ROUGE: return Visite("faille") && Evoluees(etat, "faille", 3) >= 1 && Acquis(etat).Brisees.Count >= Constantes.BRISEES_POUR_L_EAU_ROUGE;
                case CLOSE: return Visite("saumure") && Evoluees(etat, "saumure", 3) >= 1 && CinqPremiersLieux.All(l => Tenues(etat, l) >= 1);
                default: return false;
            }
        }

        /// Une expédition rentre. Si tout y est, elle ne revient pas seule : un représentant à la fois.
        public static EtatJeu Rencontrer(EtatJeu etat)
        {
            if (!Active(etat)) return etat;
            var eau = Toutes.FirstOrDefault(e => !Rencontree(etat, e) && Attiree(etat, e));
            return eau == null ? etat : eau == BASSE ? Representants.Rencontrer(etat) : Compter(etat, eau, 0);
        }

        /* ─── L'eau d'orage : attendre ───────────────────────────────────────── */

        static double DansLeCycle(EtatJeu etat) => etat.TempsJeuSecondes % Constantes.ENTRE_DEUX_ORAGES_SECONDES;
        public static bool OrageEnCours(EtatJeu etat) => DansLeCycle(etat) < Constantes.DUREE_D_UN_ORAGE_SECONDES;
        /// Ce qui reste de l'orage, ou ce qui manque avant le prochain.
        public static double SecondesDeLOrage(EtatJeu etat) =>
            (OrageEnCours(etat) ? Constantes.DUREE_D_UN_ORAGE_SECONDES : Constantes.ENTRE_DEUX_ORAGES_SECONDES) - DansLeCycle(etat);

        /// Une expédition vient de partir.
        public static EtatJeu Partie(EtatJeu etat) =>
            Attend(etat, ORAGE) && OrageEnCours(etat) ? Compter(etat, ORAGE, Avancee(etat, ORAGE) + 1) : etat;

        /// Ce qu'une expédition qui rapporte du savoir rapporte en plus.
        public static int SavoirDePlus(EtatJeu etat) => Accueillie(etat, ORAGE) ? Constantes.SAVOIR_DE_L_EAU_D_ORAGE : 0;

        /* ─── L'eau prise : tenir parole ─────────────────────────────────────── */

        /// La relique promise ; null si aucune.
        public static string Promise(EtatJeu etat) => Attend(etat, PRISE) ? Lire(etat).Promise : null;

        /// Promettre de garder une relique qu'il tient. En changer efface les vies déjà tenues.
        public static EtatJeu Promettre(EtatJeu etat, string relique) =>
            !Attend(etat, PRISE) || !Tient(etat, relique) || Promise(etat) == relique ? etat
                : Poser(Compter(etat, PRISE, 0), Lire(Compter(etat, PRISE, 0)) with { Promise = relique });

        /// <summary>
        /// Une renaissance passe sur la promesse. Gardée : une vie de plus. Dans la glace, ou qui en revient : ni tenue
        /// ni rompue. Brisée ou fondue : tout est à refaire.
        /// </summary>
        public static BouclePermanente Tenir(EtatJeu etat, BouclePermanente acquis, IReadOnlyList<string> gardees)
        {
            var promise = Promise(etat);
            if (promise == null) return acquis;
            var dort = acquis.DansLaGlace == promise || Acquis(etat).DansLaGlace == promise;
            if (!gardees.Contains(promise) && dort) return acquis;
            var tenue = gardees.Contains(promise);
            var vies = tenue ? Avancee(etat, PRISE) + 1 : 0;
            return acquis with { Eaux = new EtatDesEaux(Pose(Lire(etat).Avancees, PRISE, vies), tenue && vies < Demande(PRISE) ? promise : null) };
        }

        /// La tribu choisie pour cette vie ; null si aucune.
        public static string TribuPorteeParLaPrise(EtatJeu etat) => Accueillie(etat, PRISE) ? DeLaVie(etat).Portee : null;

        /// Une fois par vie.
        public static EtatJeu Porter(EtatJeu etat, string tribu) =>
            !Accueillie(etat, PRISE) || DeLaVie(etat).Portee != null || !etat.Cycle.Especes.TryGetValue(tribu ?? "", out var v) || !v.Debloquee
                ? etat : Avec(etat, DeLaVie(etat) with { Portee = tribu });

        public static double ForceDeLaPrise(EtatJeu etat, Espece espece) => TribuPorteeParLaPrise(etat) == espece.Id ? Constantes.FORCE_DE_L_EAU_PRISE : 1;

        /* ─── L'eau rouge : renoncer ─────────────────────────────────────────── */

        /// Lui donner une relique : elle fond, avec tout ce qu'elle avait gagné, et ne rend aucun fragment.
        public static EtatJeu Sacrifier(EtatJeu etat, string relique)
        {
            if (!Attend(etat, ROUGE) || !Tient(etat, relique)) return etat;
            var promise = Promise(etat) == relique;
            etat = Compter(etat, ROUGE, Avancee(etat, ROUGE) + 1);
            if (promise) etat = Poser(etat, new EtatDesEaux(Pose(Lire(etat).Avancees, PRISE, 0)));
            etat = Avec(etat, Oeuf.Perdre(Acquis(etat), relique));
            return etat with { Cycle = etat.Cycle with { Reliques = Sans(etat.Cycle.Reliques, relique) } };
        }

        /// Une relique brisée donne plus de fragments, arrondi au-dessus.
        public static int AvecLEauRouge(EtatJeu etat, int fragments) =>
            Accueillie(etat, ROUGE) ? (int)Math.Ceiling(fragments * Constantes.FRAGMENTS_DE_L_EAU_ROUGE - 1e-9) : fragments;

        /* ─── L'eau close : se rappeler ──────────────────────────────────────── */

        /// Les lieux, parmi les cinq premiers, dont il tient assez de reliques en ce moment.
        public static int LieuxAMontrer(EtatJeu etat) => CinqPremiersLieux.Count(l => Tenues(etat, l) >= Constantes.RELIQUES_A_MONTRER_PAR_LIEU);
        public static int LieuxDemandes => CinqPremiersLieux.Count();

        /// Les lui montrer. Rien n'est perdu.
        public static EtatJeu Montrer(EtatJeu etat) => Attend(etat, CLOSE) && LieuxAMontrer(etat) >= LieuxDemandes ? Compter(etat, CLOSE, 1) : etat;

        public static int GardesDePlus(EtatJeu etat) => Accueillie(etat, CLOSE) ? 1 : 0;

        /* ─── Ce qu'ils font au héros ────────────────────────────────────────── */

        /// Chaque peuple accueilli exhale vers lui : le Souffle de ses renaissances augmente (design, §6).
        public static double ForceDuSouffle(EtatJeu etat) => 1 + Constantes.SOUFFLE_PAR_PEUPLE_ACCUEILLI * Accueillies(etat);
    }
}
