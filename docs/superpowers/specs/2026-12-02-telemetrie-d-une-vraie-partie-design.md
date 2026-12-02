# La télémétrie d'une vraie partie

Date : 2026-12-02. Statut : décidé en conversation, à approuver.

## Intention

Chantier 1 de la roadmap : **aucune vraie partie n'a été jouée**, tout vient du simulateur.
L'auteur va jouer sur son téléphone, le jeu servi en WebGL par le Wi-Fi de son PC (décidé le
2026-12-02), jusqu'à la première renaissance puis sur plusieurs jours. Il faut pouvoir **lire
cette partie après coup**, pour régler ce que le simulateur ne peut pas trancher : le séjour,
la règle d'absence, la cadence de toucher, l'arbre — et c'est la condition de l'assise III.

Aujourd'hui, `CollecteurSurDisque` écrit une ligne par renaissance dans `telemetrie.jsonl` ;
rien sur les sessions, les absences, les touchers, les achats. En WebGL, le fichier vit dans
l'IndexedDB du navigateur du téléphone : illisible.

## Décisions de l'auteur

- **Envoi direct au PC, téléchargement sinon.** Un bouton dans les réglages envoie le relevé au
  PC qui sert le jeu ; si le PC ne répond pas, le relevé se télécharge en fichier sur le
  téléphone.
- **Approche A** : un journal tenu par le jeu, à côté de la save, nourri par les signaux que
  `Partie` et `Boucle` émettent déjà. Écartées : B, les événements dans la save (version de
  save, save qui enfle, le noyau touché pour ce qui n'est pas une règle) ; C, une ligne par
  minute sans événements (on perd l'ordre des achats, nécessaire pour lire l'arbre et la
  dépense).

## Buts, non-buts, anti-buts

- **But** : un fichier par envoi, sur le disque du PC, qu'un script résume en quelques écrans.
- **Non-buts** : aucun envoi hors du réseau local, aucun service en ligne, aucun affichage du
  journal dans le jeu, aucune analyse automatique dans le jeu.
- **Anti-buts** — ce qui rendrait la chose ratée même si elle marche :
  - la télémétrie **ralentit ou casse** la partie (une écriture ratée doit se taire, comme
    aujourd'hui : `Boucle.Proteger`) ;
  - elle **touche au noyau, à la save ou à la parité** (rien de tout cela ne bouge) ;
  - elle **écrit dans l'IndexedDB à chaque événement** (une écriture par toucher, sur un
    téléphone, c'est la batterie et le lag).

## Le journal (`Jeu/Journal.cs` ; `journal.jsonl` à côté de la save)

Une ligne JSON par moment. Chaque ligne porte `t` (instant de mur, ms, horloge de la partie),
`jeu` (temps de jeu cumulé de l'état, s) et `type` :

| `type` | Quand | Champs |
|---|---|---|
| `session` | lancement de la boucle, retour de pause | `raison` (`lancement` \| `retour`), `renaissances`, `creux` (le palier ouvert), `plateforme`, `ecran` (l × h) |
| `pause` | mise en arrière-plan, sortie | `raison` (`pause` \| `sortie`), `dureeSession` (s) |
| `absence` | `Partie.Reprendre` | `absentes`, `creditees` (s), `plafond` (s), `succes` (nombre) |
| `achat` | `EvenementsDeJeu`, gestes du joueur seulement | `genre` (`GenreDEvenement`), `sujet`, `valeur`, `manaRestant` après l'achat |
| `succes` | `SuccesDeclenches` | `id` |
| `lieu` | percée vers un lieu (annonce `lieu:`) | `id` |
| `pleine` | le stock touche la contenance (événement existant) | — |
| `renaissance` | une renaissance de plus | les champs de la ligne actuelle de `telemetrie.jsonl` |
| `minute` | toutes les 60 s de jeu actif | `manaParSeconde`, `mana`, `contenance`, `creux`, `touchers` (dans la minute), `achatsAuto` (achats des techniques dans la minute), `niveauHeros` |
| `partie` | effacer la partie, reprendre un code | `raison` (`effacee` \| `importee`) |

- **Les touchers ne font pas de ligne chacun** (jusqu'à dix par seconde) : ils se comptent dans
  `minute`. Idem pour les achats des techniques (`Automatique`), comptés dans `achatsAuto`.
- **Le tampon** : les lignes s'accumulent en mémoire et s'écrivent **quand la boucle
  sauvegarde** (toutes les 10 s, à la pause, à la sortie). Un plantage perd au plus 10 s de
  journal, comme la save.
- **La ligne `renaissance` remplace `telemetrie.jsonl`** : `CollecteurSurDisque` ne l'écrit plus
  qu'à travers le journal. L'ancien fichier, s'il existe, est joint tel quel au relevé
  (parties déjà commencées).
- **Effacer ou reprendre une partie ne vide pas le journal** : une ligne `partie` marque la
  coupure. Le lecteur sait découper.
- **Ce que `Partie` gagne** (choix du rédacteur) : un événement de plus, `AbsenceMesuree`,
  émis par `Reprendre` à **chaque** retour — même trop bref pour la carte de retour — avec les
  secondes absentes, créditées, le plafond appliqué et le nombre de succès. Ajout pur : `Partie`
  vit dans `Jeu/`, pas dans le noyau ; aucune règle, aucune save, aucune parité ne bouge.
- **La minute** (choix du rédacteur) : 60 s de **temps de mur au premier plan**, repos compris
  (l'économie d'énergie n'arrête pas le compte). Aucune ligne `minute` pendant une absence
  créditée : l'absence a sa propre ligne. Les touchers par minute se lisent donc par minute
  d'application ouverte.
- **Le mana d'un achat** est celui qui reste après lui (`EvenementsDeJeu` ne porte pas l'état d'avant) ; la ligne `lieu`
  se prend là où `Partie` ajoute l'annonce `lieu:` (un événement de plus, `LieuAtteint`, s'il
  le faut).
- **Ce qui le tient** : une classe pure (`Journal`) qui reçoit des événements et une horloge, et
  rend des lignes — c'est elle qui est testée ; `Boucle` s'abonne aux événements de `Partie`,
  la nourrit, et vide son tampon dans le fichier.

## Le relevé et le bouton (Réglages ▸ Jeu, sous « Reprendre une partie »)

Libellé : **« Envoyer le relevé »** ; détail : « Pour mesurer la partie : envoie au PC ce que le
jeu a noté. » (Textes dans `Textes.cs`, soumis à `LexiqueTests`.)

Le **paquet** est un seul JSON :
`{ "version": 1, "envoyeLe": <ms>, "plateforme", "ecran", "journal": [lignes…],
"telemetrieAncienne": [lignes…], "partie": <la save du moment> }`. La partie est écrite
avant, pour qu'elle soit à jour.

- **Dans un navigateur** (`Plugins/WebGL/Releve.jslib`) : `fetch` POST vers `/releve` sur la
  même adresse que le jeu, délai 10 s. Réussi : « Envoyé au PC. » Raté : le paquet se
  télécharge (`idlepond-releve-AAAAMMJJ-HHMM.json`, par un lien `Blob`) et le bouton dit
  « Pas de PC : téléchargé sur l'appareil. » Le résultat revient au C# par `SendMessage`.
- **Hors navigateur** (PC, éditeur) : le paquet s'écrit dans le dossier de la save, et le
  bouton montre son chemin.
- Le bouton ne se double pas : pendant l'envoi, il dit « Envoi… » et ne répond plus.

## Côté PC

- **`outils/servir.py`** remplace `python -m http.server` : sert `Build/webgl/` comme lui (mêmes
  types, mêmes en-têtes : la décompression de secours du build reste ce qui fait marcher le
  `.unityweb`), écoute `0.0.0.0:8080`, affiche les adresses du PC à ouvrir sur le téléphone, et
  accepte `POST /releve` (50 Mo au plus) qu'il range dans
  `Logs/releves/releve-AAAAMMJJ-HHMMSS.json` en l'annonçant dans la console. Python standard
  seulement.
- **`outils/lire_releve.py [fichier]`** (le plus récent de `Logs/releves/` par défaut) écrit en
  français, en texte :
  - les **sessions** : nombre, durées (médiane, total), heures de la journée ;
  - les **absences** : durées réelles et créditées, part perdue au plafond ;
  - les **touchers** par minute de jeu (médiane, pic) ;
  - la **progression** : l'heure de jeu et l'heure de calendrier d'arrivée à chaque lieu, de
    chaque renaissance, la durée de chaque vie (à comparer aux 3,1–8,9 h du simulateur) ;
  - les **achats** par genre et par vie, les achats automatiques ;
  - les **moments où la mare était pleine** et combien de temps elle l'est restée.
  Avec `--csv`, il écrit aussi les lignes `minute` en CSV pour un tableur.
- README et ROADMAP : la commande de service change ; « Mesurer une vraie partie » dit comment
  envoyer et lire.

## Tests

- `JournalTests` (EditMode, pur) : chaque événement fait sa ligne ; les touchers et les achats
  automatiques se comptent dans `minute` ; le tampon ne s'écrit qu'au vidage ; une renaissance
  fait sa ligne ; `effacer` et `importer` font une ligne `partie`.
- `ReleveTests` : le paquet contient journal, ancienne télémétrie et partie, et se relit.
- Un test que le dossier redirigé (ateliers) redirige aussi le journal, comme la save.
- `servir.py` et `lire_releve.py` : vérifiés à la main sur un relevé produit dans l'éditeur ;
  `lire_releve.py` se lance aussi sur un relevé d'exemple fabriqué par un test.
- Sur téléphone : l'envoi et le téléchargement ne se vérifient qu'au doigt — à faire par
  l'auteur à la première session.

## Laissé au constructeur

Le nom exact des classes, le découpage entre `Journal` et `Boucle`, la façon de lire
`plateforme` et `ecran`, le style du bouton (celui de « Copier le code »), la mise en forme
du résumé.
