# Trois segments de jeu : creuser, explorer, voyager — design

**Date** : 2026-12-27. **Statut** : proposition, à valider par l'auteur. Aucun code, aucune constante
changée. **[P]** = graine à régler au simulateur. **[appel]** = choix de Claude, à corriger librement.

## 1. Ce que l'auteur demande

- Une qualité réelle à chaque étape ; une fin, mais **le chemin compte plus que la fin**.
- Un jeu en **plusieurs segments**, chacun avec sa mécanique principale : la partie classique ;
  puis l'exploration, qui oblige à ré-améliorer les anciens lieux, ouvre des améliorations et des
  reliques, et **devient la principale source de progression** ; puis, une fois certaines reliques
  trouvées, les expéditions, qui changent de nouveau la mécanique principale.
- Un choix à chaque vie : production, exploration ou expédition.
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

| | I · Creuser | II · Explorer | III · Voyager |
|---|---|---|---|
| Lieux | Noue, Gour (18 creux) | Aven, Fosse (24) | Faille, Saumure (20) |
| La question | Qu'est-ce que j'achète ensuite ? | Quel ancien lieu je fais revivre ? | Qui j'envoie, avec quoi ? |
| Le geste principal | accueillir, améliorer, creuser | développer un lieu pour le fouiller | composer un voyage |
| Ce qui fait avancer | mana, Souffle | **reliques** | **passages** ouverts par les voyages |
| Ce qui devient automatique | — | rachats du segment I | développement des lieux fouillés |
| Durée visée **[P]** | 8 à 10 h | 12 à 15 h | 12 à 15 h |

Chaque segment suit quatre temps : un **avant-goût** dans le segment précédent, un **mur** que
l'ancienne méthode ne franchit plus, la **découverte** du nouvel outil, puis sa **maîtrise**.

### Le budget de puissance

Un creux coûte ×4,5 et ne rapporte que ×2,31 : il manque ×1,95 par creux, que la progression permanente
doit fournir. Aujourd'hui la mémoire de profondeur (×1,4 par creux) en donne la moitié, le Souffle le
reste. La proposition répartit cet écart selon le segment **[P]** :

| Part de l'écart fournie par | I | II | III |
|---|---|---|---|
| mémoire de profondeur + Souffle | 100 % | 40 % | 20 % |
| reliques (exploration) | — | **60 %** | 20 % |
| voyages | — | — | **60 %** |

Ordre de grandeur : pour couvrir 60 % des 24 creux du segment II avec dix reliques, chacune doit valoir
environ **×2,6** sur toute la production, contre ×1,10 à ×1,25 aujourd'hui, le plus souvent sur un seul
lieu. **Trouver une relique doit se sentir immédiatement.**

## 4. Segment I — Creuser

C'est le jeu actuel, allégé et ralenti au bon endroit.

- **Démarrage vif, suite plus longue** : premier creux en 2 à 3 minutes en touchant l'eau ; première
  renaissance vers 2 h ; le segment tient 4 à 5 vies **[P]**.
- **Un seul système par rôle** (§8) : au début, le joueur ne voit que accueillir, améliorer, creuser.
- **Avant-goût de l'exploration** : le passage des loches, au creux 3, déjà dans le jeu.
- **Le mur** : la percée vers l'Aven demande, en plus du mana, **le galet chantant**, relique de la
  Noue. On ne le trouve qu'en fouillant la Noue. Le joueur ne peut donc pas manquer le changement.

## 5. Segment II — Explorer

### La fouille

Chaque lieu cache **trois cavités** (dix-huit en tout). Une cavité découverte se **fouille** :

1. Le joueur choisit une cavité. Une seule fouille à la fois.
2. **Seule la vitalité de ce lieu fait avancer la fouille.** La vitalité dépend des niveaux des tribus
   du lieu et de ses améliorations locales, et de rien d'autre : ni Souffle, ni mémoire de
   profondeur, ni production des autres lieux.
3. Pendant la fouille, les tribus du lieu ne donnent plus de mana.
4. **L'avancement est conservé à la renaissance.** Une fouille peut prendre plusieurs vies.
5. Au bout : une relique, et l'amélioration locale que la cavité débloque.

La règle 2 porte tout le segment. Un joueur très riche ne peut pas payer une fouille ; il doit
revenir **ré-améliorer l'ancien lieu**. Et comme le prix des niveaux monte de 15 % chacun, la richesse
aide sans rendre la fouille triviale.

*Exemple **[P]*** : la Noue laissée à l'abandon fouille sa troisième cavité en 3 h ; développée à fond,
en 25 minutes. Remettre la Noue en état coûte du mana qui n'ira pas à la descente : c'est la décision.

### Trois cavités, trois exigences

| Cavité | Se découvre quand | Donne |
|---|---|---|
| 1 | une tribu du lieu est connue et son creux ouvert | relique du lieu |
| 2 | toutes les tribus du lieu ont atteint le niveau 50 | relique + amélioration locale nouvelle |
| 3 | une relique **d'un autre lieu** est tenue | relique majeure |

La troisième fait circuler le joueur entre les lieux au lieu de les finir un par un. Le graphe des
exigences doit être vérifié par un test : aucun cycle, aucune impasse.

### Les reliques

- **Permanentes** dès qu'elles sont trouvées. Elles ne se perdent plus à la renaissance :
  l'amélioration « Garder ce qu'on rapporte » disparaît, son Souffle est remboursé.
- **Deux sortes** : *de force* (×2 à ×3 sur toute la production) et *de règle* (elles changent
  quelque chose qu'on fait). Environ deux tiers et un tiers.
- **Trois reliques de voyage**, dans la Fosse et les lieux d'avant, ouvrent ensemble les expéditions.

| Relique existante | Rôle proposé **[appel]** |
|---|---|
| le galet chantant (Noue) | règle : ouvre la percée vers l'Aven |
| la graine de nénuphar (Noue) | force : ×2 |
| l'écaille de cristal (Gour) | voyage 1 : on voit où mènent les eaux |
| la dent de lamproie (Gour) | règle : une fouille prend aussi la vitalité du lieu juste au-dessus |
| l'ammonite qui luit (Aven) | force : ×2,5 |
| le verre de foudre (Aven) | voyage 2 : une tribu peut partir dans le noir |
| le cristal de givre (Fosse) | règle : un lieu choisi garde la moitié de ses niveaux à la renaissance |
| la cité taillée (Fosse) | voyage 3 : une tribu sait revenir |

## 6. Segment III — Voyager

### Ce qui change

Dans la Faille et la Saumure, **la roche ne cède plus au mana seul**. Les vingt creux sont
groupés en cinq tronçons de quatre. Chaque tronçon est fermé par un **passage** qu'une expédition doit
ouvrir par en dessous : une tribu part en avant du fond et prépare la descente. Le mana ouvre
ensuite les quatre creux du tronçon.

### Composer un voyage

1. **La destination** : un passage, ou un ancien lieu pour une trouvaille facultative.
2. **La tribu** : chacune a une magie, celle de son lieu, et une force selon son niveau.
3. **Les reliques emportées**, une à trois. **Une relique en voyage n'agit plus dans la mare.**

Chaque destination annonce ce qu'elle demande : une force, et une ou deux magies. *Exemple* :
« Passage de basalte · force 400 · le Gel protège de la chaleur ». Le joueur voit avant de partir si
le voyage réussira. **Pas de dé** : l'échec n'existe pas, un voyage trop faible ne peut pas partir. Ce
qui dépasse la force demandée rapporte une trouvaille de plus.

La tension est dans le point 3 : les reliques gagnées au segment II deviennent un outil qu'on
prête. La mare ralentit, puis avance d'un coup.

### Règles

- Durées de **30 minutes à 8 heures** **[P]**, au lieu de 40 minutes à 24 heures.
- **La renaissance n'annule plus un voyage** : force, durée et résultat sont figés au départ.
- Un voyage à la fois, puis deux dans le choix de vie « Voyager ».
- Le retour apporte un passage ouvert, ou des **éclats** qui éveillent une relique (trois rangs, chacun
  ×1,5 sur son effet) et un fragment de récit. Plus de mana : c'est le travail de la mare.

## 7. Le choix de vie

Dans l'œuf, à chaque renaissance, le joueur choisit ce que cette vie cherchera.

| Choix | Ce qu'il change **[P]** | Ce qu'on y perd | Quand le prendre |
|---|---|---|---|
| **Creuser** | production ×2, Souffle ×1,5 | fouille deux fois plus lente | un prix en mana me bloque |
| **Explorer** | fouille ×3 ; les tribus des anciens lieux commencent au niveau 10 | Souffle divisé par deux | une relique me manque |
| **Voyager** | deux voyages à la fois, durées −30 % | production −30 % | un passage me bloque |

- Le choix **apparaît avec son segment** : aucun au segment I, deux au II, trois au III. Il n'y a
  donc rien à expliquer avant que ce soit utile.
- Il est **lié au mur du moment** : le jeu dit ce qui bloque, le joueur décide.
- Il est figé pour la vie, sans perte durable : fouilles et voyages sont conservés.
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
| Reliques | grands multiplicateurs, règles nouvelles | fouille | toujours |
| Succès | marquer un moment, **aucun effet chiffré** | — | toujours |

**Supprimés** : les quatre techniques achetées au mana (doublons des connaissances), les remises de 2 %
des succès, les réductions de coût des lieux. La branche Construction reste cachée.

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
| Vie 1 | Premier creux en quelques minutes. Les loches montrent un passage. Fin dans le Gour. |
| Vies 2 à 4 | Le Gour se développe, et rend la Noue de nouveau utile. |
| Le mur de l'Aven | La percée demande le galet chantant. Retour dans la Noue, première fouille. |
| Vie 5 | Première relique : la production double, l'Aven s'ouvre. Le choix de vie apparaît. |
| Segment II | On alterne descente et fouille. Les anciens lieux changent à vue d'œil. |
| Fond de la Fosse | Trois reliques de voyage réunies : une première tribu part sous le fond. |
| Segment III | On prête ses reliques, on ouvre les passages, on éveille ce qu'on a trouvé. |
| La pierre | La fin actuelle, inchangée. |

## 10. Décisions antérieures que ceci remplace

À confirmer, car elles sont écrites dans les documents ou les tests :

- reliques perdues à la renaissance, et gardées par le Souffle (spec du 2026-11-27) ;
- expéditions ouvertes à douze creux, qui rapportent du mana et une relique par chance (même spec),
  avec un rendement de 95 à 125 % (#65) ;
- expédition annulée par la renaissance (GDD, amendement du 2026-12-09 bis) ;
- choix de vie sans multiplicateur (#98) ;
- améliorations de la Noue en production seule, étendues aux autres lieux à terme (#162) ;
- ordre J1 à J5 de la roadmap : la refonte passe **avant** la recette et la vraie partie.

Ne changent pas : le noyau pur et calculé en un pas, les 62 creux, les 21 tribus, les neuf actes,
aucun combat, aucune monnaie nouvelle, le Souffle qui n'ouvre jamais la roche.

**À surveiller** : le refuge se propose au creux 37, dans la Fosse, et tient la Noue ouverte ; il
aidera les fouilles. Les chapitres liés à la profondeur se décaleront en temps, pas en ordre.

## 11. Construire dans l'ordre

Chaque étape se joue seule et se juge avant la suivante.

1. **Nettoyer** : un rôle par système, textes réécrits, doublons retirés, rythme du segment I.
2. **La fouille dans la Noue et le Gour**, avec leurs six cavités et le mur de l'Aven.
3. **Le segment II entier** : Aven, Fosse, reliques permanentes, budget de puissance.
4. **Le segment III** : passages, composition des voyages, éveil des reliques.
5. **Le choix de vie.**

**Tests à prévoir** : fouille et voyage identiques en un pas de 8 h ou en petits pas ; aucune impasse
dans les exigences ; migration des sauvegardes (reliques, expédition en cours, techniques) ; parts du
budget de puissance mesurées par segment.

**Non vérifié** : aucun chiffre de ce document n'a été simulé. Les durées du §3, le ×2,6 du §3 et les
multiplicateurs du §7 sont des points de départ. Le calcul du §3 ignore l'apport des niveaux.

## 12. À trancher par l'auteur

1. **Reliques permanentes ?** Recommandé : oui. Sinon l'exploration ne peut pas être la source
   principale de progression sans être refaite à chaque vie.
2. **L'expédition ouvre la descente ?** Recommandé : oui. C'est ce qui en fait la mécanique principale
   du segment III et non un bonus à côté.
3. **Durée totale de 32 à 40 h ?** Recommandé, proche des 38 h visées avant le 22 décembre.
