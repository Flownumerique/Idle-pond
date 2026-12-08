"""Ticket #61 : copies de travail et planches de contrôle des sources Aseprite de l'auteur.

    python -I outils/da/sources.py

Lit `docs/da/sources/2026-12-08/*.aseprite` sans les modifier (empreinte vérifiée avant et
après) et écrit dans `docs/da/travail/2026-12-08/` :

- `{nom}.png` : la copie aplatie, recadrée sur son emprise visible (calques « template » ôtés) ;
- `planche-echelle.png` : chaque source à l'échelle réelle de la scène (360 px), à côté des
  gabarits en place (troupe 39×27, représentant 94×58, héros adulte 97×62, grenouille-chantre
  actuelle 14×8) — pour voir ce qu'il faudra redessiner, pas réduire ;
- `planche-fonds.png` : chaque source posée sur la bande réelle de la Noue, du Gour et de
  l'Aven (×3) ;
- `planche-cadrages.png` : chaque source dans le lieu proposé, aux trois cadrages, à largeur
  d'écran constante ;
- `releve.json` : canevas, emprise, calques, couleurs, demi-transparence, empreinte de la source.

Rien n'est déposé sous Assets : l'import attend la validation de l'auteur (ticket #61).
"""
import hashlib
import json
import os
import sys
import unicodedata

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import aseprite  # noqa: E402

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SOURCES = os.path.join(RACINE, "docs", "da", "sources", "2026-12-08")
TRAVAIL = os.path.join(RACINE, "docs", "da", "travail", "2026-12-08")
ART = os.path.join(RACINE, "Assets", "IdlePond", "Art")
LARGEUR_SCENE = 360
BANDE = 84

# Le rôle proposé par le catalogue (non canonique tant que l'auteur ne l'a pas validé).
ROLES = {
    "grenouille-doree": ("P1", "faune d'ambiance — variante de la grenouille-chantre", "noue"),
    "brochet1": ("P1", "référence — Cour des Brochets (endormie)", "aven"),
    "tortue": ("P1", "concept — Carapaces (pas avant l'acte VIII)", "aven"),
    "sardines-en-banc": ("P1", "étude de banc (pas une tribu)", "noue"),
    "crabe-des-baies": ("P2", "faune candidate — crustacé bâtisseur", "noue"),
    "crabe-a-pinces-chaudes": ("P2", "concept — Faille/Braise", "gour"),
    "poisson-clown": ("P2", "référence marine à arbitrer", "gour"),
    "calmar": ("P2", "concept de profondeur à arbitrer", "aven"),
    "raie-manta": ("P2", "référence de profondeur à arbitrer", "aven"),
    "hippocampe": ("P2", "concept de profondeur à arbitrer", "aven"),
}

GABARITS = [
    ("troupe 39x27", os.path.join(ART, "Especes", "ombre-i0.png")),
    ("representant 94x58", os.path.join(ART, "Especes", "representants", "archer-i0.png")),
    ("heros adulte 97x62", os.path.join(ART, "Heros", "corps-s3-i0.png")),
    ("grenouille-chantre 14x8", os.path.join(ART, "Faune", "grenouille-i0.png")),
]


def empreinte(chemin):
    with open(chemin, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def copie_de_travail(chemin):
    sprite = aseprite.lire(chemin)
    for calque in sprite.calques:
        # Le calque « template » est un guide de dessin : jamais dans la copie.
        if "template" in calque.nom.lower():
            calque.visible = False
    image = aseprite.composer(sprite)
    boite = image.getchannel("A").getbbox()
    image = image.crop(boite)
    alpha = image.getchannel("A")
    demi = sum(1 for a in alpha.getdata() if 0 < a < 255)
    couleurs = sorted({p[:3] for p in image.getdata() if p[3] > 0})
    return sprite, image, {"canevas": [sprite.largeur, sprite.hauteur], "emprise": list(image.size),
                           "calques": [c.nom for c in sprite.calques], "demi_transparents": demi,
                           "couleurs": ["#%02X%02X%02X" % c for c in couleurs]}


def bande(lieu):
    dossier = os.path.join(ART, "Fonds", lieu)
    toile = Image.new("RGBA", (LARGEUR_SCENE, BANDE), (0, 0, 0, 255))
    eau = Image.open(os.path.join(dossier, "eau-0.png")).convert("RGBA")
    for x in range(0, LARGEUR_SCENE, eau.width):
        toile.alpha_composite(eau, (x, 0))
    ambiance = os.path.join(dossier, "ambiance.png")
    if os.path.exists(ambiance):
        toile.alpha_composite(Image.open(ambiance).convert("RGBA").crop((0, 0, LARGEUR_SCENE, BANDE)))
    return toile


def grossir(image, facteur):
    return image.resize((image.width * facteur, image.height * facteur), Image.NEAREST)


def planche_echelle(copies):
    facteur = 3
    marge = 12
    elements = [(nom, image) for nom, image in copies] + [
        (titre, Image.open(chemin).convert("RGBA")) for titre, chemin in GABARITS]
    largeur = sum(i.width for _, i in elements) + marge * (len(elements) + 1)
    hauteur = max(i.height for _, i in elements) + 30
    toile = Image.new("RGBA", (largeur, hauteur), (18, 28, 26, 255))
    dessin = ImageDraw.Draw(toile)
    x = marge
    for rang, (nom, image) in enumerate(elements):
        toile.alpha_composite(image, (x, hauteur - image.height - 4))
        # La police par défaut n'a pas d'accents : l'étiquette passe en ASCII, sur deux rangs.
        texte = unicodedata.normalize("NFKD", nom).encode("ascii", "ignore").decode()
        dessin.text((x, 2 + 10 * (rang % 2)), texte, fill=(230, 240, 235, 255))
        x += image.width + marge
    # La bande fait 84 px : une ligne pour la voir.
    dessin.line([(0, hauteur - 4 - BANDE), (largeur, hauteur - 4 - BANDE)], fill=(255, 224, 112, 255))
    return grossir(toile, facteur)


def posee(nom, image, lieu, largeur=LARGEUR_SCENE):
    """La source au centre d'une bande réelle du lieu ; ce qui dépasse la bande est coupé."""
    fond = bande(lieu).crop((0, 0, largeur, BANDE))
    x = (largeur - image.width) // 2
    y = (BANDE - image.height) // 2
    fond.alpha_composite(image, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))
    return fond


def planche_fonds(copies):
    """Une ligne par source, une colonne par lieu (Noue, Gour, Aven), au ×3."""
    lieux, f, l = ["noue", "gour", "aven"], 3, 140
    toile = Image.new("RGBA", ((l * f + 8) * len(lieux) + 8, (BANDE * f + 8) * len(copies) + 8), (12, 18, 18, 255))
    for j, (nom, image) in enumerate(copies):
        for i, lieu in enumerate(lieux):
            toile.alpha_composite(grossir(posee(nom, image, lieu, l), f), (8 + i * (l * f + 8), 8 + j * (BANDE * f + 8)))
    return toile


def planche_cadrages(copies):
    """
    Les trois cadrages, à largeur d'écran constante (720 px) : toute la scène (360 px, ×2),
    un cadrage moyen (240 px, ×3), un cadrage serré (180 px, ×4). Le lieu est celui proposé.
    """
    cadrages = [(360, 2), (240, 3), (180, 4)]
    hauteur_ligne = BANDE * 4 + 8
    toile = Image.new("RGBA", (3 * (720 + 8) + 8, hauteur_ligne * len(copies) + 8), (12, 18, 18, 255))
    for j, (nom, image) in enumerate(copies):
        scene = posee(nom, image, ROLES[nom][2])
        for i, (visible, facteur) in enumerate(cadrages):
            gauche = (LARGEUR_SCENE - visible) // 2
            vue = grossir(scene.crop((gauche, 0, gauche + visible, BANDE)), facteur)
            toile.alpha_composite(vue, (8 + i * (720 + 8), 8 + j * hauteur_ligne))
    return toile


def main():
    os.makedirs(TRAVAIL, exist_ok=True)
    fichiers = sorted(f for f in os.listdir(SOURCES) if f.endswith(".aseprite"))
    avant = {f: empreinte(os.path.join(SOURCES, f)) for f in fichiers}
    copies = []
    releve = {}
    for fichier in fichiers:
        nom = fichier[:-len(".aseprite")]
        _, image, infos = copie_de_travail(os.path.join(SOURCES, fichier))
        image.save(os.path.join(TRAVAIL, nom + ".png"))
        infos["priorite"], infos["role_propose"], infos["lieu_d_essai"] = ROLES[nom]
        infos["sha256_source"] = avant[fichier]
        releve[nom] = infos
        copies.append((nom, image))
    planche_echelle(copies).save(os.path.join(TRAVAIL, "planche-echelle.png"))
    planche_fonds(copies).save(os.path.join(TRAVAIL, "planche-fonds.png"))
    planche_cadrages(copies).save(os.path.join(TRAVAIL, "planche-cadrages.png"))
    with open(os.path.join(TRAVAIL, "releve.json"), "w", encoding="utf-8") as f:
        json.dump(releve, f, ensure_ascii=False, indent=2)
    apres = {f: empreinte(os.path.join(SOURCES, f)) for f in fichiers}
    if apres != avant:
        raise SystemExit("une source a changé : arrêt")
    print(f"{len(copies)} copies dans {os.path.relpath(TRAVAIL, RACINE)} ; sources intactes")


if __name__ == "__main__":
    main()
