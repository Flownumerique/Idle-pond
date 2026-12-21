using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.UI
{
    /// Reconnaît un appui immobile au relâchement, sans moteur ni commande de partie.
    /// Un glissement ou plusieurs doigts annulent la sélection jusqu'à la fin du geste.
    public sealed class SelectionSurUneCarte
    {
        readonly HashSet<int> doigts = new HashSet<int>();
        readonly double seuilCarre;
        int premier;
        double departX;
        double departY;
        bool annule;

        public SelectionSurUneCarte(double seuil)
        {
            if (!Valide(seuil) || seuil <= 0 || !Valide(seuil * seuil)) throw new ArgumentOutOfRangeException(nameof(seuil));
            seuilCarre = seuil * seuil;
        }

        static bool Valide(double n) => !double.IsNaN(n) && !double.IsInfinity(n);

        public void Appuyer(int doigt, double x, double y)
        {
            // Un nouveau Down remplace un Up absorbé par le ScrollView pour ce pointeur.
            doigts.Remove(doigt);
            if (doigts.Count == 0)
            {
                premier = doigt;
                departX = x;
                departY = y;
                annule = !Valide(x) || !Valide(y);
            }
            else annule = true;
            doigts.Add(doigt);
        }

        public void Deplacer(int doigt, double x, double y)
        {
            if (!doigts.Contains(doigt) || doigt != premier) return;
            var dx = x - departX;
            var dy = y - departY;
            if (!Valide(x) || !Valide(y) || dx * dx + dy * dy >= seuilCarre) annule = true;
        }

        public bool Relacher(int doigt, double x, double y)
        {
            if (!doigts.Contains(doigt)) return false;
            // Certains appareils n'envoient pas de dernier déplacement avant le relâchement.
            Deplacer(doigt, x, y);
            var choisi = doigts.Count == 1 && doigt == premier && !annule;
            doigts.Remove(doigt);
            return choisi;
        }

        public void Annuler()
        {
            doigts.Clear();
            annule = true;
        }
    }
}
