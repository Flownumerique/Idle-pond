using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — le registre des chapitres (2026-12-01). Contenu pur. Les identifiants entrent
    /// dans les saves : figés, nouvelles entrées en queue. Les textes sont dans `Textes.cs`.
    ///
    /// Les actes I à III du Codex (§4) : la dette, creuser, la renaissance. L'acte IV s'ouvre
    /// avec les égarés, qui n'existent pas encore. Chaque déclencheur est un seuil qui ne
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
        };

        static readonly IReadOnlyDictionary<string, Chapitre> PAR_ID = Tous.ToDictionary(c => c.Id);

        public static Chapitre ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var c) ? c : null;
    }
}
