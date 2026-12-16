"""La planche 4b de la Noue en monde continu (#190) : captures Unity réelles + la cavité N-4
peinte par-dessus (illustration, non canonique).

usage : outils/unity.sh captures, puis
        python -I outils/da/planche_noue.py Logs/captures docs/da/travail/2026-12-16-planche-noue
"""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CAPTURES = Path(sys.argv[1])
SORTIE = Path(sys.argv[2])
SORTIE.mkdir(parents=True, exist_ok=True)

# Cadrage d'ensemble, paysage : k = 1, le fond de la Noue (bas du creux 5) à y ≈ 385.
# Le creux 3 occupe [133 ; 217] ; la paroi droite commence vers x = 968.
CREUX3_HAUT, CREUX3_BAS = 133, 217
CENTRE = (1012, 176)
RAYONS = (42, 26)
# D'où vient la texture d'eau de la poche ouverte : (x − 125, y + 82), de l'eau libre du creux 4.
SOURCE_DE_L_EAU = (125, 82)

# Les couleurs viennent de la capture : l'eau du puits à la hauteur du creux 3 et la paroi.
# Revue de l'auteur du 16 décembre : la poche ouverte était trop claire et trop uniforme.
EAU_DU_PUITS = [(28, 106, 84), (25, 94, 77), (21, 82, 69), (17, 68, 58), (13, 54, 47)]
PAROI_SOMBRE = (26, 20, 14)
PAROI = (37, 30, 21)
VASE_SOMBRE = (44, 37, 26)
VASE = (61, 58, 30)
VASE_CLAIRE = (96, 82, 46)
VASE_PALE = (128, 108, 64)
HERBE = (92, 178, 84)
HERBE_SOMBRE = (58, 132, 62)
LUEUR = (150, 214, 120)

# Tramage ordonné 4 × 4 : les dégradés du décor sont tramés, jamais lisses.
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def trame(x, y):
    return (BAYER[y % 4][x % 4] + 0.5) / 16


def bord_de_la_poche(a):
    """Le rayon relatif du bord dans la direction `a` : bosselé, fixe (aucun hasard au dessin)."""
    return 1 + 0.11 * math.sin(3 * a) + 0.07 * math.sin(7 * a + 1.3) + 0.04 * math.sin(13 * a + 0.4)


def distance_relative(x, y):
    cx, cy = CENTRE
    rx, ry = RAYONS
    a = math.atan2((y - cy) / ry, (x - cx) / rx)
    return math.hypot((x - cx) / rx, (y - cy) / ry) / bord_de_la_poche(a)


def dans_la_poche(x, y, marge=0.0):
    return distance_relative(x, y) <= 1 - marge


def est_de_l_eau(pixel):
    r, g, b = pixel
    return g - r >= 25


def goulet(x):
    """Le passage vers le puits : (haut, bas) à la colonne x, ou None. Assez haut pour qu'une
    loche et le héros y passent (revue du 16 décembre : « suffisamment large ») ; il s'évase
    vers le puits et se raccorde à la poche sans marche."""
    cx, cy = CENTRE
    rx, _ = RAYONS
    debut, fin = cx - rx - 24, cx - rx + 14
    if not debut <= x <= fin:
        return None
    t = (x - debut) / (fin - debut)
    demi = 15 - 3 * math.sin(math.pi * t) + 1.2 * math.sin(x / 2.7)
    milieu = cy + 3 - 2 * t
    return int(milieu - demi), int(milieu + demi)


def loche_de_la_capture(image):
    """Une petite loche de la capture elle-même (le banc du creux 3), sans son fond d'eau."""
    morceau = image.crop((842, 155, 877, 170))
    pixels = [(x, y, morceau.getpixel((x, y))) for x in range(morceau.width) for y in range(morceau.height)]
    return [(x, y, p) for x, y, p in pixels if not est_de_l_eau(p)], morceau.width


def poche(image, etat):
    """`decouverte` : poche bouchée de vase en strates, une fente, des particules de vase qui
    s'échappent dans le puits. `ouverte` : l'eau du puits entre et s'assombrit au fond ; vase,
    graviers et herbes au sol ; un goulet large ; une loche y nage."""
    px = image.load()
    rnd = random.Random(4)
    cx, cy = CENTRE
    rx, ry = RAYONS
    boite = range(cx - rx - 30, cx + rx + 10), range(cy - ry - 10, cy + ry + 10)
    loche = loche_de_la_capture(image) if etat == "ouverte" else None
    original = image.copy().load()

    for y in boite[1]:
        for x in boite[0]:
            d = distance_relative(x, y)
            g = goulet(x) if etat == "ouverte" else None
            dans_goulet = g is not None and g[0] <= y <= g[1] and not est_de_l_eau(px[x, y])
            if d > 1.12 and not dans_goulet:
                continue
            if d > 1 and not dans_goulet:
                # La transition avec la paroi : une frange sombre, irrégulière, tramée.
                if (d - 1) / 0.12 < trame(x, y) and not est_de_l_eau(px[x, y]):
                    px[x, y] = PAROI_SOMBRE
                continue
            if etat == "decouverte":
                if d > 0.9:
                    px[x, y] = PAROI_SOMBRE
                    continue
                # Strates de vase, ondulées, tramées ; plus sombres au fond de la poche.
                onde = y + 1.6 * math.sin(x / 5.0)
                strate = int(onde) // 4 % 3
                couleur = (VASE_SOMBRE, VASE, VASE_CLAIRE)[strate]
                if trame(x, y) < 0.18:
                    couleur = VASE_PALE if strate == 2 else VASE_CLAIRE
                px[x, y] = couleur
                continue
            # Ouverte : la texture réelle de l'eau du puits (ses reflets en réseau), prise plus bas
            # à gauche, là où rien ne nage ; puis assombrie vers le fond et contre la paroi.
            source = original[x - SOURCE_DE_L_EAU[0], y + SOURCE_DE_L_EAU[1]]
            profondeur = 0.55 * (x - (cx - rx)) / (2 * rx) + 0.45 * (y - (cy - ry)) / (2 * ry)
            ombre = max(0.0, (d - 0.75) / 0.25) if not dans_goulet else 0.0
            attenuation = 1 - 0.42 * min(1.0, profondeur) - 0.25 * ombre
            if trame(x, y) < 0.12 * ombre:
                attenuation -= 0.08
            px[x, y] = tuple(int(c * attenuation) for c in source)
            if dans_goulet and g is not None and (y in (g[0], g[1])):
                px[x, y] = PAROI_SOMBRE

    if etat == "decouverte":
        # La fente, vers le puits, et les particules de vase qui s'en échappent : de plus en
        # plus rares en s'éloignant, et qui descendent un peu.
        for x in range(cx - rx - 2, cx - 4):
            yf = cy + 3 + int(1.5 * math.sin(x / 4))
            px[x, yf] = (18, 13, 9)
            px[x, yf + 1] = PAROI_SOMBRE
        for _ in range(60):
            distance = rnd.random() ** 1.8 * 46
            x = int(cx - rx - 2 - distance)
            y = int(cy + 4 + rnd.uniform(-4, 4) + distance * 0.35)
            if est_de_l_eau(px[x, y]):
                px[x, y] = VASE_PALE if rnd.random() < 0.35 else VASE_CLAIRE
        return

    # Le sol de la poche : vase et graviers, puis quelques herbes de la Noue.
    sol = {}
    for x in range(cx - rx, cx + rx + 1):
        fond = max((y for y in boite[1] if dans_la_poche(x, y, 0.04)), default=None)
        if fond is None:
            continue
        sol[x] = fond
        epaisseur = 3 + int(1.5 + 1.5 * math.sin(x / 6))
        for k in range(epaisseur):
            px[x, fond - k] = VASE_SOMBRE if k == 0 else (VASE if trame(x, fond - k) < 0.6 else VASE_CLAIRE)
    for _ in range(18):
        x = rnd.randint(cx - rx + 6, cx + rx - 8)
        if x in sol:
            y = sol[x] - rnd.randint(2, 4)
            px[x, y] = VASE_PALE
            px[x + 1, y] = VASE_CLAIRE
    for x0 in (cx - 22, cx - 17, cx + 6, cx + 10, cx + 24):
        if x0 not in sol:
            continue
        hauteur = rnd.randint(7, 12)
        for k in range(hauteur):
            x = x0 + int(1.3 * math.sin(k / 2.2 + x0))
            px[x, sol[x0] - 3 - k] = HERBE if k < hauteur - 2 else HERBE_SOMBRE
    for (dx, dy) in ((-14, -9), (6, -14), (20, -2)):
        px[cx + dx, cy + dy] = LUEUR
    # Une loche du banc, dans la poche, tournée vers la sortie.
    pixels, largeur = loche
    for x, y, p in pixels:
        px[cx - 8 + (largeur - 1 - x), cy - 9 + y] = p


def ensemble(nom, etat=None):
    image = Image.open(CAPTURES / nom).convert("RGB")
    if etat:
        poche(image, etat)
    return image


def recadrer(image, boite, echelle):
    vue = image.crop(boite)
    return vue.resize((vue.width * echelle, vue.height * echelle), Image.NEAREST)


POLICE = None
for candidate in ("C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"):
    if Path(candidate).exists():
        POLICE = candidate
        break


def police(taille):
    return ImageFont.truetype(POLICE, taille) if POLICE else ImageFont.load_default()


# Le cadre commun d'une vignette de la Noue entière : la coupe de 576 px et ses abords.
BOITE_NOUE = (440, 0, 1160, 430)
BOITE_ZOOM = (900, 110, 1100, 250)

vignettes = [
    ("1 · Naissance", "capture réelle — portrait, deux creux", Image.open(CAPTURES / "portrait-surface.png").convert("RGB").resize((540, 384), Image.NEAREST)),
    ("2 · N-4 découverte", "illustration : vase et fente, paroi droite du creux 3", recadrer(ensemble("noue-naturel-paysage-ensemble.png", "decouverte"), BOITE_ZOOM, 3)),
    ("3 · N-4 ouverte", "illustration : vase dégagée, poche nageable", recadrer(ensemble("noue-naturel-paysage-ensemble.png", "ouverte"), BOITE_ZOOM, 3)),
    ("4 · Développée", "capture réelle (Noue épanouie) + N-4 ouverte", ensemble("noue-epanoui-paysage-ensemble.png", "ouverte").crop((300, 0, 1160, 430))),
    ("5 · Accès inférieur ouvert", "capture réelle : la jonction après la percée, le Gour sous la Noue", Image.open(CAPTURES / "portrait-jonction.png").convert("RGB").resize((540, 384), Image.NEAREST)),
    ("6 · Vue d'ensemble", "capture réelle (refuge réalisé) + N-4 ouverte", ensemble("noue-refuge-paysage-ensemble.png", "ouverte").crop(BOITE_NOUE)),
]

# Chaque état aussi en fichier séparé, pour la revue à l'œil.
for i, (titre, _, image) in enumerate(vignettes, 1):
    image.save(SORTIE / f"{i:02d}.png")

# La planche : deux colonnes, chaque vignette à 600 px de large au plus.
LARGEUR_COLONNE = 860
MARGE = 28
blocs = []
for titre, legende, image in vignettes:
    echelle = min(1.0, LARGEUR_COLONNE / image.width)
    vue = image if echelle == 1 else image.resize((int(image.width * echelle), int(image.height * echelle)), Image.NEAREST)
    blocs.append((titre, legende, vue))

hauteurs = [max(blocs[i][2].height, blocs[i + 1][2].height) + 70 for i in range(0, len(blocs), 2)]
largeur = 2 * LARGEUR_COLONNE + 3 * MARGE
hauteur = 110 + sum(hauteurs) + MARGE + 70
planche = Image.new("RGB", (largeur, hauteur), (6, 16, 20))
dessin = ImageDraw.Draw(planche)
dessin.text((MARGE, 24), "La Noue en monde continu — planche 4b (prototype, à valider)", fill=(230, 240, 236), font=police(30))
dessin.text((MARGE, 66), "Captures Unity réelles de main ; seule la cavité N-4 (passage des loches, candidate) est peinte par-dessus.",
            fill=(150, 180, 172), font=police(18))
y = 110
for rang in range(0, len(blocs), 2):
    for colonne in range(2):
        titre, legende, vue = blocs[rang + colonne]
        x = MARGE + colonne * (LARGEUR_COLONNE + MARGE)
        dessin.text((x, y), titre, fill=(110, 226, 206), font=police(22))
        dessin.text((x, y + 30), legende, fill=(150, 180, 172), font=police(16))
        planche.paste(vue, (x, y + 60))
    y += hauteurs[rang // 2]
dessin.text((MARGE, y + 10),
            "Non canonique : l'emplacement, la forme et les couleurs de N-4 sont des hypothèses de maquette (fiche 4c, Q2). "
            "Aucune arche avant « Un endroit ».", fill=(200, 170, 120), font=police(16))
planche.save(SORTIE / "planche-noue-4b.png")
print("ok", planche.size)
