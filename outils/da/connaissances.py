"""Prototype des Connaissances qui poussent (choix E, #164) : un organisme ramifié, une pousse par nœud.

    python -I outils/da/connaissances.py   # écrit docs/da/travail/2026-12-14-connaissances/

Décision de l'auteur (revue des systèmes de progression, §3 ; consolidation, choix E) : apprendre
une connaissance fait grandir un organisme ramifié — six ramifications, une croissance par nœud
(nouvelle pousse, épaisseur, lueur) — dont l'état se déduit des connaissances acquises ; un aperçu,
puis une courte animation, avec une variante en mouvement réduit. Le libellé reste « Connaissances »,
rien ne s'achète, et le mot de l'ancien arbre payant n'est pas repris.

Rien n'est inventé côté règles : les branches, les rangs et la nature des nœuds (chiffre ou verbe)
sont lus dans le registre réel (`NoeudsTechnique.cs`), et les états montrés sont ceux des parties
de recette (`Logs/recette/parties-de-recette.json`, codes de sauvegarde décodés), s'il y en a.
La branche Construction est inactive : elle n'est pas comptée, elle reste un bourgeon fermé.

Rien n'est écrit dans Assets : c'est une planche à valider par l'auteur (méthode hybride, Q32).
"""
import base64
import json
import math
import os
import re
from PIL import Image

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
REGISTRE = os.path.join(RACINE, "Assets", "IdlePond", "Noyau", "Donnees", "NoeudsTechnique.cs")
PARTIES = os.path.join(RACINE, "Logs", "recette", "parties-de-recette.json")
SORTIE = os.path.join(RACINE, "docs", "da", "travail", "2026-12-14-connaissances")

EAU = (18, 40, 52, 255)
EAU_CLAIRE = (26, 56, 70, 255)
PIERRE = (52, 62, 66, 255)            # la pierre où l'organisme est ancré
CORPS = (222, 184, 150, 255)          # la chair de l'organisme : un sable rosé, pâle
OMBRE = (164, 120, 96, 255)           # son côté à l'ombre, quand il s'épaissit
LUMIERE = (255, 251, 234, 255)        # le crème de l'éveil (heros.py) : ce qui vient d'être appris
HALO = (236, 208, 170, 255)           # le halo d'une lueur : la chair, réchauffée
APERCU = (70, 96, 104, 255)           # la prochaine pousse, à peine dessinée
LARGEUR, HAUTEUR = 96, 80
ECHELLE = 4
PIED = (48, 76)                       # le bas du pied
COU = (48, 70)                        # là où les six ramifications se séparent
LONGUEUR = 9                          # un nœud = une pousse de 9 pixels

# De gauche à droite ; Construction au bord, puisqu'elle dort. Angle depuis la verticale, en degrés,
# et la teinte de l'extrémité (le « polype ») de chaque ramification.
BRANCHES = [
    ("Creusement", -76, (206, 146, 84, 255)),
    ("Amelioration", -46, (156, 204, 112, 255)),
    ("Recrutement", -15, (112, 204, 192, 255)),
    ("Renaissance", 15, (244, 222, 160, 255)),
    ("Entretien", 46, (138, 166, 232, 255)),
    ("Construction", 76, (92, 104, 108, 255)),
]
INACTIVES = {"Construction"}


# ── Le registre ──────────────────────────────────────────────────────────────────

def lire_registre():
    """{id: (branche, rang, verbe?)} lu dans NoeudsTechnique.cs."""
    texte = open(REGISTRE, encoding="utf-8").read()
    noeuds = {}
    for m in re.finditer(r'Noeud\("([a-z-]+)",\s*BrancheTechnique\.(\w+),\s*(\d+),\s*(\w+)\(', texte):
        noeuds[m.group(1)] = (m.group(2), int(m.group(3)), m.group(4) == "Verbe")
    if len(noeuds) != 30:
        raise SystemExit(f"registre : {len(noeuds)} nœuds lus au lieu de 30")
    return noeuds


def lire_parties():
    """[(id du moment, [nœuds])] des parties de recette ; vide si elles n'ont pas été générées."""
    if not os.path.exists(PARTIES):
        return []
    moments = []
    for m in json.load(open(PARTIES, encoding="utf-8")):
        save = json.loads(base64.b64decode(m["code"].split(":", 1)[1]))
        moments.append((m["id"], save["contenu"]["permanent"].get("noeudsTechnique", [])))
    return moments


# ── La géométrie : chaque ramification est une suite de cinq pousses ────────────

def pousses(angle):
    """Les cinq pousses d'une ramification : [(départ, arrivée, brindille ou None)]. Elles se
    redressent vers la lumière à mesure qu'elles montent ; aux rangs 3 et 5, une brindille part
    vers l'extérieur : c'est ce qui la fait ramifiée, pas seulement longue."""
    x, y = COU
    a = angle
    sortie = []
    for rang in range(1, 6):
        r = math.radians(a)
        fin = (x + math.sin(r) * LONGUEUR, y - math.cos(r) * LONGUEUR)
        brindille = None
        if rang in (3, 5):
            cote = 1 if angle > 0 else -1
            rb = math.radians(a + cote * 38)
            brindille = (fin, (fin[0] + math.sin(rb) * 4, fin[1] - math.cos(rb) * 4))
        sortie.append(((x, y), fin, brindille))
        x, y = fin
        a *= 0.82
    return sortie


def point(im, x, y, couleur):
    x, y = round(x), round(y)
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), couleur)


def trait(im, a, b, epaisseur, part=1.0, couleur=CORPS, ombre=OMBRE, onde=0.0):
    """Un trait de a vers b, dessiné jusqu'à `part`, épais de 1 à 3 pixels : le pixel de droite
    à l'ombre dès qu'il y en a deux. `onde` le courbe un peu de côté : rien de vivant n'est droit."""
    n = max(1, round(math.dist(a, b) * 2))
    longueur = max(1e-6, math.dist(a, b))
    nx, ny = -(b[1] - a[1]) / longueur, (b[0] - a[0]) / longueur
    for i in range(round(n * part) + 1):
        t = i / n
        o = math.sin(t * math.pi) * onde
        x, y = a[0] + (b[0] - a[0]) * t + nx * o, a[1] + (b[1] - a[1]) * t + ny * o
        for dx in range(epaisseur):
            point(im, x + dx - (epaisseur - 1) // 2, y, ombre if epaisseur > 1 and dx == epaisseur - 1 else couleur)


def bouton(im, x, y, teinte):
    """L'extrémité vivante d'une ramification : un petit bouton de sa teinte, trois pixels."""
    for dx, dy in ((0, 0), (1, 0), (0, -1)):
        point(im, x + dx, y + dy, teinte)


def pointille(im, a, b):
    n = max(1, round(math.dist(a, b)))
    for i in range(1, n + 1, 2):
        t = i / n
        point(im, a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, APERCU)


def lueur(im, x, y, coeur):
    """Un nœud qui sait faire quelque chose (un verbe) garde une petite lueur."""
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        point(im, x + dx, y + dy, HALO)
    point(im, x, y, coeur)


# ── Un état : ce qui est appris, et l'éventuelle pousse en train de naître ───────

def dessiner(registre, appris, naissance=None, part=1.0, eclat=0, apercu=False):
    """`appris` : les nœuds acquis. `naissance` : un nœud qui pousse (dessiné jusqu'à `part`),
    `eclat` : 0 rien, 1 extrémité claire, 2 éclat en croix. `apercu` : la prochaine pousse de chaque
    ramification active, en pointillé."""
    im = Image.new("RGBA", (LARGEUR, HAUTEUR), EAU)
    for x in range(LARGEUR):
        point(im, x, 10 + (x // 9) % 2, EAU_CLAIRE)
    # La pierre.
    for x in range(30, 67):
        for y in range(77, 80):
            if abs(x - 48) < 18 - (y - 77) * -2 or y > 77:
                point(im, x, y, PIERRE)

    rangs = {b: 0 for b, _, _ in BRANCHES}
    verbes = {}
    for nid in appris:
        b, rang, verbe = registre[nid]
        rangs[b] = max(rangs[b], rang)
        verbes[(b, rang)] = verbe
    total = sum(n for b, n in rangs.items() if b not in INACTIVES)

    # Le pied s'épaissit avec tout ce qui a été appris : 1 pixel au début, 4 au bout.
    trait(im, PIED, COU, min(4, 1 + total // 6))

    for b, angle, teinte in BRANCHES:
        segments = pousses(angle)
        if b in INACTIVES:
            # Un bourgeon fermé : deux pixels, sans teinte. Rien ne le fait pousser aujourd'hui.
            (a, fin, _) = segments[0]
            trait(im, a, (a[0] + (fin[0] - a[0]) * 0.3, a[1] + (fin[1] - a[1]) * 0.3), 1, couleur=teinte, ombre=teinte)
            continue
        n = rangs[b]
        pousse = registre[naissance][1] if naissance and registre[naissance][0] == b else 0
        for rang, (a, fin, brindille) in enumerate(segments, start=1):
            if rang <= n:
                # Une pousse est d'autant plus épaisse que d'autres ont poussé après elle.
                epaisseur = min(3, 1 + (n - rang) // 2)
                trait(im, a, fin, epaisseur, onde=0.9 if rang % 2 else -0.9)
                if brindille:
                    trait(im, *brindille, 1)
            elif rang == pousse:
                trait(im, a, fin, 1, part, onde=0.9 if rang % 2 else -0.9)
                if brindille and part >= 1:
                    trait(im, *brindille, 1)
            elif apercu and rang == n + 1 and not pousse:
                pointille(im, a, fin)
        # Les extrémités et les lueurs.
        for rang, (a, fin, brindille) in enumerate(segments, start=1):
            if rang <= n and verbes.get((b, rang)):
                lueur(im, fin[0], fin[1], LUMIERE)
        if n and pousse != n + 1:
            bouton(im, *segments[n - 1][1], teinte)
        if pousse:
            a, fin, _ = segments[pousse - 1]
            bout = (a[0] + (fin[0] - a[0]) * part, a[1] + (fin[1] - a[1]) * part)
            point(im, *bout, LUMIERE if eclat else teinte)
            if eclat == 2:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    point(im, bout[0] + dx, bout[1] + dy, teinte)
    return im


# ── Les séquences ────────────────────────────────────────────────────────────────

def pousse_d_un_noeud(registre, avant, nid):
    """La courte animation : l'extrémité s'éclaire, la pousse sort, un éclat, puis elle se pose."""
    images = []
    images.append((f"avant", dessiner(registre, avant), 400))
    for i, part in enumerate((0.0, 0.2, 0.4, 0.6, 0.8, 1.0)):
        images.append((f"pousse-{i}", dessiner(registre, avant, nid, part, eclat=1), 70 if i < 5 else 90))
    images.append(("eclat-0", dessiner(registre, avant, nid, 1.0, eclat=2), 120))
    images.append(("eclat-1", dessiner(registre, avant, nid, 1.0, eclat=1), 160))
    apres = sorted(set(avant) | {nid})
    images.append(("apres", dessiner(registre, apres), 900))
    return images


def pousse_reduite(registre, avant, nid):
    """Mouvement réduit : l'avant, l'après avec l'extrémité claire, puis l'après posé."""
    apres = sorted(set(avant) | {nid})
    return [("avant", dessiner(registre, avant), 700),
            ("appris", dessiner(registre, avant, nid, 1.0, eclat=1), 1200),
            ("apres", dessiner(registre, apres), 900)]


def croissance(registre, moments):
    """Toute une partie de recette en accéléré : chaque nœud appris pousse, à la suite."""
    images, connus = [], []
    for nom, noeuds in moments:
        for nid in noeuds:
            if nid in connus:
                continue
            for i, part in enumerate((0.34, 0.67, 1.0)):
                images.append((f"{nid}-{i}", dessiner(registre, connus, nid, part, eclat=1), 60))
            connus.append(nid)
        images.append((nom, dessiner(registre, connus), 700))
    return images


# ── Sorties ──────────────────────────────────────────────────────────────────────

def agrandir(im, e=ECHELLE):
    return im.resize((im.width * e, im.height * e), Image.NEAREST)


def ecrire_gif(images, nom):
    trames = [agrandir(im).convert("RGB").convert("P", palette=Image.ADAPTIVE, colors=64) for _, im, _ in images]
    trames[0].save(os.path.join(SORTIE, nom), save_all=True, append_images=trames[1:],
                   duration=[d for _, _, d in images], loop=0, disposal=2)


def ecrire_planche(images, nom, colonnes=5, e=3):
    lignes = math.ceil(len(images) / colonnes)
    planche = Image.new("RGBA", (colonnes * (LARGEUR * e + 6) + 6, lignes * (HAUTEUR * e + 6) + 6), (10, 24, 32, 255))
    for i, (_, im, _) in enumerate(images):
        planche.alpha_composite(agrandir(im, e), (6 + (i % colonnes) * (LARGEUR * e + 6), 6 + (i // colonnes) * (HAUTEUR * e + 6)))
    planche.save(os.path.join(SORTIE, nom))


def main():
    os.makedirs(SORTIE, exist_ok=True)
    registre = lire_registre()
    moments = lire_parties()
    if not moments:
        raise SystemExit("parties de recette absentes : lancer d'abord IdlePond.Tests.PartiesDeRecetteTests")

    # 1. Les états des parties de recette, du tout début au fond (plus un état « tout appris »).
    tout = [n for n, (b, _, _) in registre.items() if b not in INACTIVES]
    etats = [("rien", dessiner(registre, []), 0)]
    vus = set()
    for nom, noeuds in moments:
        if tuple(noeuds) in vus:
            continue
        vus.add(tuple(noeuds))
        etats.append((nom, dessiner(registre, noeuds), 0))
    etats.append(("tout", dessiner(registre, tout), 0))
    ecrire_planche(etats, "etats.png")
    for nom, im, _ in etats:
        agrandir(im).save(os.path.join(SORTIE, f"etat-{nom}.png"))
    print("états :", ", ".join(f"{nom}" for nom, _, _ in etats))

    # 2. L'aperçu : la prochaine pousse de chaque ramification, en pointillé.
    avant_galeries = next(n for nom, n in moments if nom == "expedition-en-route")
    agrandir(dessiner(registre, avant_galeries, apercu=True)).save(os.path.join(SORTIE, "apercu.png"))

    # 3. La courte animation, sur deux nœuds : un chiffre (Drainage) et un verbe (Galeries connues).
    for nid, avant in (("creusement-drainage", ["creusement-etaiement"]),
                       ("creusement-galeries", avant_galeries)):
        court = nid.split("-", 1)[1]
        seq = pousse_d_un_noeud(registre, avant, nid)
        ecrire_gif(seq, f"pousse-{court}.gif")
        ecrire_planche(seq, f"planche-pousse-{court}.png")
        ecrire_gif(pousse_reduite(registre, avant, nid), f"pousse-{court}-mouvement-reduit.gif")
        print(f"pousse-{court} : {len(seq)} images, {sum(d for _, _, d in seq)} ms")

    # 4. Une partie de recette entière, en accéléré.
    seq = croissance(registre, moments)
    ecrire_gif(seq, "croissance.gif")
    print(f"croissance : {len(seq)} images, {sum(d for _, _, d in seq)} ms")


if __name__ == "__main__":
    main()
