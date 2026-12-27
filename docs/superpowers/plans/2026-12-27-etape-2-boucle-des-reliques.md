# Étape 2 : la boucle des reliques en petit — plan d'implémentation

> À exécuter tâche par tâche. Une case cochée = fait et vérifié. Un commit par tâche, suite pure verte à chaque commit.

**But** : dans la Noue et le Gour, le joueur fouille, tient des reliques, choisit laquelle garder en renaissant, et nourrit
le corail avec les autres. À la fin de l'étape, on sait si cette boucle est amusante.

**Design** : `docs/superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md`, §5 et §11.
**Mesures** : `docs/etudes/2026-12-27-simulation-de-la-boucle-des-reliques.md`, sixième simulation (scénario `6-retenu`).
**Avant de commencer** : les suites Unity de l'étape 1 sont passées.

## Ce que le joueur vivra

| Moment simulé | Ce qui se passe |
|---|---|
| Vie 1, après l'ouverture du Gour | Une cavité se laisse fouiller. Il paie des travaux, le lieu se tait, une relique apparaît : ×2 sur toute la mare. |
| Première renaissance | Il garde sa relique, seule : elle s'éveille. |
| Vie 2 | Trois reliques, une seule place. Il en brise deux : premiers fragments, le corail prend une couleur nouvelle. |
| La percée vers l'Aven | La roche demande le galet chantant. L'écran le dit, et mène à la cavité. |
| Vies 3 à 5 | Il revient dans la Noue et le Gour pour les cavités 2 et 3, pendant qu'il descend. |
| Vie 3 | Une tribu part, et rapporte du savoir : les deux premières améliorations. |
| Vie 4 | L'Aven rend sa relique et du savoir. La Fosse s'ouvre à qui sait tenir au froid. |
| Ensuite | Les reprises se font seules, il choisit chaque fois lesquelles garder. |

## Les choix

**1. Le bonus de profondeur disparaît partout**, comme l'auteur l'a demandé. Une version précédente de ce plan en gardait une
partie : le savoir le remplace entièrement.

**2. Les expéditions rapportent du savoir, et le savoir fait descendre** (décision de l'auteur, 2026-12-27 : il achète de
nouvelles améliorations et il est nécessaire pour vraiment progresser).

- **Le savoir est une monnaie permanente.** Seules les expéditions en rapportent : 1 pour un voyage dans la Noue, 2 dans le Gour,
  jusqu'à 6 dans la Saumure.
- **Il achète douze savoirs**, acquis pour toujours. Chacun fait produire toute la mare ×3. Trois d'entre eux ouvrent
  aussi une percée.
- **Le premier voyage dans un lieu profond** (Aven, Fosse, Faille, Saumure) rapporte aussi la relique de ce lieu : ×2 sur toute la mare.
  Elle se garde ou se brise. Une fois brisée, il faut un voyage pour la reprendre : une relique, ou du savoir.
- **Le premier voyage dans chaque lieu** ajoute une page au Carnet.
- **Pas de hasard** : l'écran dit avant le départ ce qui reviendra.
- **Un voyage dure de 20 min (Noue) à 45 min (Saumure) et continue après une renaissance.** Le mana ne revient que si la tribu
  rentre dans la vie où elle est partie : sinon une vie neuve naîtrait riche. Aujourd'hui les voyages durent de 40 min à 24 h pour des
  vies d'environ 45 min, et la renaissance les annule : ils n'arrivent presque jamais.

Les douze savoirs, dans l'ordre, avec des noms **[appel]** :

| | Savoir | Prix | Vient de | En plus du ×3 |
|---|---|---|---|---|
| 1 | La Sève partagée | 3 | Noue | |
| 2 | **Tenir au froid** | 3 | Aven | ouvre la percée vers la Fosse |
| 3 | Le Courant partagé | 4 | Gour | |
| 4 | L'Éclat partagé | 4 | Aven | |
| 5 | **Tenir à la chaleur** | 4 | Fosse | ouvre la percée vers la Faille |
| 6 | Le Gel partagé | 5 | Fosse | |
| 7 | L'art des fouisseurs | 5 | Faille | |
| 8 | **Tenir au sel** | 6 | Faille | ouvre la percée vers la Saumure |
| 9 | La Braise partagée | 6 | Faille | |
| 10 | L'art des veilleurs | 7 | Saumure | |
| 11 | Le Sel partagé | 8 | Saumure | |
| 12 | L'art des anciens | 9 | Saumure | |

« Vient de » dit à partir de quel lieu le savoir se montre : une tribu y est allée, **ou est allée plus profond**. Ils se prennent dans
l'ordre. La monnaie se lit « 3 de savoir », pour ne pas la confondre avec les savoirs acquis.

| Partie simulée jusqu'au dernier creux | Temps | Vies | Vies vides |
|---|---|---|---|
| Jeu actuel, avec son bonus de profondeur | 12,5 h | 15 | 0 |
| **Avec le savoir, sans bonus de profondeur** | **10,7 h** | 10 | 0 |
| … sans jamais envoyer de tribu | jamais (creux 30) | 60 | 53 |
| … si la renaissance annule le voyage | 36,5 h | 45 | 23 |

Le jeu ne ralentit donc pas encore dans son ensemble : les prix du savoir et l'étape 3 le régleront. Le savoir est le
réglage le plus sensible : avec des prix qui montent de 30 % au lieu de 10 %, la même partie demande 25,5 h.

**Quatre monnaies, donc un rôle chacune**, montrées l'une après l'autre :

| Monnaie | Vient de | Sert à | Apparaît |
|---|---|---|---|
| Mana | la mare | la vie en cours | au début |
| Souffle | la renaissance | des tribus plus fortes | à la première renaissance |
| Fragments | les reliques brisées | mieux fouiller, garder plus de reliques | à la première relique brisée |
| Savoir | les expéditions | descendre plus profond | au premier retour de voyage |

Les reliques du niveau 100 partent. Dans les lieux profonds, seule la première relique de chaque lieu agit ; les autres
dorment jusqu'à l'étape 3 et restent dans la vitrine.

**Un mot à changer** : l'écran appelle déjà « Connaissances » ce qui s'apprend par l'usage. À côté de « Savoirs », on les
confondrait. Proposition : les Connaissances deviennent **« Habitudes »** (elles viennent en faisant), sans autre changement.

**3. Les six cavités, leurs noms et leurs effets.** Validé par l'auteur pour le moment (2026-12-27).

| Cavité | Relique | Effet |
|---|---|---|
| Noue 1 · le passage des loches (existe déjà) | le galet chantant | ×2 sur toute la mare ; ouvre la percée vers l'Aven |
| Noue 2 · les racines noyées | la plume de héron | toucher la mare fait avancer la fouille |
| Noue 3 · le berceau des nénuphars | la graine de nénuphar | ×2,5 sur toute la mare |
| Gour 1 · la veine de cristal | l'écaille de cristal | ×2 sur toute la mare (son rôle de voyage viendra à l'étape 4) |
| Gour 2 · le trou des lamproies | la dent de lamproie | les travaux du Gour comptent aussi pour la cavité fouillée dans la Noue |
| Gour 3 · la marmite de géant | la vasque de pierre | ×2,5 sur toute la mare |

Écart avec le design : l'écaille et le galet y sont sans force. La simulation leur en donne une, et le jeu en a besoin.

**4. Trois connaissances changent d'effet [appel]**, puisqu'elles relevaient le bonus de profondeur :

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
- Une tribu d'un lieu fouillé ne part pas en expédition, on n'en envoie pas vers un lieu fouillé, et on ne fouille pas un lieu
  dont une tribu est en voyage : sinon le voyage rendrait le mana que la fouille doit coûter.
- La fouille avance aussi pendant l'absence, comme le reste de la mare.
- Terminée une fois, la cavité reste ouverte. Le passage des loches ne se referme plus.

**Voyager et apprendre**
- Une expédition à la fois, dès le creux 12, comme aujourd'hui. Durée : 20 minutes pour la Noue, un quart de plus par lieu plus bas.
- Deux buts, choisis au départ : **apprendre** (partout), ou **reprendre une relique** (lieux profonds, relique connue et pas
  tenue). Le premier voyage dans un lieu profond rapporte les deux sans choisir.
- Après une renaissance, la tribu rapporte son savoir ou sa relique, sans mana ; elle est de nouveau à accueillir, comme les autres.
- Le savoir gagné ne dépend que du lieu : ni du niveau de la tribu, ni du Souffle.
- Une percée exige son savoir en plus du mana et des tribus. Percée une fois, elle ne le demande plus.

**Garder ou briser**
- Dans l'œuf, **les plus fortes sont déjà cochées** ; le joueur change s'il veut. Aucun choix n'est interdit.
- Garder éveille : +50 % de la force par vie gardée, deux fois au plus. Briser remet l'éveil à zéro.
- Fragments : 1, 2 ou 4 selon la cavité, ×3 la première fois que cette relique se brise. Vie sans fouille ni voyage : aucun
  fragment.
- Un mur ouvert par une relique le reste, même brisée.

**Le corail**, payé en fragments, acquis pour toujours :

| Nœud | Prix | Effet |
|---|---|---|
| garder deux | 4 | deux reliques gardées |
| deux fouilles | 6 | deux fouilles à la fois, dans deux lieux |
| garder trois | 9 | trois reliques gardées |
| les cavités connues | 12 | les reprises se lancent seules et ne prennent pas de place ; le joueur paie toujours les travaux |
| la moitié de l'eau | 16 | un lieu fouillé donne encore la moitié de son mana |

Un nœud demande le précédent. Une relique des eaux profondes vaut 2 fragments. Huit reliques de force pour trois places : le choix reste posé jusqu'au bout.

Tous ces chiffres sont **[P]** et vivent dans `Constantes.cs`.

---

## Tâche 1 — Données et état, sans effet

- [ ] `RegistreDesCavites` : cinq entrées en queue, un champ `Rang` (1 à 3) et `Relique`. `Cavites.Ouvrir` et son prix ne
  concernent plus que le passage des loches. Les listes « les cavités d'un lieu » ne montrent les nouvelles que boucle active.
- [ ] `Reliques` : identifiants inchangés. Nouvelle source `Fouille`, champ `Regle` pour la plume et la dent.
- [ ] Les reliques profondes : `relique-aven-1`, `relique-fosse-1`, `relique-faille-1`, `relique-saumure-1`, source `Expedition`.
- [ ] `EtatExpedition` : le but (`Apprendre`, `Relique`) et le numéro de la vie du départ.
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

## Tâche 3 — Les expéditions et le savoir

- [ ] `Donnees/Savoirs.cs` : les douze savoirs, leur prix écrit dans la donnée, le lieu qui les montre, la percée qu'ils ouvrent.
- [ ] `EtatPermanent` : `Savoir` (réserve), `SavoirsAcquis`, `LieuxVisites`. Optionnels, `VERSION_SAVE` inchangé.
- [ ] `Noyau/Savoirs.cs` : `Montres`, `PeutApprendre`, `Apprendre`, `Facteur`, `OuvreLaPercee`. Un geste refusé rend la même référence.
- [ ] `Economie` : le facteur du savoir entre dans `MultiplicateursGlobaux`, avec sa ligne au détail de captation.
- [ ] `Expeditions.ButsPossibles` et `Arriver` : applique le but, sans tirage. L'arrivée coupe déjà le pas à l'instant exact.
- [ ] `Renaissance` : le voyage passe la renaissance, sa promesse de mana tombe à zéro.
- [ ] Un voyage parti avec les anciennes règles garde son mana, rentre au plus tard après la nouvelle durée, et rapporte du savoir.
- [ ] Le Carnet : une page par lieu au premier retour, six textes courts.

**Tests** :
- [ ] Partir juste avant de renaître ne donne aucun mana à la vie suivante, et livre bien le savoir ou la relique.
- [ ] Arrivée au milieu d'un pas de 8 h : même résultat qu'en pas d'une minute, présent et absent.
- [ ] Chaque percée fermée par un savoir peut toujours s'ouvrir : ce savoir se gagne avec les lieux déjà ouverts.
- [ ] Une vie vide ne rapporte pas de Souffle, même avec les douze savoirs.
- [ ] Le savoir ne se perd jamais et ne se dépense jamais deux fois.

## Tâche 4 — Garder, briser, le corail

- [ ] `Renaissance.Renaitre` : garder, éveiller, briser, créditer les fragments, vider la vie. `ReliquesGardables` lit le corail :
  une place, puis deux et trois.
- [ ] `Renaissance.GardeProposee(etat)` : les plus fortes, éveil compris ; à force égale, la fouille la plus longue. Sert à
  l'écran, au simulateur et au cas où aucun choix n'est transmis.
- [ ] `Economie` : le facteur des reliques porte sur toute la mare, éveil compris ; il entre dans `MultiplicateursGlobaux`.
- [ ] `Noyau/CorailNourri.cs` : `PeutNourrir`, `Nourrir`.
- [ ] Effets des trois connaissances (tableau plus haut), derrière le drapeau.

**Tests** :
- [ ] Prime ×3 une seule fois par relique. Une vie sans fouille ni voyage ne crédite rien, même répétée vingt fois.
- [ ] Une relique gardée trois vies ne dépasse pas deux éveils.
- [ ] Le Souffle ne paie pas la force d'une relique gardée : une vie vide avec trois reliques rapporte zéro.
- [ ] Une relique n'est jamais à la fois gardée et brisée ; un identifiant inconnu ou non tenu est ignoré.

## Tâche 5 — Le joueur simulé

- [ ] `Simulateur.Politique` : fouiller ce qui n'a jamais été trouvé d'abord, puis les reprises ; accepter de fouiller un lieu
  important quand aucun creux ne s'est ouvert depuis dix minutes ; toujours avoir une tribu en voyage dès que possible, vers
  un lieu profond jamais vu, sinon vers le plus profond ; apprendre dès qu'un savoir est payable ; payer les travaux avec 30 % du débit ; garder la garde proposée ; nourrir
  le corail dans l'ordre.
- [ ] Comparer avec `6-retenu` de l'outil. Le vrai noyau doit donner entre **9 et 14 h**, zéro à deux vies vides, sans compter
  l'effet de la plume et de la dent, que l'outil ne simule pas. Hors de cette plage : comprendre avant de continuer.
- [ ] Test de non-impasse : un joueur qui brise tout pendant vingt vies, puis suit la garde proposée, finit le jeu.

## Tâche 6 — Les écrans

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
- [ ] **L'expédition** : pour chaque lieu, ce que la tribu rapportera, avant le départ : « Elle rapportera 3 de savoir et l'ammonite qui
  luit : ×2 sur toute la mare. » Puis la durée, et : « Si tu renais, elle rentre quand même, sans mana. »
- [ ] **Les savoirs** : une liste à côté des Habitudes. Chacun dit son prix, son effet et ce qui manque : « Encore 2 de savoir : envoie
  une tribu. » Rien ne s'affiche avant le premier retour de voyage.
- [ ] **Les trois murs du savoir**, sous le bouton de percée et dans l'objectif : « Plus bas, l'eau gèle. Il faut savoir tenir au froid. »
  Un toucher mène aux savoirs, ou à l'expédition s'il en manque.
- [ ] « Connaissances » devient « Habitudes » à l'écran ; aucun identifiant ne change.
- [ ] Lexique : « corail » et « fragment » entrent au Codex §5 et sortent des mots morts (`LexiqueTests`). « Prestige » y reste.
- [ ] `TextesVraisTests` couvre les reliques, les nœuds du corail et les trois connaissances.

Pas de nouveau dessin : les cinq cavités neuves n'existent que dans leur fiche. Seul le passage des loches se voit dans la
scène. Liste des dessins à prévoir pour l'étape 3, si la boucle est retenue.

## Tâche 7 — La bascule

Un seul commit, parce que ces règles ne tiennent qu'ensemble.

- [ ] Le drapeau passe à vrai, puis disparaît avec le code qu'il gardait.
- [ ] `Densite.Multiplicateur` rend 1 ; `HERITAGE_PAR_PALIER` et `MARGE_D_HERITAGE` disparaissent. Les densités restent enregistrées :
  un succès et les automatismes de retour les lisent.
- [ ] La percée vers l'Aven demande le galet, trouvé un jour, **ou** l'Aven déjà atteint. Même règle pour les trois percées du
  savoir : personne ne perd un accès.
- [ ] `Exploits.cs` part ; le tirage de relique au retour d'expédition aussi.
- [ ] L'amélioration des reliques, payée au Souffle, est retirée. Au chargement, son prix est **rendu en Souffle**, une seule fois
  (l'entrée est effacée dans la même opération).
- [ ] Une ancienne sauvegarde : ses reliques trouvées comptent comme des cavités connues ; celles qu'elle tient
  agissent avec leur nouvelle force ; celles qui dorment n'agissent plus.
- [ ] Les parties de recette (`outils/recette/parties`) se chargent toutes. Références de parité régénérées.
- [ ] L'outil de simulation arrête de poser ce que le jeu fait désormais lui-même, ou part s'il ne sert plus.

- [ ] **Une ancienne partie reçoit les savoirs des lieux qu'elle a déjà atteints**, une seule fois, avec un mot à l'écran de retour. Sans
  cela, une partie au fond perdrait un facteur de plusieurs millions.

**À surveiller** : ce que cette compensation laisse de perte. Mesurer sur `fond.json` et
`saumure.json` : elle doit retrouver son record en trois vies au plus. Sinon, le dire dans la carte de retour.

## Tâche 8 — Mesurer et mettre les documents d'accord

- [ ] Finding 30 dans `docs/RESULTATS.md` : règles changées, temps, vies, vies vides, joueur qui brise tout.
- [ ] Codex, GDD, noyau, BACKEND, ROADMAP, README : amendements datés. Retirer « décidé, pas encore codé » là où c'est codé.
- [ ] **[Unity]** suites EditMode et PlayMode ; captures : cavité avant, pendant et après, mur de l'Aven, œuf, corail.
- [ ] **[Auteur]** jouer une partie neuve jusqu'à la vie 5, avec la grille ci-dessous.

**Le signal de renaissance** : dans une simulation à forces réduites de 10 %, le joueur est resté 17 h dans la même vie, parce que
les savoirs arrivaient encore et qu'il ne se croyait jamais bloqué. Le jeu ne doit pas compter l'arrivée d'un savoir comme une raison de rester.

## Comment on saura si c'est amusant

L'auteur joue, puis répond. Deux mauvaises réponses ou plus : on corrige la boucle avant l'étape 3.

1. Ai-je compris seul pourquoi l'Aven était fermé, et quoi faire ?
2. La première relique m'a-t-elle fait plaisir au moment où je l'ai trouvée ?
3. Ai-je hésité entre garder et briser ?
4. Suis-je revenu dans la Noue par envie, et pas seulement par obligation ?
5. Les reprises m'ont-elles ennuyé avant de devenir automatiques ?
6. Attendais-je le retour d'une expédition pour ce qu'elle rapportait ?
7. Ai-je su, à tout moment, à quoi sert chacune des quatre monnaies ?

**L'étape est finie quand** : suite pure et suites Unity vertes, partie simulée entre 9 et 14 h avec deux vies vides au plus, aucune
impasse, et l'auteur a répondu à la grille.

## Ce que cette étape ne fait pas

Cavités de l'Aven et au-delà, dessins des nouvelles cavités, représentants, phase finale, choix de vie, règles propres à chaque
lieu, améliorations locales données par la cavité 2 (design §5) : elles viennent avec l'étape 3.
