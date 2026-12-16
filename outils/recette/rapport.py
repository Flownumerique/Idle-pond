"""IdlePond — rapport de recette J1 : le modèle à remplir, puis la liste des tickets (2026-12-16).

    python outils/recette/rapport.py modele [--sha SHA] [--date AAAA-MM-JJ] [-o fichier.md]
        écrit le rapport daté à remplir (une section par appareil : iPhone Safari, PC Chromium,
        iPad Safari, Android Chrome), les lignes et leurs tickets lus dans outils/recette/grille.html ;
    python outils/recette/rapport.py tickets rapport-rempli.md [--json]
        lit le rapport rempli et dit, ticket par ticket : à fermer, à corriger, ou en attente.

Colonne « Résultat » : PASS, FAIL ou non testé. Vide = non joué (compte comme non testé). On
accepte aussi OK et KO. Règle d'or de la recette : l'émulation n'est pas du matériel réel.
Une ligne marquée R (matériel réel) ne vaut PASS que si un appareil réel l'a passée (iPhone,
iPad, Android) ; un PASS sur PC seulement la laisse « partielle ». Un seul FAIL, sur n'importe
quel appareil, met tous ses tickets « à corriger ».

Python standard seulement.
"""
import argparse
import json
import os
import re
import subprocess
import sys
from datetime import date

ICI = os.path.dirname(os.path.abspath(__file__))
GRILLE = os.path.join(ICI, "grille.html")
PARTIES = os.path.join(ICI, "parties", "parties-de-recette.json")

# L'ordre de la recette : iPhone Safari d'abord, puis Chromium, puis iPad.
APPAREILS = [
    ("iphone", "iPhone Safari", True),
    ("pc", "PC Chromium", False),
    ("ipad", "iPad Safari", True),
    ("android", "Android Chrome", True),
]


def lire_la_grille(chemin=GRILLE):
    """[(section, [(n, scenario, attendu, app, tickets, partie)])] lu dans le tableau JS de la grille."""
    sections = []
    courante = None
    with open(chemin, encoding="utf-8") as f:
        for ligne in f:
            ligne = ligne.strip()
            m = re.match(r'^\["(3\.\d+[^"]*)",\[$', ligne)
            if m:
                courante = (m.group(1), [])
                sections.append(courante)
                continue
            if courante is None or not re.match(r"^\[\d+,\"", ligne):
                continue
            # La ligne finit par `],` ou, en fin de section, `]]],` / `]]];` : on garde un seul `]`.
            corps = ligne.rstrip(";,]") + "]"
            try:
                ligne_lue = json.loads(corps)
            except ValueError:
                ligne_lue = None
            if not isinstance(ligne_lue, list) or len(ligne_lue) < 5:
                continue
            partie = ligne_lue[5] if len(ligne_lue) > 5 else ""
            courante[1].append((ligne_lue[0], ligne_lue[1], ligne_lue[2], ligne_lue[3], ligne_lue[4], partie))
    return sections


def lignes_a_plat(chemin=GRILLE):
    return {r[0]: r for _, rows in lire_la_grille(chemin) for r in rows}


def tickets_de(texte):
    return re.findall(r"#\d+", texte or "")


def sha_du_depot():
    try:
        return subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ICI, text=True).strip()
    except Exception:
        return "<SHA complet>"


def cellule(texte):
    return str(texte).replace("|", "/").replace("\n", " ")


def modele(sha, jour):
    sections = lire_la_grille()
    total = sum(len(rows) for _, rows in sections)
    sortie = [
        f"# Rapport de recette WebGL — {jour}",
        "",
        f"Commit / build : `{sha}`   (Réglages ▸ À propos affiche le même SHA : oui / non)",
        "URL / serveur : `http://<IP du PC>:8080` (python outils/servir.py)",
        f"Grille : docs/RECETTE-WEBGL.md, lignes 1 à {total}. Parties : outils/recette/parties/ (mode d'emploi : docs/recette/MODE-D-EMPLOI.md).",
        "",
        "Résultat : **PASS**, **FAIL** ou **non testé**. Vide = non joué. Une ligne R (matériel réel) ne se passe pas à l'émulation.",
        "Une mesure indisponible s'écrit « indisponible », jamais estimée.",
        "",
        "Suites automatisées (build recetté) : EditMode `<passés / ignorés / échecs>` · PlayMode `<...>` · Gabarit node `<...>`",
        "",
    ]
    parties = {}
    try:
        with open(PARTIES, encoding="utf-8") as f:
            parties = {p["id"]: p for p in json.load(f)}
    except Exception:
        pass
    for cle, nom, reel in APPAREILS:
        sortie += [
            f"## {nom}",
            "",
            "Appareil / OS : `<modèle, iOS>`   Navigateur : `<version>`   " + ("Matériel réel : oui" if reel else "Réel / émulé : `<...>`"),
            "Profil dédié, partie personnelle intacte : oui / non",
            "",
            "| n° | App. | Scénario | Tickets | Partie à charger | Résultat | Remarque |",
            "|---|---|---|---|---|---|---|",
        ]
        for titre, rows in sections:
            sortie.append(f"| | | **{cellule(titre)}** | | | | |")
            for n, scenario, _attendu, app, tickets, partie in rows:
                partie_txt = f"`{partie}`" if partie else ""
                sortie.append(f"| {n} | {app} | {cellule(scenario)} | {cellule(tickets)} | {partie_txt} | | |")
        sortie += ["", "Mesures (§3.7) : démarrage froid / chaud, fluidité, mémoire, température : `<...>`", ""]
    sortie += [
        "## Anomalies et décision",
        "",
        "Anomalies ouvertes : `#<n> <titre> (bloquante oui / non)`",
        "Non testé, et pourquoi : `<liste>`",
        "Décision : prêt / pas prêt",
        "",
        "Pour trier les tickets : `python outils/recette/rapport.py tickets <ce fichier>`.",
        "",
    ]
    return "\n".join(sortie)


def statut(texte):
    t = (texte or "").strip().strip("*`").strip().lower()
    if t in ("pass", "ok"):
        return "pass"
    if t in ("fail", "ko"):
        return "fail"
    if t in ("non testé", "non teste", "nt", "indisponible"):
        return "nt"
    return ""


def appareil_de(titre):
    t = titre.lower()
    for cle, nom, reel in APPAREILS:
        if nom.lower() in t or cle in t.split():
            return cle
    return None


def lire_le_rapport(texte):
    """{appareil: {n: (statut, remarque)}} — tableaux « | n | ... | Résultat | Remarque | »."""
    resultats = {}
    appareil = None
    for ligne in texte.splitlines():
        if ligne.startswith("## "):
            appareil = appareil_de(ligne[3:])
            if appareil:
                resultats.setdefault(appareil, {})
            continue
        if appareil is None or not ligne.startswith("|"):
            continue
        cellules = [c.strip() for c in ligne.strip().strip("|").split("|")]
        if len(cellules) < 6 or not cellules[0].isdigit():
            continue
        resultats[appareil][int(cellules[0])] = (statut(cellules[5]), " | ".join(cellules[6:]).strip())
    return resultats


def trier(resultats, grille):
    """{ticket: {etat, lignes: {n: etat_de_ligne}}} ; etat : a_fermer, a_corriger, en_attente."""
    reels = {cle for cle, _nom, reel in APPAREILS if reel}
    etat_ligne = {}
    for n, (_h, _scenario, _attendu, app, _tickets, _partie) in grille.items():
        etats = [(cle, resultats[cle][n][0]) for cle in resultats if n in resultats[cle]]
        if any(s == "fail" for _, s in etats):
            etat_ligne[n] = "fail"
        elif app == "R":
            if any(s == "pass" and cle in reels for cle, s in etats):
                etat_ligne[n] = "pass"
            elif any(s == "pass" for _, s in etats):
                etat_ligne[n] = "partiel"
            else:
                etat_ligne[n] = "nt"
        else:
            etat_ligne[n] = "pass" if any(s == "pass" for _, s in etats) else "nt"
    tickets = {}
    for n, ligne in grille.items():
        for t in tickets_de(ligne[4]):
            tickets.setdefault(t, {})[n] = etat_ligne[n]
    sortie = {}
    for t, lignes in tickets.items():
        valeurs = set(lignes.values())
        if "fail" in valeurs:
            etat = "a_corriger"
        elif valeurs == {"pass"}:
            etat = "a_fermer"
        else:
            etat = "en_attente"
        sortie[t] = {"etat": etat, "lignes": lignes}
    return sortie


def cle_de_ticket(t):
    return int(t[1:])


def afficher(tri, resultats):
    titres = [
        ("a_fermer", "À FERMER (toutes leurs lignes passées)"),
        ("a_corriger", "À CORRIGER (au moins une ligne en échec : ouvrir un correctif court)"),
        ("en_attente", "EN ATTENTE (des lignes non testées ou seulement passées en émulation)"),
    ]
    for etat, titre in titres:
        groupe = sorted((t for t, v in tri.items() if v["etat"] == etat), key=cle_de_ticket)
        print(f"\n{titre} : {len(groupe)}")
        for t in groupe:
            lignes = tri[t]["lignes"]
            if etat == "a_fermer":
                print(f"  {t}  (lignes {', '.join(map(str, sorted(lignes)))})")
            elif etat == "a_corriger":
                ko = [n for n, e in sorted(lignes.items()) if e == "fail"]
                notes = []
                for n in ko:
                    for cle in resultats:
                        s, r = resultats[cle].get(n, ("", ""))
                        if s == "fail":
                            notes.append(f"{n} ({cle}){' : ' + r if r else ''}")
                print(f"  {t}  ligne(s) en échec : {' ; '.join(notes)}")
            else:
                reste = [f"{n}{'~' if e == 'partiel' else ''}" for n, e in sorted(lignes.items()) if e != "pass"]
                print(f"  {t}  reste : {', '.join(reste)}   (~ = passée à l'émulation seulement)")
    n_f = sum(1 for v in tri.values() if v["etat"] == "a_fermer")
    print(f"\nSortie de J1 : au moins 15 tickets fermés ; ici {n_f} à fermer.")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sous = ap.add_subparsers(dest="commande", required=True)
    m = sous.add_parser("modele")
    m.add_argument("--sha", default=None)
    m.add_argument("--date", default=None)
    m.add_argument("-o", "--sortie", default=None)
    t = sous.add_parser("tickets")
    t.add_argument("rapport")
    t.add_argument("--json", action="store_true")
    a = ap.parse_args(argv)
    if a.commande == "modele":
        jour = a.date or date.today().isoformat()
        texte = modele(a.sha or sha_du_depot(), jour)
        if a.sortie:
            with open(a.sortie, "w", encoding="utf-8", newline="\n") as f:
                f.write(texte)
            print(f"Rapport écrit : {a.sortie}")
        else:
            sys.stdout.write(texte)
        return 0
    with open(a.rapport, encoding="utf-8") as f:
        resultats = lire_le_rapport(f.read())
    tri = trier(resultats, lignes_a_plat())
    if a.json:
        print(json.dumps({t: v for t, v in sorted(tri.items(), key=lambda kv: cle_de_ticket(kv[0]))}, ensure_ascii=False, indent=2))
    else:
        afficher(tri, resultats)
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
