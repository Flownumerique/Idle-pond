#!/usr/bin/env bash
# IdlePond — construire le WebGL dans Docker (Unity pour Linux, images GameCI) et l'envoyer
# sur Vercel. Pensé pour le serveur de build (docs/SERVEUR-DE-BUILD.md), utilisable à la main.
#
#   outils/publier-webgl.sh               # build + mise en ligne (production)
#   outils/publier-webgl.sh --sans-envoi  # build seulement, dans Build/webgl/
#
# Réglages, lus dans l'environnement (le service les prend dans ~/.config/idlepond/publier.env) :
#   UNITY_LICENSE_FILE   le fichier de licence Unity (.ulf), obligatoire
#   VERCEL_TOKEN         jeton Vercel (vercel.com/account/tokens), sauf --sans-envoi
#   VERCEL_ORG_ID        identifiant de l'équipe Vercel                  — idem
#   VERCEL_PROJECT_ID    identifiant du projet Vercel                    — idem
#   IMAGE_UNITY          facultatif : l'image Docker de l'éditeur (déduite de ProjectVersion.txt)
set -euo pipefail

RACINE="$(cd "$(dirname "$0")/.." && pwd)"
ENVOYER=1
[ "${1:-}" = "--sans-envoi" ] && ENVOYER=0

VERSION="$(awk '/^m_EditorVersion:/ {print $2}' "$RACINE/ProjectSettings/ProjectVersion.txt")"
IMAGE_UNITY="${IMAGE_UNITY:-unityci/editor:ubuntu-$VERSION-webgl-3.2.2}"
# Versions figées : une mise à jour de l'outil ne casse pas la publication en silence.
IMAGE_NODE="node:22.21.1-slim"
VERCEL_CLI="vercel@66.5.0"

: "${UNITY_LICENSE_FILE:?UNITY_LICENSE_FILE : le chemin du fichier de licence Unity (.ulf)}"
[ -r "$UNITY_LICENSE_FILE" ] || { echo "Licence illisible : $UNITY_LICENSE_FILE" >&2; exit 1; }
if [ $ENVOYER -eq 1 ]; then
  : "${VERCEL_TOKEN:?VERCEL_TOKEN manquant}"
  : "${VERCEL_ORG_ID:?VERCEL_ORG_ID manquant}"
  : "${VERCEL_PROJECT_ID:?VERCEL_PROJECT_ID manquant}"
fi

MOI="$(id -u):$(id -g)"
mkdir -p "$RACINE/Logs/batch"
rm -rf "$RACINE/Build/webgl"

echo "== Build WebGL ($IMAGE_UNITY)"
# Unity tourne en root dans le conteneur : on rend les fichiers à l'utilisateur du serveur à la
# fin, réussite ou échec, sinon le prochain `git clean` ou `rm` bute sur des fichiers à root.
docker run --rm \
  -v "$RACINE":/projet \
  -v "$(realpath "$UNITY_LICENSE_FILE")":/licence.ulf:ro \
  -e MOI="$MOI" \
  "$IMAGE_UNITY" \
  bash -c '
    mkdir -p /root/.local/share/unity3d/Unity
    cp /licence.ulf /root/.local/share/unity3d/Unity/Unity_lic.ulf
    unity-editor -batchmode -nographics -quit -projectPath /projet -buildTarget WebGL \
      -executeMethod IdlePond.Editeur.Constructeur.WebGL -logFile /projet/Logs/batch/unity.log
    CODE=$?
    chown -R "$MOI" /projet
    exit $CODE
  ' || {
    echo "Le build a échoué : voir Logs/batch/unity.log" >&2
    grep -E "error CS[0-9]+|\[Constructeur\]|License|licen[cs]e" "$RACINE/Logs/batch/unity.log" 2>/dev/null \
      | sort -u | head -30 >&2
    exit 1
  }
grep "\[Constructeur\]" "$RACINE/Logs/batch/unity.log" || true
[ -f "$RACINE/Build/webgl/index.html" ] || { echo "Pas d'index.html dans Build/webgl/" >&2; exit 1; }

[ $ENVOYER -eq 0 ] && { echo "== Build prêt dans Build/webgl/ (non envoyé)"; exit 0; }

echo "== Envoi sur Vercel ($VERCEL_CLI)"
# Les en-têtes des fichiers compressés (comme outils/servir.py) : le navigateur décompresse lui-même.
cp "$RACINE/outils/serveur/vercel.json" "$RACINE/Build/webgl/vercel.json"
docker run --rm \
  --user "$MOI" -e HOME=/tmp \
  -v "$RACINE/Build/webgl":/site -w /site \
  -e VERCEL_TOKEN -e VERCEL_ORG_ID -e VERCEL_PROJECT_ID \
  "$IMAGE_NODE" \
  sh -c "npx --yes $VERCEL_CLI deploy --prod --yes --token \"\$VERCEL_TOKEN\""
