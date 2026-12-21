using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les icônes du dock, en pixel art (spec du 2026-10-07, §2). Des grilles de 12 × 12 :
    /// `#` est un pixel plein, `.` un pixel vide. Écrites en données plutôt que livrées en
    /// image : elles se relisent ici, se dessinent dans la couleur du texte (le bouton actif
    /// change de couleur sans seconde image), et ne demandent aucun paquet.
    /// </summary>
    public static class Icones
    {
        public const int COTE = 12;

        public static readonly string[] TOI =
        {
            "............",
            "............",
            "...#####....",
            ".#########.#",
            "##.#######.#",
            "###########.",
            "###########.",
            ".#########.#",
            "...#####...#",
            "............",
            "............",
            "............",
        };

        public static readonly string[] ESPECES =
        {
            "............",
            ".###.#......",
            "#####.......",
            ".###.#......",
            "............",
            "......###.#.",
            ".....#####..",
            "......###.#.",
            "............",
            ".###.#......",
            "#####.......",
            ".###.#......",
        };

        /// Le trophée du Journal.
        public static readonly string[] JOURNAL =
        {
            "............",
            ".##########.",
            "#.########.#",
            "#.########.#",
            ".#.######.#.",
            "...######...",
            "....####....",
            ".....##.....",
            ".....##.....",
            "....####....",
            "...######...",
            "............",
        };

        /// Le cadenas des lieux et des espèces qu'on n'atteint pas encore.
        public static readonly string[] CADENAS =
        {
            "............",
            "....####....",
            "...#....#...",
            "...#....#...",
            "...#....#...",
            "..########..",
            "..########..",
            "..###..###..",
            "..###..###..",
            "..########..",
            "..########..",
            "............",
        };

        public static readonly string[] OEUF =
        {
            "............",
            ".....##.....",
            "....####....",
            "...######...",
            "...######...",
            "..########..",
            "..########..",
            "..########..",
            "..########..",
            "...######...",
            "....####....",
            "............",
        };

        /// La croix du tiroir : hors du dock, donc hors de `Toutes`.
        public static readonly string[] CROIX =
        {
            "............",
            "............",
            "..##....##..",
            "...##..##...",
            "....####....",
            ".....##.....",
            "....####....",
            "...##..##...",
            "..##....##..",
            "............",
            "............",
            "............",
        };

        /// Le volet (#26) : l'agrandir — en paysage, la flèche tourne vers la mare.
        public static readonly string[] AGRANDIR =
        {
            "............",
            "............",
            "............",
            ".....##.....",
            "....####....",
            "...##..##...",
            "..##....##..",
            ".##......##.",
            "............",
            "............",
            "............",
            "............",
        };

        /// … le réduire.
        public static readonly string[] REDUIRE =
        {
            "............",
            "............",
            "............",
            "............",
            ".##......##.",
            "..##....##..",
            "...##..##...",
            "....####....",
            ".....##.....",
            "............",
            "............",
            "............",
        };

        /// … l'épingler, au PC.
        public static readonly string[] EPINGLE =
        {
            "............",
            "...######...",
            "....####....",
            "....####....",
            "....####....",
            "...######...",
            "..########..",
            ".....##.....",
            ".....##.....",
            ".....##.....",
            ".....##.....",
            "............",
        };

        /// … le menu de disposition : trois points.
        public static readonly string[] POINTS =
        {
            "............",
            "............",
            "............",
            "............",
            "............",
            ".##..##..##.",
            ".##..##..##.",
            "............",
            "............",
            "............",
            "............",
            "............",
        };

        /// … le replier en bande, au PC.
        public static readonly string[] REPLIER =
        {
            "............",
            ".##.........",
            ".##.....#...",
            ".##......#..",
            ".##.......#.",
            ".##.########",
            ".##.......#.",
            ".##......#..",
            ".##.....#...",
            ".##.........",
            "............",
            "............",
        };

        /* ─── Les lieux (panneau Mare refait, 2026-12-21) : une icône et une couleur chacun ─── */
        /// Un roseau, pour noue.
        public static readonly string[] LIEU_NOUE =
        {
            "............",
            "....#.......",
            "....#...#...",
            "...##...#...",
            "...#...##...",
            "...#...#....",
            "..##...#..#.",
            "..#...##..#.",
            "..#...#..##.",
            ".##..##..#..",
            "############",
            ".##########.",
        };

        /// Un galet, pour gour.
        public static readonly string[] LIEU_GOUR =
        {
            "............",
            "............",
            "....####....",
            "..##.#####..",
            ".##..######.",
            ".##########.",
            "############",
            "############",
            ".##########.",
            "..########..",
            "............",
            "............",
        };

        /// Un éclat, pour aven.
        public static readonly string[] LIEU_AVEN =
        {
            ".....##.....",
            "....####....",
            "....####....",
            "...######...",
            "...##.###...",
            "..###.####..",
            "..###.####..",
            "...######...",
            "...######...",
            "....####....",
            ".....##.....",
            "............",
        };

        /// Un flocon, pour fosse.
        public static readonly string[] LIEU_FOSSE =
        {
            "......#.....",
            "...#..#..#..",
            "....#.#.#...",
            ".....###....",
            ".##########.",
            ".....###....",
            "....#.#.#...",
            "...#..#..#..",
            "......#.....",
            "............",
            "............",
            "............",
        };

        /// Une braise, pour faille.
        public static readonly string[] LIEU_FAILLE =
        {
            ".....#......",
            ".....##.....",
            "....###.....",
            "....####....",
            "...#####.#..",
            "...######...",
            "..###..###..",
            "..##....##..",
            "..##....##..",
            "...##..##...",
            "....####....",
            "............",
        };

        /// Un cube de sel, pour saumure.
        public static readonly string[] LIEU_SAUMURE =
        {
            ".....##.....",
            "...##..##...",
            ".##......##.",
            ".####..####.",
            ".#..####..#.",
            ".#....#...#.",
            ".#....#...#.",
            ".#....#...#.",
            ".##...#..##.",
            "...##.#.##..",
            ".....##.....",
            "............",
        };

        /// L'icône du lieu d'une tribu ou d'une amélioration ; un lieu inconnu garde celle des espèces.
        public static string[] DuLieu(string assise) => assise switch
        {
            "noue" => LIEU_NOUE,
            "gour" => LIEU_GOUR,
            "aven" => LIEU_AVEN,
            "fosse" => LIEU_FOSSE,
            "faille" => LIEU_FAILLE,
            "saumure" => LIEU_SAUMURE,
            _ => ESPECES,
        };

        /// La couleur de l'icône d'un lieu (maquette validée le 2026-12-21), distincte en clarté aussi.
        public static UnityEngine.Color CouleurDuLieu(string assise) => assise switch
        {
            "noue" => new UnityEngine.Color(143f / 255f, 209f / 255f, 143f / 255f),
            "gour" => new UnityEngine.Color(143f / 255f, 179f / 255f, 201f / 255f),
            "aven" => new UnityEngine.Color(111f / 255f, 224f / 255f, 207f / 255f),
            "fosse" => new UnityEngine.Color(214f / 255f, 236f / 255f, 247f / 255f),
            "faille" => new UnityEngine.Color(240f / 255f, 151f / 255f, 90f / 255f),
            "saumure" => new UnityEngine.Color(231f / 255f, 185f / 255f, 196f / 255f),
            _ => new UnityEngine.Color(159f / 255f, 184f / 255f, 177f / 255f),
        };

        /// La goutte du mana, devant son chiffre dans la barre du haut.
        public static readonly string[] GOUTTE =
        {
            "............",
            ".....##.....",
            ".....##.....",
            "....####....",
            "....####....",
            "...######...",
            "..###.####..",
            "..##.#####..",
            "..########..",
            "...######...",
            "....####....",
            "............",
        };

        /// L'étincelle du Souffle, dans sa pastille.
        public static readonly string[] ETINCELLE =
        {
            "............",
            ".....##.....",
            ".....##.....",
            "....####....",
            "..########..",
            "############",
            "############",
            "..########..",
            "....####....",
            ".....##.....",
            ".....##.....",
            "............",
        };

        /// La roue des réglages, à droite de la barre : hors du dock, donc hors de `Toutes`.
        public static readonly string[] ENGRENAGE =
        {
            ".....##.....",
            "..#.####.#..",
            ".##########.",
            "..###..###..",
            ".###....###.",
            "####....####",
            "####....####",
            ".###....###.",
            "..###..###..",
            ".##########.",
            "..#.####.#..",
            ".....##.....",
        };

        /// Explorer (navigation du 2026-12-08) : une boussole.
        public static readonly string[] BOUSSOLE =
        {
            "....####....",
            "..##....##..",
            ".#...#....#.",
            ".#..###...#.",
            "#...###....#",
            "#..#####...#",
            "#...#.#....#",
            "#....#.....#",
            ".#...#....#.",
            ".#........#.",
            "..##....##..",
            "....####....",
        };

        /// Revue #66 / #55 : les réglages rapides du menu portent un pictogramme ET leur état écrit.
        public static readonly string[] HAUT_PARLEUR =
        {
            "............",
            "......#.....",
            ".....##..#..",
            "....###...#.",
            "#######.#..#",
            "#######..#.#",
            "#######..#.#",
            "#######.#..#",
            "....###...#.",
            ".....##..#..",
            "......#.....",
            "............",
        };

        public static readonly string[] PILE =
        {
            "............",
            "....####....",
            "..########..",
            "..#......#..",
            "..#......#..",
            "..#.####.#..",
            "..#.####.#..",
            "..#.####.#..",
            "..#.####.#..",
            "..#......#..",
            "..########..",
            "............",
        };

        public static readonly string[] VIBREUR =
        {
            "............",
            "...######...",
            "...#....#...",
            "#..#....#..#",
            "#..#....#..#",
            ".#.#....#.#.",
            ".#.#....#.#.",
            "#..#....#..#",
            "#..#....#..#",
            "...#.##.#...",
            "...######...",
            "............",
        };

        /// La clef de l'onglet « Débloquer » (spec du 2026-10-10).
        public static readonly string[] DEBLOQUER =
        {
            "............",
            "............",
            "............",
            "..####......",
            ".##..##.....",
            ".#....#.....",
            ".##..#######",
            "..####...#.#",
            ".........#.#",
            "............",
            "............",
            "............",
        };

        /// Un bonus qui baisse un coût : la flèche qui descend vers le sol.
        public static readonly string[] BAISSE =
        {
            "............",
            ".....##.....",
            ".....##.....",
            ".....##.....",
            ".....##.....",
            "..########..",
            "...######...",
            "....####....",
            ".....##.....",
            "............",
            ".##########.",
            "............",
        };

        /// Un bonus qui allonge l'absence comptée : le sablier.
        public static readonly string[] SABLIER =
        {
            "............",
            "..########..",
            "...#....#...",
            "...##..##...",
            "....####....",
            ".....##.....",
            ".....##.....",
            "....#..#....",
            "...#....#...",
            "...######...",
            "..########..",
            "............",
        };

        /// Relique de la Noue : le galet chantant, une onde gravée (dessin provisoire).
        public static readonly string[] RELIQUE_NOUE_1 =
        {
            "............",
            "...######...",
            "..########..",
            ".##########.",
            "############",
            "##.##..##.##",
            "############",
            ".##########.",
            "..########..",
            "...######...",
            "............",
            "............",
        };

        /// Relique de la Noue : la plume de héron (dessin provisoire).
        public static readonly string[] RELIQUE_NOUE_2 =
        {
            "..........##",
            ".........###",
            "........####",
            ".......#####",
            "......#####.",
            ".....#####..",
            "....#####...",
            "...#####....",
            "..###.......",
            ".#.#........",
            "#..#........",
            "............",
        };

        /// Relique d'exploit de la Noue : la graine de nénuphar (dessin provisoire).
        public static readonly string[] RELIQUE_NOUE_EXPLOIT =
        {
            "............",
            "..########..",
            ".##########.",
            ".#.##.##.##.",
            ".##########.",
            ".#.##.##.##.",
            ".##########.",
            "..########..",
            "....####....",
            ".....##.....",
            ".....##.....",
            "....####....",
        };

        /// Relique du Gour : l'écaille de cristal, taillée en facettes (dessin provisoire).
        public static readonly string[] RELIQUE_GOUR_1 =
        {
            ".....##.....",
            "....####....",
            "...######...",
            "..###..###..",
            ".###.##.###.",
            "####.##.####",
            ".###.##.###.",
            "..###..###..",
            "...######...",
            "....####....",
            ".....##.....",
            "............",
        };

        /// Relique du Gour : une dent (dessin provisoire).
        public static readonly string[] RELIQUE_GOUR_2 =
        {
            "............",
            "..########..",
            ".##########.",
            ".##########.",
            ".##########.",
            ".##########.",
            "..########..",
            "..###..###..",
            "..###..###..",
            "..##....##..",
            "..##....##..",
            "...#....#...",
        };

        /// Relique d'exploit du Gour : la vasque de pierre (dessin provisoire).
        public static readonly string[] RELIQUE_GOUR_EXPLOIT =
        {
            "............",
            ".....##.....",
            "....####....",
            "############",
            "############",
            ".##########.",
            ".##########.",
            "..########..",
            "....####....",
            ".....##.....",
            "...######...",
            "..########..",
        };

        /// Relique de l'Aven : l'ammonite qui luit, sa spirale (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_AVEN_1 =
        {
            "............",
            "...######...",
            "..##....##..",
            ".##..##..##.",
            ".#..#..#..#.",
            ".#..#.##..#.",
            ".#..#.....#.",
            ".##..####.#.",
            "..##.....##.",
            "...#######..",
            "............",
            "............",
        };

        /// Relique de l'Aven : le verre de foudre, une fulgurite en zigzag (dessin provisoire).
        public static readonly string[] RELIQUE_AVEN_2 =
        {
            "......###...",
            ".....###....",
            "....###.....",
            "...######...",
            ".....###....",
            "....###.....",
            "...###......",
            "..#######...",
            "....###.....",
            "...###......",
            "..##........",
            ".#..........",
        };

        /// Relique d'exploit de l'Aven : la constellation figée (dessin provisoire).
        public static readonly string[] RELIQUE_AVEN_EXPLOIT =
        {
            "..#.........",
            ".###......#.",
            "..#......###",
            "..#.......#.",
            "...#.....#..",
            "....#.##....",
            ".....###....",
            "....#.#.....",
            "...#...#....",
            "..#.....#...",
            ".###...###..",
            "..#.....#...",
        };

        /// Relique : le cristal de givre (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_FOSSE_1 =
        {
            ".....##.....",
            "....#..#....",
            "...#.##.#...",
            "..#..##..#..",
            ".#...##...#.",
            "#####..#####",
            "#####..#####",
            ".#...##...#.",
            "..#..##..#..",
            "...#.##.#...",
            "....#..#....",
            ".....##.....",
        };

        /// Relique : l'écaille de quartz (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_FOSSE_2 =
        {
            "............",
            "...######...",
            "..#......#..",
            ".#..####..#.",
            ".#.#....#.#.",
            ".#.#.##.#.#.",
            ".#.#.##.#.#.",
            ".#.#....#.#.",
            ".#..####..#.",
            "..#......#..",
            "...######...",
            "............",
        };

        /// Relique : la cité taillée (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_FOSSE_EXPLOIT =
        {
            ".....#......",
            "....###.....",
            "....###..#..",
            ".#..###.###.",
            "###.###.###.",
            "###.#######.",
            "###########.",
            "###########.",
            "##.##.##.##.",
            "##.##.##.##.",
            "############",
            "############",
        };

        /// Relique : la pierre de lave (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_FAILLE_1 =
        {
            "............",
            "....####....",
            "..########..",
            ".###.##.###.",
            ".##.####.##.",
            "####.##.####",
            "###.####.###",
            ".##########.",
            ".#.######.#.",
            "..########..",
            "....####....",
            "............",
        };

        /// Relique : la coque de boue cuite (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_FAILLE_2 =
        {
            "............",
            "....####....",
            "...#....#...",
            "..#......#..",
            ".#........#.",
            ".#........#.",
            ".#........#.",
            "..#......#..",
            "...#.##.#...",
            "....#..#....",
            "............",
            "............",
        };

        /// Relique : la braise éternelle (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_FAILLE_EXPLOIT =
        {
            ".....#......",
            "....##......",
            "....###.....",
            "...####..#..",
            "..#####.##..",
            "..########..",
            ".##########.",
            ".####..####.",
            ".###....###.",
            "..##....##..",
            "...######...",
            "............",
        };

        /// Relique : le cube de sel (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_SAUMURE_1 =
        {
            "............",
            "....######..",
            "...#.....##.",
            "..#.....#.#.",
            ".########..#",
            ".#......#..#",
            ".#......#..#",
            ".#......#.#.",
            ".#......##..",
            ".########...",
            "............",
            "............",
        };

        /// Relique : l'écaille de cœlacanthe (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_SAUMURE_2 =
        {
            "............",
            "....####....",
            "..##....##..",
            ".#..#..#..#.",
            "#....##....#",
            "#...#..#...#",
            "#..#....#..#",
            ".##......##.",
            "..#......#..",
            "...#....#...",
            "....####....",
            "............",
        };

        /// Relique : la statue de sel (dessin provisoire, 2026-12-01).
        public static readonly string[] RELIQUE_SAUMURE_EXPLOIT =
        {
            ".....##.....",
            "....####....",
            "....####....",
            ".....##.....",
            "...######...",
            "..#.####.#..",
            "..#.####.#..",
            "....####....",
            "....#..#....",
            "....#..#....",
            "...##..##...",
            "..########..",
        };

        /// L'icône d'une relique ; l'étincelle pour un id qu'on ne connaît pas.
        public static string[] DeLaRelique(string reliqueId)
        {
            switch (reliqueId)
            {
                case "relique-noue-1": return RELIQUE_NOUE_1;
                case "relique-noue-2": return RELIQUE_NOUE_2;
                case "relique-noue-exploit": return RELIQUE_NOUE_EXPLOIT;
                case "relique-gour-1": return RELIQUE_GOUR_1;
                case "relique-gour-2": return RELIQUE_GOUR_2;
                case "relique-gour-exploit": return RELIQUE_GOUR_EXPLOIT;
                case "relique-aven-1": return RELIQUE_AVEN_1;
                case "relique-aven-2": return RELIQUE_AVEN_2;
                case "relique-aven-exploit": return RELIQUE_AVEN_EXPLOIT;
                case "relique-fosse-1": return RELIQUE_FOSSE_1;
                case "relique-fosse-2": return RELIQUE_FOSSE_2;
                case "relique-fosse-exploit": return RELIQUE_FOSSE_EXPLOIT;
                case "relique-faille-1": return RELIQUE_FAILLE_1;
                case "relique-faille-2": return RELIQUE_FAILLE_2;
                case "relique-faille-exploit": return RELIQUE_FAILLE_EXPLOIT;
                case "relique-saumure-1": return RELIQUE_SAUMURE_1;
                case "relique-saumure-2": return RELIQUE_SAUMURE_2;
                case "relique-saumure-exploit": return RELIQUE_SAUMURE_EXPLOIT;
                default: return ETINCELLE;
            }
        }

        /// Les cinq icônes du dock, dans son ordre.
        public static readonly IReadOnlyList<(string Nom, string[] Grille)> Toutes = new[]
        {
            ("toi", TOI), ("especes", ESPECES), ("explorer", BOUSSOLE), ("journal", JOURNAL), ("oeuf", OEUF),
        };

        /// Les icônes qui ne sont pas au dock mais se dessinent de même : à vérifier aussi.
        /* ─── #66 (Q25) : les pictogrammes des catégories de réglages ─────────────── */

        /// Affichage : un écran sur son pied.
        public static readonly string[] ECRAN =
        {
            "............",
            "############",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "############",
            ".....##.....",
            ".....##.....",
            "...######...",
            "............",
        };

        /// Expérience de jeu : une manette.
        public static readonly string[] MANETTE =
        {
            "............",
            "............",
            "............",
            ".##########.",
            "##.######..#",
            "#...####.#.#",
            "##.######..#",
            "############",
            "####....####",
            ".##......##.",
            "............",
            "............",
        };

        /// Accessibilité : le symbole usuel, une silhouette bras ouverts dans un cercle
        /// (redessiné le 2026-12-10 : seule, elle se lisait comme « profil »).
        public static readonly string[] SILHOUETTE =
        {
            "...######...",
            "..#......#..",
            ".#...##...#.",
            "#....##....#",
            "#.########.#",
            "#....##....#",
            "#....##....#",
            "#...#..#...#",
            ".#.#....#.#.",
            "..#......#..",
            "...######...",
            "............",
        };

        /// Sauvegarde et données : un coffre au couvercle bombé, sa ferrure et sa serrure
        /// (redessiné le 2026-12-10 : l'ancien se lisait comme une corbeille).
        public static readonly string[] COFFRE =
        {
            "............",
            "...######...",
            "..#......#..",
            ".#........#.",
            "############",
            "#....##....#",
            "#...####...#",
            "#....##....#",
            "#..........#",
            "############",
            ".#........#.",
            "............",
        };

        /// À propos : un « i » dans un cercle.
        public static readonly string[] INFO =
        {
            "....####....",
            "..##....##..",
            ".#...##...#.",
            ".#...##...#.",
            "#..........#",
            "#...###....#",
            "#....##....#",
            "#....##....#",
            ".#...##...#.",
            ".#..####..#.",
            "..##....##..",
            "....####....",
        };

        public static readonly IReadOnlyList<(string Nom, string[] Grille)> Autres = new[]
        {
            ("cadenas", CADENAS), ("croix", CROIX), ("goutte", GOUTTE), ("etincelle", ETINCELLE),
            ("engrenage", ENGRENAGE), ("baisse", BAISSE), ("sablier", SABLIER),
            ("debloquer", DEBLOQUER), ("haut-parleur", HAUT_PARLEUR), ("pile", PILE), ("vibreur", VIBREUR),
            ("agrandir", AGRANDIR), ("reduire", REDUIRE), ("epingle", EPINGLE), ("replier", REPLIER), ("points", POINTS),
            ("ecran", ECRAN), ("manette", MANETTE), ("silhouette", SILHOUETTE), ("coffre", COFFRE), ("info", INFO),
        };

        /// Les cases pleines, en (colonne, ligne) depuis le coin haut gauche.
        public static IEnumerable<(int X, int Y)> Pleines(string[] grille)
        {
            for (var y = 0; y < grille.Length; y++)
                for (var x = 0; x < grille[y].Length; x++)
                    if (grille[y][x] == '#') yield return (x, y);
        }
    }

    /// <summary>
    /// Une icône du dock. Sa taille vient du .uss ; chaque pixel de la grille y couvre un
    /// carré entier, arrondi au pixel près, pour que le pixel art reste net.
    /// </summary>
    public sealed class Icone : VisualElement
    {
        readonly string[] grille;

        public Icone(string[] grille)
        {
            this.grille = grille;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icone");
            generateVisualContent += Dessiner;
            // La couleur suit le bouton (actif, doré) : on redessine quand le style change.
            RegisterCallback<CustomStyleResolvedEvent>(_ => MarkDirtyRepaint());
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var cote = Mathf.Floor(Mathf.Min(contentRect.width, contentRect.height) / Icones.COTE);
            if (cote <= 0) return;
            var origine = new Vector2(
                Mathf.Floor((contentRect.width - cote * Icones.COTE) / 2),
                Mathf.Floor((contentRect.height - cote * Icones.COTE) / 2));
            var pinceau = contexte.painter2D;
            pinceau.fillColor = resolvedStyle.color;
            pinceau.BeginPath();
            foreach (var (x, y) in Icones.Pleines(grille))
            {
                var coin = origine + new Vector2(x * cote, y * cote);
                pinceau.MoveTo(coin);
                pinceau.LineTo(coin + new Vector2(cote, 0));
                pinceau.LineTo(coin + new Vector2(cote, cote));
                pinceau.LineTo(coin + new Vector2(0, cote));
                pinceau.ClosePath();
            }
            pinceau.Fill();
        }
    }
}
