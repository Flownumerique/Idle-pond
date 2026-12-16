"""Les égarés du refuge — prototypes de travail (#133, validés dans leur principe le 2026-12-10).

    python -I outils/da/egares.py     # écrit Assets/IdlePond/Art/Faune/egare-*.png
                                      # et la planche de travail docs/da/travail/2026-12-10-egares/

Trois habitants d'ambiance, sous des noms de travail jamais affichés : le Lobé, la Feuille, le
Bossu. Dessinés au pixel comme la faune (`faune.py`), regard à droite, à l'échelle de la scène
de 360 px. Depuis le 2026-12-10 (« continue l'utilisation des assets »), ils entrent dans le jeu
comme faune d'ambiance PROVISOIRE (`Faune.EGARE_*`, `HabitantsDuRefuge`) : chaque bête dans un
cadre commun à ses images, posée en bas à gauche, comme la faune. Leurs couleurs sont dans
`RegistreDArt.FAUNE_DESSINEE`.

Contraintes de l'auteur :
- le Lobé s'inspire d'un jeune cœlacanthe, SANS la silhouette ni la palette définitives des
  Gardiens de la mer close (massifs, bleu-noir taché de nacre) : ici un petit corps juvénile,
  gris d'ardoise et vert-d'eau, grosse tête, grand œil, nageoires en moignons ;
- la Feuille est presque transparente mais doit rester visible sur les fonds du refuge : pas de
  demi-transparence (règle du pixel), un verre pâle cerné d'un trait froid, l'œil noir, une
  ligne de points d'argent ;
- le Bossu est attachant et maladroit, jamais caricatural : rond, gris-brun, un grand œil doux,
  de petites nageoires qui s'agitent pour rester au fond.
Aucune lumière, aucun éclat : ils ne sont d'aucune magie.

Arbitrage de l'auteur du 2026-12-16 (planche du refuge, point 2) :
- plus visibles sur téléphone : agrandis de 15 à 20 % (on dédouble quelques colonnes et lignes
  INTÉRIEURES du dessin, jamais le trait ni les pieds : `ETIREMENTS`), contour un peu éclairci
  (`k` et `s` de la table des couleurs), l'aspect désaturé gardé ;
- une fois le refuge aménagé, ils retrouvent LÉGÈREMENT leurs couleurs : une seconde série
  d'images « restauré » (`egare-*-restaure-i*.png`), la même palette tirée d'un cinquième environ vers UNE
  teinte douce de la bible par égaré (`TEINTES_RESTAUREES`) ; le jeu choisit la série selon l'état.
"""
import os
from PIL import Image, ImageDraw

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(RACINE, "Assets", "IdlePond", "Art", "Faune")
SORTIE = os.path.join(RACINE, "docs", "da", "travail", "2026-12-10-egares")
HEROS = os.path.join(RACINE, "Assets", "IdlePond", "Art", "Heros", "corps-s0-i0.png")

COULEURS = {
    # contour : celui de la faune (RegistreDArt.CONTOUR, #121C1A) éclairci d'un cran (2026-12-16),
    # pour se détacher du fond sombre de la cavité sur un petit écran
    "k": "#3A5250",
    # le Lobé : ardoise, ventre vert-d'eau, taches crème ; l'œil grand, juvénile
    "a": "#4E6470", "A": "#6F8C96", "v": "#9CC4B8", "c": "#E8E0C8", "e": "#0E1214", "E": "#F4F4EC",
    # la Feuille : verre pâle, trait froid, points d'argent
    "g": "#D6EEF0", "G": "#AFD6DC", "s": "#9CC2CE", "S": "#E8F6FF",
    # le Bossu : gris-brun, ventre clair, joue
    "b": "#7A6A5C", "B": "#9C8A78", "l": "#C8B8A0", "r": "#C89488",
}

# Regard à droite ; « . » est vide.
DESSINS = {
    # Le Lobé « marche » sur ses nageoires lobées : elles alternent, il pique du nez puis se reprend.
    "lobe": [
        [
            "......kkkkkk......",
            "....kkaAAAAAkk....",
            "..kkaaaAAAcAAEk...",
            ".kaaacaaaAAAAEek..",
            "kaaaaaaaacaAAeek..",
            ".kaavvvvvvvvvvk...",
            "..kkvvvvvvvvkk....",
            "....kAk..kAk......",
            "....kk....kk......",
        ],
        [
            "......kkkkkk......",
            "....kkaAAAAAkk....",
            "..kkaaaAAAcAAEk...",
            ".kaaacaaaAAAAEek..",
            "kaaaaaaaacaAAeek..",
            ".kaavvvvvvvvvvk...",
            "..kkvvvvvvvvkk....",
            "...kAk....kAk.....",
            "...kk......kk.....",
        ],
        # Il pique du nez, puis se reprend.
        [
            ".......kkkkk......",
            ".....kkaAAAAkk....",
            "...kkaaaAAAcAkk...",
            "..kaaacaaaAAAAEk..",
            ".kaaaaaaacaAAAEek.",
            "kaavvvvvvvvvAAeek.",
            ".kkvvvvvvvvvvvk...",
            "....kAk..kAkkk....",
            "....kk....kk......",
        ],
    ],
    # La Feuille : une feuille de verre qui ondule et dérive, de travers.
    "feuille": [
        [
            "........sss.......",
            "....sssgggggsss...",
            "..ssgggSgSgSgggss.",
            ".sgggggggggggggEes",
            "..ssgggSgSgSgggss.",
            "....sssgggggsss...",
            "........sss.......",
        ],
        [
            ".......sss........",
            "...sssgggggsss....",
            ".ssgggSgSgSgggsss.",
            "sgggggggggggggggEe",
            ".ssggSgSgSgggggss.",
            "...sssgggggsssss..",
            ".......ssss.......",
        ],
    ],
    # Le Bossu : rond, la vessie le tire vers le haut ; ses petites nageoires battent pour
    # rester au fond. La remontée elle-même se joue en jeu (déplacement), pas dans le dessin.
    "bossu": [
        [
            ".....kkkkkkk.....",
            "...kkBBBBBBBkk...",
            "..kBBBBBBBBEEBk..",
            ".kbBBBBBBBBEeeBk.",
            "kbbbbBBBBBBEeerk.",
            "kbbbbbbbbbbbbbbk.",
            ".kbllllllllllbkk.",
            "..kllllllllllk...",
            "...kkkkkkkkkk....",
            ".....kBk.kBk.....",
        ],
        [
            ".....kkkkkkk.....",
            "...kkBBBBBBBkk...",
            "..kBBBBBBBBEEBk..",
            ".kbBBBBBBBBEeeBk.",
            "kbbbbBBBBBBEeerk.",
            "kbbbbbbbbbbbbbbk.",
            ".kbllllllllllbkk.",
            "..kllllllllllk...",
            "...kkkkkkkkkk....",
            "....kBk...kBk....",
        ],
        # Il cligne : le geste qui le rend attachant.
        [
            ".....kkkkkkk.....",
            "...kkBBBBBBBkk...",
            "..kBBBBBBBBBBBk..",
            ".kbBBBBBBBBkkkBk.",
            "kbbbbBBBBBBBBBrk.",
            "kbbbbbbbbbbbbbbk.",
            ".kbllllllllllbkk.",
            "..kllllllllllk...",
            "...kkkkkkkkkk....",
            ".....kBk.kBk.....",
        ],
    ],
}


# Agrandissement (2026-12-16) : colonnes et lignes intérieures dédoublées, les mêmes à chaque image.
# Lobé 18x9 -> 21x11, Feuille 18x7 -> 21x8, Bossu 17x10 -> 20x12 (de +14 à +22 %).
ETIREMENTS = {
    "lobe": ([3, 7, 10], [3, 5]),
    "feuille": ([5, 9, 12], [3]),
    "bossu": ([4, 7, 9], [3, 5]),
}

# Après l'aménagement : une teinte douce de la bible par égaré et la part dont la palette s'en
# approche. Les yeux (« e », « E ») ne changent pas.
TEINTES_RESTAUREES = {
    "lobe": ("#2FB8B0", 0.18),     # le vert-d'eau de la mare
    "feuille": ("#FFE070", 0.20),  # un reflet de Sève dans le verre
    "bossu": ("#E07040", 0.15),    # une chaleur de terre cuite
}
SANS_TEINTE = "eE"


def etire(grille, colonnes, lignes):
    sortie = []
    for y, ligne in enumerate(grille):
        ligne = "".join(c * (2 if x in colonnes else 1) for x, c in enumerate(ligne))
        sortie += [ligne] * (2 if y in lignes else 1)
    return sortie


for _nom, _grilles in list(DESSINS.items()):
    DESSINS[_nom] = [etire(g, *ETIREMENTS[_nom]) for g in _grilles]


def teinte(h, vers, part):
    a = [int(h[i:i + 2], 16) for i in (1, 3, 5)]
    b = [int(vers[i:i + 2], 16) for i in (1, 3, 5)]
    return "#%02X%02X%02X" % tuple(round(x + (y - x) * part) for x, y in zip(a, b))


def couleurs_restaurees(nom):
    vers, part = TEINTES_RESTAUREES[nom]
    return {c: (h if c in SANS_TEINTE else teinte(h, vers, part)) for c, h in COULEURS.items()}


def rgba(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


def image(grille, couleurs=None):
    couleurs = couleurs or COULEURS
    largeur = max(len(l) for l in grille)
    im = Image.new("RGBA", (largeur, len(grille)), (0, 0, 0, 0))
    px = im.load()
    for y, ligne in enumerate(grille):
        for x, c in enumerate(ligne):
            if c != ".":
                px[x, y] = rgba(couleurs[c])
    return im


def dans_son_cadre(grille, largeur, hauteur, couleurs=None):
    """Comme `faune.py` : posée en bas à gauche d'un cadre commun à toutes les images."""
    im = Image.new("RGBA", (largeur, hauteur), (0, 0, 0, 0))
    im.alpha_composite(image(grille, couleurs), (0, hauteur - len(grille)))
    return im


def fond_du_refuge(largeur, hauteur):
    """Un fond de travail : la cavité sous les racines (brun sombre, racines, sol de vase), pour
    juger la lisibilité. Ce n'est pas le décor du jeu."""
    im = Image.new("RGBA", (largeur, hauteur), (28, 34, 30, 255))
    d = ImageDraw.Draw(im)
    for y in range(hauteur):
        t = y / hauteur
        d.line([(0, y), (largeur, y)], fill=(int(24 + 14 * t), int(36 + 6 * t), int(34 - 4 * t), 255))
    d.rectangle([0, hauteur - 10, largeur, hauteur], fill=(52, 44, 32, 255))
    racine = (70, 52, 36, 255)
    for x0 in (14, 58, 103):
        for i in range(hauteur - 12):
            x = x0 + int(3 * ((i // 6) % 2))
            d.point((x, i), fill=racine)
            d.point((x + 1, i), fill=racine)
    # l'arche tenue : des racines entrelacées
    for a in range(0, 61):
        x = 30 + a
        y = 6 + int(((a - 30) / 30.0) ** 2 * 14)
        d.point((x, y), fill=racine); d.point((x, y + 1), fill=(90, 68, 44, 255))
    return im


def coller(fond, im, x, y):
    fond.alpha_composite(im, (x, y))


def main():
    os.makedirs(SORTIE, exist_ok=True)
    images = {nom: [image(g) for g in grilles] for nom, grilles in DESSINS.items()}
    cadres, palette = {}, set()
    for nom, grilles in DESSINS.items():
        largeur = max(len(l) for g in grilles for l in g)
        hauteur = max(len(g) for g in grilles)
        cadres["egare-" + nom] = cadres["egare-" + nom + "-restaure"] = [largeur, hauteur, len(grilles)]
        for i, g in enumerate(grilles):
            palette |= {"0x" + COULEURS[c][1:].upper() for l in g for c in l if c != "."}
            dans_son_cadre(g, largeur, hauteur).save(os.path.join(ART, f"egare-{nom}-i{i}.png"))
            teintees = couleurs_restaurees(nom)
            palette |= {"0x" + teintees[c][1:].upper() for l in g for c in l if c != "."}
            dans_son_cadre(g, largeur, hauteur, teintees).save(os.path.join(ART, f"egare-{nom}-restaure-i{i}.png"))
    print({"cadres": cadres, "palette": sorted(palette)})

    # La planche : chaque égaré sur le fond de travail, à côté de l'alevin (stade 0) pour
    # l'échelle ; en haut à ×1 (taille réelle à 360 px), en bas à ×6.
    L, H = 140, 64
    scene = fond_du_refuge(L, H)
    heros = Image.open(HEROS).convert("RGBA") if os.path.exists(HEROS) else None
    if heros is not None:
        coller(scene, heros, 96, 30)
    coller(scene, images["lobe"][0], 40, H - 10 - images["lobe"][0].height + 1)
    coller(scene, images["feuille"][0], 8, 24)
    coller(scene, images["bossu"][0], 68, 14)
    grand = scene.resize((L * 6, H * 6), Image.NEAREST)
    planche = Image.new("RGBA", (L * 6 + 40, H * 6 + H + 60), (18, 22, 40, 255))
    planche.alpha_composite(scene, (20, 20))
    planche.alpha_composite(grand, (20, H + 40))
    ImageDraw.Draw(planche).text((20 + L + 20, 20), "taille reelle (scene de 360 px), x6 dessous ; l'alevin pour l'echelle",
                                 fill=(220, 220, 230, 255))
    planche.save(os.path.join(SORTIE, "planche-des-egares.png"))

    # L'animation de travail : le Lobé va et vient, la Feuille dérive, le Bossu remonte
    # doucement puis redescend en battant des nageoires.
    trames = []
    for t in range(48):
        im = fond_du_refuge(L, H)
        if heros is not None:
            coller(im, heros, 96, 30)
        aller = t % 24 if (t // 24) % 2 == 0 else 23 - t % 24
        lobe = images["lobe"][(t // 4) % 3]
        if (t // 24) % 2: lobe = lobe.transpose(Image.FLIP_LEFT_RIGHT)
        coller(im, lobe, 28 + aller, H - 10 - lobe.height + 1)
        coller(im, images["feuille"][(t // 6) % 2], 6 + (t // 8) % 3, 24 + ((t // 12) % 2))
        hauteur_bossu = [0, 0, 1, 2, 3, 4, 5, 5, 4, 3, 2, 1][(t // 4) % 12]
        coller(im, images["bossu"][2 if t % 16 == 15 else (t // 3) % 2], 68, 14 - hauteur_bossu)
        trames.append(im.resize((L * 4, H * 4), Image.NEAREST).convert("P", palette=Image.ADAPTIVE))
    trames[0].save(os.path.join(SORTIE, "egares-anime.gif"), save_all=True, append_images=trames[1:],
                   duration=120, loop=0, disposal=2)


main()
