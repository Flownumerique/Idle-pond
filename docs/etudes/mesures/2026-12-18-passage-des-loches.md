# Le passage des loches (N-4), mesuré — #190, étape 4d

Simulateur de référence, graine 7, 3 vies, refuge aménagé dès sa proposition. Prix = facteur × CoutBaseDuPalier(5) = facteur × 1990.7 mana, une fois par vie, sans effet en retour.

Temps en minutes depuis le début de la vie. « Retard » : écart à la partie qui n'achète jamais.

| Façon | Facteur | Prix | Vie | Découverte | Achat | Attente après découverte | Gour | Retard au Gour | Durée de la vie | Retard en fin de vie |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| jamais (témoin) | — | — | 1 | 22.0 | — | — | 27.0 | 0.0 | 188.0 | 0.0 |
| jamais (témoin) | — | — | 2 | 1.0 | — | — | 1.0 | 0.0 | 209.0 | 0.0 |
| jamais (témoin) | — | — | 3 | 1.0 | — | — | 1.0 | 0.0 | 227.0 | 0.0 |
| épargne dès la découverte | ×0.5 | 995 | 1 | 22.0 | 24.0 | 2.0 | 28.0 | 1.0 | 188.0 | 0.0 |
| épargne dès la découverte | ×0.5 | 995 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| épargne dès la découverte | ×0.5 | 995 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| épargne dès la découverte | ×1.0 | 1991 | 1 | 22.0 | 25.0 | 3.0 | 31.0 | 4.0 | 188.0 | 0.0 |
| épargne dès la découverte | ×1.0 | 1991 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| épargne dès la découverte | ×1.0 | 1991 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| épargne dès la découverte | ×2.0 | 3981 | 1 | 22.0 | 29.0 | 7.0 | 34.0 | 7.0 | 188.0 | 0.0 |
| épargne dès la découverte | ×2.0 | 3981 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| épargne dès la découverte | ×2.0 | 3981 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| dès que payable | ×0.5 | 995 | 1 | 22.0 | 24.0 | 2.0 | 28.0 | 1.0 | 188.0 | 0.0 |
| dès que payable | ×0.5 | 995 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| dès que payable | ×0.5 | 995 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| dès que payable | ×1.0 | 1991 | 1 | 22.0 | 25.0 | 3.0 | 28.0 | 1.0 | 188.0 | 0.0 |
| dès que payable | ×1.0 | 1991 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| dès que payable | ×1.0 | 1991 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| dès que payable | ×2.0 | 3981 | 1 | 22.0 | 27.0 | 5.0 | 27.0 | 0.0 | 188.0 | 0.0 |
| dès que payable | ×2.0 | 3981 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| dès que payable | ×2.0 | 3981 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×0.5 | 995 | 1 | 22.0 | 28.0 | 6.0 | 27.0 | 0.0 | 188.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×0.5 | 995 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×0.5 | 995 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×1.0 | 1991 | 1 | 22.0 | 28.0 | 6.0 | 27.0 | 0.0 | 188.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×1.0 | 1991 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×1.0 | 1991 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×2.0 | 3981 | 1 | 22.0 | 29.0 | 7.0 | 27.0 | 0.0 | 188.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×2.0 | 3981 | 2 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 209.0 | 0.0 |
| opportuniste (≤ 10 % du mana) | ×2.0 | 3981 | 3 | 1.0 | 1.0 | 0.0 | 1.0 | 0.0 | 227.0 | 0.0 |
