using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — le relevé d'une vraie partie (spec du 2026-12-02) : ce que le bouton « Envoyer
    /// le relevé » envoie au PC, ou télécharge. Un seul JSON :
    /// `{ version, envoyeLe, plateforme, ecran, journal: [...], telemetrieAncienne: [...], partie }`.
    ///
    /// Tout est lu dans le dossier de la save : le journal, l'ancienne `telemetrie.jsonl` (parties
    /// commencées avant le journal) et la save elle-même. Une ligne illisible — un plantage au
    /// milieu d'une écriture — est sautée ; un fichier absent donne un tableau vide.
    /// </summary>
    public static class PaquetDeReleve
    {
        public const int VERSION = 1;

        /// L'ancien fichier de télémétrie, une ligne par renaissance, écrit jusqu'au 2026-12-02.
        public const string ANCIENNE_TELEMETRIE = "telemetrie.jsonl";

        /// `performances` : la mesure en cours (#52), si le joueur l'a lancée ; sinon rien.
        public static string Construire(string dossier, long envoyeLeMs, string plateforme, string ecran, JObject performances = null)
        {
            var paquet = new JObject
            {
                ["version"] = VERSION,
                ["envoyeLe"] = envoyeLeMs,
                ["plateforme"] = plateforme,
                ["ecran"] = ecran,
                ["journal"] = Objets(JournalSurDisque.Lire(dossier)),
                ["telemetrieAncienne"] = Objets(LignesDe(Path.Combine(dossier, ANCIENNE_TELEMETRIE))),
                ["partie"] = LaPartie(Persistance.CheminDeLaSauvegarde(dossier)),
            };
            if (performances != null) paquet["performances"] = performances;
            return paquet.ToString(Formatting.None);
        }

        /// `idlepond-releve-AAAAMMJJ-HHMM.json`, en UTC.
        public static string NomDeFichier(long envoyeLeMs) =>
            "idlepond-releve-" + DateTimeOffset.FromUnixTimeMilliseconds(envoyeLeMs).UtcDateTime
                .ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".json";

        static JArray Objets(IEnumerable<string> lignes)
        {
            var tableau = new JArray();
            foreach (var ligne in lignes)
            {
                try { tableau.Add(JObject.Parse(ligne)); }
                catch (JsonException) { }
            }
            return tableau;
        }

        static IEnumerable<string> LignesDe(string chemin) =>
            File.Exists(chemin) ? File.ReadAllLines(chemin, Encoding.UTF8) : new string[0];

        static JToken LaPartie(string chemin)
        {
            if (!File.Exists(chemin)) return JValue.CreateNull();
            try { return JObject.Parse(File.ReadAllText(chemin, Encoding.UTF8)); }
            catch (JsonException) { return JValue.CreateNull(); }
        }
    }
}
