"""La maquette 4e d'Explorer à sa première apparition (#190, #55) : trois écrans de téléphone.

Faite sur les captures Unity réelles (en-tête, pictogrammes, volet, rocher, scène d'ensemble) et
le thème du jeu (`Theme.uss`, Nunito) ; seuls Explorer, sa carte, sa liste, le panneau informatif
et la cavité N-4 (fiche 4c, candidate) sont dessinés. Les chiffres sont illustratifs.

usage : outils/unity.sh captures, puis
        python -I outils/da/maquette_explorer.py Logs/captures docs/da/travail/2026-12-16-explorer
"""
import importlib.util
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CAPTURES = Path(sys.argv[1])
SORTIE = Path(sys.argv[2])
SORTIE.mkdir(parents=True, exist_ok=True)
RACINE = Path(__file__).resolve().parents[2]
POLICES = RACINE / "Assets/IdlePond/Jeu/Polices"

# La cavité N-4 se peint comme sur la planche 4b : même code, même place.
_spec = importlib.util.spec_from_file_location("planche_noue", Path(__file__).with_name("planche_noue.py"))

# Theme.uss
ABYSSE = (11, 23, 22)
FOND = (16, 33, 31)
SURFACE = (20, 48, 44)
BORD = (30, 53, 50)
CLAIR = (53, 82, 77)
JOUR = (230, 239, 234)
JOUR_DOUX = (159, 184, 177)
JOUR_TU = (133, 157, 150)
MANA = (111, 224, 207)
SOUFFLE = (240, 181, 74)

L, H = 1080, 2340
HAUT_SCENE, BAS_SCENE = 280, 2090


def police(taille, gras=False):
    return ImageFont.truetype(str(POLICES / ("Nunito-Bold.ttf" if gras else "Nunito-Regular.ttf")), taille)


BOUSSOLE = [
    "....####....", "..##....##..", ".#...#....#.", ".#..###...#.", "#...###....#", "#..#####...#",
    "#...#.#....#", "#....#.....#", ".#...#....#.", ".#........#.", "..##....##..", "....####....",
]


def pictogramme(dessin, grille, x, y, cote, couleur):
    for j, ligne in enumerate(grille):
        for i, c in enumerate(ligne):
            if c == "#":
                dessin.rectangle([x + i * cote, y + j * cote, x + (i + 1) * cote - 1, y + (j + 1) * cote - 1], fill=couleur)


def capture(nom):
    return Image.open(CAPTURES / nom).convert("RGB")


def scene_noue(etat_n4):
    """La Noue, cadrage d'ensemble à l'échelle 1, recadrée sur la moitié droite, agrandie ×3."""
    planche = importlib.util.module_from_spec(_spec)
    sys.argv, argv = [sys.argv[0], str(CAPTURES), str(SORTIE / "_tmp")], sys.argv
    try:
        _spec.loader.exec_module(planche)
    finally:
        sys.argv = argv
    image = planche.ensemble("noue-naturel-paysage-ensemble.png", etat_n4)
    vue = image.crop((728, 0, 1088, 430))
    return vue.resize((vue.width * 3, vue.height * 3), Image.NEAREST)


def ecran_de_base(etat_n4):
    """L'en-tête réel, la scène de la Noue avec N-4, le rocher réel sous l'eau, la pastille du lieu."""
    reel = capture("ui-telephone-ameliorations-noue.png")
    ecran = Image.new("RGB", (L, H), ABYSSE)
    ecran.paste(reel.crop((0, 0, L, HAUT_SCENE)), (0, 0))
    d = ImageDraw.Draw(ecran)
    # Le débit illustratif à la place de « tu ne captes plus rien ».
    d.rectangle([360, 20, 680, 165], fill=ABYSSE)
    d.text((366, 42), "+3,4 mana/s", fill=JOUR_DOUX, font=police(34))
    d.text((366, 112), "+134 par toucher", fill=JOUR_DOUX, font=police(30))
    scene = scene_noue(etat_n4)
    ecran.paste(scene, (0, HAUT_SCENE))
    rocher = capture("ui-telephone-mare.png").crop((0, 1100, L, 1100 + (BAS_SCENE - HAUT_SCENE - scene.height)))
    ecran.paste(rocher, (0, HAUT_SCENE + scene.height))
    pastille(d, 36, HAUT_SCENE + 38, "La Noue", "4 brasses")
    return ecran


def pastille(d, x, y, nom, detail):
    largeur = 36 + d.textlength(nom, font=police(40, True)) + 20 + d.textlength(detail, font=police(36)) + 36
    d.rounded_rectangle([x, y, x + largeur, y + 90], radius=24, fill=(8, 20, 18))
    d.text((x + 30, y + 18), nom, fill=JOUR, font=police(40, True))
    d.text((x + 50 + d.textlength(nom, font=police(40, True)), y + 22), detail, fill=JOUR_DOUX, font=police(36))


def dock(ecran, actif=None, point_sur_explorer=False):
    """Cinq accès : les quatre pictogrammes réels, recadrés de la capture, et Explorer dessiné."""
    reel = capture("ui-telephone-ameliorations-noue.png")
    neutre = capture("ui-telephone-mare.png")
    d = ImageDraw.Draw(ecran)
    d.rectangle([0, BAS_SCENE, L, H], fill=ABYSSE)
    d.line([0, BAS_SCENE, L, BAS_SCENE], fill=BORD, width=2)
    pas = L // 5
    # (nom, source, centre x dans la source) ; la Mare vient de l'écran où elle n'est pas choisie.
    items = [("Héros", reel, 152), ("Mare", neutre, 540), ("Explorer", None, None), ("Carnet", reel, 670), ("L’œuf", reel, 928)]
    for k, (nom, source, cx) in enumerate(items):
        centre = pas * k + pas // 2
        if nom == actif:
            d.rounded_rectangle([centre - 104, BAS_SCENE + 14, centre + 104, BAS_SCENE + 196], radius=36, fill=SURFACE)
        if source is not None:
            morceau = source.crop((cx - 70, BAS_SCENE + 30, cx + 70, BAS_SCENE + 120))
            ecran.paste(morceau, (centre - 70, BAS_SCENE + 30))
            couleur = SOUFFLE if nom == "L’œuf" else JOUR_DOUX
        else:
            couleur = MANA if nom == actif else JOUR_DOUX
            pictogramme(d, BOUSSOLE, centre - 36, BAS_SCENE + 40, 6, couleur)
            if point_sur_explorer:
                d.ellipse([centre + 34, BAS_SCENE + 36, centre + 50, BAS_SCENE + 52], fill=MANA)
        couleur_nom = MANA if nom == actif else couleur
        f = police(34, nom == actif)
        d.text((centre - d.textlength(nom, font=f) / 2, BAS_SCENE + 128), nom, fill=couleur_nom, font=f)


def annonce(d, texte, y):
    f = police(40)
    largeur = d.textlength(texte, font=f) + 72
    x = (L - largeur) / 2
    d.rounded_rectangle([x, y, x + largeur, y + 88], radius=44, fill=FOND, outline=CLAIR, width=2)
    d.text((x + 36, y + 18), texte, fill=JOUR, font=f)


def lignes(d, texte, x, y, largeur, f, couleur, interligne=1.3):
    mots, ligne = texte.split(), ""
    for mot in mots:
        essai = (ligne + " " + mot).strip()
        if d.textlength(essai, font=f) > largeur and ligne:
            d.text((x, y), ligne, fill=couleur, font=f)
            y += int(f.size * interligne)
            ligne = mot
        else:
            ligne = essai
    if ligne:
        d.text((x, y), ligne, fill=couleur, font=f)
        y += int(f.size * interligne)
    return y


# ─── Écran 1 : Explorer paraît ──────────────────────────────────────────────────────────────
e1 = ecran_de_base("decouverte")
d1 = ImageDraw.Draw(e1)
annonce(d1, "Les loches connaissent un passage.", 1640)
# La commande de creusement réelle, recadrée telle quelle (prix illustratif de la capture).
e1.paste(capture("ui-telephone-mare.png").crop((290, 1916, 790, 2052)), (290, 1916))
# Le prix réel du creux 4, à la place de celui de la capture (le creux 1).
d1.rectangle([672, 1950, 770, 2020], fill=(16, 32, 30))
d1.text((680, 1958), "829", fill=JOUR_DOUX, font=police(44))
dock(e1, actif=None, point_sur_explorer=True)
e1.save(SORTIE / "1-explorer-parait.png")

# ─── Écran 2 : Explorer ouvert ──────────────────────────────────────────────────────────────
e2 = ecran_de_base("decouverte")
d2 = ImageDraw.Draw(e2)
HAUT_VOLET = 1000
d2.rounded_rectangle([0, HAUT_VOLET, L, BAS_SCENE + 60], radius=56, fill=FOND)
d2.rounded_rectangle([485, HAUT_VOLET + 22, 595, HAUT_VOLET + 34], radius=6, fill=CLAIR)
d2.text((50, HAUT_VOLET + 56), "Explorer", fill=JOUR, font=police(60, True))
d2.text((50, HAUT_VOLET + 140), "Ce que tu as découvert, et ce qui s’ouvre", fill=JOUR_DOUX, font=police(36))
for x, glyphe in ((778, "···"), (900, "×")):
    d2.rounded_rectangle([x, HAUT_VOLET + 56, x + 104, HAUT_VOLET + 160], radius=28, fill=SURFACE)
    d2.text((x + 52 - d2.textlength(glyphe, font=police(44, True)) / 2, HAUT_VOLET + 78), glyphe, fill=JOUR_DOUX, font=police(44, True))

# La carte : la coupe réelle de la Noue (cadrage d'ensemble, échelle 1), avec ses repères.
planche = importlib.util.module_from_spec(_spec)
sys.argv, _argv = [sys.argv[0], str(CAPTURES), str(SORTIE / "_tmp")], sys.argv
_spec.loader.exec_module(planche)
sys.argv = _argv
coupe = planche.ensemble("noue-naturel-paysage-ensemble.png", "decouverte").crop((512, 40, 1088, 400))
CARTE_X, CARTE_Y = 50, HAUT_VOLET + 220
d2.rounded_rectangle([CARTE_X, CARTE_Y, L - 50, CARTE_Y + coupe.height + 40], radius=32, fill=SURFACE)
COUPE_X = (L - coupe.width) // 2
e2.paste(coupe, (COUPE_X, CARTE_Y + 20))
# Repères : le héros au fond (anneau d'or), N-4 (anneau de mana), l'inconnu sous le fond (un seul « ? »).
def anneau(cx, cy, couleur, r=26):
    d2.ellipse([cx - r, cy - r, cx + r, cy + r], outline=couleur, width=5)
anneau(COUPE_X + (840 - 512), CARTE_Y + 20 + (345 - 40), SOUFFLE)
anneau(COUPE_X + (1012 - 512), CARTE_Y + 20 + (176 - 40), MANA, 40)
d2.text((COUPE_X + 288 - 12, CARTE_Y + coupe.height - 6), "?", fill=JOUR_TU, font=police(40, True))

# La liste compacte : une seule cible, ouvrable maintenant.
y = CARTE_Y + coupe.height + 64
d2.text((50, y), "La Noue · 4 creux sur 6", fill=JOUR_DOUX, font=police(34))
y += 56
d2.rounded_rectangle([50, y, L - 50, y + 300], radius=32, fill=SURFACE)
d2.text((90, y + 28), "Passage des loches", fill=JOUR, font=police(44, True))
fin = 90 + d2.textlength("Passage des loches", font=police(44, True)) + 20
d2.rounded_rectangle([fin, y + 34, fin + 170, y + 82], radius=14, fill=FOND)
d2.text((fin + 18, y + 38), "découvert", fill=MANA, font=police(30))
lignes(d2, "La vase bouche un passage sous leurs terriers. Ouvert, c’est une poche où nager.", 90, y + 100, 600, police(32), JOUR_DOUX)
d2.rounded_rectangle([720, y + 150, 1000, y + 260], radius=36, fill=MANA)
d2.text((860 - d2.textlength("Ouvrir", font=police(44)) / 2, y + 170), "Ouvrir", fill=ABYSSE, font=police(44))
d2.text((860 - d2.textlength("1,99 k", font=police(30)) / 2, y + 222), "1,99 k", fill=ABYSSE, font=police(30))
dock(e2, actif="Explorer")
e2.save(SORTIE / "2-explorer-ouvert.png")

# ─── Écran 3 : toucher la cavité dans la scène — un panneau qui informe, sans achat ─────────
e3 = ecran_de_base("decouverte")
d3 = ImageDraw.Draw(e3)
# La cavité, dans la scène ×3 : centre monde (1012, 176) → écran ((1012 − 728) × 3, 280 + 176 × 3).
cx, cy = (1012 - 728) * 3, HAUT_SCENE + 176 * 3
d3.ellipse([cx - 150, cy - 105, cx + 150, cy + 105], outline=MANA, width=4)
PX, PY, PL, PH = 60, cy + 150, 960, 520
d3.rounded_rectangle([PX, PY, PX + PL, PY + PH], radius=40, fill=FOND, outline=CLAIR, width=2)
d3.polygon([(cx - 30, PY), (cx + 30, PY), (cx, PY - 40)], fill=FOND)
d3.text((PX + 44, PY + 36), "Passage des loches", fill=JOUR, font=police(48, True))
yy = PY + 112
for etiquette, texte in (("Où", "La vase le bouche. Les loches s’agitent tout près."),
                         ("Pour l’ouvrir", "1,99 k mana, dans Explorer."),
                         ("Ensuite", "Une poche où nager. Rien d’autre ne change.")):
    d3.text((PX + 44, yy), etiquette, fill=MANA, font=police(32, True))
    yy = lignes(d3, texte, PX + 290, yy, PL - 340, police(32), JOUR_DOUX) + 18
d3.rounded_rectangle([PX + 44, PY + PH - 120, PX + 470, PY + PH - 36], radius=30, outline=MANA, width=3)
d3.text((PX + 257 - d3.textlength("Voir dans Explorer", font=police(36)) / 2, PY + PH - 104), "Voir dans Explorer", fill=MANA, font=police(36))
dock(e3, actif=None)
e3.save(SORTIE / "3-panneau-informatif.png")

# ─── Les trois côte à côte, réduits de moitié ──────────────────────────────────────────────
rangee = Image.new("RGB", (3 * L // 2 + 4 * 40, H // 2 + 220), (6, 16, 20))
dr = ImageDraw.Draw(rangee)
dr.text((40, 30), "Explorer à sa première apparition — maquette 4e (à valider)", fill=JOUR, font=police(44, True))
dr.text((40, 92), "Captures Unity réelles et thème du jeu ; Explorer, sa carte, sa liste, le panneau et la cavité N-4 sont dessinés. Chiffres illustratifs.",
        fill=JOUR_DOUX, font=police(26))
for k, (nom, legende) in enumerate((("1-explorer-parait.png", "1 · Explorer paraît, sans fenêtre"),
                                     ("2-explorer-ouvert.png", "2 · La carte, une seule cible, l’achat"),
                                     ("3-panneau-informatif.png", "3 · Toucher la cavité : s’informer"))):
    image = Image.open(SORTIE / nom).resize((L // 2, H // 2), Image.LANCZOS)
    x = 40 + k * (L // 2 + 40)
    dr.text((x, 150), legende, fill=MANA, font=police(28, True))
    rangee.paste(image, (x, 200))
rangee.save(SORTIE / "maquette-explorer-4e.png")
for f in (SORTIE / "_tmp").glob("*"):
    f.unlink()
(SORTIE / "_tmp").rmdir()
print("ok")
