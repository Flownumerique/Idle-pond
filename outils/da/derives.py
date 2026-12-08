"""Ticket #61 : dérivations à l'échelle de la scène des sources du 8 décembre 2026.

    python -I outils/da/derives.py

Redessinées au pixel (jamais réduites en lissant), dans le cadre du sprite qu'elles pourraient
relayer, avec la palette de la source. Écrit dans `docs/da/travail/2026-12-08/derives/` les
images et une planche de contrôle (source, dérivation, sprite en place, sur la bande réelle).
Rien n'est déposé sous Assets : l'import attend la validation de la planche par l'auteur.
"""
import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sources  # noqa: E402

RACINE = sources.RACINE
SORTIE = os.path.join(sources.TRAVAIL, "derives")

# La palette de la grenouille dorée, prise à la source (le contour orange, pas noir : c'est
# ce qui la distingue de la grenouille-chantre verte) ; ses taches noires passent au contour
# commun de la faune (#121C1A), comme le demandent les gabarits.
COULEURS = {
    "a": "#F69500",  # contour
    "b": "#F6EB00",  # peau
    "c": "#F6BE00",  # ombre de la peau
    "e": "#E8E824",  # gorge
    "f": "#FFFF24",  # reflet du dos et de la gorge gonflée
    "k": "#121C1A",  # taches et œil
}

# La silhouette de la grenouille-chantre en place (`outils/da/faune.py`, cadre 14×8), pour
# qu'elle puisse la relayer sans toucher au code : une variante, pas une autre bête. La source
# donne la robe — jaune vif, ombre orangée, contour orange — et les taches noires du dos.
GRENOUILLE_DOREE = [
    [
        "...aa...aa....",
        "..aka..aka....",
        ".afffaafffa...",
        "afbkfffbfkfa..",
        "abbbkbbbbbbba.",
        ".abceeeecbka..",
        "..aaaaaaaaa...",
        "..............",
    ],
    # Le chant : la gorge se gonfle, comme celle de la grenouille-chantre.
    [
        "...aa...aa....",
        "..aka..aka....",
        ".afffaafffa...",
        "afbkfffbfkfa..",
        "abbbkbbbbbbba.",
        ".abcfffffbka..",
        "..aaffeffaa...",
        "....aaaaa.....",
    ],
]


def image(grille):
    largeur, hauteur = len(grille[0]), len(grille)
    toile = Image.new("RGBA", (largeur, hauteur), (0, 0, 0, 0))
    for y, ligne in enumerate(grille):
        assert len(ligne) == largeur, ligne
        for x, c in enumerate(ligne):
            if c != ".":
                v = COULEURS[c]
                toile.putpixel((x, y), (int(v[1:3], 16), int(v[3:5], 16), int(v[5:7], 16), 255))
    return toile


def planche(nom, images, source, en_place):
    """Source à sa taille, dérivations, sprite en place, puis les dérivations sur la Noue (×1)."""
    f = 6
    fond = sources.bande("noue").crop((0, 0, 120, sources.BANDE))
    for i, im in enumerate(images + [en_place]):
        fond.alpha_composite(im, (14 + i * 30, 60))
    elements = [source] + images + [en_place]
    largeur = sum(e.width for e in elements) * f + 16 * (len(elements) + 1)
    hauteur = max(e.height for e in elements) * f + fond.height * 4 + 48
    toile = Image.new("RGBA", (max(largeur, fond.width * 4 + 32), hauteur), (18, 28, 26, 255))
    x = 16
    for e in elements:
        toile.alpha_composite(sources.grossir(e, f), (x, 16))
        x += e.width * f + 16
    toile.alpha_composite(sources.grossir(fond, 4), (16, max(e.height for e in elements) * f + 32))
    ImageDraw.Draw(toile).text((16, 2), "source | i0 | i1 (chant) | grenouille-chantre en place ; dessous : sur la Noue, x4", fill=(230, 240, 235, 255))
    toile.save(os.path.join(SORTIE, f"planche-{nom}.png"))


def main():
    os.makedirs(SORTIE, exist_ok=True)
    images = [image(g) for g in GRENOUILLE_DOREE]
    for i, im in enumerate(images):
        im.save(os.path.join(SORTIE, f"grenouille-doree-i{i}.png"))
    source = Image.open(os.path.join(sources.TRAVAIL, "grenouille-doree.png")).convert("RGBA")
    en_place = Image.open(os.path.join(sources.ART, "Faune", "grenouille-i0.png")).convert("RGBA")
    planche("grenouille-doree", images, source, en_place)
    print("dérivations écrites dans", os.path.relpath(SORTIE, RACINE))


if __name__ == "__main__":
    main()
