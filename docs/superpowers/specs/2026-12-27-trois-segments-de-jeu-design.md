# Les segments de jeu : creuser, explorer, relier, fonder — design

**Date** : 2026-12-27, version 4 (travaux des anciens lieux simulés, renaissance en phase finale). **Statut** : direction en cours
de validation. Aucun code, aucune constante
changée. **[P]** = graine à régler au simulateur. **[appel]** = choix de Claude, à corriger librement.

## 0. Les quatre phases (décision de l'auteur, 2026-12-28)

> « Phase une, idle classique ; phase 2, exploration, déblocage de nouvelles cavités et début de collection de reliques ;
> phase 3, expédition, et on rentre dans une phase de collection et d'amélioration avec une nouvelle monnaie ; puis la
> phase 4, de gestion de civilisation. »

**Cette section prévaut** sur les suivantes là où elles divergent. Chaque phase s'ouvre devant le mur que la précédente ne
franchit plus, et s'annonce. Rien n'apparaît avant sa phase ; ce qui est ouvert le reste.

| Phase | S'ouvre | Mécanique principale | Ce qu'on gagne |
|---|---|---|---|
| 1. Creuser | au départ | la mare, les tribus, les creux | mana, Souffle |
| 2. Explorer | au creux 18, devant l'Aven | fouiller les cavités des anciens lieux ; **l'Aven demande deux cavités de la Noue** | reliques, fragments |
| 3. Voyager | au creux 30, devant la Fosse | les expéditions, une collection propre et les vingt-quatre savoirs | **savoir**, la nouvelle monnaie |
| 4. Fonder | au creux 62, à la pierre | confier une tâche à chaque peuple, bâtir, remplir la réserve | huit seuils, l'eau pure |

Confirmé par l'auteur le 2026-12-28 : la nouvelle monnaie de la phase 3 est le **savoir** ; les **fragments** viennent dès
la phase 2, avec les premières reliques brisées. Codé dans `Noyau/Phases.cs`, `Noyau/Royaume.cs` ; mesures : `RESULTATS.md`, Finding 31.

**Trois décisions de l'auteur, le même jour :**

1. **Une renaissance remet vraiment à zéro.** On repart avec un bonus, et on refait le trajet. La roche ne se rouvre jamais seule.
2. **Monter une tribu rapporte toujours**, au royaume aussi : elle produit plus.
3. **L'enchaînement** : explorer, découvrir une cavité, envoyer sa première expédition, puis **rencontrer un représentant**.

Codé : la première expédition ramène le représentant de l'eau basse. On lui cède 0, 25 ou 50 % du mana qui arrive, jusqu'à une
heure de toute la mare **[P]** ; ce don passe les vies. Accueilli, il double la mare pendant la première heure de chaque vie, et
son peuple prend une tâche au royaume. [appel] Le service d'origine, « une part du mana de la vie passée attend au réveil »,
est remplacé : cette somme aurait payé presque toute la descente, contre la décision 1.

## 0 bis. Dépenser le savoir (décisions de l'auteur, 2026-12-29)

**Statut : achats et cinq représentants codés, éteints** (`Reglage.BoucleDesReliques`). Décisions de l'auteur :

1. Le savoir est une **monnaie qu'on dépense où l'on veut** : faire évoluer une tribu à un stade supérieur, ouvrir une nouvelle
   zone, une nouvelle expédition ou une amélioration. Ceci remplace la liste de vingt-quatre savoirs achetés dans l'ordre.
2. **Aucune relique n'est emportée en voyage.** La ligne correspondante du §6, « Composer un voyage », est abandonnée.
3. Un représentant n'arrive **pas forcément à la première expédition** : il a des **conditions cachées** (niveau d'une tribu,
   reliques trouvées…) qui lient les systèmes entre eux. Ceci remplace le point 3 du §0 et la rencontre déjà codée de l'eau basse.

4. **Le jeu ne donne aucun indice** sur les conditions cachées.
5. **Le stade II reste gratuit**, ouvert par le niveau ; le III et le IV se paient en savoir. Prix ci-dessous acceptés.

### Les quatre achats [P]

| Achat | Prix en savoir | Condition | Effet |
|---|---|---|---|
| Tribu au stade III | 1 | tribu au niveau 50, lieu visité (ou un plus profond) | cette tribu produit ×3 |
| Tribu au stade IV | 2 | stade III, niveau 100 | toute la mare ×1,6 |
| Zone : Fosse, Faille, Saumure | 3, 5, 7 | Noue, Aven, Fosse visités | la descente continue |
| Expédition vers l'Aven, la Fosse, la Faille, la Saumure | 3, 5, 7, 9 | lieu d'avant visité | ce lieu devient une destination |
| Amélioration (les six règles des savoirs actuels) | 4 à 10 | lieu visité | une règle, sans multiplicateur |

Les effets et les stades achetés restent d'une vie à l'autre ; les niveaux, eux, repartent de zéro. Le stade II s'ouvre toujours
au niveau, gratuitement. Un stade III ou IV sans dessin (neuf tribus) agit quand même. Total : 142 savoirs.

### Mesures, du départ au fond

| Ce que le joueur achète d'abord | Temps |
|---|---|
| Les tribus | 24,7 h |
| Ce qui rapporte le plus | 23,7 h |
| Au hasard | 24,4 h |
| Les améliorations | 30,8 h |

Mesuré dans le jeu (`RESULTATS.md`, Finding 34). Le joueur simulé achète toujours d'abord le lieu qui le bloque.

### Les conditions cachées des représentants [appel] [P]

Vérifiées au retour d'une expédition : c'est toujours elle qui ramène le représentant. Rien à l'écran ne les annonce.
Heures mesurées dans le jeu, quand il arrive avant le fond.

| Représentant | Conditions | Remplies à |
|---|---|---|
| Eau basse | les loches au niveau 100, une tribu de la Noue au stade III, trois reliques de la Noue trouvées | 14,6 à 23,4 h |
| Eau d'orage | l'Aven visité, une de ses tribus au stade IV, trois de ses reliques trouvées | 15,5 à 24,8 h |
| Eau prise | la Fosse visitée, deux de ses tribus au stade III, deux de ses reliques trouvées, une relique éveillée | 19,5 à 23,6 h |
| Eau rouge | la Faille visitée, une de ses tribus au stade III, huit reliques brisées | 21,2 à 27,2 h |
| Eau close | la Saumure visitée, une de ses tribus au stade III, une relique tenue de chacun des cinq premiers lieux | 24,3 à 25,8 h, deux parties sur six |

## 1. Ce que l'auteur demande

- Une qualité réelle à chaque étape ; une fin, mais **le chemin compte plus que la fin**.
- Un jeu en **plusieurs segments**, chacun avec sa mécanique principale : la partie classique ;
  puis l'exploration, qui oblige à ré-améliorer les anciens lieux, ouvre des améliorations et des
  reliques, et **devient la principale source de progression** ; puis, une fois certaines reliques
  trouvées, les expéditions, qui changent de nouveau la mécanique principale.
- Un choix à chaque vie : production, exploration ou expédition.
- Les reliques se perdent, sauf quelques-unes ; les autres donnent des **fragments**, une nouvelle
  monnaie, qui ouvrent des améliorations dans le **corail de prestige**.
- Les expéditions ouvrent la descente **et d'autres zones reliées à la mare**, différentes des couches à
  creuser : un réseau souterrain, un royaume, qui justifie la croissance du héros.
- Pas de nouveaux mondes à dessiner : des **représentants** de ces zones.
- Ils mènent à une **phase finale** : gérer une civilisation et accumuler du mana jusqu'à la dernière
  amélioration, qui signe la fin du jeu.
- La durée totale n'est pas un critère. La qualité l'est.
- Premiers tests : **progression trop rapide** ; textes, bonus et explications **sans logique**.

## 2. Pourquoi le jeu actuel ne peut pas le faire

**Les reliques ne pèsent rien.** Avec toutes les reliques du jeu, une tribu produit au plus ×1,9
(1,20 × 1,15 × 1,25 × 1,10). La mémoire de profondeur, gagnée sans y penser, vaut ×28 millions au
fond (`1,4^51`), ×55 millions avec les deux connaissances. Ajouter du contenu d'exploration sans
toucher à ce rapport ne changerait rien : le joueur l'ignorerait à raison.

**Tout arrive en même temps et fait la même chose.** Cinq systèmes baissent le prix de creuser :
connaissances, techniques, améliorations de lieu, succès, et l'offre se répète dans cinq lieux sur
six (« … qui cède », « … nourricier », « … d'accueil », « … de croissance »). Le joueur lit des
noms différents pour quatre effets identiques.

**Trop rapide** : au simulateur, le Gour s'ouvre à 0,6 h, le fond est atteint en 10,4 h, et chaque vie
après la quatrième refait la même chose en environ 50 minutes.

**Les expéditions sont hors rythme** : 6 à 24 h dans les lieux profonds, pour des vies d'environ 1 h
de jeu actif, et la renaissance les annule.

## 3. Le principe

**Chaque segment change la question que le joueur se pose.** L'ancien segment ne disparaît pas : il
devient le carburant du suivant, et s'automatise.

| | I · Creuser | II · Explorer | III · Relier | IV · Fonder |
|---|---|---|---|---|
| Lieux | Noue, Gour (18 creux) | Aven, Fosse (24) | Faille, Saumure (20) | toute la mare, autour de la pierre |
| La question | Qu'est-ce que j'achète ensuite ? | Quel lieu je fais revivre ? Quelle relique je garde ? | Qui j'envoie, et que me demandent ces peuples ? | Je bâtis encore, ou j'accumule ? |
| Le geste principal | accueillir, améliorer, creuser | développer un lieu pour le fouiller | voyager, accueillir un représentant | confier une tâche à chaque peuple |
| Ce qui fait avancer | mana, Souffle | **reliques et fragments** | **les représentants** | **la civilisation** |
| Ce qui devient automatique | — | rachats du segment I | fouilles déjà réussies | la descente, les voyages |

Chaque segment suit quatre temps : un **avant-goût** dans le segment précédent, un **mur** que
l'ancienne méthode ne franchit plus, la **découverte** du nouvel outil, puis sa **maîtrise**.

### Trois monnaies, trois échelles

> **Amendé le 2026-12-27** : une quatrième, le **savoir**, rapportée par les expéditions dès l'étape 2. Elle est permanente et fait
> descendre plus profond. Le budget de puissance ci-dessous et le rôle des voyages au segment III sont à revoir avec elle
> (septième simulation).

| Monnaie | Vient de | Paie | Se perd |
|---|---|---|---|
| Mana | la mare, en continu | la vie en cours | à la renaissance |
| Souffle | la renaissance | la production de base | jamais |
| **Fragments** | les reliques qu'on laisse se briser | **des règles nouvelles**, dans le corail | jamais |

Le Souffle rend plus fort. Les fragments changent la façon de jouer. Si un achat au fragment n'est qu'un
pourcentage, il est au mauvais endroit.

### Le budget de puissance

Un creux coûte ×4,5 et ne rapporte que ×2,31 : il manque ×1,95 par creux, que la progression doit
fournir. Aujourd'hui la mémoire de profondeur (×1,4 par creux) en couvre la moitié. Répartition visée **[P]** :

| Part de l'écart fournie par (la phase IV ne creuse plus) | I | II | III |
|---|---|---|---|
| Souffle (la mémoire de profondeur disparaît) | 100 % | 40 % | 30 % |
| reliques et corail | — | **60 %** | 20 % |
| représentants | — | — | **50 %** |

Ordre de grandeur : pour couvrir 60 % des 24 creux du segment II, il faut environ dix gains de **×2,6** sur
toute la production, contre des reliques à ×1,10 ou ×1,25 aujourd'hui, le plus souvent sur un seul lieu.
**Trouver une relique doit se sentir immédiatement.**

### Ce que « qualitatif » veut dire

Sans cible de durée, le jeu se juge sur ces critères, vérifiables au simulateur ou en test :

1. **Chaque vie apporte du neuf** : un lieu, une cavité, une relique, un nœud, une eau, un chapitre.
2. **Chaque attente a une alternative** : devant un mur, il existe toujours une autre chose utile à faire.
3. **Aucune mécanique ne survit à sa maîtrise** : quand un geste n'est plus une décision, il s'automatise.
4. **Chaque renaissance pose un vrai choix.**
5. **Le joueur sait dire pourquoi il est bloqué**, et ce qui le débloquera.

## 4. Segment I — Creuser

C'est le jeu actuel, allégé et ralenti au bon endroit.

- **Démarrage vif, suite plus longue** : premier creux en 2 à 3 minutes en touchant l'eau (déjà le cas) ; première
  renaissance vers 2 h.
- **Un seul système par rôle** (§8) : au début, le joueur ne voit que accueillir, améliorer, creuser.
- **Avant-goût de l'exploration** : le passage des loches, au creux 3, déjà dans le jeu.
- **Le mur** : la percée vers l'Aven demande, en plus du mana, **le galet chantant**, relique de la
  Noue. On ne le trouve qu'en fouillant la Noue. Le joueur ne peut donc pas manquer le changement.

## 5. Segment II — Explorer

### La boucle

> développer un lieu → fouiller une cavité → tenir une relique → renaître : **la garder ou la
> laisser se briser** → nourrir le corail → fouiller mieux

### La fouille

Chaque lieu cache **trois cavités** (dix-huit en tout). Une cavité découverte se **fouille** :

1. Une seule fouille à la fois, dans la cavité choisie.
2. **Seuls les travaux faits dans cette cavité font avancer la fouille** : cinq rangs au plus, payés en mana,
   perdus à la renaissance. Le premier rang se paie au prix du moment où la cavité se découvre, chaque
   suivant au prix d'un creux plus bas. Ni Souffle, ni reliques, ni niveaux ne remplacent un rang.
3. Pendant la fouille, les tribus du lieu ne donnent plus de mana.
4. La fouille n'apparaît **qu'après l'ouverture du Gour** : fouiller son seul lieu productif bloquerait le début.
5. **La première fouille d'une cavité garde son avancement** d'une vie à l'autre. Terminée, la cavité reste
   ouverte pour toujours, avec l'amélioration locale qu'elle débloque.
6. À chaque vie suivante, sa relique s'y reforme. La reprendre demande une fouille **deux fois plus
   courte** **[P]**, toujours selon les travaux refaits dans cette vie.

La règle 2 porte tout le segment : le joueur doit **réinvestir dans l'ancien lieu**, et une fouille garde une durée
que la richesse n'efface pas. La règle 6 allège les vies suivantes sans rendre la garde inutile.

Les travaux sont les **nouvelles améliorations** des anciens lieux. Chacun se voit : on étaye, on déblaie, on
éclaire la cavité. Ils ne sont jamais de simples « +x % ».

L'écran dit toujours ce que la fouille coûte en mana et, devant le mur, que c'est elle qui ouvre la roche.

| Cavité | Se découvre quand | Donne |
|---|---|---|
| 1 | une tribu du lieu est connue et son creux ouvert | une relique |
| 2 | toutes les tribus du lieu ont atteint le niveau 50 | une relique, une amélioration locale |
| 3 | une relique **d'un autre lieu** est tenue | une relique majeure |

Le graphe des exigences doit être vérifié par un test : aucun cycle, aucune impasse.

### Garder ou briser

Une relique agit toute la vie où on la tient. Dans l'œuf, le joueur en **garde une** (jusqu'à quatre grâce
au corail). Les autres se brisent et donnent des **fragments** :

| Relique | Fragments **[P]** | Première fois |
|---|---|---|
| de la cavité 1 | 1 | ×3 |
| de la cavité 2 | 2 | ×3 |
| de la cavité 3 | 4 | ×3 |

- **Garder** : la prochaine vie démarre plus fort, et la relique **s'éveille** : +50 % de sa force par vie où elle
  est gardée, deux fois au plus **[P]**. La briser remet son éveil à zéro. **Briser** : toutes les vies suivantes s'enrichissent.
  C'est la décision qui manque aujourd'hui au moment de renaître.
- La prime de première fois pousse à la variété plutôt qu'à refaire la même cavité.
- **On ne perd jamais un accès** : un mur ouvert par une relique reste ouvert, même si elle se brise.
- Une vie sans fouille ne donne aucun fragment : renaître à vide ne rapporte toujours rien.

### Les reliques

*De force* (×2 à ×3 sur toute la production) ou *de règle*. Premières propositions **[appel]** :

| Relique existante | Rôle |
|---|---|
| le galet chantant (Noue) | ouvre la percée vers l'Aven |
| la graine de nénuphar (Noue) | force : ×2 |
| l'écaille de cristal (Gour) | voyage 1 : on voit où mènent les eaux |
| la dent de lamproie (Gour) | les travaux d'une cavité servent aussi à celle du lieu juste au-dessus |
| l'ammonite qui luit (Aven) | force : ×2,5 |
| le verre de foudre (Aven) | voyage 2 : une tribu peut partir dans le noir |
| le cristal de givre (Fosse) | un lieu choisi garde la moitié de ses niveaux à la renaissance |
| la cité taillée (Fosse) | voyage 3 : une tribu sait revenir |

Avoir **trouvé** les trois reliques de voyage, même brisées depuis, ouvre les expéditions.

### Le corail

L'organisme des Connaissances existe déjà à l'écran et pousse comme un corail. On n'ajoute donc pas un
second arbre : **un seul corail, deux façons de grandir**.

- **Les branches apprises** : les cinq actives d'aujourd'hui, par l'usage. Inchangées.
- **Les branches nourries**, payées en fragments. La branche Construction, qui dort faute de contenu,
  devient celle du royaume.

| Branche nourrie | Exemples de nœuds **[appel]** |
|---|---|
| **Fouille** | deux fouilles à la fois · les cavités connues se fouillent seules · une fouille laisse la moitié du mana |
| **Reliques** | garder 2, 3, puis 4 reliques · deux reliques d'un même lieu se renforcent · choisir laquelle se reforme |
| **Royaume** (segments III et IV) | deux voyages à la fois · emporter une relique de plus · un peuple tient deux tâches |

Quinze nœuds environ. Chacun ouvre une possibilité ou retire une corvée ; aucun n'est un simple « +x % ».

## 5 bis. Refonte du corail (2026-12-30) [codé, éteint avec la boucle]

Demande de l'auteur : le corail finissait trop tôt (14,1 h) ; il doit être un arbre d'améliorations, avec quelques noyaux de
bonus à niveau infini, « avec plein de choses ». Remplace « Le corail » du §5, y compris « aucun n'est un simple +x % ».

- **Un pied commun, puis six branches.** Le pied porte ce dont toute partie a besoin. Le mettre dans les branches faisait un
  piège : ne nourrir que l'Œuf menait au fond en 56 h, contre 28 h depuis.
- **Une branche se divise.** Un nœud s'ouvre quand celui d'avant est nourri ; plusieurs s'offrent à la fois.
- **Des noyaux sans fin**, ouverts en cours de branche. Chaque niveau coûte 30 % de plus que le précédent.
- **Les reliques profondes valent plus** : ×1,6 fragments par lieu, soit environ dix fois plus dans la Saumure que dans la Noue.
- **Voyages** s'ouvre au premier retour d'expédition, **Royaume** au dernier creux.

| Branche | Nœuds (prix en fragments) | Noyau sans fin, par niveau (prix du premier) |
|---|---|---|
| **Le pied** | Tu gardes 2 reliques en renaissant (4) ; Tu mènes 2 fouilles à la fois, chacune dans son lieu (8) ; Tu gardes 3 reliques en renaissant (12) | — |
| **Les reliques** | Deux reliques d’un même lieu, tenues ensemble, font produire toute la mare ×1,5 (35) ; Tu gardes 4 reliques en renaissant (90) ; Une relique gardée peut s’éveiller 3 fois au lieu de 2 (200) ; Tu gardes 5 reliques en renaissant (600) ; Trois reliques d’un même lieu, tenues ensemble, font encore produire toute la mare ×1,5 (150) ; Tu peux fondre 3 reliques dans une même relique au lieu de 2, si tu sais fondre (180) ; Chaque éveil ajoute 75 % de sa force à une relique, au lieu de 50 % (350) | +2 % de mana par relique tenue (30) |
| **La fouille** | Une cavité déjà fouillée se reprend seule dès que tu paies ses travaux, dans un lieu qui donne au plus 15 % de ton mana (25) ; Un lieu fouillé donne encore 50 % de son mana (70) ; Tu mènes 3 fouilles à la fois, chacune dans son lieu (190) ; Un lieu fouillé donne encore tout son mana (480) ; Les travaux des cavités coûtent 25 % de moins (40) ; Chaque cavité déjà fouillée commence la vie avec un rang de travaux de plus (110) ; Refouiller une cavité connue demande 25 % de travail en moins (160) | fouilles 10 % plus rapides (20) |
| **La mare** | Une tribu accueillie arrive au niveau 10 (15) ; Une tribu accueillie arrive au niveau 25 (60) ; Une tribu accueillie arrive au niveau 50 (240) ; Accueillir une tribu coûte 25 % de moins (45) ; Faire grandir une tribu coûte 10 % de moins (120) ; Une tribu au stade III produit ×4 au lieu de ×3 (220) | toute la mare donne ×1,25 mana (25) |
| **Les voyages** | Les expéditions durent 15 % de moins (20) ; Une expédition qui rapporte du savoir en rapporte 1 de plus (50) ; Les expéditions durent 30 % de moins (140) ; Une expédition qui rapporte du savoir en rapporte 2 de plus (260) ; Une expédition rapporte aussi des fragments : 1 depuis la Noue, 6 depuis la Saumure (40) ; Une expédition rapporte aussi des fragments : 2 depuis la Noue, 12 depuis la Saumure (200) | expéditions 5 % plus rapides (30) |
| **L’œuf** | Une relique brisée donne 50 % de fragments en plus (30) ; La première fois que tu brises une relique, elle donne ×5 fragments au lieu de ×3 (45) ; Une relique brisée donne 150 % de fragments en plus (220) ; +100 % de Souffle à chaque renaissance (100) | +50 % de Souffle à chaque renaissance (25) ; +10 % de fragments par relique brisée (50) |
| **Le royaume** | Les ouvrages du royaume demandent 25 % de moins (150) ; Les peuples qui veillent comptent 50 % de plus (200) ; Les peuples qui bâtissent travaillent 50 % de plus (250) ; Les peuples qui captent donnent 25 % de plus (300) ; Les peuples qui purifient donnent 25 % de plus (400) | tous les peuples travaillent 5 % de plus (150) |

Prix et valeurs [P] : `Noyau/Donnees/RegistreDuCorail.cs` fait foi. Mesures : Finding 35.

## 6. Segment III — Relier

### Des représentants, pas de nouveaux mondes

Sous la roche, d'autres eaux touchent la mare. **Le joueur n'y va jamais** : une tribu part en expédition, et en
revient avec quelqu'un. Chaque eau n'existe à l'écran que par son **représentant**, qui vient vivre au refuge.
À dessiner : un personnage et sa place au refuge, pas un lieu.

1. **Rencontrer** : une expédition trouve le chemin et ramène le représentant.
2. **Répondre** : il a une demande, propre à son eau. Le joueur y répond **avec ce qu'il a dans la mare**.
   L'avancement est conservé d'une vie à l'autre.
3. **Accueillir** : il s'installe pour toujours, rend un service, et son peuple rejoint le royaume.

### Cinq représentants, cinq façons de jouer

La règle de chacun prolonge la magie d'un lieu.

Demandes et services des quatre derniers : acceptés par l'auteur et codés le 2026-12-29.

| Représentant de | Sa demande | Ce que le joueur fait | Son service |
|---|---|---|---|
| **L'eau basse** (Courant) | son eau se vide | lui cède une part de son débit de mana, plus ou moins vite | la première heure de chaque vie, toute la mare donne deux fois plus (§0) |
| **L'eau d'orage** (Éclat) | les siens n'osent plus sortir | fait partir 5 expéditions pendant ses orages : 10 minutes toutes les 30 | une expédition qui rapporte du savoir en rapporte 1 de plus |
| **L'eau prise** (Gel) | personne n'y tient plus parole | garde la même relique pendant 3 renaissances de suite ; la glace suspend le compte | une tribu choisie à chaque vie donne ×3 |
| **L'eau rouge** (Braise) | tout s'y consume | lui donne 5 reliques, sans fragments | une relique brisée donne ×1,5 fragments |
| **L'eau close** (Sel) | elle a tout oublié | tient en même temps 2 reliques de chacun des cinq premiers lieux | une relique de plus est gardée |

L'eau d'orage a déjà son représentant dans le GDD (§8) : l'anguille électrique, première venue d'ailleurs.

### Pourquoi ils comptent dans l'histoire (2026-12-29) [appel]

Demandé par l'auteur ; la proposition et les textes sont provisoires. Douze chapitres, codés.

- **Un seul mal.** Une eau baisse, une gronde, une se fige, une brûle, une oublie. Personne ne sait pourquoi. À la pierre, le
  héros comprend : elles viennent toutes d'elle, et se chargent en chemin.
- **Un geste chacun.** En croyant demander de l'aide, chacun lui apprend quelque chose : **céder, attendre, tenir parole,
  renoncer, se rappeler**. Il n'avait jamais fait que prendre et descendre.
- **Les cinq gestes font l'offrande.** Le Codex laissait un trou : personne ne lui a dit comment on donne à la pierre. Eux, si.
- **Il n'est plus seul.** Chaque peuple accueilli ajoute 25 % au Souffle des renaissances et prend une tâche autour de la pierre.

Deux chapitres par eau (la rencontre, le geste), plus « Cinq eaux » à la pierre et « Cinq gestes » à la première offrande, ces
deux-là **seulement si les cinq sont accueillis**. La fin s'ouvre sans eux : le jeu ne le dit pas, et ne punit pas. Les
représentants ne parlent pas : le premier à parler reste l'esprit (acte VIII).

### Les représentants ouvrent la descente

Les vingt creux de la Faille et de la Saumure forment cinq tronçons de quatre, trop durs pour être pris
d'en haut. **Chaque représentant accueilli apprend au royaume à en ouvrir un.** Le mana paie ensuite les
creux, comme avant. Le royaume n'est donc pas une activité à part : **c'est lui qui descend.**

### Composer un voyage

- **La destination**, qui annonce la force et la magie demandées.
- **La tribu**, avec la magie de son lieu et une force selon son niveau.
- ~~Une à trois reliques emportées.~~ Refusé par l'auteur le 2026-12-29 (§0 bis).

Le joueur sait avant de partir si le voyage réussira : pas de dé, un voyage trop faible ne part pas. La
force en trop rapporte des fragments. Durées de 30 minutes à 8 heures **[P]**. **La renaissance n'annule
plus un voyage** ; tout est figé au départ. Une relique en voyage n'est ni gardée ni brisée : elle revient.

### Le royaume fait grandir le héros

Le Codex donne déjà la raison. Le Souffle est ce que le vivant exhale ; la légitimité du héros vient de
ceux qu'il accueille, pas de sa force (acte IV).

- **Chaque peuple accueilli exhale vers lui** : le Souffle de chaque renaissance augmente nettement.
- **Ses quatre éveils** (runes, voile, étincelles et anneau, aura) suivent le royaume au lieu d'un simple
  compte de renaissances : le premier à la première renaissance, les autres au premier, au troisième et au cinquième
  représentant.
- **Son corps le raconte** : le joueur voit qu'il grandit parce qu'on compte sur lui.
- **Le refuge devient le centre** : c'est là que vivent les représentants, et là que naît la phase IV.

**Limite du récit** : jusqu'à l'acte VIII, le jeu ne révèle ni l'extérieur, ni le continent, ni les autres
domaines de la marraine. Les représentants viennent d'eaux **sous la même roche** et ne savent rien de plus.

## 6 bis. Phase IV — Fonder

Elle commence quand le héros atteint la pierre, avec les cinq représentants autour de lui. Il n'y a plus de roche
à ouvrir. Le Codex dit déjà qu'il passe la fin de sa dernière vie à dédier tout ce qu'il possède (acte IX) ; cette
phase en fait un jeu.

> **Codé le 2026-12-28, boucle éteinte.** Les **six peuples** de la mare y tiennent les tâches ; les représentants (§6)
> n'existent pas encore, sauf celui de l'eau basse, qui apporte un septième peuple. Reste à faire : le royaume qui change
> à l'écran à chaque seuil.

### La question : bâtir, ou accumuler ?

Jusqu'ici, tout mana gagné était aussitôt dépensé. Ici, pour la première fois, **le mana mis de côté est le but**.

- **La réserve** : le mana dédié à la pierre s'y accumule et n'en ressort pas.
- **Les tâches** : chaque tribu et chaque peuple accueilli reçoit une tâche. Le joueur arbitre entre elles.
- **Bâtir** accélère tout le reste mais prend du mana ; **dédier** rapproche la fin.

| Tâche | Ce qu'elle fait | Portée le mieux par |
|---|---|---|
| **Capter** | produit le mana | la Noue, le Gour |
| **Bâtir** | élève les ouvrages du royaume | la Fosse, la Faille |
| **Veiller** | garde le rendement stable quand la population grandit | l'Aven, les représentants |
| **Purifier** | une part du mana dédié compte davantage | la Saumure |

**Les seuils** (2026-12-29) [appel] : la pierre prend la mesure de la mare à la première arrivée, et chaque seuil franchi multiplie la
production par 3. Sans cela, la phase durait de moins d'une heure à plus de cinquante, selon la dernière vie du joueur.

Pas de famine, de révolte ni de perte : une mauvaise répartition ralentit, elle ne punit pas.

### Renaître reste possible, jamais nécessaire

La phase peut se jouer **en une seule vie**. Le joueur peut aussi renaître, autant qu'il veut, pour cumuler des
bonus de prestige.

| À la renaissance | |
|---|---|
| **Restent** | la réserve, les paliers franchis, les ouvrages, les représentants |
| **Se perdent** | le mana non dédié, les niveaux des tribus, les travaux |
| **Se gagnent** | Souffle et fragments, comme avant, et les derniers nœuds du corail |

- Ce que le joueur a dédié n'est **jamais** perdu : renaître retarde la fin, ne l'éloigne pas.
- La descente se refait en entier, plus vite grâce aux bonus (§0, décision 1).
- Le récit ne dit « sa dernière vie » qu'au huitième palier : c'est celle où le joueur a décidé de finir.

*Critère* : une partie sans renaissance et une partie avec quelques-unes doivent se valoir. Si renaître est toujours
le plus rapide, la phase redevient la boucle d'avant ; si c'est toujours plus lent, le choix est faux.

### Huit paliers jusqu'à la fin

Les huit offrandes actuelles deviennent les **huit paliers de la réserve**. Chacun change le royaume à l'écran
et ouvre un ouvrage, un peuple par peuple ; le récit des actes VII à IX garde sa place. Le huitième est la
**dernière amélioration, l'eau pure** : il franchit, et le jeu se termine.

- La dernière amélioration est **visible dès le premier palier**, avec son prix et le temps restant au débit
  courant. Le joueur voit la fin approcher et choisit son chemin.
- Ce qu'il a fait avant compte : reliques gardées, corail et services des représentants fixent son départ.
- Cette phase doit rester la plus courte des quatre : elle conclut, elle ne recommence pas un jeu.
- Après la fin, la partie reste ouverte et le royaume continue de vivre.

*Risque* : une longue attente devant une barre. Critère : à chaque palier, au moins une nouvelle décision, et la
bonne répartition doit changer d'un palier à l'autre.

## 7. Le choix de vie

Dans l'œuf, à chaque renaissance, le joueur choisit ce que cette vie cherchera.

| Choix | Ce qu'il change **[P]** | Ce qu'on y perd | Quand le prendre |
|---|---|---|---|
| **Creuser** | production ×2, Souffle ×1,5 | fouille deux fois plus lente | un prix en mana me bloque |
| **Explorer** | fouille ×3 ; les tribus des anciens lieux commencent au niveau 10 | Souffle divisé par deux | une relique me manque |
| **Relier** | un voyage de plus à la fois, demandes avancées deux fois plus vite | production −30 % | un représentant me bloque |

- Le choix **apparaît avec son segment** : aucun au segment I, deux au II, trois au III. Il n'y a
  donc rien à expliquer avant que ce soit utile.
- Il est **lié au mur du moment** : le jeu dit ce qui bloque, le joueur décide.
- Il est figé pour la vie, sans perte durable : premières fouilles, voyages et demandes sont conservés.
- **Peu de préparation** : trois jeux de multiplicateurs sur des systèmes déjà construits, sans
  contenu propre. Il se fait en dernier.

*Risque* : si un choix est toujours le meilleur, c'est un faux choix. Critère au simulateur : sur une
partie, aucun ne doit être optimal dans plus de 60 % des vies des segments II et III.

## 8. Des bonus qui ont un sens

### Un système, un rôle

| Système | Son seul rôle | Payé en | Durée |
|---|---|---|---|
| Travaux d'une cavité | faire avancer sa fouille | mana | la vie |
| Niveaux des tribus | production d'une tribu | mana | la vie |
| Améliorations de lieu | la règle propre du lieu | mana | la vie |
| Connaissances | coûts en moins, automatismes | usage | toujours |
| Souffle | production de base | Souffle | toujours |
| Reliques | grands multiplicateurs de la vie | fouille | la vie, sauf gardées |
| Corail nourri | règles nouvelles, corvées en moins | fragments | toujours |
| Représentants | services, Souffle, ouverture des tronçons | leur demande | toujours |
| Réserve (phase IV) | mener à la dernière amélioration | mana dédié | toujours |
| Succès | marquer un moment, **aucun effet chiffré** | — | toujours |

**Supprimés** : les quatre techniques achetées au mana (doublons des connaissances), les remises de 2 %
des succès, les réductions de coût des lieux. La branche Construction devient Royaume.

### Chaque lieu a sa règle

Elle vient de sa magie (Codex §2), pour que le nom dise l'effet.

| Lieu | Magie | Ce que font ses améliorations **[appel]** |
|---|---|---|
| Noue | Sève, faire pousser | ses tribus produisent plus. Simple : c'est là qu'on apprend. |
| Gour | Courant, porter | une part de la production de la Noue s'ajoute à celle du Gour |
| Aven | Éclat, éclairer | toutes les fouilles avancent plus vite |
| Fosse | Gel, figer | des niveaux sont conservés à la renaissance, dans un lieu choisi |
| Faille | Braise, transformer | les niveaux d'une tribu se changent en force de voyage |
| Saumure | Sel, conserver | une relique emportée continue d'agir en partie dans la mare |

Le Gour donne une première raison de ré-améliorer la Noue **avant** l'exploration.

### Règles d'écriture

1. **L'effet d'abord, chiffré**, avec sa cible. L'image ensuite, sur une autre ligne.
2. **Le vrai gain** du prochain rang, jamais un total présenté comme un gain.
3. **Un seul verbe par action.** Aujourd'hui le même geste se dit accueillir, convaincre et rallier.
   Proposition : **Accueillir** à l'écran, déjà majoritaire ; le récit garde les autres.
4. **Dire ce qui dure** : « cette vie » ou « pour toujours ».
5. Aucun texte ne parle d'une mécanique retirée ou qui n'existe pas encore.

| Texte actuel | Le problème | Réécriture (avec les règles actuelles) |
|---|---|---|
| Le percement guidé : « creuser te coûte presque un tiers de moins » | c'est le total des trois rangs ; celui-ci retire 12,5 % | « Creuser coûte 12,5 % de moins. Pour toujours. » |
| La renommée grandit : « accueillir te coûte moitié prix » | même erreur : ce rang retire 29 % | « Accueillir coûte 29 % de moins. Pour toujours. » |
| Rentrer à l'heure : « l'eau garde davantage de ce que tu as porté » | parle de la capacité, supprimée | « La mare se souvient d'un creux de plus : production ×1,4. Pour toujours. » |
| Ce qui reste : « l'eau se souvient un peu mieux de toi » | même effet que le précédent, illisible | à fusionner avec lui |
| Cent vairons : « Ils ne repartiront plus. Jamais. » | faux : ils partent à la renaissance ; seul un bonus de +3 % reste | « Cent vairons. Toute la mare produit 3 % de plus, pour toujours. » |
| Vasques de croissance : « améliorer coûte 10 % de moins » | le nom évoque la croissance, l'effet est un prix | supprimé (une règle par lieu) |

## 9. Ce que vit le joueur

| Moment | Ce qui se passe |
|---|---|
| Vie 1 | Premier creux en quelques minutes. Les loches montrent un passage. |
| Les vies suivantes | Le Gour se développe, et rend la Noue de nouveau utile. |
| Le mur de l'Aven | La percée demande le galet chantant. Retour dans la Noue, première fouille. |
| La première relique | La production bondit, l'Aven s'ouvre. |
| La renaissance d'après | Garder ou briser ? Premiers fragments, le corail prend une couleur nouvelle. |
| Segment II | On alterne descente et fouille. Les anciens lieux changent à vue d'œil. |
| Fond de la Fosse | Les trois reliques de voyage sont connues. Une tribu part, et ne revient pas seule. |
| Segment III | Le refuge se peuple de représentants. Chacun ouvre un morceau de la descente. |
| La pierre | Il n'y arrive pas seul. Il fonde un royaume, et renaît encore s'il le veut. |
| La dernière amélioration | L'eau pure. Il franchit. Fin du jeu. |

## 10. Décisions antérieures que ceci remplace

À confirmer, car elles sont écrites dans les documents ou les tests :

- reliques gardées par un achat au Souffle (spec du 2026-11-27) : c'est le corail qui le permet ;
- « aucune monnaie nouvelle » (Codex §2 et §5, GDD §4) : les fragments s'ajoutent ;
- « corail », mot interdit, et l'arbre permanent qui ne s'achète jamais (Codex §5, GDD §11, noyau §6) ;
- les liaisons entre eaux s'effondrent à la renaissance (GDD §8.3) : un représentant accueilli reste ;
- les huit offrandes de la pierre (BACKEND lot 5) deviennent les paliers de la phase IV ;
- portails en réserve, non bloquants (roadmap §7) : ils deviennent le segment III, sans temples ni alliés ;
- expéditions ouvertes à douze creux, qui rapportent du mana et une relique par chance (même spec),
  avec un rendement de 95 à 125 % (#65) ;
- expédition annulée par la renaissance (GDD, amendement du 2026-12-09 bis) ;
- choix de vie sans multiplicateur (#98) ;
- améliorations de la Noue en production seule, étendues aux autres lieux à terme (#162) ;
- ordre J1 à J5 de la roadmap : la refonte passe **avant** la recette et la vraie partie ;
- la production héritée de la profondeur atteinte (mémoire de profondeur) disparaît ; la densité reste dans le
  récit, son effet en jeu est à redéfinir.

Ne changent pas : le noyau pur et calculé en un pas, les 62 creux, les 21 tribus, les neuf actes,
aucun combat, le Souffle qui n'ouvre jamais la roche.

**À surveiller** : le refuge se propose au creux 37, dans la Fosse, et tient la Noue ouverte ; il
aidera les fouilles. Les chapitres liés à la profondeur se décaleront en temps, pas en ordre.

## 11. Construire dans l'ordre

Chaque étape se joue seule et se juge sur les critères du §3 avant la suivante.

1. **Nettoyer** : doublons et réductions de prix retirés, textes réécrits.
   **Codé le 2026-12-27** (reste la vérification dans Unity).
   Plan : `docs/superpowers/plans/2026-12-27-etape-1-nettoyer.md`.
2. **La boucle entière** : dix-huit cavités dans les six lieux, garder ou briser, les premiers nœuds du
   corail, les murs de cavités et de savoir. **Le bonus de profondeur disparaît ici**, partout, remplacé par le savoir que
   rapportent les expéditions. Plan : `docs/superpowers/plans/2026-12-27-etape-2-boucle-des-reliques.md`. C'est ici qu'on saura si le segment II est amusant.
3. **Le segment II complet** : règles propres à chaque lieu, dessins des cavités, budget de puissance. (Les cavités de l'Aven et
   au-delà sont passées à l'étape 2 : à moitié faite, elle raccourcirait le jeu.)
4. **Un seul représentant**, celui de l'eau basse, du voyage jusqu'à l'accueil.
5. **Les quatre autres**, et les éveils du héros.
6. **La phase IV**, d'abord au simulateur.
7. **Le choix de vie.**

**Tests à prévoir** : fouille, voyage et demande identiques en un pas de 8 h ou en petits pas ; aucune
impasse dans les exigences ; aucun moyen de tirer des fragments d'une vie vide ; migration des sauvegardes ;
parts du budget de puissance mesurées par segment.

**Risques** : trois monnaies et un corail à deux régimes peuvent embrouiller, d'où une révélation stricte
(les fragments n'existent pas à l'écran avant la première relique brisée). Les
représentants réduisent l'art à cinq personnages, mais leurs cinq demandes restent cinq mécaniques à régler.

**Simulé** : la boucle du segment II, jusqu'au fond de la Fosse
(`docs/etudes/2026-12-27-simulation-de-la-boucle-des-reliques.md`). Elle est environ deux fois plus longue
qu'aujourd'hui, et presque chaque vie apporte du neuf. Elle demande de **supprimer la mémoire de profondeur** (×1,4 par
creux) et de redéfinir les trois nœuds de Connaissances qui en dépendent.
**Non simulé** : les reliques de règle, les segments III et IV, le choix de vie.

## 12. Décisions de l'auteur (2026-12-27)

1. **Reliques** : pas permanentes. Quelques-unes se gardent, les autres donnent des fragments pour le
   corail de prestige. Une nouvelle monnaie est permise.
2. **Expéditions** : elles ouvrent la descente, et d'autres zones reliées à la mare mais différentes des
   couches, pour un réseau souterrain et un royaume qui justifie la croissance du héros.
3. **Durée** : sans importance. Le jeu doit être bon, court ou long.

4. **Corail** : un seul, à deux façons de grandir.
5. **Eaux voisines** : pas de nouveaux mondes dessinés, des représentants.
6. **Fin** : une phase de civilisation et d'accumulation de mana, close par une dernière amélioration. Elle se joue
   sans renaissance, mais renaître reste permis pour cumuler des bonus de prestige.
7. **Bonus de profondeur** : supprimé, dans la même livraison que la boucle des reliques.
8. **Expéditions** : elles rapportent toujours autre chose que du mana, du savoir ou des reliques.
   **Le savoir achète de nouvelles améliorations et il est nécessaire pour vraiment progresser.**
9. **Noms et effets des six premières cavités** (plan de l'étape 2) : validés pour le moment.
10. **Un nouvel axe de jeu ajoute du contenu, il n'en retire pas** : la partie ne peut pas en sortir plus courte.

**Reste ouvert** : les tâches de la phase IV (§6 bis) ; les cinq demandes et leurs personnages (§6).
