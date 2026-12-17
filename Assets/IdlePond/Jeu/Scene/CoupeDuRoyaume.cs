using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    public sealed record TerritoireDeLaCoupe(string Id, int PremiereBande, LectureDeLaMiniature Miniature);
    public sealed record CibleDeLaCoupe(int Bande, string Cavite = null, bool Accessible = true);

    /// Une projection de séance : tous les creux ouverts, un seul inconnu au fond.
    /// Aucune règle d'économie ni nouvelle géographie ; le dessin réutilise MiniatureDuLieu.
    public sealed record LectureDeLaCoupe(IReadOnlyList<TerritoireDeLaCoupe> Territoires,
        int Bandes, int Observee, int Heros, PointDeNage PositionDuHeros, bool Inconnu)
    {
        public string CleDuDecor => string.Join("/", Territoires.Select(t => t.Id + ":" +
            (t.Miniature with { BandeDuHeros = null, BandeObservee = null }).Cle)) + "/" + Inconnu;
    }

    public static class CoupeDuRoyaume
    {
        public const int GAUCHE = -200;
        public const int DROITE = 424;
        public const int LARGEUR = (DROITE - GAUCHE) / MiniatureDuLieu.ECHELLE_X;
        public const int H = MiniatureDuLieu.HAUTEUR_D_UN_CREUX;
        public const int MARGE = MiniatureDuLieu.MARGE_HAUTE;

        public static LectureDeLaCoupe Lire(EtatJeu etat, int? observee, PointDeNage? heros = null)
        {
            var bandes = Math.Max(1, Math.Min(Constantes.NOMBRE_DE_PALIERS, etat.Cycle.PaliersOuverts));
            var fond = bandes - 1;
            var position = heros ?? new PointDeNage(Gabarits.X_DU_HEROS, -(fond + 0.5) * Gabarits.HAUTEUR_DE_BANDE);
            var bHeros = Math.Max(0, Math.Min(fond, (int)Math.Floor(-position.Y / Gabarits.HAUTEUR_DE_BANDE)));
            // Une position périmée après renaissance n'expose aucun repère dans l'inconnu.
            if (position.Y > 0 || position.Y <= -bandes * Gabarits.HAUTEUR_DE_BANDE)
                position = new PointDeNage(Gabarits.X_DU_HEROS, -(bHeros + 0.5) * Gabarits.HAUTEUR_DE_BANDE);
            var regardee = Math.Max(0, Math.Min(fond, observee ?? bHeros));
            var territoires = new List<TerritoireDeLaCoupe>();
            foreach (var lieu in Assises.Toutes)
            {
                if (lieu.IndexPremierPalier >= bandes) break;
                var miniature = MiniatureDuLieu.Lire(etat, lieu.Id, regardee, bHeros);
                miniature = miniature with
                {
                    Creux = miniature.Creux.Where(c => c.Ouvert).ToArray(),
                    Cavites = miniature.Cavites.Where(c => c.Bande < bandes).ToArray(),
                };
                territoires.Add(new TerritoireDeLaCoupe(lieu.Id, lieu.IndexPremierPalier, miniature));
            }
            return new LectureDeLaCoupe(territoires, bandes, regardee, bHeros, position, !Economie.ToutEstCreuse(etat));
        }

        public static int Hauteur(LectureDeLaCoupe l) => 2 * MARGE + (l.Bandes + (l.Inconnu ? 1 : 0)) * H;
        public static double X(double monde) => (monde - GAUCHE) / MiniatureDuLieu.ECHELLE_X;
        public static double Y(double monde) => MARGE - monde * H / Gabarits.HAUTEUR_DE_BANDE;
        public static double Milieu(int bande) => MARGE + (bande + 0.5) * H;

        /// Le clic ne découvre rien. Une cavité connue mais fermée mène à sa fiche, pas à une visite.
        public static CibleDeLaCoupe Sous(LectureDeLaCoupe l, double x, double y)
        {
            if (l == null || double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y)
                || x < 0 || x >= LARGEUR || y < MARGE || y >= MARGE + l.Bandes * H) return null;
            var bande = (int)((y - MARGE) / H);
            var territoire = l.Territoires.Last(t => t.PremiereBande <= bande);
            var xm = (int)(GAUCHE + x * MiniatureDuLieu.ECHELLE_X);
            var ym = (int)(-(y - MARGE) * Gabarits.HAUTEUR_DE_BANDE / H);
            foreach (var c in territoire.Miniature.Cavites)
            {
                if (c.Id != RegistreDesCavites.PASSAGE_DES_LOCHES || c.Bande != bande) continue;
                var centre = PassageDesLoches.Centre;
                if (xm > Puits.BordDroit(ym) && Math.Abs(xm - centre.X) <= PassageDesLoches.RAYON_X
                    && Math.Abs(ym - centre.Y) <= PassageDesLoches.RAYON_Y)
                    return new CibleDeLaCoupe(bande, c.Id, c.Ouverte);
            }
            var gauche = Puits.BordGauche(ym) - territoire.Miniature.Extension;
            if (xm < gauche || xm > Puits.BordDroit(ym)) return null;
            return new CibleDeLaCoupe(bande);
        }

        public static int[] Dessiner(LectureDeLaCoupe l)
        {
            var hauteur = Hauteur(l);
            var pixels = new int[LARGEUR * hauteur];
            foreach (var t in l.Territoires)
            {
                var miniature = MiniatureDuLieu.Dessiner(t.Miniature);
                var largeur = MiniatureDuLieu.Largeur(t.Id);
                var decalageX = (MiniatureDuLieu.Fenetre(t.Id).Gauche - GAUCHE) / MiniatureDuLieu.ECHELLE_X;
                var lignes = t.Miniature.Creux.Count * H;
                var y0 = MARGE + t.PremiereBande * H;
                var roche = MiniatureDuLieu.TeintesDe(t.Id).ParoiSombre;
                for (var y = 0; y < lignes; y++)
                {
                    for (var x = 0; x < LARGEUR; x++) pixels[(y0 + y) * LARGEUR + x] = roche;
                    Array.Copy(miniature, (MARGE + y) * largeur, pixels, (y0 + y) * LARGEUR + decalageX, largeur);
                }
                if (t.PremiereBande == 0)
                    Array.Copy(miniature, 0, pixels, 0, MARGE * LARGEUR);
            }
            var dernier = l.Territoires[l.Territoires.Count - 1];
            var bas = MiniatureDuLieu.TeintesDe(dernier.Id).ParoiSombre;
            for (var y = MARGE + l.Bandes * H; y < hauteur; y++)
                for (var x = 0; x < LARGEUR; x++) pixels[y * LARGEUR + x] = bas;
            return pixels;
        }
    }
}
