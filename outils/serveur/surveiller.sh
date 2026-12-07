#!/usr/bin/env bash
# IdlePond — sur le serveur de build : si `main` a bougé sur GitHub, construire et publier.
# Lancé toutes les 5 minutes par idlepond-publier.timer (docs/SERVEUR-DE-BUILD.md).
#
# Seul le code déjà sur `main` est exécuté : ni pull request ni fork ne peut faire tourner
# quoi que ce soit sur le serveur.
set -uo pipefail

DEPOT="$(cd "$(dirname "$0")/../.." && pwd)"
ETAT="${XDG_STATE_HOME:-$HOME/.local/state}/idlepond"
mkdir -p "$ETAT"

# Un seul passage à la fois : un build long ne se fait pas doubler par le suivant.
exec 9>"$ETAT/verrou"
flock -n 9 || exit 0

cd "$DEPOT"
git fetch --quiet origin main || { echo "git fetch a échoué" >&2; exit 1; }
CIBLE="$(git rev-parse origin/main)"
DERNIER="$(cat "$ETAT/dernier-essai" 2>/dev/null || true)"
[ "$CIBLE" = "$DERNIER" ] && exit 0

echo "== $(date -Is) : main est à ${CIBLE:0:7}, publication"
# Copie de travail = origin/main exactement. `clean` sans -x : Library/ (ignoré par git)
# reste, et les builds suivants n'importent que ce qui a changé.
git checkout --quiet --force --detach "$CIBLE"
git clean -fdq
# publier-webgl.sh est lancé tel que main l'a (ce script-ci, déjà chargé, finit son passage).
echo "$CIBLE" > "$ETAT/dernier-essai"
if outils/publier-webgl.sh; then
  echo "$CIBLE" > "$ETAT/dernier-publie"
  echo "== $(date -Is) : ${CIBLE:0:7} en ligne"
else
  # On ne réessaie pas en boucle un commit cassé : le prochain push relance.
  echo "== $(date -Is) : ÉCHEC pour ${CIBLE:0:7} (journal : $DEPOT/Logs/batch/unity.log)" >&2
  exit 1
fi
