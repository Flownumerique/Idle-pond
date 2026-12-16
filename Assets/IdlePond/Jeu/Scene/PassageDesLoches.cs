using System;
using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Jeu.Scene
{
    /// L'état d'une cavité du monde continu (arbitrage de l'auteur du 2026-12-16, §3 et §10 de
    /// `docs/UI-UX-V2-MONDE-CONTINU.md`) : rien ne la signale, elle est bouchée par l'obstacle
    /// naturel du lieu, ou son passage est ouvert sur l'espace de nage. Jamais de cadenas.
    public enum EtatDeCavite { Inconnue, Decouverte, Ouverte }

    /// <summary>
    /// IdlePond — N-4, le passage des loches (#190, tranche 4b) : une poche dans la paroi droite
    /// du creux d'index 3 de la Noue, bouchée de vase. Découverte : des lits de vase, une fente,
    /// quelques particules qui s'en échappent dans le puits. Ouverte : une extension de l'espace de
    /// nage — l'eau y entre par un goulet large (assez haut pour une loche et le héros), s'assombrit
    /// vers le fond ; vase, graviers et herbes au sol.
    ///
    /// Rendu : la poche est peinte, opaque, dans la paroi (devant elle, `OrdreDeRendu.RELIEF`), et
    /// son eau est APPROCHÉE avec les couleurs du décor — le dégradé de l'eau de la Noue à cette
    /// hauteur (`DecorDArt.EauFine`), assombri vers le fond et contre la paroi par un tramage de
    /// Bayer 4×4, comme le reste du décor. Une poche transparente laisserait voir la roche : la
    /// paroi est dessinée sous le relief, rien ne se trouve « au-dessus de l'eau » dans la paroi.
    ///
    /// Pur et déterministe, sur le modèle de `NoueElargie` ; l'ancrage est calculé d'après `Puits`
    /// et `Gabarits`. Cible visuelle : `docs/da/travail/2026-12-16-planche-noue/` (02 et 03),
    /// d'après `outils/da/planche_noue.py`.
    /// </summary>
    public static class PassageDesLoches
    {
        /// Le creux de la paroi droite où s'ouvre la poche.
        public const int CREUX = 3;
        /// Le centre de la poche, au-dessus du bas du creux, et son éloignement du bord droit de
        /// l'eau (mesurés sur la planche validée).
        public const int HAUTEUR_DU_CENTRE = 41;
        public const int ENFONCEMENT_DU_CENTRE = 44;
        public const int RAYON_X = 42;
        public const int RAYON_Y = 26;
        /// Le goulet : de combien il déborde à gauche et à droite du bord gauche de la poche.
        const int DEBUT_DU_GOULET = 24;
        const int FIN_DU_GOULET = 14;

        const int H = Gabarits.HAUTEUR_DE_BANDE;
        static readonly int[,] BAYER = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

        /// Le milieu de la poche, en pixels du monde.
        public static (int X, int Y) Centre
        {
            get
            {
                var y = -(CREUX + 1) * H + HAUTEUR_DU_CENTRE;
                return (Puits.BordDroit(y) + ENFONCEMENT_DU_CENTRE, y);
            }
        }

        /// Le passage vers le puits à la colonne `x` : (bas, haut) en y du monde, ou null hors de
        /// lui. Assez haut — de 24 à 32 pixels — pour qu'une loche et le héros y passent.
        public static (int Bas, int Haut)? Goulet(int x)
        {
            var (cx, cy) = Centre;
            var debut = cx - RAYON_X - DEBUT_DU_GOULET;
            var fin = cx - RAYON_X + FIN_DU_GOULET;
            if (x < debut || x > fin) return null;
            var t = (x - debut) / (double)(fin - debut);
            var demi = 15 - 2 * Math.Sin(Math.PI * t) + 0.8 * Math.Sin(x / 2.7);
            var milieu = cy - 3 + 2 * t;
            return ((int)Math.Floor(milieu - demi), (int)Math.Floor(milieu + demi));
        }

        /// Le rayon relatif du bord dans la direction `a` : bosselé, fixe.
        static double BordDeLaPoche(double a) =>
            1 + 0.11 * Math.Sin(3 * a) + 0.07 * Math.Sin(7 * a + 1.3) + 0.04 * Math.Sin(13 * a + 0.4);

        static double Distance(int x, int y)
        {
            var (cx, cy) = Centre;
            var dx = (x - cx) / (double)RAYON_X;
            var dy = -(y - cy) / (double)RAYON_Y; // y vers le bas, comme la planche
            return Math.Sqrt(dx * dx + dy * dy) / BordDeLaPoche(Math.Atan2(dy, dx));
        }

        static double Trame(int x, int y) => (BAYER[((y % 4) + 4) % 4, ((x % 4) + 4) % 4] + 0.5) / 16;

        /// <summary>
        /// Les pixels de la poche dans l'état `etat`, en pixels du monde ; rien tant que le creux
        /// n'est pas ouvert (`bandesOuvertes` : les creux ouverts de la Noue) ou en `Inconnue`.
        /// </summary>
        public static IReadOnlyList<PixelColore> Pixels(EtatDeCavite etat, int bandesOuvertes)
        {
            if (etat == EtatDeCavite.Inconnue || bandesOuvertes <= CREUX) return Array.Empty<PixelColore>();
            var ouverte = etat == EtatDeCavite.Ouverte;
            var d = RegistreDArt.DecorDe(NoueElargie.LIEU);
            var peints = new Dictionary<(int, int), int>();
            var (cx, cy) = Centre;
            var paroiSombre = d.Roche[3];
            var vaseSombre = d.Roche[0];
            var vase = d.Roche[1];
            var vaseClaire = d.Roche[2];
            var vasePale = RegistreDArt.Melanger(d.Roche[2], 0xFFFFFF, 0.25);
            var eauFine = d.EauFine;

            bool EnPleineEau(int x, int y) => x <= Puits.BordDroit(y);
            void Poser(int x, int y, int couleur) => peints[(x, y)] = couleur;

            for (var y = cy - RAYON_Y - 10; y <= cy + RAYON_Y + 10; y++)
                for (var x = cx - RAYON_X - DEBUT_DU_GOULET; x <= cx + RAYON_X + 10; x++)
                {
                    var g = ouverte ? Goulet(x) : null;
                    var dansLeGoulet = g.HasValue && y >= g.Value.Bas && y <= g.Value.Haut;
                    // Ce qui est déjà de l'eau n'a rien à peindre, sauf la poche ouverte ; la roche
                    // seule est creusée.
                    var surLaRoche = !EnPleineEau(x, y);
                    var r = Distance(x, y);
                    if (r > 1.12 && !(dansLeGoulet && surLaRoche)) continue;
                    if (!ouverte && !surLaRoche) continue;
                    if (r > 1 && !(dansLeGoulet && surLaRoche))
                    {
                        // La transition avec la paroi : une frange sombre, irrégulière, tramée.
                        if ((r - 1) / 0.12 < Trame(x, y) && surLaRoche) Poser(x, y, paroiSombre);
                        continue;
                    }
                    if (!surLaRoche) continue;
                    if (!ouverte)
                    {
                        if (r > 0.9) { Poser(x, y, paroiSombre); continue; }
                        // Lits de vase, ondulées, tramées ; plus sombres au fond de la poche.
                        var onde = -y + 1.6 * Math.Sin(x / 5.0);
                        var lit = ((int)Math.Floor(onde) / 4 % 3 + 3) % 3;
                        var couleur = lit == 0 ? vaseSombre : lit == 1 ? vase : vaseClaire;
                        if (Trame(x, y) < 0.18) couleur = lit == 2 ? vasePale : vaseClaire;
                        Poser(x, y, couleur);
                        continue;
                    }
                    // Ouverte : l'eau de la Noue à cette hauteur, plus sombre au fond et contre la paroi.
                    var t = Math.Max(0, Math.Min(1, -y / (double)(NoueElargie.Creux * H)));
                    var base_ = eauFine[(int)Math.Round(t * (eauFine.Count - 1))];
                    var profondeur = 0.55 * (x - (cx - RAYON_X)) / (2.0 * RAYON_X) - 0.45 * (y - (cy + RAYON_Y)) / (2.0 * RAYON_Y);
                    profondeur = Math.Max(0, Math.Min(1, profondeur));
                    var ombre = dansLeGoulet ? 0.0 : Math.Max(0.0, (r - 0.75) / 0.25);
                    var att = 1 - 0.42 * profondeur - 0.25 * ombre;
                    // Quantifié par le tramage : des marches de 6 %, jamais un dégradé lisse.
                    const double MARCHE = 0.06;
                    att = Math.Floor(att / MARCHE + Trame(x, y)) * MARCHE;
                    var eau = Assombrir(base_, att);
                    if (dansLeGoulet && (y == g.Value.Bas || y == g.Value.Haut)) eau = paroiSombre;
                    Poser(x, y, eau);
                }

            if (!ouverte)
            {
                // La fente, vers le puits, et les particules de vase qui s'en échappent : de plus
                // en plus rares en s'éloignant, et qui descendent un peu.
                for (var x = cx - RAYON_X - 2; x < cx - 4; x++)
                {
                    var yf = cy - 3 - (int)(1.5 * Math.Sin(x / 4.0));
                    if (EnPleineEau(x, yf)) continue;
                    Poser(x, yf, 0x120D09);
                    if (!EnPleineEau(x, yf - 1)) Poser(x, yf - 1, paroiSombre);
                }
                for (var i = 0; i < 60; i++)
                {
                    var alea = Hacher(i, 3) % 10000u / 10000.0;
                    var distance = Math.Pow(alea, 1.8) * 46;
                    var x = (int)(cx - RAYON_X - 2 - distance);
                    var y = (int)Math.Round(cy - 4 - (Hacher(i, 5) % 10000u / 10000.0 * 8 - 4) - distance * 0.35);
                    if (EnPleineEau(x, y)) Poser(x, y, Hacher(i, 7) % 100u < 35 ? vasePale : vaseClaire);
                }
                return Ordonner(peints);
            }

            // Le sol de la poche : vase et graviers, puis quelques herbes de la Noue.
            var sol = new Dictionary<int, int>();
            for (var x = cx - RAYON_X; x <= cx + RAYON_X; x++)
            {
                var fond = int.MinValue;
                for (var y = cy - RAYON_Y - 10; y <= cy + RAYON_Y + 10; y++)
                    if (Distance(x, y) <= 0.96 && !EnPleineEau(x, y)) { fond = y; break; }
                if (fond == int.MinValue) continue;
                sol[x] = fond;
                var epaisseur = 3 + (int)(1.5 + 1.5 * Math.Sin(x / 6.0));
                for (var k = 0; k < epaisseur; k++)
                    Poser(x, fond + k, k == 0 ? vaseSombre : (Trame(x, fond + k) < 0.6 ? vase : vaseClaire));
            }
            for (var i = 0; i < 18; i++)
            {
                var x = cx - RAYON_X + 6 + (int)(Hacher(i, 11) % (uint)(2 * RAYON_X - 14));
                if (!sol.TryGetValue(x, out var fond)) continue;
                var y = fond + 2 + (int)(Hacher(i, 13) % 3u);
                Poser(x, y, vasePale);
                Poser(x + 1, y, vaseClaire);
            }
            var herbe = d.Herbes[0];
            var herbeSombre = d.Herbes[Math.Min(1, d.Herbes.Count - 1)];
            herbe = RegistreDArt.Melanger(herbe, paroiSombre, 0.2);
            foreach (var x0 in new[] { cx - 22, cx - 17, cx + 6, cx + 10, cx + 24 })
            {
                if (!sol.TryGetValue(x0, out var fond)) continue;
                var hauteur = 7 + (int)(Hacher(x0, 17) % 6u);
                for (var k = 0; k < hauteur; k++)
                    Poser(x0 + (int)(1.3 * Math.Sin(k / 2.2 + x0)), fond + 3 + k, k < hauteur - 2 ? herbe : herbeSombre);
            }
            var lueur = d.Grains.Count > 0 ? d.Grains[d.Grains.Count - 1] : herbe;
            foreach (var (dx, dy) in new[] { (-14, 9), (6, 14), (20, 2) }) Poser(cx + dx, cy + dy, lueur);
            return Ordonner(peints);
        }

        static IReadOnlyList<PixelColore> Ordonner(Dictionary<(int, int), int> peints) =>
            peints.OrderBy(p => p.Key.Item2).ThenBy(p => p.Key.Item1)
                .Select(p => new PixelColore(p.Key.Item1, p.Key.Item2, p.Value)).ToArray();

        static int Assombrir(int couleur, double facteur)
        {
            int Canal(int decalage) => Math.Max(0, Math.Min(255, (int)Math.Round(((couleur >> decalage) & 0xFF) * facteur)));
            return (Canal(16) << 16) | (Canal(8) << 8) | Canal(0);
        }

        static uint Hacher(int a, uint sel)
        {
            var h = (uint)(a * 7919) + sel * 104729u;
            h ^= h >> 15; h *= 0x2c1b3c6dU; h ^= h >> 12; h *= 0x297a2d39U; h ^= h >> 15;
            return h;
        }
    }
}
