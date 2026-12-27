using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — les vingt-quatre savoirs (étape 2, 2026-12-27), quatre par lieu, pris dans l'ordre. Les
    /// prix sont écrits ici : 3 pour le premier, 3 % de plus par suivant, arrondis. Identifiants figés.
    /// </summary>
    public static class RegistreDesSavoirs
    {
        public static readonly IReadOnlyList<Savoir> Tous = new[]
        {
            S("noue-seve", "noue", 3), S("noue-fouilleurs", "noue", 3, RegleDeSavoir.UneSeuleTribuFouille),
            S("noue-vase", "noue", 3), S("noue-froid", "noue", 3, ouvreVers: "fosse"),
            S("gour-courant", "gour", 3), S("gour-grimpeurs", "gour", 3),
            S("gour-pierre", "gour", 4), S("gour-fil", "gour", 4, RegleDeSavoir.TraverserDeuxLieux),
            S("aven-eclat", "aven", 4), S("aven-chaleur", "aven", 4, ouvreVers: "faille"),
            S("aven-veilleurs", "aven", 4), S("aven-voute", "aven", 4, RegleDeSavoir.Recreuser),
            S("fosse-gel", "fosse", 4), S("fosse-tailleurs", "fosse", 4),
            S("fosse-glace", "fosse", 5, RegleDeSavoir.MettreDansLaGlace), S("fosse-sel", "fosse", 5, ouvreVers: "saumure"),
            S("faille-roche", "faille", 5, RegleDeSavoir.Fondre), S("faille-braise", "faille", 5),
            S("faille-dormeurs", "faille", 5), S("faille-souffle", "faille", 5),
            S("saumure-nuit", "saumure", 5, RegleDeSavoir.DeuxVoyages), S("saumure-sel", "saumure", 6),
            S("saumure-anciens", "saumure", 6), S("saumure-mer", "saumure", 6),
        };

        static Savoir S(string id, string lieu, int prix, RegleDeSavoir regle = RegleDeSavoir.Aucune, string ouvreVers = null) =>
            new Savoir("savoir-" + id, lieu, prix, regle, ouvreVers);

        static readonly IReadOnlyDictionary<string, Savoir> PAR_ID = Tous.ToDictionary(s => s.Id);

        public static Savoir ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var s) ? s : null;

        public static Savoir De(RegleDeSavoir regle) => Tous.First(s => s.Regle == regle);

        /// Le savoir que demande la percée vers ce lieu ; null si elle n'en demande pas.
        public static Savoir QuiOuvre(string lieu) => Tous.FirstOrDefault(s => s.OuvreVers == lieu);
    }

    /// <summary>
    /// Le corail nourri aux reliques brisées (étape 2, 2026-12-27) : sept nœuds, payés en fragments, dans
    /// l'ordre. Chacun ouvre une possibilité ou retire une corvée. Identifiants figés.
    /// </summary>
    public static class RegistreDuCorail
    {
        public static readonly IReadOnlyList<NoeudDeCorail> Tous = new[]
        {
            new NoeudDeCorail("corail-garder-deux", 4, EffetDeCorail.UneGardeDePlus),
            new NoeudDeCorail("corail-deux-fouilles", 6, EffetDeCorail.DeuxFouilles),
            new NoeudDeCorail("corail-garder-trois", 9, EffetDeCorail.UneGardeDePlus),
            new NoeudDeCorail("corail-reprises-seules", 12, EffetDeCorail.ReprisesSeules),
            new NoeudDeCorail("corail-moitie-de-l-eau", 16, EffetDeCorail.MoitieDeLEau),
            new NoeudDeCorail("corail-garder-quatre", 22, EffetDeCorail.UneGardeDePlus),
            new NoeudDeCorail("corail-paires", 30, EffetDeCorail.Paires),
        };

        public static NoeudDeCorail ParId(string id) => Tous.FirstOrDefault(n => n.Id == id);
    }
}
