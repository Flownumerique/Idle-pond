# La télémétrie d'une vraie partie — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Un journal de la partie tenu par le jeu, un bouton qui l'envoie au PC (ou le télécharge), et deux scripts PC pour le recevoir et le lire.

**Architecture:** Une classe pure `Journal` (assembly `Jeu`) transforme les signaux de `Partie` et de `Boucle` en lignes JSON ; `Boucle` la nourrit et vide son tampon dans `journal.jsonl` à chaque sauvegarde. Un `PaquetDeReleve` assemble journal, ancienne télémétrie et save ; le bouton des réglages l'envoie par un `.jslib` (fetch, puis Blob en repli) ou l'écrit sur disque hors navigateur. Côté PC, `outils/servir.py` sert le build et reçoit, `outils/lire_releve.py` résume.

**Tech Stack:** Unity 6 (6000.6.3f1), C# 9, NUnit (Unity Test Framework), Newtonsoft.Json, UI Toolkit, jslib WebGL, Python 3 standard.

**Spec:** `docs/superpowers/specs/2026-12-02-telemetrie-d-une-vraie-partie-design.md`

## Global Constraints

- Rien ne change dans `Noyau/`, dans le format de save, ni dans les références de parité.
- Toute écriture de télémétrie passe par `Boucle.Proteger` : une erreur se journalise dans la console et ne casse jamais la partie.
- Aucune écriture disque par événement : le tampon du journal ne s'écrit qu'aux sauvegardes (10 s, pause, sortie).
- Fichier : `journal.jsonl`, dans le dossier de la save (`Boucle.DossierDeSauvegarde()`), UTF-8 sans BOM, une ligne JSON par moment.
- Chaque ligne porte `t` (ms, horloge de la partie), `jeu` (`etat.TempsJeuSecondes`) et `type`.
- Textes à l'écran dans `Textes.Ecran` (soumis à `LexiqueTests` et `CanonTests`) : « Envoyer le relevé », « Pour mesurer la partie : envoie au PC ce que le jeu a noté. », « Envoi… », « Envoyé au PC. », « Pas de PC : téléchargé sur l'appareil. ».
- Paquet : `{ "version": 1, "envoyeLe", "plateforme", "ecran", "journal": [...], "telemetrieAncienne": [...], "partie": {...} }`.
- Serveur : `0.0.0.0:8080`, `POST /releve` ≤ 50 Mo → `Logs/releves/releve-AAAAMMJJ-HHMMSS.json`. Python standard seulement.
- Les nombres du noyau (`Decimal`) s'écrivent en `double` dans le journal (`Decimal.ToDouble()` ou l'équivalent du type ; `Persistance.SerialiserDecimal` si la valeur dépasse `double`).
- Lancer les tests : `outils/unity.sh tests EditMode [filtre]` (éditeur Unity fermé).

## Review Focus

1. **Partie effacée ou importée en pleine session** : le journal continue, une ligne `partie` marque la coupure, et la minute en cours ne mélange pas les deux parties (le compteur de minute repart à zéro). → test dans la tâche 1.
2. **Envoi qui n'aboutit jamais** (PC éteint, Wi-Fi coupé) : le fetch a un délai de 10 s, puis le téléchargement part ; le bouton ne reste pas bloqué sur « Envoi… ». → vérification manuelle tâche 4 ; le délai est dans le jslib.
3. **Journal absent ou ancienne télémétrie absente** (partie neuve, premier envoi) : le paquet se construit avec des tableaux vides. → test dans la tâche 4.
4. **Ligne de journal tronquée** (plantage au milieu d'une écriture) : le paquet et le lecteur sautent les lignes illisibles au lieu d'échouer. → tests tâches 4 et 5.
5. **Retour d'absence nul ou à l'envers** (horloge qui recule) : `AbsenceMesuree` porte 0 crédité et des secondes absentes ≥ 0, et la ligne s'écrit quand même. → test dans la tâche 2.

---

### Task 1: Le journal pur

**Files:**
- Create: `Assets/IdlePond/Jeu/Journal.cs`
- Test: `Assets/IdlePond/Tests/JournalTests.cs`

**Interfaces:**
- Consumes: `IHorloge`, `EtatJeu`, `EvenementDeJeu` / `GenreDEvenement` (`Jeu/Evenements.cs`), `Releve` (`Noyau/Telemetrie.cs`), `Economie.ProductionTotaleParSeconde`, `Economie.Contenance`.
- Produces :
  - `public sealed record AbsenceMesuree(double SecondesAbsentes, double SecondesCreditees, double PlafondSecondes, int Succes);` dans `Jeu/Partie.cs` (créé ici ; la tâche 2 l'émet).
  - `public sealed class Journal` :
    - `public Journal(IHorloge horloge)`
    - `public const double SECONDES_PAR_MINUTE = 60;`
    - `public void Session(string raison, EtatJeu etat, string plateforme, string ecran)` — `raison` ∈ `"lancement"`, `"retour"` ; champs `renaissances`, `creux` (= `etat.Cycle.PaliersOuverts` ; « palier » est un mot interdit dans les chaînes, LexiqueTests), `plateforme`, `ecran`.
    - `public void Pause(string raison, EtatJeu etat, double dureeSessionSecondes)` — `raison` ∈ `"pause"`, `"sortie"`.
    - `public void Absence(AbsenceMesuree mesure, EtatJeu etat)` — champs `absentes`, `creditees`, `plafond`, `succes`.
    - `public void Evenements(IReadOnlyList<EvenementDeJeu> evenements, EtatJeu apres)` — une ligne `achat` par événement non automatique de genre `CreuxOuvert`, `EspeceConvaincue`, `CransMontes`, `HerosGrandi`, `BonusAchete`, `AmeliorationAchetee`, `TechniqueApprise` (champs `genre` = nom de l'enum, `sujet`, `valeur`, `manaRestant`) ; un automatique de ces genres incrémente `achatsAuto` ; `ContenancePleine` fait une ligne `pleine` ; tout autre genre est ignoré (les succès viennent de `Succes`).
    - `public void Succes(IReadOnlyList<string> ids, EtatJeu etat)` — une ligne `succes` par id.
    - `public void Lieu(string assiseId, EtatJeu etat)` — ligne `lieu`, champ `id`.
    - `public void Toucher()` — incrémente le compteur de la minute.
    - `public void Avancer(double secondesDeMur, EtatJeu etat)` — cumule ; à chaque `SECONDES_PAR_MINUTE` franchie, une ligne `minute` (`manaParSeconde`, `mana`, `contenance`, `creux`, `touchers`, `achatsAuto`, `niveauHeros`) puis remise à zéro des compteurs.
    - `public void Renaissance(Releve releve, EtatJeu etat)` — ligne `renaissance` avec exactement les champs de l'actuel `CollecteurSurDisque.Publier` (`renaissances`, `cycle`, `dureeSecondes`, `paliersOuverts`, `productionPicParSeconde`, `souffleGagne`, `intervalleMoyenEntreSuccesSecondes`, `tempsEcouleSecondes`) ; rien si `releve.Cycles` est vide.
    - `public void Coupure(string raison, EtatJeu etat)` — `raison` ∈ `"effacee"`, `"importee"` ; ligne `partie` ; remet à zéro le cumul et les compteurs de la minute.
    - `public IReadOnlyList<string> Vider()` — rend les lignes en attente (JSON compact, sans saut de ligne) et vide le tampon.
    - `public int EnAttente { get; }`

- [ ] **Step 1: Écrire les tests qui échouent** (`JournalTests`, avec `HorlogeFigee` et `EtatDeTravail.Creer()` des tests existants) :
  - `Chaque_ligne_porte_l_instant_le_temps_de_jeu_et_son_type` — après `Session("lancement", etat, "WebGLPlayer", "1080x2400")`, `Vider()` rend 1 ligne dont `t` = instant de l'horloge, `jeu` = `etat.TempsJeuSecondes`, `type` = `"session"`, `raison` = `"lancement"`.
  - `Un_achat_du_joueur_fait_une_ligne_un_achat_automatique_se_compte` — `Evenements([CransMontes "vairon" 3, CransMontes "vairon" 4 Automatique])` : une ligne `achat` (`genre` = `"CransMontes"`, `sujet` = `"vairon"`, `valeur` = 3) ; puis `Avancer(60, etat)` : la ligne `minute` a `achatsAuto` = 1.
  - `Les_touchers_se_comptent_dans_la_minute` — 7 × `Toucher()`, `Avancer(59.9)` : `EnAttente` = 0 ; `Avancer(0.2)` : une ligne `minute` avec `touchers` = 7 ; `Avancer(60)` : la suivante a `touchers` = 0.
  - `La_mare_pleine_fait_une_ligne_et_un_succes_n_en_fait_pas_deux` — `Evenements([ContenancePleine, SuccesObtenu "x"])` donne une seule ligne, `pleine` ; `Succes(["x"])` en donne une, `succes`, `id` = `"x"`.
  - `Une_renaissance_reprend_les_champs_de_l_ancienne_telemetrie` — avec `Simulateur.Simuler(1, limiteDeContenu: Assises.PALIERS_LIVRES).Releve` : ligne `renaissance`, `renaissances` = 1, `dureeSecondes` = `Cycles[0].DureeEcouleeSecondes` ; un relevé sans cycle n'écrit rien.
  - `Une_coupure_fait_une_ligne_et_repart_de_zero` — 5 touchers, `Avancer(30)`, `Coupure("effacee", etat)`, `Avancer(30)` : `EnAttente` = 1 (la seule ligne `partie`) ; `Avancer(30)` : la ligne `minute` a `touchers` = 0.
  - `Vider_vide_le_tampon` — deux lignes, `Vider()` en rend 2, un second `Vider()` en rend 0.
- [ ] **Step 2: Lancer** `outils/unity.sh tests EditMode JournalTests` — attendu : échec de compilation (`Journal` inconnu).
- [ ] **Step 3: Écrire `Jeu/Journal.cs`** selon l'interface ci-dessus (JObject Newtonsoft, `Formatting.None`, culture invariante). Ajouter le record `AbsenceMesuree` à `Jeu/Partie.cs`, à côté d'`AbsenceCreditee`.
- [ ] **Step 4: Lancer** `outils/unity.sh tests EditMode JournalTests` — attendu : tout vert.
- [ ] **Step 5: Commit** — `feat(telemetrie): le journal pur, une ligne par moment de la partie`.

### Task 2: Ce que `Partie` dit de plus

**Files:**
- Modify: `Assets/IdlePond/Jeu/Partie.cs` (`Reprendre`, `AnnoncerLesOuvertures`, les événements publics)
- Test: `Assets/IdlePond/Tests/PartieTests.cs`

**Interfaces:**
- Produces :
  - `public event Action<AbsenceMesuree> AbsenceRelevee;` — émis par `Reprendre` à **chaque** appel, même sans carte de retour : `SecondesAbsentes` = la variable locale existante, `SecondesCreditees` = `credit.SecondesCreditees`, `PlafondSecondes` = `HorsLigne.CapHorsLigneCourantHeures(avant) * 3600`, `Succes` = `credit.Declenches?.Count ?? 0`.
  - `public event Action<string> LieuAtteint;` — émis dans `AnnoncerLesOuvertures`, à côté de chaque `aAnnoncer.Add(ANNONCE_DE_LIEU + …)`, avec l'id de l'assise.

- [ ] **Step 1: Tests qui échouent** :
  - `Chaque_retour_est_releve_meme_trop_bref_pour_la_carte` — partie sur `HorlogeFigee`, abonnement à `AbsenceRelevee`, avancer l'horloge de 5 s, `Reprendre()` : un relevé, `SecondesAbsentes` = 5, `Retour` est null.
  - `Un_recul_d_horloge_est_releve_a_zero` — reculer l'horloge de 60 s, `Reprendre()` : un relevé, `SecondesCreditees` = 0, `SecondesAbsentes` = 0.
  - `Le_plafond_releve_est_celui_de_la_partie` — `PlafondSecondes` = `HorsLigne.CapHorsLigneCourantHeures(etat) * 3600`.
  - `Une_percee_signale_le_lieu_atteint` — reprendre le montage du test existant qui vérifie l'annonce `lieu:` ; `LieuAtteint` reçoit le même id.
- [ ] **Step 2: Lancer** `outils/unity.sh tests EditMode PartieTests` — attendu : échec (événements inconnus).
- [ ] **Step 3: Ajouter les deux événements** dans `Partie.cs`.
- [ ] **Step 4: Lancer** `outils/unity.sh tests EditMode PartieTests` puis `outils/unity.sh tests EditMode Parite` — attendu : vert, parité inchangée.
- [ ] **Step 5: Commit** — `feat(partie): chaque retour relevé, chaque lieu atteint signalé`.

### Task 3: La boucle tient le journal

**Files:**
- Create: `Assets/IdlePond/Jeu/JournalSurDisque.cs`
- Modify: `Assets/IdlePond/Jeu/Boucle.cs`, `Assets/IdlePond/Jeu/Telemetrie.cs` (retirer `CollecteurSurDisque`), `Assets/IdlePond/Jeu/UI/RacineDeLInterface.cs` (coupures)
- Test: `Assets/IdlePond/Tests/PartieTests.cs` (remplacer `Le_collecteur_sur_disque_ecrit_une_ligne_par_renaissance`), `Assets/IdlePond/Tests/JournalTests.cs`

**Interfaces:**
- Consumes: `Journal` (tâche 1), `Partie.AbsenceRelevee`, `Partie.LieuAtteint` (tâche 2), `Partie.Touchee`, `Partie.EvenementsDeJeu`, `Partie.SuccesDeclenches`.
- Produces :
  - `public static class JournalSurDisque { public const string NOM_DU_FICHIER = "journal.jsonl"; public static string Chemin(string dossier); public static void Ajouter(string dossier, IReadOnlyList<string> lignes); public static IReadOnlyList<string> Lire(string dossier); }` — `Ajouter` crée le dossier, n'écrit rien pour une liste vide ; `Lire` rend `[]` si le fichier manque.
  - `public static Journal Boucle.JournalCourant { get; }` — le journal de la boucle active (null sans boucle), pour que l'interface y écrive les coupures.

- [ ] **Step 1: Tests qui échouent** :
  - `JournalTests.Le_journal_sur_disque_ajoute_et_relit` — `Ajouter(dossier, [a, b])`, `Ajouter(dossier, [c])`, `Ajouter(dossier, [])` : `Lire` = `[a, b, c]` ; dossier vide : `Lire` = `[]`.
  - `PartieTests.Le_journal_suit_la_redirection_de_la_sauvegarde` — avec `ServicesDePartie.RedirigerLaSauvegarde(dossier)`, `JournalSurDisque.Chemin(Boucle.DossierDeSauvegarde())` est dans `dossier`.
  - Le test `Le_collecteur_sur_disque_ecrit_une_ligne_par_renaissance` est supprimé (couvert par `Une_renaissance_reprend_les_champs_de_l_ancienne_telemetrie`).
- [ ] **Step 2: Lancer** `outils/unity.sh tests EditMode JournalTests` — attendu : échec (`JournalSurDisque` inconnu).
- [ ] **Step 3: Brancher** dans `Boucle` :
  - `Awake` : créer le `Journal(new HorlogeSysteme())`, s'abonner à `Touchee` (→ `Toucher`), `EvenementsDeJeu` (→ `Evenements(e, partie.Etat)`), `SuccesDeclenches`, `AbsenceRelevee` (→ `Absence`), `LieuAtteint` ; `Session("lancement", …)`. `plateforme` = `Application.platform.ToString()`, `ecran` = `$"{Screen.width}x{Screen.height}"`. Se désabonner dans `OnDestroy`.
  - `Update` : `journal.Avancer(dt, partie.Etat)` avec le `dt` déjà borné ; `ReleverLesRenaissances` appelle `journal.Renaissance(Telemetrie.Relever(partie.Etat), partie.Etat)` au lieu du collecteur.
  - `OnApplicationPause(true)` : `Pause("pause", …)` **avant** `Sauvegarder()` ; `OnApplicationPause(false)` : `Session("retour", …)` **après** `partie.Reprendre()` (la ligne `absence` précède donc `session`). `OnApplicationQuit` : `Pause("sortie", …)` puis sauvegarde.
  - `Sauvegarder()` : après `partie.Sauvegarder`, `Proteger(() => JournalSurDisque.Ajouter(dossier, journal.Vider()))`.
  - `dureeSession` : temps de mur au premier plan depuis le dernier `Session`, cumulé dans `Update`.
  - `RacineDeLInterface` : après `EffacerLaPartie` et un import réussi, `Boucle.JournalCourant?.Coupure("effacee" | "importee", partie.Etat)`.
  - Retirer `ICollecteur`/`CollecteurSilencieux`/`CollecteurSurDisque` de `Jeu/Telemetrie.cs` s'ils ne servent plus (et le test du collecteur silencieux) ; garder la constante `"telemetrie.jsonl"` pour le paquet (tâche 4).
- [ ] **Step 4: Lancer** `outils/unity.sh tests EditMode` puis `outils/unity.sh tests PlayMode` — attendu : tout vert (751 − 2 supprimés + nouveaux).
- [ ] **Step 5: Commit** — `feat(telemetrie): la boucle tient le journal, écrit aux sauvegardes`.

### Task 4: Le relevé et le bouton

**Files:**
- Create: `Assets/IdlePond/Jeu/PaquetDeReleve.cs`, `Assets/IdlePond/Jeu/EnvoiDuReleve.cs`, `Assets/IdlePond/Plugins/WebGL/Releve.jslib`
- Modify: `Assets/IdlePond/Jeu/UI/MenuDesReglages.cs` (`Transfert`, `ConstruireLeTransfert`), `Assets/IdlePond/Jeu/UI/RacineDeLInterface.cs`, `Assets/IdlePond/Noyau/Donnees/Textes.cs` (`Ecran`)
- Test: `Assets/IdlePond/Tests/ReleveTests.cs`

**Interfaces:**
- Consumes: `JournalSurDisque.Lire` (tâche 3), `Persistance.CheminDeLaSauvegarde(dossier)`.
- Produces :
  - `public static class PaquetDeReleve { public const string ANCIENNE_TELEMETRIE = "telemetrie.jsonl"; public static string Construire(string dossier, long envoyeLeMs, string plateforme, string ecran); public static string NomDeFichier(long envoyeLeMs); }` — lit journal, ancienne télémétrie et save du dossier ; saute les lignes JSON illisibles ; fichier manquant → tableau vide (`partie` : `null`). `NomDeFichier` → `idlepond-releve-AAAAMMJJ-HHMM.json` (UTC).
  - `public sealed class EnvoiDuReleve : MonoBehaviour` — un seul, créé par `RacineDeLInterface` sur un GameObject nommé `"EnvoiDuReleve"` (le nom que le jslib vise) ; `public void Envoyer(string paquet, string nomDeFichier, Action<string> fini)` ; en WebGL appelle `IdlePondEnvoyerReleve(paquet, nomDeFichier)` et attend `Recu(string issue)` (`"envoye"` | `"telecharge"` | `"echec"`) par `SendMessage` ; hors navigateur écrit `nomDeFichier` dans le dossier de la save et rend son chemin.
  - `MenuDesReglages.Transfert` gagne `public Action<Action<string>> EnvoyerLeReleve;` — reçoit le rappel qui pose le texte final.
  - `Textes.Ecran` : `ENVOYER_LE_RELEVE`, `ENVOYER_DETAIL`, `ENVOI_EN_COURS`, `RELEVE_ENVOYE`, `RELEVE_TELECHARGE` (valeurs : Global Constraints), `RELEVE_ECRIT` = `"Écrit dans {0}"`, `RELEVE_ECHEC` = `"L'envoi a échoué."`.
- Le jslib, `IdlePondEnvoyerReleve(paquetPtr, nomPtr)` : `UTF8ToString`, `fetch("releve", { method: "POST", body, headers: {"Content-Type": "application/json"}, signal })` avec `AbortController` à 10 s ; réponse `ok` → `SendMessage("EnvoiDuReleve", "Recu", "envoye")` ; sinon ou en erreur → `Blob` + lien `<a download>` cliqué → `"telecharge"` ; erreur du repli → `"echec"`.

- [ ] **Step 1: Tests qui échouent** (`ReleveTests`, dans un dossier temporaire) :
  - `Le_paquet_porte_journal_ancienne_telemetrie_et_partie` — dossier avec `journal.jsonl` (2 lignes), `telemetrie.jsonl` (1 ligne) et une save écrite par `partie.Sauvegarder(dossier)` : le JSON a `version` = 1, `journal` de 2 objets, `telemetrieAncienne` de 1, `partie` objet non nul, `plateforme` et `ecran` repris.
  - `Un_dossier_neuf_donne_un_paquet_vide_mais_valide` — `journal` = `[]`, `telemetrieAncienne` = `[]`, `partie` = null.
  - `Une_ligne_tronquee_est_sautee` — journal `[ligne valide, "{\"t\":12"]` : `journal` a 1 objet.
  - `Le_nom_de_fichier_dit_la_date` — `NomDeFichier(1764673200000)` (= 2025-12-02T11:00Z) = `"idlepond-releve-20251202-1100.json"`.
  - `Les_textes_du_releve_passent_le_lexique` — rien à écrire si `LexiqueTests` balaie déjà `Textes.Ecran` ; sinon un cas ajouté à `LexiqueTests`.
- [ ] **Step 2: Lancer** `outils/unity.sh tests EditMode ReleveTests` — attendu : échec (`PaquetDeReleve` inconnu).
- [ ] **Step 3: Écrire** `PaquetDeReleve`, `EnvoiDuReleve`, `Releve.jslib`, les textes, et la ligne du bouton dans `ConstruireLeTransfert`, sous « Reprendre une partie » : style de « Copier le code », libellé `ENVOI_EN_COURS` et clics ignorés pendant l'envoi, texte final selon l'issue, puis retour au libellé après `DUREE_DU_COPIE_MS`. `RacineDeLInterface` : `EnvoyerLeReleve = fini => { partie.Sauvegarder(dossier); JournalSurDisque.Ajouter(dossier, Boucle.JournalCourant?.Vider() ?? []); envoi.Envoyer(PaquetDeReleve.Construire(…), PaquetDeReleve.NomDeFichier(maintenant), fini); }`.
- [ ] **Step 4: Lancer** `outils/unity.sh tests EditMode` et `outils/unity.sh tests PlayMode` — attendu : vert. Puis, dans l'éditeur, atelier ou `Mare.unity` : Réglages ▸ Jeu ▸ « Envoyer le relevé » → « Écrit dans … », fichier JSON lisible à ce chemin.
- [ ] **Step 5: Commit** — `feat(telemetrie): envoyer le relevé, au PC ou en téléchargement`.

### Task 5: Le PC reçoit et lit

**Files:**
- Create: `outils/servir.py`, `outils/lire_releve.py`, `outils/test_releve.py`
- Modify: `README.md` (la commande de service, comment envoyer et lire), `docs/ROADMAP.md` (« Mesurer une vraie partie », chantier 1), `docs/BACKEND.md` (ligne `Telemetrie` du tableau §2.8 et §3)

**Interfaces:**
- Consumes: le paquet de la tâche 4 (format : Global Constraints).
- Produces :
  - `servir.py [--port 8080] [--dossier Build/webgl]` — `ThreadingHTTPServer` + `SimpleHTTPRequestHandler` (mêmes types et en-têtes que `http.server`) ; `do_POST` sur `/releve` seulement (404 sinon), refuse > 50 Mo (413), refuse un corps qui n'est pas du JSON (400), écrit `Logs/releves/releve-AAAAMMJJ-HHMMSS.json` (heure locale ; suffixe `-2`, `-3` si le nom existe), répond 200 `{"fichier": ...}`, affiche le chemin. Au démarrage, affiche `http://<ip>:<port>` pour chaque IPv4 du PC.
  - `lire_releve.py [fichier] [--csv]` avec `def resumer(paquet: dict) -> str` et `def minutes_en_csv(paquet: dict) -> str` ; fichier par défaut : le plus récent de `Logs/releves/`. Sections du résumé, en français : sessions (nombre, durée médiane et totale, heures de la journée), absences (réelles, créditées, part perdue au plafond), touchers par minute (médiane, pic), progression (heure de jeu et date de chaque `lieu` et `renaissance`, durée de chaque vie), achats par genre et par vie, plus `achatsAuto`, mare pleine (nombre, et temps passé pleine = jusqu'à l'achat ou la minute suivante). Les parties séparées par une ligne `partie` sont résumées l'une après l'autre. Ligne illisible ou `type` inconnu : ignorée.

- [ ] **Step 1: Test qui échoue** — `outils/test_releve.py` (`unittest`) : un paquet construit en mémoire (2 sessions, 1 absence de 3 h créditée 2 h, 3 minutes avec 0/12/30 touchers, 2 achats, 1 lieu, 1 renaissance, 1 ligne `partie`, une ligne `minute` avec un `type` inconnu à côté) ; `resumer` contient `"2 sessions"`, `"crédité 2,0 h sur 3,0 h"`, `"touchers par minute : médiane 12, pic 30"`, et deux blocs de partie ; `minutes_en_csv` a un en-tête et 3 lignes.
- [ ] **Step 2: Lancer** `python -m unittest outils/test_releve.py` — attendu : échec (`lire_releve` introuvable).
- [ ] **Step 3: Écrire** `lire_releve.py` puis `servir.py`.
- [ ] **Step 4: Lancer** `python -m unittest outils/test_releve.py` — attendu : OK. Puis `python outils/servir.py` et `curl -s -X POST --data @<paquet de la tâche 4> http://127.0.0.1:8080/releve` → 200, fichier dans `Logs/releves/` ; `python outils/lire_releve.py` → le résumé ; `curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8080/` → 200.
- [ ] **Step 5: Docs** (README, ROADMAP, BACKEND) et **commit** — `feat(outils): servir le jeu, recevoir et lire les relevés`.

### Task 6: Le prototype à jour

- [ ] **Step 1:** `outils/unity.sh tests EditMode` et `outils/unity.sh tests PlayMode` — attendu : 0 échec.
- [ ] **Step 2:** `outils/unity.sh build webgl` — attendu : `[Constructeur] WebGL : Succeeded`.
- [ ] **Step 3:** arrêter l'ancien `http.server`, lancer `python outils/servir.py` en arrière-plan, ouvrir `http://127.0.0.1:8080` dans un navigateur du PC (Playwright) : le jeu charge ; Réglages ▸ Jeu ▸ « Envoyer le relevé » → « Envoyé au PC. », un fichier arrive dans `Logs/releves/`, `lire_releve.py` le résume. Couper le serveur et recommencer → un téléchargement part.
- [ ] **Step 4:** consigner dans `docs/ROADMAP.md` ce qui a été vu (PC) et ce qui reste à voir au doigt (téléphone) ; commit `docs(roadmap): la télémétrie livrée, à essayer sur le téléphone`.
