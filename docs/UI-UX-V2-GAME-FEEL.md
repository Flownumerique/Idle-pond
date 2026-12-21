# Game feel : la matrice événement → retour (#59)

> Statut : **état des lieux du 2026-12-10, relevé dans le code**, et répartition des
> sons d'interface de #136. Aucune constante économique n'est touchée. Les retours
> propres à chaque peuple (vague du Chœur, nid de la Garde…) attendent leurs sprites
> (#61) et restent à arbitrer avec la direction artistique.

## 1. Les trois intensités

`Jeu/IntensitesDeRetour.cs` est la table unique (guide UI/UX V2 §5) :

- **Courant** : un toucher, un achat ordinaire, un creux, l'eau qui se trouble. Discret, ne vibre jamais.
- **Seuil** : un seuil d'espèce, une tribu ralliée, le héros qui grandit, un nœud appris,
  un succès, une offrande, un aménagement, la première brasse.
- **Exceptionnel** : la percée vers un nouveau lieu, la renaissance.

Les tests (`IntensitesDeRetourTests`) gardent l'ordre : un retour plus fort ne sonne ni
ne vibre moins qu'un plus faible.

## 2. La matrice

| Événement | Intensité | Son de jeu | Son d'interface (#136) | Vibration | Visuel dans la mare |
|-----------|-----------|-----------|------------------------|-----------|---------------------|
| Toucher qui rapporte | Courant | `toucher` (± 2 demi-tons) | — | — | onde du toucher, à sa mesure (2026-12-14) : plus large selon son stade et Prendre plus fort (second cercle et étincelles, #63), teintée de sa dernière marque, un point de lumière par degré d'éveil qui monte (pas en mouvement réduit) ; rien de plus rapporté |
| Creux ordinaire | Courant | `roche` | — | — | roche qui cède |
| Première brasse (creux 1) | Seuil | `roche` | — | — | roche qui cède, plongée et caméra |
| Percée vers un lieu | Exceptionnel | `percee` | — | 60 ms | gerbe par la brèche |
| Crans montés (achat) | Courant | — | `ui-achat` | — |le prix payé s'envole du bouton (2026-12-21) |
| Bonus de lieu ou technique acheté | Courant | — | `ui-achat` | — |le prix payé s'envole du bouton (2026-12-21) |
| Amélioration de renaissance | Courant | — | `ui-achat` | — |le prix payé s'envole du bouton (2026-12-21) |
| Seuil d'espèce | Seuil | `seuil` | — (déjà sonné) | 25 ms | gerbe au centre du banc |
| Tribu ralliée | Seuil | `ralliement` | — (déjà sonné) | 40 ms | gerbe à l'habitat |
| Héros qui grandit | Seuil | — | `ui-important` | — | mue du héros (sprites) |
| Nœud appris | Seuil | — | `ui-important` | — | — |
| Succès | Seuil | — | `ui-important` | — | annonce |
| Offrande à la pierre | Seuil | — | `ui-important` | — | — |
| Aménagement du refuge | Seuil | — | `ui-important` | — | annonce |
| Eau troublée (85 %) | Courant | `trouble` | — | — | trouble au fond |
| Renaissance | Exceptionnel | `renaissance` (coupe les voix) | — | 90 ms | les gerbes s'effacent |
| Panneau ouvert, fermé, changé | — | — | `ui-ouverture`, `ui-fermeture`, `ui-selection` | — | — |
| Bouton indisponible touché | — | — | `ui-indisponible` | — | le bouton reste lisible |

Un geste **automatique** (la main sûre, la sonde) ne joue aucun son d'interface.
Un événement qui a déjà son son de jeu ne joue pas en plus un son d'interface.

## 3. Garde-fous en place

- **Limiteur des effets de jeu** : un même effet n'est rejoué qu'après 80 ms (trente
  creux d'un coup, un seul son de roche) ; quatre voix, le toucher se tait plutôt que de
  couper une cloche.
- **Rafale d'interface** : chaque son d'interface qui suit le précédent de moins de
  1,2 s joue un cran plus bas (× 0,8), jusqu'à 35 % ; rien sous 60 ms d'écart. Une pause
  rend le volume entier.
- **Volumes** : les sons d'interface passent par le canal des effets (volume et
  silence du menu Son), à 0,35 du volume des effets de jeu.
- **Mouvement réduit, économie d'énergie** : inchangés, les sons d'interface n'ajoutent
  aucune animation.

## 4. Ce qui reste (à arbitrer ou à dessiner)

1. ~~**Le héros qui grandit, un nœud appris** sont des retours *Seuil* sans vibration.~~
  **Tranché le 2026-12-10, appliqué** (`Vibrations.cs`) : le héros qui grandit vibre **25 ms** ;
  un **nouveau stade** de son corps (niveaux 4, 16, 256), transformation physique, **40 ms** ;
  percée 60 ms et renaissance 90 ms restent distinctes ; un achat ordinaire et un nœud appris ne
  vibrent pas. Un lot (achat ×10, Max) ne vibre qu'une fois, de sa durée la plus longue. Le
  réglage du joueur et l'appareil décident en dernier.
2. **Les retours propres à chaque peuple** au seuil et au ralliement : storyboards à faire
  avec les sources Aseprite approuvées (#61), sans lumière permanente.
3. **La recette** : rafales, achats répétés, seuil, descente, ralliement, renaissance,
  son coupé et mouvement réduit, mesurée avec l'outil de #52.
