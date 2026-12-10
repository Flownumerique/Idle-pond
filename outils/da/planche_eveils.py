"""Planche de comparaison des quatre éveils du héros (#134, décision Q31).

Lignes : éveil 0 (aucun) à IV (runes, voile, anneau et étoiles, aura), cumulés comme en jeu.
Colonnes : les quatre stades de taille. Les calques sont ceux d'`Art/Heros/eveil`, posés dans
l'ordre de rendu de `HerosEnPixels` (aura et anneau derrière le corps, voile, runes devant).
Usage : python3 outils/da/planche_eveils.py [eveils.png [combinaisons.png]]
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

RACINE = Path(__file__).resolve().parents[2]
ART = RACINE / "Assets/IdlePond/Art/Heros"
MARGES = [12, 15, 21, 27]          # Gabarits.MARGES_D_EVEIL
ECHELLE = 4
FOND = (18, 22, 40, 255)
LIBELLES = ["aucun", "I · runes", "II · voile", "III · anneau", "IV · aura"]


def ouvrir(nom):
    chemin = ART / nom
    return Image.open(chemin).convert("RGBA") if chemin.exists() else None


MARQUES = ["noue", "gour", "aven", "fosse", "faille"]


def heros(stade, eveil, marques=()):
    m = MARGES[stade]
    corps = ouvrir(f"corps-s{stade}-i0.png")
    toile = Image.new("RGBA", (corps.width + 2 * m, corps.height + 2 * m), (0, 0, 0, 0))
    def poser(im, decale):
        if im is not None:
            toile.alpha_composite(im, (0, 0) if decale else (m, m))
    # Ordre de rendu : aura, anneau, rubans derrière ; corps ; runes ; étoiles devant.
    if eveil >= 4: poser(ouvrir(f"eveil/aura-s{stade}.png"), True)
    if eveil >= 3: poser(ouvrir(f"eveil/anneau-s{stade}.png"), True)
    if eveil >= 2: poser(ouvrir(f"eveil/voile-s{stade}-i0.png"), True)
    poser(corps, False)
    for marque in marques: poser(ouvrir(f"marques/{marque}-s{stade}.png"), False)  # MARQUES, entre corps et runes
    if eveil >= 1: poser(ouvrir(f"eveil/runes-s{stade}.png"), False)
    if eveil >= 3:
        etoile = ouvrir("eveil/etoile.png")
        if etoile is not None:
            toile.alpha_composite(etoile, (toile.width // 2 + m // 2, m // 3))
    return toile


def main(sortie, combinaisons=None):
    planche(sortie, [[heros(s, e) for s in range(4)] for e in range(5)], LIBELLES)
    if combinaisons:
        # Les combinaisons (#134, 2026-12-10) : toutes les marques des lieux traversés, sous chaque éveil.
        planche(combinaisons, [[heros(s, e, MARQUES) for s in range(4)] for e in range(5)],
                [l + " + 5 marques" for l in LIBELLES])


def planche(sortie, cases, libelles):
    largeur = max(c.width for ligne in cases for c in ligne) * ECHELLE
    hauteur = max(c.height for ligne in cases for c in ligne) * ECHELLE
    marge_gauche = 150
    planche = Image.new("RGBA", (marge_gauche + 4 * (largeur + 16), 40 + 5 * (hauteur + 16)), FOND)
    dessin = ImageDraw.Draw(planche)
    for s in range(4):
        dessin.text((marge_gauche + s * (largeur + 16) + largeur // 2 - 20, 12), f"stade {s}", fill=(220, 220, 230, 255))
    for e, ligne in enumerate(cases):
        y = 40 + e * (hauteur + 16)
        dessin.text((12, y + hauteur // 2), libelles[e], fill=(220, 220, 230, 255))
        for s, case in enumerate(ligne):
            grand = case.resize((case.width * ECHELLE, case.height * ECHELLE), Image.NEAREST)
            x = marge_gauche + s * (largeur + 16) + (largeur - grand.width) // 2
            planche.alpha_composite(grand, (x, y + (hauteur - grand.height) // 2))
    planche.save(sortie)
    print(sortie)


if __name__ == "__main__":
    dossier = RACINE / "docs/da/travail/2026-12-10-eveils"
    main(sys.argv[1] if len(sys.argv) > 1 else str(dossier / "planche-des-eveils.png"),
         sys.argv[2] if len(sys.argv) > 2 else str(dossier / "planche-des-combinaisons.png"))
