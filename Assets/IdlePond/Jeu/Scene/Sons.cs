using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.Scene
{
    /// Les effets sonores (spec du 2026-11-29). Le nom d'un effet est celui de son fichier.
    public enum Effet { Toucher, Roche, Percee, Seuil, Ralliement, Trouble, Renaissance }

    /// <summary>
    /// IdlePond — ce que le jeu fait entendre, pur et testé (spec du 2026-11-29). `JoueurDeSons`
    /// ne décide rien : il demande ici quel effet jouer, s'il peut le jouer, et à quelle hauteur.
    /// </summary>
    public static class Sons
    {
        /// L'effet d'un événement, ou null. La percée se reconnaît comme dans `Gerbes.De`.
        public static Effet? EffetDe(EvenementDeJeu e)
        {
            switch (e.Genre)
            {
                case GenreDEvenement.CreuxOuvert: return Lieux.OuvreUnLieu((int)e.Valeur) ? Effet.Percee : Effet.Roche;
                case GenreDEvenement.SeuilFranchi: return Effet.Seuil;
                case GenreDEvenement.EspeceConvaincue: return Effet.Ralliement;
                case GenreDEvenement.EauTroublee: return Effet.Trouble;
                case GenreDEvenement.Renaissance: return Effet.Renaissance;
                default: return null;
            }
        }

        public static string Nom(Effet effet) => effet switch
        {
            Effet.Toucher => "toucher",
            Effet.Roche => "roche",
            Effet.Percee => "percee",
            Effet.Seuil => "seuil",
            Effet.Ralliement => "ralliement",
            Effet.Trouble => "trouble",
            Effet.Renaissance => "renaissance",
            _ => throw new ArgumentOutOfRangeException(nameof(effet)),
        };

        public static string AmbianceDe(string assise) => "ambiance-" + assise;

        /// La voix à prendre pour un effet : la première libre ; toutes occupées, la plus
        /// ancienne (`ordre`, de la plus ancienne à la plus récente ; une voix absente de
        /// l'ordre n'a jamais servi).
        public static int VoixAPrendre(IReadOnlyList<bool> occupees, IReadOnlyList<int> ordre)
        {
            for (var i = 0; i < occupees.Count; i++) if (!occupees[i]) return i;
            return ordre.Count > 0 ? ordre[0] : 0;
        }

        /// Laquelle des deux ambiances prend un nouveau lieu : la moins forte, celle dont
        /// l'arrêt s'entend le moins (à égalité, la seconde).
        public static int LaPlusDiscrete(float niveau0, float niveau1) => niveau0 < niveau1 ? 0 : 1;

        /// La hauteur du `n`-ième toucher : ± 2 demi-tons, toujours la même pour un même `n`,
        /// pour qu'une rafale de touchers ne sonne pas comme une mitraillette.
        public static float HauteurDuToucher(int n)
        {
            var h = (uint)n * 2654435761u;
            h ^= h >> 16;
            var demiTons = (h % 401u) / 100.0 - 2.0;
            return (float)Math.Pow(2.0, demiTons / 12.0);
        }
    }

    /// <summary>
    /// Le plafond des effets : un verbe qui creuse trente creux d'un coup ne joue qu'un son de
    /// roche. Un même effet est refusé moins de `ECART` secondes après le précédent ; deux
    /// effets différents ne se gênent pas.
    /// </summary>
    public sealed class Limiteur
    {
        public const double ECART = 0.08;

        readonly Dictionary<Effet, double> derniers = new Dictionary<Effet, double>();

        public bool Autoriser(Effet effet, double instant)
        {
            if (derniers.TryGetValue(effet, out var dernier) && instant - dernier < ECART) return false;
            derniers[effet] = instant;
            return true;
        }
    }
}
