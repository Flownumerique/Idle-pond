# Galeries des loches, mesurées (#190, Q3)

**Lecture (simulé, pas observé).** Le temps jusqu'au fond ne bouge pas (10,4 h). Chaque vie descend d'environ un palier de plus,
l'Aven arrive plus tôt (2,7 h au lieu de 3,2 h). La vie 1 s'allonge (1,8 h au lieu de 1,2 h) : elle va deux paliers plus bas
avant de buter sur le mur. Dès la vie 3, passage et trois rangs se prennent dans la même minute.
Outil : `bash outils/unity.sh tests EditMode MesureDesGaleriesTests`.

Joueur de référence (14 vies, graine 1) : Souffle au mieux, bonus de lieu à 50 % du mana, expéditions. Galeries : Noue +25 % par rang (additif), 3 rangs, 1000 mana puis ×3 ; passage 1991 mana.

| Vie | Durée sans | Durée avec | Paliers sans | Paliers avec |
|---|---|---|---|---|
| 1 | 1.17 h | 1.77 h | 12 | 14 |
| 2 | 1.45 h | 1.23 h | 18 | 19 |
| 3 | 0.98 h | 0.95 h | 23 | 24 |
| 4 | 0.95 h | 0.75 h | 29 | 30 |
| 5 | 0.75 h | 0.75 h | 34 | 35 |
| 6 | 0.75 h | 0.90 h | 39 | 41 |
| 7 | 0.75 h | 0.75 h | 44 | 45 |
| 8 | 0.75 h | 0.85 h | 48 | 50 |
| 9 | 0.90 h | 0.75 h | 53 | 54 |
| 10 | 0.75 h | 0.75 h | 56 | 57 |
| 11 | 0.75 h | 0.75 h | 59 | 60 |
| 12 | 0.48 h | 0.18 h | 62 | 62 |
| 13 | 0.13 h | 0.13 h | 62 | 62 |
| 14 | 0.13 h | 0.13 h | 62 | 62 |

- Sans le passage : Gour 0.6 h · Aven 3.2 h · fond 10.4 h · total 10.7 h
- Avec : Gour 0.6 h · Aven 2.7 h · fond 10.4 h · total 10.7 h

Achats (cinq premières vies) :
- vie 1 : passage à 29 min
- vie 1 : galeries rang 1 à 32 min
- vie 1 : galeries rang 2 à 33 min
- vie 1 : galeries rang 3 à 34 min
- vie 2 : passage à 42 min
- vie 2 : galeries rang 2 à 42 min
- vie 2 : galeries rang 3 à 43 min
- vie 3 : passage à 21 min
- vie 3 : galeries rang 3 à 21 min
- vie 4 : passage à 6 min
- vie 4 : galeries rang 3 à 6 min
- vie 5 : passage à 2 min
- vie 5 : galeries rang 3 à 2 min
