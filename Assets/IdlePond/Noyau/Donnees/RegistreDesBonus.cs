using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — les bonus de lieu et les techniques (spec du 2026-10-10, l'onglet
    /// « Débloquer »).
    ///
    /// Contenu pur. Les formules vivent dans `Economie.cs`, les graines de prix dans
    /// `Constantes.cs`, les textes dans `Textes.cs`. Les identifiants entrent dans les
    /// saves : figés.
    ///
    /// Un BONUS DE LIEU ne touche que son lieu : les espèces qui y vivent, les paliers qui
    /// le creusent. C'est le seul achat au mana qui monte une production, et seulement la
    /// sienne. Une TECHNIQUE (`Assise` null) vaut partout, et reste du côté des coûts, des
    /// plafonds et des verbes.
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
            new Bonus("noue-vase", "noue", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 1, 2),
            new Bonus("noue-herbier", "noue", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 2, 3),
            new Bonus("noue-racines", "noue", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.2, 3, 3, 3),
            new Bonus("noue-eau-calme", "noue", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.1, 5, 4, 4),

            /* — Le Gour : douze paliers, l'épinoche, le chabot, la lamproie, l'ombre —— */
            new Bonus("gour-roche-tendre", "gour", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 1, 8),
            new Bonus("gour-courant", "gour", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 10),
            new Bonus("gour-abris", "gour", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.2, 3, 4, 11),
            new Bonus("gour-vasques", "gour", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.1, 5, 6, 13),

            /* — L'Aven : douze paliers, la néonelle, l'archer, la hachette, le torpillon (2026-12-01).
               Le même gabarit que le Gour, décalé de son premier palier (18). ———————— */
            new Bonus("aven-veines", "aven", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 1, 20),
            new Bonus("aven-eclat", "aven", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 22),
            new Bonus("aven-recif", "aven", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.2, 3, 4, 23),
            new Bonus("aven-fossiles", "aven", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.1, 5, 6, 25),

            /* — La Fosse, la Faille, la Saumure (2026-12-01) : le même gabarit, décalé du premier
               palier de chaque lieu (30, 42, 54). ——————————————————————————————————————— */
            new Bonus("fosse-glace-friable", "fosse", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 1, 32),
            new Bonus("fosse-gel", "fosse", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 34),
            new Bonus("fosse-cites", "fosse", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.2, 3, 4, 35),
            new Bonus("fosse-silence", "fosse", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.1, 5, 6, 37),
            new Bonus("faille-basalte", "faille", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 1, 44),
            new Bonus("faille-braise", "faille", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 46),
            new Bonus("faille-forges", "faille", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.2, 3, 4, 47),
            new Bonus("faille-coulees", "faille", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.1, 5, 6, 49),
            new Bonus("saumure-sel-tendre", "saumure", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 1, 56),
            new Bonus("saumure-sel", "saumure", GenreDeBonus.Production, TermeDeFormule.MultiplicateurDeLieu, 0.25, 5, 3, 58),
            new Bonus("saumure-ruines", "saumure", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.2, 3, 4, 59),
            new Bonus("saumure-memoire", "saumure", GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.1, 5, 6, 61),

            /* — Les techniques : partout ——————————————————————————————————————————— */
            // Allégées le 2026-12-14 (#163, Finding 18) : moins de rangs, maxima presque égaux
            // (pelle 10 × −5 % → 5 × −8 %, geste 10 × −4 % → 5 × −8 %, approche 5 × −10 % →
            // 3 × −15 %), sans effet mesurable sur le rythme. L'approche s'ouvre à dix creux (la
            // deuxième tribu du Gour) au lieu de quatre : achetée tôt, il ne restait presque rien
            // à accueillir. Patience est retirée : le plafond d'absence est à l'arbre seul
            // (relève, veille). Une save qui tenait plus de rangs est ramenée au plafond ; ses
            // rangs de Patience se perdent sans bruit (ils sont de la vie).
            new Bonus("technique-pelle", null, GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCreuser, 0.08, 5, 2, 2),
            new Bonus("technique-geste", null, GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutNiveau, 0.08, 5, 3, 3),
            new Bonus("technique-approche", null, GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutDeblocage, 0.15, 3, 10, 4),
            new Bonus("technique-croissance", null, GenreDeBonus.ReductionDeCout, TermeDeFormule.CoutCroissance, 0.05, 5, 4, 4),
            // La main sûre et la sonde, d'abord vendues ici, sont passées dans l'arbre de
            // technique le 2026-11-13 (`NoeudsTechnique.cs`) : un verbe s'apprend pour toujours,
            // il ne se rachète pas à chaque vie. Une save qui les portait les perd sans bruit.
        };

        static readonly IReadOnlyDictionary<string, Bonus> PAR_ID = Tous.ToDictionary(b => b.Id);

        public static Bonus ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var bonus) ? bonus : null;

        /// Les bonus d'un lieu, dans l'ordre du registre.
        public static IReadOnlyList<Bonus> DuLieu(string assiseId) => Tous.Where(b => b.Assise == assiseId).ToList();

        /// Les techniques, dans l'ordre du registre.
        public static IReadOnlyList<Bonus> Techniques() => Tous.Where(b => b.Assise == null).ToList();
    }
}
