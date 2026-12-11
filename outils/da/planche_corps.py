"""Prototypes de la phase A du corps de l'alevin (#63 ; décision Q12 du 2026-12-09).

Quatre associations validées comme base de travail, chacune sur sa ligne :
  1. Prendre plus fort → l'onde et l'éclat au toucher, aux rangs 1, 4, 7, 10 ;
  2. Apprendre à porter → une teinte discrète du ventre, plus chaude à chaque tiers du rang max ;
  3. Garde des reliques → une pendeloque par relique RÉELLEMENT tenue (quatre au plus) ;
  4. Grandir → des détails entre les tailles, dans la longue plage des niveaux 16 à 255.

Ce sont des PROTOTYPES : les seuils de la planche ne sont pas des seuils économiques, rien n'est
écrit dans Assets. Les calques partent des sprites réels du héros (`Art/Heros/corps-s*-i0.png`).
Usage : python3 -I outils/da/planche_corps.py [sortie.png]
        python3 -I outils/da/planche_corps.py --ecrire   # les calques validés, dans Art/Heros/ameliorations

Validés par l'auteur le 2026-12-10 : la teinte du ventre, les pendeloques, les paliers de
croissance (pour le moment). `--ecrire` produit leurs calques, ramenés à la palette du héros
(`RegistreDArt.HEROS_DESSINE`, + `TONS_DU_VENTRE`), tous posés en avant de la queue : ils ne
bougent pas pendant la nage (seul le quart arrière du corps bat).
"""
import math
import random
import sys
from pathlib import Path
from PIL import Image, ImageDraw

RACINE = Path(__file__).resolve().parents[2]
ART = RACINE / "Assets/IdlePond/Art/Heros"
SORTIE = RACINE / "docs/da/travail/2026-12-10-corps/planche-phase-a.png"
ECHELLE = 4
FOND = (30, 106, 98, 255)        # l'eau de la Noue, une bande moyenne
CONTOUR = (74, 30, 12, 255)      # heros.CONTOUR
# Les teintes des lieux, pour les pendeloques (la relique garde la couleur de son lieu).
LIEUX = {"noue": (124, 216, 150), "gour": (110, 190, 240), "aven": (192, 128, 255), "fosse": (200, 236, 250)}
ONDE = (190, 250, 235)
ECLAT = (255, 246, 200)
VENTRE_CHAUD = (240, 130, 100)
OR = (255, 214, 90)


# La palette du héros (RegistreDArt.HEROS_DESSINE) et les tons chauds du ventre (RegistreDArt.TONS_DU_VENTRE).
HEROS = [0x4A1E0C, 0x722813, 0xB2340C, 0xD23906, 0xDD4D06, 0xE4660B, 0xBE6A2F, 0xF06808, 0xF37C0C, 0xE78D2D,
         0xFA951A, 0xFBAB2D, 0xE9A557, 0xFCC045, 0xF5C57A, 0xFCD981, 0xFCE4AE, 0x2A1408, 0xFFFBEA]
TONS_DU_VENTRE = [0xF8D0B0, 0xF6BC9C, 0xF2A888, 0xEE9476, 0xE88066, 0xDC6C58]
FIL = 0xB46D38          # le contour doux (déjà dans la palette du héros)
BRELOQUE = 0xFFFBEA        # blanche : le jeu la teinte de la couleur du lieu de la relique
OR_DE_LA_LIGNE = 0xFFE070


def rgb(h): return ((h >> 16) & 255, (h >> 8) & 255, h & 255, 255)


def proche(c, palette):
    return rgb(min(palette, key=lambda h: sum((c[i] - rgb(h)[i]) ** 2 for i in range(3))))


def corps(stade):
    return Image.open(ART / f"corps-s{stade}-i0.png").convert("RGBA")


def colonnes(im):
    """Pour chaque colonne, le haut et le bas du corps (hors contour)."""
    px = im.load()
    out = {}
    for x in range(im.width):
        ys = [y for y in range(im.height) if px[x, y][3] and px[x, y] != CONTOUR]
        if ys: out[x] = (min(ys), max(ys))
    return out


def tronc(im):
    """Le tronc : les colonnes entre 40 % et 85 % de la largeur (ni queue ni museau), et dans
    chacune la bande centrale — sans les nageoires qui pendent dessous."""
    cols = colonnes(im)
    g, d = min(cols), max(cols)
    zone = {}
    for x, (h, b) in cols.items():
        u = (x - g) / (d - g)
        if 0.4 <= u <= 0.85:
            zone[x] = (h, b)
    # Le ventre réel : on écarte les colonnes de nageoires (beaucoup plus hautes que leurs voisines).
    hauteur = sorted(b - h for h, b in zone.values())[len(zone) // 2]
    return {x: (h, min(b, h + hauteur)) for x, (h, b) in zone.items()}


def melanger(c, cible, t):
    return tuple(round(c[i] + (cible[i] - c[i]) * t) for i in range(3)) + (c[3],)


def ventre(im, rang):
    """Apprendre à porter : le tiers bas du tronc se réchauffe — 0, puis à 4, 7 et 10 (tiers du
    rang maximal). Une COULEUR, jamais la silhouette : la taille reste celle de la croissance."""
    im = im.copy()
    if rang <= 0: return im
    t = 0.18 * (1 + (rang >= 4) + (rang >= 7) + (rang >= 10)) - 0.06
    px = im.load()
    for x, (h, b) in tronc(im).items():
        for y in range(h + (b - h) * 2 // 3, b + 1):
            if px[x, y][3] and px[x, y] != CONTOUR:
                px[x, y] = proche(melanger(px[x, y], VENTRE_CHAUD, t), HEROS + TONS_DU_VENTRE)
    return im


def pendeloques(im, stade, tenues, emplacements):
    """La garde des reliques : un emplacement par rang (quatre au plus), sous la gorge ; une
    pendeloque seulement si une relique y est réellement tenue — sinon le fil seul, à peine vu."""
    m = 4
    toile = Image.new("RGBA", (im.width, im.height + m), (0, 0, 0, 0))
    toile.alpha_composite(im, (0, 0))
    px = toile.load()
    t = tronc(im)
    xs = sorted(t)
    pas = max(2, len(xs) // 6)
    fil = rgb(FIL)
    for i in range(emplacements):
        x = xs[-2 - i * pas]
        bas = t[x][1] + 1
        while bas < im.height and px[x, bas][3]: bas += 1
        longueur = 1 + (stade >= 2) + (i % 2)
        for k in range(longueur): px[x, bas + k] = fil
        if i < len(tenues):
            c = LIEUX[tenues[i]] + (255,) if tenues[i] in LIEUX else rgb(BRELOQUE)
            y = bas + longueur
            if stade >= 2:
                for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)): px[x + dx, y + dy] = c
                if tenues[i] in LIEUX: px[x, y] = (255, 255, 255, 255)
            else:
                px[x, y] = c
    return toile


def croissance(im, niveau):
    """Grandir, dans la plage 16–255 (stade 2) : des écailles qui gagnent le flanc, puis une ligne
    d'or, puis un liseré clair aux nageoires. Mêmes gabarit et silhouette."""
    im = im.copy()
    if niveau < 48: return im
    px = im.load()
    t = tronc(im)
    xs = sorted(t)
    portee = 0.5 if niveau < 96 else 1.0
    debut = xs[-1] - int((xs[-1] - xs[0]) * portee)
    # Les écailles : de petits arcs plus sombres, en quinconce, sur le flanc.
    for x in xs:
        if x < debut: continue
        h, b = t[x]
        for y in range(h + 2, b - 1):
            dans = (x + (y // 3) * 2) % 4
            if (y % 3 == 0 and dans in (0, 1)) or (y % 3 == 1 and dans == 2):
                px[x, y] = proche(melanger(px[x, y], (140, 40, 0, 255), 0.45), HEROS)
    milieu = round(sum(h + (b - h) * 0.4 for h, b in t.values()) / len(t))
    if niveau >= 160:
        # La ligne d'or : droite, au tiers haut du tronc, de la nuque vers la queue.
        fin = xs[-1] - 2
        # Jamais derrière le tronc : la queue bat, le calque ne bouge pas.
        depart = xs[0] if niveau >= 220 else xs[len(xs) // 2]
        for x in range(depart, fin):
            if px[x, milieu][3] and px[x, milieu] != CONTOUR: px[x, milieu] = rgb(OR_DE_LA_LIGNE)
    if niveau >= 220:
        # Un liseré clair au bord des nageoires seulement (pas la tête, pas l'œil).
        h0 = min(h for h, _ in t.values()); b0 = max(b for _, b in t.values())
        bord = []
        for x in range(im.width):
            for y in range(im.height):
                if px[x, y] != CONTOUR: continue
                nageoire = x >= xs[0] and (y < h0 - 1 or y > b0 + 1)
                if not nageoire: continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < im.width and 0 <= yy < im.height and px[xx, yy][3] and px[xx, yy] != CONTOUR:
                        bord.append((xx, yy))
        for (x, y) in bord: px[x, y] = proche(melanger(px[x, y], (255, 250, 230, 255), 0.6), HEROS)
    return im


def onde(rang, taille=44):
    """Prendre plus fort : l'onde du toucher s'élargit et l'éclat gagne des étincelles aux rangs
    1, 4, 7, 10. Un retour d'interaction, pas un calque permanent sur le corps."""
    toile = Image.new("RGBA", (taille, taille), (0, 0, 0, 0))
    d = ImageDraw.Draw(toile)
    c = taille // 2
    palier = (rang >= 1) + (rang >= 4) + (rang >= 7) + (rang >= 10)
    r = 6 + 3 * palier
    d.ellipse([c - r, c - r, c + r, c + r], outline=ONDE + (255,))
    if palier >= 2: d.ellipse([c - r + 3, c - r + 3, c + r - 3, c + r - 3], outline=ONDE + (120,))
    d.ellipse([c - 1, c - 1, c + 1, c + 1], fill=ECLAT + (255,))
    rnd = random.Random(7)
    for i in range(2 * palier):
        a = 2 * math.pi * i / max(1, 2 * palier) + rnd.uniform(-0.2, 0.2)
        rr = r + 2 + (i % 2) * 2
        x, y = round(c + rr * math.cos(a)), round(c + rr * math.sin(a))
        d.point((x, y), fill=ECLAT + (255,))
        if palier >= 3: d.point((x + 1, y), fill=ECLAT + (160,))
    return toile


def planche(lignes, sortie):
    largeur = max(c.width for _, cs in lignes for c, _ in cs) * ECHELLE
    hauteur = max(c.height for _, cs in lignes for c, _ in cs) * ECHELLE
    gauche = 190
    colonnes_max = max(len(cs) for _, cs in lignes)
    out = Image.new("RGBA", (gauche + colonnes_max * (largeur + 16), 10 + len(lignes) * (hauteur + 34)), FOND)
    d = ImageDraw.Draw(out)
    for j, (titre, cases) in enumerate(lignes):
        y = 10 + j * (hauteur + 34)
        d.text((10, y + hauteur // 2), titre, fill=(240, 240, 240, 255))
        for i, (case, legende) in enumerate(cases):
            g = case.resize((case.width * ECHELLE, case.height * ECHELLE), Image.NEAREST)
            x = gauche + i * (largeur + 16)
            out.alpha_composite(g, (x + (largeur - g.width) // 2, y + (hauteur - g.height) // 2))
            d.text((x + 4, y + hauteur + 6), legende, fill=(230, 240, 235, 255))
    out.save(sortie)
    print(sortie)


def main():
    sortie = Path(sys.argv[1]) if len(sys.argv) > 1 else SORTIE
    sortie.parent.mkdir(parents=True, exist_ok=True)
    s2 = corps(2)
    lignes = [
        ("1. Prendre plus fort\n(onde du toucher)", [(onde(r), f"rang {r}") for r in (0, 1, 4, 7, 10)]),
        ("2. Apprendre a porter\n(ventre, stade 2)", [(ventre(s2, r), f"rang {r}") for r in (0, 4, 7, 10)]),
        ("2b. ventre, rang 10\naux quatre tailles", [(ventre(corps(s), 10), f"stade {s}") for s in range(4)]),
        ("3. Garde des reliques\n(stade 2)", [
            (pendeloques(s2, 2, [], 0), "rang 0"),
            (pendeloques(s2, 2, [], 2), "rang 2, rien tenu"),
            (pendeloques(s2, 2, ["noue", "gour"], 2), "rang 2, 2 tenues"),
            (pendeloques(s2, 2, ["noue", "gour", "aven"], 4), "rang 4, 3 tenues"),
            (pendeloques(s2, 2, ["noue", "gour", "aven", "fosse"], 4), "rang 4, 4 tenues")]),
        ("3b. 4 tenues\naux quatre tailles", [(pendeloques(corps(s), s, ["noue", "gour", "aven", "fosse"], 4), f"stade {s}") for s in range(4)]),
        ("4. Grandir 16-255\n(stade 2)", [(croissance(s2, n), f"niveau {n}") for n in (16, 48, 96, 160, 220)]),
    ]
    planche(lignes, sortie)


# Les paliers des calques, repris par Scene/CorpsDeLAlevin.cs.
RANGS_DU_VENTRE = [1, 4, 7, 10]            # rang de l'amélioration de séjour → palier 1..4
NIVEAUX_DE_CROISSANCE = [48, 96, 160, 220]  # niveau du héros, au stade 2 → palier 1..4
EMPLACEMENTS = 4


def calque(apres, avant):
    """Ce qui change d'une image à l'autre : le reste transparent."""
    out = Image.new("RGBA", apres.size, (0, 0, 0, 0))
    a, b, o = apres.load(), avant.load(), out.load()
    for x in range(apres.width):
        for y in range(apres.height):
            if a[x, y] != (b[x, y] if x < avant.width and y < avant.height else (0, 0, 0, 0)): o[x, y] = a[x, y]
    return out


def ecrire():
    dossier = ART / "ameliorations"
    dossier.mkdir(exist_ok=True)
    noms = []
    def sauver(im, nom):
        im.save(dossier / nom); noms.append(nom)
    for s in range(4):
        c = corps(s)
        for p, r in enumerate(RANGS_DU_VENTRE, 1):
            sauver(calque(ventre(c, r), c), f"ventre-s{s}-p{p}.png")
        vide = pendeloques(c, s, [], 0)
        for e in range(EMPLACEMENTS):
            # L'emplacement e seul : son fil, puis sa breloque (blanche, teintée par le jeu).
            fil = calque(pendeloques(c, s, [], e + 1), pendeloques(c, s, [], e)) if e else calque(pendeloques(c, s, [], 1), vide)
            sauver(fil, f"fil-s{s}-e{e}.png")
            avec = pendeloques(c, s, ["?"] * (e + 1), e + 1)
            sans = pendeloques(c, s, ["?"] * e, e + 1)
            sauver(calque(avec, sans), f"breloque-s{s}-e{e}.png")
    c = corps(2)
    for p, n in enumerate(NIVEAUX_DE_CROISSANCE, 1):
        sauver(calque(croissance(c, n), c), f"croissance-s2-p{p}.png")
    print(len(noms), "calques dans", dossier)


if __name__ == "__main__":
    ecrire() if "--ecrire" in sys.argv else main()
