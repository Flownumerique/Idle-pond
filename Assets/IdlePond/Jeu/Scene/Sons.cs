using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// Les effets sonores (spec du 2026-11-29). Le nom d'un effet est celui de son fichier.
    /// Les six derniers sont les sons d'interface (#136, décision Q28 du 2026-12-09) : très
    /// discrets, sur leur propre source, et jamais pour un geste automatique.
    /// </summary>
    public enum Effet
    {
        Toucher, Roche, Percee, Seuil, Ralliement, Trouble, Renaissance,
        Ouverture, Fermeture, Selection, Achat, Indisponible, Important,
    }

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
                case GenreDEvenement.SeuilFranchi:
                case GenreDEvenement.TribuEvoluee: return Effet.Seuil;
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
            Effet.Ouverture => "ui-ouverture",
            Effet.Fermeture => "ui-fermeture",
            Effet.Selection => "ui-selection",
            Effet.Achat => "ui-achat",
            Effet.Indisponible => "ui-indisponible",
            Effet.Important => "ui-important",
            _ => throw new ArgumentOutOfRangeException(nameof(effet)),
        };

        /// <summary>
        /// Le son d'interface d'un événement (#136), ou null. Un achat ordinaire sonne « achat »,
        /// un achat ou une découverte importante « important » ; jamais un geste automatique (la
        /// main sûre, la sonde), et jamais ce qui a déjà son propre son de jeu (`EffetDe`) : un
        /// seuil sonne sa cloche, pas une cloche et un clic.
        /// </summary>
        public static Effet? EffetDInterface(EvenementDeJeu e)
        {
            if (e.Automatique || EffetDe(e) != null) return null;
            switch (e.Genre)
            {
                case GenreDEvenement.CransMontes:
                case GenreDEvenement.BonusAchete:
                case GenreDEvenement.AmeliorationAchetee:
                    return Effet.Achat;
                case GenreDEvenement.HerosGrandi:
                case GenreDEvenement.TechniqueApprise:
                case GenreDEvenement.SuccesObtenu:
                case GenreDEvenement.OffrandeFaite:
                case GenreDEvenement.AmenagementRealise:
                    return Effet.Important;
                default:
                    return null;
            }
        }

        /// Le son d'un tiroir qui change (#136) : rien ouvert → ouverture ; fermé → fermeture ;
        /// d'un tiroir à l'autre → sélection ; le même → rien.
        public static Effet? EffetDuTiroir(bool ouvertAvant, bool ouvertApres, bool memeTiroir)
        {
            if (memeTiroir) return null;
            if (!ouvertAvant) return ouvertApres ? Effet.Ouverture : (Effet?)null;
            return ouvertApres ? Effet.Selection : Effet.Fermeture;
        }

        /// Les sons d'interface, à part des sons de jeu : ils ne prennent pas de voix.
        public static bool EstDInterface(Effet effet) => effet >= Effet.Ouverture;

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

    /// <summary>
    /// Contre la fatigue des achats successifs (#136) : chaque son d'interface qui suit le
    /// précédent de moins de `FENETRE` secondes joue un cran plus bas, jusqu'à `PLANCHER` ;
    /// passé `ECART_MIN`, rien du tout. Une pause d'une fenêtre rend le volume entier.
    /// </summary>
    public sealed class RafaleDInterface
    {
        public const double FENETRE = 1.2;
        public const double ECART_MIN = 0.06;
        public const float CRAN = 0.8f;
        public const float PLANCHER = 0.35f;

        double dernier = double.NegativeInfinity;
        int rang;

        /// Le volume relatif (0 à 1) de ce son, 0 s'il ne joue pas.
        public float Volume(double instant)
        {
            var ecart = instant - dernier;
            if (ecart < ECART_MIN) return 0f;
            rang = ecart < FENETRE ? rang + 1 : 0;
            dernier = instant;
            var v = 1f;
            for (var i = 0; i < rang && v > PLANCHER; i++) v *= CRAN;
            return Math.Max(PLANCHER, v);
        }
    }
}
