using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — les Connaissances qui poussent (#164, choix E ; validé le 2026-12-14 sur le
    /// prototype `outils/da/connaissances.py`) : un organisme ramifié, une pousse par nœud appris.
    ///
    /// Six ramifications partent d'un même pied, une par branche, cinq pousses chacune. Aux rangs
    /// 3 et 5 une brindille part vers l'extérieur. Une pousse s'épaissit quand d'autres poussent
    /// après elle ; le pied, avec tout ce qui a été appris. Un nœud verbe (un automatisme) garde
    /// une lueur crème. La teinte de la branche n'est qu'au bout. Construction, inactive, reste un
    /// bourgeon fermé et gris, sans compter.
    ///
    /// Pur : il rend des pixels (0xRRGGBB, ligne 0 en haut), sans Unity. Son état se déduit des
    /// nœuds appris : aucune donnée de sauvegarde en plus.
    /// </summary>
    public static class OrganismeDesConnaissances
    {
        public const int LARGEUR = 96;
        public const int HAUTEUR = 80;
        const double LONGUEUR = 9;
        static readonly (double X, double Y) PIED = (48, 76);
        static readonly (double X, double Y) COU = (48, 70);

        public const int EAU = 0x122834;
        public const int EAU_CLAIRE = 0x1A3846;
        public const int PIERRE = 0x343E42;
        public const int CORPS = 0xDEB896;
        public const int OMBRE = 0xA47860;
        public const int LUMIERE = 0xFFFBEA;
        public const int HALO = 0xECD0AA;
        public const int APERCU = 0x466068;

        /// De gauche à droite ; Construction au bord, puisqu'elle dort. Angle depuis la verticale,
        /// en degrés, et la teinte du bouton au bout de la ramification.
        public static readonly IReadOnlyList<(BrancheTechnique Branche, double Angle, int Teinte)> BRANCHES = new[]
        {
            (BrancheTechnique.Creusement, -76.0, 0xCE9254),
            (BrancheTechnique.Amelioration, -46.0, 0x9CCC70),
            (BrancheTechnique.Recrutement, -15.0, 0x70CCC0),
            (BrancheTechnique.Renaissance, 15.0, 0xF4DEA0),
            (BrancheTechnique.Entretien, 46.0, 0x8AA6E8),
            (BrancheTechnique.Construction, 76.0, 0x5C686C),
        };

        /// Construction n'a ni compteur crédité ni nœud accessible : elle ne pousse pas.
        public static bool EstActive(BrancheTechnique branche) => branche != BrancheTechnique.Construction;

        /// La pousse d'un nœud : d'où elle part, où elle arrive, et sa brindille éventuelle.
        public sealed record Pousse((double X, double Y) Depart, (double X, double Y) Fin, ((double X, double Y) A, (double X, double Y) B)? Brindille);

        /// Les cinq pousses d'une ramification : elles se redressent vers la lumière en montant.
        public static IReadOnlyList<Pousse> Pousses(double angle)
        {
            var (x, y) = COU;
            var a = angle;
            var sortie = new List<Pousse>();
            for (var rang = 1; rang <= 5; rang++)
            {
                var r = a * Math.PI / 180;
                var fin = (x + Math.Sin(r) * LONGUEUR, y - Math.Cos(r) * LONGUEUR);
                ((double, double), (double, double))? brindille = null;
                if (rang == 3 || rang == 5)
                {
                    var cote = angle > 0 ? 1 : -1;
                    var rb = (a + cote * 38) * Math.PI / 180;
                    brindille = (fin, (fin.Item1 + Math.Sin(rb) * 4, fin.Item2 - Math.Cos(rb) * 4));
                }
                sortie.Add(new Pousse((x, y), fin, brindille));
                (x, y) = fin;
                a *= 0.82;
            }
            return sortie;
        }

        /// Le rang atteint dans chaque branche, et les verbes appris, lus dans le registre.
        static (Dictionary<BrancheTechnique, int> Rangs, HashSet<(BrancheTechnique, int)> Verbes) Lire(IEnumerable<string> appris)
        {
            var rangs = BRANCHES.ToDictionary(b => b.Branche, _ => 0);
            var verbes = new HashSet<(BrancheTechnique, int)>();
            foreach (var id in appris ?? Array.Empty<string>())
            {
                var noeud = NoeudsTechnique.Tous.FirstOrDefault(n => n.Id == id);
                if (noeud == null) continue;
                rangs[noeud.Branche] = Math.Max(rangs[noeud.Branche], noeud.Rang);
                if (noeud.Effet.Nature == NatureDEffet.Verbe) verbes.Add((noeud.Branche, noeud.Rang));
            }
            return (rangs, verbes);
        }

        /// Le nombre de nœuds appris qui comptent : Construction exclue.
        public static int Total(IEnumerable<string> appris) =>
            Lire(appris).Rangs.Where(r => EstActive(r.Key)).Sum(r => r.Value);

        /// <summary>
        /// L'organisme, en pixels. `naissance` : un nœud qui pousse, dessiné jusqu'à `part` ;
        /// `eclat` : 0 rien, 1 extrémité claire, 2 éclat en croix. `selection` : la ramification
        /// touchée, dont la prochaine pousse se dessine en pointillé (jamais pour une branche
        /// terminée ou inactive).
        /// </summary>
        public static int[] Dessiner(IEnumerable<string> appris, string naissance = null, double part = 1.0, int eclat = 0,
            BrancheTechnique? selection = null)
        {
            var toile = new int[LARGEUR * HAUTEUR];
            for (var i = 0; i < toile.Length; i++) toile[i] = EAU;
            for (var x = 0; x < LARGEUR; x++) Point(toile, x, 10 + (x / 9) % 2, EAU_CLAIRE);
            for (var x = 30; x < 67; x++)
                for (var y = 77; y < 80; y++)
                    Point(toile, x, y, PIERRE);

            var (rangs, verbes) = Lire(appris);
            var total = rangs.Where(r => EstActive(r.Key)).Sum(r => r.Value);
            var noeudQuiPousse = naissance != null ? NoeudsTechnique.Tous.FirstOrDefault(n => n.Id == naissance) : null;

            // Le pied s'épaissit avec tout ce qui a été appris : 1 pixel au début, 4 au bout.
            Trait(toile, PIED, COU, Math.Min(4, 1 + total / 6));

            foreach (var (branche, angle, teinte) in BRANCHES)
            {
                var pousses = Pousses(angle);
                if (!EstActive(branche))
                {
                    // Un bourgeon fermé : deux pixels, sans teinte.
                    var p = pousses[0];
                    Trait(toile, p.Depart, (p.Depart.X + (p.Fin.X - p.Depart.X) * 0.3, p.Depart.Y + (p.Fin.Y - p.Depart.Y) * 0.3), 1,
                        couleur: teinte, ombre: teinte);
                    continue;
                }
                var n = rangs[branche];
                var pousse = noeudQuiPousse != null && noeudQuiPousse.Branche == branche && noeudQuiPousse.Rang == n + 1 ? n + 1 : 0;
                for (var rang = 1; rang <= pousses.Count; rang++)
                {
                    var p = pousses[rang - 1];
                    var onde = rang % 2 == 1 ? 0.9 : -0.9;
                    if (rang <= n)
                    {
                        Trait(toile, p.Depart, p.Fin, Math.Min(3, 1 + (n - rang) / 2), onde: onde);
                        if (p.Brindille is { } b) Trait(toile, b.A, b.B, 1);
                    }
                    else if (rang == pousse)
                    {
                        Trait(toile, p.Depart, p.Fin, 1, part, onde: onde);
                        if (p.Brindille is { } b && part >= 1) Trait(toile, b.A, b.B, 1);
                    }
                    else if (selection == branche && rang == n + 1 && pousse == 0)
                        Pointille(toile, p.Depart, p.Fin);
                }
                var auBout = n > 0 && pousse != n + 1;
                if (auBout) Bouton(toile, pousses[n - 1].Fin, teinte);
                // La lueur d'un verbe ; au bout, son cœur seul, pour laisser voir le bouton.
                for (var rang = 1; rang <= n; rang++)
                    if (verbes.Contains((branche, rang)))
                    {
                        if (auBout && rang == n) Point(toile, pousses[rang - 1].Fin.X, pousses[rang - 1].Fin.Y, LUMIERE);
                        else Lueur(toile, pousses[rang - 1].Fin);
                    }
                if (pousse > 0)
                {
                    var p = pousses[pousse - 1];
                    var bout = (p.Depart.X + (p.Fin.X - p.Depart.X) * part, p.Depart.Y + (p.Fin.Y - p.Depart.Y) * part);
                    Point(toile, bout.Item1, bout.Item2, eclat > 0 ? LUMIERE : teinte);
                    if (eclat == 2)
                        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                            Point(toile, bout.Item1 + dx, bout.Item2 + dy, teinte);
                }
            }
            return toile;
        }

        /* ─── Le cadrage ─────────────────────────────────────────────────────────────── */

        public const int MARGE_DU_CADRAGE = 5;
        public const int LARGEUR_MINIMALE = 48;

        /// <summary>
        /// La part de la toile à montrer (validé le 2026-12-14 : « plus rapproché au début ») :
        /// tout ce qui a poussé, la prochaine pousse de chaque branche comprise, avec une marge,
        /// centré sur le pied et posé sur la pierre ; au moins `LARGEUR_MINIMALE` de large, à la
        /// proportion de la toile. Il s'élargit à mesure que l'organisme grandit.
        /// </summary>
        public static (int X, int Y, int Largeur, int Hauteur) Cadrage(IEnumerable<string> appris)
        {
            var (rangs, _) = Lire(appris);
            double demi = 0, haut = PIED.Y;
            foreach (var (branche, angle, _) in BRANCHES)
            {
                var pousses = Pousses(angle);
                var jusqua = EstActive(branche) ? Math.Min(5, rangs[branche] + 1) : 1;
                for (var rang = 1; rang <= jusqua; rang++)
                {
                    var p = pousses[rang - 1];
                    foreach (var (x, y) in new[] { p.Fin, p.Brindille?.B ?? p.Fin })
                    {
                        demi = Math.Max(demi, Math.Abs(x - PIED.X));
                        haut = Math.Min(haut, y);
                    }
                }
            }
            var largeur = (int)Math.Ceiling(2 * (demi + MARGE_DU_CADRAGE));
            var hauteur = (int)Math.Ceiling(HAUTEUR - haut + MARGE_DU_CADRAGE);
            // À la proportion de la toile : la vignette ne change pas de forme.
            largeur = Math.Max(largeur, (int)Math.Ceiling(hauteur * (double)LARGEUR / HAUTEUR));
            largeur = Math.Min(LARGEUR, Math.Max(LARGEUR_MINIMALE, largeur + largeur % 2));
            hauteur = Math.Min(HAUTEUR, (int)Math.Round(largeur * (double)HAUTEUR / LARGEUR));
            return ((LARGEUR - largeur) / 2, HAUTEUR - hauteur, largeur, hauteur);
        }

        /// Les pixels d'une part de la toile, ligne 0 en haut.
        public static int[] Decouper(int[] toile, (int X, int Y, int Largeur, int Hauteur) cadre)
        {
            var sortie = new int[cadre.Largeur * cadre.Hauteur];
            for (var y = 0; y < cadre.Hauteur; y++)
                Array.Copy(toile, (cadre.Y + y) * LARGEUR + cadre.X, sortie, y * cadre.Largeur, cadre.Largeur);
            return sortie;
        }

        /* ─── Toucher une ramification ───────────────────────────────────────────────── */

        /// <summary>
        /// La ramification sous un point de la toile, ou null : celle dont la direction, vue du
        /// cou, est la plus proche, si le point est au-dessus du cou. Construction ne se choisit
        /// pas : elle n'a aucune interaction.
        /// </summary>
        public static BrancheTechnique? BrancheSous(double x, double y)
        {
            var dx = x - COU.X;
            var dy = COU.Y - y;
            if (dy < -2 || Math.Sqrt(dx * dx + dy * dy) < 3) return null;
            var angle = Math.Atan2(dx, Math.Max(0, dy)) * 180 / Math.PI;
            var proche = BRANCHES.OrderBy(b => Math.Abs(b.Angle * 0.8 - angle)).First();
            return EstActive(proche.Branche) ? proche.Branche : (BrancheTechnique?)null;
        }

        /* ─── La pousse animée ───────────────────────────────────────────────────────── */

        public const double DUREE_DE_SORTIE = 0.45;
        public const double DUREE_DE_LA_CROIX = 0.12;
        public const double DUREE_DE_L_EXTREMITE_CLAIRE = 0.16;
        public const double DUREE_DE_LA_POUSSE = DUREE_DE_SORTIE + DUREE_DE_LA_CROIX + DUREE_DE_L_EXTREMITE_CLAIRE;
        /// En mouvement réduit : la pousse apparaît entière, l'extrémité claire, sans sortir.
        public const double DUREE_DE_LA_POUSSE_REDUITE = 1.2;

        /// Où en est une pousse `secondes` après son début : (part dessinée, éclat) ; null quand
        /// elle est finie.
        public static (double Part, int Eclat)? ImageDeLaPousse(double secondes, bool mouvementReduit)
        {
            if (secondes < 0) secondes = 0;
            if (mouvementReduit) return secondes < DUREE_DE_LA_POUSSE_REDUITE ? (1.0, 1) : null;
            if (secondes < DUREE_DE_SORTIE) return (Math.Floor(secondes / DUREE_DE_SORTIE * 5) / 5, 1);
            if (secondes < DUREE_DE_SORTIE + DUREE_DE_LA_CROIX) return (1.0, 2);
            if (secondes < DUREE_DE_LA_POUSSE) return (1.0, 1);
            return null;
        }

        /* ─── Le dessin ──────────────────────────────────────────────────────────────── */

        static void Point(int[] toile, double x, double y, int couleur)
        {
            var px = (int)Math.Round(x);
            var py = (int)Math.Round(y);
            if (px >= 0 && px < LARGEUR && py >= 0 && py < HAUTEUR) toile[py * LARGEUR + px] = couleur;
        }

        static void Trait(int[] toile, (double X, double Y) a, (double X, double Y) b, int epaisseur, double part = 1.0,
            int couleur = CORPS, int ombre = OMBRE, double onde = 0)
        {
            var longueur = Math.Max(1e-6, Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)));
            var n = Math.Max(1, (int)Math.Round(longueur * 2));
            double nx = -(b.Y - a.Y) / longueur, ny = (b.X - a.X) / longueur;
            var fin = (int)Math.Round(n * part);
            for (var i = 0; i <= fin; i++)
            {
                var t = (double)i / n;
                var o = Math.Sin(t * Math.PI) * onde;
                var x = a.X + (b.X - a.X) * t + nx * o;
                var y = a.Y + (b.Y - a.Y) * t + ny * o;
                for (var dx = 0; dx < epaisseur; dx++)
                    Point(toile, x + dx - (epaisseur - 1) / 2, y, epaisseur > 1 && dx == epaisseur - 1 ? ombre : couleur);
            }
        }

        static void Pointille(int[] toile, (double X, double Y) a, (double X, double Y) b)
        {
            var n = Math.Max(1, (int)Math.Round(Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y))));
            for (var i = 1; i <= n; i += 2)
            {
                var t = (double)i / n;
                Point(toile, a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, APERCU);
            }
        }

        static void Lueur(int[] toile, (double X, double Y) p)
        {
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Point(toile, p.X + dx, p.Y + dy, HALO);
            Point(toile, p.X, p.Y, LUMIERE);
        }

        static void Bouton(int[] toile, (double X, double Y) p, int teinte)
        {
            foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (0, -1) }) Point(toile, p.X + dx, p.Y + dy, teinte);
        }
    }
}
