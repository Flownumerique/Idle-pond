using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — les bonus de lieu (spec du 2026-10-10).
    ///
    /// Contenu pur. Les formules vivent dans `Economie.cs`, les graines de prix dans
    /// `Constantes.cs`, les textes dans `Textes.cs`. Les identifiants entrent dans les
    /// saves : figés.
    ///
    /// Un BONUS DE LIEU ne touche que son lieu : les espèces qui y vivent, les paliers qui
    /// le creusent. C'est le seul achat au mana qui monte une production, et seulement la
    /// sienne.
    ///
    /// 2026-12-27 (étape 1 du design « Trois segments de jeu », §8) : un bonus de lieu PRODUIT,
    /// et rien d'autre. Les quinze réductions de prix des lieux et les quatre techniques au mana
    /// sont retirées ; une sauvegarde qui en portait les perd sans bruit.
    ///
    /// [P] graine — toutes les parts, tous les rangs maximaux et tous les paliers de prix de
    /// ce fichier. Ils n'ont été mesurés ni au simulateur ni en vraie partie : le simulateur
    /// n'achète aucun bonus, et les références de parité ne les voient donc pas.
    ///
    /// Seuls les lieux livrés en portent. Un lieu suivant en recevra quand il sera
    /// nommé (Codex §6).
    /// </summary>
    public static class RegistreDesBonus
    {
        public static readonly IReadOnlyList<Bonus> Tous = new[]
        {
            /* — La Noue : six paliers, le vairon et la loche ————————————————————— */
            // Pilote du 2026-12-14 (#162 Q1, Q2 ; Findings 17 et 21) : production SEULE, additive
            // dans le lieu (1 + Σ part × rang, ×3,35 au plus), un achat de première vie aux prix
            // bas (5 à 50 mana au premier rang, ×3 par rang ; chacun se rembourse en 1 à 5 min à
            // la production de la Noue quand il s'ouvre, tableau d'amortissement du Finding 17) pour que l'élargissement (#30) se voie
            // dès la première demi-heure ; dès la vie 2, tout se rachète en une minute. Mêmes
            // identifiants, rangs et maîtrises : les seuils de croissance 3 / 8 / 13 ne bougent pas.
            new Bonus("noue-vase", "noue", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.10, 5, 1, 1, PrixDuPremierRang: 5, RatioDePrix: 3, Additif: true),
            new Bonus("noue-herbier", "noue", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.15, 5, 2, 1, PrixDuPremierRang: 15, RatioDePrix: 3, Additif: true),
            new Bonus("noue-racines", "noue", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.20, 3, 3, 1, PrixDuPremierRang: 30, RatioDePrix: 3, Additif: true),
            new Bonus("noue-eau-calme", "noue", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.10, 5, 4, 1, PrixDuPremierRang: 50, RatioDePrix: 3, Additif: true),
            // #190, Q3 de l'auteur (2026-12-23) : le passage des loches ouvert propose une
            // amélioration de plus, dans la Noue, au même gabarit additif. [P] part, rangs et prix :
            // mesurés dans `MesureDesGaleriesTests`, à valider par l'auteur avant fusion.
            new Bonus("noue-galeries", "noue", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 3, 4, 4, PrixDuPremierRang: 1000, RatioDePrix: 3, Additif: true,
                Cavite: RegistreDesCavites.PASSAGE_DES_LOCHES),

            // Les autres lieux (2026-12-14, #116 Q2) : le premier rang est ancré sur le creux qui
            // ouvre le bonus (premier palier du lieu + maîtrise − 1), déjà payé, donc sous la
            // contenance à la première visite ; avant, deux creux plus profond.
            /* — Le Gour : douze paliers, l'épinoche, le chabot, la lamproie, l'ombre —— */
            new Bonus("gour-courant", "gour", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 8),

            /* — L'Aven : douze paliers, la néonelle, l'archer, la hachette, le torpillon (2026-12-01).
               La production du Gour, décalée de son premier palier (18). ———————————————— */
            new Bonus("aven-eclat", "aven", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 20),

            /* — La Fosse, la Faille, la Saumure (2026-12-01) : le même gabarit, décalé du premier
               palier de chaque lieu (30, 42, 54). ——————————————————————————————————————— */
            new Bonus("fosse-gel", "fosse", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 32),
            new Bonus("faille-braise", "faille", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 44),
            new Bonus("saumure-sel", "saumure", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 56),
        };

        static readonly IReadOnlyDictionary<string, Bonus> PAR_ID = Tous.ToDictionary(b => b.Id);

        public static Bonus ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var bonus) ? bonus : null;

        /// Les bonus d'un lieu, dans l'ordre du registre.
        public static IReadOnlyList<Bonus> DuLieu(string assiseId) => Tous.Where(b => b.Assise == assiseId).ToList();
    }
}
