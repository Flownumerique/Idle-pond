using System;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — la plongée après une descente (ticket #22 ; Codex, acte II) : le fond s'ouvre
    /// d'abord (`Puits.DUREE_DE_L_OUVERTURE`), puis l'alevin descend dans l'espace dégagé et la
    /// caméra le suit. Pur : un décalage en pixels au-dessus de sa place d'arrivée, selon l'âge.
    /// Jamais au chargement ni à la renaissance : seulement quand le nombre de bandes monte
    /// pendant qu'on regarde.
    /// </summary>
    public static class Plongee
    {
        /// Il attend que la roche ait presque fini de reculer : on voit le fond s'ouvrir.
        public const double ATTENTE = Puits.DUREE_DE_L_OUVERTURE * 0.7;
        public const double DUREE_DE_LA_DESCENTE = 1.1;
        public const double DUREE = ATTENTE + DUREE_DE_LA_DESCENTE;

        /// Le joueur reprend la main et les annonces paraissent après ceci, en millisecondes.
        public static long DureeMs => (long)Math.Ceiling(DUREE * 1000) + 200;

        /// Combien de pixels au-dessus de sa place il est encore, `age` secondes après la
        /// descente, pour une chute de `chute` pixels. Au pixel entier, adouci à l'arrivée.
        public static int Decalage(double age, int chute)
        {
            if (chute <= 0 || age >= DUREE) return 0;
            if (age < ATTENTE) return chute;
            var t = (age - ATTENTE) / DUREE_DE_LA_DESCENTE;
            var adouci = 1 - (1 - t) * (1 - t);
            return (int)Math.Round(chute * (1 - adouci));
        }

        /// Le décalage de la caméra : elle suit l'alevin, sans jamais remonter plus haut que
        /// d'où elle partait (`recul`, la différence entre l'ancien haut du champ et le nouveau).
        public static int DecalageDeLaCamera(double age, int chute, int recul) =>
            Math.Max(0, Math.Min(Decalage(age, chute), recul));
    }
}
