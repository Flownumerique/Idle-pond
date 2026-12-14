# L'éclosion — prototype (#140, pour #44)

2026-12-14. Statut : **prototype à valider par l'auteur** (méthode hybride, Q32). Rien n'est
intégré au jeu ; aucun sprite d'`Assets` n'a changé.

Généré par `python -I outils/da/eclosion.py`, uniquement à partir des sprites **validés** du héros
(`Assets/IdlePond/Art/Heros/renouveau/` et `corps-s0`) et de leur palette : la silhouette du héros
ne change pas.

| Fichier | Ce que c'est |
|---|---|
| `avant.png` | la séquence actuelle : œuf, œuf fendu, deux images de larve, alevin |
| `eclosion.gif` | la séquence proposée, en boucle, ×6 |
| `planche-eclosion.png` | ses 27 images, dans l'ordre |
| `eclosion-mouvement-reduit.gif`, `planche-mouvement-reduit.png` | la variante sans mouvement |

## Ce qui change par rapport au jeu actuel

| Moment | Aujourd'hui | Proposé |
|---|---|---|
| L'œuf | tremble d'un pixel | pareil, de plus en plus vite (0,5 s puis 0,6 s) |
| La fêlure | un zigzag fin d'un coup, peu lisible à 25 px | elle **grandit en trois temps** depuis le centre, puis deux fêlures secondaires |
| L'ouverture | des éclats génériques | la **calotte se soulève**, l'intérieur sombre de la coupe se voit |
| La larve | deux images presque identiques | la **tête paraît** au bord de la coupe, puis la larve se déroule en **ondulant** (queue sinusoïdale) |
| La coquille | disparaît d'un coup | elle s'écarte et **se défait par trame** (aucune demi-transparence) |
| L'alevin | paraît dans un éclair | une **silhouette de lumière** (le crème de l'éveil), puis l'alevin, qui bat de la queue |

Durée : **4,4 s** (aujourd'hui 3,1 s). Passable comme aujourd'hui (le bilan s'affiche dessous).
Mouvement réduit : **quatre images tenues**, 2,9 s, sans tremblement ni déplacement.

## Questions à l'auteur

1. La séquence te convient-elle ? 4,4 s, ou faut-il viser ~3 s (en retirant le tremblement ou des
   images de larve) ?
2. La silhouette de lumière avant l'alevin : à garder, ou trop proche d'une « apparition » (le
   Codex écarte toute aura royale avant l'acte VIII) ?
3. Au refuge (#74), la même séquence, ou une variante (l'œuf posé sous l'arche) ?

Après validation : écrire les images dans `Assets/IdlePond/Art/Heros/renouveau/` (sources à
reprendre dans `heros.py` ou `eclosion.py`), étendre `CatalogueDArt` (Oeuf, fêlures, calotte,
coupe, larve en quatre images) et `HerosEnPixels.PhaseA`, puis la recette sur build.
