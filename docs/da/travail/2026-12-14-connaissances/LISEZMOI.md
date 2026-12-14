# Les Connaissances qui poussent — prototype (choix E, #164)

2026-12-14. Statut : **prototype à valider par l'auteur** (méthode hybride, Q32). Rien n'est
intégré au jeu. Généré par `python -I outils/da/connaissances.py`.

Ce que demande la décision E : apprendre une connaissance fait grandir un organisme ramifié, avec
six ramifications et une croissance par nœud (nouvelle pousse, épaisseur, lueur). Son état se
déduit des connaissances acquises. Il faut un aperçu, une courte animation et une variante en
mouvement réduit. Le libellé reste « Connaissances » : rien ne s'achète, et l'ancien arbre payant
n'est pas repris.

Rien n'est inventé côté règles. Les branches, les rangs et la nature de chaque nœud (un chiffre ou
un verbe) sont lus dans `NoeudsTechnique.cs`. Les états montrés sont ceux des **parties de
recette** (graine 7, codes de sauvegarde décodés), sur le build b29ca6f.

| Fichier | Ce que c'est |
|---|---|
| `etats.png`, `etat-*.png` | l'organisme à chaque moment des parties de recette, de « rien » au fond, plus « tout appris » |
| `apercu.png` | l'aperçu : la prochaine pousse de chaque ramification, en pointillé |
| `pousse-drainage.gif`, `planche-pousse-drainage.png` | un nœud chiffré qui pousse (10 images, 2 s) |
| `pousse-galeries.gif`, `planche-pousse-galeries.png` | un nœud verbe (un automatisme) qui pousse et garde sa lueur |
| `pousse-*-mouvement-reduit.gif` | la variante sans mouvement : avant, extrémité claire, après |
| `croissance.gif` | une partie de recette entière, en accéléré (10,6 s) |

## Les règles du dessin

- **Six ramifications** partent d'un même pied, de gauche à droite : Creusement, Amélioration,
  Recrutement, Renaissance, Entretien, Construction. Chacune a cinq pousses, une par rang.
- **Une pousse par nœud appris.** Aux rangs 3 et 5, une brindille part vers l'extérieur : c'est
  ce qui la rend ramifiée, et pas seulement longue.
- **L'épaisseur** : une pousse s'épaissit quand d'autres poussent après elle. Le pied s'épaissit
  avec le total appris (de 1 à 4 pixels).
- **La lueur** : un nœud qui fait quelque chose à ta place (un verbe : Main sûre, Galeries
  connues, La file…) garde un point de lumière crème. Un nœud chiffré n'en a pas.
- **La teinte** n'est qu'au bout : un petit bouton de la couleur de la ramification, sur sa
  dernière pousse. Le corps garde une seule chair, sable rosé.
- **Construction** est inactive : elle reste un bourgeon fermé et gris, sans être comptée.

L'animation, en 2 s : l'extrémité s'éclaire, la pousse sort en environ 0,4 s, un petit éclat en
croix apparaît, puis elle se pose. Une seule par nœud appris, locale et non bloquante.

Ce que montrent les parties de recette : **Entretien ne pousse jamais**, parce que le simulateur
ne joue pas d'absences. Dans une vraie partie, elle poussera.

## Questions à l'auteur

1. **La forme** : te convient-elle (un organisme fin et ondulé, une seule chair, la teinte
   seulement au bout) ? Ou faut-il plus de masse dès le début ? Les premières vies montrent
   une tige presque nue.
2. **Construction** : faut-il garder le bourgeon fermé, ou ne rien montrer tant qu'elle est
   inactive ? Ne rien montrer, c'est cinq ramifications à l'écran.
3. **L'aperçu en pointillé** : faut-il le montrer toujours, seulement au toucher d'une
   ramification, ou jamais ? Il dit qu'une suite existe, sans dire laquelle.
4. **Où il vit** : en tête de Héros › Connaissances, au-dessus de la liste actuelle (le texte de
   chaque nœud reste lisible au toucher de sa pousse) ? Ou dans la mare, comme un élément du décor ?

Après validation : un `OrganismeDesConnaissances` dérivé de `Permanent.NoeudsTechnique`, sans
nouvelle donnée de sauvegarde. Il serait déclenché une fois par nœud appris (l'événement
d'apprentissage existe déjà), avec ses tests et la recette sur build.
