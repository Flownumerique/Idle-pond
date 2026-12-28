# Étape 2 : la boucle des reliques — plan d'implémentation

> À exécuter tâche par tâche. Une case cochée = fait et vérifié. Un commit par tâche, suite pure verte à chaque commit.

**But** : dans les six lieux, le joueur fouille, envoie ses tribus, tient des reliques, choisit lesquelles garder en renaissant,
et nourrit le corail avec les autres. À la fin de l'étape, on sait si cette boucle est amusante.

**Design** : `docs/superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md`, §5 et §11.
**Mesures** : `docs/etudes/2026-12-27-simulation-de-la-boucle-des-reliques.md`, huitième simulation (scénario `8-les-six`).
**Avant de commencer** : les suites Unity de l'étape 1 sont passées.

## Ce que le joueur vivra

| Moment simulé | Ce qui se passe |
|---|---|
| Vie 1, après l'ouverture du Gour | Une cavité se laisse fouiller. Il paie des travaux, le lieu se tait, une relique apparaît : ×1,5 sur toute la mare. |
| Première renaissance | Il garde sa relique, seule : elle s'éveille. |
| Vie 2 | Trois reliques, une seule place. Il en brise deux : premiers fragments, le corail prend une couleur nouvelle. |
| Vies 2 à 4 | Les tribus partent : premières reliques de voyage, premiers savoirs. |
| Vie 5 | L'Aven demandait deux cavités du Gour : il s'ouvre enfin. |
| Vie 7 | La Fosse s'ouvre à qui a deux cavités de l'Aven et sait tenir au froid. |
| Vies 11 et 16 | La Faille, puis la Saumure, sur le même principe. |
| Ensuite | Les reprises se font seules, il choisit chaque fois lesquelles garder. |

## Les choix

**1. Le bonus de profondeur disparaît partout**, comme l'auteur l'a demandé. Une version précédente de ce plan en gardait une
partie : le savoir le remplace entièrement.

**2. Les expéditions rapportent du savoir, et le savoir fait descendre** (décision de l'auteur, 2026-12-27 : il achète de
nouvelles améliorations et il est nécessaire pour vraiment progresser).

- **Le savoir est une monnaie permanente.** Seules les expéditions en rapportent : 1 pour un voyage dans la Noue, 2 dans le Gour,
  jusqu'à 6 dans la Saumure.
- **Il achète vingt-quatre savoirs**, acquis pour toujours. Trois d'entre eux ouvrent aussi une percée.
- **Le premier voyage dans chaque lieu** rapporte aussi une relique nouvelle : ×1,3 sur toute la mare.
  Elle se garde ou se brise. Une fois brisée, il faut un voyage pour la reprendre : une relique, ou du savoir.
- **Ce même premier voyage** ajoute une page au Carnet.
- **Pas de hasard** : l'écran dit avant le départ ce qui reviendra.
- **Un voyage dure de 20 min (Noue) à 45 min (Saumure) et continue après une renaissance.** Le mana ne revient que si la tribu
  rentre dans la vie où elle est partie : sinon une vie neuve naîtrait riche. Aujourd'hui les voyages durent de 40 min à 24 h pour des
  vies d'environ 45 min, et la renaissance les annule : ils n'arrivent presque jamais.

**Vingt-quatre savoirs, quatre par lieu.** Chacun fait produire toute la mare ×1,5, pour toujours. Prix : 3 de savoir pour le premier,
3 % de plus par suivant, donc de 3 à 6. Ils se prennent dans l'ordre. Un savoir se montre quand une tribu est allée dans son lieu,
**ou plus profond**. Noms **[appel]** :

| Lieu | Savoirs | En plus du ×1,5 |
|---|---|---|
| Noue | la Sève partagée, l'art des fouilleurs, la vase nourrie, **tenir au froid** | le 4e ouvre la percée vers la Fosse |
| Gour | le Courant partagé, l'art des grimpeurs, la pierre lue, le fil de l'eau | |
| Aven | l'Éclat partagé, **tenir à la chaleur**, l'art des veilleurs, la voûte écoutée | le 10e ouvre la percée vers la Faille |
| Fosse | le Gel partagé, l'art des tailleurs, la glace comprise, **tenir au sel** | le 16e ouvre la percée vers la Saumure |
| Faille | la roche ouverte, la Braise partagée, l'art des dormeurs, le souffle chaud | |
| Saumure | la nuit traversée, le Sel partagé, l'art des anciens, la mer entendue | |

**Un savoir par lieu change une règle** (validé par l'auteur, 2026-12-27), en plus de son ×1,5 :

| Savoir | Rang | Ce qu'il permet |
|---|---|---|
| Noue · l'art des fouilleurs | 2 | confier une fouille à une seule tribu : elle seule cesse de donner du mana, la fouille va deux fois moins vite |
| Gour · le fil de l'eau | 8 | un voyage traverse aussi le lieu juste au-dessus et rapporte le savoir des deux ; il dure 60 % de plus |
| Aven · la voûte écoutée | 12 | recreuser une cavité dont on tient la relique : 2 fragments, une fois par vie et par cavité |
| Fosse · la glace comprise | 15 | en renaissant, mettre une relique dans la glace : elle n'agit pas pendant une vie, puis revient avec son éveil, sans prendre de place |
| Faille · la roche ouverte | 17 | en renaissant, fondre une relique dans une relique gardée : pas de fragments, un éveil de plus, deux au plus par relique |
| Saumure · la nuit traversée | 21 | deux expéditions à la fois, depuis deux lieux différents |

La « moitié de l'eau » du corail reste : le remplacement proposé (changer de fouille sans perdre l'avancée) est déjà une règle du jeu. Le
choix demeure : fouiller vite avec un lieu à moitié muet, ou lentement avec une seule tribu en moins.

**3. Un axe nouveau ajoute du contenu, il n'en retire pas** (décision de l'auteur, 2026-12-27). Une version précédente de ce plan
raccourcissait la partie (10,7 h) et mettait des reliques au rebut. Désormais :

| | Aujourd'hui | Avec cette étape |
|---|---|---|
| Cavités à fouiller | 1 (un passage payé) | **18**, trois par lieu |
| Reliques | 18, de ×1,1 à ×1,25, sur une tribu ou un lieu | **24** : les 18 mêmes, plus 6 nouvelles rapportées par les voyages |
| Améliorations de savoir | 0 | **24** |
| Nœuds du corail nourris aux reliques | 0 | **7** |
| Exploits du niveau 100 | 6, donnent une relique | 6, donnent 4 fragments chacun, une seule fois |
| Percées fermées par autre chose que du mana et des tribus | 0 | **5** par les cavités, dont 3 aussi par le savoir |

Seuls partent le bonus de profondeur, à la demande de l'auteur, et deux doublons : le tirage au hasard des reliques, et
l'amélioration au Souffle qui permet d'en garder plusieurs, reprise par le corail et remboursée.

| Partie simulée jusqu'au dernier creux | Temps | Vies | Vies vides |
|---|---|---|---|
| Jeu actuel | 12,5 h | 15 | 0 |
| Version précédente de ce plan | 10,7 h | 10 | 0 |
| Ce plan, sans les six règles du savoir | 18,4 h | 19 | 1 |
| **Ce plan** (outil de simulation ; vrai noyau : 23,2 h, voir « Où on en est ») | **16,7 h** | 14 | 0 |
| … sans jamais envoyer de tribu | jamais (creux 30) | 79 | 68 |
| … sans nourrir le corail | jamais (creux 30) | 66 | 46 |
| … tous les réglages essayés | 15,9 à 28,8 h | 11 à 25 | 0 à 2 |

**Chaque percée demande deux cavités du lieu d'avant**, à partir de l'Aven. En demander trois bloquait la partie jusqu'à trente heures :
c'était de l'attente, pas du contenu.

**Quatre monnaies, donc un rôle chacune**, montrées l'une après l'autre :

| Monnaie | Vient de | Sert à | Apparaît |
|---|---|---|---|
| Mana | la mare | la vie en cours | au début |
| Souffle | la renaissance | des tribus plus fortes | à la première renaissance |
| Fragments | les reliques brisées | mieux fouiller, garder plus de reliques | à la première relique brisée |
| Savoir | les expéditions | descendre plus profond | au premier retour de voyage |

**Un mot à changer** : l'écran appelle déjà « Connaissances » ce qui s'apprend par l'usage. À côté de « Savoirs », on les
confondrait. Proposition : les Connaissances deviennent **« Habitudes »** (elles viennent en faisant), sans autre changement.

**4. Les dix-huit cavités.** Noms et effets des six premières validés par l'auteur pour le moment (2026-12-27) ; **leur force baisse**
(×2 devient ×1,5 ; ×2,5 devient ×1,6), parce qu'il y en a trois fois plus. Les douze autres sont **[appel]**.

| Cavité | Relique | Effet |
|---|---|---|
| Noue 1 · le passage des loches (existe déjà) | le galet chantant | ×1,5 sur toute la mare |
| Noue 2 · les racines noyées | la plume de héron | toucher la mare fait avancer la fouille |
| Noue 3 · le berceau des nénuphars | la graine de nénuphar | ×1,6 sur toute la mare |
| Gour 1 · la veine de cristal | l'écaille de cristal | ×1,5 (son rôle de voyage viendra à l'étape 4) |
| Gour 2 · le trou des lamproies | la dent de lamproie | les travaux du Gour comptent aussi pour la cavité fouillée dans la Noue |
| Gour 3 · la marmite de géant | la vasque de pierre | ×1,6 |
| Aven 1 · la spirale de calcaire | l'ammonite qui luit | ×1,5 |
| Aven 2 · la salle des foudres | le verre de foudre | une fouille finie avance la suivante de 10 % |
| Aven 3 · le plafond d'étoiles | la constellation figée | ×1,6 |
| Fosse 1 · la crevasse bleue | le cristal de givre | ×1,5 |
| Fosse 2 · le lit de l'esturgeon | l'écaille de quartz | une reprise garde la moitié de son avancée d'une vie à l'autre |
| Fosse 3 · la ville sous la glace | la cité taillée | ×1,6 |
| Faille 1 · la coulée figée | la pierre de lave | ×1,5 |
| Faille 2 · le nid des dormeurs | la coque de boue cuite | la tribu en voyage continue de donner son mana |
| Faille 3 · le foyer | la braise éternelle | ×1,6 |
| Saumure 1 · la salle des cubes | le cube de sel | ×1,5 |
| Saumure 2 · la grotte du cœlacanthe | l'écaille de cœlacanthe | les voyages sont un quart plus courts |
| Saumure 3 · la galerie blanche | la statue de sel | ×1,6 |

Les six reliques de voyage sont des objets **nouveaux**, ×1,3 chacune, une par lieu. Noms **[appel]** : la barque de roseau (Noue),
la corde de mousse (Gour), la lampe de nacre (Aven), la cloche de glace (Fosse), le masque de cendre (Faille), la
carte de sel (Saumure).

L'outil ne simule pas les six reliques qui changent une règle : elles accéléreront un peu la partie.

**5. Trois connaissances changent d'effet [appel]**, puisqu'elles relevaient le bonus de profondeur :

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
  niveau 50 ; cavité 3, une relique **d'un autre lieu** tenue.
- Travaux : cinq rangs par cavité et par vie. Le premier coûte un quart du prix du creux où en est la vie au moment de la
  découverte, chaque suivant ×4,5. Ce prix ne change plus.
- La fouille avance de 100 unités par rang et par seconde, sans rang elle n'avance pas. Elle demande 360 000 unités pour la
  cavité 1 de la Noue, ×2 et ×4 pour les cavités 2 et 3, et ×1,2 de plus par lieu plus bas.
- Une fouille à la fois. Pendant qu'elle dure, les tribus du lieu ne donnent plus de mana. On peut l'arrêter ; ce qui est
  fait reste fait.
- La première fouille garde son avancée d'une vie à l'autre. Une reprise demande deux fois moins, et recommence à chaque vie.
- Une tribu d'un lieu fouillé ne part pas en expédition, on n'en envoie pas vers un lieu fouillé, et on ne fouille pas un lieu
  dont une tribu est en voyage : sinon le voyage rendrait le mana que la fouille doit coûter.
- La fouille avance aussi pendant l'absence, comme le reste de la mare.
- Terminée une fois, la cavité reste ouverte. Le passage des loches ne se referme plus.

**Voyager et apprendre**
- Une expédition à la fois, dès le creux 12, comme aujourd'hui. Durée : 20 minutes pour la Noue, un quart de plus par lieu plus bas.
- Deux buts, choisis au départ : **apprendre** (partout), ou **reprendre une relique** (de voyage, connue et pas
  tenue). Le premier voyage dans un lieu rapporte les deux sans choisir.
- Après une renaissance, la tribu rapporte son savoir ou sa relique, sans mana ; elle est de nouveau à accueillir, comme les autres.
- Le savoir gagné ne dépend que du lieu : ni du niveau de la tribu, ni du Souffle.
- Une percée exige deux cavités connues du lieu d'avant, à partir de l'Aven, et son savoir s'il y en a un, en plus du mana et des
  tribus. Percée une fois, elle ne demande plus rien de cela.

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
| garder quatre | 22 | quatre reliques gardées |
| les paires | 30 | deux reliques gardées d'un même lieu se renforcent |

Un nœud demande le précédent. Une relique de voyage vaut 2 fragments. Dix-huit reliques de force pour quatre places : le choix reste posé jusqu'au bout.

Tous ces chiffres sont **[P]** et vivent dans `Constantes.cs`.

---

## Où on en est (2026-12-28)

Les quatre phases (design, §0) changent trois points de ce plan : les cavités ne se montrent qu'au creux 18, les voyages
qu'au creux 30, et la percée de l'Aven demande deux cavités de la **Noue**, non du Gour (le joueur prudent restait bloqué).
Le voyage de base dure 10 minutes au lieu de 20. Temps mesurés : `RESULTATS.md`, Finding 31.
**Corrigé** : une fouille en cours sans tribu désignée rendait la sauvegarde illisible.

## Au 2026-12-27

Tâches 1 à 6 codées, **boucle éteinte**. Suite pure : 709 réussis, 0 échec, 16 ignorés. **Aucun écran n'a été vu** : Unity n'était pas
disponible, l'interface a seulement été compilée contre des références d'Unity 2021.3.

| Joueur simulé, vrai noyau | Temps | Vies | Vies vides |
|---|---|---|---|
| Attentif | **23,2 h** | 16 | 1 |
| Brise tout pendant huit vies, puis garde | 25,0 h | | |
| Prudent : ne sacrifie jamais un lieu important | 26,5 h | | |
| Sans voyage | jamais (creux 30) | | |

**Écarts avec ce plan** :
- L'interrupteur est `Reglage.BoucleDesReliques`, par partie, et non une constante : les tests jouent les deux jeux.
- Les cavités à fouiller ont leur registre (`RegistreDesFouilles`) ; celui du passage des loches ne bouge pas.
- Savoirs et corail sont deux pages du tiroir de l'œuf, en listes, et non une branche dessinée sur l'organisme.
- Un lieu fouillé ne se visite pas : le joueur doit visiter un lieu avant d'y ouvrir une longue fouille. Le bouton de départ le dit.
- Le test de non-impasse brise tout pendant huit vies, et non vingt.

**Reste avant la bascule** : les six pages du Carnet, une icône pour chacune des six reliques de voyage (une étincelle en attendant).

## Tâche 1 — Données et état, sans effet

- [x] `RegistreDesCavites` : dix-sept entrées en queue, un champ `Rang` (1 à 3) et `Relique`. `Cavites.Ouvrir` et son prix ne
  concernent plus que le passage des loches. Les listes « les cavités d'un lieu » ne montrent les nouvelles que boucle active.
- [x] `Reliques` : les dix-huit identifiants restent, source `Fouille`, champ `Regle` pour les six qui changent une règle.
- [x] Six entrées nouvelles en queue, `relique-<lieu>-voyage`, source `Expedition`.
- [x] `EtatExpedition` : le but (`Apprendre`, `Relique`) et le numéro de la vie du départ.
- [x] `Donnees/Corail.cs` : les sept nœuds, dans l'ordre, avec leur prix.
- [x] `EtatCycle` : `Fouilles` (cavités en cours), `FouilleSuivante`, `Travaux` (rang par cavité), `AvanceesDeReprise`.
- [x] `EtatPermanent` : `CreuxDeDecouverte` (par cavité, fixe son prix), `AvanceesDeFouille`, `Fragments`, `ReliquesBrisees`,
  `Eveils`, `Corail`. « Cavité connue » ne se stocke pas : c'est `ReliquesTrouvees` qui le dit.
- [x] `Persistance` : champs optionnels, absents = vides, `VERSION_SAVE` reste à 4. Valeurs hors bornes ramenées dans les
  bornes, identifiants inconnus ignorés. Tests d'aller-retour et d'ancienne sauvegarde.
- [x] `Constantes.BOUCLE_DES_RELIQUES = false`, sur le modèle de `CONTENANCE_ACTIVE`. Le jeu ne change pas tant qu'elle est
  fausse : les références de parité ne bougent que par les champs nouveaux.

**Fini quand** : suite pure verte, références régénérées, différence limitée aux champs et données ajoutés.

## Tâche 2 — La fouille dans le noyau

- [x] `Noyau/Fouilles.cs` : `Visibles`, `Decouvrir`, `PrixDuRang`, `Restant`, `Commencer`, `Arreter`, `Travailler`, `Terminer`. Chaque
  geste refusé rend la **même référence**.
- [x] `Reducteur.TickDetaille` : couper le pas à l'instant exact où une fouille se termine, comme pour l'arrivée d'une
  expédition ; le premier des deux événements passe d'abord. La relique vaut dès cet instant.
- [x] La découverte se vérifie avant et après chaque pas, comme les exploits aujourd'hui.
- [x] `Economie.ProductionDeLEspece` : zéro dans un lieu fouillé, et le détail de captation dit pourquoi (nouveau
  `TermeDeFormule` en queue, partition mise à jour dans `Termes.cs`).
- [x] Refus croisés entre fouille et expédition, dans les deux sens.
- [x] La plume : chaque toucher ajoute 0,1 seconde de fouille **[P]**, soit au plus deux fois plus vite à dix touchers par
  seconde. La dent : les rangs du Gour s'ajoutent à ceux de la Noue.

**Tests** (`FouillesTests`, `EquivalenceDePasTests`) :
- [x] 8 h en un pas = 480 pas d'une minute, présent et absent, avec une fouille qui finit au milieu.
- [x] Même égalité quand une expédition rentre pendant une fouille, avant, après et au même instant.
- [x] Sans travaux, rien n'avance. Au-delà de cinq rangs, refus. Arrêter puis reprendre ne perd rien.
- [x] La première avancée passe la renaissance, celle d'une reprise non.
- [x] Le graphe des découvertes n'a ni cycle ni impasse : depuis une partie neuve, les dix-huit cavités sont atteignables.

## Tâche 3 — Les expéditions et le savoir

- [x] `Donnees/Savoirs.cs` : les vingt-quatre savoirs, leur prix écrit dans la donnée, le lieu qui les montre, la percée qu'ils ouvrent.
- [x] `EtatPermanent` : `Savoir` (réserve), `SavoirsAcquis`, `LieuxVisites`. Optionnels, `VERSION_SAVE` inchangé.
- [x] `Noyau/Savoirs.cs` : `Montres`, `PeutApprendre`, `Apprendre`, `Facteur`, `OuvreLaPercee`. Un geste refusé rend la même référence.
- [x] `Economie` : le facteur du savoir entre dans `MultiplicateursGlobaux`, avec sa ligne au détail de captation.
- [x] `Expeditions.ButsPossibles` et `Arriver` : applique le but, sans tirage. L'arrivée coupe déjà le pas à l'instant exact.
- [x] `Renaissance` : le voyage passe la renaissance, sa promesse de mana tombe à zéro.
- [x] Un voyage parti avec les anciennes règles garde son mana, rentre au plus tard après la nouvelle durée, et rapporte du savoir.
- [ ] Le Carnet : une page par lieu au premier retour, six textes courts.

**Tests** :
- [x] Partir juste avant de renaître ne donne aucun mana à la vie suivante, et livre bien le savoir ou la relique.
- [x] Arrivée au milieu d'un pas de 8 h : même résultat qu'en pas d'une minute, présent et absent.
- [x] Chaque percée fermée par un savoir peut toujours s'ouvrir : ce savoir se gagne avec les lieux déjà ouverts.
- [x] Une vie vide ne rapporte pas de Souffle, même avec tous les savoirs.
- [x] Le savoir ne se perd jamais et ne se dépense jamais deux fois.

## Tâche 4 — Garder, briser, le corail

- [x] `Renaissance.Renaitre` : garder, éveiller, briser, créditer les fragments, vider la vie. `ReliquesGardables` lit le corail :
  une place, puis deux et trois.
- [x] `Renaissance.GardeProposee(etat)` : les plus fortes, éveil compris ; à force égale, la fouille la plus longue. Sert à
  l'écran, au simulateur et au cas où aucun choix n'est transmis.
- [x] `Economie` : le facteur des reliques porte sur toute la mare, éveil compris ; il entre dans `MultiplicateursGlobaux`.
- [x] `Noyau/CorailNourri.cs` : `PeutNourrir`, `Nourrir`.
- [x] Effets des trois connaissances (tableau plus haut), derrière le drapeau.

**Tests** :
- [x] Prime ×3 une seule fois par relique. Une vie sans fouille ni voyage ne crédite rien, même répétée vingt fois.
- [x] Une relique gardée trois vies ne dépasse pas deux éveils.
- [x] Le Souffle ne paie pas la force d'une relique gardée : une vie vide avec trois reliques rapporte zéro.
- [x] Une relique n'est jamais à la fois gardée et brisée ; un identifiant inconnu ou non tenu est ignoré.

## Tâche 5 — Le joueur simulé

- [x] `Simulateur.Politique` : fouiller ce qui n'a jamais été trouvé d'abord, puis les reprises ; accepter de fouiller un lieu
  important quand aucun creux ne s'est ouvert depuis dix minutes ; toujours avoir une tribu en voyage dès que possible, vers
  un lieu profond jamais vu, sinon vers le plus profond ; apprendre dès qu'un savoir est payable ; payer les travaux avec 30 % du débit ; garder la garde proposée ; nourrir
  le corail dans l'ordre.
- [x] Comparer avec `8-les-six` de l'outil. Le vrai noyau doit donner entre **14 et 24 h**, zéro à deux vies vides, sans compter
  l'effet de la plume et de la dent, que l'outil ne simule pas. Hors de cette plage : comprendre avant de continuer.
- [x] Test de non-impasse : un joueur qui brise tout pendant vingt vies, puis suit la garde proposée, finit le jeu.

## Tâche 6 — Les écrans

Construits derrière le drapeau, visibles seulement boucle active. Les textes suivent les règles de l'étape 1 : un verbe, un vrai
chiffre, et « pour cette vie » ou « pour toujours ».

- [x] **Fiche d'une cavité**, dans la fiche du lieu (`FicheDeCavite`, aujourd'hui écrite pour le seul passage des loches) : où en est la
  fouille, le temps restant, les cinq rangs, et **ce qu'elle coûte** : « Pendant la fouille, la Noue ne donne plus de mana : 18 %
  de ce que tu captes. » Si elle n'avance pas : « Sans travaux, la fouille n'avance pas. »
- [x] **Les murs des cavités**, sous le bouton de percée et dans l'objectif : « La roche ne cède pas encore. Trouve deux cavités du
  Gour : il t'en reste une. » Un toucher mène à la cavité. Cet objectif passe **avant** celui de renaître : le
  joueur ne doit jamais lire « rentre dans l'œuf » alors que seule une cavité manque.
- [x] **L'œuf** : les reliques tenues, les plus fortes cochées, et pour chacune les deux issues : « Gardée : ×2,25 à la prochaine
  vie. Brisée : 3 fragments. » Le total de fragments suit les cases. Une place laissée vide se dit, sans l'interdire.
- [ ] **Le corail**, sur l'organisme des Connaissances : une branche nourrie, d'une autre couleur, cachée jusqu'à la première
  relique brisée. Les fragments n'apparaissent nulle part avant ce moment.
- [x] **Vitrine** : d'où vient chaque relique, sa force, son éveil. Une relique qui dort dit : « Elle dort encore. »
- [x] **Annonces et retour d'absence** : cavité découverte, relique trouvée, fouille finie pendant l'absence.
- [x] **L'expédition** : pour chaque lieu, ce que la tribu rapportera, avant le départ : « Elle rapportera 3 de savoir et la lampe de
  nacre : ×1,3 sur toute la mare. » Puis la durée, et : « Si tu renais, elle rentre quand même, sans mana. »
- [x] **Les savoirs** : une liste à côté des Habitudes. Chacun dit son prix, son effet et ce qui manque : « Encore 2 de savoir : envoie
  une tribu. » Rien ne s'affiche avant le premier retour de voyage.
- [x] **Les trois murs du savoir**, sous le bouton de percée et dans l'objectif : « Plus bas, l'eau gèle. Il faut savoir tenir au froid. »
  Un toucher mène aux savoirs, ou à l'expédition s'il en manque.
- [x] « Connaissances » devient « Habitudes » à l'écran (le titre affiché était « Ce que tu sais ») ; aucun identifiant ne change.
- [x] Lexique : « corail » et « fragment » entrent au Codex §5 et sortent des mots morts (`LexiqueTests`). « Prestige » y reste.
- [x] `TextesVraisTests` couvre les reliques, les nœuds du corail et les trois connaissances.

Pas de nouveau dessin : les dix-sept cavités neuves n'existent que dans leur fiche. Seul le passage des loches se voit dans la
scène. Liste des dessins à prévoir pour l'étape 3.

## Tâche 7 — La bascule

Un seul commit, parce que ces règles ne tiennent qu'ensemble. **Pas de bascule tant que les six lieux ne sont pas remplis** : à
moitié faite, l'étape raccourcirait le jeu. L'auteur peut en revanche essayer la Noue et le Gour plus tôt, drapeau levé sur une copie.

**Essai du 2026-12-27, sur une copie** : boucle allumée, 28 tests échouent. Tous vérifient les anciennes règles : tirage des expéditions,
reliques par lieu ou par tribu, exploit qui rend une relique, amélioration des reliques, références de l'ancien jeu et son joueur simulé.

- [ ] Le drapeau passe à vrai, puis disparaît avec le code qu'il gardait.
- [ ] `Densite.Multiplicateur` rend 1 ; `HERITAGE_PAR_PALIER` et `MARGE_D_HERITAGE` disparaissent. Les densités restent enregistrées :
  un succès et les automatismes de retour les lisent.
- [x] Une percée vers un lieu déjà atteint ne demande ni cavité ni savoir : personne ne perd un accès.
- [ ] `Exploits.cs` reste et donne 4 fragments, une seule fois par lieu. Le tirage de relique au retour d'expédition part.
- [ ] L'amélioration des reliques, payée au Souffle, est retirée. Au chargement, son prix est **rendu en Souffle**, une seule fois
  (l'entrée est effacée dans la même opération).
- [ ] Une ancienne sauvegarde : ses reliques trouvées comptent comme des cavités connues ; celles qu'elle tient
  agissent avec leur nouvelle force. Aucune n'est perdue. Un exploit déjà réussi donne ses fragments.
- [ ] Les parties de recette (`outils/recette/parties`) se chargent toutes. Références de parité régénérées.
- [ ] L'outil de simulation arrête de poser ce que le jeu fait désormais lui-même, ou part s'il ne sert plus.

- [ ] **Une ancienne partie reçoit les savoirs des lieux qu'elle a déjà atteints**, une seule fois, avec un mot à l'écran de retour. Sans
  cela, une partie au fond perdrait un facteur de plusieurs millions.

**À surveiller** : ce que cette compensation laisse de perte. Mesurer sur `fond.json` et
`saumure.json` : elle doit retrouver son record en trois vies au plus. Sinon, le dire dans la carte de retour.

## Tâche 8 — Mesurer et mettre les documents d'accord

- [x] Finding 30 dans `docs/RESULTATS.md` : règles changées, temps, vies, vies vides, joueur qui brise tout.
- [x] Codex, GDD, noyau, ROADMAP (BACKEND et README décrivent le jeu allumé : à la bascule) : amendements datés. Retirer « décidé, pas encore codé » là où c'est codé.
- [ ] **[Unity]** suites EditMode et PlayMode ; captures : cavité avant, pendant et après, murs des percées, œuf, corail.
- [ ] **[Auteur]** jouer une partie neuve jusqu'à la vie 5, avec la grille ci-dessous.

**Le signal de renaissance** : dans une simulation à forces réduites de 10 %, le joueur est resté 17 h dans la même vie, parce que
les savoirs arrivaient encore et qu'il ne se croyait jamais bloqué. Le jeu ne doit pas compter l'arrivée d'un savoir comme une raison de rester.

## Comment on saura si c'est amusant

L'auteur joue, puis répond. Deux mauvaises réponses ou plus : on corrige la boucle avant d'aller plus loin.

1. Ai-je compris seul pourquoi l'Aven était fermé, et quoi faire ?
2. La première relique m'a-t-elle fait plaisir au moment où je l'ai trouvée ?
3. Ai-je hésité entre garder et briser ?
4. Suis-je revenu dans la Noue par envie, et pas seulement par obligation ?
5. Les reprises m'ont-elles ennuyé avant de devenir automatiques ?
6. Attendais-je le retour d'une expédition pour ce qu'elle rapportait ?
7. Ai-je su, à tout moment, à quoi sert chacune des quatre monnaies ?

**L'étape est finie quand** : suite pure et suites Unity vertes, partie simulée entre 14 et 24 h, **jamais plus courte que le jeu actuel** avec deux vies vides au plus, aucune
impasse, et l'auteur a répondu à la grille.

## Ce que cette étape ne fait pas

Dessins des nouvelles cavités, représentants, phase finale, choix de vie, règles propres à chaque
lieu, améliorations locales données par la cavité 2 (design §5) : elles viennent avec l'étape 3.
