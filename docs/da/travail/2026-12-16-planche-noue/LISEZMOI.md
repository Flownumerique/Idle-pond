# La Noue en monde continu — planche 4b (#190)

2026-12-16. Statut : **prototype à valider par l'auteur** (méthode hybride, Q32 ; roadmap J4,
étape 4b). Rien n'est intégré au jeu ; aucun sprite d'`Assets` n'a changé.

Fait à partir des **captures Unity réelles** de `main` (`outils/unity.sh captures`, cadrages
d'ensemble à l'échelle 1). Une seule chose est peinte par-dessus : la cavité candidate **N-4**,
le passage des loches ([fiches 4c](../../../etudes/2026-12-16-monde-continu-4c-fiches-noue.md)),
sur la paroi droite du creux 3, à la hauteur où nage leur banc. Régénérer :

```sh
outils/unity.sh captures
python -I outils/da/planche_noue.py Logs/captures docs/da/travail/2026-12-16-planche-noue
```

| Fichier | État (conception §3) | Ce que c'est |
|---|---|---|
| `01.png` | naissance | capture réelle : la surface, deux creux, le Chœur des vairons |
| `02.png` | N-4 **découverte** | illustration : une poche bouchée de vase en strates, une fente vers le puits, la vase qui s'en écoule. Aucun cadenas. |
| `03.png` | N-4 **débloquée** | illustration : la vase dégagée, la poche nageable, reliée au puits par un goulet ; graviers et éclats de Sève |
| `04.png` | développée | capture réelle de la Noue épanouie (bras de gauche, #30), N-4 ouverte |
| `05.png` | accès inférieur | capture réelle : la jonction juste après la percée, le Gour sous la Noue |
| `06.png` | vue d'ensemble | capture réelle, refuge réalisé (arche tenue, à droite du creux 5), N-4 ouverte |
| `planche-noue-4b.png` | — | les six, avec leurs légendes |

## Revue de l'auteur — 16 décembre 2026

**GO pour poursuivre la tranche 4b.** Les quatre questions ci-dessous ont reçu leur réponse ;
l'arbitrage complet est dans la [conception du monde continu, §10](../../../UI-UX-V2-MONDE-CONTINU.md).

1. Lisibilité : **validée avec retouches**. Retouches faites le même jour (02 et 03 régénérées) :
   la poche ouverte reprend la texture réelle de l'eau du puits et s'assombrit vers le fond et
   contre la paroi ; sol de vase et graviers, herbes de la Noue ; frange tramée vers la paroi ;
   une loche du banc y nage, tournée vers la sortie ; fermée, des particules de vase s'échappent
   de la fente dans le puits.
2. Obstacle : **la vase est conservée**, et chaque territoire aura le sien (table au §10).
3. Proximité : **validée** ; les prochaines cavités varient côtés, formes et tailles.
4. Goulet : **à conserver absolument**, assez large pour la circulation (élargi : 24 à 32 px du
   monde de haut, une loche en fait une douzaine). L'animation de dispersion de la vase relève de
   l'intégration (4f).

## Les questions posées

1. **N-4 se lit-elle** comme une cavité fermée (02) puis ouverte (03), sans cadenas ni flèche ?
2. **La vase** est-elle le bon obstacle pour une cavité des loches, ou faut-il un autre signe
   naturel (racines, roche) ?
3. **La cohabitation** avec le refuge (06) : deux cavités sur la même paroi droite, deux creux
   d'écart. Lisible, ou trop proche ?
4. **Le goulet** : la poche ouverte doit-elle se raccorder au puits par un passage visible (03),
   ou rester une alcôve ?

## Ce que la planche ne dit pas

- La forme, la taille et les couleurs de N-4 sont des **hypothèses de maquette** ; ses couleurs
  sont prises au décor existant, pas à une palette validée.
- L'état « soupçonnée » n'est pas montré : la fiche N-4 passe directement d'inconnue à découverte.
- L'état « développée » de N-4 est hors tranche.

## Observation pour la recette

La capture `portrait-voir-venir.png` (portrait rapproché, la Noue entière ouverte, juste avant la
percée) **ne montre pas la roche du Gour** sous le fond : l'eau descend jusqu'au bas du cadre. Le
ticket #34 demande que le bord à creuser reste à l'écran en portrait. C'est peut-être un effet du
cadrage de la capture ; à vérifier sur appareil (recette J1) avant d'en faire un correctif.
