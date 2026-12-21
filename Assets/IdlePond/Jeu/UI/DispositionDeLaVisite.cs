using System;

namespace IdlePond.Jeu.UI
{
    /// Géométrie en unités du panneau, sans moteur ni état économique.
    public sealed record RectangleDeLaVisite(double X, double Y, double Largeur, double Hauteur)
    {
        public double Droite => X + Largeur;
        public double Bas => Y + Hauteur;
    }

    public static class DispositionDeLaVisite
    {
        /// Le bloc reste dans la scène réellement visible. À droite des informations si la
        /// largeur minimale tient ; sinon dessous. Le défilement prend la hauteur restante.
        public static RectangleDeLaVisite Placer(RectangleDeLaVisite scene, RectangleDeLaVisite informations,
            double largeurVoulue, double largeurMinimale, double marge, double basDisponible)
        {
            static double Positif(double n) => double.IsNaN(n) || double.IsInfinity(n) ? 0 : Math.Max(0, n);
            marge = Math.Min(Positif(marge), Math.Min(Positif(scene.Largeur), Positif(scene.Hauteur)) / 2);
            var largeur = Math.Min(Positif(largeurVoulue), Math.Max(0, scene.Largeur - 2 * marge));
            var haut = scene.Y + marge;
            if (informations != null && informations.Largeur > 0 && informations.Hauteur > 0
                && informations.Bas > haut && informations.Y < scene.Bas
                && informations.X < scene.Droite && informations.Droite > scene.X)
            {
                var aDroite = scene.Droite - informations.Droite - 2 * marge;
                if (aDroite >= Positif(largeurMinimale)) largeur = Math.Min(largeur, aDroite);
                else if (scene.Droite - marge - largeur < informations.Droite + marge)
                    haut = Math.Max(haut, informations.Bas + marge);
            }
            var bas = Math.Max(scene.Y, Math.Min(scene.Bas - marge, basDisponible - marge));
            haut = Math.Min(haut, scene.Bas);
            return new RectangleDeLaVisite(scene.Droite - marge - largeur, haut, largeur, Math.Max(0, bas - haut));
        }
    }
}
