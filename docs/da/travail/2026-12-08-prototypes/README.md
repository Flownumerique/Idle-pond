# Prototypes du 8 décembre 2026 — corps (#63 phase A) et Noue élargie (#30/#42/#59)

Produits par `python -I outils/da/planches_prototypes.py`, qui lit les sprites **en place** sous
`Assets/` en lecture seule. **Rien n'est écrit sous `Assets/`** et rien n'est en jeu : ce sont des
pistes à valider sur planche. Tout ajout (ondes, ventre, pendeloques, ligne d'or, élargissement)
est une dérivation automatique, à redessiner à la main si la piste est retenue.

| Planche | Ce qu'elle propose |
|---|---|
| [planche-corps-phase-a.png](planche-corps-phase-a.png) | Les quatre associations de la phase A ([doc](../../../UI-UX-V2-CORPS-PHASE-A.md) §3) : l'onde du toucher qui s'élargit aux rangs 1, 4, 7, 10 ; le ventre qui se réchauffe avec le séjour ; les pendeloques — un emplacement par rang, occupé seulement par une relique réellement tenue ; les quatre tailles en place et une ligne d'or proposée entre les niveaux 16 et 255. |
| [planche-noue-elargie.png](planche-noue-elargie.png) | La bande de la Noue en place (576 px de décor) et élargie à 756 px : l'eau gagne 180 px entre les parois, qui restent. Les trois cadrages du lot 2 y sont tracés : de près (120 px), le lieu (360 px, vue principale), l'ensemble. |

## Lecture

- **Toucher** : l'onde se lit dès le rang 1 ; au rang 10 elle déborde l'alevin — à garder comme
  retour au toucher (quelques dixièmes de seconde), jamais comme calque permanent.
- **Porter** : la teinte se voit à partir du rang 7 ; la coupure horizontale de la dérivation est
  dure, un dessin à la main suivrait le ventre. Couleur seulement : la silhouette, c'est la taille.
- **Reliques** : vides tant que rien n'est tenu ; les icônes sont celles du dock des reliques
  (12 × 12). Quatre pendeloques au rang 4 alourdissent le stade 3 : à tester au stade 0.
- **Grandir** : la ligne d'or montre une progression sans changer de gabarit ni de seuil.
- **Noue élargie** : élargie, le lieu ne voit plus toute l'eau ; il suit l'alevin et l'ensemble
  recule. Bancs, constructions et magie des tribus restent à dessiner sur cette base (#59/#61).

## À valider par l'auteur

Associations corporelles définitives et seuils (arbitrage resté ouvert) ; largeur cible de la
Noue ; quelles pistes passent au dessin à la main (Aseprite), avant tout dépôt sous `Assets/`.
