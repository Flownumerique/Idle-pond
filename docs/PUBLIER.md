# Publier le prototype WebGL

Le WebGL se construit **sur le PC de développement**, avec l'Unity installé par Unity Hub, puis
part sur Vercel. Une commande, lancée à la main depuis Git Bash :

```bash
outils/publier-webgl.sh               # build + mise en ligne (production)
outils/publier-webgl.sh --sans-envoi  # build seulement, dans Build/webgl/
```

```
publier-webgl.sh ─► outils/unity.sh build webgl (Unity en batch) → Build/webgl/
                 ─► npx vercel deploy --prod (Vercel reçoit un build déjà fait)
```

Le script refuse de publier tant que des modifications ne sont pas commitées : ce qui est en
ligne correspond toujours à un commit, qu'il affiche à la fin.

## Quelle version est en ligne (ticket #48)

Le constructeur (`Assets/IdlePond/Editeur/Constructeur.cs`) écrit **une seule fois** l'identité
du build : version du jeu (`bundleVersion`), SHA complet du commit construit, date de
compilation UTC, et si l'arbre avait des modifications non commitées. Il l'embarque dans le
build (`Resources/identite-du-build.json`, généré puis effacé, jamais versionné) et la pose à
côté d'`index.html` sous le nom `version.json`. Rien d'autre n'y entre : ni identifiant Vercel,
ni chemin, ni secret.

```json
{
    "version": "1.0",
    "commit": "4a8efc31106b5066aa8603b98a83ac1b540314ce",
    "date_utc": "2026-12-08T14:03:27Z",
    "arbre_modifie": false
}
```

`publier-webgl.sh` passe le SHA (`IDLEPOND_COMMIT`) au constructeur et refuse d'envoyer un
build dont `version.json` ne porte pas ce SHA.

Pour vérifier la production :

1. `curl -s https://<le-domaine>/version.json` : le SHA et la date. Le fichier est servi en
   `no-cache` (`outils/vercel.json`) : on lit toujours celui du dernier déploiement.
2. Dans le jeu : l'écran d'accueil (en bas) et **Réglages ▸ Jeu ▸ À propos** affichent
   `version 1.0 · 4a8efc3 · 2026-12-08 14:03 UTC`. Ce texte vient de la copie embarquée : il dit
   le build qui tourne vraiment, même si le navigateur a gardé un ancien build en cache.
3. Comparer avec `git log -1 --format=%H` sur le commit publié.

Dans l'éditeur ou un build fait sans le constructeur, l'écran dit « build local, sans
identité ». Un build `--sans-envoi` depuis un arbre modifié porte la mention « non commité ».

## Pourquoi pas un serveur de build

Un essai le 2026-12-07 (Unity dans Docker sur un serveur Linux, images GameCI) a échoué sur la
licence, pas sur le build. Unity 6 en batch demande l'autorisation `com.unity.editor.headless`.
La licence **Personal** la contient, mais elle ne s'active **que par Unity Hub**, machine par
machine :

- le fichier de licence du PC (`UnityEntitlementLicense.xml`) est lié au PC : copié ailleurs,
  il est refusé ;
- la connexion en ligne de commande (`-username`/`-password`) réussit, mais n'active pas de
  licence Personal (« Found 0 entitlement groups », code de sortie 198) ;
- l'activation manuelle (`.alf`/`.ulf`, dont `Unity_lic.ulf`) n'existe plus pour Personal.

La doc Unity le dit : « For Unity Personal, the Unity Hub is the only method for activating and
returning licences. » Un serveur de build demanderait une licence Pro (activable en ligne de
commande, `-serial`) ou Unity Hub ouvert sur le serveur. Le PC, lui, a déjà la licence active.

## Installation (une fois)

- **Unity 6000.6.3f1** avec le module **WebGL Build Support** (Unity Hub ▸ Installs ▸ Add
  modules). `outils/unity.sh` le cherche dans `C:\Program Files\Unity\Hub\Editor\` ; sinon,
  variable `UNITY`.
- **Node.js** (pour `npx`) : la CLI Vercel est téléchargée à la volée, version figée.
- **Vercel** : se connecter une fois et lier `Build/webgl/` au projet. Le lien
  (`Build/webgl/.vercel/`, non versionné) est gardé d'un build à l'autre par le script :

  ```bash
  npx vercel login
  mkdir -p Build/webgl && cd Build/webgl && npx vercel link   # choisir le projet existant
  ```

  Sans lien, le script s'arrête plutôt que de laisser Vercel créer un nouveau projet. Autre
  possibilité (une autre machine, un jeton dédié) : `outils/publier.env.exemple`, à copier en
  `~/.config/idlepond/publier.env`.

  Dans le projet Vercel, *Framework Preset* sur « Other » et pas de *Build Command*. Le
  `vercel.json` de la racine coupe les déploiements automatiques de Vercel à chaque push.

La recette complète d'une mise en ligne (couches automatisées, checklist navigateur, modèle de rapport) : [RECETTE-WEBGL.md](RECETTE-WEBGL.md).

## Les fichiers

| Fichier | Rôle |
|---|---|
| `outils/publier-webgl.sh` | build puis envoi ; `--sans-envoi` pour builder seulement |
| `outils/unity.sh` | Unity en batch (`build webgl` appelle `Constructeur.WebGL`) |
| `outils/vercel.json` | copié dans le build : les en-têtes gzip des `.unityweb`, `version.json` sans cache |
| `outils/publier.env.exemple` | le modèle des réglages secrets |
| `outils/test_gabarit_webgl.js` | le gabarit face aux pannes de chargement (Playwright, sans Unity) |

## Le chargement dans le navigateur (ticket #49)

Le gabarit `Assets/WebGLTemplates/IdlePond/index.html` dit ce qui se passe :

- la jauge suit la progression réelle de Unity ; sans progrès pendant 12 s, « Le chargement est
  lent… » (aucun pourcentage inventé) ; après 45 s sans progrès, un message et **Réessayer**. Si
  le chargement repart, le message s'efface de lui-même ;
- loader introuvable ou coupé (`script.onerror`), erreur au démarrage (`createUnityInstance`
  rejeté, bannière d'erreur Unity) : un message en français et **Réessayer**. Hors ligne
  (`navigator.onLine`), le message le dit ;
- **Réessayer recharge la page** : jamais deux instances Unity à la fois. IndexedDB (la
  sauvegarde, `/idbfs`) n'est jamais effacée ni proposée à l'effacement ;
- le détail technique (trace, chemin) part dans la console, pas à l'écran.

Un échec de démarrage est classé d'après le texte de l'erreur (jamais affiché) : **réseau /
loader** (téléchargement du moteur ou des données coupé, hors ligne), **mémoire** (appareil à
court), **stockage** (IndexedDB refusé ou plein), sinon **démarrage** générique. Chaque cas a son
message français et **Réessayer**. Sans IndexedDB, un avertissement reste affiché pendant le
chargement (la sauvegarde ne pourra pas être enregistrée).

Cas non récupérables, dits tels quels sans Réessayer : **WebGL indisponible** (navigateur trop
ancien, accélération matérielle désactivée, certains modes « économie » ou bureaux à distance) et
**WebAssembly indisponible** (moteur impossible à exécuter).
Navigation privée : le jeu se charge, mais la sauvegarde peut être effacée à la fermeture.

Compression : les fichiers sont en gzip avec `decompressionFallback` (le navigateur décompresse
en JavaScript si le serveur n'envoie pas `Content-Encoding`) ; `outils/vercel.json` envoie quand
même les bons en-têtes, ce qui évite la décompression en JavaScript sur Chromium et Safari.

Simuler à la main (devtools, onglet Network) : « Offline » avant le chargement ; clic droit sur
`Build/*.loader.js` ▸ « Block request URL » (loader inaccessible) ; bloquer `*.data.unityweb`
(téléchargement des données raté) ; « Offline » puis retour en ligne et **Réessayer** (la
sauvegarde, vérifiable dans Application ▸ IndexedDB ▸ `/idbfs`, reste là) ; WebGL coupé via
`chrome://flags` (désactiver l'accélération matérielle) ; réseau « Slow 3G » pour l'état lent.
Tests de lecture du gabarit : `Assets/IdlePond/Tests/GabaritWebGLTests.cs` (EditMode).

Vérifier le gabarit sans build Unity : `node outils/test_gabarit_webgl.js` (Playwright) — il
sert le gabarit avec un faux loader et rejoue : chargement normal, loader introuvable puis
Réessayer (la sauvegarde IndexedDB survit), démarrage raté, bannière d'erreur Unity, WebGL absent.

## La sauvegarde dans le navigateur (ticket #50)

La partie s'écrit toutes les 10 s et quand l'onglet perd le focus (un onglet caché ou un
téléphone verrouillé n'envoie que cela dans un navigateur), puis à la fermeture si possible.
Le fichier va dans `persistentDataPath`, monté sur IndexedDB : chaque écriture est suivie d'un
`FS.syncfs` demandé par `Plugins/WebGL/Sauvegarde.jslib`, dont la réponse est lue.

**Réglages ▸ Jeu ▸ Sauvegarde** dit ce qui est su, sans plus : « Enregistrée à 14:03:27 » une
fois IndexedDB confirmé ; « en cours » tant qu'il n'a pas répondu ; un échec d'écriture (la
précédente reste intacte, écriture par fichier temporaire) ou de confirmation (10 s sans
réponse, stockage plein ou bloqué), avec la dernière heure confirmée.
Chaque demande porte le numéro de son écriture : la réponse tardive d'une écriture plus
ancienne est ignorée et ne confirme jamais la plus récente.

Limites : une fermeture forcée perd au plus ce qui a été joué depuis la dernière écriture
(10 s, ou depuis la perte de focus). En navigation privée, ou si le site efface ses données,
IndexedDB disparaît avec l'onglet : exporter le code de partie (Réglages ▸ Jeu) avant. Les
copies de secours et l'export/import (#16) ne changent pas.

## En cas de problème

- « another Unity instance is running » : l'éditeur a le projet ouvert, le fermer.
- Le journal Unity du dernier build : `Logs/batch/unity.log`.
- « No valid Unity Editor license found » : rouvrir Unity Hub et vérifier que la licence
  Personal est active (Preferences ▸ Licenses).

## Limites

- Le bouton « Envoyer le relevé » n'a pas de destinataire sur Vercel (`POST /releve` n'existe
  que dans `outils/servir.py`) : en ligne, le relevé se télécharge sur l'appareil.
- Rien ne publie automatiquement à chaque push : penser à lancer le script après une fusion
  sur `main`.
