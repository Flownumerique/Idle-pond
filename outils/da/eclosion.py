"""Prototype de l'éclosion (#140, pour #44) : la séquence œuf → larve → alevin, image par image.

    python -I outils/da/eclosion.py            # écrit docs/da/travail/2026-12-14-eclosion/
    python -I outils/da/eclosion.py --assets   # validé le 2026-12-14 : écrit les images du jeu
                                               # dans Assets/IdlePond/Art/Heros/renouveau/

N'invente aucun dessin : il part des sprites VALIDÉS du héros (`Assets/IdlePond/Art/Heros/`,
écrits par heros.py) et de leur palette. Ce qu'il ajoute — la fêlure qui grandit, la coquille
qui s'ouvre, la larve qui ondule, la silhouette de lumière — se fait avec ces pixels-là.

Sans `--assets`, rien n'est écrit dans Assets : c'est la planche que l'auteur a validée (#140,
2026-12-14 : 4,4 s, silhouette de lumière brève gardée, variante sous l'arche du refuge — la même
séquence, posée ailleurs, ce que fait le jeu). Les durées des images sont recopiées dans
`SortieDeLOeuf.cs` : `--assets` les imprime.
"""
import math
import os
from PIL import Image

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HEROS = os.path.join(RACINE, "Assets", "IdlePond", "Art", "Heros")
SORTIE = os.path.join(RACINE, "docs", "da", "travail", "2026-12-14-eclosion")

CONTOUR = (74, 30, 12, 255)          # le contour du héros (heros.py)
CONTOUR_DOUX = (180, 109, 56, 255)   # celui de l'œuf et de la larve
INTERIEUR = (114, 40, 19, 255)       # l'ombre dans la coquille ouverte : un brun du corps (#722813, palette du héros)
LUMIERE = (255, 251, 234, 255)       # le crème de l'éveil (heros.py, teintes)
EAU = (18, 40, 52, 255)              # le fond des planches
LARGEUR, HAUTEUR = 48, 32            # la toile commune, assez grande pour l'œuf ouvert
ECHELLE = 6


def lire(nom):
    return Image.open(os.path.join(HEROS, nom)).convert("RGBA")


def toile():
    return Image.new("RGBA", (LARGEUR, HAUTEUR), (0, 0, 0, 0))


def poser(fond, im, x, y):
    fond.alpha_composite(im, (x, y))
    return fond


# ── La fêlure ────────────────────────────────────────────────────────────────────

def ligne_de_felure(oeuf):
    """La hauteur de la fêlure à chaque colonne : un zigzag au tiers haut de la coquille."""
    y0 = round(oeuf.height * 0.30)
    return {x: y0 + (0, 1, 2, 1)[x % 4] - (1 if abs(x - oeuf.width // 2) < 3 else 0) for x in range(oeuf.width)}


def fendre(oeuf, part):
    """La fêlure de `part` (0 à 1) de la largeur, partie du centre ; à 1, deux éclats en plus."""
    im = oeuf.copy(); px = im.load()
    ligne = ligne_de_felure(oeuf)
    centre, demi = oeuf.width // 2, max(1, round(part * oeuf.width / 2))
    for x in range(centre - demi, centre + demi + 1):
        y = ligne.get(x)
        if y is not None and 0 <= x < im.width and px[x, y][3]:
            px[x, y] = CONTOUR
    if part >= 1:
        # Deux fêlures secondaires qui descendent : la coquille ne tient plus.
        for x, y in ((centre - 5, ligne[centre - 5] + 1), (centre - 5, ligne[centre - 5] + 2),
                     (centre + 4, ligne[centre + 4] + 1), (centre + 5, ligne[centre + 4] + 2)):
            if px[x, y][3]: px[x, y] = CONTOUR
    return im


def couper(oeuf):
    """La calotte (au-dessus de la fêlure) et la coupe (en dessous), chacune bordée."""
    ligne = ligne_de_felure(oeuf)
    calotte, coupe = oeuf.copy(), oeuf.copy()
    pc, pb = calotte.load(), coupe.load()
    for x in range(oeuf.width):
        for y in range(oeuf.height):
            if y > ligne[x]: pc[x, y] = (0, 0, 0, 0)
            elif y < ligne[x]: pb[x, y] = (0, 0, 0, 0)
            else:
                pc[x, y] = CONTOUR if pc[x, y][3] else pc[x, y]
                pb[x, y] = CONTOUR if pb[x, y][3] else pb[x, y]
    # L'intérieur de la coupe se voit : une ombre juste sous le bord.
    for x in range(oeuf.width):
        y = ligne[x] + 1
        if 0 < y < oeuf.height and pb[x, y][3] and pb[x, y] != CONTOUR:
            pb[x, y] = INTERIEUR
    return calotte, coupe


# ── La larve qui ondule ──────────────────────────────────────────────────────────

def onduler(larve, phase, amplitude=1.6):
    """Chaque colonne de la queue (à gauche) descend d'une sinusoïde : plus loin, plus ample."""
    queue = round(larve.width * 0.55)
    im = Image.new("RGBA", (larve.width, larve.height + 4), (0, 0, 0, 0))
    src, dst = larve.load(), im.load()
    for x in range(larve.width):
        dy = 0
        if x < queue:
            poids = (queue - x) / queue
            dy = round(amplitude * poids * math.sin(phase + x * 0.45))
        for y in range(larve.height):
            if src[x, y][3]:
                dst[x, y + 2 + dy] = src[x, y]
    return im


# ── La silhouette de lumière ─────────────────────────────────────────────────────

def silhouette(im):
    """La forme de l'alevin, emplie de lumière, bordée du contour doux."""
    s = im.copy(); px = s.load()
    for x in range(s.width):
        for y in range(s.height):
            if px[x, y][3]:
                bord = any(not (0 <= x + dx < s.width and 0 <= y + dy < s.height) or not px[x + dx, y + dy][3]
                           for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                px[x, y] = CONTOUR_DOUX if bord else LUMIERE
    return s


BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def estomper(im, part):
    """Disparaître en pixel art : une trame ordonnée retire des pixels entiers, jamais de demi-teinte."""
    t = im.copy(); px = t.load()
    for x in range(t.width):
        for y in range(t.height):
            if px[x, y][3] and BAYER[y % 4][x % 4] >= part * 16:
                px[x, y] = (0, 0, 0, 0)
    return t


# ── La séquence ──────────────────────────────────────────────────────────────────

def sequence():
    oeuf, larves, alevin = lire("renouveau/oeuf.png"), [lire("renouveau/larve-i0.png")], lire("corps-s0-i0.png")
    alevin2 = lire("corps-s0-i1.png")
    ox, oy = (LARGEUR - oeuf.width) // 2, HAUTEUR - oeuf.height - 2
    calotte, coupe = couper(oeuf)
    larve = larves[0]
    ax, ay = (LARGEUR - alevin.width) // 2, (HAUTEUR - alevin.height) // 2

    images = []  # (nom, image, durée en ms)
    images.append(("oeuf", poser(toile(), oeuf, ox, oy), 500))
    # Il tremble d'un pixel, de plus en plus souvent (comme le code actuel).
    for i, d in enumerate((1, 0, 1, 0, -1, 0)):
        images.append((f"oeuf-tremble-{i}", poser(toile(), oeuf, ox + d, oy), 110 - 10 * i))
    for i, part in enumerate((0.25, 0.6, 1.0)):
        images.append((f"felure-{i + 1}", poser(toile(), fendre(oeuf, part), ox + (i % 2), oy), 220))
    # La calotte se soulève : l'intérieur de la coupe se voit.
    images.append(("ouverture", poser(poser(toile(), coupe, ox, oy), calotte, ox - 1, oy - 3), 240))
    # La larve sort de la coupe, tête d'abord : elle est plus longue que l'œuf (enroulée dedans),
    # on ne voit donc que sa tête au bord, puis elle se déroule, entière, là où l'alevin paraîtra.
    tete = larve.crop((round(larve.width * 0.62), 0, larve.width, larve.height))
    bord = ligne_de_felure(oeuf)[oeuf.width // 2]
    for i in range(3):
        im = toile()
        poser(im, calotte, ox - 1 - i, oy - 3 - i)
        poser(im, tete, ox + oeuf.width // 2 - 4 + i, oy + bord - 3 - i)
        poser(im, coupe, ox, oy)
        images.append((f"tete-{i}", im, 160))
    xf = (LARGEUR - larve.width) // 2
    for i in range(7):
        reste = max(0.0, 0.85 - i * 0.15)
        im = toile()
        poser(im, estomper(coupe, reste), ox, oy + 1 + i // 2)
        poser(im, estomper(calotte, reste), ox - 4 - i, oy - 6 - i // 2)
        poser(im, onduler(larve, i * 1.3), xf - 3 + i // 2, oy + 2)
        images.append((f"larve-{i}", im, 120))
    # La silhouette de lumière, puis l'alevin, qui bat de la queue.
    images.append(("lumiere", poser(toile(), silhouette(alevin), ax, ay), 160))
    images.append(("lumiere-alevin", poser(poser(toile(), alevin, ax, ay), estomper(silhouette(alevin), 0.5), ax, ay), 140))
    for i, a in enumerate((alevin, alevin2, alevin, alevin2)):
        images.append((f"alevin-{i}", poser(toile(), a, ax, ay), 220))
    return images


def sequence_reduite():
    """Mouvement réduit : quatre images tenues, sans tremblement ni déplacement."""
    oeuf, larve, alevin = lire("renouveau/oeuf.png"), lire("renouveau/larve-i0.png"), lire("corps-s0-i0.png")
    ox, oy = (LARGEUR - oeuf.width) // 2, HAUTEUR - oeuf.height - 2
    return [
        ("oeuf", poser(toile(), oeuf, ox, oy), 700),
        ("felure", poser(toile(), fendre(oeuf, 1.0), ox, oy), 600),
        ("larve", poser(toile(), larve, (LARGEUR - larve.width) // 2, oy + 6), 700),
        ("alevin", poser(toile(), alevin, (LARGEUR - alevin.width) // 2, (HAUTEUR - alevin.height) // 2), 900),
    ]


def agrandir(im):
    fond = Image.new("RGBA", im.size, EAU)
    fond.alpha_composite(im)
    return fond.resize((im.width * ECHELLE, im.height * ECHELLE), Image.NEAREST)


def ecrire_gif(images, nom):
    trames = [agrandir(im).convert("RGB").convert("P", palette=Image.ADAPTIVE, colors=64) for _, im, _ in images]
    trames[0].save(os.path.join(SORTIE, nom), save_all=True, append_images=trames[1:],
                   duration=[d for _, _, d in images], loop=0, disposal=2)


def ecrire_planche(images, nom, colonnes=8):
    lignes = math.ceil(len(images) / colonnes)
    case_l, case_h = LARGEUR * 4 + 8, HAUTEUR * 4 + 8
    planche = Image.new("RGBA", (colonnes * case_l + 8, lignes * case_h + 8), (10, 24, 32, 255))
    for i, (_, im, _) in enumerate(images):
        fond = Image.new("RGBA", im.size, EAU); fond.alpha_composite(im)
        g = fond.resize((LARGEUR * 4, HAUTEUR * 4), Image.NEAREST)
        planche.alpha_composite(g, (8 + (i % colonnes) * case_l, 8 + (i // colonnes) * case_h))
    planche.save(os.path.join(SORTIE, nom))


def ecrire_les_images_du_jeu():
    """Chaque image de la séquence, sur la toile commune transparente : `sortie-iNN.png` et
    `sortie-reduite-iN.png`. Les durées s'impriment pour `SortieDeLOeuf.cs`."""
    import sys
    for nom, images in (("sortie", sequence()), ("sortie-reduite", sequence_reduite())):
        for i, (_, im, _) in enumerate(images):
            im.save(os.path.join(HEROS, "renouveau", f"{nom}-i{i:02d}.png" if nom == "sortie" else f"{nom}-i{i}.png"))
        print(nom, len(images), "images :", ", ".join(str(d) for _, _, d in images))


def main():
    import sys
    if "--assets" in sys.argv:
        ecrire_les_images_du_jeu()
        return
    os.makedirs(SORTIE, exist_ok=True)
    normale, reduite = sequence(), sequence_reduite()
    ecrire_gif(normale, "eclosion.gif")
    ecrire_gif(reduite, "eclosion-mouvement-reduit.gif")
    ecrire_planche(normale, "planche-eclosion.png")
    ecrire_planche(reduite, "planche-mouvement-reduit.png", colonnes=4)
    total = sum(d for _, _, d in normale)
    print(f"{len(normale)} images, {total} ms ; mouvement réduit : {sum(d for _, _, d in reduite)} ms")


if __name__ == "__main__":
    main()
