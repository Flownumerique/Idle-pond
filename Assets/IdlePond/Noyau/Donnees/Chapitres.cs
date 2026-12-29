using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — le registre des chapitres (2026-12-01). Contenu pur. Les identifiants entrent
    /// dans les saves : figés, nouvelles entrées en queue. Les textes sont dans `Textes.cs`.
    ///
    /// Les actes I à IX du Codex (§4). I à III : la dette, creuser, la renaissance (2026-12-01).
    /// IV à IX (2026-12-02) : le refuge, la voix, la mer à l'entrée des lieux profonds ; la
    /// pierre, l'esprit, franchir au fil des offrandes (`QuoiDeclencheur.Offrandes`). Chaque déclencheur est un seuil qui ne
    /// redescend pas — `ProfondeurMax` (jamais remise à zéro), `Renaissances`,
    /// `EspecesDebloquees` (on ne perd pas une tribu dans une vie) et `NiveauxCumules` (idem) :
    /// relu en fin de pas, un chapitre ne dépend pas de la taille du pas.
    ///
    /// [P] graine — les seuils. Ils placent les chapitres sur la première descente, à l'œil ;
    /// à revoir avec une vraie partie.
    /// </summary>
    public static class Chapitres
    {
        public static readonly IReadOnlyList<Chapitre> Tous = new[]
        {
            /* — Acte I · La dette ——————————————————————————————————————————————————— */
            // Au premier pas : il est là.
            new Chapitre("chapitre-la-premiere-heure", 1, new DeclencheurDeSucces(QuoiDeclencheur.Renaissances, 0)),
            // La première tribu ralliée : ceux qu'on chasse.
            new Chapitre("chapitre-ceux-qu-on-chasse", 1, new DeclencheurDeSucces(QuoiDeclencheur.EspecesDebloquees, 1)),
            // Trois creux : quelque chose pèse en bas.
            new Chapitre("chapitre-la-pente", 1, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 3)),

            /* — Acte II · Creuser ——————————————————————————————————————————————————— */
            new Chapitre("chapitre-elargir", 2, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 5)),
            new Chapitre("chapitre-l-eau-s-alourdit", 2, new DeclencheurDeSucces(QuoiDeclencheur.NiveauxCumules, 70)),
            // Au milieu du Gour.
            new Chapitre("chapitre-une-intention", 2, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 10)),

            /* — Acte III · La renaissance ————————————————————————————————————————————— */
            new Chapitre("chapitre-rentrer", 3, new DeclencheurDeSucces(QuoiDeclencheur.Renaissances, 1)),
            new Chapitre("chapitre-la-roche-oublie", 3, new DeclencheurDeSucces(QuoiDeclencheur.Renaissances, 2)),
            new Chapitre("chapitre-des-signes", 3, new DeclencheurDeSucces(QuoiDeclencheur.Renaissances, 3)),

            /* — Acte IV · Le refuge (2026-12-02) — à l'entrée de la Fosse ——————————————— */
            new Chapitre("chapitre-la-fissure", 4, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 31)),
            new Chapitre("chapitre-un-endroit", 4, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 37)),
            // Le refuge réalisé (2026-12-09, D8) : au pas qui suit la réalisation. Rangé avec
            // l'acte IV et non en queue — le registre suit l'arc (`RecitTests`), et « Franchir »
            // reste le dernier ; les saves lisent les chapitres par identifiant, pas par rang.
            new Chapitre(L_ARCHE_TIENT, 4, new DeclencheurDeSucces(QuoiDeclencheur.AmenagementsRealises, 1)),

            // Les cinq eaux (2026-12-29) : une rencontre, puis ce que chacune lui apprend. Rangées avec l'acte où
            // elles peuvent arriver. Hors de la boucle des reliques, aucune ne s'ouvre.
            new Chapitre("chapitre-une-eau-qui-baisse", 4, new DeclencheurDeSucces(QuoiDeclencheur.EauRencontree, Espece: Eaux.BASSE)),
            new Chapitre("chapitre-ceder", 4, new DeclencheurDeSucces(QuoiDeclencheur.EauAccueillie, Espece: Eaux.BASSE)),
            new Chapitre("chapitre-une-eau-qui-gronde", 4, new DeclencheurDeSucces(QuoiDeclencheur.EauRencontree, Espece: Eaux.ORAGE)),
            new Chapitre("chapitre-attendre", 4, new DeclencheurDeSucces(QuoiDeclencheur.EauAccueillie, Espece: Eaux.ORAGE)),
            new Chapitre("chapitre-une-eau-immobile", 4, new DeclencheurDeSucces(QuoiDeclencheur.EauRencontree, Espece: Eaux.PRISE)),
            new Chapitre("chapitre-tenir-parole", 4, new DeclencheurDeSucces(QuoiDeclencheur.EauAccueillie, Espece: Eaux.PRISE)),

            /* — Acte V · La voix — à l'entrée de la Faille ———————————————————————————— */
            new Chapitre("chapitre-des-mots", 5, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 43)),
            new Chapitre("chapitre-quelqu-un", 5, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 49)),

            new Chapitre("chapitre-une-eau-qui-consume", 5, new DeclencheurDeSucces(QuoiDeclencheur.EauRencontree, Espece: Eaux.ROUGE)),
            new Chapitre("chapitre-renoncer", 5, new DeclencheurDeSucces(QuoiDeclencheur.EauAccueillie, Espece: Eaux.ROUGE)),

            /* — Acte VI · La mer — à l'entrée de la Saumure ——————————————————————————— */
            new Chapitre("chapitre-la-frontiere", 6, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 55)),
            new Chapitre("chapitre-une-mer-scellee", 6, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, 59)),

            new Chapitre("chapitre-une-eau-qui-a-oublie", 6, new DeclencheurDeSucces(QuoiDeclencheur.EauRencontree, Espece: Eaux.CLOSE)),
            new Chapitre("chapitre-se-rappeler", 6, new DeclencheurDeSucces(QuoiDeclencheur.EauAccueillie, Espece: Eaux.CLOSE)),

            /* — Acte VII · La pierre — tout creusé, puis les offrandes ———————————————— */
            new Chapitre("chapitre-la-source", 7, new DeclencheurDeSucces(QuoiDeclencheur.ProfondeurMax, Constantes.NOMBRE_DE_PALIERS)),
            // Seulement si les cinq sont là : ce que leurs maux avaient en commun.
            new Chapitre("chapitre-cinq-eaux", 7, new DeclencheurDeSucces(QuoiDeclencheur.EauxALaPierre, 0)),
            new Chapitre("chapitre-donner", 7, new DeclencheurDeSucces(QuoiDeclencheur.Offrandes, 1)),
            new Chapitre("chapitre-cinq-gestes", 7, new DeclencheurDeSucces(QuoiDeclencheur.EauxALaPierre, 1)),
            new Chapitre("chapitre-quelque-chose-repond", 7, new DeclencheurDeSucces(QuoiDeclencheur.Offrandes, 3)),

            /* — Acte VIII · L'esprit — le relais ouvre le dialogue ———————————————————— */
            new Chapitre("chapitre-l-esprit-vient", 8, new DeclencheurDeSucces(QuoiDeclencheur.Offrandes, 4)),
            new Chapitre("chapitre-le-relais", 8, new DeclencheurDeSucces(QuoiDeclencheur.Offrandes, Constantes.OFFRANDES_POUR_LE_RELAIS)),
            new Chapitre("chapitre-plus-petit", 8, new DeclencheurDeSucces(QuoiDeclencheur.Offrandes, 6)),

            /* — Acte IX · Franchir — le générique, puis la mare continue ——————————————— */
            new Chapitre(FRANCHIR, 9, new DeclencheurDeSucces(QuoiDeclencheur.Offrandes, 8)),
        };

        /// Le dernier chapitre : il ouvre le générique (2026-12-02).
        public const string FRANCHIR = "chapitre-franchir";

        /// Le chapitre de la réalisation du refuge (2026-12-09, D8). PROVISOIRE.
        public const string L_ARCHE_TIENT = "chapitre-l-arche-tient";

        static readonly IReadOnlyDictionary<string, Chapitre> PAR_ID = Tous.ToDictionary(c => c.Id);

        public static Chapitre ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var c) ? c : null;
    }
}
