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
RAYONS = (38, 24)

TERRE_SOMBRE = (38, 26, 18)
TERRE = (74, 52, 32)
VASE = (96, 74, 44)
VASE_CLAIRE = (128, 102, 62)
EAU = (34, 118, 104)
EAU_CLAIRE = (52, 150, 128)
LUEUR = (150, 214, 120)


def dans_la_poche(x, y, marge=0.0):
    """Une poche irrégulière : ellipse au bord bosselé, fixe (pas de hasard au dessin)."""
    cx, cy = CENTRE
    rx, ry = RAYONS
    a = math.atan2((y - cy) / ry, (x - cx) / rx)
    bord = 1 + 0.12 * math.sin(3 * a) + 0.07 * math.sin(7 * a + 1.3) - marge
    return ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= bord ** 2


def poche(image, etat):
    """`decouverte` : poche bouchée de vase, une fente et la vase qui suinte vers le puits.
    `ouverte` : la vase dégagée, l'eau de la Noue entre, quelques graviers au fond."""
    px = image.load()
    rnd = random.Random(4)
    cx, cy = CENTRE
    rx, ry = RAYONS
    for y in range(cy - ry - 6, cy + ry + 6):
        for x in range(cx - rx - 8, cx + rx + 8):
            if not dans_la_poche(x, y):
                continue
            bordure = not dans_la_poche(x, y, marge=0.12)
            if bordure:
                px[x, y] = TERRE_SOMBRE
            elif etat == "decouverte":
                # Strates de vase, tramées comme le décor (une ligne sur deux plus claire).
                strate = (y // 3) % 2
                px[x, y] = VASE_CLAIRE if strate and (x + y) % 2 == 0 else VASE
            else:
                # Plus claire en haut, plus sombre en bas, en tramage : pas de ligne nette.
                profondeur = (y - (cy - ry)) / (2 * ry)
                seuil = ((x * 7 + y * 13) % 8) / 8
                px[x, y] = EAU_CLAIRE if profondeur < 0.3 + 0.3 * seuil else EAU
    if etat == "decouverte":
        # La fente, horizontale, vers le puits, et la vase qui s'en écoule en gouttes.
        for x in range(cx - rx - 6, cx - 6):
            yf = cy + 2 + int(1.5 * math.sin(x / 4))
            px[x, yf] = TERRE_SOMBRE
            px[x, yf + 1] = (20, 14, 10)
        for i, x in enumerate(range(cx - rx - 10, cx - rx + 4, 5)):
            for dy in range(3 + i % 3):
                px[x, cy + 6 + dy * 2] = VASE_CLAIRE
    else:
        # Graviers au fond de la poche, et trois éclats de Sève : elle respire avec la Noue.
        for _ in range(26):
            x = rnd.randint(cx - rx + 10, cx + rx - 12)
            y = cy + ry - rnd.randint(5, 9)
            if dans_la_poche(x, y, marge=0.15):
                px[x, y] = VASE_CLAIRE
                px[x + 1, y] = VASE
        for (dx, dy) in ((-14, -6), (4, -12), (18, 2)):
            px[cx + dx, cy + dy] = LUEUR
        # L'entrée, ouverte vers le puits : l'eau de la poche rejoint celle de la Noue.
        # Un goulet bosselé, plus haut contre la poche, qui s'évase dans le puits.
        for x in range(cx - rx - 12, cx - rx + 10):
            t = (x - (cx - rx - 12)) / 22
            demi = int(5 + 3 * t + 1.5 * math.sin(x / 3))
            for y in range(cy + 2 - demi, cy + 2 + demi):
                px[x, y] = EAU_CLAIRE if (x * 7 + y * 13) % 8 < 4 else EAU
            px[x, cy + 2 - demi - 1] = TERRE_SOMBRE
            px[x, cy + 2 + demi] = TERRE_SOMBRE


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
