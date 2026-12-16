"""La planche de recette DA du refuge (J3 : #74, #133, #140) : captures Unity réelles de main,
sans aucune retouche.

usage : outils/unity.sh captures, puis
        python -I outils/da/planche_refuge.py Logs/captures docs/da/travail/2026-12-16-planche-refuge
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CAPTURES = Path(sys.argv[1])
SORTIE = Path(sys.argv[2])
SORTIE.mkdir(parents=True, exist_ok=True)

POLICE = None
for candidate in ("C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"):
    if Path(candidate).exists():
        POLICE = candidate
        break


def police(taille):
    return ImageFont.truetype(POLICE, taille) if POLICE else ImageFont.load_default()


def capture(nom):
    return Image.open(CAPTURES / nom).convert("RGB")


def reduire(image, largeur):
    echelle = largeur / image.width
    return image.resize((largeur, round(image.height * echelle)), Image.NEAREST if echelle >= 1 else Image.LANCZOS)


def recadrer(image, boite, echelle):
    vue = image.crop(boite)
    return vue.resize((vue.width * echelle, vue.height * echelle), Image.NEAREST)


# La cavité dans la capture portrait « vers la droite » (1080 × 768, k = 4 environ) : l'arche
# et sa poche occupent à peu près [690 ; 920] × [450 ; 600].
BOITE_ARCHE_PORTRAIT = (640, 420, 940, 640)
# … et dans la capture paysage « vers la droite » (1600 × 430).
BOITE_ARCHE_PAYSAGE = (1000, 60, 1450, 330)

ETATS = [
    ("lobe", "Découvert, vie de la découverte", "arche affaissée, le Lobé seul va et vient"),
    ("feuille", "Découvert, vie suivante", "arche affaissée, le Lobé et la Feuille"),
    ("tenu", "Aménagé", "arche tenue, les trois égarés : Lobé, Feuille, Bossu"),
]
ECLOSION = [("oeuf", "l'œuf sous l'arche"), ("fendu", "fendu"), ("larve", "la larve"),
            ("alevin", "l'alevin sort"), ("a-sa-place", "à sa place")]

# Chaque vue aussi en fichier séparé, pour la revue à l'œil.
rangs = []

avant = capture("refuge-tenu-portrait-lieu.png")
apres = capture("refuge-tenu-portrait-a-droite.png")
rangs.append(("1 · Le cadrage du lieu, en portrait (correction de #206)",
              "à gauche : le cadrage d'arrivée, l'arche coupée au bord droit ; à droite : après un glissement vers la droite",
              [("arrivée", avant), ("glissé à droite", apres)]))

rangs.append(("2 · Les trois états, de près (portrait, ×2)",
              "le même cadre pour les trois : seule la présence du refuge change",
              [(titre, recadrer(capture(f"refuge-{nom}-portrait-a-droite.png"), BOITE_ARCHE_PORTRAIT, 2))
               for nom, titre, _ in ETATS]))

rangs.append(("3 · Les égarés bougent (portrait, ×2, 3,5 s plus tard)",
              "même cadre, quelques secondes après : va-et-vient du Lobé, dérive de la Feuille, remontée du Bossu",
              [(titre, recadrer(capture(f"refuge-{nom}-portrait-a-droite-plus-tard.png"), BOITE_ARCHE_PORTRAIT, 2))
               for nom, titre, _ in ETATS]))

rangs.append(("4 · Les trois états en paysage (recadrés)",
              "écran d'ordinateur ou téléphone couché, après un glissement vers la droite",
              [(titre, capture(f"refuge-{nom}-paysage-a-droite.png").crop(BOITE_ARCHE_PAYSAGE)) for nom, titre, _ in ETATS]))

rangs.append(("5 · La première éclosion sous l'arche (#140, portrait)",
              "la caméra du lieu suit l'œuf sous l'arche, puis l'alevin jusqu'à sa place",
              [(titre, capture(f"refuge-eclosion-portrait-{nom}.png")) for nom, titre in ECLOSION]))

indice = capture("refuge-indice-portrait-lieu.png")
rangs.append(("6 · L'indice de glissement (vrai portrait 1080 × 2340, bas de l'écran)",
              "tant que l'arche est hors champ : lueur dorée et grains de Sève au bord droit ; disparaît après la première visite volontaire",
              [("cadrage d'arrivée", indice.crop((0, 1300, 1080, 2100))),
               ("bord droit, ×2", recadrer(indice, (780, 1550, 1080, 1900), 2))]))

for i, (titre, _, vues) in enumerate(rangs, 1):
    for j, (_, image) in enumerate(vues, 1):
        image.save(SORTIE / f"{i}-{j}.png")

LARGEUR = 1800
MARGE = 28
ESPACE = 18
blocs = []
for titre, legende, vues in rangs:
    largeur_vue = (LARGEUR - (len(vues) - 1) * ESPACE) // len(vues)
    blocs.append((titre, legende, [(t, reduire(v, largeur_vue)) for t, v in vues], largeur_vue))

hauteur = 120 + sum(70 + 30 + max(v.height for _, v in vues) + 30 for _, _, vues, _ in blocs) + 60
planche = Image.new("RGB", (LARGEUR + 2 * MARGE, hauteur), (6, 16, 20))
dessin = ImageDraw.Draw(planche)
dessin.text((MARGE, 24), "Le refuge sous les racines — planche de recette DA (J3)", fill=(230, 240, 236), font=police(30))
dessin.text((MARGE, 66), "Captures Unity réelles de main, sans retouche ; graine fixe, Noue naturelle de la vie qui se réveille au refuge.",
            fill=(150, 180, 172), font=police(18))
y = 120
for titre, legende, vues, largeur_vue in blocs:
    dessin.text((MARGE, y), titre, fill=(110, 226, 206), font=police(22))
    dessin.text((MARGE, y + 32), legende, fill=(150, 180, 172), font=police(16))
    y += 70
    for k, (sous_titre, vue) in enumerate(vues):
        x = MARGE + k * (largeur_vue + ESPACE)
        dessin.text((x, y), sous_titre, fill=(220, 200, 150), font=police(16))
        planche.paste(vue, (x, y + 30))
    y += 30 + max(v.height for _, v in vues) + 30
dessin.text((MARGE, y + 6), "Questions de recette : voir LISEZMOI.md du même dossier.", fill=(200, 170, 120), font=police(16))
planche.save(SORTIE / "planche-refuge.png")
print("ok", planche.size)
