"""Revue Expéditions : étude des rendements candidats (aucun effet sur le noyau).

    python -I outils/etudes/rendement_expeditions.py

K est le facteur du retour brut : retour = B × K, B = production de la tribu au départ × durée.
Partie 1, exacte (fractions) : le facteur fixe actuel (1,20) contre trois modèles 0,95–1,25.
Partie 2, déterministe : la règle de tirage proposée, rejouée avec le PRNG du noyau (portage
de `Noyau/Nombres/Prng.cs`, mulberry32) sur un balayage fixe de graines — aucun hasard ici
non plus : le résultat ne bouge pas d'une exécution à l'autre.
"""
from fractions import Fraction as F

ACTUEL = F(6, 5)
BAS, HAUT = F(95, 100), F(125, 100)
CHANCE_DE_RELIQUE = 0.30  # Constantes.CHANCES_DE_RELIQUE, inchangées
SEL_DU_RENDEMENT = 0x52454E44  # proposition : « REND », un flux à part qui n'avance pas l'état
M = 2 ** 32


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
    gain = float(moyenne - 1) * 100
    return (f"| {nom} | {float(moyenne):.4f} | {float(moyenne / ACTUEL - 1) * 100:+.2f} % | "
            f"{gain:+.1f} % de B | {float(sous_un) * 100:.2f} % | {ecart:.4f} |")


def tirer(graine):
    """Prng.Tirer, à l'identique : (valeur dans [0, 1[, graine suivante)."""
    graine = (graine + 0x6D2B79F5) % M
    x = graine
    x = ((x ^ (x >> 15)) * (x | 1)) % M
    x ^= (x + ((x ^ (x >> 7)) * (x | 61)) % M) % M
    return (x ^ (x >> 14)) / M, graine


def rendement_au_depart(graine):
    """Règle proposée : un entier de 95 à 125 %, lu sur la graine du départ salée, SANS avancer
    l'état du PRNG. Les reliques gardent leurs tirages, dans le même ordre, à l'arrivée."""
    valeur, _ = tirer(graine ^ SEL_DU_RENDEMENT)
    return 95 + min(int(valeur * 31), 30)


def verifier_la_regle(n=200_000):
    comptes = [0] * 31
    reliques_bas = tirages_bas = reliques_haut = tirages_haut = 0
    graine = 0x1234ABCD
    for _ in range(n):
        r = rendement_au_depart(graine)
        comptes[r - 95] += 1
        # À l'arrivée, la relique se tire sur la MÊME graine, comme aujourd'hui.
        valeur, graine_suivante = tirer(graine)
        relique = valeur < CHANCE_DE_RELIQUE
        if r < 100:
            tirages_bas += 1
            reliques_bas += relique
        elif r >= 115:
            tirages_haut += 1
            reliques_haut += relique
        graine = graine_suivante
    moyenne = sum((95 + i) * c for i, c in enumerate(comptes)) / n
    attendu = n / 31
    khi2 = sum((c - attendu) ** 2 / attendu for c in comptes)
    print(f"- {n} départs successifs, graine de départ 0x1234ABCD (balayage fixe).")
    print(f"- Rendement moyen observé : {moyenne:.3f} % (attendu 110).")
    print(f"- Rendements de 95 à 99 % : {sum(comptes[:5]) / n * 100:.2f} % des départs (attendu 16,13 %).")
    print(f"- Écart à l'équiprobable : χ² = {khi2:.1f} pour 30 degrés de liberté (≈ 30 si uniforme ; < 50,9 au seuil 1 %).")
    print(f"- Relique quand le rendement est < 100 % : {reliques_bas / tirages_bas * 100:.2f} % ; "
          f"quand il est ≥ 115 % : {reliques_haut / tirages_haut * 100:.2f} % (les deux ≈ 30 % : indépendants).")
    print(f"- Effectifs extrêmes : 95 % → {comptes[0]}, 125 % → {comptes[30]} (attendu ≈ {attendu:.0f}).")


def main():
    print("## Partie 1 — modèles (exact)\n")
    print("| Modèle | Espérance de K | Écart au fixe 1,20 | Avantage moyen sur rester | P(K < 1) | Écart-type |")
    print("|---|---|---|---|---|---|")
    print("| fixe actuel | 1.2000 | +0.00 % | +20.0 % de B | 0.00 % | 0.0000 |")
    for modele in (uniforme_continu(), uniforme_entier(), triangulaire(F(115, 100)), triangulaire(HAUT)):
        print(ligne(*modele))
    print("\n## Partie 2 — la règle de tirage proposée, rejouée (déterministe)\n")
    verifier_la_regle()


if __name__ == "__main__":
    main()
