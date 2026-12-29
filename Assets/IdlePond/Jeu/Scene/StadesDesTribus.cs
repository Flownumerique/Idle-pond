using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — les quatre stades visuels d'une tribu (option D, arbitrage du 16 décembre 2026,
    /// `docs/da/travail/2026-12-16-tribus/LISEZMOI.md`) : I · Sauvage, II · Éveillé,
    /// III · Organisé, IV · Civilisé. Le stade change le dessin de la troupe, rien d'autre : ni
    /// le rendement, ni les coûts, ni l'effectif. Pur, sans moteur.
    ///
    /// PROVISOIRE : la conception lie le stade III au premier aménagement associé et le stade IV
    /// au développement du territoire. Ces aménagements n'existent pas encore ; en attendant, le
    /// stade ne dépend que du niveau de la tribu, aux seuils de jalon du noyau (10, 25, 50).
    /// </summary>
    public static class StadesDesTribus
    {
        public const int SAUVAGE = 0;
        public const int EVEILLE = 1;
        public const int ORGANISE = 2;
        public const int CIVILISE = 3;
        public const int NOMBRE_DE_STADES = 4;

        /// Le niveau qui ouvre chaque stade, du II au IV. Provisoire (voir plus haut).
        public static readonly IReadOnlyList<int> SEUILS_DE_NIVEAU = new[] { 10, 25, 50 };

        /// Les tribus dont les stades II à IV sont dessinés (`outils/da/especes.py`, d'après les
        /// planches de stades retenues de la Noue, du Gour, de l'Aven et de la Fosse). Les autres
        /// gardent leur dessin du stade I : la Faille et la Saumure, en attente de leur planche ;
        /// les Archers et les Hachettes, dont les études retenues ne montrent qu'une forme.
        public static readonly IReadOnlyList<string> TRIBUS_DESSINEES = new[]
        {
            "vairon", "loche", "epinoche", "chabot", "lamproie", "ombre",
            "neonelle", "torpillon", "givrin", "aveugle", "silure", "esturgeon",
        };

        /// Le stade atteint à ce niveau, de 0 (I · Sauvage) à 3 (IV · Civilisé).
        public static int StadeDe(int niveau) => SEUILS_DE_NIVEAU.Count(seuil => niveau >= seuil);

        /// Le stade dessiné pour cette tribu : son stade, si ses dessins existent ; sinon le I.
        public static int StadeDessine(string tribu, int niveau) =>
            TRIBUS_DESSINEES.Contains(tribu) ? StadeDe(niveau) : SAUVAGE;

        /// <summary>
        /// Le stade dans cette partie. Dans la boucle des reliques (2026-12-29), le niveau n'ouvre que le II ; le III
        /// et le IV se paient en savoir et restent d'une vie à l'autre.
        /// </summary>
        public static int StadeDe(EtatJeu etat, string tribu, int niveau)
        {
            if (!BoucleDesReliques.Active(etat)) return StadeDe(niveau);
            var achete = BoucleDesReliques.StadeAchete(etat, tribu);
            return achete > 0 ? achete - 1 : Math.Min(EVEILLE, StadeDe(niveau));
        }

        public static int StadeDessine(EtatJeu etat, string tribu, int niveau) =>
            TRIBUS_DESSINEES.Contains(tribu) ? StadeDe(etat, tribu, niveau) : SAUVAGE;

        /// Ce seuil de niveau fait-il encore changer cette tribu de dessin, dans cette partie ?
        public static bool EstUnSeuilDeStade(EtatJeu etat, string tribu, int seuil) =>
            EstUnSeuilDeStade(tribu, seuil)
            && (!BoucleDesReliques.Active(etat) || seuil == SEUILS_DE_NIVEAU[0] && BoucleDesReliques.StadeAchete(etat, tribu) == 0);

        /// Le niveau qui ouvre ce stade (de II à IV).
        public static int SeuilDe(int stade) => SEUILS_DE_NIVEAU[stade - 1];

        /// Le prochain stade dessiné de cette tribu, ou null : déjà Civilisée, ou sans stades dessinés.
        public static int? ProchainStade(string tribu, int niveau)
        {
            if (!TRIBUS_DESSINEES.Contains(tribu)) return null;
            var stade = StadeDe(niveau);
            return stade < CIVILISE ? stade + 1 : (int?)null;
        }

        /// Ce que le seuil `seuil` changera au dessin de la tribu, à dire après la production
        /// promise (« et la tribu s’éveille »), ou null s'il ne change pas de stade.
        public static string ChangementAuSeuil(string tribu, int niveau, int seuil)
        {
            var prochain = ProchainStade(tribu, niveau);
            if (prochain == null || SeuilDe(prochain.Value) != seuil) return null;
            return prochain.Value switch
            {
                EVEILLE => IdlePond.Noyau.Donnees.Textes.Ecran.TRIBU_S_EVEILLE,
                ORGANISE => IdlePond.Noyau.Donnees.Textes.Ecran.TRIBU_S_ORGANISE,
                _ => IdlePond.Noyau.Donnees.Textes.Ecran.TRIBU_SE_CIVILISE,
            };
        }

        /// Ce seuil de niveau fait-il changer cette tribu de stade dessiné ? (la mue)
        public static bool EstUnSeuilDeStade(string tribu, int seuil) =>
            TRIBUS_DESSINEES.Contains(tribu) && SEUILS_DE_NIVEAU.Contains(seuil);

        /// La part de la mue que chaque poisson porte en lueur : elle passe du représentant
        /// (rang 0) au dernier de la troupe, chacun s'éclaire puis s'éteint à son tour.
        public const double PART_DE_LUEUR = 0.4;

        /// L'intensité de la lueur (0 à 1) du `rang`-ième poisson d'une troupe de `total`, à cet
        /// avancement de la mue : un triangle, au plus haut au milieu de son passage.
        public static double LueurDeLaMue(int rang, int total, double avancement)
        {
            if (total <= 0 || avancement <= 0 || avancement >= 1) return 0;
            var depart = total == 1 ? 0 : (1 - PART_DE_LUEUR) * rang / (total - 1);
            var t = (avancement - depart) / PART_DE_LUEUR;
            if (t <= 0 || t >= 1) return 0;
            return 1 - Math.Abs(2 * t - 1);
        }

        public static string Nom(int stade) => stade switch
        {
            SAUVAGE => "I · Sauvage",
            EVEILLE => "II · Éveillé",
            ORGANISE => "III · Organisé",
            CIVILISE => "IV · Civilisé",
            _ => throw new ArgumentOutOfRangeException(nameof(stade)),
        };
    }
}
