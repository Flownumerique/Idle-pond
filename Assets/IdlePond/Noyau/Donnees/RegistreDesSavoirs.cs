using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — ce qui se paie en savoir (2026-12-29) : le joueur le dépense où il veut, dans l'ordre qu'il
    /// veut. Zones, expéditions, améliorations, puis deux stades par tribu. `Lieu` : où une tribu doit être
    /// allée, là ou plus bas, pour que l'achat se montre. Identifiants figés.
    /// </summary>
    public static class RegistreDesSavoirs
    {
        public static readonly IReadOnlyList<Savoir> Tous = new[]
        {
            new Savoir("savoir-noue-froid", "noue", 3, OuvreVers: "fosse"),
            new Savoir("savoir-aven-chaleur", "aven", 5, OuvreVers: "faille"),
            new Savoir("savoir-fosse-sel", "fosse", 7, OuvreVers: "saumure"),
            new Savoir("savoir-chemin-aven", "gour", 3, MeneVers: "aven"),
            new Savoir("savoir-chemin-fosse", "aven", 5, MeneVers: "fosse"),
            new Savoir("savoir-chemin-faille", "fosse", 7, MeneVers: "faille"),
            new Savoir("savoir-chemin-saumure", "faille", 9, MeneVers: "saumure"),
            new Savoir("savoir-noue-fouilleurs", "noue", 4, RegleDeSavoir.UneSeuleTribuFouille),
            new Savoir("savoir-gour-fil", "gour", 5, RegleDeSavoir.TraverserDeuxLieux),
            new Savoir("savoir-aven-voute", "aven", 6, RegleDeSavoir.Recreuser),
            new Savoir("savoir-fosse-glace", "fosse", 7, RegleDeSavoir.MettreDansLaGlace),
            new Savoir("savoir-faille-roche", "faille", 8, RegleDeSavoir.Fondre),
            new Savoir("savoir-saumure-nuit", "gour", 10, RegleDeSavoir.DeuxVoyages),
        }.Concat(Especes.Toutes.SelectMany(e => new[]
        {
            new Savoir($"savoir-stade-3-{e.Id}", e.Assise, 1, Tribu: e.Id, Stade: 3),
            new Savoir($"savoir-stade-4-{e.Id}", e.Assise, 2, Tribu: e.Id, Stade: 4),
        })).ToList();

        /// L'évolution de cette tribu à ce stade, III ou IV.
        public static Savoir DuStade(string tribu, int stade) => ParId($"savoir-stade-{stade}-{tribu}");

        static readonly IReadOnlyDictionary<string, Savoir> PAR_ID = Tous.ToDictionary(s => s.Id);

        public static Savoir ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var s) ? s : null;

        public static Savoir De(RegleDeSavoir regle) => Tous.First(s => s.Regle == regle);

        /// Le savoir que demande la percée vers ce lieu ; null si elle n'en demande pas.
        public static Savoir QuiOuvre(string lieu) => Tous.FirstOrDefault(s => s.OuvreVers == lieu);

        /// Le savoir que demande une expédition vers ce lieu ; null si elle n'en demande pas.
        public static Savoir QuiMene(string lieu) => Tous.FirstOrDefault(s => s.MeneVers == lieu);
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
