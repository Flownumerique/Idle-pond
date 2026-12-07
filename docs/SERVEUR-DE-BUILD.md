# Le serveur de build

Un serveur Linux à la maison construit le WebGL et le met en ligne sur Vercel **à chaque push
sur `main`**. Unity n'y est pas installé : l'éditeur tourne dans Docker, avec les images
[GameCI](https://game.ci) (`unityci/editor:ubuntu-<version>-webgl-…`), et la licence Personal
du PC de développement.

```
push sur main ─► (≤ 5 min) surveiller.sh voit le nouveau commit
              ─► publier-webgl.sh : Unity dans Docker → Build/webgl/
              ─► vercel deploy --prod (dans Docker aussi)
```

## Pourquoi un minuteur et pas un runner GitHub

Le dépôt est **public**. Un runner GitHub auto-hébergé exécuterait aussi les workflows des
pull requests venues de forks, avec le code qu'elles apportent : n'importe qui pourrait faire
tourner ce qu'il veut sur le serveur. Ici le serveur ne fait que `git fetch` et ne construit que
ce qui est **déjà sur `main`**. Rien n'entre chez soi, aucun port n'est ouvert, et la licence
et les jetons ne quittent pas le serveur.

## Les fichiers

| Fichier | Rôle |
|---|---|
| `outils/publier-webgl.sh` | build dans Docker puis envoi ; `--sans-envoi` pour builder seulement |
| `outils/serveur/surveiller.sh` | si `origin/main` a changé : checkout, publier, noter le commit |
| `outils/serveur/idlepond-publier.service` / `.timer` | systemd (utilisateur), toutes les 5 min |
| `outils/serveur/vercel.json` | copié dans le build : les en-têtes gzip des `.unityweb` |
| `outils/serveur/publier.env.exemple` | le modèle des réglages secrets |

L'image Unity est déduite de `ProjectSettings/ProjectVersion.txt` : monter Unity de version
dans le projet suffit, si GameCI publie l'image correspondante (vérifier sur Docker Hub,
`unityci/editor`, étiquette `ubuntu-<version>-webgl-3.2.2`).

## Installation (une fois)

Machine visée : x86_64 (l'éditeur Unity n'existe pas pour ARM), 8 Go de RAM au moins,
~20 Go de disque libre (image Unity ~10 Go, `Library/` quelques Go).

**1. Docker**, et l'utilisateur dans le groupe `docker` (puis se reconnecter) :

```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker "$USER"
```

**2. Le dépôt**, dans `~/idlepond` (le chemin attendu par le service) :

```bash
git clone https://github.com/flownumerique/idle-pond.git ~/idlepond
docker pull unityci/editor:ubuntu-6000.6.3f1-webgl-3.2.2   # ~10 Go, autant le faire d'avance
```

**3. La licence Unity.** Sur le PC Windows où Unity Hub est connecté, copier
`C:\ProgramData\Unity\Unity_lic.ulf` vers le serveur :

```bash
mkdir -p ~/.config/idlepond && chmod 700 ~/.config/idlepond
# depuis le PC : scp "C:\ProgramData\Unity\Unity_lic.ulf" moi@serveur:.config/idlepond/
```

Si Unity la refuse au build (« No valid Unity Editor license found » dans le journal), la
reprendre sur le PC après avoir rouvert Unity Hub : le fichier est renouvelé de temps en temps.

**4. Vercel.** Un jeton sur vercel.com/account/tokens ; l'identifiant du projet et de l'équipe
dans les réglages du projet Vercel (Settings ▸ General : *Project ID* ; Settings de l'équipe :
*Team ID*). Puis :

```bash
cp ~/idlepond/outils/serveur/publier.env.exemple ~/.config/idlepond/publier.env
chmod 600 ~/.config/idlepond/publier.env
nano ~/.config/idlepond/publier.env      # remplir les quatre lignes
```

Dans le projet Vercel, *Framework Preset* sur « Other » et pas de *Build Command* : Vercel
reçoit un build déjà fait et ne construit rien.

**5. Un premier essai à la main**, pour voir le build passer (le premier est long : Unity
importe tout le projet, 15 à 30 min ; les suivants réutilisent `Library/`) :

```bash
cd ~/idlepond
set -a; . ~/.config/idlepond/publier.env; set +a
outils/publier-webgl.sh --sans-envoi     # puis sans l'option pour publier
```

**6. Le minuteur** :

```bash
mkdir -p ~/.config/systemd/user
cp ~/idlepond/outils/serveur/idlepond-publier.{service,timer} ~/.config/systemd/user/
systemctl --user daemon-reload
systemctl --user enable --now idlepond-publier.timer
sudo loginctl enable-linger "$USER"      # le minuteur tourne même sans session ouverte
```

## Au quotidien

```bash
journalctl --user -u idlepond-publier -f          # suivre un passage
cat ~/.local/state/idlepond/dernier-publie        # le commit en ligne
less ~/idlepond/Logs/batch/unity.log              # le journal Unity du dernier build
systemctl --user start idlepond-publier           # passer tout de suite, sans attendre
rm ~/.local/state/idlepond/dernier-essai          # refaire le build du commit actuel
```

Un commit dont le build échoue n'est pas réessayé en boucle : le push suivant relance. Le site
en ligne reste alors sur la dernière version réussie.

## Limites

- Le bouton « Envoyer le relevé » n'a pas de destinataire sur Vercel (`POST /releve` n'existe
  que dans `outils/servir.py`) : en ligne, le relevé se télécharge sur l'appareil.
- `~/idlepond` est une copie de travail du serveur : on n'y développe pas, `surveiller.sh` la
  remet sur `origin/main` à chaque passage.
