using System;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La part d'un prix déjà réunie, de 0 à 1. Le rapport se calcule en `Decimal` : une
    /// réserve et un prix de 10⁴⁰⁰ ne tiennent pas dans un double, leur rapport si.
    /// </summary>
    public static class Progression
    {
        public static double Part(Decimal reserve, Decimal prix)
        {
            if (prix.Lte(0)) return 1;
            var part = reserve.Div(prix).ToNumber();
            return double.IsNaN(part) ? 0 : Math.Max(0, Math.Min(1, part));
        }
    }
}
