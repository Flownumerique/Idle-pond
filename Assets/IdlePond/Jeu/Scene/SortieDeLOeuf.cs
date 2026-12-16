using System;
using System.Linq;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — la sortie de l'œuf à la renaissance (#140, validée le 2026-12-14 sur le prototype
    /// `outils/da/eclosion.py`) : l'œuf tremble, se fend en trois temps, la calotte se soulève,
    /// la tête paraît, la larve se déroule en ondulant pendant que la coquille se défait par
    /// trame, une silhouette de lumière brève (le corps seul, sans aura), puis l'alevin.
    ///
    /// Les images sont écrites par `eclosion.py --assets` dans `Art/Heros/renouveau/` sur une toile
    /// commune de `LARGEUR` × `HAUTEUR`, l'œuf posé à `BAS_DE_L_OEUF` du bas ; leurs durées sont
    /// ici. Les dernières images montrent l'alevin qui nage : le jeu y montre le VRAI corps (teinté
    /// de ses marques), dès `PREMIERE_IMAGE_DU_CORPS`. 4,4 s en tout ; en mouvement réduit, quatre
    /// images tenues, 2,9 s. Un toucher la passe.
    ///
    /// Au refuge bâti (variante validée : l'œuf posé sous l'arche), la même séquence se joue sous
    /// l'arche, puis l'alevin nage jusqu'à sa place pendant les images du corps.
    ///
    /// Pur : pas de Unity, pour être testé.
    /// </summary>
    public static class SortieDeLOeuf
    {
        public const int LARGEUR = 48;
        public const int HAUTEUR = 32;
        public const int BAS_DE_L_OEUF = 2;

        public static readonly int[] DUREES_MS =
        {
            500, 110, 100, 90, 80, 70, 60, 220, 220, 220, 240, 160, 160, 160,
            120, 120, 120, 120, 120, 120, 120, 160, 140, 220, 220, 220, 220,
        };
        public const int PREMIERE_IMAGE_DU_CORPS = 23;

        public static readonly int[] DUREES_REDUITES_MS = { 700, 600, 700, 900 };
        public const int PREMIERE_IMAGE_REDUITE_DU_CORPS = 3;

        /// Le trajet de l'alevin de l'arche à sa place (arbitrage de l'auteur du 16 décembre) : long
        /// la première fois qu'un refuge l'accueille, plus court ensuite. Aucun en mouvement réduit.
        public const double TRAJET_DE_LA_PREMIERE_SORTIE = 2.5;
        public const double TRAJET_DES_SORTIES_SUIVANTES = 1.5;

        /// La durée du trajet de l'alevin sous l'arche, en secondes ; 0 en mouvement réduit.
        public static double DureeDuTrajet(bool premiere, bool reduit) =>
            reduit ? 0 : premiere ? TRAJET_DE_LA_PREMIERE_SORTIE : TRAJET_DES_SORTIES_SUIVANTES;

        public static int NombreDImages(bool reduit) => (reduit ? DUREES_REDUITES_MS : DUREES_MS).Length;

        /// La durée de la séquence. `trajet` (> 0, sous l'arche) : l'alevin nage depuis l'apparition
        /// du corps jusqu'à sa place, et la séquence ne finit qu'à son arrivée ; sans trajet, elle
        /// finit avec ses images.
        public static double Duree(bool reduit, double trajet = 0)
        {
            if (!reduit && trajet > 0) return DebutDe(PREMIERE_IMAGE_DU_CORPS, false) + trajet;
            return (reduit ? DUREES_REDUITES_MS : DUREES_MS).Sum() / 1000.0;
        }

        /// Le début de l'image `i`, en secondes.
        public static double DebutDe(int i, bool reduit) =>
            (reduit ? DUREES_REDUITES_MS : DUREES_MS).Take(i).Sum() / 1000.0;

        public static bool EstFinie(double age, bool reduit, double trajet = 0) => age >= Duree(reduit, trajet);

        /// L'image de la séquence à cet âge, ou -1 quand c'est le corps qu'on voit (ses images
        /// à lui, ou la séquence finie).
        public static int ImageA(double age, bool reduit)
        {
            var durees = reduit ? DUREES_REDUITES_MS : DUREES_MS;
            var corps = reduit ? PREMIERE_IMAGE_REDUITE_DU_CORPS : PREMIERE_IMAGE_DU_CORPS;
            var ms = Math.Max(0, age) * 1000;
            for (var i = 0; i < durees.Length; i++)
            {
                if (ms < durees[i]) return i < corps ? i : -1;
                ms -= durees[i];
            }
            return -1;
        }

        /// <summary>
        /// Au refuge : la part du chemin de l'arche à sa place que l'alevin a nagée (0 sous l'arche,
        /// 1 à sa place). Il part quand le corps paraît et nage `trajet` secondes, en ralentissant
        /// (la fin de la séquence, `Duree(reduit, trajet)`, est son arrivée) ; en mouvement réduit,
        /// il est à sa place dès que le corps paraît.
        /// </summary>
        public static double PartDuChemin(double age, bool reduit, double trajet)
        {
            var depart = DebutDe(reduit ? PREMIERE_IMAGE_REDUITE_DU_CORPS : PREMIERE_IMAGE_DU_CORPS, reduit);
            if (age < depart) return 0;
            if (reduit || trajet <= 0) return 1;
            var t = Math.Min(1, (age - depart) / trajet);
            return 1 - (1 - t) * (1 - t);
        }
    }
}
