using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// Fait vibrer l'appareil (2026-12-01) — la durée vient de `Vibrations`, pure. Rien dans
    /// l'éditeur ni sur PC.
    ///
    ///   Android   le `Vibrator` du système, par JNI : `Handheld.Vibrate` ne vibre qu'une
    ///             demi-seconde, bien trop pour un toucher. Effet d'une durée donnée depuis
    ///             Android 8, l'ancienne méthode avant.
    ///   iOS       `Handheld.Vibrate` seulement, une seule force : on la garde aux grands
    ///             moments (ralliement, percée, renaissance), pas au toucher.
    ///   WebGL     `navigator.vibrate` (Plugins/WebGL/Vibrer.jslib) : Android oui, Safari non.
    ///
    /// Une vibration qui échoue (vibreur absent, permission refusée) ne doit rien casser : on
    /// la tait.
    /// </summary>
    public static class Vibreur
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void IdlePondVibrer(int millisecondes);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibreur;
        static bool introuvable;
        static int versionDAndroid = -1;
#endif

        public static void Vibrer(int millisecondes)
        {
            if (millisecondes <= 0) return;
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                VibrerSurAndroid(millisecondes);
#elif UNITY_IOS && !UNITY_EDITOR
                if (millisecondes >= Vibrations.RALLIEMENT_MS) Handheld.Vibrate();
#elif UNITY_WEBGL && !UNITY_EDITOR
                IdlePondVibrer(millisecondes);
#endif
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Vibration impossible : " + exception.Message);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void VibrerSurAndroid(long millisecondes)
        {
            // Jamais appelé : la référence à `Handheld.Vibrate` est ce qui fait ajouter par
            // Unity la permission VIBRATE au manifeste Android. Sans elle, le JNI échoue.
            if (millisecondes < 0) Handheld.Vibrate();

            if (introuvable) return;
            if (vibreur == null)
            {
                using (var joueur = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activite = joueur.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibreur = activite.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    versionDAndroid = version.GetStatic<int>("SDK_INT");
                if (vibreur == null) { introuvable = true; return; }
            }
            if (versionDAndroid >= 26)
            {
                using (var effets = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effet = effets.CallStatic<AndroidJavaObject>("createOneShot", millisecondes, -1))
                    vibreur.Call("vibrate", effet);
            }
            else vibreur.Call("vibrate", millisecondes);
        }
#endif
    }
}
