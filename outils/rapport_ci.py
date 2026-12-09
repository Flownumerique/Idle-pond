#!/usr/bin/env python3
"""IdlePond — rapport des suites Unity, rattaché au commit testé.

    python outils/rapport_ci.py [dossier] > rapport.md

Lit les résultats NUnit d'Unity (`Logs/batch/resultats-*.xml`), écrit un rapport Markdown :
commit, date, et pour chaque suite total / réussis / échoués / ignorés, puis la liste des
échecs et des tests ignorés avec leur motif. Code de sortie 1 si une suite a échoué ou si
aucun résultat n'est trouvé : un rapport vide ne passe jamais pour un succès.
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


def main(dossier):
    fichiers = sorted(glob.glob(os.path.join(dossier, "resultats-*.xml")))
    lignes = [
        "# Rapport des tests IdlePond",
        "",
        f"- Commit : `{commit()}`",
        f"- Date (UTC) : {datetime.datetime.now(datetime.timezone.utc):%Y-%m-%d %H:%M}",
        "",
    ]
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
    sys.exit(main(sys.argv[1] if len(sys.argv) > 1 else os.path.join("Logs", "batch")))
