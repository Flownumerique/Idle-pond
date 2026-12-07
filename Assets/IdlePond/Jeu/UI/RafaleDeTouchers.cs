using UnityEngine;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les touchers d'une rafale se disent en un seul chiffre (ticket #18, 2026-12-07) : dix
    /// « +0.1 » empilés sous le doigt ne se lisent pas, un « +1.0 » qui grandit, si. Un toucher
    /// rejoint la rafale en cours s'il suit le précédent de moins de `FENETRE_MS`, à moins de
    /// `RAYON_PX` de lui, et dit la même chose (mana, ou place à porter, mare pleine). Le total
    /// est la somme exacte des gains : regrouper ne change que l'affichage.
    /// </summary>
    public sealed class RafaleDeTouchers
    {
        public const long FENETRE_MS = 450;
        public const float RAYON_PX = 64f;

        bool enCours;
        long dernierMs;
        Vector2 dernierPoint;

        /// Ce que la rafale en cours a rapporté, toucher par toucher additionné.
        public GainDuToucher Total { get; private set; } = GainDuToucher.Rien;

        /// Ajoute un toucher. Vrai s'il rejoint la rafale en cours ; faux s'il en ouvre une.
        public bool Ajouter(GainDuToucher gain, long instantMs, Vector2 point)
        {
            var rejoint = enCours
                && instantMs - dernierMs <= FENETRE_MS
                && (point - dernierPoint).sqrMagnitude <= RAYON_PX * RAYON_PX
                && gain.Plein == Total.Plein;
            Total = rejoint
                ? new GainDuToucher(Total.Mana.Add(gain.Mana), Total.APorter.Add(gain.APorter), gain.Plein)
                : gain;
            enCours = true;
            dernierMs = instantMs;
            dernierPoint = point;
            return rejoint;
        }

        /// La rafale s'est éteinte (son chiffre s'est effacé) : le prochain toucher en ouvre une.
        public void Clore() => enCours = false;
    }
}
