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

## Les fichiers

| Fichier | Rôle |
|---|---|
| `outils/publier-webgl.sh` | build puis envoi ; `--sans-envoi` pour builder seulement |
| `outils/unity.sh` | Unity en batch (`build webgl` appelle `Constructeur.WebGL`) |
| `outils/vercel.json` | copié dans le build : les en-têtes gzip des `.unityweb` |
| `outils/publier.env.exemple` | le modèle des réglages secrets |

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
