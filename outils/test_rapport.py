"""Tests du rapport de recette. Lancer : python -m unittest outils/test_rapport.py"""
import os
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "recette"))

import rapport  # noqa: E402


def remplir(texte, appareil, resultats):
    """Remplit la colonne Résultat des lignes `resultats` ({n: (statut, remarque)}) de la section d'un appareil."""
    sortie, dans = [], False
    for ligne in texte.splitlines():
        if ligne.startswith("## "):
            dans = rapport.appareil_de(ligne[3:]) == appareil
        elif dans and ligne.startswith("|"):
            c = [x.strip() for x in ligne.strip().strip("|").split("|")]
            if c and c[0].isdigit() and int(c[0]) in resultats:
                s, r = resultats[int(c[0])]
                c[5], c[6] = s, r
                ligne = "| " + " | ".join(c) + " |"
        sortie.append(ligne)
    return "\n".join(sortie)


class RapportTests(unittest.TestCase):
    def test_la_grille_donne_les_81_lignes_et_les_tickets(self):
        grille = rapport.lignes_a_plat()
        self.assertEqual(sorted(grille), list(range(1, 82)))
        self.assertEqual(rapport.tickets_de(grille[42][4]), ["#28", "#41"])
        self.assertEqual(rapport.tickets_de(grille[80][4]), [])

    def test_le_modele_a_une_section_par_appareil_dans_l_ordre(self):
        t = rapport.modele("abc", "2026-12-16")
        i = [t.index(f"## {n}") for n in ("iPhone Safari", "PC Chromium", "iPad Safari")]
        self.assertEqual(i, sorted(i))
        self.assertIn("`abc`", t)
        self.assertEqual(sum(1 for l in t.splitlines() if l.startswith("| 81 |")), 4)

    def test_les_tickets_a_fermer_a_corriger_en_attente(self):
        t = rapport.modele("abc", "2026-12-16")
        grille = rapport.lignes_a_plat()
        # #48 : lignes 1 et 2 (E) ; #49 : lignes 3 à 8 ; #51 : 30 à 33 (R)
        t = remplir(t, "pc", {1: ("PASS", ""), 2: ("OK", "")})
        t = remplir(t, "iphone", {3: ("FAIL", "jauge fausse"), 30: ("PASS", ""), 31: ("PASS", ""), 32: ("PASS", ""), 33: ("PASS", "")})
        t = remplir(t, "pc", {1: ("PASS", ""), 2: ("OK", ""), 3: ("PASS", "")})
        tri = rapport.trier(rapport.lire_le_rapport(t), grille)
        self.assertEqual(tri["#48"]["etat"], "a_fermer")
        self.assertEqual(tri["#49"]["etat"], "a_corriger")
        self.assertEqual(tri["#51"]["etat"], "a_fermer")
        self.assertEqual(tri["#52"]["etat"], "en_attente")

    def test_une_ligne_reelle_passee_au_pc_seul_reste_partielle(self):
        t = rapport.modele("abc", "2026-12-16")
        grille = rapport.lignes_a_plat()
        t = remplir(t, "pc", {30: ("PASS", ""), 31: ("PASS", ""), 32: ("PASS", ""), 33: ("PASS", "")})
        tri = rapport.trier(rapport.lire_le_rapport(t), grille)
        self.assertEqual(tri["#51"]["etat"], "en_attente")
        self.assertIn("partiel", tri["#51"]["lignes"].values())

    def test_un_rapport_vide_ne_ferme_rien(self):
        tri = rapport.trier(rapport.lire_le_rapport(rapport.modele("abc", "2026-12-16")), rapport.lignes_a_plat())
        self.assertTrue(all(v["etat"] == "en_attente" for v in tri.values()))


if __name__ == "__main__":
    unittest.main()
