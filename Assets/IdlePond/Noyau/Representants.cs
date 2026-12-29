using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — le représentant de l'eau basse (2026-12-28 ; design des segments, §6). Le premier des cinq.
    ///
    /// Une expédition le ramène quand tout ce qui l'attire est réuni (`Attire`). Son eau se vide : le joueur lui cède une part du
    /// mana qui arrive, qu'il choisit et change quand il veut. Ce qu'il a donné passe les vies. L'eau remontée,
    /// il s'installe pour toujours : le début de chaque vie va plus vite, et son peuple rejoint le royaume.
    /// Le trajet se refait en entier : il l'accélère, il n'en saute rien.
    /// </summary>
    public static class Representants
    {
        /// L'eau d'où il vient ; c'est aussi l'identifiant de son peuple au royaume.
        public const string EAU_BASSE = "eau-basse";

        /// Les parts qu'on peut lui céder, dans l'ordre de l'écran.
        public static readonly IReadOnlyList<double> CESSIONS = new[] { 0, 0.25, 0.5 };

        public static EtatRepresentant Lire(EtatJeu etat) => Active(etat) ? Acquis(etat).EauBasse : null;
        public static bool Rencontre(EtatJeu etat) => Lire(etat) != null;
        public static bool Accueilli(EtatJeu etat) => Lire(etat) is EtatRepresentant r && r.Donne >= Constantes.DON_A_L_EAU_BASSE_SECONDES;

        static EtatJeu Poser(EtatJeu etat, EtatRepresentant r) => Avec(etat, Acquis(etat) with { EauBasse = r });

        /// <summary>
        /// Ce qui le fait venir : des loches montées dans cette vie, une tribu de la Noue évoluée, et des reliques de
        /// la Noue trouvées un jour. Caché, sans indice : décision de l'auteur, 2026-12-29.
        /// </summary>
        public static bool Attire(EtatJeu etat) =>
            etat.Cycle.Especes.TryGetValue("loche", out var loches) && loches.Debloquee && loches.Niveau >= Constantes.NIVEAU_DES_LOCHES_POUR_L_EAU_BASSE
            && Especes.DeLAssise("noue").Any(e => StadeAchete(etat, e.Id) >= 3)
            && Reliques.DuLieu("noue").Count(r => etat.Permanent.ReliquesTrouvees.Contains(r.Id)) >= Constantes.RELIQUES_DE_LA_NOUE_POUR_L_EAU_BASSE;

        /// Une expédition rentre. Si tout y est, elle ne revient pas seule.
        public static EtatJeu Rencontrer(EtatJeu etat) => !Active(etat) || Rencontre(etat) || !Attire(etat) ? etat : Poser(etat, new EtatRepresentant(0, 0));

        /// Choisir la part du mana qu'on lui cède.
        public static EtatJeu Ceder(EtatJeu etat, double part) =>
            !Rencontre(etat) || Accueilli(etat) || !CESSIONS.Contains(part) || Lire(etat).Cession == part ? etat : Poser(etat, Lire(etat) with { Cession = part });

        static double Cedee(EtatJeu etat) => Rencontre(etat) && !Accueilli(etat) ? Lire(etat).Cession : 0;

        /// La part du mana que la mare garde.
        public static double PartGardee(EtatJeu etat) => 1 - Cedee(etat);

        /// Les secondes avant que son eau soit remontée ; infini si on ne lui cède rien.
        public static double SecondesDuDon(EtatJeu etat) =>
            Cedee(etat) > 0 ? (Constantes.DON_A_L_EAU_BASSE_SECONDES - Lire(etat).Donne) / Cedee(etat) : double.PositiveInfinity;

        /// Le don avance de `secondes`. `fini` : il se termine à la fin exacte du morceau.
        public static EtatJeu Avancer(EtatJeu avant, EtatJeu etat, double secondes, bool fini)
        {
            var cedee = Cedee(avant);
            if (cedee == 0) return etat;
            return Poser(etat, fini ? new EtatRepresentant(Constantes.DON_A_L_EAU_BASSE_SECONDES, 0)
                : Lire(etat) with { Donne = Lire(etat).Donne + cedee * secondes });
        }

        /* ─── Son service : le réveil ────────────────────────────────────────── */

        /// Ce qui reste du réveil dans cette vie, en secondes ; infini quand rien ne va changer.
        public static double SecondesDuReveil(EtatJeu etat)
        {
            if (!Accueilli(etat)) return double.PositiveInfinity;
            var reste = Constantes.DUREE_DU_REVEIL_SECONDES - etat.Cycle.DureeSecondes;
            // En dessous, c'est l'arrondi de la somme des pas : le réveil est passé.
            return reste > 1e-6 ? reste : double.PositiveInfinity;
        }

        public static double ForceDuReveil(EtatJeu etat) => double.IsInfinity(SecondesDuReveil(etat)) ? 1 : Constantes.FORCE_DU_REVEIL;
    }
}
