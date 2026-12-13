using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.Scene
{
    /// Les trois types de la fiche des phénomènes (#85, direction acceptée le 2026-12-13).
    public enum GenreDePhenomene { Ambiance, Magie, Progression }

    /// <summary>
    /// Un phénomène : sa fiche de données (fiche `2026-12-12-mare-vivante-phenomenes.md`, §2-3).
    /// `Lieu` : l'assise ; `Duree` : la manifestation entière, en secondes de scène ; `Periode` :
    /// l'écart entre deux manifestations d'un même lieu (0 : pas de retour périodique) ;
    /// `CreuxRequis` : les creux du lieu ouverts dans la vie (révélation locale, pas un seuil de
    /// progression) ; `Plafond` : les points animés au plus dans une bande. Identifiants de
    /// TRAVAIL, jamais affichés. Durées et périodes : candidates, à régler à l'œil.
    /// </summary>
    public sealed record Phenomene(string Id, string Lieu, GenreDePhenomene Genre, double Duree, double Periode,
        int CreuxRequis, int Plafond);

    /// <summary>
    /// IdlePond — les phénomènes de la mare (#85, PROTOTYPES, à arbitrer). Les trois pilotes de
    /// la fiche : la pluie sur la Noue, la floraison de la Sève, les échos du récif ; plus la
    /// danse du Courant (catalogue, lot B), déjà simple à poser. Et le frôlement des lucioles
    /// d'eau de l'Aven, qui n'est pas un phénomène mais leur comportement au Codex (« des grains
    /// de vie qui s'allument quand on les frôle », provisoire, #88).
    ///
    /// Pur et déterministe, comme `Faune` et `Saisons` : même instant, même image ; aucun tirage,
    /// aucun PRNG du noyau, aucune date réelle, rien de sauvegardé, aucun effet de jeu. Chaque
    /// manifestation va du calme à l'annonce, à la manifestation, et revient au calme. L'eau
    /// troublée passe avant tout : aucun phénomène. En mouvement réduit, une pose fixe et discrète.
    /// </summary>
    public static class Phenomenes
    {
        public const int POINTS_AU_PLUS_PAR_BANDE = 24;

        public static readonly Phenomene PLUIE = new Phenomene("phen-pluie", "noue", GenreDePhenomene.Ambiance, 21.0, 240.0, 0, 24);
        public static readonly Phenomene FLORAISON = new Phenomene("phen-floraison", "noue", GenreDePhenomene.Progression, 6.0, 0, 0, 24);
        public static readonly Phenomene COURANT = new Phenomene("phen-courant", "gour", GenreDePhenomene.Magie, 8.0, 120.0, 3, 24);
        public static readonly Phenomene ECHOS = new Phenomene("phen-echos", "aven", GenreDePhenomene.Magie, 5.0, 150.0, 4, 21);

        public static readonly IReadOnlyList<Phenomene> TOUS = new[] { PLUIE, FLORAISON, COURANT, ECHOS };

        /* ─── La pluie sur la Noue (ambiance) ─────────────────────────────────────
         * Toutes les quatre minutes de scène : deux secondes d'annonce (de petits remous à la
         * surface), seize de gouttes, trois d'apaisement. Jamais sur la glace du gel (la saison
         * existante garde son aspect), jamais pendant la floraison (un seul effet dominant par
         * lieu), jamais dans l'eau troublée. */

        public const double ANNONCE_DE_LA_PLUIE = 2.0;
        public const double APAISEMENT_DE_LA_PLUIE = 3.0;
        public const int GOUTTES = 10;
        /// La ligne des ronds : juste sous la surface, comme les runes des gerris.
        public const int Y_DES_RONDS = -4;

        /// L'instant dans la pluie, ou null hors de sa fenêtre.
        public static double? InstantDeLaPluie(double secondes)
        {
            var t = Modulo(secondes + 37.0, PLUIE.Periode);
            return t < PLUIE.Duree ? t : (double?)null;
        }

        /// Les points de la pluie à cet instant (des ronds qui s'élargissent), vides hors de sa
        /// fenêtre. En mouvement réduit : six ronds immobiles, le temps de la fenêtre.
        public static IReadOnlyList<Pixel> Pluie(double secondes, bool gel, bool floraison,
            bool eauTroublee = false, bool mouvementReduit = false)
        {
            var points = new List<Pixel>();
            if (gel || floraison || eauTroublee) return points;
            var instant = InstantDeLaPluie(secondes);
            if (instant == null) return points;
            var t = instant.Value;
            if (mouvementReduit)
            {
                for (var n = 0; n < 6; n++)
                {
                    var x = 30 + n * 55;
                    points.Add(new Pixel(x - 2, Y_DES_RONDS));
                    points.Add(new Pixel(x + 2, Y_DES_RONDS));
                }
                return points;
            }
            // Combien de gouttes tombent : quelques remous à l'annonce, toutes ensuite, de moins en
            // moins à l'apaisement.
            int actives;
            if (t < ANNONCE_DE_LA_PLUIE) actives = 3;
            else if (t < PLUIE.Duree - APAISEMENT_DE_LA_PLUIE) actives = GOUTTES;
            else actives = (int)Math.Ceiling(GOUTTES * (PLUIE.Duree - t) / APAISEMENT_DE_LA_PLUIE);
            for (var n = 0; n < actives && points.Count + 2 <= PLUIE.Plafond; n++)
            {
                // Chaque goutte tombe à son rythme, à un endroit qui change à chaque chute.
                var rythme = 1.1 + (Hacher(0, n, 0x71u) % 60u) / 100.0;
                var chute = (long)Math.Floor((t + n * 0.37) / rythme);
                var dans = (t + n * 0.37) - chute * rythme;
                if (dans > 0.8) continue;
                var x = 10 + (int)(Hacher((int)chute, n, 0x72u) % (uint)(Gabarits.LARGEUR_VISEE - 20));
                var rayon = t < ANNONCE_DE_LA_PLUIE ? 1 : 1 + (int)Math.Round(dans / 0.8 * 5);
                points.Add(new Pixel(x - rayon, Y_DES_RONDS));
                points.Add(new Pixel(x + rayon, Y_DES_RONDS));
            }
            return points;
        }

        /* ─── La floraison de la Sève (progression) ───────────────────────────────
         * La croissance des jardins reste l'état permanent, déjà dessiné (`Faune.Jardin`) ; la
         * floraison n'est qu'une animation douce de six secondes au premier retour visible de la
         * Noue dans une vie : les fleurs s'ouvrent d'un stade, une bouffée d'étincelles monte.
         * Mémoire de la scène, pas de la sauvegarde : manquée, rien n'est perdu. */

        public static int EtincellesDeLaFloraison(int renaissances) =>
            renaissances <= 0 ? 0 : Math.Min(POINTS_AU_PLUS_PAR_BANDE, 4 + 3 * Math.Min(6, renaissances));

        public static bool FloraisonEnCours(int renaissances, double ecoule, bool eauTroublee) =>
            !eauTroublee && renaissances > 0 && ecoule >= 0 && ecoule < FLORAISON.Duree;

        /// Le stade des fleurs pendant la floraison : un de plus, la grande fleur au plus.
        public static int StadeEnFloraison(int stade) => Math.Min(2, stade + 1);

        /// Une étincelle de la bouffée : elle monte du fond à la surface de la bande en trois
        /// secondes, partie dans les trois premières. Rien en mouvement réduit (les fleurs
        /// ouvertes suffisent).
        public static Pixel EtincelleDeFloraison(int bande, int numero, int renaissances, double ecoule,
            bool eauTroublee = false, bool mouvementReduit = false)
        {
            if (mouvementReduit || !FloraisonEnCours(renaissances, ecoule, eauTroublee)) return null;
            if (numero < 0 || numero >= EtincellesDeLaFloraison(renaissances)) return null;
            var h = Hacher(bande, numero, 0x51u);
            var depart = (h % 300u) / 100.0;
            var t = (ecoule - depart) / 3.0;
            if (t < 0 || t >= 1) return null;
            var x0 = 12 + (int)((h >> 9) % (uint)(Gabarits.LARGEUR_VISEE - 24));
            var x = x0 + (int)Math.Round(4 * Math.Sin(ecoule * 1.7 + numero));
            var bas = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + 6;
            return new Pixel(x, bas + (int)Math.Round(t * (Gabarits.HAUTEUR_DE_BANDE - 10)));
        }

        /* ─── La danse du Courant (magie, Gour) ───────────────────────────────────
         * Trois creux du Gour ouverts dans la vie ; huit secondes toutes les deux minutes, par
         * bande, à des instants différents : des filets bleus qui tournent dans la vasque.
         * Plus riche avec les rangs réels de l'amélioration de production du Gour, mais sans eux
         * elle a lieu quand même. */

        public static double? InstantDuCourant(int bande, double secondes) => InstantPeriodique(COURANT, bande, secondes, 0x9eu);

        public static int PointsDuCourant(int rangs) => Math.Min(COURANT.Plafond, 8 + 4 * Math.Max(0, Math.Min(5, rangs)));

        /// Un point de la danse, ou null. Fondu d'entrée et de sortie ; en mouvement réduit, la
        /// spirale figée.
        public static Pixel PointDuCourant(int bande, int numero, double secondes, int rangs, int creuxDuGour,
            bool eauTroublee = false, bool mouvementReduit = false)
        {
            if (eauTroublee || creuxDuGour < COURANT.CreuxRequis) return null;
            var instant = InstantDuCourant(bande, secondes);
            if (instant == null) return null;
            var total = PointsDuCourant(rangs);
            if (numero < 0 || numero >= total) return null;
            var t = instant.Value / COURANT.Duree;
            var enveloppe = Math.Sin(Math.PI * t);
            if (!mouvementReduit && numero >= (int)Math.Ceiling(total * enveloppe)) return null;
            var cx = Gabarits.LARGEUR_VISEE / 2 + (int)((Hacher(bande, 1, 0x3cu) % 81u) - 40);
            var cy = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + Gabarits.HAUTEUR_DE_BANDE / 2;
            var u = (double)numero / total;
            var angle = u * 4 * Math.PI + (mouvementReduit ? 0 : instant.Value * 1.2);
            var rayon = 6 + u * 28;
            return new Pixel(cx + (int)Math.Round(rayon * Math.Cos(angle)),
                cy + (int)Math.Round(rayon * 0.45 * Math.Sin(angle)));
        }

        /* ─── Les échos du récif (magie, Aven) ────────────────────────────────────
         * Quatre creux de l'Aven ouverts dans la vie ; au premier retour visible de l'Aven dans
         * une vie, puis toutes les deux minutes et demie : trois impulsions minérales successives
         * partent d'une paroi et s'éteignent. Pas de flash, pas de lumière continue. À l'écran, le
         * nom « Les échos du récif » le distingue de l'achat « Résonance ». */

        public const int IMPULSIONS = 3;
        public const double ECART_DES_IMPULSIONS = 1.5;
        public const double DUREE_D_UNE_IMPULSION = 1.2;
        public const int POINTS_PAR_IMPULSION = 7;
        /// L'eau près de la paroi : où partent les impulsions (le puits lui-même n'est pas lu ici).
        public const int MARGE_DE_LA_PAROI = 16;

        /// L'instant dans les échos : depuis la première vue de l'Aven dans la vie
        /// (`depuisLaPremiereVue`, null si elle n'a pas eu lieu), ou dans leur cycle.
        public static double? InstantDesEchos(int bande, double secondes, double? depuisLaPremiereVue)
        {
            if (depuisLaPremiereVue is double d && d >= 0 && d < ECHOS.Duree) return d;
            return InstantPeriodique(ECHOS, bande, secondes, 0xe0u);
        }

        /// Les points des échos dans une bande à cet instant. En mouvement réduit : un seul arc,
        /// fixe, le temps de la manifestation (à dessiner pâle).
        public static IReadOnlyList<Pixel> Echos(int bande, double secondes, double? depuisLaPremiereVue, int creuxDeLAven,
            bool eauTroublee = false, bool mouvementReduit = false)
        {
            var points = new List<Pixel>();
            if (eauTroublee || creuxDeLAven < ECHOS.CreuxRequis) return points;
            var instant = InstantDesEchos(bande, secondes, depuisLaPremiereVue);
            if (instant == null) return points;
            var aGauche = Hacher(bande, 2, 0xe1u) % 2u == 0;
            var px = aGauche ? MARGE_DE_LA_PAROI : Gabarits.LARGEUR_VISEE - MARGE_DE_LA_PAROI;
            var py = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + 20 + (int)(Hacher(bande, 3, 0xe2u) % (uint)(Gabarits.HAUTEUR_DE_BANDE - 40));
            void Arc(double rayon)
            {
                for (var k = 0; k < POINTS_PAR_IMPULSION; k++)
                {
                    var a = (-60 + 120.0 * k / (POINTS_PAR_IMPULSION - 1)) * Math.PI / 180;
                    var dx = (int)Math.Round(rayon * Math.Cos(a));
                    points.Add(new Pixel(aGauche ? px + dx : px - dx, py + (int)Math.Round(rayon * Math.Sin(a))));
                }
            }
            if (mouvementReduit)
            {
                Arc(12);
                return points;
            }
            for (var i = 0; i < IMPULSIONS; i++)
            {
                var u = (instant.Value - i * ECART_DES_IMPULSIONS) / DUREE_D_UNE_IMPULSION;
                if (u < 0 || u >= 1) continue;
                Arc(4 + u * 22);
            }
            return points;
        }

        /* ─── Le frôlement des lucioles d'eau (Aven, comportement du Codex) ──────
         * Les grains d'éclat proches du héros s'allument en éclair à son passage, huit au plus,
         * puis s'éteignent derrière lui. Mémoire de la scène, rien de sauvegardé. */

        public const string LIEU_DES_LUCIOLES = "aven";
        public const int RAYON_DU_FROLEMENT = 24;
        public const double ECLAT_DU_FROLEMENT = 0.6;
        public const int FROLES_AU_PLUS = 8;

        public sealed class Frolement
        {
            readonly Dictionary<int, double> allumes = new Dictionary<int, double>();

            public IReadOnlyList<int> Animer(IEnumerable<(int Numero, Pixel Position)> grains, Pixel heros, double secondes,
                bool eauTroublee = false, bool mouvementReduit = false)
            {
                var resultat = new List<int>();
                if (eauTroublee || mouvementReduit || heros == null)
                {
                    allumes.Clear();
                    return resultat;
                }
                foreach (var cle in new List<int>(allumes.Keys))
                    if (secondes - allumes[cle] >= ECLAT_DU_FROLEMENT || secondes < allumes[cle]) allumes.Remove(cle);
                foreach (var (numero, p) in grains)
                {
                    if (p == null || allumes.ContainsKey(numero) || allumes.Count >= FROLES_AU_PLUS) continue;
                    var dx = p.X - heros.X;
                    var dy = p.Y - heros.Y;
                    if (dx * dx + dy * dy <= RAYON_DU_FROLEMENT * RAYON_DU_FROLEMENT) allumes[numero] = secondes;
                }
                resultat.AddRange(allumes.Keys);
                resultat.Sort();
                return resultat;
            }
        }

        /* ─── Outils ──────────────────────────────────────────────────────────── */

        static double? InstantPeriodique(Phenomene p, int bande, double secondes, uint sel)
        {
            var phase = (Hacher(bande, 0, sel) % 1000u) / 1000.0 * p.Periode;
            var t = Modulo(secondes + phase, p.Periode);
            return t < p.Duree ? t : (double?)null;
        }

        static uint Hacher(int bande, int numero, uint sel)
        {
            var h = (uint)(bande * 7919 + numero * 104729) + sel;
            h ^= h >> 15; h *= 0x2c1b3c6dU; h ^= h >> 12; h *= 0x297a2d39U; h ^= h >> 15;
            return h;
        }

        static double Modulo(double a, double b)
        {
            var r = a % b;
            return r < 0 ? r + b : r;
        }
    }
}
