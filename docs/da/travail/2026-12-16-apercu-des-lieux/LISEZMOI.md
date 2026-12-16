# L'aperçu du lieu dans sa fiche d'Explorer — prototype (#41)

2026-12-16. Statut : **prototype à valider par l'auteur**. Rien n'est intégré au jeu, aucun code
d'interface n'a changé.

C'est ce qui reste de #41 : « l'aperçu illustré du lieu (coupe des creux ouverts), qui demande une
proposition visuelle à valider ». La planche répond aussi à la question 3 de la
[maquette Explorer 4e](../2026-12-16-explorer/LISEZMOI.md) : la coupe réelle est-elle lisible sur
390 px, ou faut-il une coupe simplifiée ?

```sh
outils/unity.sh captures
python -I outils/da/planche_apercu_lieux.py Logs/captures docs/da/travail/2026-12-16-apercu-des-lieux
```

| Fichier | Ce que montre l'image |
|---|---|
| `1-fiche-actuelle.png` | La fiche de la Noue aujourd'hui (Explorer, téléphone 390 px), sans aperçu. |
| `2-vue-reelle.png` | **A** : la scène d'ensemble de la Noue (capture Unity réelle), réduite sous l'en-tête. |
| `3-coupe-epanouie.png` | **B** : une coupe dessinée d'après l'état ; Noue épanouie, six creux, bras élargi, refuge tenu. |
| `4-coupe-debut.png` | **B** en début de vie : trois creux ouverts ; les loches, pas encore accueillies, en silhouette grise. |
| `planche-apercu-lieux.png` | Les quatre côte à côte, et les deux aperçus à leur taille réelle. |

La fiche vient d'une partie neuve, donc ses chiffres (1 / 6, 0 / 2) ne correspondent pas aux
aperçus : ils sont illustratifs.

## Ce que dessine la coupe B, et seulement cela

- Une seule colonne d'eau, de la surface au fond atteint, avec les rebords des paliers en
  alternance (revue Exploration : « repères continus, pas six aquariums séparés »).
- Le bras acquis, plus clair, et l'ancien bord laissé en pilier. Sa largeur suit les crans
  d'élargissement réellement achetés (0 à 3).
- Sous le fond, la roche en pointillé : ni faune, ni nom, ni ornement.
- Chaque tribu sur son creux, avec son sprite réel si elle est accueillie, en silhouette grise
  sinon (la carte dit déjà « banc inconnu »).
- Le héros au fond, avec l'anneau d'or de la maquette 4e. L'arche du refuge seulement si elle est
  découverte (affaissée en brun, tenue en or Sève).
- Les numéros des creux ouverts.

## Recommandation : B

- **A ne se lit pas.** À ~120 px CSS de haut, une tribu fait 3 à 4 pixels et les paliers se
  confondent. Pour l'agrandir, il faudrait une fiche deux fois plus haute.
- **A coûte aussi plus cher.** Il faudrait rendre la scène de chaque lieu dans une texture, alors
  que les lieux hors champ ne sont pas dessinés.
- **B se construit depuis l'état.** Il s'appuie sur la même projection pure que `LectureDeLaCarte`
  (creux ouverts, tribus, élargissement, refuge). Il se dessine en UI Toolkit (`painter2D`) et se
  teste comme les autres projections. Il vaut pour les six lieux sans nouvelle capture.
- **B peut devenir le composant commun** de la carte d'Explorer (maquette 4e) : la même coupe, sur
  tous les lieux atteints, avec les cavités.

## À juger

1. **A ou B** (ou B avec un autre style : plus pixel, plus proche des couleurs du décor) ?
2. **La hauteur** de l'aperçu : ~120 px CSS ici ; elle pousse la maîtrise sous la ligne de flottaison du volet.
3. **Toucher un creux** de l'aperçu y amène-t-il, comme une ligne de la carte (#28) ? La revue demande une « sélection directe d'un creux ».
4. **La silhouette grise** d'une tribu pas encore accueillie : la garder, ou ne rien dessiner ?
5. **Les numéros** des creux : utiles, ou du bruit ?
