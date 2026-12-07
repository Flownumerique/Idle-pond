#!/usr/bin/env bash
# IdlePond — construire le WebGL avec l'Unity du PC et l'envoyer sur Vercel (docs/PUBLIER.md).
#
#   outils/publier-webgl.sh               # build + mise en ligne (production)
#   outils/publier-webgl.sh --sans-envoi  # build seulement, dans Build/webgl/
#
# Réglages secrets, lus dans ~/.config/idlepond/publier.env (modèle : outils/publier.env.exemple)
# ou dans l'environnement :
#   VERCEL_TOKEN         jeton Vercel (vercel.com/account/tokens)
#   VERCEL_ORG_ID        identifiant de l'équipe Vercel
#   VERCEL_PROJECT_ID    identifiant du projet Vercel
#
# Unity refuse d'ouvrir en batch un projet déjà ouvert : fermer l'éditeur avant.
set -euo pipefail

RACINE="$(cd "$(dirname "$0")/.." && pwd)"
ENVOYER=1
[ "${1:-}" = "--sans-envoi" ] && ENVOYER=0
# Version figée : une mise à jour de l'outil ne casse pas la publication en silence.
VERCEL_CLI="vercel@66.5.0"
REGLAGES="${IDLEPOND_REGLAGES:-$HOME/.config/idlepond/publier.env}"

if [ $ENVOYER -eq 1 ]; then
  if [ -r "$REGLAGES" ]; then set -a; . "$REGLAGES"; set +a; fi
  : "${VERCEL_TOKEN:?VERCEL_TOKEN manquant (voir $REGLAGES)}"
  : "${VERCEL_ORG_ID:?VERCEL_ORG_ID manquant (voir $REGLAGES)}"
  : "${VERCEL_PROJECT_ID:?VERCEL_PROJECT_ID manquant (voir $REGLAGES)}"
  # La version en ligne doit correspondre à un commit : on ne publie pas un travail en cours.
  if [ -n "$(git -C "$RACINE" status --porcelain)" ]; then
    echo "Des modifications ne sont pas commitées : commiter (ou les mettre de côté) avant de publier." >&2
    git -C "$RACINE" status --short >&2
    exit 1
  fi
fi

COMMIT="$(git -C "$RACINE" rev-parse --short HEAD)"
rm -rf "$RACINE/Build/webgl"

echo "== Build WebGL du commit $COMMIT (le premier importe tout le projet : 15 à 30 min)"
bash "$RACINE/outils/unity.sh" build webgl || {
  echo "Le build a échoué : voir Logs/batch/unity.log" >&2
  exit 1
}
[ -f "$RACINE/Build/webgl/index.html" ] || { echo "Pas d'index.html dans Build/webgl/" >&2; exit 1; }

[ $ENVOYER -eq 0 ] && { echo "== Build prêt dans Build/webgl/ (non envoyé)"; exit 0; }

echo "== Envoi sur Vercel ($VERCEL_CLI)"
# Les en-têtes des fichiers compressés (comme outils/servir.py) : le navigateur décompresse lui-même.
cp "$RACINE/outils/vercel.json" "$RACINE/Build/webgl/vercel.json"
cd "$RACINE/Build/webgl"
npx --yes "$VERCEL_CLI" deploy --prod --yes --token "$VERCEL_TOKEN"
echo "== En ligne : commit $COMMIT"
