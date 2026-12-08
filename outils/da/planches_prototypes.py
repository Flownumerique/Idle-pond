"""Planches de prototypes du 2026-12-08 (#63 phase A, #30/#42/#59 Noue élargie).

    python -I outils/da/planches_prototypes.py

Lit les sprites EN PLACE sous Assets/ (lecture seule) et écrit des planches de travail sous
docs/da/travail/2026-12-08-prototypes/. Rien n'est écrit sous Assets/ : ce sont des pistes à
valider sur planche, pas des dessins définitifs. Les ajouts (ondes, ventre, pendeloques, ligne,
élargissement) sont des dérivations automatiques, à redessiner à la main si retenues.
"""
import re
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

RACINE = Path(__file__).resolve().parents[2]
ART = RACINE / "Assets/IdlePond/Art"
SORTIE = RACINE / "docs/da/travail/2026-12-08-prototypes"
POLICE = RACINE / "Assets/IdlePond/Jeu/Polices/Nunito-Bold.ttf"
ICONES = RACINE / "Assets/IdlePond/Jeu/UI/Icones.cs"

FOND = (14, 22, 38, 255)
TEXTE = (226, 232, 240, 255)
DOUX = (148, 163, 184, 255)
ONDE = (170, 230, 255, 255)
OR = (240, 196, 90, 255)
CREUX = (60, 74, 98, 255)
ECHELLE = 4


def police(taille):
    return ImageFont.truetype(str(POLICE), taille)


def charger(chemin):
    return Image.open(ART / chemin).convert("RGBA")


def grille(nom):
    texte = ICONES.read_text(encoding="utf-8")
    m = re.search(nom + r" =\s*\{(.*?)\};", texte, re.S)
    return re.findall(r'"([.#]+)"', m.group(1))


def agrandir(im, k=ECHELLE):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


def opaques(im):
    return [(x, y) for y in range(im.height) for x in range(im.width) if im.getpixel((x, y))[3] > 0]


def cercle(px, cx, cy, r, couleur):
    """Un anneau d'un pixel (Bresenham), sans lissage."""
    x, y, d = r, 0, 1 - r
    while x >= y:
        for a, b in ((x, y), (y, x), (-y, x), (-x, y), (-x, -y), (-y, -x), (y, -x), (x, -y)):
            if 0 <= cx + a < px.width and 0 <= cy + b < px.height:
                px.putpixel((cx + a, cy + b), couleur)
        y += 1
        if d < 0:
            d += 2 * y + 1
        else:
            x -= 1
            d += 2 * (y - x) + 1


def heros(stade, marque=True):
    corps = charger(f"Heros/corps-s{stade}-i0.png")
    if marque:
        corps.alpha_composite(charger(f"Heros/marques/noue-s{stade}.png"))
    return corps


def toucher_plus_fort():
    """Prendre plus fort → l'interaction : l'onde du toucher s'élargit aux rangs 1, 4, 7, 10."""
    cases = []
    for rang, anneaux in ((0, 1), (1, 2), (4, 3), (7, 4), (10, 5)):
        corps = heros(2)
        cadre = Image.new("RGBA", (corps.width + 40, corps.height + 40), (0, 0, 0, 0))
        cadre.alpha_composite(corps, (20, 20))
        cx, cy = 20 + corps.width - 4, 20 + corps.height // 2
        for i in range(anneaux):
            cercle(cadre, cx, cy, 5 + 4 * i, ONDE if i % 2 == 0 else (120, 200, 240, 255))
        cases.append((f"rang {rang}", cadre))
    return "Prendre plus fort — l'onde du toucher (aucun calque permanent)", cases


def apprendre_a_porter():
    """Apprendre à porter → le ventre, plus chaud à chaque tiers du rang maximal."""
    cases = []
    for rang, part in ((0, 0.0), (4, 0.18), (7, 0.32), (10, 0.46)):
        corps = heros(3)
        pts = opaques(corps)
        haut = min(y for _, y in pts)
        bas = max(y for _, y in pts)
        seuil = bas - (bas - haut) * 0.38
        for x, y in pts:
            if y >= seuil:
                r, g, b, a = corps.getpixel((x, y))
                corps.putpixel((x, y), (int(r + (255 - r) * part), int(g + (176 - g) * part), int(b + (110 - b) * part), a))
        cases.append((f"rang {rang}", corps))
    return "Apprendre à porter — le ventre se réchauffe (couleur, pas silhouette)", cases


def garde_des_reliques():
    """Garde des reliques → un emplacement par rang ; seules les reliques tenues l'occupent."""
    icones = [grille(n) for n in ("RELIQUE_NOUE_1", "RELIQUE_NOUE_2", "RELIQUE_GOUR_1", "RELIQUE_GOUR_2")]
    cases = []
    for rang, tenues in ((0, 0), (1, 1), (2, 1), (4, 2), (4, 4)):
        corps = heros(3)
        cadre = Image.new("RGBA", (max(corps.width, 4 * 16), corps.height + 22), (0, 0, 0, 0))
        cadre.alpha_composite(corps, ((cadre.width - corps.width) // 2, 0))
        d = ImageDraw.Draw(cadre)
        depart = (cadre.width - rang * 16) // 2
        for i in range(rang):
            x0, y0 = depart + i * 16, corps.height + 6
            d.line((x0 + 7, corps.height - 6, x0 + 7, y0), fill=CREUX)
            if i < tenues:
                for gy, ligne in enumerate(icones[i]):
                    for gx, c in enumerate(ligne):
                        if c == "#":
                            cadre.putpixel((x0 + 1 + gx, y0 + gy), OR)
            else:
                d.rectangle((x0 + 1, y0, x0 + 13, y0 + 12), outline=CREUX)
        cases.append((f"rang {rang} · {tenues} tenue{'s' if tenues > 1 else ''}", cadre))
    return "Garde des reliques — pendeloques : vides tant qu'aucune relique n'est tenue", cases


def grandir():
    """Grandir → les quatre tailles en place, puis des détails dans la longue plage 16–255."""
    cases = [(f"stade {s}", heros(s)) for s in range(4)]
    for niveau, part in ((64, 0.35), (128, 0.7), (255, 1.0)):
        corps = heros(2)
        pts = opaques(corps)
        milieu = (min(y for _, y in pts) + max(y for _, y in pts)) // 2
        xs = sorted(x for x, y in pts if y == milieu)
        if xs:
            fin = xs[0] + int((xs[-1] - xs[0]) * 0.8 * part)
            for x in range(xs[0] + 3, fin, 2):
                corps.putpixel((x, milieu), OR)
        cases.append((f"niv. {niveau} (proposé)", corps))
    return "Grandir — tailles en place ; ligne d'or proposée entre 16 et 255", cases


def planche_corps():
    rangees = [toucher_plus_fort(), apprendre_a_porter(), garde_des_reliques(), grandir()]
    titre, sous = police(30), police(18)
    largeur = 60 + max(sum(agrandir(im).width + 40 for _, im in cases) for _, cases in rangees)
    hauteur = 90 + sum(60 + max(agrandir(im).height for _, im in cases) + 40 for _, cases in rangees) + 40
    planche = Image.new("RGBA", (largeur, hauteur), FOND)
    d = ImageDraw.Draw(planche)
    d.text((30, 20), "#63 phase A — prototypes du corps (pistes à valider, rien n'est en jeu)", font=titre, fill=TEXTE)
    y = 90
    for nom, cases in rangees:
        d.text((30, y), nom, font=sous, fill=OR)
        y += 34
        x = 30
        h = max(agrandir(im).height for _, im in cases)
        for libelle, im in cases:
            grand = agrandir(im)
            planche.alpha_composite(grand, (x, y + h - grand.height))
            d.text((x, y + h + 8), libelle, font=sous, fill=DOUX)
            x += grand.width + 40
        y += h + 66
    d.text((30, hauteur - 34), "Sprites en place (corps-s*-i0, marques noue-s*) ; ajouts dérivés par outils/da/planches_prototypes.py, ×4 sans lissage.",
           font=police(15), fill=DOUX)
    return planche


def bande_de_la_noue():
    """La bande de la Noue en place (576 px de décor), couches empilées dans l'ordre du dessin."""
    bande = Image.new("RGBA", (576, 84), (0, 0, 0, 0))
    eau = charger("Fonds/noue/eau-0.png")
    for x in range(0, 576, eau.width):
        bande.alpha_composite(eau, (x, 0))
    ambiance = charger("Fonds/noue/ambiance.png")
    for x in range(0, 576, ambiance.width):
        bande.alpha_composite(ambiance, (x, 0))
    bande.alpha_composite(charger("Fonds/noue/parois-0.png"))
    lit = charger("Fonds/noue/lit.png")
    for x in range(0, 576, lit.width):
        bande.alpha_composite(lit, (x, 84 - lit.height))
    return bande


def elargir(bande, ajout=180, coupe=300, motif=(170, 300)):
    """Dérivation automatique : l'eau s'élargit ENTRE les parois — un pan d'eau du milieu
    est répété à l'endroit de la coupe ; les parois et la berge restent. À redessiner."""
    gauche = bande.crop((0, 0, coupe, bande.height))
    droite = bande.crop((coupe, 0, bande.width, bande.height))
    pan = bande.crop((motif[0], 0, motif[1], bande.height))
    large = Image.new("RGBA", (bande.width + ajout, bande.height), (0, 0, 0, 0))
    large.alpha_composite(gauche)
    x = coupe
    while x < coupe + ajout:
        large.alpha_composite(pan.crop((0, 0, min(pan.width, coupe + ajout - x), bande.height)), (x, 0))
        x += pan.width
    large.alpha_composite(droite, (coupe + ajout, 0))
    return large


def cadres(im, decalage, couleurs):
    """Les trois cadrages : de près (120×92 autour de l'alevin), le lieu (360), l'ensemble (tout)."""
    d = ImageDraw.Draw(im)
    x_heros = 225 - (-108) + decalage
    d.rectangle((x_heros - 60, 0, x_heros + 60, im.height - 1), outline=couleurs[0])
    d.rectangle((108 + decalage, 1, 468 + decalage, im.height - 2), outline=couleurs[1])
    d.rectangle((0, 2, im.width - 1, im.height - 3), outline=couleurs[2])


def planche_noue():
    bande = bande_de_la_noue()
    large = elargir(bande)
    alevin = heros(3)
    titre, sous = police(30), police(18)
    k = 2
    largeur = 60 + large.width * k
    hauteur = 90 + 2 * (bande.height * k + 90) + 120
    planche = Image.new("RGBA", (largeur, hauteur), FOND)
    d = ImageDraw.Draw(planche)
    d.text((30, 20), "#30 #42 #59 — la Noue, habitat de référence : en place et élargie (piste)", font=titre, fill=TEXTE)
    couleurs = [(255, 120, 120, 255), (120, 220, 160, 255), (240, 196, 90, 255)]
    y = 90
    for nom, im in (("En place : 576 px de décor", bande), ("Élargie : 756 px, l'eau gagne 180 px entre les parois (pan répété, à redessiner)", large)):
        im = im.copy()
        im.alpha_composite(alevin, (225 + 108 - alevin.width // 2, 84 - alevin.height - 6))
        cadres(im, 0, couleurs)
        d.text((30, y), nom, font=sous, fill=OR)
        planche.alpha_composite(agrandir(im, k), (30, y + 30))
        y += bande.height * k + 90
    for i, (libelle, c) in enumerate(zip(("de près (120 px)", "le lieu (360 px, vue principale)", "l'ensemble"), couleurs)):
        d.rectangle((30 + i * 330, y, 50 + i * 330, y + 20), outline=c, width=3)
        d.text((60 + i * 330, y - 2), libelle, font=sous, fill=DOUX)
    d.text((30, y + 50), "Couches en place : eau-0, ambiance, parois-0, lit ; alevin stade 3 avec branchies. Élargie, le lieu (360) ne voit plus tout : il suit l'alevin, l'ensemble recule. ×2 sans lissage.",
           font=police(15), fill=DOUX)
    return planche


def main():
    SORTIE.mkdir(parents=True, exist_ok=True)
    planche_corps().save(SORTIE / "planche-corps-phase-a.png")
    planche_noue().save(SORTIE / "planche-noue-elargie.png")
    print("écrit :", *(p.name for p in sorted(SORTIE.glob("*.png"))))


if __name__ == "__main__":
    main()
