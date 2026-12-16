"""Prototype des éveils I (runes) et II (voile) du héros — ticket #134, à valider par l'auteur.

Ne touche à aucun asset d'`Assets/` : lit les sprites validés (corps, marques, calques d'éveil
actuels) et dessine des VARIANTES en mémoire. Chaque variante est montrée :
  - à la taille réelle du pixel art (cadrage normal de la mare), sur un fond d'eau ;
  - agrandie au plus proche voisin (x3) ;
  - dans le portrait de la fiche Héros (toile mise à l'échelle pour tenir dans 300 px de haut).
Sorties (dans docs/da/travail/2026-12-16-eveils/) : planche-eveil-1-runes.png,
planche-eveil-2-voile.png, voile-anime.gif.
Usage : python -I outils/da/eveils.py [dossier_de_sortie]
"""
import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw

RACINE = Path(__file__).resolve().parents[2]
ART = RACINE / "Assets/IdlePond/Art/Heros"
MARGES = [12, 15, 21, 27]  # Gabarits.MARGES_D_EVEIL
CONTOUR = (74, 30, 12)
TURQUOISE, TURQUOISE_CLAIR = (30, 168, 184, 255), (127, 230, 232, 255)
CREME_PALE, ECLAT = (255, 244, 208, 255), (255, 251, 234, 255)
TURQUOISE_PROFOND = (8, 62, 86, 255)
MARQUES = ["noue", "gour", "aven", "fosse", "faille"]
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
TEXTE = (220, 220, 230, 255)


def police(t=13):
    from PIL import ImageFont
    for n in ("arial.ttf", "DejaVuSans.ttf", "segoeui.ttf"):
        try: return ImageFont.truetype(n, t)
        except OSError: pass
    return ImageFont.load_default()



def ouvrir(nom):
    chemin = ART / nom
    return Image.open(chemin).convert("RGBA") if chemin.exists() else None


# ---------------------------------------------------------------- éveil I : les runes
GLYPHES = {
    3: [["1.1", "121", ".1."], [".1.", "121", ".1."], ["11.", "121", ".11"]],
    4: [["1.1", "121", ".1.", ".1."], [".1.", "1.1", ".2.", "1.1"], ["11.", "12.", ".21", ".11"]],
    5: [["1..1", "1221", ".11.", ".11.", "..1."], [".11.", "1..1", ".22.", "1..1", ".11."], ["111.", "..21", ".21.", "12..", ".111"]],
    6: [["11..11", "1.22.1", ".1221.", "..11..", ".1..1.", "11..11"], ["..11..", ".1221.", "1.22.1", ".1..1.", ".1..1.", "1....1"],
        ["111...", "..12..", ".122..", "..21..", "..1.1.", ".1..11"]],
}


def zone_du_flanc(corps, marques):
    """Pixels du corps où une rune peut se poser : ni contour, ni marque (ni son voisinage), ni œil."""
    px = corps.load()
    sombres = [(x, y) for y in range(corps.height) for x in range(corps.width)
               if px[x, y][3] and sum(px[x, y][:3]) < 90]
    ox = sum(p[0] for p in sombres) / len(sombres); oy = sum(p[1] for p in sombres) / len(sombres)
    pris = set()
    for m in marques:
        pm = m.load()
        for y in range(m.height):
            for x in range(m.width):
                if pm[x, y][3]:
                    pris.add((x, y))
    def libre(x, y):
        return (0 <= x < corps.width and 0 <= y < corps.height and px[x, y][3] == 255
                and px[x, y][:3] != CONTOUR and (x, y) not in pris and math.hypot(x - ox, y - oy) > 3.5)
    return libre, ox, oy


def runes(corps, s, marques, taille, nombre, couleurs, contour=None, lueur=None, bande=(0.30, 0.18)):
    """Dessine `nombre` glyphes de `taille` pixels en ligne sur le flanc.
    contour : couleur du liseré sombre (1 px) ; lueur : couleur d'un halo de 1 px (en croix)."""
    libre, ox, oy = zone_du_flanc(corps, marques)
    sortie = Image.new("RGBA", corps.size, (0, 0, 0, 0)); po = sortie.load()
    glyphes = GLYPHES[taille][:nombre]
    l = taille if taille != 3 else 3
    largeur = len(glyphes[0][0]); marge = 1 if (contour or lueur) else 0
    x0 = int(bande[0] * corps.width); x1 = int(ox - 3 - marge)
    pas = max(largeur + 2 * marge, (x1 - x0) // nombre)
    x = x0 + max(0, (x1 - x0 - pas * (nombre - 1) - largeur) // 2)
    y_flanc = round(oy + bande[1] * corps.height - len(glyphes[0]) / 2)
    pris = set()
    for g in glyphes:
        pts = None
        for dy in (0, -1, 1, -2, 2, -3, 3, -4, 4, -5, 5):
            for dx in (0, 1, -1, 2, -2, 3, -3, 4, -4, 5, -5):
                gp = {(x + dx + i, y_flanc + dy + j): c for j, ligne in enumerate(g) for i, c in enumerate(ligne) if c != "."}
                emprise = {(a + u, b + v) for (a, b) in gp for u in (-marge, 0, marge) for v in (-marge, 0, marge)}
                if all(libre(a, b) for a, b in emprise) and not (emprise & pris):
                    pts = gp; pris |= emprise; break
            if pts: break
        if pts is None:
            continue
        if contour:
            for (a, b) in pts:
                for u in (-1, 0, 1):
                    for v in (-1, 0, 1):
                        if (a + u, b + v) not in pts and libre(a + u, b + v): po[a + u, b + v] = contour
        if lueur:
            for (a, b) in pts:
                for u, v in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    if (a + u, b + v) not in pts and libre(a + u, b + v): po[a + u, b + v] = lueur
        for (a, b), c in pts.items():
            po[a, b] = couleurs[1] if c == "2" else couleurs[0]
        x += pas
    return sortie


def variante_runes(nom, corps, s, marques):
    n = [2, 2, 3, 3][s]
    if nom == "actuel":
        return ouvrir(f"eveil/runes-s{s}.png")
    if nom == "A":  # glyphes un cran plus grands, liseré turquoise profond : lisibles sur l'or
        return runes(corps, s, marques, [3, 4, 5, 6][s], n, (TURQUOISE_CLAIR, ECLAT), contour=TURQUOISE_PROFOND)
    if nom == "B":  # glyphes crème qui rayonnent : une lueur turquoise de 1 px autour
        return runes(corps, s, marques, [3, 4, 5, 6][s], n, (ECLAT, CREME_PALE), lueur=TURQUOISE)
    if nom == "C":  # une frise : davantage de glyphes plus petits, sur toute la longueur du flanc
        return runes(corps, s, marques, [3, 3, 4, 5][s], [3, 3, 4, 4][s], (TURQUOISE_CLAIR, ECLAT), contour=TURQUOISE_PROFOND, bande=(0.22, 0.16))
    raise ValueError(nom)


# ---------------------------------------------------------------- éveil II : le voile
def rubans(corps, s, image, epais=False):
    """Trois rubans (V1) : 2 px à la racine, couleur qui passe de la crème au turquoise,
    ondulation plus ample ; partent du bord de la nageoire caudale, vont au bord du cadre."""
    m = MARGES[s]; t = Image.new("RGBA", (corps.width + 2 * m, corps.height + 2 * m), (0, 0, 0, 0)); pt = t.load(); px = corps.load()
    arriere = max(3, corps.width // 4)
    rangees = [y for y in range(corps.height) if any(px[x, y][3] for x in range(arriere))] or [corps.height // 2]
    haut, bas = min(rangees), max(rangees); ecart = max(2, round((bas - haut) * 0.34)); milieu = (haut + bas) // 2
    def bord(y): return min((x for x in range(corps.width) if px[x, y][3]), default=arriere)
    for r, y0 in enumerate([milieu - ecart, milieu, milieu + ecart]):
        depart = m + bord(y0) + 1; longueur = depart - 1
        for i in range(longueur):
            x = depart - i; u = i / max(1, longueur)
            y = m + y0 + round(math.sin(i * 0.30 + r * 1.9 + image * math.pi) * (0.6 + (1.4 + s * 0.6) * u))
            couleur = CREME_PALE if u < 0.25 else (TURQUOISE_CLAIR if u < 0.6 else TURQUOISE)
            epaisseur = 2 if u < 0.55 else 1
            if u > 0.75 and (i + r) % 2: continue
            for k in range(epaisseur):
                yy = y + k
                if 0 <= x < t.width and 0 <= yy < t.height and not (m <= x < m + corps.width and m <= yy < m + corps.height and px[x - m, yy - m][3]):
                    pt[x, yy] = couleur if k == 0 else TURQUOISE_CLAIR if u < 0.55 and couleur == CREME_PALE else couleur
    return t


def nappe(corps, s, image):
    """Voile en nappe (V2) : une étoffe qui s'évase derrière la queue, tramée (Bayer) de plus en
    plus clairsemée vers le bout, bordée de deux fils crème et d'un fil turquoise au centre."""
    m = MARGES[s]; t = Image.new("RGBA", (corps.width + 2 * m, corps.height + 2 * m), (0, 0, 0, 0)); pt = t.load(); px = corps.load()
    arriere = max(3, corps.width // 4)
    rangees = [y for y in range(corps.height) if any(px[x, y][3] for x in range(arriere))] or [corps.height // 2]
    haut, bas = min(rangees), max(rangees); milieu = (haut + bas) / 2; demi0 = max(1.5, (bas - haut) / 2 * 0.8)
    def bord(y): return min((x for x in range(corps.width) if px[x, y][3]), default=arriere)
    depart = m + bord(int(milieu)) + 1; longueur = depart - 1
    def libre(x, y): return 0 <= x < t.width and 0 <= y < t.height and not (m <= x < m + corps.width and m <= y < m + corps.height and px[x - m, y - m][3])
    for i in range(longueur):
        x = depart - i; u = i / max(1, longueur)
        onde = math.sin(i * 0.28 + image * math.pi) * (0.5 + (1.5 + s * 0.8) * u)
        demi = demi0 * (0.9 + 0.5 * u) * (1 - 0.15 * math.sin(i * 0.5 + image * math.pi))
        centre = m + milieu + onde
        for dy in range(-int(demi) - 1, int(demi) + 2):
            y = int(round(centre + dy)); d = abs(dy) / max(1, demi)
            if d > 1 or not libre(x, y): continue
            densite = (1 - u) ** 1.2 * (1.05 - 0.5 * d)
            if BAYER[y % 4][x % 4] / 16 < densite * 0.85:
                pt[x, y] = TURQUOISE_CLAIR if d < 0.55 else TURQUOISE
        for sens in (-1, 1):  # fils crème sur les bords
            y = int(round(centre + sens * demi))
            if u < 0.85 and (i % 3 or u < 0.3) and libre(x, y): pt[x, y] = CREME_PALE
        y = int(round(centre))
        if u < 0.7 and libre(x, y): pt[x, y] = ECLAT
    return t


def variante_voile(nom, corps, s, image):
    if nom == "actuel":
        return ouvrir(f"eveil/voile-s{s}-i{image}.png")
    return rubans(corps, s, image) if nom == "V1" else nappe(corps, s, image)


# ---------------------------------------------------------------- composition
def heros(s, runes_nom=None, voile_nom=None, image=0, marques=True):
    corps = ouvrir(f"corps-s{s}-i0.png"); m = MARGES[s]
    toile = Image.new("RGBA", (corps.width + 2 * m, corps.height + 2 * m), (0, 0, 0, 0))
    mq = [ouvrir(f"marques/{n}-s{s}.png") for n in MARQUES] if marques else []
    if voile_nom: toile.alpha_composite(variante_voile(voile_nom, corps, s, image), (0, 0))
    toile.alpha_composite(corps, (m, m))
    for q in mq: toile.alpha_composite(q, (m, m))
    if runes_nom: toile.alpha_composite(variante_runes(runes_nom, corps, s, mq), (m, m))
    return toile


def fond_de_mare(l, h):
    f = Image.new("RGBA", (l, h)); d = ImageDraw.Draw(f)
    for y in range(h):
        k = y / max(1, h - 1)
        d.line([(0, y), (l, y)], fill=(int(30 - 14 * k), int(58 - 26 * k), int(88 - 34 * k), 255))
    return f


def tuile_mare(cases, echelle, l, h):
    """Les stades côte à côte sur un fond d'eau, à l'échelle donnée (plus proche voisin)."""
    f = fond_de_mare(l, h); x = 10 * echelle // 2
    for c in cases:
        g = c.resize((c.width * echelle, c.height * echelle), Image.NEAREST)
        f.alpha_composite(g, (x, (h - g.height) // 2)); x += g.width + 6 * echelle
    return f


def portrait(case, l=360, h=300):
    f = Image.new("RGBA", (l, h), (20, 26, 44, 255)); k = min((l - 32) / case.width, (h - 32) / case.height)
    g = case.resize((round(case.width * k), round(case.height * k)), Image.NEAREST)
    f.alpha_composite(g, ((l - g.width) // 2, (h - g.height) // 2)); return f


FONT = None


def planche(sortie, titre, lignes, stade_portrait):
    """lignes : [(libellé, fabrique(s) -> toile)]. Colonnes : réel (4 stades) | x3 (4 stades) | portrait."""
    global FONT; FONT = police()
    H = 330
    reel_l = sum(MARGES[s] * 2 + w for s, w in enumerate([34, 44, 65, 97])) + 4 * 8
    x3_l = (reel_l - 32) * 3 + 20
    marge = 170; col = 24
    L = marge + reel_l + col + x3_l + col + 360 + 20
    p = Image.new("RGBA", (L, 60 + len(lignes) * (H + 14)), (12, 14, 24, 255)); d = ImageDraw.Draw(p)
    d.text((12, 10), titre, fill=TEXTE, font=FONT)
    x_reel, x_x3, x_por = marge, marge + reel_l + col, marge + reel_l + col + x3_l + col
    d.text((x_reel, 34), "cadrage de la mare, taille réelle (stades 0 à 3)", fill=TEXTE, font=FONT)
    d.text((x_x3, 34), f"agrandi x3, plus proche voisin (stades 0 à 3)", fill=TEXTE, font=FONT)
    d.text((x_por, 34), f"portrait de la fiche Héros (stade {stade_portrait})", fill=TEXTE, font=FONT)
    for n, (lib, fab) in enumerate(lignes):
        y = 60 + n * (H + 14); cases = [fab(s) for s in range(4)]
        d.text((10, y + H // 2 - 14), lib, fill=TEXTE, font=FONT)
        p.alpha_composite(tuile_mare(cases, 1, reel_l, 150), (x_reel, y))
        p.alpha_composite(tuile_mare(cases, 3, x3_l, H), (x_x3, y))
        p.alpha_composite(portrait(cases[stade_portrait], 360, 300), (x_por, y + 15))
    p.convert("RGB").save(sortie); print(sortie)


def gif_voile(sortie):
    """Les trois voiles animés (2 images, 3 par seconde comme en jeu), stade 2, côte à côte x4."""
    noms = ["actuel", "V1", "V2"]; images = []
    for i in range(2):
        cases = [heros(2, "actuel", n, i) for n in noms]
        f = tuile_mare(cases, 4, sum(c.width for c in cases) * 4 + 60 * 4, cases[0].height * 4 + 40)
        images.append(f.convert("P", palette=Image.Palette.ADAPTIVE))
    images[0].save(sortie, save_all=True, append_images=images[1:], duration=333, loop=0, disposal=2); print(sortie)


def main(dossier):
    dossier = Path(dossier); dossier.mkdir(parents=True, exist_ok=True)
    planche(dossier / "planche-eveil-1-runes.png", "Éveil I - les runes (marques des cinq lieux posées ; ligne 1 = éveil 0)",
            [("éveil 0 (aucun)", lambda s: heros(s)),
             ("I actuel", lambda s: heros(s, "actuel")),
             ("I variante A\nliseré profond", lambda s: heros(s, "A")),
             ("I variante B\nglyphes lumineux", lambda s: heros(s, "B")),
             ("I variante C\nfrise", lambda s: heros(s, "C"))], 1)
    planche(dossier / "planche-eveil-2-voile.png", "Éveil II - le voile (runes actuelles ; image 1 sur 2 de l'ondulation)",
            [("II actuel", lambda s: heros(s, "actuel", "actuel")),
             ("II variante V1\nrubans épais", lambda s: heros(s, "actuel", "V1")),
             ("II variante V2\nnappe", lambda s: heros(s, "actuel", "V2")),
             ("combiné A + V1", lambda s: heros(s, "A", "V1")),
             ("combiné B + V2", lambda s: heros(s, "B", "V2"))], 2)
    gif_voile(dossier / "voile-anime.gif")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else RACINE / "docs/da/travail/2026-12-16-eveils")
