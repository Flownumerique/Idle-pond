using System.Collections.Generic;
using UnityEngine;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Où l'on en était dans chaque tiroir (tickets #26, #35 ; guide UI/UX V2 §3). Rouvrir
    /// Espèces après un tour dans l'œuf ramène à la même tribu, pas en haut de la liste.
    /// Un lien explicite vers une entrée (les réductions, la table de captation) repart du
    /// haut : il montre ce qu'il désigne. Un choix d'écran, gardé le temps de la séance.
    /// </summary>
    public sealed class MemoireDeDefilement
    {
        readonly Dictionary<Tiroir, Vector2> positions = new Dictionary<Tiroir, Vector2>();
        bool lienExplicite;

        /// Le tiroir qu'on quitte, et où il en était.
        public void Garder(Tiroir tiroir, Vector2 position)
        {
            if (tiroir == Tiroir.Aucun) return;
            positions[tiroir] = position;
        }

        /// Le prochain tiroir s'ouvre par un lien : il repart du haut, et sa position gardée
        /// est oubliée.
        public void ParUnLien() => lienExplicite = true;

        /// Où rouvrir `tiroir`. Consomme le lien explicite.
        public Vector2 Retrouver(Tiroir tiroir)
        {
            if (lienExplicite)
            {
                lienExplicite = false;
                positions.Remove(tiroir);
                return Vector2.zero;
            }
            return positions.TryGetValue(tiroir, out var position) ? position : Vector2.zero;
        }
    }
}
