using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — la faune qu'on peut observer (#88, pilote validé le 2026-12-14). Observer, c'est
    /// toucher une bête dans la mare : sa fiche s'écrit au Carnet, une fois, pour toujours. Rien
    /// n'est rapporté : ni mana, ni Souffle, ni connaissance. Les identifiants sont ceux de la
    /// faune du Carnet (`Textes.TEXTES_DE_LA_FAUNE`) : ils entrent dans les saves, figés.
    ///
    /// Le pilote ne rend observables que les gerris-scribes de la Noue ; les autres bêtes
    /// gardent leur fiche d'avant, jusqu'à la suite du pilote.
    /// </summary>
    public static class Observations
    {
        public const string GERRIS = "gerris";

        /// Toute la faune du Carnet, dans son ordre : l'ordre des observations sauvegardées.
        public static IReadOnlyList<string> Faune => Textes.TEXTES_DE_LA_FAUNE.Select(f => f.Id).ToList();

        /// Celles qu'on observe en les touchant (le pilote).
        public static readonly IReadOnlyList<string> OBSERVABLES = new[] { GERRIS };

        public static bool EstObservable(string id) => id != null && OBSERVABLES.Contains(id);

        public static bool EstObservee(EtatJeu etat, string id) => etat.Permanent.FauneObservee.Contains(id);
    }
}
