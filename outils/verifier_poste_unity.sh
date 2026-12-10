#!/usr/bin/env bash
# IdlePond — le poste du runner Unity est-il prêt ? (docs/CI.md, « Installer le runner »)
#
#   outils/verifier_poste_unity.sh
#
# Vérifie, sans rien installer ni rien acheter : l'éditeur Unity à la version du projet
# (ProjectSettings/ProjectVersion.txt), les modules utiles, Python, Node, Git Bash, l'espace
# disque. Code 1 si un prérequis bloquant manque ; les manques non bloquants sont signalés.
set -uo pipefail
RACINE="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(sed -n 's/^m_EditorVersion: *//p' "$RACINE/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
UNITY="${UNITY:-/c/Program Files/Unity/Hub/Editor/$VERSION/Editor/Unity.exe}"
bloquant=0

ok()   { echo "  ok    $1"; }
manque() { echo "  MANQUE $1"; bloquant=1; }
note() { echo "  note  $1"; }

echo "Poste du runner Unity — projet en $VERSION"
if [ -x "$UNITY" ] || [ -f "$UNITY" ]; then ok "Unity : $UNITY"; else manque "Unity $VERSION introuvable ($UNITY) : l'installer par Unity Hub, ou régler UNITY"; fi
MODULES="$(dirname "$UNITY")/Data/PlaybackEngines"
if [ -d "$MODULES" ]; then
  [ -d "$MODULES/WebGLSupport" ] && ok "module WebGL" || note "module WebGL absent : le build WebGL échouera (Unity Hub ▸ Installs ▸ Add modules)"
  [ -d "$MODULES/AndroidPlayer" ] && ok "module Android" || note "module Android absent (seulement pour le build Android)"
fi
command -v python >/dev/null 2>&1 || command -v python3 >/dev/null 2>&1 && ok "Python" || manque "Python dans le PATH du compte du runner"
command -v node >/dev/null 2>&1 && ok "Node $(node --version)" || note "Node absent : seul le test du gabarit en a besoin (il tourne aussi sur un runner GitHub)"
command -v git >/dev/null 2>&1 && ok "Git $(git --version | cut -d' ' -f3)" || manque "Git"
[ -n "${BASH_VERSION:-}" ] && ok "Bash $BASH_VERSION" || manque "Git Bash"
LIBRE_GO=$(df -Pk "$RACINE" 2>/dev/null | awk 'NR==2 {print int($4/1048576)}')
if [ -n "$LIBRE_GO" ]; then
  [ "$LIBRE_GO" -ge 20 ] && ok "disque : $LIBRE_GO Go libres" || note "disque : $LIBRE_GO Go libres (prévoir 20 Go : Library/ et builds)"
fi
if [ -n "${GITHUB_ACTIONS:-}" ]; then ok "lancé par GitHub Actions"; else note "lancé hors d'Actions (vérification manuelle)"; fi
echo "Licence : ce script ne touche pas à la licence Unity et n'en achète aucune."
exit $bloquant
