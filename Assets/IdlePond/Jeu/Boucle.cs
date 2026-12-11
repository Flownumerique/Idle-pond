using System;
using IdlePond.Noyau;
using UnityEngine;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — la boucle de `Mare.unity` : l'unique pont entre l'horloge d'Unity et la
    /// `Partie`, qui n'en sait rien.
    ///
    /// Elle cumule le temps des images, avance la partie par pas FIXES de
    /// `PERIODE_DE_TICK_MS` — le pas du noyau doit rester homogène (§11), jamais « le
    /// temps de l'image » — et sauvegarde toutes les 10 s, à la mise en pause et à la
    /// sortie. Au retour de pause, `Partie.Reprendre` crédite l'absence : la même
    /// fonction qu'au démarrage.
    ///
    /// Si personne n'a installé de partie (on a lancé `Mare.unity` seule dans l'éditeur),
    /// elle en crée une : la scène reste jouable sans passer par `Demarrage.unity`.
    /// </summary>
    // Avant tout autre script : leur `OnEnable` lit `ServicesDePartie`, et la partie doit
    // exister quand ils le font — y compris quand c'est cette boucle qui la crée.
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class Boucle : MonoBehaviour
    {
        const double PERIODE_DE_TICK_S = Constantes.PERIODE_DE_TICK_MS / 1000.0;
        const double PERIODE_DE_SAUVEGARDE_S = 10.0;
        /// Une image plus longue qu'une seconde (point d'arrêt, fenêtre déplacée) ne se
        /// rattrape pas pas à pas : le temps réellement absent est l'affaire du crédit hors ligne.
        const double IMAGE_MAXIMALE_S = 1.0;

        Partie partie;
        MagasinDeReglages reglages;
        string dossier;
        /// Le journal de la partie (télémétrie, 2026-12-02), vidé sur le disque à chaque sauvegarde.
        Journal journal;
        /// Le temps de mur au premier plan depuis la dernière ligne `session`.
        double dureeDeLaSession;
        /// Le nombre de renaissances déjà relevé : chaque renaissance de plus écrit une ligne.
        int renaissancesRelevees;
        double cumul;
        double depuisLaSauvegarde;
        /// Vrai tant qu'aucun pas n'a eu lieu depuis la dernière écriture : évite d'écrire
        /// deux fois de suite (pause puis sortie) la même partie.
        bool sauvegardeAJour;
        /// Le repos du joueur, pour l'économie d'énergie (2026-12-01).
        readonly Energie energie = new Energie();
        Vector3 derniereSouris;

        /// <summary>
        /// La partie courante, créée au besoin. Un seul chemin de création pour toute la
        /// scène : la boucle, la scène dessinée et l'interface la demandent ici.
        /// </summary>
        public static Partie ObtenirOuCreerLaPartie() =>
            ServicesDePartie.ObtenirOuCreer(() => Partie.Ouvrir(new HorlogeSysteme(), DossierDeSauvegarde()));

        /// <summary>
        /// Les réglages du joueur, ouverts au besoin, dans le même dossier que la partie. Un
        /// fichier illisible le dit une fois dans la console : les défauts sont en place, et
        /// il sera remplacé au premier changement.
        /// </summary>
        public static MagasinDeReglages ObtenirOuCreerLesReglages() =>
            ServicesDePartie.ObtenirOuCreerLesReglages(() =>
            {
                var magasin = MagasinDeReglages.Ouvrir(DossierDeSauvegarde());
                if (magasin.FichierIllisible)
                    Debug.LogWarning($"Réglages illisibles ({magasin.Chemin}) : les défauts sont en place.");
                return magasin;
            });

        /// Le journal de la boucle active, pour que l'interface y marque les coupures (partie
        /// effacée, partie importée). Null sans boucle.
        public static Journal JournalCourant { get; private set; }

        /// Le dossier de la partie : celui du joueur, sauf si un atelier l'a redirigé.
        public static string DossierDeSauvegarde() => ServicesDePartie.DossierDeSauvegardeRedirige ?? Application.persistentDataPath;

        /// <summary>
        /// Le projet active les options d'entrée en Play Mode : si le rechargement du domaine
        /// est un jour coupé, la partie statique d'une session d'éditeur survivrait à la
        /// suivante, avec son horloge et son dernier instant. On l'oublie avant chaque
        /// lancement, pour que chaque Play reparte du disque.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLaPartieDuLancementPrecedent() => ServicesDePartie.Oublier();

        void Awake()
        {
            // `persistentDataPath` ne se lit que sur le fil principal : on le garde ici.
            dossier = DossierDeSauvegarde();
            partie = ObtenirOuCreerLaPartie();
            reglages = ObtenirOuCreerLesReglages();
            renaissancesRelevees = partie.Etat.Permanent.NombreDeRenaissances;
            journal = new Journal(new HorlogeSysteme());
            JournalCourant = journal;
            active = this;
            partie.Touchee += NoterLeToucher;
            partie.EvenementsDeJeu += NoterLesEvenements;
            partie.SuccesDeclenches += NoterLesSucces;
            partie.AbsenceRelevee += NoterLAbsence;
            partie.LieuAtteint += NoterLeLieu;
            // L'absence de l'ouverture a été créditée avant qu'on écoute : elle précède la session.
            var ouverture = partie.PrendreLOuverture();
            if (ouverture != null)
            {
                NoterLAbsence(ouverture.Absence);
                foreach (var lieu in ouverture.Lieux) NoterLeLieu(lieu);
                if (ouverture.Succes.Count > 0) NoterLesSucces(ouverture.Succes);
            }
            Proteger(() => NoterLaSession("lancement"));
        }

        void OnDestroy()
        {
            if (partie != null)
            {
                partie.Touchee -= NoterLeToucher;
                partie.EvenementsDeJeu -= NoterLesEvenements;
                partie.SuccesDeclenches -= NoterLesSucces;
                partie.AbsenceRelevee -= NoterLAbsence;
                partie.LieuAtteint -= NoterLeLieu;
            }
            if (ReferenceEquals(JournalCourant, journal)) JournalCourant = null;
            if (active == this) active = null;
        }

        /* ─── Le journal (télémétrie, 2026-12-02) ───────────────────────────────────── */

        void NoterLeToucher(GainDuToucher _) => journal.Toucher();
        void NoterLesEvenements(System.Collections.Generic.IReadOnlyList<EvenementDeJeu> e) => Proteger(() => journal.Evenements(e, partie.Etat));
        void NoterLesSucces(System.Collections.Generic.IReadOnlyList<string> ids) => Proteger(() => journal.Succes(ids, partie.Etat));
        void NoterLAbsence(AbsenceMesuree mesure) => Proteger(() => journal.Absence(mesure, partie.Etat));
        void NoterLeLieu(string lieu) => Proteger(() => journal.Lieu(lieu, partie.Etat));

        void NoterLaSession(string raison)
        {
            dureeDeLaSession = 0;
            journal.Session(raison, partie.Etat, Application.platform.ToString(), $"{Screen.width}x{Screen.height}");
        }

        void Update()
        {
            if (partie == null) return;
            var dt = Math.Min(Time.unscaledDeltaTime, IMAGE_MAXIMALE_S);
            cumul += dt;
            while (cumul >= PERIODE_DE_TICK_S)
            {
                partie.Avancer(PERIODE_DE_TICK_S);
                cumul -= PERIODE_DE_TICK_S;
                sauvegardeAJour = false;
            }
            ReleverLesRenaissances();
            dureeDeLaSession += dt;
            Proteger(() => journal.Avancer(dt, partie.Etat));
            depuisLaSauvegarde += dt;
            if (depuisLaSauvegarde >= PERIODE_DE_SAUVEGARDE_S) Sauvegarder();
            Proteger(() => reglages.Avancer(dt));
            Proteger(() => SuivreLeRepos(dt));
        }

        /// <summary>
        /// En économie d'énergie, la cadence tombe quand personne ne joue, et remonte au premier
        /// geste : un toucher, un clic, une touche, la molette ou la souris qui bouge. Sans
        /// économie, `ImagesVisees` rend la cadence du réglage, que rien ici ne change.
        /// </summary>
        void SuivreLeRepos(double dt)
        {
            var souris = Input.mousePosition;
            var geste = Input.touchCount > 0 || Input.anyKey || Input.mouseScrollDelta.sqrMagnitude > 0
                        || (souris - derniereSouris).sqrMagnitude > 1f;
            derniereSouris = souris;
            energie.Avancer(dt, geste);
            AffichageDeLApplication.PoserLaCadence(
                Energie.ImagesVisees(reglages.Courants, AffichageDeLApplication.Mobile, energie.AuRepos));
        }

        /// <summary>
        /// Le jeu passe derrière une autre fenêtre, ou le téléphone change d'application : on
        /// se tait si le joueur l'a demandé. `AudioListener.pause` suspend tout, musique comme
        /// effets, et reprend où l'on en était.
        /// </summary>
        void OnApplicationFocus(bool aLeFocus)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Le navigateur n'envoie jamais `OnApplicationPause` : un onglet caché ou un
            // téléphone verrouillé n'arrive ici qu'en perte de focus. On le traite comme une
            // pause — écrire en partant, créditer l'absence au retour.
            OnApplicationPause(!aLeFocus);
#else
            Taire(!aLeFocus);
#endif
        }

        void Taire(bool enArrierePlan) =>
            AudioListener.pause = enArrierePlan && reglages != null && reglages.Courants.MuetEnArrierePlan;

        /// <summary>
        /// Une renaissance de plus : son cycle part dans la télémétrie. Un compte qui baisse,
        /// c'est une partie réinitialisée ou remplacée — on repart de là, sans rien écrire.
        /// </summary>
        void ReleverLesRenaissances()
        {
            var renaissances = partie.Etat.Permanent.NombreDeRenaissances;
            if (renaissances > renaissancesRelevees)
                Proteger(() => journal.Renaissance(Telemetrie.Relever(partie.Etat), partie.Etat));
            renaissancesRelevees = renaissances;
        }

        /// Une écriture de réglages ratée ne doit pas arrêter la partie : on la journalise,
        /// et le magasin réessaiera.
        static void Proteger(Action ecrire)
        {
            try { ecrire(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>
        /// Sur mobile, `true` précède la mise en arrière-plan, et rien ne garantit qu'on
        /// revienne : c'est le dernier moment sûr pour écrire. `false` crédite l'absence.
        /// Dans l'éditeur, le bouton Pause déclenche les mêmes appels.
        /// </summary>
        void OnApplicationPause(bool enPause)
        {
            if (partie == null) return;
            Taire(enPause);
            if (enPause)
            {
                Proteger(() => journal.Pause("pause", partie.Etat, dureeDeLaSession));
                Sauvegarder();
                Proteger(() => reglages?.Enregistrer());
                return;
            }
            partie.Reprendre();
            Proteger(() => NoterLaSession("retour"));
            // Le temps d'avant la pause n'est pas du temps à jouer : il vient d'être crédité.
            cumul = 0;
            depuisLaSauvegarde = 0;
            sauvegardeAJour = false;
        }

        void OnApplicationQuit()
        {
            if (partie != null) Proteger(() => journal.Pause("sortie", partie.Etat, dureeDeLaSession));
            if (partie != null && !sauvegardeAJour) Sauvegarder();
            else if (partie != null) ViderLeJournal();
            Proteger(() => reglages?.Enregistrer());
        }

        static Boucle active;

        /// <summary>
        /// « Sauvegarder maintenant » (ticket #50, revue #66) : le même chemin que la sauvegarde
        /// périodique. Refusé (faux) sans boucle, ou tant que le navigateur n'a pas répondu à la
        /// précédente : deux demandes ne se croisent pas. Ce qui est confirmé se lit ensuite
        /// dans `SuiviDeSauvegarde`, jamais ici.
        /// </summary>
        public static bool SauvegarderMaintenant()
        {
            if (active == null || active.partie == null) return false;
            if (SuiviDeSauvegarde.DeLaSeance.Courant == SuiviDeSauvegarde.Etat.EnCoursDEnregistrement) return false;
            active.Sauvegarder();
            return true;
        }

        /// <summary>
        /// #124 : prévenu juste avant chaque sauvegarde (toutes les 10 s, en pause, à la sortie).
        /// L'interface y écrit le dernier regard : dans un navigateur, il part ainsi dans le même
        /// enregistrement IndexedDB que la partie.
        /// </summary>
        public static event Action AvantDeSauvegarder;

        void Sauvegarder()
        {
            depuisLaSauvegarde = 0;
            Proteger(() => AvantDeSauvegarder?.Invoke());
            try
            {
                partie.Sauvegarder(dossier);
                sauvegardeAJour = true;
                // Ticket #50 : écrite ; dans un navigateur, on demande la confirmation d'IndexedDB.
                SuiviDeSauvegarde.DeLaSeance.Ecrite(HorlogeSysteme.MaintenantUtc());
                EnregistrementDuNavigateur.Demander(SuiviDeSauvegarde.DeLaSeance.Numero);
                ViderLeJournal();
            }
            catch (Exception e)
            {
                SuiviDeSauvegarde.DeLaSeance.EcritureRatee(HorlogeSysteme.MaintenantUtc());
                // Une écriture ratée (disque plein) ne doit pas arrêter la partie : on
                // réessaiera dans dix secondes, et la sauvegarde précédente est intacte
                // (écriture par fichier temporaire).
                Debug.LogException(e);
            }
        }

        /// Le tampon du journal part sur le disque : aux sauvegardes seulement, jamais par événement.
        void ViderLeJournal() => Proteger(() => JournalSurDisque.Ajouter(dossier, journal.Vider()));
    }
}
