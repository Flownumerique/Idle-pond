using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// Le corail, nourri aux reliques brisées (2026-12-27, refait le 2026-12-30 à la demande de l'auteur) : un arbre.
    /// Un nœud s'ouvre quand celui d'avant est nourri. Un noyau se nourrit sans fin, chaque niveau plus cher.
    /// Prix et valeurs [P], réglés au simulateur. Identifiants figés : ils entrent dans les saves.
    /// </summary>
    public static class RegistreDuCorail
    {
        const string PIED = "corail-garder-trois";

        static NoeudDeCorail N(string id, BrancheDeCorail branche, int prix, EffetDeCorail effet, string apres, double valeur = 1) =>
            new NoeudDeCorail("corail-" + id, branche, prix, effet, valeur, apres == null || apres == PIED ? apres : "corail-" + apres);
        static NoeudDeCorail Sans(string id, BrancheDeCorail branche, int prix, EffetDeCorail effet, string apres, double valeur) =>
            N(id, branche, prix, effet, apres, valeur) with { SansFin = true };

        public static readonly IReadOnlyList<NoeudDeCorail> Tous = new[]
        {
            /* — Le pied : ce qu'il faut à toute partie. Les branches s'ouvrent après, sinon l'une d'elles serait un piège — */
            N("garder-deux", BrancheDeCorail.Pied, 4, EffetDeCorail.UneGardeDePlus, null),
            N("deux-fouilles", BrancheDeCorail.Pied, 8, EffetDeCorail.FouilleDePlus, "garder-deux"),
            N("garder-trois", BrancheDeCorail.Pied, 12, EffetDeCorail.UneGardeDePlus, "deux-fouilles"),

            /* — Les reliques : en garder plus, et qu'elles fassent plus ——————————————— */
            N("paires", BrancheDeCorail.Reliques, 35, EffetDeCorail.Paires, PIED),
            Sans("noyau-reliques", BrancheDeCorail.Reliques, 30, EffetDeCorail.ManaParRelique, "paires", 0.02),
            N("garder-quatre", BrancheDeCorail.Reliques, 90, EffetDeCorail.UneGardeDePlus, "paires"),
            N("eveil-de-plus", BrancheDeCorail.Reliques, 200, EffetDeCorail.EveilDePlus, "garder-quatre"),
            N("garder-cinq", BrancheDeCorail.Reliques, 600, EffetDeCorail.UneGardeDePlus, "eveil-de-plus"),
            N("trios", BrancheDeCorail.Reliques, 150, EffetDeCorail.Trios, "paires"),
            N("fonte-de-plus", BrancheDeCorail.Reliques, 180, EffetDeCorail.FonteDePlus, "trios"),
            N("eveils-forts", BrancheDeCorail.Reliques, 350, EffetDeCorail.EveilPlusFort, "fonte-de-plus", 0.25),

            /* — La fouille : moins d'attente, moins de sacrifice ———————————————————— */
            N("reprises-seules", BrancheDeCorail.Fouille, 25, EffetDeCorail.ReprisesSeules, PIED),
            Sans("noyau-fouille", BrancheDeCorail.Fouille, 20, EffetDeCorail.VitesseDeFouille, "reprises-seules", 0.1),
            N("moitie-de-l-eau", BrancheDeCorail.Fouille, 70, EffetDeCorail.ManaPendantLaFouille, "reprises-seules", 0.5),
            N("trois-fouilles", BrancheDeCorail.Fouille, 190, EffetDeCorail.FouilleDePlus, "moitie-de-l-eau"),
            N("eau-entiere", BrancheDeCorail.Fouille, 480, EffetDeCorail.ManaPendantLaFouille, "trois-fouilles", 0.5),
            N("travaux-legers", BrancheDeCorail.Fouille, 40, EffetDeCorail.TravauxMoinsChers, PIED, 0.25),
            N("rang-offert", BrancheDeCorail.Fouille, 110, EffetDeCorail.RangOffert, "travaux-legers"),
            N("reprises-courtes", BrancheDeCorail.Fouille, 160, EffetDeCorail.ReprisesPlusCourtes, "rang-offert", 0.25),

            /* — La mare : repartir plus haut, monter pour moins ————————————————————— */
            N("arrivee-10", BrancheDeCorail.Mare, 15, EffetDeCorail.NiveauALArrivee, PIED, 10),
            Sans("noyau-mare", BrancheDeCorail.Mare, 25, EffetDeCorail.ManaDeLaMare, "arrivee-10", 0.25),
            N("arrivee-25", BrancheDeCorail.Mare, 60, EffetDeCorail.NiveauALArrivee, "arrivee-10", 15),
            N("arrivee-50", BrancheDeCorail.Mare, 240, EffetDeCorail.NiveauALArrivee, "arrivee-25", 25),
            N("accueil-leger", BrancheDeCorail.Mare, 45, EffetDeCorail.AccueilMoinsCher, "arrivee-10", 0.25),
            N("niveaux-legers", BrancheDeCorail.Mare, 120, EffetDeCorail.NiveauxMoinsChers, "accueil-leger", 0.1),
            N("evolution-forte", BrancheDeCorail.Mare, 220, EffetDeCorail.StadeTroisPlusFort, "niveaux-legers"),

            /* — Les voyages : plus courts, et qui rapportent davantage —————————————— */
            N("voyages-courts", BrancheDeCorail.Voyages, 20, EffetDeCorail.VoyagesPlusCourts, PIED, 0.15),
            Sans("noyau-voyages", BrancheDeCorail.Voyages, 30, EffetDeCorail.VitesseDeVoyage, "voyages-courts", 0.05),
            N("savoir-rapporte", BrancheDeCorail.Voyages, 50, EffetDeCorail.SavoirDePlus, "voyages-courts"),
            N("voyages-plus-courts", BrancheDeCorail.Voyages, 140, EffetDeCorail.VoyagesPlusCourts, "savoir-rapporte", 0.15),
            N("savoir-double", BrancheDeCorail.Voyages, 260, EffetDeCorail.SavoirDePlus, "voyages-plus-courts"),
            N("fragments-rapportes", BrancheDeCorail.Voyages, 40, EffetDeCorail.FragmentsDeVoyage, "voyages-courts"),
            N("fragments-doubles", BrancheDeCorail.Voyages, 200, EffetDeCorail.FragmentsDeVoyage, "fragments-rapportes"),

            /* — L'œuf : ce que laisse une vie —————————————————————————————————————— */
            N("brisure", BrancheDeCorail.Oeuf, 30, EffetDeCorail.FragmentsDePlus, PIED, 0.5),
            Sans("noyau-souffle", BrancheDeCorail.Oeuf, 25, EffetDeCorail.SouffleDePlus, "brisure", 0.5),
            N("premieres-brisures", BrancheDeCorail.Oeuf, 45, EffetDeCorail.PremiereBrisure, "brisure", 2),
            Sans("noyau-fragments", BrancheDeCorail.Oeuf, 50, EffetDeCorail.FragmentsDePlus, "premieres-brisures", 0.1),
            N("brisure-forte", BrancheDeCorail.Oeuf, 220, EffetDeCorail.FragmentsDePlus, "premieres-brisures", 1),
            N("souffle", BrancheDeCorail.Oeuf, 100, EffetDeCorail.SouffleDePlus, "brisure", 1),

            /* — Le royaume, à la pierre ———————————————————————————————————————————— */
            N("ouvrages-legers", BrancheDeCorail.Royaume, 150, EffetDeCorail.OuvragesMoinsChers, PIED, 0.25),
            Sans("noyau-royaume", BrancheDeCorail.Royaume, 150, EffetDeCorail.ForceDesPeuples, "ouvrages-legers", 0.05),
            N("veilleurs", BrancheDeCorail.Royaume, 200, EffetDeCorail.ForceDesVeilleurs, "ouvrages-legers", 0.5),
            N("batisseurs", BrancheDeCorail.Royaume, 250, EffetDeCorail.ForceDesBatisseurs, "veilleurs", 0.5),
            N("capteurs", BrancheDeCorail.Royaume, 300, EffetDeCorail.ForceDesCapteurs, "ouvrages-legers", 0.25),
            N("purificateurs", BrancheDeCorail.Royaume, 400, EffetDeCorail.ForceDesPurificateurs, "capteurs", 0.25),
        };

        static readonly IReadOnlyDictionary<string, NoeudDeCorail> PAR_ID = Tous.ToDictionary(n => n.Id);
        public static NoeudDeCorail ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var n) ? n : null;
        /// Lu à chaque pas : un tableau, rangé par effet.
        public static readonly NoeudDeCorail[][] ParEffet = System.Enum.GetValues(typeof(EffetDeCorail)).Cast<EffetDeCorail>()
            .Select(x => Tous.Where(n => n.Effet == x).ToArray()).ToArray();
        public static readonly IReadOnlyList<NoeudDeCorail> Finis = Tous.Where(n => !n.SansFin).ToList();
        public static readonly IReadOnlyList<NoeudDeCorail> Noyaux = Tous.Where(n => n.SansFin).ToList();
    }
}
