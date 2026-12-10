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
