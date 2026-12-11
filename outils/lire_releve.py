"""IdlePond — lire un relevé de vraie partie (télémétrie, 2026-12-02).

    python outils/lire_releve.py                 # le relevé le plus récent de Logs/releves/
    python outils/lire_releve.py chemin.json     # un relevé donné
    python outils/lire_releve.py --csv           # écrit aussi les minutes en CSV à côté

Le relevé vient du bouton « Envoyer le relevé » (Réglages ▸ Jeu), reçu par outils/servir.py.
Une ligne `partie` (partie effacée ou importée) sépare deux parties, résumées l'une après
l'autre. Une ligne illisible ou d'un type inconnu est ignorée.
"""
import argparse
import csv
import io
import json
import os
import statistics
import sys
from collections import Counter
from datetime import datetime

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOSSIER_DES_RELEVES = os.path.join(RACINE, "Logs", "releves")
CHAMPS_DE_MINUTE = ["t", "jeu", "manaParSeconde", "mana", "contenance", "creux", "touchers", "achatsAuto", "niveauHeros"]


def _nombre(x, decimales=1):
    """Un nombre à la française : 2,5 ; un entier sans décimale."""
    if x is None:
        return "—"
    if float(x).is_integer():
        return str(int(x))
    return f"{x:.{decimales}f}".replace(".", ",")


def _heures(secondes):
    return f"{secondes / 3600:.1f}".replace(".", ",") + " h"


def _date(ms):
    return datetime.fromtimestamp(ms / 1000).strftime("%d/%m %H:%M") if ms else "—"


def _pluriel(n, mot):
    return f"{n} {mot}{'s' if n > 1 else ''}"


def _lignes(paquet):
    return [l for l in paquet.get("journal") or [] if isinstance(l, dict) and "type" in l]


def decouper(paquet):
    """Les parties du journal, séparées par les lignes `partie`."""
    parties, courante = [], []
    for ligne in _lignes(paquet):
        if ligne["type"] == "partie":
            parties.append(courante)
            courante = []
        else:
            courante.append(ligne)
    parties.append(courante)
    return parties


def _resumer_une_partie(lignes):
    par_type = {}
    for ligne in lignes:
        par_type.setdefault(ligne["type"], []).append(ligne)
    sortie = []

    sessions = par_type.get("session", [])
    pauses = par_type.get("pause", [])
    durees = [p.get("dureeSession", 0) for p in pauses]
    sortie.append(f"  Sessions : {_pluriel(len(sessions), 'session')}"
                  + (f", durée médiane {_nombre(statistics.median(durees) / 60)} min, total {_heures(sum(durees))}" if durees else ""))
    heures = Counter(datetime.fromtimestamp(s["t"] / 1000).hour for s in sessions if s.get("t"))
    if heures:
        sortie.append("    heures de la journée : " + ", ".join(f"{h} h ({n})" for h, n in sorted(heures.items())))

    absences = par_type.get("absence", [])
    if absences:
        absentes = sum(a.get("absentes", 0) for a in absences)
        creditees = sum(a.get("creditees", 0) for a in absences)
        perdue = (absentes - creditees) / absentes * 100 if absentes else 0
        sortie.append(f"  Absences : {len(absences)}, crédité {_heures(creditees)} sur {_heures(absentes)}"
                      f" ({_nombre(perdue, 0)} % perdus au plafond)")
        longues = sorted((a.get("absentes", 0) for a in absences), reverse=True)[:5]
        sortie.append("    les plus longues : " + ", ".join(_heures(x) for x in longues))
    else:
        sortie.append("  Absences : aucune")

    minutes = par_type.get("minute", [])
    touchers = [m.get("touchers", 0) for m in minutes]
    if touchers:
        sortie.append(f"  Minutes d'application ouverte : {len(minutes)} ;"
                      f" touchers par minute : médiane {_nombre(statistics.median(touchers))}, pic {max(touchers)}")
    else:
        sortie.append("  Minutes d'application ouverte : 0")

    progression = sorted(par_type.get("lieu", []) + par_type.get("renaissance", []), key=lambda l: l.get("t", 0))
    if progression:
        sortie.append("  Progression :")
        for ligne in progression:
            quand = f"à {_heures(ligne.get('jeu', 0))} de jeu, le {_date(ligne.get('t'))}"
            if ligne["type"] == "lieu":
                sortie.append(f"    lieu {ligne.get('id')} {quand}")
            else:
                sortie.append(f"    renaissance {ligne.get('renaissances')} {quand}, vie de {_heures(ligne.get('dureeSecondes', 0))}")

    achats = par_type.get("achat", [])
    if achats:
        compte = Counter(a.get("genre") for a in achats)
        sortie.append("  Achats : " + ", ".join(f"{g} {n}" for g, n in compte.most_common()))
    sortie.append(f"  achats des techniques : {sum(m.get('achatsAuto', 0) for m in minutes)}")

    pleines = par_type.get("pleine", [])
    if pleines:
        temps = 0.0
        for pleine in pleines:
            suivantes = [l.get("jeu", 0) for l in lignes
                         if l["type"] in ("achat", "minute") and l.get("jeu", 0) > pleine.get("jeu", 0)]
            if suivantes:
                temps += min(suivantes) - pleine.get("jeu", 0)
        sortie.append(f"  mare pleine : {len(pleines)} fois, environ {_nombre(temps / 60)} min avant un achat ou la minute suivante")
    else:
        sortie.append("  mare pleine : jamais")
    return sortie


def _vies(lignes):
    """Les vies d'une partie (#110) : les lignes jusqu'à chaque renaissance, puis la vie en cours."""
    vies, courante = [], []
    for ligne in lignes:
        courante.append(ligne)
        if ligne["type"] == "renaissance":
            vies.append((courante, True))
            courante = []
    if courante:
        vies.append((courante, False))
    return vies


def _resumer_les_vies(lignes):
    """#110 : par vie, de quoi lire la fatigue — achats (du joueur, des techniques), touchers,
    navigations (tiroirs ouverts), temps avant le premier achat, succès et leur espacement."""
    sortie = []
    for numero, (vie, close) in enumerate(_vies(lignes), start=1):
        if not vie:
            continue
        debut = vie[0].get("jeu", 0)
        fin = next((l for l in vie if l["type"] == "renaissance"), None)
        duree = fin.get("dureeSecondes", 0) if fin else vie[-1].get("jeu", 0) - debut
        achats = [l for l in vie if l["type"] == "achat"]
        minutes = [l for l in vie if l["type"] == "minute"]
        tiroirs = Counter()
        for m in minutes:
            tiroirs.update(m.get("tiroirs") or {})
        succes = sorted(l.get("jeu", 0) for l in vie if l["type"] == "succes")
        morceaux = [f"{_heures(duree)} de jeu",
                    f"achats {len(achats)} (techniques {sum(m.get('achatsAuto', 0) for m in minutes)})",
                    f"touchers {sum(m.get('touchers', 0) for m in minutes)}",
                    f"navigations {sum(tiroirs.values())}"
                    + (" (" + ", ".join(f"{t} {n}" for t, n in tiroirs.most_common(3)) + ")" if tiroirs else "")]
        if achats:
            morceaux.append(f"premier achat après {_nombre((achats[0].get('jeu', 0) - debut) / 60)} min")
        morceaux.append(_pluriel(len(succes), "succès").replace("succèss", "succès"))
        if len(succes) >= 2:
            ecarts = [b - a for a, b in zip(succes, succes[1:])]
            morceaux.append(f"écart médian entre succès {_nombre(statistics.median(ecarts) / 60)} min")
        sortie.append(f"    vie {numero}{'' if close else ' (en cours)'} : " + " ; ".join(morceaux))
    return (["  Vies :"] + sortie) if sortie else []


def resumer(paquet):
    """Le résumé d'un relevé, en texte."""
    sortie = [f"Relevé du {_date(paquet.get('envoyeLe'))} — {paquet.get('plateforme', '?')}, écran {paquet.get('ecran', '?')}"]
    for numero, lignes in enumerate(decouper(paquet), start=1):
        sortie.append(f"Partie {numero}")
        sortie.extend(_resumer_une_partie(lignes))
        sortie.extend(_resumer_les_vies(lignes))
    perf = paquet.get("performances")
    if perf:
        # #52 : la mesure faite à la demande sur l'appareil.
        ctx = perf.get("contexte") or {}
        sortie.append("Performances mesurées"
                      f" ({ctx.get('appareil', '?')}, {ctx.get('ecran', '?')}, économie d'énergie : {ctx.get('energie', '?')})")
        sortie.append(f"  {perf.get('images', 0)} images en {_heures(perf.get('secondes', 0))},"
                      f" {_nombre(perf.get('imagesParSeconde', 0))} i/s ;"
                      f" médiane {perf.get('medianeMs', 0)} ms, 95 % {perf.get('centile95Ms', 0)} ms,"
                      f" 99 % {perf.get('centile99Ms', 0)} ms, pire {perf.get('pireMs', 0)} ms ;"
                      f" saccades {perf.get('saccades', 0)}")
        if perf.get("memoireMaxOctets"):
            mo = lambda o: _nombre(o / 1048576)
            sortie.append(f"  mémoire {mo(perf.get('memoireDebutOctets', 0))} → {mo(perf.get('memoireFinOctets', 0))} Mo"
                          f" (max {mo(perf['memoireMaxOctets'])})")
    anciennes = paquet.get("telemetrieAncienne") or []
    if anciennes:
        sortie.append("Ancienne télémétrie (une ligne par renaissance) :")
        for ligne in anciennes:
            sortie.append(f"  renaissance {ligne.get('renaissances')} : vie de {_heures(ligne.get('dureeSecondes', 0))},"
                          f" {ligne.get('paliersOuverts')} creux")
    return "\n".join(sortie) + "\n"


def minutes_en_csv(paquet):
    """Les lignes `minute`, en CSV pour un tableur."""
    tampon = io.StringIO()
    ecrivain = csv.writer(tampon, lineterminator="\n")
    ecrivain.writerow(CHAMPS_DE_MINUTE)
    for ligne in _lignes(paquet):
        if ligne["type"] == "minute":
            ecrivain.writerow([ligne.get(champ, "") for champ in CHAMPS_DE_MINUTE])
    return tampon.getvalue()


def le_plus_recent():
    if not os.path.isdir(DOSSIER_DES_RELEVES):
        return None
    fichiers = [os.path.join(DOSSIER_DES_RELEVES, f) for f in os.listdir(DOSSIER_DES_RELEVES) if f.endswith(".json")]
    return max(fichiers, key=os.path.getmtime) if fichiers else None


def main():
    arguments = argparse.ArgumentParser(description="Résumer un relevé IdlePond.")
    arguments.add_argument("fichier", nargs="?", help="le relevé ; par défaut le plus récent de Logs/releves/")
    arguments.add_argument("--csv", action="store_true", help="écrire aussi les minutes en CSV à côté du relevé")
    args = arguments.parse_args()
    chemin = args.fichier or le_plus_recent()
    if not chemin:
        sys.exit("Aucun relevé dans Logs/releves/.")
    with open(chemin, encoding="utf-8") as f:
        paquet = json.load(f)
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    print(resumer(paquet))
    if args.csv:
        sortie = os.path.splitext(chemin)[0] + "-minutes.csv"
        with open(sortie, "w", encoding="utf-8", newline="") as f:
            f.write(minutes_en_csv(paquet))
        print(f"Minutes : {sortie}")


if __name__ == "__main__":
    main()
