using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace IdlePond.Editeur
{
    /// <summary>
    /// Les builds de prototype, à tester hors de l'éditeur. Chacun va dans `Build/&lt;cible&gt;/`
    /// (jamais versionné) et prend les scènes des Build Settings, dans leur ordre.
    ///
    ///   outils/unity.sh build webgl     — à ouvrir dans le navigateur du téléphone
    ///   outils/unity.sh build windows
    ///   outils/unity.sh build android   — demande le module Android de Unity Hub
    /// </summary>
    public static class Constructeur
    {
        const string RACINE = "Build";

        [MenuItem("IdlePond/Build/WebGL (navigateur, téléphone)")]
        public static void WebGL()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // Le navigateur décompresse lui-même : n'importe quel serveur statique suffit,
            // sans en-tête `Content-Encoding` à régler.
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            // Le gabarit du projet (Assets/WebGLTemplates/IdlePond) : la toile prend toute la
            // fenêtre, sans zoom ni défilement, comme sur un téléphone.
            PlayerSettings.WebGL.template = "PROJECT:IdlePond";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            Construire(BuildTarget.WebGL, BuildTargetGroup.WebGL, Path.Combine(RACINE, "webgl"));
        }

        [MenuItem("IdlePond/Build/Windows")]
        public static void Windows() =>
            Construire(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone,
                Path.Combine(RACINE, "windows", "IdlePond.exe"));

        [MenuItem("IdlePond/Build/Android (APK)")]
        public static void Android()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "fr.flownumerique.idlepond");
            Construire(BuildTarget.Android, BuildTargetGroup.Android, Path.Combine(RACINE, "android", "IdlePond.apk"));
        }

        static void Construire(BuildTarget cible, BuildTargetGroup groupe, string sortie)
        {
            if (!BuildPipeline.IsBuildTargetSupported(groupe, cible))
                Echouer($"Le module {cible} n'est pas installé : l'ajouter dans Unity Hub (Installs ▸ 6000.6.3f1 ▸ Add modules).");

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) Echouer("Aucune scène dans les Build Settings : lancer « IdlePond ▸ Générer les scènes ».");

            // Ticket #48 : l'identité du build, écrite une fois, embarquée et publiée telle quelle.
            var identite = IdlePond.Jeu.IdentiteDuBuild.Creer(PlayerSettings.bundleVersion, LeCommit(out var modifie), DateTime.UtcNow, modifie);
            var json = identite.EnJson();
            var ressource = Path.Combine(DOSSIER_DES_RESSOURCES, IdlePond.Jeu.IdentiteDuBuild.RESSOURCE + ".json");
            var dossierNeuf = !Directory.Exists(DOSSIER_DES_RESSOURCES);
            Directory.CreateDirectory(DOSSIER_DES_RESSOURCES);
            File.WriteAllText(ressource, json);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            BuildReport rapport;
            try
            {
                rapport = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = sortie,
                    target = cible,
                    targetGroup = groupe,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                // Hors build, l'identité est inconnue : l'éditeur ne prétend pas être un build publié.
                AssetDatabase.DeleteAsset(ressource);
                if (dossierNeuf) AssetDatabase.DeleteAsset(DOSSIER_DES_RESSOURCES);
            }
            if (rapport.summary.result == BuildResult.Succeeded)
            {
                var dossier = Path.HasExtension(sortie) ? Path.GetDirectoryName(sortie) : sortie;
                File.WriteAllText(Path.Combine(dossier, IdlePond.Jeu.IdentiteDuBuild.FICHIER_PUBLIC), json);
                Debug.Log($"[Constructeur] identité : {identite.version} · {identite.commit} · {identite.date_utc}" +
                          (modifie ? " (arbre modifié)" : ""));
            }

            var resume = rapport.summary;
            Debug.Log($"[Constructeur] {cible} : {resume.result} — {resume.totalSize / (1024 * 1024)} Mo, " +
                      $"{resume.totalErrors} erreur(s), {resume.totalTime.TotalSeconds:F0} s → {sortie}");
            if (resume.result != BuildResult.Succeeded) Echouer($"Le build {cible} a échoué ({resume.result}).");
        }

        const string DOSSIER_DES_RESSOURCES = "Assets/IdlePond/Jeu/Resources";

        /// Le SHA complet construit : `IDLEPOND_COMMIT` (posé par outils/publier-webgl.sh), sinon
        /// `git rev-parse HEAD`. `modifie` : l'arbre a des changements non commités. Sans git,
        /// une chaîne vide : l'identité reste « inconnue ».
        static string LeCommit(out bool modifie)
        {
            var etat = Git("status --porcelain");
            modifie = !string.IsNullOrWhiteSpace(etat);
            var impose = Environment.GetEnvironmentVariable("IDLEPOND_COMMIT");
            if (!string.IsNullOrWhiteSpace(impose)) return impose.Trim();
            return (Git("rev-parse HEAD") ?? "").Trim();
        }

        static string Git(string arguments)
        {
            try
            {
                var info = new ProcessStartInfo("git", arguments)
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Directory.GetCurrentDirectory(),
                };
                using var processus = Process.Start(info);
                var sortie = processus.StandardOutput.ReadToEnd();
                processus.WaitForExit(10000);
                return processus.ExitCode == 0 ? sortie : null;
            }
            catch (Exception) { return null; }
        }

        /// En batch, un code de sortie non nul ; dans l'éditeur, une exception lisible.
        static void Echouer(string message)
        {
            Debug.LogError("[Constructeur] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException(message);
        }
    }
}
