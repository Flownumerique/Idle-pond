namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — la pierre (2026-12-02, BACKEND lot 5, décisions D3 et D6 ; Codex §4, acte VII).
    ///
    /// Au fond de tout, sous la mer : la source. On l'atteint quand tout est creusé dans cette
    /// vie. Une offrande coûte un prix en mana ; le compte des offrandes fait avancer les actes VII
    /// à IX. Elle ne rend rien.
    ///
    /// Sans capacité (2026-12-22, spec §3.4) : le prix part de celui du palier sous le fond et
    /// monte de `PROGRESSION_DE_L_OFFRANDE` à chaque offrande. La pente des creux (×4,5) rendait la
    /// huitième hors d'atteinte : au fond, la production ne grandit presque plus d'une vie à
    /// l'autre (revue finale I3). Avec la capacité, c'était la mare pleine.
    /// </summary>
    public static class Pierre
    {
        /// Tout est creusé, jusqu'au dernier palier du jeu.
        public static bool Atteinte(EtatJeu etat) => etat.Cycle.PaliersOuverts >= Constantes.NOMBRE_DE_PALIERS;

        /// Le prix de la prochaine offrande.
        public static Decimal Prix(EtatJeu etat) =>
            Constantes.CONTENANCE_ACTIVE
                ? Economie.Contenance(etat)
                : Economie.CoutBaseDuPalier(Constantes.NOMBRE_DE_PALIERS)
                    .Mul(Decimal.Pow(Constantes.PROGRESSION_DE_L_OFFRANDE, etat.Permanent.Offrandes));

        /// La pierre est là, et de quoi payer l'offrande.
        public static bool PeutDedier(EtatJeu etat) => Atteinte(etat) && etat.Cycle.ManaCourant.Gte(Prix(etat));
    }
}
