#!/usr/bin/env python3
"""IdlePond — rapport des suites Unity, rattaché au commit testé.

    python outils/rapport_ci.py [dossier] [--build=Build/webgl] > rapport.md

Lit les résultats NUnit d'Unity (`Logs/batch/resultats-*.xml`), écrit un rapport Markdown :
commit, date, et pour chaque suite total / réussis / échoués / ignorés, puis la liste des
échecs et des tests ignorés avec leur motif. Code de sortie 1 si une suite a échoué ou si
aucun résultat n'est trouvé : un rapport vide ne passe jamais pour un succès.

Le rapport commence par les **niveaux de validation** (décision de l'auteur du 2026-12-10) : tests
purs, compilation Unity, tests dans Unity, captures, build WebGL, recette WebGL, appareils réels.
Chacun dit ce que CE run en sait ; ce qu'il ne couvre pas est écrit « non couvert », jamais réussi.
"""
import datetime
import glob
import os
import subprocess
import sys
import xml.etree.ElementTree as ET


def commit():
    sha = os.environ.get("GITHUB_SHA")
    if sha:
        return sha
    try:
        return subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip()
    except Exception:
        return "inconnu"


def lire(chemin):
    racine = ET.parse(chemin).getroot()
    suite = os.path.basename(chemin)[len("resultats-"):-len(".xml")]
    echecs, ignores = [], []
    for cas in racine.iter("test-case"):
        resultat = cas.get("result", "")
        if resultat.startswith("Failed"):
            message = (cas.findtext("failure/message") or "").strip().splitlines()
            echecs.append((cas.get("fullname"), message[0] if message else ""))
        elif resultat == "Skipped":
            motif = (cas.findtext("reason/message") or "").strip().splitlines()
            ignores.append((cas.get("fullname"), motif[0] if motif else ""))
    echoue = bool(echecs) or racine.get("result", "").startswith("Failed")
    return suite, racine, echecs, ignores, echoue


def niveaux(dossier, fichiers, build):
    """Les niveaux de validation, du plus sûr au plus proche du joueur."""
    par_suite = {}
    for chemin in fichiers:
        suite, racine, echecs, ignores, echoue = lire(chemin)
        par_suite[suite] = (racine, echoue)

    def suite(nom):
        if nom not in par_suite:
            return "non lancé"
        racine, echoue = par_suite[nom]
        return f"{'❌ échec' if echoue else '✅ réussi'} ({racine.get('passed')}/{racine.get('total')})"

    compilation = "✅ réussie" if fichiers else "❌ échouée ou non lancée (aucun résultat)"
    pur = os.environ.get("RESULTAT_TESTS_PURS")
    if build is None:
        construit = "non demandé"
    else:
        construit = "✅ produit" if os.path.isfile(os.path.join(build, "index.html")) else "❌ absent"
    return [
        "## Niveaux de validation",
        "",
        "| Niveau | Ce run |",
        "|---|---|",
        f"| Tests purs (.NET, hors Unity) | {pur or 'voir le travail « Tests purs » du même run'} |",
        f"| Compilation Unity | {compilation} |",
        f"| Tests Unity EditMode | {suite('EditMode')} |",
        f"| Tests Unity PlayMode | {suite('PlayMode')} |",
        f"| Captures | {suite('captures')} |",
        f"| Build WebGL | {construit} |",
        "| Recette WebGL (navigateurs) | non couvert : manuel, `docs/RECETTE-WEBGL.md` |",
        "| Essais sur appareils réels | non couvert : manuel |",
        "",
        "Des tests purs réussis ne valident pas une fonctionnalité Unity.",
        "",
    ]


def main(dossier, build=None):
    fichiers = sorted(glob.glob(os.path.join(dossier, "resultats-*.xml")))
    lignes = [
        "# Rapport des tests IdlePond",
        "",
        f"- Commit : `{commit()}`",
        f"- Date (UTC) : {datetime.datetime.now(datetime.timezone.utc):%Y-%m-%d %H:%M}",
        "",
    ] + niveaux(dossier, fichiers, build)
    if not fichiers:
        lignes.append("**Aucun résultat trouvé** dans `%s` : la compilation a probablement échoué." % dossier)
        print("\n".join(lignes))
        return 1
    lignes += ["| Suite | Total | Réussis | Échoués | Ignorés | Verdict |", "|---|---|---|---|---|---|"]
    details, code = [], 0
    for chemin in fichiers:
        suite, racine, echecs, ignores, echoue = lire(chemin)
        code |= echoue
        lignes.append(
            f"| {suite} | {racine.get('total')} | {racine.get('passed')} | {racine.get('failed')} "
            f"| {racine.get('skipped')} | {'❌' if echoue else '✅'} |"
        )
        for nom, message in echecs:
            details.append(f"- ❌ **{suite}** `{nom}` — {message[:300]}")
        for nom, motif in ignores:
            details.append(f"- ⏸ {suite} `{nom}` — {motif[:200] or 'sans motif'}")
    if details:
        lignes += ["", "## Échecs et tests ignorés", ""] + details
    print("\n".join(lignes))
    return 1 if code else 0


if __name__ == "__main__":
    arguments = [a for a in sys.argv[1:] if not a.startswith("--build=")]
    build = next((a[len("--build="):] for a in sys.argv[1:] if a.startswith("--build=")), None)
    sys.exit(main(arguments[0] if arguments else os.path.join("Logs", "batch"), build))
