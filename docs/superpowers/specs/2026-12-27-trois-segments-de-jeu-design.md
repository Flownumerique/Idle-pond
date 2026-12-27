# Trois segments de jeu : creuser, explorer, relier — design

**Date** : 2026-12-27, version 2 (réponses de l'auteur intégrées, §12). **Statut** : direction en cours
de validation. Aucun code, aucune constante
changée. **[P]** = graine à régler au simulateur. **[appel]** = choix de Claude, à corriger librement.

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

| | I · Creuser | II · Explorer | III · Relier |
|---|---|---|---|
| Lieux | Noue, Gour (18 creux) | Aven, Fosse (24) | Faille, Saumure (20) et les **eaux voisines** |
| La question | Qu'est-ce que j'achète ensuite ? | Quel lieu je fais revivre ? Quelle relique je garde ? | Qui j'envoie, et quel royaume je bâtis ? |
| Le geste principal | accueillir, améliorer, creuser | développer un lieu pour le fouiller | composer un voyage, unir une eau |
| Ce qui fait avancer | mana, Souffle | **reliques et fragments** | **le réseau** |
| Ce qui devient automatique | — | rachats du segment I | fouilles déjà réussies |

Chaque segment suit quatre temps : un **avant-goût** dans le segment précédent, un **mur** que
l'ancienne méthode ne franchit plus, la **découverte** du nouvel outil, puis sa **maîtrise**.

### Trois monnaies, trois échelles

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

| Part de l'écart fournie par | I | II | III |
|---|---|---|---|
| mémoire de profondeur + Souffle | 100 % | 40 % | 30 % |
| reliques et corail | — | **60 %** | 20 % |
| réseau | — | — | **50 %** |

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

- **Démarrage vif, suite plus longue** : premier creux en 2 à 3 minutes en touchant l'eau ; première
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
2. **Seule la vitalité de ce lieu fait avancer la fouille.** Elle dépend des niveaux des tribus du lieu
   et de ses améliorations locales, et de rien d'autre : ni Souffle, ni mémoire de profondeur, ni
   production des autres lieux.
3. Pendant la fouille, les tribus du lieu ne donnent plus de mana.
4. **La première fouille d'une cavité garde son avancement** d'une vie à l'autre. Terminée, la cavité reste
   ouverte pour toujours, avec l'amélioration locale qu'elle débloque.
5. À chaque vie suivante, sa relique s'y reforme. La reprendre demande une fouille **cinq fois plus
   courte** **[P]**, toujours selon la vitalité du lieu.

La règle 2 porte tout le segment. Un joueur très riche ne peut pas payer une fouille ; il doit
revenir **ré-améliorer l'ancien lieu**. La règle 5 évite de refaire toute l'exploration à chaque vie.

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

- **Garder** : la prochaine vie démarre plus fort. **Briser** : toutes les vies suivantes s'enrichissent.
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
| la dent de lamproie (Gour) | une fouille prend aussi la vitalité du lieu juste au-dessus |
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
| **Royaume** (segment III) | deux voyages à la fois · emporter une relique de plus · une tribu peut s'installer dans deux eaux |

Quinze nœuds environ. Chacun ouvre une possibilité ou retire une corvée ; aucun n'est un simple « +x % ».

## 6. Segment III — Relier

### Les eaux voisines

Sous la roche, d'autres eaux touchent la mare. Ce ne sont pas des couches : **on ne les creuse pas, on
s'y relie.** Elles s'étendent sur les côtés, chacune petite, avec son peuple et son problème.

| | Un lieu de la mare | Une eau voisine |
|---|---|---|
| On y entre | en creusant, au mana | par une expédition |
| On y progresse | creux après creux | en résolvant **son** problème |
| Elle donne | du mana | **un service**, et un peuple pour le royaume |
| À la renaissance | se referme | **reste unie** : la roche qui se referme est celle de la mare |

### Trois étapes par eau

1. **Relier** : une expédition trouve le chemin.
2. **Installer** : une tribu du joueur part y vivre pour cette vie. Elle ne produit plus dans la mare,
   et fait avancer la résolution du problème. L'avancement est conservé.
3. **Unir** : le peuple rejoint le royaume, pour toujours. L'eau change à l'écran.

### Cinq eaux, cinq façons de jouer

Noms, problèmes et services sont provisoires **[appel]**. La règle de chacune prolonge la magie d'un lieu.

| Eau | Le problème | Ce que le joueur fait | Le service, une fois unie |
|---|---|---|---|
| **L'eau basse** (Courant) | elle se vide | détourne une part de son débit de mana, plus ou moins vite | une part du mana de la vie passée attend au réveil |
| **L'eau d'orage** (Éclat) | la foudre frappe par vagues | choisit quand envoyer et quand attendre | une fouille avance aussi pendant l'absence |
| **L'eau prise** (Gel) | tout y est lent | lance un long travail qui traverse plusieurs vies | une tribu choisie ne perd plus ses niveaux |
| **L'eau rouge** (Braise) | rien n'y survit tel quel | y laisse des reliques, qui fondent | une relique brisée donne plus de fragments |
| **L'eau close** (Sel) | elle est scellée | réunit une relique de chacun des cinq premiers lieux | une relique de plus est gardée |

L'eau d'orage reprend l'anguille électrique, première venue d'une autre eau selon le GDD (§8).

### Le réseau ouvre la descente

Les vingt creux de la Faille et de la Saumure forment cinq tronçons de quatre. La roche y est trop dure
pour être prise d'en haut : **chaque eau unie rejoint un tronçon par le côté et l'ouvre**. Cinq eaux, cinq
tronçons. Le mana paie ensuite les creux, comme avant. Le royaume n'est donc pas une activité à part :
**c'est lui qui descend.**

### Composer un voyage

- **La destination**, qui annonce la force et la magie demandées.
- **La tribu**, avec la magie de son lieu et une force selon son niveau.
- **Une à trois reliques emportées. En voyage, elles n'agissent plus dans la mare.**

Le joueur sait avant de partir si le voyage réussira : pas de dé, un voyage trop faible ne part pas. La
force en trop rapporte des fragments. Durées de 30 minutes à 8 heures **[P]**. **La renaissance n'annule
plus un voyage** ; tout est figé au départ. Une relique en voyage n'est ni gardée ni brisée : elle revient.

### Le royaume fait grandir le héros

Le Codex donne déjà la raison. Le Souffle est ce que le vivant exhale ; la légitimité du héros vient de
ceux qu'il accueille, pas de sa force (acte IV).

- **Chaque eau unie exhale vers lui** : le Souffle de chaque renaissance augmente nettement.
- **Ses quatre éveils** (runes, voile, étincelles et anneau, aura) suivent le royaume au lieu d'un simple
  compte de renaissances : le premier à la première renaissance, les autres à une, trois et cinq eaux unies.
- **Son corps le raconte** : le joueur voit qu'il grandit parce qu'on compte sur lui.
- **Le refuge devient le centre** : un habitant de chaque peuple uni vient y vivre.

**Limite du récit** : jusqu'à l'acte VIII, le jeu ne révèle ni l'extérieur, ni le continent, ni les autres
domaines de la marraine. Les eaux voisines sont **sous la même roche** et se présentent sans explication.
L'acte VIII pourra révéler ce que ce réseau était vraiment.

## 7. Le choix de vie

Dans l'œuf, à chaque renaissance, le joueur choisit ce que cette vie cherchera.

| Choix | Ce qu'il change **[P]** | Ce qu'on y perd | Quand le prendre |
|---|---|---|---|
| **Creuser** | production ×2, Souffle ×1,5 | fouille deux fois plus lente | un prix en mana me bloque |
| **Explorer** | fouille ×3 ; les tribus des anciens lieux commencent au niveau 10 | Souffle divisé par deux | une relique me manque |
| **Relier** | un voyage de plus à la fois, installations deux fois plus rapides | production −30 % | une eau me bloque |

- Le choix **apparaît avec son segment** : aucun au segment I, deux au II, trois au III. Il n'y a
  donc rien à expliquer avant que ce soit utile.
- Il est **lié au mur du moment** : le jeu dit ce qui bloque, le joueur décide.
- Il est figé pour la vie, sans perte durable : premières fouilles, voyages et eaux sont conservés.
- **Peu de préparation** : trois jeux de multiplicateurs sur des systèmes déjà construits, sans
  contenu propre. Il se fait en dernier.

*Risque* : si un choix est toujours le meilleur, c'est un faux choix. Critère au simulateur : sur une
partie, aucun ne doit être optimal dans plus de 60 % des vies des segments II et III.

## 8. Des bonus qui ont un sens

### Un système, un rôle

| Système | Son seul rôle | Payé en | Durée |
|---|---|---|---|
| Niveaux des tribus | production d'une tribu, et vitalité de son lieu | mana | la vie |
| Améliorations de lieu | la règle propre du lieu | mana | la vie |
| Connaissances | coûts en moins, automatismes | usage | toujours |
| Souffle | production de base | Souffle | toujours |
| Reliques | grands multiplicateurs de la vie | fouille | la vie, sauf gardées |
| Corail nourri | règles nouvelles, corvées en moins | fragments | toujours |
| Eaux unies | services, Souffle, ouverture des tronçons | voyages | toujours |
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
| Fond de la Fosse | Les trois reliques de voyage sont connues. Une tribu part, et trouve une autre eau. |
| Segment III | Eau après eau, un royaume se relie. Chacune ouvre un morceau de la descente. |
| La pierre | Il n'y arrive plus seul. La fin actuelle garde son texte, et gagne sa raison. |

## 10. Décisions antérieures que ceci remplace

À confirmer, car elles sont écrites dans les documents ou les tests :

- reliques gardées par un achat au Souffle (spec du 2026-11-27) : c'est le corail qui le permet ;
- « aucune monnaie nouvelle » (Codex §2 et §5, GDD §4) : les fragments s'ajoutent ;
- « corail », mot interdit, et l'arbre permanent qui ne s'achète jamais (Codex §5, GDD §11, noyau §6) ;
- les liaisons entre eaux s'effondrent à la renaissance (GDD §8.3) : une eau unie reste unie ;
- portails en réserve, non bloquants (roadmap §7) : ils deviennent le segment III, sans temples ni alliés ;
- expéditions ouvertes à douze creux, qui rapportent du mana et une relique par chance (même spec),
  avec un rendement de 95 à 125 % (#65) ;
- expédition annulée par la renaissance (GDD, amendement du 2026-12-09 bis) ;
- choix de vie sans multiplicateur (#98) ;
- améliorations de la Noue en production seule, étendues aux autres lieux à terme (#162) ;
- ordre J1 à J5 de la roadmap : la refonte passe **avant** la recette et la vraie partie.

Ne changent pas : le noyau pur et calculé en un pas, les 62 creux, les 21 tribus, les neuf actes,
aucun combat, le Souffle qui n'ouvre jamais la roche.

**À surveiller** : le refuge se propose au creux 37, dans la Fosse, et tient la Noue ouverte ; il
aidera les fouilles. Les chapitres liés à la profondeur se décaleront en temps, pas en ordre.

## 11. Construire dans l'ordre

Chaque étape se joue seule et se juge sur les critères du §3 avant la suivante.

1. **Nettoyer** : un rôle par système, textes réécrits, doublons retirés, rythme du segment I.
2. **La boucle entière en petit** : six cavités (Noue, Gour), garder ou briser, les premiers nœuds du
   corail, le mur de l'Aven. C'est ici qu'on saura si le segment II est amusant.
3. **Le segment II complet** : Aven, Fosse, budget de puissance.
4. **Une seule eau voisine**, l'eau basse, du voyage jusqu'à l'union.
5. **Les quatre autres eaux**, une par une, et les éveils du héros.
6. **Le choix de vie.**

**Tests à prévoir** : fouille, voyage et installation identiques en un pas de 8 h ou en petits pas ; aucune
impasse dans les exigences ; aucun moyen de tirer des fragments d'une vie vide ; migration des sauvegardes ;
parts du budget de puissance mesurées par segment.

**Risques** : trois monnaies et un corail à deux régimes peuvent embrouiller, d'où une révélation stricte
(les fragments n'existent pas à l'écran avant la première relique brisée). Les cinq eaux sont le plus gros
morceau de contenu et d'art du projet : la première doit prouver son intérêt avant qu'on dessine les autres.

**Non vérifié** : aucun chiffre de ce document n'a été simulé. Le calcul du §3 ignore l'apport des niveaux.

## 12. Décisions de l'auteur (2026-12-27)

1. **Reliques** : pas permanentes. Quelques-unes se gardent, les autres donnent des fragments pour le
   corail de prestige. Une nouvelle monnaie est permise.
2. **Expéditions** : elles ouvrent la descente, et d'autres zones reliées à la mare mais différentes des
   couches, pour un réseau souterrain et un royaume qui justifie la croissance du héros.
3. **Durée** : sans importance. Le jeu doit être bon, court ou long.

**Reste ouvert** : un seul corail à deux façons de grandir, ou un arbre séparé (§5) ; les cinq eaux,
leurs noms et leurs problèmes (§6).
