namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — la pierre (2026-12-02, BACKEND lot 5, décisions D3 et D6 ; Codex §4, acte VII).
    ///
    /// Au fond de tout, sous la mer : la source. On l'atteint quand tout est creusé dans cette
    /// vie. On y dédie la mare pleine, jusqu'à la contenance du moment ; le compte des offrandes
    /// fait avancer les actes VII à IX. Elle ne rend rien.
    /// </summary>
    public static class Pierre
    {
        /// Tout est creusé, jusqu'au dernier palier du jeu.
        public static bool Atteinte(EtatJeu etat) => etat.Cycle.PaliersOuverts >= Constantes.NOMBRE_DE_PALIERS;

        /// La pierre est là, et la mare est pleine.
        public static bool PeutDedier(EtatJeu etat) =>
            Atteinte(etat) && etat.Cycle.ManaCourant.Gte(Economie.Contenance(etat));
    }
}
