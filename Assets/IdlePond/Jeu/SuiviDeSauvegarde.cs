using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace IdlePond.Jeu
{
    /// <summary>
    /// Ce qu'on sait de la dernière sauvegarde (ticket #50) — et rien de plus. Deux étapes :
    ///   1. l'écriture locale du fichier (`Persistance.Sauvegarder`) : réussie ou ratée ;
    ///   2. dans un navigateur, son enregistrement durable dans IndexedDB (`FS.syncfs`), que
    ///      le jslib confirme ou non. Hors navigateur, l'écriture locale EST durable.
    /// L'écran ne dit « enregistrée » que ce qui a été confirmé ; tant que le navigateur n'a pas
    /// répondu, il dit « en cours ». Une écriture ratée laisse la précédente intacte (fichier
    /// temporaire), et la boucle réessaie.
    /// </summary>
    public sealed class SuiviDeSauvegarde
    {
        public enum Etat { Aucune, Ecrite, EnCoursDEnregistrement, Enregistree, EchecDEcriture, EchecDEnregistrement }

        public Etat Courant { get; private set; } = Etat.Aucune;
        /// La dernière sauvegarde confirmée durable, en UTC ; null pendant la séance tant qu'il n'y en a pas.
        public DateTime? DerniereConfirmee { get; private set; }
        /// La dernière tentative (écriture ou enregistrement), en UTC.
        public DateTime? DerniereTentative { get; private set; }
        /// Le numéro de la dernière écriture réussie : une réponse du navigateur ne vaut que pour elle.
        public int Numero { get; private set; }
        readonly bool durableApresEcriture;

        /// `durableApresEcriture` : hors navigateur, le fichier écrit est déjà sur le disque.
        public SuiviDeSauvegarde(bool durableApresEcriture) => this.durableApresEcriture = durableApresEcriture;

        public void Ecrite(DateTime utc)
        {
            DerniereTentative = utc;
            Numero++;
            if (durableApresEcriture) Confirmer(utc);
            else Courant = Etat.EnCoursDEnregistrement;
        }

        public void EcritureRatee(DateTime utc)
        {
            DerniereTentative = utc;
            Courant = Etat.EchecDEcriture;
        }

        /// La réponse du navigateur : l'enregistrement dans IndexedDB a réussi, ou non.
        /// `numero` : l'écriture à laquelle le navigateur répond (-1 : sans précision). Une réponse
        /// tardive d'une écriture plus ancienne ne confirme pas la plus récente.
        public void Enregistrement(bool reussi, DateTime utc, int numero = -1)
        {
            if (Courant != Etat.EnCoursDEnregistrement) return;
            if (numero >= 0 && numero != Numero) return;
            if (reussi) Confirmer(utc);
            else Courant = Etat.EchecDEnregistrement;
        }

        void Confirmer(DateTime utc)
        {
            DerniereConfirmee = utc;
            Courant = Etat.Enregistree;
        }

        /* ─── La séance ─────────────────────────────────────────────────────────── */

        static SuiviDeSauvegarde courant;

        public static SuiviDeSauvegarde DeLaSeance =>
            courant ??= new SuiviDeSauvegarde(Application.platform != RuntimePlatform.WebGLPlayer);

        /// Pour les tests : repartir d'un suivi neuf.
        public static void Oublier() => courant = null;
    }

    /// <summary>
    /// Le pont vers le navigateur : demande à Emscripten d'écrire le système de fichiers dans
    /// IndexedDB, et reçoit la réponse par `SendMessage` (`Plugins/WebGL/Sauvegarde.jslib`).
    /// `autoSyncPersistentDataPath` le fait déjà après chaque écriture, sans rien dire : ici, on
    /// le demande pour en avoir la confirmation.
    /// </summary>
    public sealed class EnregistrementDuNavigateur : MonoBehaviour
    {
        public const string NOM_DE_L_OBJET = "EnregistrementDuNavigateur";
        /// Sans réponse en 10 s, le navigateur n'a pas confirmé : on le dit.
        const float DELAI_S = 10f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void IdlePondEnregistrerLaSauvegarde(int numero);
#endif

        static EnregistrementDuNavigateur instance;
        float echeance = -1f;
        int numero = -1;

        public static void Demander(int numero)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (instance == null)
            {
                var objet = new GameObject(NOM_DE_L_OBJET);
                DontDestroyOnLoad(objet);
                instance = objet.AddComponent<EnregistrementDuNavigateur>();
            }
            instance.echeance = Time.realtimeSinceStartup + DELAI_S;
            instance.numero = numero;
            try { IdlePondEnregistrerLaSauvegarde(numero); }
            catch (Exception e) { Debug.LogException(e); instance.Recu(numero + ":echec"); }
#endif
        }

        /// Appelé par le jslib : « numéro:ok » ou « numéro:echec ». Une réponse d'une demande
        /// plus ancienne que la dernière est ignorée.
        public void Recu(string issue)
        {
            var coupure = issue == null ? -1 : issue.IndexOf(':');
            if (coupure < 0 || !int.TryParse(issue.Substring(0, coupure), out var recu)) return;
            if (recu != numero) return;
            echeance = -1f;
            SuiviDeSauvegarde.DeLaSeance.Enregistrement(issue.Substring(coupure + 1) == "ok",
                HorlogeSysteme.MaintenantUtc(), recu);
        }

        void Update()
        {
            if (echeance > 0f && Time.realtimeSinceStartup > echeance) Recu(numero + ":echec");
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
