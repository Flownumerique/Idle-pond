# Planche des quatre éveils (#134)

`planche-des-eveils.png`, produite par `python3 outils/da/planche_eveils.py` à partir des
sprites provisoires d'`Art/Heros` (calques cumulés comme en jeu, ordre de rendu de
`HerosEnPixels`). **Statut : à valider** (Q31 : quatre éveils clairement distincts).

Constats à la lecture :

1. **Éveil I (runes) trop discret** : un pointillé turquoise sur le dos et un petit carré ;
   à taille réelle, il ne se distingue presque pas de l'éveil 0. Proposition : des runes
   plus lisibles sur le flanc (deux ou trois glyphes), toujours hors des nageoires.
2. **Voile du stade 2** : les rubans semblent tassés contre le bord gauche de leur toile,
   plus courts qu'aux stades 1 et 3. Probable défaut de cadrage du générateur (`heros.py`,
   `voile`) ; à vérifier en jeu.
3. Anneau (III) et aura (IV) se distinguent nettement ; l'aura en damier couvre beaucoup
   le corps au stade 3. À juger en mouvement (la scène l'anime).

## Reprise du 2026-12-10 (décision de l'auteur)

Seuils inchangés (1, 3, 6, 10). Les calques sont refaits par `outils/da/heros.py` (seuls les
fichiers `eveil/runes-*`, `voile-*` et `aura-*` changent ; corps et marques identiques à l'octet) :

- **I · runes** : deux glyphes (stades 0 et 1) ou trois (stades 2 et 3) sur le flanc, entre la
  queue et l'œil, au lieu de la ligne de points. Ils ne recouvrent jamais une marque de lieu
  (Noue, Gour, Aven, Fosse, Faille) ni le contour.
- **II · voile** : les rubans partent du bord de la nageoire caudale, à la hauteur de la queue
  (et non plus de sa seule pointe), et courent jusqu'au bord du cadre ; l'ondulation grandit
  avec le stade. Le stade 2 n'est plus tassé.
- **IV · aura** : une bande d'or qui épouse la silhouette (2 à 5 pixels selon le stade), dense
  contre le corps, clairsemée en s'éloignant. Elle reste derrière le corps : elle ne le couvre
  jamais.

`planche-des-combinaisons.png` : les mêmes éveils avec les cinq marques des lieux posées.
**Reste à vérifier dans Unity** : la mare au cadrage normal, et le portrait animé de la fiche
Héros (mêmes calques).
