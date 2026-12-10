using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — la partie en fichier (#137, décision Q24 du 2026-12-09), à côté du code
    /// d'une ligne, qui reste.
    ///
    ///   Navigateur   `Plugins/WebGL/FichierDePartie.jslib` : le fichier se télécharge ;
    ///                l'ouverture passe par le sélecteur de fichiers du navigateur, et le texte
    ///                revient par `SendMessage` sur cet objet (`Recu`).
    ///   Ailleurs     le fichier s'écrit dans `Documents/IdlePond` (le dossier de sauvegarde
    ///                si Documents n'existe pas), et l'ouverture liste les fichiers de ce
    ///                dossier : un fichier venu d'ailleurs s'y dépose.
    ///
    /// Rien n'est écrit dans la partie ici : le texte lu passe par l'examen puis la
    /// confirmation, comme un code.
    /// </summary>
    public sealed class FichierDePartie : MonoBehaviour
    {
        public const string NOM_DE_L_OBJET = "FichierDePartie";

        /// Les fichiers proposés à l'ouverture, hors navigateur : les plus récents d'abord.
        public const int FICHIERS_PROPOSES = 6;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern int IdlePondTelechargerFichier(string texte, string nom);
        [DllImport("__Internal")]
        static extern void IdlePondChoisirFichier();
#endif

        static FichierDePartie instance;
        Action<string> enAttente;

        public static FichierDePartie Obtenir()
        {
            if (instance != null) return instance;
            var objet = new GameObject(NOM_DE_L_OBJET);
            DontDestroyOnLoad(objet);
            instance = objet.AddComponent<FichierDePartie>();
            return instance;
        }

        /// Vrai dans un navigateur : l'ouverture passe par le sélecteur, pas par une liste.
        public static bool ParLeNavigateur =>
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif

        /// <summary>
        /// Le dossier des fichiers de partie hors navigateur. `Documents/IdlePond` se retrouve
        /// sans chercher ; sur une plateforme sans Documents, le dossier de sauvegarde.
        /// </summary>
        public static string Dossier(string dossierDeSauvegarde)
        {
            try
            {
                var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(documents) && Directory.Exists(documents)) return Path.Combine(documents, "IdlePond");
            }
            catch (Exception) { }
            return dossierDeSauvegarde;
        }

        /// Enregistre le fichier ; rend le texte que le bouton affiche.
        public static string Enregistrer(string texte, string nom, string dossierDeSauvegarde)
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return IdlePondTelechargerFichier(texte, nom) == 1 ? E.FICHIER_TELECHARGE : E.FICHIER_ECHEC;
#else
                var dossier = Dossier(dossierDeSauvegarde);
                Directory.CreateDirectory(dossier);
                var chemin = Path.Combine(dossier, nom);
                File.WriteAllText(chemin, texte);
                return string.Format(E.FICHIER_ENREGISTRE, chemin);
#endif
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return E.FICHIER_ECHEC;
            }
        }

        /// Hors navigateur : les fichiers `.json` et `.txt` du dossier, les plus récents d'abord.
        public static IReadOnlyList<string> Proposes(string dossierDeSauvegarde)
        {
            try
            {
                var dossier = Dossier(dossierDeSauvegarde);
                if (!Directory.Exists(dossier)) return Array.Empty<string>();
                return Directory.GetFiles(dossier)
                    .Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .Take(FICHIERS_PROPOSES)
                    .ToArray();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Array.Empty<string>();
            }
        }

        /// Le texte d'un fichier proposé, ou null s'il ne se lit pas (trop gros compris).
        public static string Lire(string chemin)
        {
            try
            {
                if (new FileInfo(chemin).Length > Persistance.TAILLE_MAX_D_UN_FICHIER) return "";
                return File.ReadAllText(chemin);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        /// <summary>
        /// Navigateur : ouvre le sélecteur ; `recu` reçoit le texte (vide si le fichier est
        /// vide ou trop gros), ou null si l'ouverture a échoué ou a été annulée. Une seule
        /// ouverture à la fois.
        /// </summary>
        public void Choisir(Action<string> recu)
        {
            if (enAttente != null) return;
            enAttente = recu ?? (_ => { });
#if UNITY_WEBGL && !UNITY_EDITOR
            try { IdlePondChoisirFichier(); }
            catch (Exception e) { Debug.LogException(e); Recu("echec"); }
#else
            Recu("echec");
#endif
        }

        /// Appelé par le jslib : « ok:texte », « echec » ou « annule ».
        public void Recu(string issue)
        {
            var rappel = enAttente;
            enAttente = null;
            rappel?.Invoke(issue != null && issue.StartsWith("ok:", StringComparison.Ordinal) ? issue.Substring(3) : null);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
