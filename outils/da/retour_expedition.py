"""Prototype du retour d'expédition (#141, pour #43) : le banc qui rentre, une brève réaction.

    python -I outils/da/retour_expedition.py   # écrit docs/da/travail/2026-12-14-retour-expedition/

N'invente aucune créature : il part des sprites de tribus du jeu (`Assets/IdlePond/Art/Especes/`,
deux images de nage). Les Lamproies servent d'exemple : leur premier retour réussi vers le Gour
découvre l'abri des départs (#75). Ce qu'il ajoute — le sillage, la reformation, l'étincelle du
retour, l'éclat de la relique — se fait en quelques pixels de la palette du lieu.

Règles de la spec (UI-UX-V2-EXPEDITIONS, vie collective) : une animation au plus par retour réel,
locale, non bloquante ; la relique seulement si elle a vraiment été trouvée ; le montant reste
dans l'annonce (#43), la scène ne le répète pas ; mouvement réduit.

Rien n'est écrit dans Assets : c'est une planche à valider par l'auteur (méthode hybride, Q32).
"""
import math
import os
from PIL import Image

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ESPECES = os.path.join(RACINE, "Assets", "IdlePond", "Art", "Especes")
SORTIE = os.path.join(RACINE, "docs", "da", "travail", "2026-12-14-retour-expedition")

EAU = (18, 40, 52, 255)
EAU_CLAIRE = (26, 56, 70, 255)
BULLE = (150, 200, 215, 255)
ETINCELLE = (255, 236, 170, 255)   # le mana au retour : un or pâle, bref
ECLAT = (255, 251, 234, 255)       # la relique : le crème de l'éveil
LARGEUR, HAUTEUR = 128, 64
ECHELLE = 4
TRIBU = "lamproie"

# Le repère où la tribu vit : trois places, en banc lâche.
PLACES = [(50, 16), (66, 28), (46, 34)]


def lire(nom):
    return Image.open(os.path.join(ESPECES, nom)).convert("RGBA")


def fond():
    im = Image.new("RGBA", (LARGEUR, HAUTEUR), EAU)
    px = im.load()
    # Deux bandes un peu plus claires : la lumière qui descend, rien de plus.
    for x in range(LARGEUR):
        for y in (8 + (x // 9) % 2, 44 + (x // 13) % 2):
            px[x, y] = EAU_CLAIRE
    return im


def point(im, x, y, couleur):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), couleur)


def tribu_au(im, nage, positions, image):
    for (x, y) in positions:
        im.alpha_composite(nage[image % 2], (round(x), round(y)))
    return im


def sequence(relique):
    nage = [lire(f"{TRIBU}-i0.png"), lire(f"{TRIBU}-i1.png")]
    images = []  # (nom, image, durée en ms)

    # 1. Le repère vide : la tribu est partie. Un sillage de bulles annonce le retour, à gauche.
    for i in range(3):
        im = fond()
        for k in range(4):
            point(im, 2 + k * 3 + i, 30 - (k + i) % 3 * 2, BULLE)
        images.append((f"annonce-{i}", im, 160))

    # 2. Le banc entre par la gauche, en V, et ralentit en approchant de ses places.
    depart = [(-40, 18), (-52, 26), (-44, 34)]
    etapes = 10
    for i in range(etapes):
        t = (i + 1) / etapes
        lisse = 1 - (1 - t) ** 2          # il ralentit
        pos = [(d[0] + (p[0] - d[0]) * lisse, d[1] + (p[1] - d[1]) * lisse + math.sin(i * 0.9 + j) * 0.6)
               for j, (d, p) in enumerate(zip(depart, PLACES))]
        im = tribu_au(fond(), nage, pos, i)
        # Le sillage derrière le dernier.
        x0, y0 = min(p[0] for p in pos), pos[1][1] + 12
        for k in range(3):
            point(im, round(x0) - 3 - k * 4, round(y0) - k, BULLE)
        if relique:
            # Le premier porte la relique : un point d'éclat devant sa bouche.
            lx, ly = pos[0]
            point(im, round(lx) + 37, round(ly) + 13, ECLAT)
        images.append((f"arrivee-{i}", im, 110 if i < 6 else 150))

    # 3. La brève réaction : le banc se resserre d'un pixel et quelques étincelles montent.
    for i in range(5):
        serre = [(x + (1 if j == 0 else -1) * (i in (1, 2)), y - (1 if i in (1, 2) else 0)) for j, (x, y) in enumerate(PLACES)]
        im = tribu_au(fond(), nage, serre, i)
        for j, (x, y) in enumerate(PLACES):
            for k in range(2):
                hauteur = i * 3 + k * 4
                if hauteur < 14:
                    point(im, x + 18 + j * 3 + k * 5, y + 6 - hauteur, ETINCELLE)
        if relique:
            # L'éclat grandit d'un pixel en croix, puis monte doucement vers le haut de l'écran.
            rx, ry = PLACES[0][0] + 37, PLACES[0][1] + 13 - i * 2
            point(im, rx, ry, ECLAT)
            if i in (1, 2, 3):
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    point(im, rx + dx, ry + dy, ECLAT if i == 2 else ETINCELLE)
        images.append((f"reaction-{i}", im, 140))

    # 4. La vie reprend : le banc nage sur place, comme avant le départ.
    for i in range(4):
        images.append((f"reprise-{i}", tribu_au(fond(), nage, PLACES, i), 200))
    return images


def sequence_reduite(relique):
    """Mouvement réduit : le repère vide, puis le banc à sa place, une étincelle fixe (et l'éclat)."""
    nage = [lire(f"{TRIBU}-i0.png"), lire(f"{TRIBU}-i1.png")]
    vide = fond()
    retour = tribu_au(fond(), nage, PLACES, 0)
    for j, (x, y) in enumerate(PLACES):
        point(retour, x + 18 + j * 3, y + 2, ETINCELLE)
    if relique:
        point(retour, PLACES[0][0] + 37, PLACES[0][1] + 13, ECLAT)
    return [("vide", vide, 700), ("retour", retour, 1200), ("repos", tribu_au(fond(), nage, PLACES, 0), 900)]


def agrandir(im):
    return im.resize((im.width * ECHELLE, im.height * ECHELLE), Image.NEAREST)


def ecrire_gif(images, nom):
    trames = [agrandir(im).convert("RGB").convert("P", palette=Image.ADAPTIVE, colors=64) for _, im, _ in images]
    trames[0].save(os.path.join(SORTIE, nom), save_all=True, append_images=trames[1:],
                   duration=[d for _, _, d in images], loop=0, disposal=2)


def ecrire_planche(images, nom, colonnes=6):
    lignes = math.ceil(len(images) / colonnes)
    e = 2
    planche = Image.new("RGBA", (colonnes * (LARGEUR * e + 6) + 6, lignes * (HAUTEUR * e + 6) + 6), (10, 24, 32, 255))
    for i, (_, im, _) in enumerate(images):
        planche.alpha_composite(im.resize((LARGEUR * e, HAUTEUR * e), Image.NEAREST),
                                (6 + (i % colonnes) * (LARGEUR * e + 6), 6 + (i // colonnes) * (HAUTEUR * e + 6)))
    planche.save(os.path.join(SORTIE, nom))


def main():
    os.makedirs(SORTIE, exist_ok=True)
    for relique, suffixe in ((False, ""), (True, "-relique")):
        normale = sequence(relique)
        ecrire_gif(normale, f"retour{suffixe}.gif")
        ecrire_planche(normale, f"planche-retour{suffixe}.png")
        ecrire_gif(sequence_reduite(relique), f"retour{suffixe}-mouvement-reduit.gif")
        print(f"retour{suffixe} : {len(normale)} images, {sum(d for _, _, d in normale)} ms")


if __name__ == "__main__":
    main()
