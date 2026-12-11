using System;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// Le premier retour à La Noue (#77) : les vairons s'engagent sous les racines et descendent
    /// vers le refuge, par le passage que le joueur a ouvert. Le représentant ouvre la marche, la
    /// troupe suit à la file, chacun disparaît en passant l'arche. Une seule fois : c'est
    /// `PremierRetourALaNoue` qui décide de le lancer (et le consigne).
    ///
    /// En mouvement réduit, personne ne nage : les vairons sont posés le long du chemin, de la
    /// berge à l'arche, le temps de la scène — leur disposition dit où ils vont.
    ///
    /// Pur et déterministe : une position se calcule à partir du numéro dans la file et du temps.
    /// Rien ne touche la partie.
    /// </summary>
    public sealed class Cortege
    {
        /// Le trajet d'un vairon, de la berge à l'arche.
        public const double DUREE_DU_TRAJET_S = 7.0;
        /// L'écart entre deux vairons de la file.
        public const double ECART_S = 0.35;
        /// Le représentant et cinq de sa troupe : assez pour lire une file, pas un défilé.
        public const int DANS_LA_FILE = 6;
        /// En mouvement réduit, le temps que la file reste posée le long du chemin.
        public const double DUREE_IMMOBILE_S = 8.0;

        public double Debut { get; }
        public bool Immobile { get; }

        public Cortege(double debut, bool immobile)
        {
            Debut = debut;
            Immobile = immobile;
        }

        /// La berge, sous les racines de la Noue : à gauche, au milieu de la première bande.
        public static Pixel Depart => new Pixel(70, -Gabarits.HAUTEUR_DE_BANDE / 2);

        /// Le seuil de l'arche tenue (#74), au fond de la Noue, dans la paroi droite.
        public static Pixel Arrivee => NoueElargie.MesureDeLArcheTenue.Seuil;

        public double Fin => Debut + (Immobile ? DUREE_IMMOBILE_S : DUREE_DU_TRAJET_S + ECART_S * (DANS_LA_FILE - 1));

        public bool EstFini(double instant) => instant >= Fin;

        /// <summary>
        /// Où est le `rang`-ième de la file (0 : le représentant) à cet instant : le milieu de son
        /// corps en pixels de la scène, et s'il nage vers la droite. Null s'il n'est pas de la file,
        /// s'il est déjà passé sous l'arche, ou si la scène est finie.
        /// </summary>
        public (Pixel Milieu, bool VersLaDroite)? Position(int rang, double instant)
        {
            if (rang < 0 || rang >= DANS_LA_FILE || EstFini(instant)) return null;
            double s;
            // Immobile, la tête est la plus proche de l'arche, comme quand la file nage.
            if (Immobile) s = (DANS_LA_FILE - rang) / (double)(DANS_LA_FILE + 1);
            else
            {
                s = (instant - Debut - rang * ECART_S) / DUREE_DU_TRAJET_S;
                if (s >= 1) return null;
                s = Math.Max(0, s);
                // Un départ doux, une arrivée qui s'engage : pas de vitesse constante mécanique.
                s = s * s * (3 - 2 * s);
            }
            var (x, y) = Point(s);
            var (x2, _) = Point(Math.Min(1, s + 0.01));
            return (new Pixel((int)Math.Round(x), (int)Math.Round(y)), x2 >= x);
        }

        /// <summary>
        /// Le chemin : une courbe de Bézier quadratique de la berge à l'arche, dont le point de
        /// contrôle est au-dessus de l'arche et à hauteur de la berge — le banc longe d'abord la
        /// berge vers la droite, puis plonge le long de la paroi jusqu'au refuge.
        /// </summary>
        public static (double X, double Y) Point(double s)
        {
            var a = Depart;
            var b = Arrivee;
            var cx = b.X - 30.0;
            var cy = (double)a.Y;
            var u = 1 - s;
            return (u * u * a.X + 2 * u * s * cx + s * s * b.X,
                    u * u * a.Y + 2 * u * s * cy + s * s * b.Y);
        }
    }
}
