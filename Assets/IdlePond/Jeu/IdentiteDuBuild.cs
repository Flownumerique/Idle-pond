using System;
using UnityEngine;

namespace IdlePond.Jeu
{
    /// <summary>
    /// Ce build-ci : la version du jeu, le commit construit et la date de compilation UTC
    /// (ticket #48). Une seule source : le constructeur (`Editeur/Constructeur.cs`) écrit ce
    /// JSON une fois, l'embarque dans le build (`Resources/identite-du-build.json`) ET le pose à
    /// côté de `index.html` sous le nom `version.json`. L'écran lit la copie embarquée : il dit
    /// toujours le build qu'il fait tourner, quoi que serve un cache.
    ///
    /// Rien d'autre n'y entre : ni identifiant Vercel, ni chemin, ni secret. Dans l'éditeur ou un
    /// build fait à la main sans le constructeur, le fichier manque : l'identité est inconnue.
    /// </summary>
    [Serializable]
    public sealed class IdentiteDuBuild
    {
        public const string RESSOURCE = "identite-du-build";
        public const string FICHIER_PUBLIC = "version.json";

        public string version = "";
        public string commit = "";
        public string date_utc = "";
        public bool arbre_modifie;

        public bool Connue => !string.IsNullOrEmpty(commit);

        /// Les sept premiers caractères du SHA, comme `git rev-parse --short`.
        public string CommitCourt => string.IsNullOrEmpty(commit) ? "" : commit.Length > 7 ? commit.Substring(0, 7) : commit;

        public static IdentiteDuBuild Creer(string version, string commit, DateTime dateUtc, bool arbreModifie) =>
            new IdentiteDuBuild
            {
                version = version ?? "",
                commit = commit ?? "",
                date_utc = dateUtc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture),
                arbre_modifie = arbreModifie,
            };

        public string EnJson() => JsonUtility.ToJson(this, true);

        /// Un JSON illisible ou vide donne une identité inconnue, jamais une erreur.
        public static IdentiteDuBuild Lire(string json, string versionParDefaut)
        {
            IdentiteDuBuild lue = null;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { lue = JsonUtility.FromJson<IdentiteDuBuild>(json); }
                catch (ArgumentException) { lue = null; }
            }
            lue ??= new IdentiteDuBuild();
            if (string.IsNullOrEmpty(lue.version)) lue.version = versionParDefaut ?? "";
            return lue;
        }

        static IdentiteDuBuild courante;

        /// L'identité du build qui tourne, lue une fois.
        public static IdentiteDuBuild DuJeu()
        {
            if (courante != null) return courante;
            var ressource = Resources.Load<TextAsset>(RESSOURCE);
            courante = Lire(ressource != null ? ressource.text : null, Application.version);
            return courante;
        }
    }
}
