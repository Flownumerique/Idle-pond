"""Lecture d'un fichier Aseprite (.aseprite / .ase), sans dépendance à Aseprite.

Ticket #61 : les sources de l'auteur restent intactes ; ce lecteur en tire des copies
de travail (PNG) pour les prévisualiser. Il couvre ce que les sources utilisent : profondeurs
RGBA, niveaux de gris et indexée, calques normaux (opacité, visibilité), cels brutes,
compressées ou liées. Les modes de fusion autres que « normal » sont lus comme « normal ».

Format : https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md
"""
import struct
import zlib
from dataclasses import dataclass, field

from PIL import Image

ENTETE = 0xA5E0
CADRE = 0xF1FA
CALQUE = 0x2004
CEL = 0x2005
PALETTE = 0x2019
PALETTE_ANCIENNE = 0x0004


@dataclass
class Calque:
    nom: str
    visible: bool
    opacite: int
    type: int  # 0 image, 1 groupe, 2 tilemap
    niveau: int


@dataclass
class Sprite:
    largeur: int
    hauteur: int
    profondeur: int
    transparent: int
    calques: list = field(default_factory=list)
    palette: dict = field(default_factory=dict)
    # Un cadre : liste de (index du calque, x, y, opacité, image RGBA).
    cadres: list = field(default_factory=list)
    durees: list = field(default_factory=list)


def _chaine(donnees, pos):
    (longueur,) = struct.unpack_from("<H", donnees, pos)
    pos += 2
    return donnees[pos:pos + longueur].decode("utf-8"), pos + longueur


def _pixels(sprite, largeur, hauteur, brut):
    image = Image.new("RGBA", (largeur, hauteur))
    if sprite.profondeur == 32:
        image = Image.frombytes("RGBA", (largeur, hauteur), brut[:largeur * hauteur * 4])
    elif sprite.profondeur == 16:
        gris = Image.frombytes("LA", (largeur, hauteur), brut[:largeur * hauteur * 2])
        image = gris.convert("RGBA")
    else:
        valeurs = []
        for i in range(largeur * hauteur):
            indice = brut[i]
            if indice == sprite.transparent:
                valeurs.append((0, 0, 0, 0))
            else:
                valeurs.append(sprite.palette.get(indice, (0, 0, 0, 255)))
        image.putdata(valeurs)
    return image


def lire(chemin):
    with open(chemin, "rb") as f:
        donnees = f.read()
    (taille, magique, nb_cadres, largeur, hauteur, profondeur, _drapeaux, _vitesse) = struct.unpack_from(
        "<IHHHHHIH", donnees, 0)
    if magique != ENTETE:
        raise ValueError(f"{chemin} : pas un fichier Aseprite")
    transparent = donnees[28]
    sprite = Sprite(largeur, hauteur, profondeur, transparent)
    pos = 128
    for _ in range(nb_cadres):
        (octets, magique_cadre, anciens, duree, _r, nouveaux) = struct.unpack_from("<IHHH2sI", donnees, pos)
        if magique_cadre != CADRE:
            raise ValueError(f"{chemin} : cadre illisible")
        nb_morceaux = nouveaux if nouveaux else anciens
        fin_cadre = pos + octets
        p = pos + 16
        cels = []
        for _ in range(nb_morceaux):
            (taille_morceau, type_morceau) = struct.unpack_from("<IH", donnees, p)
            corps = p + 6
            if type_morceau == CALQUE:
                (drapeaux, type_calque, niveau, _l, _h, _fusion, opacite) = struct.unpack_from("<HHHHHHB", donnees, corps)
                nom, _ = _chaine(donnees, corps + 16)
                sprite.calques.append(Calque(nom, bool(drapeaux & 1), opacite, type_calque, niveau))
            elif type_morceau == PALETTE:
                (_n, premier, dernier) = struct.unpack_from("<III", donnees, corps)
                q = corps + 20
                for indice in range(premier, dernier + 1):
                    (drapeau_nom, r, v, b, a) = struct.unpack_from("<HBBBB", donnees, q)
                    q += 6
                    if drapeau_nom & 1:
                        _, q = _chaine(donnees, q)
                    sprite.palette[indice] = (r, v, b, a)
            elif type_morceau == PALETTE_ANCIENNE and not sprite.palette:
                (paquets,) = struct.unpack_from("<H", donnees, corps)
                q = corps + 2
                indice = 0
                for _ in range(paquets):
                    saut, nombre = donnees[q], donnees[q + 1]
                    q += 2
                    indice += saut
                    nombre = nombre or 256
                    for _ in range(nombre):
                        r, v, b = donnees[q:q + 3]
                        q += 3
                        sprite.palette[indice] = (r, v, b, 255)
                        indice += 1
            elif type_morceau == CEL:
                (calque, x, y, opacite, type_cel) = struct.unpack_from("<HhhBH", donnees, corps)
                q = corps + 16
                if type_cel == 1:
                    (lie,) = struct.unpack_from("<H", donnees, q)
                    for (c, cx, cy, co, im) in sprite.cadres[lie]:
                        if c == calque:
                            cels.append((calque, cx, cy, opacite, im))
                elif type_cel in (0, 2):
                    (l, h) = struct.unpack_from("<HH", donnees, q)
                    brut = donnees[q + 4:corps + taille_morceau - 6]
                    if type_cel == 2:
                        brut = zlib.decompress(brut)
                    cels.append((calque, x, y, opacite, _pixels(sprite, l, h, brut)))
            p += taille_morceau
        sprite.cadres.append(cels)
        sprite.durees.append(duree)
        pos = fin_cadre
    return sprite


def calque_visible(sprite, indice):
    """Visible si lui et tous ses groupes parents le sont."""
    calque = sprite.calques[indice]
    if not calque.visible:
        return False
    niveau = calque.niveau
    for i in range(indice - 1, -1, -1):
        parent = sprite.calques[i]
        if parent.niveau < niveau:
            if not parent.visible:
                return False
            niveau = parent.niveau
            if niveau == 0:
                break
    return True


def composer(sprite, cadre=0):
    """Le cadre aplati, calques visibles empilés dans l'ordre, en fusion normale."""
    toile = Image.new("RGBA", (sprite.largeur, sprite.hauteur), (0, 0, 0, 0))
    for (indice, x, y, opacite, image) in sorted(sprite.cadres[cadre], key=lambda c: c[0]):
        calque = sprite.calques[indice]
        if calque.type != 0 or not calque_visible(sprite, indice):
            continue
        alpha = (opacite * calque.opacite) // 255
        if alpha < 255:
            canal = image.getchannel("A").point(lambda a: a * alpha // 255)
            image = image.copy()
            image.putalpha(canal)
        couche = Image.new("RGBA", toile.size, (0, 0, 0, 0))
        couche.paste(image, (x, y))
        toile = Image.alpha_composite(toile, couche)
    return toile
