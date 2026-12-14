# Le retour d'expédition — prototype (#141, pour #43)

2026-12-14. Statut : **prototype à valider par l'auteur** (méthode hybride, Q32). Rien n'est
intégré au jeu. Généré par `python -I outils/da/retour_expedition.py`, à partir des sprites de
tribus du jeu (ici les Lamproies, dont le premier retour réussi vers le Gour découvre l'abri, #75).

| Fichier | Ce que c'est |
|---|---|
| `retour.gif`, `planche-retour.png` | le retour, sans relique (22 images, 3,2 s), ×4 |
| `retour-relique.gif`, `planche-retour-relique.png` | le même, quand une relique a vraiment été trouvée |
| `retour-mouvement-reduit.gif`, `retour-relique-mouvement-reduit.gif` | la variante sans mouvement |

## La séquence

1. **Le repère vide** (la tribu est partie) ; un petit sillage de bulles à gauche annonce le retour.
2. **Le banc entre** par le bord, en V lâche, et ralentit en rejoignant ses places.
3. **Une brève réaction** : le banc se resserre d'un pixel, quelques étincelles d'or pâle montent
   (le mana rendu, sans chiffre : le montant reste dans l'annonce #43).
4. **La vie reprend** : la tribu nage sur place comme avant le départ.

Avec relique : le premier poisson porte un **point d'éclat** (le crème de l'éveil), qui
s'illumine en croix à l'arrivée puis monte vers le haut de l'écran, là où l'annonce la nomme.
Sans relique trouvée, aucun éclat.

Mouvement réduit : le repère vide, puis le banc à sa place avec une étincelle fixe (et l'éclat).

Ce que la spec demande, et qui est respecté : une animation au plus par retour réel, locale et
non bloquante ; jamais de relique montrée si elle n'a pas été trouvée ; pas de second gain ; le
résultat chiffré reste dans l'interface.

## Questions à l'auteur

1. Le niveau de discrétion te convient-il (étincelles d'un pixel, pas d'éclair) ?
2. L'éclat de la relique, un seul pixel en croix : assez lisible sur téléphone, ou faut-il la
   breloque elle-même (celle des pendeloques du héros, #63) ?
3. Pendant le voyage, faut-il **retirer** la tribu de la mare (aujourd'hui elle reste visible
   alors qu'elle ne capte rien) ? Le départ serait alors l'animation inverse.

Après validation : un `RetourDExpedition` dans la scène, déclenché par l'annonce du retour (une
fois), avec les sprites de chaque tribu et la couleur de leur lieu ; puis la recette sur build.
