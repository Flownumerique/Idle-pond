#!/usr/bin/env bash
# IdlePond — construire le WebGL avec l'Unity du PC et l'envoyer sur Vercel (docs/PUBLIER.md).
#
#   outils/publier-webgl.sh               # build + mise en ligne (production)
#   outils/publier-webgl.sh --sans-envoi  # build seulement, dans Build/webgl/
#
# Vercel : par défaut, la connexion de la CLI (`npx vercel login`, une fois) et le lien du
# dossier vers le projet (`Build/webgl/.vercel/`, fait par `npx vercel link`, gardé d'un build
# à l'autre). Sinon, dans ~/.config/idlepond/publier.env (modèle : outils/publier.env.exemple)
# ou dans l'environnement : VERCEL_TOKEN, VERCEL_ORG_ID, VERCEL_PROJECT_ID.
#
# Unity refuse d'ouvrir en batch un projet déjà ouvert : fermer l'éditeur avant.
set -euo pipefail

RACINE="$(cd "$(dirname "$0")/.." && pwd)"
SORTIE="$RACINE/Build/webgl"
ENVOYER=1
[ "${1:-}" = "--sans-envoi" ] && ENVOYER=0
# Version figée : une mise à jour de l'outil ne casse pas la publication en silence.
VERCEL_CLI="vercel@66.5.0"
REGLAGES="${IDLEPOND_REGLAGES:-$HOME/.config/idlepond/publier.env}"

if [ $ENVOYER -eq 1 ]; then
  if [ -r "$REGLAGES" ]; then set -a; . "$REGLAGES"; set +a; fi
  # Sans lien ni identifiants, `vercel deploy --yes` créerait un nouveau projet : on s'arrête.
  if [ -z "${VERCEL_PROJECT_ID:-}" ] && [ ! -f "$SORTIE/.vercel/project.json" ]; then
    echo "Build/webgl/ n'est lié à aucun projet Vercel : lancer une fois" >&2
    echo "  mkdir -p Build/webgl && cd Build/webgl && npx $VERCEL_CLI link" >&2
    exit 1
  fi
  # La version en ligne doit correspondre à un commit : on ne publie pas un travail en cours.
  if [ -n "$(git -C "$RACINE" status --porcelain)" ]; then
    echo "Des modifications ne sont pas commitées : commiter (ou les mettre de côté) avant de publier." >&2
    git -C "$RACINE" status --short >&2
    exit 1
  fi
fi

COMMIT="$(git -C "$RACINE" rev-parse --short HEAD)"
# Ticket #48 : le constructeur écrit ce SHA dans le build et dans Build/webgl/version.json.
IDLEPOND_COMMIT="$(git -C "$RACINE" rev-parse HEAD)"
export IDLEPOND_COMMIT

# Le lien Vercel survit au build, qui repart d'un dossier vide.
LIEN=""
if [ -d "$SORTIE/.vercel" ]; then
  LIEN="$(mktemp -d)"
  cp -r "$SORTIE/.vercel" "$LIEN/"
fi
remettre_le_lien() {
  if [ -n "$LIEN" ]; then
    mkdir -p "$SORTIE" && cp -r "$LIEN/.vercel" "$SORTIE/" && rm -rf "$LIEN"
    LIEN=""
  fi
}
trap remettre_le_lien EXIT
rm -rf "$SORTIE"

echo "== Build WebGL du commit $COMMIT (le premier importe tout le projet : 15 à 30 min)"
bash "$RACINE/outils/unity.sh" build webgl || {
  echo "Le build a échoué : voir Logs/batch/unity.log" >&2
  exit 1
}
[ -f "$SORTIE/index.html" ] || { echo "Pas d'index.html dans Build/webgl/" >&2; exit 1; }
# Le build doit dire le commit qu'on vient de construire, sinon on ne publie pas.
[ -f "$SORTIE/version.json" ] || { echo "Pas de version.json dans Build/webgl/" >&2; exit 1; }
grep -q "\"commit\": *\"$IDLEPOND_COMMIT\"" "$SORTIE/version.json" || {
  echo "version.json ne porte pas le commit $IDLEPOND_COMMIT :" >&2
  cat "$SORTIE/version.json" >&2
  exit 1
}
echo "== Identité du build :"
cat "$SORTIE/version.json"
remettre_le_lien

[ $ENVOYER -eq 0 ] && { echo "== Build prêt dans Build/webgl/ (non envoyé)"; exit 0; }

echo "== Envoi sur Vercel ($VERCEL_CLI)"
# Les en-têtes des fichiers compressés (comme outils/servir.py) : le navigateur décompresse lui-même.
cp "$RACINE/outils/vercel.json" "$SORTIE/vercel.json"
ARGS=(deploy --prod --yes)
[ -n "${VERCEL_TOKEN:-}" ] && ARGS+=(--token "$VERCEL_TOKEN")
cd "$SORTIE"
npx --yes "$VERCEL_CLI" "${ARGS[@]}"
echo "== En ligne : commit $COMMIT"
