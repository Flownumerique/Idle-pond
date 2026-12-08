"""Revue Expéditions : étude déterministe des rendements candidats (aucun effet sur le noyau).

    python -I outils/etudes/rendement_expeditions.py

K est le facteur du retour brut : retour = B × K, B = production de la tribu au départ × durée.
Compare le facteur fixe actuel (1,20) à trois modèles dans la plage souhaitée 0,95–1,25.
Exact (intégrales, sommes finies) : aucun tirage aléatoire, le résultat ne bouge pas.
"""
from fractions import Fraction as F

ACTUEL = F(6, 5)
BAS, HAUT = F(95, 100), F(125, 100)


def uniforme_continu():
    moyenne = (BAS + HAUT) / 2
    sous_un = (1 - BAS) / (HAUT - BAS)
    variance = (HAUT - BAS) ** 2 / 12
    return moyenne, sous_un, variance, "uniforme continu 0,95–1,25"


def uniforme_entier():
    valeurs = [F(k, 100) for k in range(95, 126)]
    n = len(valeurs)
    moyenne = sum(valeurs) / n
    sous_un = F(sum(1 for v in valeurs if v < 1), n)
    variance = sum((v - moyenne) ** 2 for v in valeurs) / n
    return moyenne, sous_un, variance, "entier 95..125 %, équiprobable"


def triangulaire(mode):
    """Densité triangulaire sur [BAS, HAUT], pointe en `mode` : pondérée vers les bons retours."""
    a, b, c = BAS, HAUT, mode
    moyenne = (a + b + c) / 3
    sous_un = (1 - a) ** 2 / ((b - a) * (c - a)) if 1 <= c else 1 - (b - 1) ** 2 / ((b - a) * (b - c))
    variance = (a * a + b * b + c * c - a * b - a * c - b * c) / 18
    return moyenne, sous_un, variance, f"triangulaire, pointe à {float(c):.2f}"


def ligne(moyenne, sous_un, variance, nom):
    ecart = float(variance) ** 0.5
    return (f"| {nom} | {float(moyenne):.4f} | {float(moyenne / ACTUEL - 1) * 100:+.2f} % | "
            f"{float(sous_un) * 100:.2f} % | {ecart:.4f} |")


def main():
    print("| Modèle | Espérance de K | Écart au fixe 1,20 | P(K < 1) | Écart-type |")
    print("|---|---|---|---|---|")
    print(f"| fixe actuel | 1.2000 | +0.00 % | 0.00 % | 0.0000 |")
    for modele in (uniforme_continu(), uniforme_entier(), triangulaire(F(115, 100)), triangulaire(HAUT)):
        print(ligne(*modele))


if __name__ == "__main__":
    main()
