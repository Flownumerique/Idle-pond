"""Ticket #61 : le lecteur Aseprite retrouve les emprises inventoriées par le catalogue.

    python -I outils/da/test_aseprite.py
"""
import hashlib
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import aseprite  # noqa: E402

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SOURCES = os.path.join(RACINE, "docs", "da", "sources", "2026-12-08")

# Canevas et emprise visible, tels que les relève docs/da/sources/2026-12-08/README.md.
INVENTAIRE = {
    "brochet1": ((128, 128), (99, 45)),
    "calmar": ((1200, 1200), (41, 49)),
    "crabe-a-pinces-chaudes": ((128, 128), (59, 53)),
    "crabe-des-baies": ((128, 128), (59, 53)),
    "grenouille-doree": ((128, 128), (46, 33)),
    "hippocampe": ((256, 256), (62, 98)),
    "poisson-clown": ((128, 128), (31, 21)),
    "raie-manta": ((128, 128), (55, 41)),
    "sardines-en-banc": ((128, 128), (119, 99)),
    "tortue": ((128, 128), (48, 26)),
}


class LecteurAseprite(unittest.TestCase):
    def test_emprises_du_catalogue(self):
        for nom, (canevas, emprise) in INVENTAIRE.items():
            chemin = os.path.join(SOURCES, nom + ".aseprite")
            avant = hashlib.sha256(open(chemin, "rb").read()).hexdigest()
            sprite = aseprite.lire(chemin)
            self.assertEqual((sprite.largeur, sprite.hauteur), canevas, nom)
            boite = aseprite.composer(sprite).getchannel("A").getbbox()
            self.assertEqual((boite[2] - boite[0], boite[3] - boite[1]), emprise, nom)
            self.assertEqual(hashlib.sha256(open(chemin, "rb").read()).hexdigest(), avant, nom + " : lecture seule")


if __name__ == "__main__":
    unittest.main()
