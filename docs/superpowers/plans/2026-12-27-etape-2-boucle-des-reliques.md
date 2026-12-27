# Étape 2 : la boucle des reliques en petit — plan d'implémentation

> À exécuter tâche par tâche. Une case cochée = fait et vérifié. Un commit par tâche, suite pure verte à chaque commit.

**But** : dans la Noue et le Gour, le joueur fouille, tient des reliques, choisit laquelle garder en renaissant, et nourrit
le corail avec les autres. À la fin de l'étape, on sait si cette boucle est amusante.

**Design** : `docs/superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md`, §5 et §11.
**Mesures** : `docs/etudes/2026-12-27-simulation-de-la-boucle-des-reliques.md`, quatrième simulation.
**Avant de commencer** : les suites Unity de l'étape 1 sont passées.

## Ce que le joueur vivra

| Moment simulé | Ce qui se passe |
|---|---|
| Vie 1, après l'ouverture du Gour | Une cavité se laisse fouiller. Il paie des travaux, le lieu se tait, une relique apparaît : ×2 sur toute la mare. |
| Première renaissance | Il garde sa relique, seule : elle s'éveille. |
| Vie 2 | Trois reliques, une seule place. Il en brise deux : premiers fragments, le corail prend une couleur nouvelle. |
| La percée vers l'Aven | La roche demande le galet chantant. L'écran le dit, et mène à la cavité. |
| Vies 3 à 5 | Il revient dans la Noue et le Gour pour les cavités 2 et 3, pendant qu'il descend. |
| Ensuite | Les reprises se font seules, il choisit chaque fois lesquelles garder. |

## À valider par l'auteur

**1. Le bonus de profondeur part en deux fois.** Tu as demandé sa suppression, livrée avec la boucle. Avec six cavités
seulement, le supprimer partout **rend le jeu impossible à finir** : la partie simulée reste au creux 35 après 47 h.
Proposition : il disparaît dans la Noue et le Gour, là où les reliques le remplacent. Plus bas, il reste, réduit de ×1,4
à **×1,35 par creux au-delà du 18e**, jusqu'à ce que l'étape 3 y pose ses propres cavités.

| Partie simulée jusqu'au dernier creux | Temps | Vies | Vies vides |
|---|---|---|---|
| Jeu actuel | 12,5 h | 15 | 0 |
| Six cavités, plus aucun bonus | jamais (creux 35) | 60 | 49 |
| **Six cavités, ×1,35 au-delà du creux 18** | **10,3 h** | 12 | 0 |
| … ×1,3 | 21,7 h | 27 | 9 |
| … ×1,4 | 8,8 h | 10 | 0 |

Le jeu ne ralentit donc pas encore dans son ensemble : c'est l'étape 3 qui le fera.

**2. Une seule source de reliques : la fouille.** Les expéditions gardent leur mana et ne rapportent plus de relique ; les
reliques du niveau 100 partent aussi. Celles de l'Aven à la Saumure dorment jusqu'à l'étape 3 (elles ne valaient au
mieux que ×1,9). Un joueur qui les a trouvées les garde dans sa vitrine.

**3. Les six cavités, leurs noms et leurs effets [appel].**

| Cavité | Relique | Effet |
|---|---|---|
| Noue 1 · le passage des loches (existe déjà) | le galet chantant | ×2 sur toute la mare ; ouvre la percée vers l'Aven |
| Noue 2 · les racines noyées | la plume de héron | toucher la mare fait avancer la fouille |
| Noue 3 · le berceau des nénuphars | la graine de nénuphar | ×2,5 sur toute la mare |
| Gour 1 · la veine de cristal | l'écaille de cristal | ×2 sur toute la mare (son rôle de voyage viendra à l'étape 4) |
| Gour 2 · le trou des lamproies | la dent de lamproie | les travaux du Gour comptent aussi pour la cavité fouillée dans la Noue |
| Gour 3 · la marmite de géant | la vasque de pierre | ×2,5 sur toute la mare |

Écart avec le design : l'écaille et le galet y sont sans force. La simulation leur en donne une, et le jeu en a besoin.

**4. Trois connaissances changent d'effet**, puisqu'elles relevaient le bonus de profondeur :

| Connaissance | Nouvel effet |
|---|---|
| Rentrer à l'heure | une fouille finie, la suivante que tu as choisie commence seule |
| Ce qui reste | chaque cavité connue commence la vie avec un rang de travaux |
| Coquille épaisse | les tribus de la Noue te rejoignent sans rien demander, dès que leur creux s'ouvre |

La proposition précédente pour *Coquille épaisse* (de quoi accueillir la première tribu de chaque lieu connu) est écartée :
le mana d'une tribu de la Fosse, donné à la naissance, paierait toute la Noue d'un coup.

## Règles

**Fouiller**
- Visible seulement quand le Gour a été ouvert une fois. Une cavité découverte le reste pour toujours.
- Découverte : cavité 1, une tribu du lieu accueillie et son creux ouvert ; cavité 2, toutes les tribus du lieu au
  niveau 50 ; cavité 3, une relique **de l'autre lieu** tenue.
- Travaux : cinq rangs par cavité et par vie. Le premier coûte un quart du prix du creux où en est la vie au moment de la
  découverte, chaque suivant ×4,5. Ce prix ne change plus.
- La fouille avance de 100 unités par rang et par seconde, sans rang elle n'avance pas. Elle demande 360 000 unités pour la
  cavité 1 de la Noue, ×2 et ×4 pour les cavités 2 et 3, ×1,2 dans le Gour : de 12 à 58 minutes à la première fois.
- Une fouille à la fois. Pendant qu'elle dure, les tribus du lieu ne donnent plus de mana. On peut l'arrêter ; ce qui est
  fait reste fait.
- La première fouille garde son avancée d'une vie à l'autre. Une reprise demande deux fois moins, et recommence à chaque vie.
- Une tribu d'un lieu fouillé ne part pas en expédition, et on ne fouille pas un lieu dont une tribu est en voyage : sinon le
  voyage rendrait le mana que la fouille doit coûter.
- La fouille avance aussi pendant l'absence, comme le reste de la mare.
- Terminée une fois, la cavité reste ouverte. Le passage des loches ne se referme plus.

**Garder ou briser**
- Dans l'œuf, **les plus fortes sont déjà cochées** ; le joueur change s'il veut. Aucun choix n'est interdit.
- Garder éveille : +50 % de la force par vie gardée, deux fois au plus. Briser remet l'éveil à zéro.
- Fragments : 1, 2 ou 4 selon la cavité, ×3 la première fois que cette relique se brise. Vie sans fouille : aucun fragment.
- Un mur ouvert par une relique le reste, même brisée.

**Le corail**, payé en fragments, acquis pour toujours :

| Nœud | Prix | Effet |
|---|---|---|
| garder deux | 4 | deux reliques gardées |
| deux fouilles | 6 | deux fouilles à la fois, dans deux lieux |
| garder trois | 9 | trois reliques gardées |
| les cavités connues | 12 | les reprises se lancent seules et ne prennent pas de place ; le joueur paie toujours les travaux |
| la moitié de l'eau | 16 | un lieu fouillé donne encore la moitié de son mana |

Un nœud demande le précédent. Quatre reliques de force pour trois places : le choix reste posé jusqu'au bout.

Tous ces chiffres sont **[P]** et vivent dans `Constantes.cs`.

---

## Tâche 1 — Données et état, sans effet

- [ ] `RegistreDesCavites` : cinq entrées en queue, un champ `Rang` (1 à 3) et `Relique`. `Cavites.Ouvrir` et son prix ne
  concernent plus que le passage des loches. Les listes « les cavités d'un lieu » ne montrent les nouvelles que boucle active.
- [ ] `Reliques` : identifiants inchangés. Nouvelle source `Fouille`, champ `Regle` pour la plume et la dent.
- [ ] `Donnees/Corail.cs` : les cinq nœuds, dans l'ordre, avec leur prix.
- [ ] `EtatCycle` : `Fouilles` (cavités en cours), `FouilleSuivante`, `Travaux` (rang par cavité), `AvanceesDeReprise`.
- [ ] `EtatPermanent` : `CreuxDeDecouverte` (par cavité, fixe son prix), `AvanceesDeFouille`, `Fragments`, `ReliquesBrisees`,
  `Eveils`, `Corail`. « Cavité connue » ne se stocke pas : c'est `ReliquesTrouvees` qui le dit.
- [ ] `Persistance` : champs optionnels, absents = vides, `VERSION_SAVE` reste à 4. Valeurs hors bornes ramenées dans les
  bornes, identifiants inconnus ignorés. Tests d'aller-retour et d'ancienne sauvegarde.
- [ ] `Constantes.BOUCLE_DES_RELIQUES = false`, sur le modèle de `CONTENANCE_ACTIVE`. Le jeu ne change pas tant qu'elle est
  fausse : les références de parité ne bougent que par les champs nouveaux.

**Fini quand** : suite pure verte, références régénérées, différence limitée aux champs et données ajoutés.

## Tâche 2 — La fouille dans le noyau

- [ ] `Noyau/Fouilles.cs` : `Visibles`, `Decouvrir`, `PrixDuRang`, `Restant`, `Commencer`, `Arreter`, `Travailler`, `Terminer`. Chaque
  geste refusé rend la **même référence**.
- [ ] `Reducteur.TickDetaille` : couper le pas à l'instant exact où une fouille se termine, comme pour l'arrivée d'une
  expédition ; le premier des deux événements passe d'abord. La relique vaut dès cet instant.
- [ ] La découverte se vérifie avant et après chaque pas, comme les exploits aujourd'hui.
- [ ] `Economie.ProductionDeLEspece` : zéro dans un lieu fouillé, et le détail de captation dit pourquoi (nouveau
  `TermeDeFormule` en queue, partition mise à jour dans `Termes.cs`).
- [ ] Refus croisés entre fouille et expédition, dans les deux sens.
- [ ] La plume : chaque toucher ajoute 0,1 seconde de fouille **[P]**, soit au plus deux fois plus vite à dix touchers par
  seconde. La dent : les rangs du Gour s'ajoutent à ceux de la Noue.

**Tests** (`FouillesTests`, `EquivalenceDePasTests`) :
- [ ] 8 h en un pas = 480 pas d'une minute, présent et absent, avec une fouille qui finit au milieu.
- [ ] Même égalité quand une expédition rentre pendant une fouille, avant, après et au même instant.
- [ ] Sans travaux, rien n'avance. Au-delà de cinq rangs, refus. Arrêter puis reprendre ne perd rien.
- [ ] La première avancée passe la renaissance, celle d'une reprise non.
- [ ] Le graphe des découvertes n'a ni cycle ni impasse : depuis une partie neuve, les six cavités sont atteignables.

## Tâche 3 — Garder, briser, le corail

- [ ] `Renaissance.Renaitre` : garder, éveiller, briser, créditer les fragments, vider la vie. `ReliquesGardables` lit le corail :
  une place, puis deux et trois.
- [ ] `Renaissance.GardeProposee(etat)` : les plus fortes, éveil compris ; à force égale, la fouille la plus longue. Sert à
  l'écran, au simulateur et au cas où aucun choix n'est transmis.
- [ ] `Economie` : le facteur des reliques porte sur toute la mare, éveil compris ; il entre dans `MultiplicateursGlobaux`.
- [ ] `Noyau/CorailNourri.cs` : `PeutNourrir`, `Nourrir`.
- [ ] Effets des trois connaissances (tableau plus haut), derrière le drapeau.

**Tests** :
- [ ] Prime ×3 une seule fois par relique. Une vie sans fouille ne crédite rien, même répétée vingt fois.
- [ ] Une relique gardée trois vies ne dépasse pas deux éveils.
- [ ] Le Souffle ne paie pas la force d'une relique gardée : une vie vide avec trois reliques rapporte zéro.
- [ ] Une relique n'est jamais à la fois gardée et brisée ; un identifiant inconnu ou non tenu est ignoré.

## Tâche 4 — Le joueur simulé

- [ ] `Simulateur.Politique` : fouiller ce qui n'a jamais été trouvé d'abord, puis les reprises ; accepter de fouiller un lieu
  important quand aucun creux ne s'est ouvert depuis dix minutes ; payer les travaux avec 30 % du débit ; garder la garde proposée ; nourrir
  le corail dans l'ordre.
- [ ] Comparer avec `4-retenu` de l'outil. Le vrai noyau doit donner entre **9 et 13 h**, zéro à deux vies vides, sans compter
  l'effet de la plume et de la dent, que l'outil ne simule pas. Hors de cette plage : comprendre avant de continuer.
- [ ] Test de non-impasse : un joueur qui brise tout pendant vingt vies, puis suit la garde proposée, finit le jeu.

## Tâche 5 — Les écrans

Construits derrière le drapeau, visibles seulement boucle active. Les textes suivent les règles de l'étape 1 : un verbe, un vrai
chiffre, et « pour cette vie » ou « pour toujours ».

- [ ] **Fiche d'une cavité**, dans la fiche du lieu (`FicheDeCavite`, aujourd'hui écrite pour le seul passage des loches) : où en est la
  fouille, le temps restant, les cinq rangs, et **ce qu'elle coûte** : « Pendant la fouille, la Noue ne donne plus de mana : 18 %
  de ce que tu captes. » Si elle n'avance pas : « Sans travaux, la fouille n'avance pas. »
- [ ] **Le mur de l'Aven**, sous le bouton de percée et dans l'objectif : « La roche ne cède qu'au chant du galet. Il dort dans la
  Noue, dans le passage des loches. » Un toucher mène à la cavité. Cet objectif passe **avant** celui de renaître : le
  joueur ne doit jamais lire « rentre dans l'œuf » alors que seul le galet manque.
- [ ] **L'œuf** : les reliques tenues, les plus fortes cochées, et pour chacune les deux issues : « Gardée : ×3 à la prochaine
  vie. Brisée : 3 fragments. » Le total de fragments suit les cases. Une place laissée vide se dit, sans l'interdire.
- [ ] **Le corail**, sur l'organisme des Connaissances : une branche nourrie, d'une autre couleur, cachée jusqu'à la première
  relique brisée. Les fragments n'apparaissent nulle part avant ce moment.
- [ ] **Vitrine** : d'où vient chaque relique, sa force, son éveil. Une relique qui dort dit : « Elle dort encore. »
- [ ] **Annonces et retour d'absence** : cavité découverte, relique trouvée, fouille finie pendant l'absence.
- [ ] Le panneau d'expédition ne promet plus de relique.
- [ ] Lexique : « corail » et « fragment » entrent au Codex §5 et sortent des mots morts (`LexiqueTests`). « Prestige » y reste.
- [ ] `TextesVraisTests` couvre les reliques, les nœuds du corail et les trois connaissances.

Pas de nouveau dessin : les cinq cavités neuves n'existent que dans leur fiche. Seul le passage des loches se voit dans la
scène. Liste des dessins à prévoir pour l'étape 3, si la boucle est retenue.

## Tâche 6 — La bascule

Un seul commit, parce que ces règles ne tiennent qu'ensemble.

- [ ] Le drapeau passe à vrai, puis disparaît avec le code qu'il gardait.
- [ ] `Densite.Multiplicateur` : ×1,35 par creux **au-delà du 18e**. `MARGE_D_HERITAGE` passe à 18, avec un commentaire qui dit
  qu'elle part à l'étape 3. Les densités restent enregistrées.
- [ ] La percée vers l'Aven demande le galet, trouvé un jour, **ou** l'Aven déjà atteint : personne ne perd un accès.
- [ ] `Exploits.cs` et les reliques d'expédition partent ; le tirage au retour d'expédition aussi.
- [ ] L'amélioration des reliques, payée au Souffle, est retirée. Au chargement, son prix est **rendu en Souffle**, une seule fois
  (l'entrée est effacée dans la même opération).
- [ ] Une ancienne sauvegarde : ses reliques trouvées comptent comme des cavités connues ; celles qu'elle tient dans la Noue et le Gour
  agissent avec leur nouvelle force ; les autres dorment.
- [ ] Les parties de recette (`outils/recette/parties`) se chargent toutes. Références de parité régénérées.
- [ ] L'outil de simulation arrête de poser ce que le jeu fait désormais lui-même, ou part s'il ne sert plus.

**À surveiller** : une partie déjà profonde perd une part de sa production à sa prochaine renaissance. Mesurer sur `fond.json` et
`saumure.json` : elle doit retrouver son record en trois vies au plus. Sinon, le dire dans la carte de retour.

## Tâche 7 — Mesurer et mettre les documents d'accord

- [ ] Finding 30 dans `docs/RESULTATS.md` : règles changées, temps, vies, vies vides, joueur qui brise tout.
- [ ] Codex, GDD, noyau, BACKEND, ROADMAP, README : amendements datés. Retirer « décidé, pas encore codé » là où c'est codé.
- [ ] **[Unity]** suites EditMode et PlayMode ; captures : cavité avant, pendant et après, mur de l'Aven, œuf, corail.
- [ ] **[Auteur]** jouer une partie neuve jusqu'à la vie 5, avec la grille ci-dessous.

## Comment on saura si c'est amusant

L'auteur joue, puis répond. Deux « non » ou plus : on corrige la boucle avant l'étape 3.

1. Ai-je compris seul pourquoi l'Aven était fermé, et quoi faire ?
2. La première relique m'a-t-elle fait plaisir au moment où je l'ai trouvée ?
3. Ai-je hésité entre garder et briser ?
4. Suis-je revenu dans la Noue par envie, et pas seulement par obligation ?
5. Les reprises m'ont-elles ennuyé avant de devenir automatiques ?

**L'étape est finie quand** : suite pure et suites Unity vertes, partie simulée entre 9 et 13 h avec deux vies vides au plus, aucune
impasse, et l'auteur a répondu à la grille.

## Ce que cette étape ne fait pas

Cavités de l'Aven et au-delà, dessins des nouvelles cavités, représentants, phase finale, choix de vie, règles propres à chaque
lieu, améliorations locales données par la cavité 2 (design §5) : elles viennent avec l'étape 3.
