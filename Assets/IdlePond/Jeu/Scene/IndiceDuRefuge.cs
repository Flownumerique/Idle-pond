using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// L'indice du glissement vers le refuge (2026-12-16, arbitrage de l'auteur, point 5). En
    /// portrait, l'arche est hors champ à droite au cadrage d'arrivée du lieu et rien ne dit
    /// qu'on peut glisser. Tant que le refuge est découvert et hors champ : une lueur tramée au
    /// bord droit et quelques grains de Sève. À la première découverte : un léger mouvement de
    /// caméra qui le montre, une seule fois. La première visite voulue (le joueur a lui-même glissé
    /// jusqu'à l'arche) éteint l'indice pour de bon. Ni bouton ni flèche.
    ///
    /// Pur et testé : les décisions ici, la mise en scène dans `SceneDeLaMare.Indice.cs`. Les deux
    /// mises en scène consignées sont silencieuses (`MisesEnScene.EstAnnoncee`).
    /// </summary>
    public static class IndiceDuRefuge
    {
        /// Le temps de la caméra qui va vers l'arche, s'y tient, puis revient (secondes).
        public const double ALLER_S = 1.6;
        public const double TENIR_S = 1.0;
        public const double RETOUR_S = 1.6;
        public static double DureeDuMouvement => ALLER_S + TENIR_S + RETOUR_S;

        /// L'écart entre deux gerbes de l'indice, plus court que leur durée : la lueur ne s'éteint
        /// jamais entre deux.
        public const double PERIODE_S = 1.8;

        /// L'arche tient-elle entière dans le champ qui commence en `gauche`, large de `largeur` ?
        /// `xArche` et `demiLargeur` : le milieu et la demi-largeur de la cavité du refuge.
        public static bool EnVue(int gauche, int largeur, int xArche, int demiLargeur) =>
            gauche <= xArche - demiLargeur && gauche + largeur >= xArche + demiLargeur;

        public static bool DejaVisite(EtatJeu etat) => etat.Permanent.ScenesJouees.Contains(MisesEnScene.PREMIERE_VISITE_DU_REFUGE);

        public static bool DejaMontre(EtatJeu etat) => etat.Permanent.ScenesJouees.Contains(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE);

        /// L'indice (lueur et Sève) se voit : `decouvert` (le refuge a des égarés), hors du champ, et le joueur
        /// n'est pas encore allé le voir de lui-même.
        public static bool Visible(EtatJeu etat, bool decouvert, bool enVue) =>
            decouvert && !enVue && !DejaVisite(etat);

        /// Le joueur vient de rejoindre l'arche de lui-même : la visite se consigne. `enVue` se
        /// mesure sur le cadrage du joueur, jamais sur le mouvement automatique de la caméra.
        public static bool VisiteVoulue(EtatJeu etat, bool decouvert, bool enVue) =>
            decouvert && enVue && !DejaVisite(etat);

        /// La caméra va-t-elle montrer le refuge ? Une fois, à sa première découverte, hors champ ;
        /// jamais en mouvement réduit (rien n'est consigné alors : la scène n'a pas été jouée).
        public static bool MontrerLeRefuge(EtatJeu etat, bool decouvert, bool enVue, bool mouvementReduit) =>
            !mouvementReduit && decouvert && !enVue && !DejaMontre(etat) && !DejaVisite(etat);

        /// La part du chemin vers l'arche à l'instant `t` du mouvement : de 0 à 1 (doucement),
        /// tenue, puis de 1 à 0. Hors de la durée du mouvement : 0.
        public static double Avancement(double t)
        {
            if (t <= 0 || t >= DureeDuMouvement) return 0;
            if (t < ALLER_S) return Doux(t / ALLER_S);
            if (t < ALLER_S + TENIR_S) return 1;
            return Doux(1 - (t - ALLER_S - TENIR_S) / RETOUR_S);
        }

        static double Doux(double x) => x * x * (3 - 2 * x);

        /// Le décalage de la caméra à l'instant `t`, `cible` étant celui qui montre l'arche.
        public static int Decalage(double t, int cible) => (int)Math.Round(cible * Avancement(t));
    }
}
