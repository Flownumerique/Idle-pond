#!/usr/bin/env bash
# Simule la boucle « fouiller, garder ou briser, nourrir le corail » (spec du 2026-12-27, §5).
# Travaille sur une COPIE du noyau et du simulateur : le jeu n'est jamais modifié.
#   outils/simulation-segments/lancer.sh            tous les scénarios
#                                                  (scenarios.txt, quatre à la fois : 120 scénarios, plusieurs minutes)
#   outils/simulation-segments/lancer.sh NOM k=v …  un seul, réglages remplacés (detail=1 : vie par vie)
#   NETTOYE=1 outils/simulation-segments/lancer.sh …  sans les réductions de prix que l'étape 1 retire
#                                                  (sans effet une fois l'étape 1 faite)
set -euo pipefail
ici="$(cd "$(dirname "$0")" && pwd)"; jeu="$ici/../../Assets/IdlePond"
travail="${TRAVAIL:-$(mktemp -d)}"; mkdir -p "$travail"; export TRAVAIL="$travail"
rm -rf "$travail/Noyau" "$travail/Simulateur"
cp -r "$jeu/Noyau" "$jeu/Simulateur" "$travail/"; rm -f "$travail/Simulateur/IsExternalInit.cs"
cp "$ici/Experience.cs" "$travail/"; cp "$ici/Simulation.csproj.modele" "$travail/Simulation.csproj"
# Chaque insertion doit trouver sa ligne une fois exactement : sinon le noyau a changé, on s'arrête.
python3 - "$travail" <<'P'
import sys
def poser(f, avant, apres, fois=1):
    p=f"{sys.argv[1]}/{f}"; s=open(p,encoding="utf-8-sig").read()
    if s.count(avant)!=fois: sys.exit(f"{f} : {s.count(avant)} fois « {avant} », le noyau a changé")
    open(p,"w",encoding="utf-8").write(s.replace(avant,apres))
E="IdlePond.Experience."
poser("Noyau/Economie.cs",".Fois(BoucleDesReliques.ForceDuSavoir(etat));",f".Fois(BoucleDesReliques.ForceDuSavoir(etat)).Mul({E}Force);")
poser("Noyau/Economie.cs","if (Expeditions.Manque(etat, espece.Id)) return new Decimal(0);",f"if (Expeditions.Manque(etat, espece.Id) || {E}Fouille(espece.Assise)) return new Decimal(0);")
poser("Noyau/Economie.cs","PerceeOuverte(EtatJeu etat) => ",f"PerceeOuverte(EtatJeu etat) => {E}RocheOuverte(etat.Cycle.PaliersOuverts) && ")
poser("Noyau/Constantes.cs","const double HERITAGE_PAR_PALIER = 1.4",f"static double HERITAGE_PAR_PALIER => {E}Memoire")
poser("Noyau/Densite.cs","- Constantes.MARGE_D_HERITAGE);",f"- {E}Marge(Constantes.MARGE_D_HERITAGE));")
poser("Noyau/Donnees/NoeudsTechnique.cs","Constantes.HERITAGE_PAR_PALIER",f"{E}NoeudsDeMemoire",3)
poser("Simulateur/Simulateur.cs","internal static EtatJeu DepenserSelonLaPolitique","public static EtatJeu DepenserSelonLaPolitique")
import os, re
if os.environ.get("NETTOYE"):
    p=f"{sys.argv[1]}/Noyau/Donnees/RegistreDesBonus.cs"; s=open(p,encoding="utf-8-sig").read()
    s=re.sub(r"^\s*new Bonus\([^\n]*GenreDeBonus\.ReductionDeCout[^\n]*\n","",s,flags=re.M); open(p,"w",encoding="utf-8").write(s)
    poser("Noyau/Economie.cs","if (effet.Terme != terme) continue;","if (effet.Terme != terme || effet.Genre == GenreDEffetDeSucces.ReductionCout) continue;")
P
dotnet build "$travail/Simulation.csproj" -c Release -v q --nologo -o "$travail/bin" >"$travail/build.log" 2>&1 || { grep error "$travail/build.log" | sort -u | head; exit 1; }
if [ $# -gt 0 ]; then exec dotnet "$travail/bin/Simulation.dll" "$@"; fi
grep -v '^#' "$ici/scenarios.txt" | xargs -P 4 -L1 sh -c 'timeout 80 dotnet "$TRAVAIL/bin/Simulation.dll" "$0" "$@" >"$TRAVAIL/$0.md" || echo "$0 : interrompu"'
for n in $(grep -v '^#' "$ici/scenarios.txt" | cut -d' ' -f1); do cat "$TRAVAIL/$n.md"; done
