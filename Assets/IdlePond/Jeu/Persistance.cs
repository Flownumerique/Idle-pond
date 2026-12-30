using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu
{
    public sealed record SaveSerialisee(int VersionSave, JObject Contenu);

    /// <summary>
    /// Ce que `Charger` rend : l'état, l'instant de la dernière sauvegarde, et ce qu'il
    /// est advenu d'un fichier illisible (son nouveau chemin), sinon null. `RepriseDe` est le
    /// fichier d'où la partie a été reprise quand la sauvegarde manquait ou ne se lisait
    /// pas — le `.tmp` resté complet, ou une copie de secours —, sinon null.
    /// </summary>
    public sealed record Chargement(EtatJeu Etat, long DernierInstantMs, bool NouvellePartie, string FichierMisDeCote,
        string RepriseDe = null);

    /// Ce qu'un code de partie a rendu à l'import : l'état, ou la raison du refus.
    public sealed record Import(EtatJeu Etat, string Refus)
    {
        public bool Reussi => Etat != null;
    }

    /// <summary>
    /// IdlePond — persistance : sérialisation Decimal et versionnage de save.
    ///
    /// §10 : versionnage dès la v0.1, avec une chaîne de migrations même vide.
    /// Rétrofiter un versionnage sur des saves existantes coûte un wipe — c'est la
    /// raison d'être de ce fichier au tout premier jalon, avant qu'il y ait quoi que ce
    /// soit à migrer. La sauvegarde Unity repart en version 1 (spec 2026-09-27).
    ///
    /// Tout est écrit champ par champ. Une promenade générique sur l'objet paraîtrait
    /// plus courte, mais Newtonsoft ne sait ni les records ni les `Decimal` du noyau, et
    /// le mappage explicite est ce qui rend l'aller-retour testable — et ce qui permet
    /// de remettre un champ absent à sa valeur par défaut, un champ à la fois.
    ///
    /// Les `Decimal` persistent en chaîne « mantisse e exposant », que `Decimal.Parse`
    /// relit à l'exact. Les `double` persistent eux aussi en CHAÎNES, jamais en nombres
    /// JSON : l'analyseur de Newtonsoft passe par `double.Parse`, qui n'est pas
    /// correctement arrondi sur le runtime Mono d'Unity (voir `AnalyseDouble`). Les entiers
    /// restent des nombres JSON : ils sont exacts.
    ///
    /// Le dossier est INJECTÉ : `Application.persistentDataPath` n'est lu que par le code
    /// Unity, pour que tout ce qui est ici se teste sans moteur.
    /// </summary>
    public static class Persistance
    {
        public const string NOM_DU_FICHIER = "idlepond.json";
        const string SUFFIXE_TEMPORAIRE = ".tmp";

        /// <summary>
        /// Les copies de secours (lot 6, 2026-11-30) : `idlepond.secours-0.json` est la plus
        /// récente, `-2` la plus ancienne. Une sauvegarde sur dix secondes ne garde que la
        /// dernière ; un état abîmé par un défaut du jeu y serait écrit et réécrit. Les copies
        /// gardent ce qu'était la partie une, deux et trois heures de jeu plus tôt.
        /// </summary>
        public const int COPIES_DE_SECOURS = 3;

        /// Le temps entre deux copies de secours, compté sur l'instant des sauvegardes.
        public const long PERIODE_DE_SECOURS_MS = 3_600_000L;

        const string PREFIXE_DE_SECOURS = "idlepond.secours-";

        /// Le préfixe d'un code de partie : la version du format, pour pouvoir en changer.
        public const string PREFIXE_DU_CODE = "IDLEPOND1:";

        /// <summary>
        /// Chaîne de migrations. Une entrée par version franchie : `MIGRATIONS[n]`
        /// transforme un contenu de version `n` en contenu de version `n + 1`.
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Func<JObject, JObject>> MIGRATIONS =
            new Dictionary<int, Func<JObject, JObject>>
            {
                [1] = RenommerLesAmeliorations,
                [2] = EchangerLaFileEtLesGaleries,
                [3] = DensitesEnProfondeur,
            };

        /// <summary>
        /// v3 → v4 (2026-12-22, sans capacité) : une densité valait `pic^0,6` (jusqu'à 1e132) ; elle
        /// vaut désormais la profondeur dont la mare se souvient. Chaque palier déjà ouvert reçoit
        /// la profondeur maximale atteinte, les autres 0. Lue telle quelle, l'ancienne valeur
        /// rendait le multiplicateur infini, et la production nulle (revue finale, C1).
        /// </summary>
        static JObject DensitesEnProfondeur(JObject contenu)
        {
            var sortie = (JObject)contenu.DeepClone();
            if (Constantes.CONTENANCE_ACTIVE) return sortie;
            if (sortie["permanent"] is JObject permanent && permanent["densites"] is JArray densites)
            {
                var profondeur = permanent["profondeurMaxAtteinte"]?.Type == JTokenType.Integer ? (int)permanent["profondeurMaxAtteinte"] : 0;
                for (var i = 0; i < densites.Count; i++)
                    densites[i] = (i < profondeur ? profondeur : 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            RembourserLeSejour(sortie);
            return sortie;
        }

        /// <summary>
        /// v3 → v4, suite (2026-12-23) : « Apprendre à porter » n'agrandit plus rien et ne
        /// s'achète plus ; le Souffle qu'on y a mis revient au joueur, au prix nominal de chaque
        /// rang (`base × ratio ^ k`, sans les remises des succès et de la technique : on rend au
        /// moins ce qui a été payé), et le rang tombe à 0.
        /// </summary>
        static void RembourserLeSejour(JObject contenu)
        {
            if (!(contenu["permanent"] is JObject permanent) || !(permanent["ameliorations"] is JObject ameliorations)) return;
            // Borné au dernier rang que le jeu a jamais vendu : une save importée ne fait pas tourner la boucle sans fin.
            var rang = Math.Min(Entier(ameliorations[AmeliorationsDeRenaissance.SEJOUR_ID], 0), Constantes.RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR);
            if (rang <= 0) return;
            var rendu = Decimal.Zero;
            for (var k = 0; k < rang; k++)
                rendu = rendu.Add(new Decimal(Constantes.SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR)
                    .Mul(Decimal.Pow(Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR, k)));
            permanent["souffle"] = SerialiserDecimal(DeserialiserDecimal(permanent["souffle"], Decimal.Zero).Add(rendu));
            ameliorations.Remove(AmeliorationsDeRenaissance.SEJOUR_ID);
        }

        /// Le vocabulaire de la version 1, avant le 2026-10-08. Ces chaînes décrivent un
        /// format qui a existé : elles ne se renomment pas, seule la migration les lit.
        public const string CLEF_V1_DES_AMELIORATIONS = "insufflations";
        public const string PREFIXE_V1_DES_AMELIORATIONS = "insufflation-";
        const string PREFIXE_DES_AMELIORATIONS = "amelioration-";

        /// v1 → v2 : les insufflations deviennent les améliorations de renaissance. La
        /// table change de clef, et chaque identifiant de préfixe ; les rangs ne bougent pas.
        static JObject RenommerLesAmeliorations(JObject contenu)
        {
            var sortie = (JObject)contenu.DeepClone();
            if (sortie["permanent"] is JObject permanent && permanent[CLEF_V1_DES_AMELIORATIONS] is JObject anciennes)
            {
                var ameliorations = new JObject();
                foreach (var paire in anciennes.Properties())
                {
                    var id = paire.Name.StartsWith(PREFIXE_V1_DES_AMELIORATIONS, StringComparison.Ordinal)
                        ? PREFIXE_DES_AMELIORATIONS + paire.Name.Substring(PREFIXE_V1_DES_AMELIORATIONS.Length)
                        : paire.Name;
                    ameliorations[id] = paire.Value;
                }
                permanent.Remove(CLEF_V1_DES_AMELIORATIONS);
                permanent["ameliorations"] = ameliorations;
            }
            return sortie;
        }

        public const string NOEUD_DE_LA_FILE = "creusement-file";
        public const string NOEUD_DES_GALERIES = "creusement-galeries";

        /// <summary>
        /// v2 → v3 (#164, décisions A à C de l'auteur, 2026-12-14).
        ///
        /// A — « Galeries connues » passe au rang 3 de Creusement, « La file » au rang 5. Une
        /// partie qui savait la file sans les galeries tenait le rang 3 : elle le garde, qui est
        /// désormais les galeries, au même coût ; et elle GARDE la file, en droit hérité
        /// (`noeudsHerites`), sans points de plus, jusqu'à ce que l'usage lui apprenne le rang 5.
        /// Les deux déjà sus, ou ni l'un ni l'autre : rien ne change.
        ///
        /// B — les tribus accueillies : celles qui sont ralliées dans la vie en cours, celles qui
        /// ont atteint cent, et celles qui portent leur premier succès de seuil (on ne l'obtient
        /// qu'en accueillant). Jamais d'après la densité d'un creux.
        ///
        /// C — les bonus achetés : ceux dont un rang est tenu dans la vie en cours. On n'invente
        /// aucun achat passé.
        /// </summary>
        static JObject EchangerLaFileEtLesGaleries(JObject contenu)
        {
            var sortie = (JObject)contenu.DeepClone();
            if (!(sortie["permanent"] is JObject permanent)) return sortie;
            if (permanent["noeudsTechnique"] is JArray noeuds)
            {
                var ids = noeuds.Select(n => (string)n).ToList();
                if (ids.Contains(NOEUD_DE_LA_FILE) && !ids.Contains(NOEUD_DES_GALERIES))
                {
                    permanent["noeudsTechnique"] = new JArray(ids.Select(id => id == NOEUD_DE_LA_FILE ? NOEUD_DES_GALERIES : id));
                    permanent["noeudsHerites"] = new JArray(NOEUD_DE_LA_FILE);
                }
            }

            var accueillies = new HashSet<string>();
            if (sortie["cycle"] is JObject cycle && cycle["especes"] is JObject especes)
                foreach (var paire in especes.Properties())
                    if (paire.Value is JObject e && e["debloquee"]?.Type == JTokenType.Boolean && (bool)e["debloquee"])
                        accueillies.Add(paire.Name);
            if (permanent["especesAyantAtteintCent"] is JArray cent)
                foreach (var id in cent) accueillies.Add((string)id);
            if (permanent["succes"] is JObject succes)
                foreach (var espece in Especes.Toutes)
                    if (succes[$"seuil-{espece.Id}-{Automatismes.NIVEAU_QUI_FAIT_CONNAITRE}"] != null) accueillies.Add(espece.Id);
            var tribus = Especes.Toutes.Select(e => e.Id).Where(accueillies.Contains).ToArray();
            if (tribus.Length > 0) permanent["tribusAccueillies"] = new JArray(tribus);

            if (sortie["cycle"] is JObject leCycle && leCycle["bonus"] is JObject bonus)
            {
                var achetes = RegistreDesBonus.Tous.Select(b => b.Id)
                    .Where(id => bonus[id] != null && TenterEntier(bonus[id], out var rang) && rang > 0).ToArray();
                if (achetes.Length > 0) permanent["bonusAchetes"] = new JArray(achetes);
            }
            return sortie;
        }

        /* ─── Les nombres ───────────────────────────────────────────────────────────*/

        /// Un Decimal persiste en chaîne : `EnMantisseExposant` fait l'aller-retour à l'exact.
        public static string SerialiserDecimal(Decimal valeur) => valeur.EnMantisseExposant();

        public static Decimal DeserialiserDecimal(JToken valeur, Decimal repli)
        {
            if (valeur == null) return repli;
            try
            {
                Decimal lu;
                if (valeur.Type == JTokenType.String) lu = Decimal.Parse((string)valeur);
                else if (TenterNombre(valeur, out var x)) lu = new Decimal(x);
                else return repli;
                return double.IsNaN(lu.Mantisse) ? repli : lu;
            }
            catch (Exception)
            {
                // Une chaîne que `Parse` refuse, ou dont l'exposant sort de sa table : peu
                // importe la cause, le repli vaut mieux qu'une partie qui ne se charge pas.
                return repli;
            }
        }

        /// Le « R » du Mono d'Unity ne garantit pas l'aller-retour : on le vérifie avec un
        /// lecteur correctement arrondi, et G17 prend le relais s'il échoue.
        static string EcrireDouble(double x)
        {
            var court = x.ToString("R", CultureInfo.InvariantCulture);
            return AnalyseDouble.EssayerDeLire(court, out var relu) && relu.Equals(x)
                ? court
                : x.ToString("G17", CultureInfo.InvariantCulture);
        }

        static JValue N(double x) => new JValue(EcrireDouble(x));

        static JArray TableauDeNombres(IEnumerable<double> valeurs) => new JArray(valeurs.Select(N));

        static JArray Textes(IEnumerable<string> valeurs) => new JArray(valeurs.Select(v => new JValue(v)));

        /* ─── La lecture, champ par champ ───────────────────────────────────────────*/

        /// Un nombre fini, écrit en chaîne (notre format) ou en nombre JSON (un fichier
        /// édité à la main). NaN et les infinis sont refusés : aucun champ d'état n'en veut.
        static bool TenterNombre(JToken t, out double x)
        {
            x = 0;
            if (t == null) return false;
            if (t.Type == JTokenType.String) return AnalyseDouble.EssayerDeLire((string)t, out x) && EstFini(x);
            if (t.Type == JTokenType.Integer)
            {
                switch (((JValue)t).Value)
                {
                    case long l: x = l; return true;
                    case int i: x = i; return true;
                    case BigInteger b: x = (double)b; return EstFini(x);
                    default: return false;
                }
            }
            if (t.Type == JTokenType.Float) { x = (double)t; return EstFini(x); }
            return false;
        }

        static bool EstFini(double x) => !double.IsNaN(x) && !double.IsInfinity(x);

        static double Nombre(JToken t, double repli) => TenterNombre(t, out var x) ? x : repli;

        static bool TenterEntier(JToken t, out long n)
        {
            n = 0;
            if (t == null || t.Type != JTokenType.Integer) return false;
            switch (((JValue)t).Value)
            {
                case long l: n = l; return true;
                case int i: n = i; return true;
                default: return false;
            }
        }

        static int Entier(JToken t, int repli) =>
            TenterEntier(t, out var n) && n >= int.MinValue && n <= int.MaxValue ? (int)n : repli;

        static bool Booleen(JToken t, bool repli) => t != null && t.Type == JTokenType.Boolean ? (bool)t : repli;

        static JObject Objet(JToken t) => t as JObject ?? new JObject();

        static IReadOnlyList<string> ListeDeTextes(JToken t, IReadOnlyList<string> repli) =>
            t is JArray tableau
                ? tableau.Where(e => e.Type == JTokenType.String).Select(e => (string)e).ToArray()
                : repli;

        /// Une expédition illisible ou incomplète est une expédition absente : mieux vaut
        /// la perdre que d'en inventer une. De même pour une tribu ou un lieu que ce jeu ne
        /// connaît pas, ou un lieu sans durée ni chance d'expédition : l'arrivée lèverait à chaque pas.
        static EtatExpedition LireExpedition(JToken t)
        {
            if (!(t is JObject o)) return null;
            if (o["espece"]?.Type != JTokenType.String || o["lieu"]?.Type != JTokenType.String) return null;
            if (!TenterNombre(o["secondesRestantes"], out var secondes)) return null;
            var lieu = Assises.ParId((string)o["lieu"]);
            if (Especes.ParId((string)o["espece"]) == null || lieu == null) return null;
            if (lieu.Rang < 1 || lieu.Rang > Math.Min(Constantes.DUREES_D_EXPEDITION_SECONDES.Count, Constantes.CHANCES_DE_RELIQUE.Count)) return null;
            // #65 : le rendement et la base, absents d'un voyage parti avant le rendement variable.
            // Un rendement hors de la plage, ou sans sa base, est ignoré : le voyage garde sa
            // promesse figée, comme un ancien, plutôt qu'un rendement inventé.
            int? rendement = null;
            Decimal? b = null;
            if (o["rendementPourcent"]?.Type == JTokenType.Integer && o["base"] != null)
            {
                var r = (long)o["rendementPourcent"];
                if (r >= Constantes.RENDEMENT_MIN_POURCENT && r <= Constantes.RENDEMENT_MAX_POURCENT)
                {
                    rendement = (int)r;
                    b = DeserialiserDecimal(o["base"], Decimal.Zero);
                }
            }
            return new EtatExpedition((string)o["espece"], (string)o["lieu"], secondes,
                DeserialiserDecimal(o["manaPromis"], Decimal.Zero), rendement, b,
                Enum.TryParse<ButDeVoyage>((string)(o["but"] as JValue), out var but) ? but : ButDeVoyage.Mana,
                Math.Max(0, Entier(o["vie"], 0)), Booleen(o["traverse"], false));
        }

        /* ─── La boucle des reliques (étape 2, 2026-12-27) ──────────────────────────
         * Deux objets optionnels, `cycle.boucle` et `permanent.boucle`, écrits seulement quand la partie
         * est entrée dans la boucle. Une save d'avant les relit absents, et y entre au chargement
         * (`BoucleDesReliques.Entrer`). `VERSION_SAVE` ne bouge pas. Un identifiant inconnu tombe,
         * une valeur hors bornes y est ramenée. */

        static JObject Table<T>(IReadOnlyDictionary<string, T> table, Func<T, JToken> ecrire)
        {
            var o = new JObject();
            foreach (var p in table) o[p.Key] = ecrire(p.Value);
            return o;
        }

        static IReadOnlyDictionary<string, T> LireTable<T>(JToken jeton, IEnumerable<string> registre, Func<JToken, T> lire, Func<T, bool> garder)
        {
            var lue = new Dictionary<string, T>();
            if (jeton is JObject o)
                foreach (var id in registre.OrderBy(x => x, StringComparer.Ordinal))
                    if (o[id] != null) { var v = lire(o[id]); if (garder(v)) lue[id] = v; }
            return lue;
        }

        static JObject EcrireLaBoucle(BoucleDeVie b)
        {
            var o = new JObject
            {
                ["fouilles"] = new JArray(b.Fouilles.Select(f => f.Tribu == null
                    ? new JObject { ["cavite"] = f.Cavite }
                    : new JObject { ["cavite"] = f.Cavite, ["tribu"] = f.Tribu })),
                ["travaux"] = Table(b.Travaux, v => new JValue(v)),
                ["reprises"] = Table(b.Reprises, v => N(v)),
                ["recreusees"] = Textes(b.Recreusees),
                ["retenues"] = Textes(b.Retenues),
            };
            if (b.Suivante != null) o["suivante"] = b.Suivante;
            if (b.Elan) o["elan"] = true;
            if (b.SecondVoyage != null) o["secondVoyage"] = SerialiserExpedition(b.SecondVoyage);
            if (b.Portee != null) o["portee"] = b.Portee;
            return o;
        }

        static BoucleDeVie LireLaBoucleDeVie(JToken jeton)
        {
            if (!(jeton is JObject o)) return null;
            var cavites = RegistreDesFouilles.Toutes.Select(c => c.Id).ToList();
            var fouilles = new List<EtatFouille>();
            foreach (var f in (o["fouilles"] as JArray ?? new JArray()).OfType<JObject>())
            {
                var cavite = RegistreDesFouilles.ParId((string)(f["cavite"] as JValue));
                // Une fouille par lieu : une seconde, illisible ou inventée, est ignorée.
                if (cavite == null || fouilles.Any(x => RegistreDesFouilles.ParId(x.Cavite).Lieu == cavite.Lieu)) continue;
                var tribu = Especes.ParId((string)(f["tribu"] as JValue));
                fouilles.Add(new EtatFouille(cavite.Id, tribu != null && tribu.Assise == cavite.Lieu ? tribu.Id : null));
            }
            return new BoucleDeVie(fouilles,
                LireTable(o["travaux"], cavites, v => Math.Min(Entier(v, 0), Constantes.RANGS_DE_TRAVAUX), v => v > 0),
                LireTable(o["reprises"], cavites, v => Nombre(v, 0), v => v > 0),
                DansLeRegistre(o["recreusees"], cavites), DansLeRegistre(o["retenues"], cavites),
                RegistreDesFouilles.ParId((string)(o["suivante"] as JValue))?.Id, Booleen(o["elan"], false), LireExpedition(o["secondVoyage"]), Especes.ParId((string)(o["portee"] as JValue))?.Id);
        }

        static JObject EcrireLaBoucle(BouclePermanente b)
        {
            var o = new JObject
            {
                ["creuxDeDecouverte"] = Table(b.CreuxDeDecouverte, v => new JValue(v)),
                ["avancees"] = Table(b.Avancees, v => N(v)),
                ["fragments"] = b.Fragments,
                ["brisees"] = Textes(b.Brisees),
                ["eveils"] = Table(b.Eveils, v => new JValue(v)),
                ["fondues"] = Table(b.Fondues, v => new JValue(v)),
                ["corail"] = Textes(b.Corail),
                ["noyaux"] = Table(b.Noyaux ?? new Dictionary<string, int>(), v => new JValue(v)),
                ["savoir"] = b.Savoir,
                ["savoirs"] = Textes(b.Savoirs),
                ["lieuxVisites"] = Textes(b.LieuxVisites),
                ["exploitsPayes"] = Textes(b.ExploitsPayes),
            };
            if (b.DansLaGlace != null) o["dansLaGlace"] = b.DansLaGlace;
            if (b.EauBasse != null) o["eauBasse"] = new JObject { ["donne"] = N(b.EauBasse.Donne), ["cession"] = N(b.EauBasse.Cession) };
            if (b.Eaux != null)
            {
                o["eaux"] = new JObject { ["avancees"] = Table(b.Eaux.Avancees, v => new JValue(v)) };
                if (b.Eaux.Promise != null) o["eaux"]["promise"] = b.Eaux.Promise;
            }
            if (b.Royaume != null)
                o["royaume"] = new JObject
                {
                    ["reserve"] = SerialiserDecimal(b.Royaume.Reserve), ["avancee"] = SerialiserDecimal(b.Royaume.Avancee),
                    ["taches"] = Table(b.Royaume.Taches, t => new JValue(t.ToString())),
                    ["ouvrages"] = Textes(b.Royaume.Ouvrages),
                };
            if (b.Royaume?.Mesure is Decimal mesure) o["royaume"]["mesure"] = SerialiserDecimal(mesure);
            return o;
        }

        /// Les ouvrages se bâtissent dans l'ordre : on ne relit que ceux qui se suivent depuis le premier.
        static EtatRoyaume LireLeRoyaume(JToken jeton)
        {
            if (!(jeton is JObject o)) return null;
            var lus = ListeDeTextes(o["ouvrages"], new string[0]);
            var positif = new Func<JToken, Decimal>(v => { var d = DeserialiserDecimal(v, Decimal.Zero); return d.Gt(0) ? d : Decimal.Zero; });
            return new EtatRoyaume(positif(o["reserve"]), positif(o["avancee"]),
                LireTable(o["taches"], RegistreDesOuvrages.PEUPLES,
                    v => Enum.TryParse<Tache>((string)(v as JValue), out var t) && Enum.IsDefined(typeof(Tache), t) ? t : Tache.Capter, t => t != Tache.Capter),
                RegistreDesOuvrages.Tous.Select(x => x.Id).TakeWhile(lus.Contains).ToArray(),
                positif(o["mesure"]) is var mesure && mesure.Gt(0) ? mesure : (Decimal?)null);
        }

        static EtatRepresentant LireLEauBasse(JToken jeton)
        {
            if (!(jeton is JObject o)) return null;
            var cession = Nombre(o["cession"], 0);
            return new EtatRepresentant(Math.Max(0, Math.Min(Constantes.DON_A_L_EAU_BASSE_SECONDES, Nombre(o["donne"], 0))),
                Representants.CESSIONS.Contains(cession) ? cession : 0);
        }

        static EtatDesEaux LireLesEaux(JToken jeton, IReadOnlyList<string> reliques)
        {
            if (!(jeton is JObject o)) return null;
            var promise = (string)(o["promise"] as JValue);
            return new EtatDesEaux(LireTable(o["avancees"], Eaux.DeGestes, v => Math.Max(0, Entier(v, 0)), _ => true),
                reliques.Contains(promise) ? promise : null);
        }

        static BouclePermanente LireLaBouclePermanente(JToken jeton)
        {
            if (!(jeton is JObject o)) return null;
            var cavites = RegistreDesFouilles.Toutes.Select(c => c.Id).ToList();
            var reliques = Reliques.Toutes.Concat(Reliques.DeVoyage).Select(r => r.Id).ToList();
            var lieux = Assises.Toutes.Select(a => a.Id).ToList();
            var glace = (string)(o["dansLaGlace"] as JValue);
            var corail = BouclePermanente.VIDE with { Corail = DansLeRegistre(o["corail"], RegistreDuCorail.Finis.Select(n => n.Id)) };
            var noyaux = LireTable(o["noyaux"], RegistreDuCorail.Noyaux.Select(n => n.Id), v => Entier(v, 0), v => v > 0);
            return new BouclePermanente(
                LireTable(o["creuxDeDecouverte"], cavites, v => Math.Min(Entier(v, 0), Constantes.NOMBRE_DE_PALIERS), v => v > 0),
                LireTable(o["avancees"], cavites, v => Nombre(v, 0), v => v > 0),
                Math.Max(0, Entier(o["fragments"], 0)),
                ListeDeTextes(o["brisees"], new string[0]).Where(reliques.Contains).Distinct().ToArray(),
                LireTable(o["eveils"], reliques, v => Math.Min(Entier(v, 0), CorailNourri.EveilsAuPlus(corail)), v => v > 0),
                LireTable(o["fondues"], reliques, v => Math.Min(Entier(v, 0), CorailNourri.FontesAuPlus(corail)), v => v > 0),
                corail.Corail,
                Math.Max(0, Entier(o["savoir"], 0)),
                DansLeRegistre(o["savoirs"], RegistreDesSavoirs.Tous.Select(s => s.Id)),
                DansLeRegistre(o["lieuxVisites"], lieux), DansLeRegistre(o["exploitsPayes"], lieux),
                reliques.Contains(glace) ? glace : null, LireLeRoyaume(o["royaume"]), LireLEauBasse(o["eauBasse"]),
                LireLesEaux(o["eaux"], reliques), noyaux.Count > 0 ? noyaux : null);
        }

        /// Null quand aucune expédition n'est en route. Le rendement et la base ne s'écrivent que
        /// s'ils existent : un ancien voyage se réécrit à l'identique.
        static JObject SerialiserExpedition(EtatExpedition e)
        {
            if (e == null) return null;
            var o = new JObject
            {
                ["espece"] = e.Espece,
                ["lieu"] = e.Assise,
                ["secondesRestantes"] = N(e.SecondesRestantes),
                ["manaPromis"] = SerialiserDecimal(e.ManaPromis),
            };
            if (e.RendementPourcent.HasValue && e.Base.HasValue)
            {
                o["rendementPourcent"] = e.RendementPourcent.Value;
                o["base"] = SerialiserDecimal(e.Base.Value);
            }
            if (e.But != ButDeVoyage.Mana)
            {
                o["but"] = e.But.ToString();
                o["vie"] = e.Vie;
                if (e.Traverse) o["traverse"] = true;
            }
            return o;
        }

        /* ─── Sérialisation ─────────────────────────────────────────────────────────*/

        public static SaveSerialisee Serialiser(EtatJeu etat)
        {
            var c = etat.Cycle;
            var p = etat.Permanent;
            var t = etat.Telemetrie;

            var especes = new JObject();
            foreach (var e in Especes.Toutes)
                if (c.Especes.TryGetValue(e.Id, out var v))
                    especes[e.Id] = new JObject { ["debloquee"] = v.Debloquee, ["niveau"] = v.Niveau };

            var succes = Entrees(RegistreDesSucces.Tous.Select(s => s.Id), p.Succes);
            var chapitres = Entrees(Chapitres.Tous.Select(c => c.Id), p.Chapitres);

            var ameliorations = new JObject();
            foreach (var i in AmeliorationsDeRenaissance.Toutes)
                if (p.AmeliorationsDeRenaissance.TryGetValue(i.Id, out var rang))
                    ameliorations[i.Id] = rang;

            var bonus = new JObject();
            foreach (var b in RegistreDesBonus.Tous)
            {
                var rang = Economie.RangDeBonus(etat, b.Id);
                if (rang > 0) bonus[b.Id] = rang;
            }

            var compteurs = new JObject();
            foreach (BrancheTechnique branche in Enum.GetValues(typeof(BrancheTechnique)))
                if (p.CompteursTechnique.TryGetValue(branche, out var compteur))
                    compteurs[NomDeBranche(branche)] = N(compteur);

            // Le réglage n'est PAS écrit (R41) : il appartient à la version du jeu, pas à
            // la partie. Un réglage persisté figerait l'ancienne courbe dans les saves
            // existantes au moment même où l'on recalibre.
            var contenu = new JObject
            {
                ["prng"] = new JObject { ["graine"] = etat.Prng.Graine },
                ["tempsJeuSecondes"] = N(etat.TempsJeuSecondes),
                ["limiteDeContenu"] = etat.LimiteDeContenu,
                ["cycle"] = new JObject
                {
                    ["manaCourant"] = SerialiserDecimal(c.ManaCourant),
                    ["paliersOuverts"] = c.PaliersOuverts,
                    ["especes"] = especes,
                    ["productionPicParSeconde"] = SerialiserDecimal(c.ProductionPicParSeconde),
                    ["dureeSecondes"] = N(c.DureeSecondes),
                    ["acquisDeSejour"] = N(c.AcquisDeSejour),
                    ["niveauDuHeros"] = c.NiveauDuHeros,
                    ["bonus"] = bonus,
                    ["creuxDemandes"] = c.CreuxDemandes,
                    // Null quand aucune expédition n'est en route.
                    ["expedition"] = SerialiserExpedition(c.Expedition),
                    ["reliques"] = Textes(c.Reliques),
                },
                ["permanent"] = new JObject
                {
                    ["densites"] = TableauDeNombres(p.Densites),
                    ["souffle"] = SerialiserDecimal(p.Souffle),
                    ["contenanceMana"] = SerialiserDecimal(p.ContenanceMana),
                    ["couches"] = Textes(p.Couches),
                    ["profondeurMaxAtteinte"] = p.ProfondeurMaxAtteinte,
                    ["compteursTechnique"] = compteurs,
                    ["noeudsTechnique"] = Textes(p.NoeudsTechnique),
                    ["succes"] = succes,
                    ["nombreDeRenaissances"] = p.NombreDeRenaissances,
                    ["especesAyantAtteintCent"] = Textes(p.EspecesAyantAtteintCent),
                    ["manaAmbiant"] = SerialiserDecimal(p.ManaAmbiant),
                    ["heuresHorsLigneCreditees"] = N(p.HeuresHorsLigneCreditees),
                    ["ameliorations"] = ameliorations,
                    ["reliquesTrouvees"] = Textes(p.ReliquesTrouvees),
                    ["chapitres"] = chapitres,
                ["offrandes"] = p.Offrandes,
                },
                ["telemetrie"] = new JObject
                {
                    ["cycles"] = new JArray(t.Cycles.Select(m => new JObject
                    {
                        ["index"] = m.Index,
                        ["dureeEcouleeSecondes"] = N(m.DureeEcouleeSecondes),
                        ["paliersOuverts"] = m.PaliersOuverts,
                        ["productionPicParSeconde"] = SerialiserDecimal(m.ProductionPicParSeconde),
                        ["souffleGagne"] = SerialiserDecimal(m.SouffleGagne),
                    })),
                    ["secondesDepuisDernierSucces"] = N(t.SecondesDepuisDernierSucces),
                    ["intervallesEntreSucces"] = TableauDeNombres(t.IntervallesEntreSucces),
                },
            };
            // Le refuge (2026-12-09, D12) : deux clés OPTIONNELLES, écrites seulement quand elles
            // portent quelque chose. Une partie sans aménagement s'écrit donc exactement comme
            // avant, et `VERSION_SAVE` ne bouge pas.
            var tablePermanente = (JObject)contenu["permanent"];
            if (p.Amenagements.Count > 0) tablePermanente["amenagements"] = EcrireAmenagements(p.Amenagements);
            if (p.ScenesJouees.Count > 0) tablePermanente["scenesJouees"] = Textes(MisesEnScene.Toutes.Where(id => p.ScenesJouees.Contains(id)));
            // Décisions A à D (#164) : écrits seulement quand ils portent quelque chose.
            if (p.TribusAccueillies.Count > 0) tablePermanente["tribusAccueillies"] = Textes(p.TribusAccueillies);
            if (p.BonusAchetes.Count > 0) tablePermanente["bonusAchetes"] = Textes(p.BonusAchetes);
            if (p.NoeudsHerites.Count > 0) tablePermanente["noeudsHerites"] = Textes(p.NoeudsHerites);
            if (p.AutomatismesEnPause) tablePermanente["automatismesEnPause"] = true;
            // #88 : la faune observée, seulement quand il y en a.
            if (p.FauneObservee.Count > 0) tablePermanente["fauneObservee"] = Textes(p.FauneObservee);
            // Le monde continu (2026-12-16, #190, fiche N-4) : les cavités ouvertes dans la vie,
            // seulement quand il y en a. Une partie qui n'en ouvre aucune s'écrit comme avant.
            // Le Souffle de la vie (2026-12-21) : le débit de départ, seulement s'il est posé.
            if (c.ProductionDeDepartParSeconde.Gt(0))
                ((JObject)contenu["cycle"])["productionDeDepart"] = SerialiserDecimal(c.ProductionDeDepartParSeconde);
            // Sans capacité (2026-12-22) : la durée au dernier creux, seulement si elle est posée.
            if (c.DureeAuDernierCreux > 0)
                ((JObject)contenu["cycle"])["dureeAuDernierCreux"] = N(c.DureeAuDernierCreux);
            if (c.CavitesOuvertes.Count > 0)
                ((JObject)contenu["cycle"])["cavitesOuvertes"] = Textes(RegistreDesCavites.Toutes.Select(x => x.Id).Where(id => c.CavitesOuvertes.Contains(id)));
            if (c.Boucle != null) ((JObject)contenu["cycle"])["boucle"] = EcrireLaBoucle(c.Boucle);
            if (p.Boucle != null) tablePermanente["boucle"] = EcrireLaBoucle(p.Boucle);
            return new SaveSerialisee(etat.VersionSave, contenu);
        }

        /// Les aménagements dans l'ordre du registre ; `realiseAuCycle` absent tant que la
        /// proposition reste ouverte.
        static JObject EcrireAmenagements(IReadOnlyDictionary<string, EntreeDAmenagement> table)
        {
            var o = new JObject();
            foreach (var amenagement in Amenagements.Tous)
            {
                if (!table.TryGetValue(amenagement.Id, out var entree)) continue;
                var ligne = new JObject { ["decouvertAuCycle"] = entree.DecouvertAuCycle };
                if (entree.RealiseAuCycle.HasValue) ligne["realiseAuCycle"] = entree.RealiseAuCycle.Value;
                o[amenagement.Id] = ligne;
            }
            return o;
        }

        /// <summary>
        /// Relit les aménagements, défensivement (D12) : un identifiant inconnu est oublié, une
        /// date illisible ou négative aussi ; une entrée réalisée sans date de découverte est lue
        /// découverte à la même vie ; l'ordre est celui du registre. Rien n'est jamais réalisé
        /// par la lecture. Clé absente (toute save d'avant le refuge) : le repli, vide.
        /// </summary>
        static IReadOnlyDictionary<string, EntreeDAmenagement> LireAmenagements(JToken jeton, int renaissances,
            IReadOnlyDictionary<string, EntreeDAmenagement> repli)
        {
            if (!(jeton is JObject table)) return repli;
            var lus = new Dictionary<string, EntreeDAmenagement>();
            foreach (var amenagement in Amenagements.Tous)
            {
                if (!(table[amenagement.Id] is JObject v)) continue;
                int? realise = TenterEntier(v["realiseAuCycle"], out var r) && r >= 0 && r <= int.MaxValue ? (int)r : (int?)null;
                int decouvert;
                if (TenterEntier(v["decouvertAuCycle"], out var d) && d >= 0 && d <= int.MaxValue) decouvert = (int)d;
                else decouvert = realise ?? Math.Max(0, renaissances);
                // Une réalisation ne précède pas la découverte.
                if (realise.HasValue && decouvert > realise.Value) decouvert = realise.Value;
                lus[amenagement.Id] = new EntreeDAmenagement(decouvert, realise);
            }
            return lus;
        }

        /// Les mises en scène jouées : celles du registre seulement, sans doublon, dans son ordre.
        static IReadOnlyList<string> DansLeRegistre(JToken jeton, IEnumerable<string> registre)
        {
            if (!(jeton is JArray)) return new string[0];
            var lues = ListeDeTextes(jeton, new string[0]);
            return registre.Where(id => lues.Contains(id)).ToArray();
        }

        static IReadOnlyList<string> LireScenesJouees(JToken jeton, IReadOnlyList<string> repli)
        {
            if (!(jeton is JArray)) return repli;
            var lues = ListeDeTextes(jeton, repli);
            return MisesEnScene.Toutes.Where(id => lues.Contains(id)).ToArray();
        }

        static string NomDeRegistre(PalierDeVoix palier) => palier.ToString().ToLowerInvariant();

        static string NomDeBranche(BrancheTechnique branche) => branche.ToString().ToLowerInvariant();

        /// <summary>
        /// Le fichier tout entier : la save, et `dernierInstantMs` à côté de l'état, comme
        /// avant — c'est de lui que le crédit hors ligne part au retour.
        /// </summary>
        public static JObject ComposerLeFichier(SaveSerialisee save, long dernierInstantMs) =>
            new JObject
            {
                ["versionSave"] = save.VersionSave,
                ["contenu"] = save.Contenu,
                ["dernierInstantMs"] = dernierInstantMs,
            };

        /* ─── Migration ─────────────────────────────────────────────────────────────*/

        public static JObject Migrer(SaveSerialisee save)
        {
            // Une save plus récente que le jeu ne se lit pas « au mieux » : ses champs ont
            // peut-être changé de sens, et la charger à moitié en coûterait autant qu'un wipe.
            if (save.VersionSave > Constantes.VERSION_SAVE)
                throw new InvalidOperationException(
                    $"Save d'une version plus récente que le jeu : {save.VersionSave} > {Constantes.VERSION_SAVE}");
            var contenu = save.Contenu;
            for (var version = save.VersionSave; version < Constantes.VERSION_SAVE; version++)
            {
                if (!MIGRATIONS.TryGetValue(version, out var migration))
                    throw new InvalidOperationException($"Migration de save manquante : version {version} → {version + 1}");
                contenu = migration(contenu);
            }
            return contenu;
        }

        /* ─── Désérialisation ───────────────────────────────────────────────────────*/

        /// Une table d'entrées (succès, chapitres) dans l'ordre de son registre.
        static JObject Entrees(IEnumerable<string> ids, IReadOnlyDictionary<string, EntreeDeSucces> table)
        {
            var o = new JObject();
            foreach (var id in ids)
                if (table.TryGetValue(id, out var entree))
                    o[id] = new JObject { ["obtenuAuCycle"] = entree.ObtenuAuCycle, ["registre"] = NomDeRegistre(entree.Registre) };
            return o;
        }

        /// Relit une table d'entrées ; un identifiant hors du registre est oublié.
        static IReadOnlyDictionary<string, EntreeDeSucces> LireEntrees(JToken jeton, IEnumerable<string> ids, int renaissances,
            IReadOnlyDictionary<string, EntreeDeSucces> repli)
        {
            if (!(jeton is JObject table)) return repli;
            var lus = new Dictionary<string, EntreeDeSucces>();
            foreach (var id in ids)
                if (table[id] is JObject v)
                    lus[id] = new EntreeDeSucces(
                        Entier(v["obtenuAuCycle"], renaissances),
                        // Un registre illisible reçoit le palier que les franchissements de
                        // la save impliquent : aucune autre valeur ne serait plus vraie.
                        Enum.TryParse<PalierDeVoix>(v["registre"]?.Type == JTokenType.String ? (string)v["registre"] : "", true, out var registre)
                            ? registre
                            : Voix.PalierApres(renaissances));
            return lus;
        }

        public static EtatJeu Deserialiser(SaveSerialisee save, EtatJeu repli)
        {
            var brut = Migrer(save);
            var cycle = Objet(brut["cycle"]);
            var permanent = Objet(brut["permanent"]);
            var telemetrie = Objet(brut["telemetrie"]);

            var cycleRepli = repli.Cycle;
            var permanentRepli = repli.Permanent;
            var telemetrieRepli = repli.Telemetrie;

            // Dans l'ordre du registre, jamais dans celui du fichier : deux parties de même
            // contenu doivent se sérialiser à l'identique, quel que soit l'ordre des clefs.
            IReadOnlyDictionary<string, EtatEspece> especes = cycleRepli.Especes;
            if (cycle["especes"] is JObject tableEspeces)
            {
                var lues = new Dictionary<string, EtatEspece>();
                foreach (var e in Especes.Toutes)
                    if (tableEspeces[e.Id] is JObject v)
                        lues[e.Id] = new EtatEspece(Booleen(v["debloquee"], false), Entier(v["niveau"], 0));
                especes = lues;
            }

            var renaissances = Entier(permanent["nombreDeRenaissances"], permanentRepli.NombreDeRenaissances);

            var succes = LireEntrees(permanent["succes"], RegistreDesSucces.Tous.Select(s => s.Id), renaissances, permanentRepli.Succes);
            // Absents d'une save d'avant le récit (2026-12-01) : aucun chapitre ouvert. Ceux dont le
            // seuil est déjà atteint s'ouvrent au premier pas, et le joueur rattrape l'histoire.
            var chapitres = LireEntrees(permanent["chapitres"], Chapitres.Tous.Select(c => c.Id), renaissances, permanentRepli.Chapitres);

            IReadOnlyDictionary<string, int> ameliorations = permanentRepli.AmeliorationsDeRenaissance;
            if (permanent["ameliorations"] is JObject tableAmeliorations)
            {
                var lues = new Dictionary<string, int>();
                foreach (var i in AmeliorationsDeRenaissance.Toutes)
                {
                    var rang = Entier(tableAmeliorations[i.Id], 0);
                    if (rang > 0) lues[i.Id] = rang;
                }
                ameliorations = lues;
            }

            // Absente d'une save écrite avant le 2026-10-10 : aucun bonus, comme une vie neuve.
            // Un rang lu est borné à son maximum, et un identifiant inconnu est ignoré.
            IReadOnlyDictionary<string, int> bonus = cycleRepli.Bonus;
            if (cycle["bonus"] is JObject tableBonus)
            {
                var lus = new Dictionary<string, int>();
                foreach (var b in RegistreDesBonus.Tous)
                {
                    var rang = Math.Min(Entier(tableBonus[b.Id], 0), b.RangMax);
                    if (rang > 0) lus[b.Id] = rang;
                }
                bonus = lus;
            }

            IReadOnlyDictionary<BrancheTechnique, double> compteurs = permanentRepli.CompteursTechnique;
            if (permanent["compteursTechnique"] is JObject tableCompteurs)
            {
                var lus = new Dictionary<BrancheTechnique, double>();
                foreach (BrancheTechnique branche in Enum.GetValues(typeof(BrancheTechnique)))
                    lus[branche] = Nombre(tableCompteurs[NomDeBranche(branche)],
                        permanentRepli.CompteursTechnique.TryGetValue(branche, out var defaut) ? defaut : 0);
                compteurs = lus;
            }

            // Un tableau de densités de la mauvaise longueur ne ferait que décaler les
            // paliers : on part du repli et l'on y écrit ce que la save porte.
            var densites = permanentRepli.Densites.ToArray();
            if (permanent["densites"] is JArray tableauDeDensites)
                for (var i = 0; i < densites.Length && i < tableauDeDensites.Count; i++)
                    densites[i] = Nombre(tableauDeDensites[i], densites[i]);

            IReadOnlyList<MesureDeCycle> cycles = telemetrieRepli.Cycles;
            if (telemetrie["cycles"] is JArray tableauDeCycles)
                cycles = tableauDeCycles.OfType<JObject>().Select(m => new MesureDeCycle(
                    Index: Entier(m["index"], 0),
                    DureeEcouleeSecondes: Nombre(m["dureeEcouleeSecondes"], 0),
                    PaliersOuverts: Entier(m["paliersOuverts"], 0),
                    ProductionPicParSeconde: DeserialiserDecimal(m["productionPicParSeconde"], Decimal.Zero),
                    SouffleGagne: DeserialiserDecimal(m["souffleGagne"], Decimal.Zero))).ToArray();

            IReadOnlyList<double> intervalles = telemetrieRepli.IntervallesEntreSucces;
            if (telemetrie["intervallesEntreSucces"] is JArray tableauDIntervalles)
                intervalles = tableauDIntervalles.Where(e => TenterNombre(e, out _)).Select(e => Nombre(e, 0)).ToArray();

            var graine = TenterEntier(Objet(brut["prng"])["graine"], out var g) && g >= 0 && g <= uint.MaxValue
                ? new EtatPrng((uint)g)
                : repli.Prng;

            // Une partie d'avant la boucle des reliques y entre ici ; hors de la boucle, rien ne bouge.
            return BoucleDesReliques.Entrer(new EtatJeu(
                VersionSave: Constantes.VERSION_SAVE,
                Prng: graine,
                TempsJeuSecondes: Nombre(brut["tempsJeuSecondes"], repli.TempsJeuSecondes),
                // Une save d'un jalon antérieur reprend la limite du jalon courant : une
                // assise livrée depuis ne doit pas rester fermée à qui jouait déjà.
                // Le plus grand des deux : une limite plus haute lue (une partie d'essai sur
                // tout le contenu) n'est pas rabotée pour autant.
                LimiteDeContenu: Math.Max(Entier(brut["limiteDeContenu"], repli.LimiteDeContenu), repli.LimiteDeContenu),
                // JAMAIS lu de la save (R41) : un réglage appartient à la version du jeu,
                // pas à la partie. `Serialiser` ne l'écrit pas ; s'il traînait dans un
                // vieux fichier, on l'ignorerait quand même.
                Reglage: repli.Reglage,
                Cycle: new EtatCycle(
                    ManaCourant: DeserialiserDecimal(cycle["manaCourant"], cycleRepli.ManaCourant),
                    PaliersOuverts: Entier(cycle["paliersOuverts"], cycleRepli.PaliersOuverts),
                    Especes: especes,
                    ProductionPicParSeconde: DeserialiserDecimal(cycle["productionPicParSeconde"], cycleRepli.ProductionPicParSeconde),
                    DureeSecondes: Nombre(cycle["dureeSecondes"], cycleRepli.DureeSecondes),
                    AcquisDeSejour: Nombre(cycle["acquisDeSejour"], cycleRepli.AcquisDeSejour),
                    NiveauDuHeros: Entier(cycle["niveauDuHeros"], cycleRepli.NiveauDuHeros),
                    Bonus: bonus,
                    CreuxDemandes: Entier(cycle["creuxDemandes"], cycleRepli.CreuxDemandes),
                    Expedition: LireExpedition(cycle["expedition"]),
                    Reliques: ListeDeTextes(cycle["reliques"], cycleRepli.Reliques),
                    // Absentes d'une save d'avant le monde continu (2026-12-16) : aucune cavité
                    // ouverte. Les identifiants que le registre ne connaît plus tombent.
                    CavitesOuvertes: DansLeRegistre(cycle["cavitesOuvertes"], RegistreDesCavites.Toutes.Select(x => x.Id)),
                    // Absent d'une save d'avant le 2026-12-21 : 0, la vie en cours paie comme avant.
                    ProductionDeDepartParSeconde: DeserialiserDecimal(cycle["productionDeDepart"], Decimal.Zero),
                    DureeAuDernierCreux: Nombre(cycle["dureeAuDernierCreux"], 0),
                    Boucle: LireLaBoucleDeVie(cycle["boucle"])),
                Permanent: new EtatPermanent(
                    Densites: densites,
                    Souffle: DeserialiserDecimal(permanent["souffle"], permanentRepli.Souffle),
                    ContenanceMana: DeserialiserDecimal(permanent["contenanceMana"], permanentRepli.ContenanceMana),
                    Couches: ListeDeTextes(permanent["couches"], permanentRepli.Couches),
                    ProfondeurMaxAtteinte: Entier(permanent["profondeurMaxAtteinte"], permanentRepli.ProfondeurMaxAtteinte),
                    CompteursTechnique: compteurs,
                    NoeudsTechnique: ListeDeTextes(permanent["noeudsTechnique"], permanentRepli.NoeudsTechnique),
                    Succes: succes,
                    NombreDeRenaissances: renaissances,
                    EspecesAyantAtteintCent: ListeDeTextes(permanent["especesAyantAtteintCent"], permanentRepli.EspecesAyantAtteintCent),
                    ManaAmbiant: DeserialiserDecimal(permanent["manaAmbiant"], permanentRepli.ManaAmbiant),
                    HeuresHorsLigneCreditees: Nombre(permanent["heuresHorsLigneCreditees"], permanentRepli.HeuresHorsLigneCreditees),
                    AmeliorationsDeRenaissance: ameliorations,
                    ReliquesTrouvees: ListeDeTextes(permanent["reliquesTrouvees"], permanentRepli.ReliquesTrouvees),
                    Chapitres: chapitres,
                    // Absentes d'une save d'avant la pierre (2026-12-02) : aucune offrande.
                    Offrandes: (int)Nombre(permanent["offrandes"], permanentRepli.Offrandes),
                    // Absents d'une save d'avant le refuge (2026-12-09) : tables vides. Le premier pas
                    // découvre ce que la partie a déjà mérité ; rien n'est réalisé par la lecture.
                    Amenagements: LireAmenagements(permanent["amenagements"], renaissances, permanentRepli.Amenagements),
                    ScenesJouees: LireScenesJouees(permanent["scenesJouees"], permanentRepli.ScenesJouees),
                    // Les identifiants que le registre ne connaît plus tombent ; l'ordre est le sien.
                    TribusAccueillies: DansLeRegistre(permanent["tribusAccueillies"], Especes.Toutes.Select(e => e.Id)),
                    BonusAchetes: DansLeRegistre(permanent["bonusAchetes"], RegistreDesBonus.Tous.Select(b => b.Id)),
                    NoeudsHerites: DansLeRegistre(permanent["noeudsHerites"], NoeudsTechnique.Tous.Select(n => n.Id)),
                    AutomatismesEnPause: permanent["automatismesEnPause"]?.Type == JTokenType.Boolean && (bool)permanent["automatismesEnPause"],
                    FauneObservee: DansLeRegistre(permanent["fauneObservee"], Observations.Faune),
                    Boucle: LireLaBouclePermanente(permanent["boucle"])),
                Telemetrie: new EtatTelemetrie(
                    Cycles: cycles,
                    SecondesDepuisDernierSucces: Nombre(telemetrie["secondesDepuisDernierSucces"], telemetrieRepli.SecondesDepuisDernierSucces),
                    IntervallesEntreSucces: intervalles)));
        }

        /* ─── Le fichier ────────────────────────────────────────────────────────────*/

        public static string CheminDeLaSauvegarde(string dossier) => Path.Combine(dossier, NOM_DU_FICHIER);

        /// <summary>
        /// Écrit la sauvegarde par un fichier temporaire puis un remplacement : une coupure
        /// au milieu de l'écriture laisse un `.tmp` bancal, jamais une sauvegarde
        /// tronquée — la précédente reste en place, intacte, jusqu'au remplacement.
        /// </summary>
        public static void Sauvegarder(string dossier, EtatJeu etat, long dernierInstantMs)
        {
            Directory.CreateDirectory(dossier);
            var cible = CheminDeLaSauvegarde(dossier);
            var temporaire = cible + SUFFIXE_TEMPORAIRE;
            var texte = ComposerLeFichier(Serialiser(etat), dernierInstantMs).ToString(Formatting.Indented);
            // Sans BOM : un fichier JSON qui en porte un déroute certains lecteurs.
            File.WriteAllText(temporaire, texte, new UTF8Encoding(false));
            TournerLesSecours(dossier, dernierInstantMs);
            Fichiers.Remplacer(temporaire, cible);
        }

        public static string CheminDeSecours(string dossier, int rang) =>
            Path.Combine(dossier, PREFIXE_DE_SECOURS + rang.ToString(CultureInfo.InvariantCulture) + ".json");

        /// L'instant de la copie de secours la plus récente, par dossier : relu du disque une
        /// fois, pas à chaque sauvegarde.
        static readonly Dictionary<string, long> dernierSecours = new Dictionary<string, long>();

        /// <summary>
        /// Avant que la nouvelle sauvegarde ne remplace l'ancienne, l'ancienne devient la
        /// copie de secours la plus récente, si la précédente a plus d'une heure : les autres
        /// reculent d'un rang, la plus vieille part. Une horloge qui recule (l'appareil remis à
        /// l'heure) fait une copie tout de suite plutôt que d'attendre qu'elle rattrape.
        ///
        /// Rien ici n'empêche la sauvegarde : une copie qui échoue (disque plein, fichier
        /// verrouillé) est une copie de moins, pas une partie perdue.
        /// </summary>
        static void TournerLesSecours(string dossier, long instantMs)
        {
            var cible = CheminDeLaSauvegarde(dossier);
            if (!File.Exists(cible)) return;
            var plusRecente = CheminDeSecours(dossier, 0);
            var clef = Path.GetFullPath(dossier);
            if (File.Exists(plusRecente))
            {
                if (!dernierSecours.TryGetValue(clef, out var derniere))
                {
                    derniere = InstantDuFichier(plusRecente) ?? long.MinValue;
                    dernierSecours[clef] = derniere;
                }
                if (instantMs >= derniere && instantMs - derniere < PERIODE_DE_SECOURS_MS) return;
            }
            try
            {
                var plusVieille = CheminDeSecours(dossier, COPIES_DE_SECOURS - 1);
                if (File.Exists(plusVieille)) File.Delete(plusVieille);
                for (var rang = COPIES_DE_SECOURS - 2; rang >= 0; rang--)
                {
                    var source = CheminDeSecours(dossier, rang);
                    if (File.Exists(source)) File.Move(source, CheminDeSecours(dossier, rang + 1));
                }
                File.Copy(cible, plusRecente);
                dernierSecours[clef] = instantMs;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Une copie de moins. La sauvegarde, elle, se fait.
            }
        }

        /// `dernierInstantMs` d'un fichier de partie, ou null s'il ne se lit pas.
        static long? InstantDuFichier(string chemin)
        {
            try
            {
                var racine = Lire(File.ReadAllText(chemin, Encoding.UTF8));
                return TenterEntier(racine["dernierInstantMs"], out var instant) ? instant : (long?)null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Charge la sauvegarde du dossier. Illisible — JSON tronqué, version inconnue, trou
        /// dans la chaîne de migrations : le fichier fautif est renommé en
        /// `idlepond.corrompue-&lt;horodatage&gt;.json` au lieu d'être écrasé. Une save
        /// illisible ne doit pas bloquer le jeu sur un écran blanc, ni détruire ce que le
        /// joueur pourrait encore faire relire. Absente ou illisible, la partie est reprise du
        /// `.tmp` complet ou d'une copie de secours s'il en reste une qui se lit (lot 6) ; sinon,
        /// une nouvelle partie.
        /// </summary>
        public static Chargement Charger(string dossier, IHorloge horloge)
        {
            var maintenant = horloge.MaintenantMs();
            var repli = Partie.NouvelEtat(horloge);
            var chemin = CheminDeLaSauvegarde(dossier);
            string misDeCote = null;
            if (File.Exists(chemin))
            {
                try
                {
                    var (etat, dernier) = LireLaPartie(File.ReadAllText(chemin, Encoding.UTF8), repli, maintenant);
                    return new Chargement(etat, dernier, false, null);
                }
                catch (Exception)
                {
                    // Toute cause : JSON tronqué, version inconnue, champ du mauvais type, fichier
                    // illisible. Une save qu'on ne sait pas lire est une save qu'on met de côté.
                    misDeCote = MettreDeCote(chemin, maintenant);
                }
            }

            // La sauvegarde manque ou ne se lit pas : avant de tout recommencer, ce qui reste.
            // D'abord le `.tmp` — sur WebGL, une coupure entre l'effacement et le déplacement le
            // laisse complet et plus récent que tout ; tronqué, il ne se lit pas et on passe.
            // Puis les copies de secours, de la plus récente à la plus ancienne.
            foreach (var candidat in Reprises(dossier))
            {
                if (!File.Exists(candidat)) continue;
                try
                {
                    var (etat, dernier) = LireLaPartie(File.ReadAllText(candidat, Encoding.UTF8), repli, maintenant);
                    return new Chargement(etat, dernier, false, misDeCote, candidat);
                }
                catch (Exception)
                {
                    // Illisible elle aussi : la suivante.
                }
            }
            return new Chargement(repli, maintenant, true, misDeCote);
        }

        static IEnumerable<string> Reprises(string dossier)
        {
            yield return CheminDeLaSauvegarde(dossier) + SUFFIXE_TEMPORAIRE;
            for (var rang = 0; rang < COPIES_DE_SECOURS; rang++) yield return CheminDeSecours(dossier, rang);
        }

        /// Le texte d'un fichier de partie, lu tout entier ou pas du tout.
        static (EtatJeu Etat, long DernierInstantMs) LireLaPartie(string texte, EtatJeu repli, long maintenant)
        {
            var racine = Lire(texte);
            if (!TenterEntier(racine["versionSave"], out var version) || version < int.MinValue || version > int.MaxValue)
                throw new InvalidDataException("versionSave absente ou illisible");
            if (!(racine["contenu"] is JObject contenu))
                throw new InvalidDataException("contenu absent ou illisible");
            var etat = Deserialiser(new SaveSerialisee((int)version, contenu), repli);
            // Absent, `dernierInstantMs` vaut maintenant : on ne crédite pas une absence
            // dont on ne connaît pas le début.
            var dernier = TenterEntier(racine["dernierInstantMs"], out var instant) ? instant : maintenant;
            return (etat, dernier);
        }

        /* ─── Le code de partie ─────────────────────────────────────────────────────*/

        /// <summary>
        /// La partie en un texte qu'on copie et qu'on colle ailleurs (lot 6, 2026-11-30) : le
        /// préfixe du format, puis le fichier de partie en base64 — une seule ligne, sans
        /// espace ni guillemet, qu'un champ de saisie ou une messagerie ne déforment pas. Pas
        /// de compression : le fichier est petit, et la compression n'est pas sûre sur toutes
        /// les cibles d'Unity.
        /// </summary>
        public static string Exporter(EtatJeu etat, long instantMs)
        {
            var texte = ComposerLeFichier(Serialiser(etat), instantMs).ToString(Formatting.None);
            return PREFIXE_DU_CODE + Convert.ToBase64String(new UTF8Encoding(false).GetBytes(texte));
        }

        /// <summary>
        /// Relit un code de partie. Tolère ce qu'un copier-coller ajoute : des blancs autour et
        /// des retours à la ligne au milieu. Ne lève jamais : un code faux rend un refus, que
        /// l'écran dit, et la partie en cours ne bouge pas.
        /// </summary>
        public static Import Importer(string code, IHorloge horloge)
        {
            if (string.IsNullOrWhiteSpace(code)) return new Import(null, Noyau.Donnees.Textes.Ecran.CODE_VIDE);
            var net = new string(code.Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (!net.StartsWith(PREFIXE_DU_CODE, StringComparison.Ordinal)) return new Import(null, Noyau.Donnees.Textes.Ecran.CODE_INCONNU);
            try
            {
                var texte = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(net.Substring(PREFIXE_DU_CODE.Length)));
                var (etat, _) = LireLaPartie(texte, Partie.NouvelEtat(horloge), horloge.MaintenantMs());
                return new Import(etat, null);
            }
            catch (Exception)
            {
                return new Import(null, Noyau.Donnees.Textes.Ecran.CODE_ABIME);
            }
        }

        /* ─── Le fichier de partie (#137, décision Q24 du 2026-12-09) ─────────────────*/

        /// Au-delà, un fichier choisi n'est pas une partie : on ne le lit pas.
        public const int TAILLE_MAX_D_UN_FICHIER = 4 * 1024 * 1024;

        /// <summary>
        /// La partie en fichier : le même texte que la sauvegarde `idlepond.json`, mis en
        /// forme pour rester lisible. Un fichier exporté se relit donc aussi en le renommant
        /// `idlepond.json` dans le dossier de sauvegarde, et un `idlepond.json` copié à la
        /// main s'importe comme un fichier exporté.
        /// </summary>
        public static string ExporterEnFichier(EtatJeu etat, long instantMs) =>
            ComposerLeFichier(Serialiser(etat), instantMs).ToString(Formatting.Indented);

        /// Le nom proposé au fichier exporté : `idlepond-partie-AAAAMMJJ-HHMMSS.json`, en UTC.
        public static string NomDuFichierExporte(long instantMs) =>
            "idlepond-partie-" + DateTimeOffset.FromUnixTimeMilliseconds(instantMs).UtcDateTime
                .ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json";

        /// <summary>
        /// Relit un fichier choisi, avec les mêmes garanties que le code : ne lève jamais, et
        /// rien n'est écrit ici. Un fichier qui contient un code de partie (un code gardé dans
        /// un `.txt`) se lit comme un code. `repli` : la partie dont le réglage est repris (l'atelier).
        /// </summary>
        public static Import ImporterUnFichier(string texte, IHorloge horloge, EtatJeu repli = null)
        {
            if (string.IsNullOrWhiteSpace(texte)) return new Import(null, Noyau.Donnees.Textes.Ecran.FICHIER_VIDE);
            if (texte.Length > TAILLE_MAX_D_UN_FICHIER) return new Import(null, Noyau.Donnees.Textes.Ecran.FICHIER_INCONNU);
            var net = texte.Trim().TrimStart('\uFEFF');
            if (net.StartsWith(PREFIXE_DU_CODE, StringComparison.Ordinal)) return Importer(net, horloge);
            if (!net.StartsWith("{", StringComparison.Ordinal)) return new Import(null, Noyau.Donnees.Textes.Ecran.FICHIER_INCONNU);
            try
            {
                var (etat, _) = LireLaPartie(net, repli ?? Partie.NouvelEtat(horloge), horloge.MaintenantMs());
                return new Import(etat, null);
            }
            catch (Exception)
            {
                return new Import(null, Noyau.Donnees.Textes.Ecran.FICHIER_ABIME);
            }
        }

        /// <summary>
        /// Copie la sauvegarde du dossier en `idlepond.avant-import-&lt;horodatage&gt;.json`
        /// avant qu'un import ne la remplace, comme avant une réinitialisation.
        /// </summary>
        public static string CopierAvantImport(string dossier, long instantMs) =>
            CopierAvant(dossier, "idlepond.avant-import", instantMs);

        /// Dates en chaînes : un texte qui ressemble à une date reste un texte.
        static JObject Lire(string texte)
        {
            using var lecteur = new JsonTextReader(new StringReader(texte)) { DateParseHandling = DateParseHandling.None };
            var jeton = JToken.ReadFrom(lecteur);
            return jeton as JObject ?? throw new InvalidDataException("la racine n'est pas un objet JSON");
        }

        /// <summary>
        /// <summary>
        /// Tout effacer (2026-12-23, l'auteur) : la sauvegarde, ses secours, les copies d'avant
        /// une réinitialisation ou un import, les fichiers temporaires, les réglages, le dernier
        /// regard, le journal, l'ancienne télémétrie et les relevés écrits ici. Seulement ce que le jeu écrit dans son dossier : les fichiers
        /// exportés par le joueur (`FichierDePartie`, ses documents) restent à lui. Rend le
        /// nombre de fichiers effacés ; un fichier qui résiste ne bloque pas les autres.
        /// </summary>
        /// Le fichier des réglages : nommé ici, que `MagasinDeReglages` (hors du code testé sans Unity) le relise.
        public const string NOM_DU_FICHIER_DES_REGLAGES = "reglages.json";

        public static int ToutEffacer(string dossier)
        {
            if (!Directory.Exists(dossier)) return 0;
            var effaces = 0;
            foreach (var chemin in Directory.GetFiles(dossier))
            {
                var nom = Path.GetFileName(chemin);
                var sansTemporaire = nom.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ? nom.Substring(0, nom.Length - 4) : nom;
                var duJeu = nom.StartsWith("idlepond.", StringComparison.OrdinalIgnoreCase)
                    || nom.StartsWith("idlepond-releve-", StringComparison.OrdinalIgnoreCase)
                    || sansTemporaire == NOM_DU_FICHIER_DES_REGLAGES || sansTemporaire == DernierRegard.NOM_DU_FICHIER
                    || sansTemporaire == JournalSurDisque.NOM_DU_FICHIER || sansTemporaire == PaquetDeReleve.ANCIENNE_TELEMETRIE;
                if (!duJeu) continue;
                try { File.Delete(chemin); effaces++; }
                // Un fichier verrouillé reste : la partie neuve s'écrit quand même par-dessus la sauvegarde.
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            return effaces;
        }

        /// Copie la sauvegarde du dossier en `idlepond.avant-reinitialisation-&lt;horodatage&gt;.json`
        /// avant qu'une réinitialisation ne la remplace : effacer sa partie se regrette, et
        /// la copie se relit en la renommant `idlepond.json`. Rend son chemin, ou null s'il
        /// n'y avait rien à copier.
        /// </summary>
        public static string CopierAvantReinitialisation(string dossier, long instantMs) =>
            CopierAvant(dossier, "idlepond.avant-reinitialisation", instantMs);

        static string CopierAvant(string dossier, string prefixe, long instantMs)
        {
            var chemin = CheminDeLaSauvegarde(dossier);
            if (!File.Exists(chemin)) return null;
            var destination = CheminLibre(dossier, prefixe, instantMs);
            File.Copy(chemin, destination);
            return destination;
        }

        /// Un nom horodaté qui n'écrase rien : deux copies dans la même milliseconde sont numérotées.
        static string CheminLibre(string dossier, string prefixe, long instantMs)
        {
            var horodatage = DateTimeOffset.FromUnixTimeMilliseconds(instantMs).UtcDateTime
                .ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
            var destination = Path.Combine(dossier, $"{prefixe}-{horodatage}.json");
            for (var n = 2; File.Exists(destination); n++)
                destination = Path.Combine(dossier, $"{prefixe}-{horodatage}-{n}.json");
            return destination;
        }

        /// Renomme le fichier fautif. Si le renommage échoue (fichier verrouillé), on rend
        /// null : la partie neuve démarre quand même, et le fichier sera remplacé à la
        /// prochaine sauvegarde.
        static string MettreDeCote(string chemin, long instantMs)
        {
            // Deux sauvegardes illisibles dans la même milliseconde : la seconde ne doit pas
            // écraser la première.
            var destination = CheminLibre(Path.GetDirectoryName(chemin), "idlepond.corrompue", instantMs);
            try
            {
                File.Move(chemin, destination);
                return destination;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
