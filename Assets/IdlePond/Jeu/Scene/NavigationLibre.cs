using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.Scene
{
    /// Coordonnées cosmétiques de séance ; aucune écriture dans l'état économique.
    public readonly struct PointDeNage
    {
        public double X { get; }
        public double Y { get; }
        public PointDeNage(double x, double y) { X = x; Y = y; }
    }

    /// Caméra indépendante : centre voulu conservé au redimensionnement des panneaux.
    public sealed class NavigationLibre
    {
        public double X { get; private set; }
        public double Y { get; private set; }
        public double CibleX { get; private set; }
        public double CibleY { get; private set; }
        public bool SuitLeHeros { get; private set; } = true;
        public double Zoom { get; private set; } = 1;
        public bool Initialisee { get; private set; }

        public void Poser(double x, double y, bool suivre = false, bool immediat = false)
        {
            CibleX = x;
            CibleY = y;
            SuitLeHeros = suivre;
            if (!Initialisee || immediat) { X = x; Y = y; }
            Initialisee = true;
        }

        public void Deplacer(double dx, double dy)
        {
            Poser(CibleX + dx, CibleY + dy, false, true);
        }

        public void Zoomer(double rapport)
        {
            if (double.IsNaN(rapport) || double.IsInfinity(rapport) || rapport <= 0) return;
            Zoom = Math.Max(0.1, Math.Min(4, Zoom * rapport));
        }

        public void ReglerLeZoom(double zoom) => Zoom = Math.Max(0.1, Math.Min(4, zoom));

        public ChampDeCamera Avancer(double dt, int largeur, int hauteur, int bandes, BordsDuDecor bords, bool reduit, int bandesDessinees = 0)
        {
            // Le centre reste dans l'eau ouverte ; un grand champ peut montrer la roche autour.
            var minX = bords.Gauche + Math.Min(largeur, bords.Largeur) / 2.0;
            var maxX = bords.Droite - Math.Min(largeur, bords.Largeur) / 2.0;
            var eau = Math.Max(1, bandes) * Gabarits.HAUTEUR_DE_BANDE;
            var roche = Math.Max(0, bandesDessinees - Math.Max(1, bandes)) * Gabarits.HAUTEUR_DE_BANDE;
            // La rive ne chasse jamais la dernière bande d'eau. Un champ plus haut que
            // la coupe part de la surface ; il ne centre pas la mare dans du ciel vide.
            var rive = Math.Max(0, Math.Min(roche, Math.Min(Cadrage.RIVE_DE_ROCHE, hauteur - Gabarits.HAUTEUR_DE_BANDE)));
            var maxY = -hauteur / 2.0;
            var minY = Math.Min(maxY, -eau - rive + hauteur / 2.0);
            // Borner le souhait au monde, pas à la taille du panneau : un menu qui réduit
            // le champ ne doit pas détruire la position voulue à sa fermeture.
            CibleX = Math.Max(bords.Gauche, Math.Min(bords.Droite, CibleX));
            CibleY = Math.Max(-(Math.Max(1, bandes) - 0.5) * Gabarits.HAUTEUR_DE_BANDE,
                Math.Min(-Gabarits.HAUTEUR_DE_BANDE / 2.0, CibleY));
            var viseX = Math.Max(minX, Math.Min(maxX, CibleX));
            var viseY = Math.Max(minY, Math.Min(maxY, CibleY));
            var part = reduit ? 1 : 1 - Math.Exp(-Math.Max(0, dt) * 10);
            X += (viseX - X) * part;
            Y += (viseY - Y) * part;
            X = Math.Max(minX, Math.Min(maxX, X));
            Y = Math.Max(minY, Math.Min(maxY, Y));
            return new ChampDeCamera((int)Math.Round(X - largeur / 2.0), (int)Math.Round(Y + hauteur / 2.0), largeur, hauteur);
        }
    }

    /// Trajet contemplatif, par le puits puis le passage local, jamais en diagonale dans la roche.
    /// Les destinations sont fournies par la scène depuis les accès réels. Pas de PRNG économique.
    public sealed class PromenadeDuHeros
    {
        readonly Queue<PointDeNage> chemin = new Queue<PointDeNage>();
        public PointDeNage Position { get; private set; }
        public bool EnRoute => chemin.Count > 0;
        public bool Initialisee { get; private set; }
        public const double VITESSE = 36;
        public int Bande => Math.Max(0, (int)Math.Floor(-Position.Y / Gabarits.HAUTEUR_DE_BANDE));

        public void Replacer(PointDeNage point)
        {
            chemin.Clear();
            Position = point;
            Initialisee = true;
        }

        public void Rejoindre(PointDeNage destination, double axeDuPuits)
        {
            chemin.Clear();
            // Chaque extension se rejoint par le creux d'où elle s'ouvre.
            chemin.Enqueue(new PointDeNage(axeDuPuits, Position.Y));
            chemin.Enqueue(new PointDeNage(axeDuPuits, destination.Y));
            chemin.Enqueue(destination);
        }

        public void Avancer(double dt)
        {
            // Pas de rattrapage de l'absence ni de téléportation après une image suspendue.
            var reste = Math.Min(0.1, Math.Max(0, dt)) * VITESSE;
            while (chemin.Count > 0)
            {
                var cible = chemin.Peek();
                var dx = cible.X - Position.X;
                var dy = cible.Y - Position.Y;
                var distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > reste + 1e-8)
                {
                    Position = new PointDeNage(Position.X + dx / distance * reste, Position.Y + dy / distance * reste);
                    return;
                }
                Position = cible;
                reste -= distance;
                chemin.Dequeue();
            }
        }
    }
}
