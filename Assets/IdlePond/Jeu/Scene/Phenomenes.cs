using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.Scene
{
    /// Le genre d'un phénomène (#85, étude du 2026-12-12) : ce qu'il dit, ou ne dit pas.
    public enum GenreDePhenomene { Ambiance, Progression, Indice }

    /// <summary>
    /// Un phénomène : sa fiche de données. `Lieu` est l'identifiant de l'assise ; `Duree` et
    /// `Periode` sont en secondes de scène (0 : pas de retour périodique) ; `Plafond`, le nombre
    /// de points animés au plus dans une bande. Les identifiants sont des noms de TRAVAIL, jamais
    /// affichés.
    /// </summary>
    public sealed record Phenomene(string Id, string Lieu, GenreDePhenomene Genre, double Duree, double Periode, int Plafond);

    /// <summary>
    /// IdlePond — les phénomènes contemplatifs (#85, PROTOTYPES du lot A, à arbitrer) : une
    /// manière qu'a l'eau d'un lieu de changer quelques secondes. La floraison de la Noue, le
    /// remous du Gour, le frôlement de l'Aven.
    ///
    /// Pur et déterministe, comme `Faune` et `Saisons` : même instant, même image. Rien ici ne
    /// touche l'économie ni la sauvegarde ; rien ne se tire au sort. L'eau troublée passe avant
    /// tout : quand elle l'est, aucun phénomène. En mouvement réduit, chacun a une pose fixe.
    /// Le dessin (la réserve de points d'`EauVivante`) reste à brancher dans Unity.
    /// </summary>
    public static class Phenomenes
    {
        public const int POINTS_AU_PLUS_PAR_BANDE = 24;

        public static readonly Phenomene FLORAISON = new Phenomene("phen-floraison", "noue", GenreDePhenomene.Progression, 10.0, 0, 24);
        public static readonly Phenomene REMOUS = new Phenomene("phen-remous", "gour", GenreDePhenomene.Progression, 20.0, 240.0, 24);
        public static readonly Phenomene FROLEMENT = new Phenomene("phen-frolement", "aven", GenreDePhenomene.Ambiance, 0.6, 0, 8);

        public static readonly IReadOnlyList<Phenomene> TOUS = new[] { FLORAISON, REMOUS, FROLEMENT };

        /* ─── La floraison (Noue) ─────────────────────────────────────────────────
         * À la première visite de la Noue dans une vie — une mémoire de la scène, pas de la
         * sauvegarde : un rechargement peut la rejouer, il n'y a rien à rater ni à compter —, les
         * fleurs des jardins s'ouvrent d'un stade, et une bouffée d'étincelles de Sève monte.
         * Aucune avant la première renaissance (il n'y a pas encore de fleur). */

        /// Les étincelles de la bouffée : quatre, plus trois par fleur du jardin (six au plus).
        public static int EtincellesDeLaFloraison(int renaissances) =>
            renaissances <= 0 ? 0 : Math.Min(POINTS_AU_PLUS_PAR_BANDE, 4 + 3 * Math.Min(6, renaissances));

        /// La floraison est-elle en cours, `ecoule` secondes après la première vue de la Noue ?
        public static bool FloraisonEnCours(int renaissances, double ecoule, bool eauTroublee) =>
            !eauTroublee && renaissances > 0 && ecoule >= 0 && ecoule < FLORAISON.Duree;

        /// Le stade des fleurs pendant la floraison : un de plus, la grande fleur au plus (le
        /// dessin a trois images). Hors floraison, celui de `Faune.StadeDesFleurs`.
        public static int StadeEnFloraison(int stade) => Math.Min(2, stade + 1);

        /// Une étincelle de la bouffée : elle monte du fond de la bande à sa surface en quatre
        /// secondes, partie à un instant décalé dans la première moitié de la floraison. Null
        /// quand elle n'est pas (ou plus) là. En mouvement réduit : rien ne monte.
        public static Pixel EtincelleDeFloraison(int bande, int numero, int renaissances, double ecoule,
            bool eauTroublee = false, bool mouvementReduit = false)
        {
            if (mouvementReduit || !FloraisonEnCours(renaissances, ecoule, eauTroublee)) return null;
            if (numero < 0 || numero >= EtincellesDeLaFloraison(renaissances)) return null;
            var h = Hacher(bande, numero, 0x51u);
            var depart = (h % 500u) / 100.0;                 // 0 à 5 s
            var t = (ecoule - depart) / 4.0;
            if (t < 0 || t >= 1) return null;
            var x0 = 12 + (int)((h >> 9) % (uint)(Gabarits.LARGEUR_VISEE - 24));
            var x = x0 + (int)Math.Round(4 * Math.Sin(ecoule * 1.7 + numero));
            var bas = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + 6;
            return new Pixel(x, bas + (int)Math.Round(t * (Gabarits.HAUTEUR_DE_BANDE - 10)));
        }

        /* ─── Le remous (Gour) ────────────────────────────────────────────────────
         * Toutes les quatre minutes, vingt secondes : un tourbillon lent au milieu d'une bande du
         * Gour. Plus de points avec les rangs de l'amélioration de production du Gour (#30 : le
         * développement se voit), et pendant la crue. La phase dépend de la bande : deux bandes ne
         * tournent pas en même temps. */

        /// L'instant du remous dans son cycle, ou null hors de sa fenêtre.
        public static double? InstantDuRemous(int bande, double secondes)
        {
            var phase = (Hacher(bande, 0, 0x9eu) % 1000u) / 1000.0 * REMOUS.Periode;
            var t = Modulo(secondes + phase, REMOUS.Periode);
            return t < REMOUS.Duree ? t : (double?)null;
        }

        /// Les points du tourbillon : huit, quatre de plus par rang (cinq au plus), une fois et
        /// demie pendant la crue ; vingt-quatre au plus.
        public static int PointsDuRemous(int rangs, bool crue)
        {
            var n = 8 + 4 * Math.Max(0, Math.Min(5, rangs));
            if (crue) n = n * 3 / 2;
            return Math.Min(POINTS_AU_PLUS_PAR_BANDE, n);
        }

        /// Un point du tourbillon, ou null. Il entre en fondu (le nombre de points visibles suit
        /// l'enveloppe), tourne en spirale vers le centre et s'efface. En mouvement réduit : la
        /// spirale figée, tout le temps de la fenêtre.
        public static Pixel PointDuRemous(int bande, int numero, double secondes, int rangs, bool crue,
            bool eauTroublee = false, bool mouvementReduit = false)
        {
            if (eauTroublee) return null;
            var instant = InstantDuRemous(bande, secondes);
            if (instant == null) return null;
            var total = PointsDuRemous(rangs, crue);
            if (numero < 0 || numero >= total) return null;
            var t = instant.Value / REMOUS.Duree;            // 0 → 1
            var enveloppe = Math.Sin(Math.PI * t);           // 0, 1, 0
            if (!mouvementReduit && numero >= (int)Math.Ceiling(total * enveloppe)) return null;

            var cx = Gabarits.LARGEUR_VISEE / 2 + (int)((Hacher(bande, 1, 0x3cu) % 81u) - 40);
            var cy = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + Gabarits.HAUTEUR_DE_BANDE / 2;
            var u = (double)numero / total;                  // le long de la spirale
            var tour = mouvementReduit ? 0 : instant.Value * 0.6;
            var angle = u * 4 * Math.PI + tour;
            var rayon = 6 + u * 28;
            return new Pixel(cx + (int)Math.Round(rayon * Math.Cos(angle)),
                cy + (int)Math.Round(rayon * 0.45 * Math.Sin(angle)));
        }

        /* ─── Le frôlement (Aven) ─────────────────────────────────────────────────
         * Les grains d'éclat proches du héros s'allument en éclair à son passage, et s'éteignent
         * derrière lui : jamais en continu (Codex v1.4), huit au plus à la fois. Une mémoire de
         * la scène (l'instant où chaque grain a été frôlé), rien de sauvegardé. */

        public const int RAYON_DU_FROLEMENT = 24;

        public sealed class Frolement
        {
            readonly Dictionary<int, double> allumes = new Dictionary<int, double>();

            /// À chaque image : les grains (leur numéro et leur position) et le héros. Rend les
            /// numéros des grains allumés à cet instant. Rien en mouvement réduit ni dans l'eau
            /// troublée.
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
                    if (secondes - allumes[cle] >= FROLEMENT.Duree || secondes < allumes[cle]) allumes.Remove(cle);
                foreach (var (numero, p) in grains)
                {
                    if (p == null || allumes.ContainsKey(numero) || allumes.Count >= FROLEMENT.Plafond) continue;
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
