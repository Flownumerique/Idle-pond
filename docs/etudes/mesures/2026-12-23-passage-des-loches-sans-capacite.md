# Passage des loches (N-4), mesure refaite sans capacité — 23 décembre 2026

#190, étape 4d, après la PR #249 (capacité éteinte, creux ×4,5 dès le Gour). Même outil, sans changement :
`bash outils/unity.sh tests EditMode MesureDuPassageDesLochesTests`. L'« épargne bornée à la contenance » n'est plus bornée
(contenance infinie). Mesure **simulée**, pas observée.

**Lecture.** Le prix ne bouge pas (1 990,7 mana à ×1 : l'échelle de la Noue est inchangée). À ×1, l'achat retarde la percée
du Gour de 0 à 4 min en vie 1, de 0 à 2 min ensuite ; il est payable 1 à 6 min après la découverte. Les écarts de ±20 min
sur la **durée** de la vie 2 (dans un sens comme dans l'autre, et jusqu'à ×0,5) viennent de la règle du mur
(20 min sans creuser avant de renaître), pas du prix : ils n'ont rien d'un coût. La recommandation de 4d (×1, achat
unique, sans effet de production) tient.

# Le passage des loches (N-4), mesuré — #190, étape 4d

Simulateur de référence, graine 7, 3 vies, refuge aménagé dès sa proposition. Prix = facteur × CoutBaseDuPalier(5) = facteur × 1990.7 mana, une fois par vie, sans effet en retour.

Temps en minutes depuis le début de la vie. « Retard » : écart à la partie qui n'achète jamais.

| Façon | Facteur | Prix | Vie | Découverte | Achat | Attente après découverte | Gour | Retard au Gour | Durée de la vie | Retard en fin de vie |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| jamais (témoin) | — | — | 1 | 22.0 | — | — | 31.0 | 0.0 | 77.0 | 0.0 |
| jamais (témoin) | — | — | 2 | 4.0 | — | — | 7.0 | 0.0 | 52.0 | 0.0 |
| jamais (témoin) | — | — | 3 | 2.0 | — | — | 3.0 | 0.0 | 45.0 | 0.0 |
| épargne dès la découverte | ×0.5 | 995 | 1 | 22.0 | 24.0 | 2.0 | 32.0 | 1.0 | 78.0 | 1.0 |
| épargne dès la découverte | ×0.5 | 995 | 2 | 4.0 | 5.0 | 1.0 | 8.0 | 1.0 | 54.0 | 2.0 |
| épargne dès la découverte | ×0.5 | 995 | 3 | 2.0 | 2.0 | 0.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| épargne dès la découverte | ×1.0 | 1991 | 1 | 22.0 | 25.0 | 3.0 | 35.0 | 4.0 | 80.0 | 3.0 |
| épargne dès la découverte | ×1.0 | 1991 | 2 | 4.0 | 5.0 | 1.0 | 9.0 | 2.0 | 74.0 | 22.0 |
| épargne dès la découverte | ×1.0 | 1991 | 3 | 1.0 | 2.0 | 1.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| épargne dès la découverte | ×2.0 | 3981 | 1 | 22.0 | 29.0 | 7.0 | 38.0 | 7.0 | 84.0 | 7.0 |
| épargne dès la découverte | ×2.0 | 3981 | 2 | 4.0 | 7.0 | 3.0 | 10.0 | 3.0 | 55.0 | 3.0 |
| épargne dès la découverte | ×2.0 | 3981 | 3 | 2.0 | 2.0 | 0.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| dès que payable | ×0.5 | 995 | 1 | 22.0 | 24.0 | 2.0 | 32.0 | 1.0 | 78.0 | 1.0 |
| dès que payable | ×0.5 | 995 | 2 | 4.0 | 5.0 | 1.0 | 7.0 | 0.0 | 73.0 | 21.0 |
| dès que payable | ×0.5 | 995 | 3 | 1.0 | 2.0 | 1.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| dès que payable | ×1.0 | 1991 | 1 | 22.0 | 25.0 | 3.0 | 32.0 | 1.0 | 78.0 | 1.0 |
| dès que payable | ×1.0 | 1991 | 2 | 4.0 | 5.0 | 1.0 | 7.0 | 0.0 | 54.0 | 2.0 |
| dès que payable | ×1.0 | 1991 | 3 | 2.0 | 2.0 | 0.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| dès que payable | ×2.0 | 3981 | 1 | 22.0 | 27.0 | 5.0 | 31.0 | 0.0 | 78.0 | 1.0 |
| dès que payable | ×2.0 | 3981 | 2 | 4.0 | 5.0 | 1.0 | 8.0 | 1.0 | 71.0 | 19.0 |
| dès que payable | ×2.0 | 3981 | 3 | 1.0 | 2.0 | 1.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×0.5 | 995 | 1 | 22.0 | 28.0 | 6.0 | 31.0 | 0.0 | 77.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×0.5 | 995 | 2 | 4.0 | 6.0 | 2.0 | 7.0 | 0.0 | 70.0 | 18.0 |
| opportuniste (≤ 10 % du mana) | ×0.5 | 995 | 3 | 1.0 | 2.0 | 1.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×1.0 | 1991 | 1 | 22.0 | 28.0 | 6.0 | 31.0 | 0.0 | 77.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×1.0 | 1991 | 2 | 4.0 | 6.0 | 2.0 | 7.0 | 0.0 | 52.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×1.0 | 1991 | 3 | 2.0 | 3.0 | 1.0 | 3.0 | 0.0 | 45.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×2.0 | 3981 | 1 | 22.0 | 30.0 | 8.0 | 31.0 | 0.0 | 76.0 | -1.0 |
| opportuniste (≤ 10 % du mana) | ×2.0 | 3981 | 2 | 4.0 | 7.0 | 3.0 | 7.0 | 0.0 | 52.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×2.0 | 3981 | 3 | 2.0 | 3.0 | 1.0 | 3.0 | 0.0 | 45.0 | 0.0 |
