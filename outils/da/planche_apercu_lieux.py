"""Planche de l'aperçu du lieu dans sa fiche d'Explorer (#41, maquette 4e question 3).

Compose, à l'échelle réelle d'un téléphone de 390 px (captures 1080 px de large), la fiche de la
Noue telle qu'elle est, puis deux propositions d'aperçu glissées sous son en-tête :
  A. la vue réelle : la scène d'ensemble de la Noue (capture Unity), réduite ;
  B. la coupe schématique : dessinée d'après l'état (creux ouverts, largeur acquise, tribus
     accueillies ou non, fond, refuge), avec les sprites réels des tribus.

Usage : python -I outils/da/planche_apercu_lieux.py Logs/captures <dossier de sortie>
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

CAPTURES = Path(sys.argv[1])
SORTIE = Path(sys.argv[2])
RACINE = Path(__file__).resolve().parents[2]
ESPECES = RACINE / "Assets/IdlePond/Art/Especes"

FOND = (10, 20, 24)
CARTE = (21, 45, 46)
EAU = (44, 132, 114)
EAU_CLAIRE = (78, 168, 140)
TERRE = (62, 45, 30)
TERRE_SOMBRE = (40, 29, 20)
ROCHE = (52, 52, 58)
OR = (240, 196, 80)
SEVE = (226, 178, 72)
MANA = (110, 226, 205)
DOUX = (150, 180, 185)
TEXTE = (230, 241, 244)

def police(taille, gras=False):
    for nom in (["Nunito-Bold.ttf", "arialbd.ttf"] if gras else ["Nunito-Regular.ttf", "arial.ttf"]):
        for dossier in [RACINE / "Assets/IdlePond/Polices", Path("C:/Windows/Fonts")]:
            p = dossier / nom
            if p.exists():
                return ImageFont.truetype(str(p), taille)
    return ImageFont.load_default()

# La fiche réelle : l'en-tête du lieu, puis le reste (capture de partie neuve).
FICHE = (0, 1360, 1080, 2090)
COUPURE = 1515          # sous « La Noue / à fleur d'eau », avant « Maîtrise »
INTERIEUR = (85, 995)   # la largeur utile de la carte
HAUTEUR_APERCU = 330

def sprite(nom, echelle):
    im = Image.open(ESPECES / f"{nom}-i0.png").convert("RGBA")
    return im.resize((im.width * echelle, im.height * echelle), Image.NEAREST)

def silhouette(im):
    alpha = im.split()[3]
    gris = Image.new("RGBA", im.size, (120, 140, 145, 255))
    gris.putalpha(alpha.point(lambda a: 150 if a > 0 else 0))
    return gris

def vue_reelle(largeur, hauteur):
    """A : la scène d'ensemble de la Noue épanouie, réduite pour tenir dans la hauteur."""
    scene = Image.open(CAPTURES / "noue-epanoui-portrait-ensemble.png").convert("RGB").crop((162, 0, 918, 590))
    h = hauteur
    w = round(scene.width * h / scene.height)
    reduite = scene.resize((w, h), Image.LANCZOS)
    boite = Image.new("RGB", (largeur, hauteur), FOND)
    boite.paste(reduite, ((largeur - w) // 2, 0))
    return boite

def coupe(largeur, hauteur, ouverts, extension, tribus, refuge):
    """B : la coupe de la Noue (6 creux) d'après l'état, en une seule colonne d'eau continue
    (revue Exploration : « repères continus, pas six aquariums séparés »).
    ouverts : creux ouverts ; extension : 0..3 crans d'élargissement acquis ;
    tribus : {creux: (nom, accueillie)} ; refuge : None, 'affaissee' ou 'tenue'."""
    im = Image.new("RGB", (largeur, hauteur), TERRE_SOMBRE)
    d = ImageDraw.Draw(im)
    creux = 6
    haut = 14
    pas = (hauteur - haut - 10) // creux
    puits_g, puits_d = int(largeur * 0.42), int(largeur * 0.80)
    pilier = 12
    bras_g = puits_g - pilier - int(largeur * 0.085) * extension
    fond = haut + ouverts * pas
    # La terre : quelques strates, pour lire la coupe.
    for y in range(haut, hauteur, 22):
        d.line((0, y, largeur, y), fill=TERRE, width=2)
    d.rectangle((0, 0, largeur, haut - 4), fill=(120, 200, 190))          # la surface
    d.rectangle((puits_g, haut - 4, puits_d, fond), fill=EAU)              # le puits, d'un seul tenant
    if extension:
        d.rectangle((bras_g, haut - 4, puits_g, fond), fill=EAU_CLAIRE)    # le bras acquis
        d.rectangle((puits_g - pilier, haut + pas // 2, puits_g, fond - 6), fill=TERRE)  # l'ancien bord, en pilier
    # La roche sous le fond : ni creux ni contenu, seulement la suite du dessin de terre.
    d.line((puits_g, fond, puits_d, fond), fill=(90, 70, 50), width=5)
    for c in range(ouverts, creux):
        y = haut + c * pas + pas // 2
        for x in range(puits_g, puits_d, 16):
            d.rectangle((x, y, x + 6, y + 3), fill=ROCHE)
    # Les paliers : de courts rebords qui alternent, comme dans la scène.
    for c in range(1, ouverts):
        y = haut + c * pas
        if c % 2:
            d.rectangle((puits_d - int((puits_d - puits_g) * 0.32), y - 3, puits_d, y + 3), fill=TERRE)
        else:
            d.rectangle((puits_g, y - 3, puits_g + int((puits_d - puits_g) * 0.32), y + 3), fill=TERRE)
    for c, (nom, accueillie) in tribus.items():
        if c >= ouverts:
            continue
        s = sprite(nom, 2)
        if not accueillie:
            s = silhouette(s)
        im.paste(s, (puits_g + int((puits_d - puits_g) * 0.38), haut + c * pas + (pas - s.height) // 2), s)
    if refuge and ouverts >= creux:
        cx, cy = puits_d - 40, haut + (creux - 1) * pas + pas // 2 + 2
        couleur = SEVE if refuge == "tenue" else (120, 100, 80)
        d.arc((cx - 30, cy - 22, cx + 30, cy + 26), 180, 360, fill=couleur, width=6)
        d.line((cx - 30, cy + 2, cx - 30, cy + 22), fill=couleur, width=6)
        d.line((cx + 30, cy + 2, cx + 30, cy + 22), fill=couleur, width=6)
    # Le héros, au fond : un anneau d'or (même repère que la carte de la maquette 4e).
    fy = haut + (ouverts - 1) * pas + pas // 2
    fx = (puits_g + puits_d) // 2
    d.ellipse((fx - 16, fy - 16, fx + 16, fy + 16), outline=OR, width=5)
    d.ellipse((fx - 5, fy - 5, fx + 5, fy + 5), fill=OR)
    # Les numéros des creux ouverts, à gauche, discrets.
    f = police(24)
    for c in range(ouverts):
        d.text((20, haut + c * pas + pas // 2 - 13), str(c + 1), font=f, fill=DOUX)
    return im

def fiche_avec(apercu, legende):
    base = Image.open(CAPTURES / "ui-telephone-debloquer.png").convert("RGB")
    tete = base.crop((FICHE[0], FICHE[1], FICHE[2], COUPURE))
    reste = base.crop((FICHE[0], COUPURE, FICHE[2], FICHE[3]))
    if apercu is None:
        return base.crop(FICHE)
    marge = 26
    bloc_h = apercu.height + 2 * marge + (44 if legende else 0)
    bloc = Image.new("RGB", (1080, bloc_h), CARTE)
    bloc.paste(base.crop((0, COUPURE, 1080, COUPURE + 1)).resize((1080, bloc_h)), (0, 0))  # le fond de carte
    bloc.paste(apercu, (INTERIEUR[0], marge))
    d = ImageDraw.Draw(bloc)
    d.rounded_rectangle((INTERIEUR[0], marge, INTERIEUR[0] + apercu.width - 1, marge + apercu.height - 1), radius=14, outline=(46, 90, 88), width=3)
    if legende:
        d.text((INTERIEUR[0], marge + apercu.height + 10), legende, font=police(30), fill=DOUX)
    sortie = Image.new("RGB", (1080, tete.height + bloc_h + reste.height), FOND)
    sortie.paste(tete, (0, 0))
    sortie.paste(bloc, (0, tete.height))
    sortie.paste(reste, (0, tete.height + bloc_h))
    return sortie

def main():
    SORTIE.mkdir(parents=True, exist_ok=True)
    largeur = INTERIEUR[1] - INTERIEUR[0]
    epanoui = {0: ("vairon", True), 2: ("loche", True)}
    debut = {0: ("vairon", True), 2: ("loche", False)}
    vues = [
        ("1-fiche-actuelle", "Aujourd'hui : pas d'aperçu", None, None),
        ("2-vue-reelle", "A · la vue réelle, réduite", vue_reelle(largeur, HAUTEUR_APERCU), None),
        ("3-coupe-epanouie", "B · la coupe, Noue épanouie", coupe(largeur, HAUTEUR_APERCU, 6, 3, epanoui, "tenue"),
         "6 creux sur 6 · élargie · refuge tenu"),
        ("4-coupe-debut", "B · la coupe, début de vie", coupe(largeur, HAUTEUR_APERCU, 3, 0, debut, None),
         "3 creux sur 6 · loches pas encore accueillies"),
    ]
    images = []
    for nom, titre, apercu, legende in vues:
        im = fiche_avec(apercu, legende)
        im.save(SORTIE / f"{nom}.png")
        images.append((titre, im))
    # La planche : quatre fiches côte à côte, réduites de moitié, plus un zoom ×1 des aperçus.
    echelle = 0.5
    col = int(1080 * echelle)
    gout = 40
    haut_max = max(int(im.height * echelle) for _, im in images)
    zoom_h = HAUTEUR_APERCU
    W = gout + len(images) * (col + gout)
    H = 150 + haut_max + 120 + zoom_h + 80
    planche = Image.new("RGB", (W, H), FOND)
    d = ImageDraw.Draw(planche)
    d.text((gout, 30), "L'aperçu du lieu dans sa fiche d'Explorer — prototype (#41, à valider)", font=police(44, True), fill=TEXTE)
    d.text((gout, 88), "Captures Unity réelles ; fiche d'une partie neuve (chiffres illustratifs). Coupe dessinée d'après l'état, sprites réels.", font=police(26), fill=DOUX)
    for i, (titre, im) in enumerate(images):
        x = gout + i * (col + gout)
        d.text((x, 130), titre, font=police(28, True), fill=MANA)
        planche.paste(im.resize((col, int(im.height * echelle)), Image.LANCZOS), (x, 175))
    y = 175 + haut_max + 40
    d.text((gout, y), "Les aperçus à leur taille réelle sur un téléphone de 390 px (×1 des captures) :", font=police(28, True), fill=TEXTE)
    x = gout
    for titre, apercu in [("A", vues[1][2]), ("B épanouie", vues[2][2])]:
        planche.paste(apercu, (x, y + 50))
        d.text((x, y + 50 + apercu.height + 8), titre, font=police(24), fill=DOUX)
        x += apercu.width + gout
    planche.save(SORTIE / "planche-apercu-lieux.png")
    print("planche", planche.size)

main()
