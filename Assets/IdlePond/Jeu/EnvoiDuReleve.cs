using System;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu
{
    /// <summary>
    /// L'attente d'un envoi, pure : un seul à la fois, clos une seule fois — par la réponse, ou en
    /// échec passé `DELAI_DE_SECURITE_S`. Un navigateur sans `AbortController`, ou un `SendMessage`
    /// perdu, ne doit pas laisser le bouton sur « Envoi… » pour toute la session.
    /// </summary>
    public sealed class AttenteDEnvoi
    {
        /// Plus long que les 10 s du jslib, pour laisser le téléchargement de repli répondre.
        public const double DELAI_DE_SECURITE_S = 20;

        Action<string> fini;
        double echeance;

        public bool EnCours => fini != null;

        public bool Commencer(Action<string> quandFini, double maintenantS)
        {
            if (EnCours) return false;
            fini = quandFini ?? (_ => { });
            echeance = maintenantS + DELAI_DE_SECURITE_S;
            return true;
        }

        public void Recu(string issue)
        {
            var rappel = fini;
            fini = null;
            rappel?.Invoke(issue);
        }

        public void Verifier(double maintenantS)
        {
            if (EnCours && maintenantS > echeance) Recu("echec");
        }
    }

    /// <summary>
    /// IdlePond — envoyer le relevé (spec du 2026-12-02).
    ///
    ///   Navigateur   `Plugins/WebGL/Releve.jslib` : POST au PC qui sert le jeu, téléchargement
    ///                sinon ; l'issue revient par `SendMessage` sur cet objet (`Recu`).
    ///   Ailleurs     le paquet s'écrit dans le dossier de la save, et le bouton dit où.
    ///
    /// Un seul envoi à la fois : un second appel pendant l'envoi est ignoré.
    /// </summary>
    public sealed class EnvoiDuReleve : MonoBehaviour
    {
        /// Le nom de l'objet que le jslib vise.
        public const string NOM_DE_L_OBJET = "EnvoiDuReleve";

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void IdlePondEnvoyerReleve(string paquet, string nomDeFichier);
#endif

        static EnvoiDuReleve instance;
        readonly AttenteDEnvoi attente = new AttenteDEnvoi();

        public bool EnCours => attente.EnCours;

        public static EnvoiDuReleve Obtenir()
        {
            if (instance != null) return instance;
            var objet = new GameObject(NOM_DE_L_OBJET);
            DontDestroyOnLoad(objet);
            instance = objet.AddComponent<EnvoiDuReleve>();
            return instance;
        }

        /// Ce que le bouton dit d'une issue : "envoye", "telecharge", "ecrit:<chemin>", sinon l'échec.
        public static string Libelle(string issue)
        {
            if (issue == "envoye") return E.RELEVE_ENVOYE;
            if (issue == "telecharge") return E.RELEVE_TELECHARGE;
            if (issue != null && issue.StartsWith("ecrit:", StringComparison.Ordinal))
                return string.Format(E.RELEVE_ECRIT, issue.Substring("ecrit:".Length));
            return E.RELEVE_ECHEC;
        }

        public void Envoyer(string paquet, string nomDeFichier, string dossier, Action<string> quandFini)
        {
            if (!attente.Commencer(quandFini, Time.realtimeSinceStartup)) return;
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                IdlePondEnvoyerReleve(paquet, nomDeFichier);
#else
                Directory.CreateDirectory(dossier);
                var chemin = Path.Combine(dossier, nomDeFichier);
                File.WriteAllText(chemin, paquet);
                Recu("ecrit:" + chemin);
#endif
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Recu("echec");
            }
        }

        /// Appelé par le jslib (`SendMessage`), ou directement hors navigateur.
        public void Recu(string issue) => attente.Recu(issue);

        void Update() => attente.Verifier(Time.realtimeSinceStartup);

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
