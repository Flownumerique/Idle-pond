using System;
using System.Collections.Generic;
using System.Linq;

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
