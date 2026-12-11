"""La pierre — prototypes de travail (roadmap, phase 5 : « le dessin de la pierre »).

    python -I outils/da/pierre.py     # écrit la planche docs/da/travail/2026-12-11-pierre/

Rien n'entre dans le jeu : trois propositions à valider à l'œil par l'auteur avant toute
intégration (méthode hybride, ROADMAP §« Les ressources artistiques »).

Ce que disent le Codex et le GDD (§6.6) : une pierre élémentaire d'eau, RESTE D'UN ŒUF dont
un esprit est sorti ; elle ne produit rien, elle condense ; l'eau autour d'elle est PURE parce
que rien n'y vit. Deux étages sous la mer relique, dans le noir. La Saumure : nacre,
vert-de-gris, noir. Donc :
- autour de la pierre, aucune vie, aucun grain, aucune particule : l'eau est plus claire et
  plus vide que partout ailleurs ;
- la lumière vient de l'eau qui sort, pas d'un halo magique ; un éclair, jamais un néon ;
- la forme doit pouvoir se lire « reste d'œuf » sans le dire (Acte VII : on le comprend après).

Trois variantes, même chambre, même cadre (120 × 90 px, l'échelle de la scène de 360 px),
l'alevin de départ posé à côté pour l'échelle :
  A. la coque     — un grand éclat de coquille dressé, nacré dedans, sombre dehors ;
  B. le galet     — un ovoïde lisse, entier, fendu sur un flanc ; l'eau suinte de la fente ;
  C. le nid de sel — la pierre au creux d'une couronne de cristaux de sel, cerclée d'eau claire.
"""
import os
import random
from PIL import Image, ImageDraw, ImageFont

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SORTIE = os.path.join(RACINE, "docs", "da", "travail", "2026-12-11-pierre")
HEROS = os.path.join(RACINE, "Assets", "IdlePond", "Art", "Heros", "corps-s0-i0.png")

L, H = 120, 90
# La pierre, à droite du milieu : l'alevin reste à distance, à gauche.
CX = L // 2 + 16
NOIR = (8, 12, 14)
ROCHE = (22, 30, 32)
ROCHE_CLAIRE = (38, 50, 52)
VERT_DE_GRIS = (74, 110, 100)
NACRE = (214, 222, 216)
NACRE_ROSE = (226, 206, 208)
NACRE_BLEUE = (190, 214, 222)
COQUE = (52, 62, 66)
COQUE_CLAIRE = (86, 98, 100)
EAU_NOIRE = (10, 20, 26)
EAU_PURE = (34, 64, 76)
EAU_PURE_CLAIRE = (70, 118, 132)
FIL = (206, 236, 240)
SEL = (232, 236, 228)
SEL_OMBRE = (150, 160, 156)
CONTOUR = (18, 28, 26)


def chambre(graine):
    """La chambre : de la roche noire, un sol, et une eau qui s'éclaircit autour du centre."""
    im = Image.new("RGB", (L, H), EAU_NOIRE)
    px = im.load()
    cx, cy = CX, H - 30
    for y in range(H):
        for x in range(L):
            d = ((x - cx) ** 2 / 2.2 + (y - cy) ** 2) ** 0.5
            # L'eau pure : plus claire près de la pierre, en trois paliers nets (pas de dégradé lisse).
            if d < 22:
                px[x, y] = EAU_PURE_CLAIRE
            elif d < 34:
                px[x, y] = EAU_PURE
            elif d < 46 and (x + y) % 2 == 0:
                px[x, y] = EAU_PURE
    r = random.Random(graine)
    d = ImageDraw.Draw(im)
    # Les parois et la voûte : de la roche, irrégulière.
    for x in range(L):
        haut = 6 + int(4 * abs(((x * 7) % 23) - 11) / 11) + r.randint(0, 1)
        d.line([(x, 0), (x, haut)], fill=ROCHE)
        cote = 10 + r.randint(0, 2)
        if x < cote or x > L - 1 - cote:
            d.line([(x, 0), (x, H)], fill=ROCHE)
    # Le sol : de la roche plate, une arête claire.
    d.rectangle([0, H - 14, L, H], fill=ROCHE)
    for x in range(10, L - 10):
        if r.random() < 0.85:
            px[x, H - 14] = ROCHE_CLAIRE
    return im


def fil_d_eau(im, x0, y0, hauteur, graine, largeur=3):
    """L'eau qui sort : un filet de pixels pâles qui monte et se défait, sans particule autour."""
    px = im.load()
    r = random.Random(graine)
    for i in range(hauteur):
        y = y0 - i
        if y < 8:
            break
        ondule = int(round(1.2 * ((i // 4) % 3 - 1)))
        for k in range(largeur):
            if r.random() < 0.75 - i / (hauteur * 1.6):
                px[x0 + ondule + k - largeur // 2, y] = FIL


def coque(im):
    """A. Un grand éclat de coquille dressé : dehors sombre et rugueux, dedans nacré."""
    d = ImageDraw.Draw(im)
    cx, sol = CX, H - 14
    d.ellipse([cx - 20, sol - 44, cx + 20, sol + 10], fill=COQUE, outline=CONTOUR)
    d.ellipse([cx - 14, sol - 38, cx + 18, sol + 6], fill=NACRE)
    d.ellipse([cx - 10, sol - 32, cx + 14, sol + 2], fill=NACRE_BLEUE)
    d.ellipse([cx - 6, sol - 26, cx + 8, sol - 4], fill=NACRE_ROSE)
    # La cassure : le haut de la coquille manque, en dents. On ne repeint que la coquille :
    # au-dessus de la ligne brisée, chaque pixel reprend celui de la chambre vide.
    vide = chambre(0)
    dents = [(cx - 22, sol - 30), (cx - 14, sol - 40), (cx - 6, sol - 32), (cx + 2, sol - 42), (cx + 10, sol - 34), (cx + 22, sol - 40)]
    px, pv = im.load(), vide.load()
    for x in range(cx - 22, cx + 23):
        # La hauteur de la cassure en x, par interpolation entre les dents.
        for (x1, y1), (x2, y2) in zip(dents, dents[1:]):
            if x1 <= x <= x2:
                coupe = y1 + (y2 - y1) * (x - x1) / max(1, x2 - x1)
                break
        else:
            continue
        for y in range(sol - 46, int(coupe)):
            px[x, y] = pv[x, y]
    d.rectangle([cx - 22, sol + 1, cx + 22, sol + 12], fill=ROCHE)
    fil_d_eau(im, cx + 2, sol - 30, 40, 1)


def galet(im):
    """B. Un ovoïde lisse et entier, fendu sur un flanc : l'eau suinte de la fente."""
    d = ImageDraw.Draw(im)
    cx, sol = CX, H - 14
    d.ellipse([cx - 16, sol - 40, cx + 16, sol + 4], fill=COQUE_CLAIRE, outline=CONTOUR)
    d.ellipse([cx - 10, sol - 36, cx + 6, sol - 18], fill=(110, 124, 124))
    d.ellipse([cx - 8, sol - 34, cx - 2, sol - 28], fill=NACRE)
    # La fente : une ligne brisée nacrée, du flanc droit vers le haut.
    fente = [(cx + 12, sol - 6), (cx + 8, sol - 14), (cx + 10, sol - 20), (cx + 5, sol - 28), (cx + 6, sol - 34)]
    d.line(fente, fill=NACRE_BLEUE, width=2)
    d.line(fente, fill=FIL, width=1)
    d.rectangle([cx - 22, sol + 1, cx + 22, sol + 12], fill=ROCHE)
    fil_d_eau(im, cx + 6, sol - 36, 36, 2, largeur=2)


def nid(im):
    """C. La pierre au creux d'une couronne de cristaux de sel, cerclée d'eau claire."""
    d = ImageDraw.Draw(im)
    cx, sol = CX, H - 14
    # La couronne de sel, en aiguilles de part et d'autre.
    for i, (dx, h) in enumerate([(-28, 10), (-23, 16), (-18, 12), (-13, 18), (14, 17), (19, 12), (24, 15), (29, 9)]):
        x = cx + dx
        d.polygon([(x - 3, sol + 1), (x, sol - h), (x + 3, sol + 1)], fill=SEL if i % 2 == 0 else SEL_OMBRE, outline=CONTOUR)
    d.ellipse([cx - 12, sol - 26, cx + 12, sol + 2], fill=COQUE, outline=CONTOUR)
    d.ellipse([cx - 8, sol - 22, cx + 6, sol - 8], fill=VERT_DE_GRIS)
    d.ellipse([cx - 5, sol - 20, cx + 1, sol - 14], fill=NACRE)
    d.rectangle([cx - 32, sol + 1, cx + 32, sol + 12], fill=ROCHE)
    fil_d_eau(im, cx, sol - 26, 44, 3)


def avec_le_heros(im):
    """L'alevin de départ, à gauche, pour l'échelle : rien ne vit près de la pierre, il s'en tient à distance."""
    if not os.path.exists(HEROS):
        return im
    heros = Image.open(HEROS).convert("RGBA")
    heros = heros.crop(heros.getbbox())
    im = im.convert("RGBA")
    im.alpha_composite(heros, (14, H - 14 - heros.height - 24))
    return im.convert("RGB")


def main():
    os.makedirs(SORTIE, exist_ok=True)
    variantes = [("A — la coque", coque), ("B — le galet fendu", galet), ("C — le nid de sel", nid)]
    k = 4
    marge = 16
    titre = 28
    planche = Image.new("RGB", (len(variantes) * (L * k + marge) + marge, H * k + titre + 2 * marge), (12, 18, 20))
    d = ImageDraw.Draw(planche)
    try:
        police = ImageFont.truetype(os.path.join(RACINE, "Assets", "IdlePond", "Jeu", "Polices", "Nunito-Regular.ttf"), 20)
    except OSError:
        police = ImageFont.load_default()
    for i, (nom, dessiner) in enumerate(variantes):
        im = chambre(10 + i)
        dessiner(im)
        im = avec_le_heros(im)
        im.save(os.path.join(SORTIE, f"pierre-{'abc'[i]}.png"))
        x = marge + i * (L * k + marge)
        planche.paste(im.resize((L * k, H * k), Image.NEAREST), (x, marge + titre))
        d.text((x, marge), nom, fill=(230, 239, 234), font=police)
    planche.save(os.path.join(SORTIE, "planche-de-la-pierre.png"))
    print("écrit :", SORTIE)


if __name__ == "__main__":
    main()
