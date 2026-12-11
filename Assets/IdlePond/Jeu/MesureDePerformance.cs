using System;
using UnityEngine;
using UnityEngine.Profiling;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — la mesure des performances, à la demande (#52). Lancée depuis Réglages ▸
    /// À propos, elle compte chaque image (`MesureDesImages`), relève la mémoire chaque
    /// seconde, et affiche une ligne discrète en haut de l'écran. Le relevé envoyé au PC
    /// emporte la mesure en cours. Elle ne touche ni à la partie ni aux réglages ; arrêtée,
    /// elle disparaît, et la séance suivante repart sans elle.
    ///
    /// Protocole : `docs/etudes/PROTOCOLE-PERFORMANCES.md`.
    /// </summary>
    public sealed class MesureDePerformance : MonoBehaviour
    {
        public const string NOM_DE_L_OBJET = "MesureDePerformance";

        static MesureDePerformance instance;
        MesureDesImages mesure;
        float depuisLaMemoire;
        GUIStyle style;
        string ligne = "";

        /// La mesure en cours, ou null.
        public static MesureDesImages Courante => instance != null ? instance.mesure : null;

        public static bool EnCours => instance != null;

        /// Lance la mesure si elle ne tourne pas, l'arrête sinon. Rend vrai si elle tourne.
        public static bool Basculer(Func<string, string> contexte = null)
        {
            if (instance != null)
            {
                Destroy(instance.gameObject);
                instance = null;
                return false;
            }
            var objet = new GameObject(NOM_DE_L_OBJET);
            DontDestroyOnLoad(objet);
            instance = objet.AddComponent<MesureDePerformance>();
            instance.mesure = new MesureDesImages();
            var c = instance.mesure.Contexte;
            var identite = IdentiteDuBuild.DuJeu();
            c["version"] = identite.version;
            c["commit"] = identite.CommitCourt;
            c["plateforme"] = Application.platform.ToString();
            c["appareil"] = SystemInfo.deviceModel;
            c["systeme"] = SystemInfo.operatingSystem;
            c["processeur"] = SystemInfo.processorType;
            c["graphisme"] = SystemInfo.graphicsDeviceName;
            c["ecran"] = $"{Screen.width}x{Screen.height}";
            c["debut"] = HorlogeSysteme.MaintenantUtc().ToString("o");
            if (contexte != null)
                foreach (var cle in new[] { "energie", "cadence", "creux", "tribus" })
                {
                    var valeur = contexte(cle);
                    if (valeur != null) c[cle] = valeur;
                }
            return true;
        }

        void Update()
        {
            if (mesure == null) return;
            mesure.Image(Time.unscaledDeltaTime);
            depuisLaMemoire += Time.unscaledDeltaTime;
            if (depuisLaMemoire < 1f) return;
            depuisLaMemoire = 0f;
            var octets = Profiler.GetTotalAllocatedMemoryLong();
            if (octets <= 0) octets = GC.GetTotalMemory(false);
            mesure.Memoire(octets);
            mesure.Contexte["ecran"] = $"{Screen.width}x{Screen.height}";
            ligne = mesure.Resume();
        }

        void OnGUI()
        {
            if (mesure == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 60) };
                style.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            }
            GUI.Label(new Rect(8, 4, Screen.width - 16, style.fontSize * 2), ligne, style);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
