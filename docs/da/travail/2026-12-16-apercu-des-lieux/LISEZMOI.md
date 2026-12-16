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

## Arbitrage de l'auteur — 16 décembre 2026

**GO pour une variante B retravaillée en pixel art**, composant commun de la carte d'Explorer et des
fiches de territoire, qui évolue avec les découvertes, les agrandissements, les constructions et le
développement des peuples.

1. **Le style** : pixel art. Les couleurs de chaque territoire, des parois irrégulières et texturées,
   quelques éléments du décor, les vrais sprites des tribus, les cavités et les aménagements en
   miniature, le héros (son sprite) dans un anneau d'or.
2. **La hauteur** : masquée au volet réduit ; 120 px, repliable, à l'intermédiaire ; 160 à 180 px
   déployé. La maîtrise passe sous le titre, avant l'aperçu.
3. **La navigation** : toucher un creux ouvert y mène (caméra fluide, volet replié, aucune dépense) ;
   un creux fermé ne répond pas. Si les creux sont trop petits au doigt, le premier toucher agrandit.
4. **Les tribus** : creux inaccessible, rien ; tribu inconnue, silhouette sombre ; découverte et non
   accueillie, désaturée ; accueillie, en couleur ; développée, selon son évolution. Le héros ne cache
   pas une silhouette.
5. **Les numéros** : discrets à gauche, celui du creux visité en or, aucun sur un creux fermé.

## Ce qui est fait (PR suivante)

| Point | Dans le jeu |
|---|---|
| 1 | `Jeu/Scene/MiniatureDuLieu.cs` (pur, testé) peint le lieu d'après l'état, sur la vraie géométrie de la scène : parois de `Puits`, bras et pilier de la Noue élargie, corniches alternées, poche du passage des loches (vase, puis eau), arche du refuge (affaissée : un pilier, la cassure, la racine ; tenue : la voûte d'or Sève et sa lumière). Six teintes de territoire et un détail chacun : herbes et racines (Noue), galets (Gour), veines (Aven), glace (Fosse), fissures qui luisent (Faille), sel (Saumure). `Jeu/UI/ApercuDuLieu.cs` y pose les vrais sprites des tribus et du héros. |
| 2 | Volet compact : masquée. Intermédiaire : 330 px d'interface (≈ 120 px CSS), « Replier la carte ». Étendu et PC : 470 px (≈ 170 px CSS). La maîtrise est au-dessus. |
| 3 | `RacineDeLInterface.AllerAuCreux` : la caméra y va, le volet se replie, rien n'est dépensé. Un creux de moins de 60 px d'interface (≈ 22 px CSS) : le premier toucher passe le volet en étendu. |
| 4 | Silhouette sombre, teinte éteinte, couleur ; une troupe de 1 à 3 poissons selon le niveau, comme dans la scène. Le héros nage aux trois quarts de l'eau, la tribu au premier tiers. |
| 5 | Numéros en `xs` à gauche, l'observé en or. Les creux fermés ne sont pas dessinés : **une seule ligne de roche** sous les creux ouverts, pour ne pas dire combien il en reste (le Gour à trois creux sur douze tient ainsi dans la fiche). |

Captures du jeu (téléphone 390 px) : `jeu-explorer-noue-debut.png`,
`jeu-explorer-noue-epanouie.png`, `jeu-explorer-noue-epanouie-etendu.png`,
`jeu-explorer-gour.png`. Tests : `MiniatureDuLieuTests` (11), `FicheDeLieuJouableTests` (+2).

### Limites et points à voir

- **La teinte désaturée est approchée.** Les sprites ne sont pas lisibles en mémoire. Une tribu
  découverte mais pas accueillie est donc teintée en gris, sans vraie désaturation.
- **L'évolution d'une tribu se lit à la taille de sa troupe** (1 à 3 poissons), comme dans la scène.
  Il n'existe pas encore de sprite par stade d'évolution.
- **La carte d'Explorer (maquette 4e)** n'utilise pas encore ce composant. Il est prêt : il prend un
  lieu, un état et la bande observée.
- **Sur appareil** : vérifier au doigt le toucher d'un creux et le lien « Replier la carte » au format
  téléphone. Dans les tests automatiques, un toucher simulé sur un lien du volet ne déclenche pas son
  action au format téléphone. Les tests de la fiche tournent donc au format PC, comme les autres.
