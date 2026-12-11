"""Tests du lecteur de relevés (télémétrie, 2026-12-02). Lancer : python -m unittest outils/test_releve.py"""
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import lire_releve  # noqa: E402

H = 3_600_000
T0 = 1_764_673_200_000


def paquet_d_exemple():
    journal = [
        {"t": T0, "jeu": 0, "type": "session", "raison": "lancement", "renaissances": 0, "creux": 1},
        {"t": T0 + 60_000, "jeu": 60, "type": "minute", "touchers": 0, "manaParSeconde": 1, "mana": 5,
         "contenance": 100, "creux": 1, "achatsAuto": 0, "niveauHeros": 1},
        {"t": T0 + 90_000, "jeu": 90, "type": "achat", "genre": "CreuxOuvert", "sujet": None, "valeur": 2, "manaRestant": 1},
        {"t": T0 + 120_000, "jeu": 120, "type": "minute", "touchers": 12, "manaParSeconde": 2, "mana": 9,
         "contenance": 100, "creux": 2, "achatsAuto": 3, "niveauHeros": 1, "tiroirs": {"Especes": 2, "Journal": 1}},
        {"t": T0 + 125_000, "jeu": 125, "type": "succes", "id": "a"},
        {"t": T0 + 245_000, "jeu": 245, "type": "succes", "id": "b"},
        {"t": T0 + 130_000, "jeu": 130, "type": "pleine"},
        {"t": T0 + 150_000, "jeu": 150, "type": "achat", "genre": "HerosGrandi", "sujet": None, "valeur": 2, "manaRestant": 0},
        {"t": T0 + 180_000, "jeu": 180, "type": "minute", "touchers": 30, "manaParSeconde": 3, "mana": 1,
         "contenance": 100, "creux": 2, "achatsAuto": 0, "niveauHeros": 2},
        {"t": T0 + 200_000, "jeu": 200, "type": "lieu", "id": "gour"},
        {"t": T0 + 210_000, "jeu": 210, "type": "pause", "raison": "pause", "dureeSession": 210},
        {"t": T0 + 3 * H, "jeu": 7410, "type": "absence", "absentes": 10_800, "creditees": 7_200, "plafond": 7_200, "succes": 1},
        {"t": T0 + 3 * H, "jeu": 7410, "type": "session", "raison": "retour", "renaissances": 0, "creux": 2},
        {"t": T0 + 3 * H + 1000, "jeu": 7411, "type": "renaissance", "renaissances": 1, "dureeSecondes": 7411},
        {"t": T0 + 3 * H + 2000, "jeu": 7412, "type": "ovni"},
        {"t": T0 + 3 * H + 3000, "jeu": 0, "type": "partie", "raison": "effacee"},
        {"t": T0 + 3 * H + 4000, "jeu": 1, "type": "achat", "genre": "CransMontes", "sujet": "vairon", "valeur": 1, "manaRestant": 0},
    ]
    return {"version": 1, "envoyeLe": T0 + 4 * H, "plateforme": "WebGLPlayer", "ecran": "1080x2400",
            "journal": journal, "telemetrieAncienne": [], "partie": None}


class LireReleveTests(unittest.TestCase):
    def test_le_resume_compte_les_sessions(self):
        self.assertIn("2 sessions", lire_releve.resumer(paquet_d_exemple()))

    def test_le_resume_dit_l_absence_creditee(self):
        self.assertIn("crédité 2,0 h sur 3,0 h", lire_releve.resumer(paquet_d_exemple()))

    def test_le_resume_dit_les_touchers_par_minute(self):
        self.assertIn("touchers par minute : médiane 12, pic 30", lire_releve.resumer(paquet_d_exemple()))

    def test_une_coupure_separe_deux_parties(self):
        resume = lire_releve.resumer(paquet_d_exemple())
        self.assertIn("Partie 1", resume)
        self.assertIn("Partie 2", resume)

    def test_le_resume_dit_les_lieux_les_achats_et_la_mare_pleine(self):
        resume = lire_releve.resumer(paquet_d_exemple())
        self.assertIn("gour", resume)
        self.assertIn("CreuxOuvert", resume)
        self.assertIn("achats des techniques : 3", resume)
        self.assertIn("mare pleine : 1 fois", resume)

    def test_le_resume_dit_chaque_vie(self):
        # #110 : la vie close par la renaissance, puis la vie en cours (après la coupure, une autre partie).
        resume = lire_releve.resumer(paquet_d_exemple())
        self.assertIn("vie 1 : 2,1 h de jeu ; achats 2 (techniques 3) ; touchers 42", resume)
        self.assertIn("navigations 3 (Especes 2, Journal 1)", resume)
        self.assertIn("premier achat après 1,5 min", resume)
        self.assertIn("2 succès ; écart médian entre succès 2 min", resume)
        self.assertIn("vie 1 (en cours)", resume)

    def test_les_minutes_en_csv(self):
        lignes = lire_releve.minutes_en_csv(paquet_d_exemple()).strip().splitlines()
        self.assertEqual(len(lignes), 4)
        self.assertTrue(lignes[0].startswith("t,"))

    def test_le_resume_dit_les_performances_mesurees(self):
        paquet = {"version": 1, "journal": [], "telemetrieAncienne": [], "partie": None,
                  "performances": {"images": 600, "secondes": 20, "imagesParSeconde": 30, "medianeMs": 33,
                                   "centile95Ms": 40, "centile99Ms": 60, "pireMs": 120, "saccades": 2,
                                   "memoireDebutOctets": 104857600, "memoireFinOctets": 115343360,
                                   "memoireMaxOctets": 125829120,
                                   "contexte": {"appareil": "Pixel", "ecran": "1080x2400", "energie": "oui"}}}
        resume = lire_releve.resumer(paquet)
        self.assertIn("Performances mesurées (Pixel, 1080x2400", resume)
        self.assertIn("95 % 40 ms", resume)
        self.assertIn("max 120", resume)

    def test_un_paquet_vide_se_resume_sans_erreur(self):
        resume = lire_releve.resumer({"version": 1, "journal": [], "telemetrieAncienne": [], "partie": None})
        self.assertIn("0 session", resume)


class ServirTests(unittest.TestCase):
    def test_les_fichiers_compresses_du_build_se_disent_gzip(self):
        import servir
        self.assertEqual(servir.en_tetes("Build/webgl.wasm.unityweb"),
                         {"Content-Encoding": "gzip", "Content-Type": "application/wasm"})
        self.assertEqual(servir.en_tetes("Build/webgl.framework.js.unityweb"),
                         {"Content-Encoding": "gzip", "Content-Type": "application/javascript"})
        self.assertEqual(servir.en_tetes("Build/webgl.data.unityweb"),
                         {"Content-Encoding": "gzip", "Content-Type": "application/octet-stream"})
        self.assertEqual(servir.en_tetes("index.html"), {})

    def test_un_nom_pris_se_suffixe(self):
        import tempfile
        from datetime import datetime
        import servir
        with tempfile.TemporaryDirectory() as dossier:
            quand = datetime(2026, 12, 2, 14, 5, 9)
            premier = servir.chemin_libre(dossier, quand)
            self.assertTrue(premier.endswith("releve-20261202-140509.json"))
            open(premier, "w").close()
            self.assertTrue(servir.chemin_libre(dossier, quand).endswith("releve-20261202-140509-2.json"))


if __name__ == "__main__":
    unittest.main()
