# Mare vivante — phénomènes naturels et magiques contemplatifs (#85)

Date : 2026-12-12. Statut : **proposition à arbitrer**, sujet suivant annoncé par l'[étude de la faune
secondaire](2026-12-12-mare-vivante-faune-et-variantes.md) (#88). [Revue générale](2026-12-12-revue-des-systemes-de-progression.md),
fiches de territoire ([Noue](2026-12-12-fiche-territoire-noue.md), [Gour](2026-12-12-fiche-territoire-gour.md),
[Aven](2026-12-12-fiche-territoire-aven.md), [Fosse](2026-12-12-fiche-territoire-fosse.md),
[Faille](2026-12-12-fiche-territoire-faille.md), [Saumure](2026-12-12-fiche-territoire-saumure.md)),
[Codex](../CODEX.md), [PRESEANCE](../PRESEANCE.md), [Bible](../BIBLE-DU-MONDE.md). Étude seulement : aucun
changement de code, de canon, d'économie, de sauvegarde ni de références. Les noms, déclencheurs et
durées ci-dessous sont des candidats. Aucun test de jeu réalisé.

## 1. Intention et limites

Que la mare change d'aspect au fil du parcours, sans rien demander au joueur. L'inspiration (Terra
Nil, The Longing) porte sur le principe : un environnement qui se transforme lentement et qu'on
prend le temps de regarder. Un phénomène est **une manière qu'a l'eau d'un lieu de changer pendant
quelques secondes ou quelques minutes**. Ce n'est ni une bête (#88), ni un retour d'achat (gerbes),
ni un mystère à résoudre (#86), ni une construction (#91/#92).

Règles communes :
- **Aucun effet de jeu** : ni mana, ni Souffle, ni toucher, ni coût, ni contenance, ni PRNG du noyau.
  Un phénomène se calcule à partir de l'instant de la scène et de l'état déjà connu ; il n'écrit rien.
- **Rien à rater** : pas d'heure fixe, pas de calendrier en dehors des saisons déjà décidées
  (2026-11-18), pas de récompense, pas d'entrée de Carnet propre. Un phénomène manqué revient.
- **Lumière en éclair, jamais en continu** (Codex v1.4) ; un phénomène qui s'allume s'éteint.
- **Pas de nouvel écran, de bouton, de notification ou de compteur.** Il ne se déclenche pas sur une
  alerte et ne la masque pas : l'eau troublée (`EauTroublee`) passe avant tout.
- **Mouvement réduit** : chaque phénomène a un équivalent statique (une pose fixe, pas d'animation).
- Ne révèle ni la pierre, ni l'esprit, ni un lieu non découvert, ni les peuples de l'eau avant l'acte
  VIII.

## 2. Ce qui existe déjà (relevé du code et du Codex)

| Existant | Où | Ce qu'il fait | Genre |
|---|---|---|---|
| Saisons (frai, crue, gel) | `Saisons.cs` | mois de l'appareil : œufs au fond des bandes de la Noue, feuilles qui dérivent, glace en surface ; libellules et grenouilles absentes l'hiver | ambiance, décidé |
| Eau vivante | `Eau.cs`, `EauVivante.cs` | caustiques, bulles partout, pollen de la Noue, filets du courant du Gour (caustiques ×2,5 plus rapides) | ambiance permanente |
| Jardins et étincelles de Sève | `Faune.cs` | une fleur de plus par renaissance (six au plus), étincelles qui montent (deux de plus par renaissance) | état de progression |
| Grenouilles, libellules, hydre | `Faune.cs` | plus nombreuses et plus bavardes avec les renaissances | état de progression |
| L'eau se trouble | `Economie.EauTroublee`, gerbe Vase | contenance presque pleine : la vase monte, la faune s'écarte, les loches s'agitent, les chabots se pétrifient | alerte, pas un phénomène |
| Grains d'éclat | décor de l'Aven | les lucioles d'eau provisoires (ostracodes) | ambiance |
| Gerbes | `Gerbes.cs` | retours d'événement (creux, seuil, ralliement, percée, toucher, refuge, observer, écho des automatismes) | retour d'action |

Le budget déjà retenu : seules les bandes visibles s'animent ; particules en réserve, éteintes quand
elles ne servent plus ; au plus douze étincelles par bande ; au plus quatre lumières à l'écran.

## 3. Huit phénomènes candidats

Trois genres, comme le demande le ticket :
- **ambiance pure** : revient tout seul, ne dit rien du parcours ;
- **état visuel de progression** : son aspect suit une progression déjà acquise (renaissances, lieux
  ouverts, améliorations territoriales) ;
- **indice narratif** : annonce discrètement quelque chose de vrai, sans le nommer.

| # | Lieu | Phénomène / ID de travail | Genre | Ce qu'on voit | Déclencheur candidat | Durée | Mouvement réduit |
|---|---|---|---|---|---|---|---|
| 1 | Noue | **La floraison** / `phen-floraison` | progression | les fleurs des jardins s'ouvrent d'un coup, une bouffée d'étincelles de Sève monte jusqu'à la surface, puis tout retombe à l'état normal | la première visite de la Noue dans une vie, à partir de la 1ʳᵉ renaissance ; ampleur selon le nombre de fleurs déjà acquises | 8–12 s | les fleurs ouvertes, sans étincelles |
| 2 | Noue | **L'averse** / `phen-averse` | ambiance | des anneaux de gouttes sur toute la surface, les caustiques se brouillent, les gerris se mettent à l'abri sous les feuilles | cycle de la scène : au plus une fois toutes les 12 à 20 min de présence, jamais pendant l'eau troublée ni au gel | 30–45 s | quelques anneaux fixes |
| 3 | Gour | **Le remous** / `phen-remous` | progression | les filets du courant doublent et dessinent un tourbillon lent au milieu d'une bande ; les méduses s'y laissent tourner | quand une bande du Gour est visible ; plus marqué avec les rangs de l'amélioration de production du Gour (#30 : visible au rang) et pendant la crue | 20 s, toutes les 3 à 5 min | filets figés en spirale |
| 4 | Gour | **La montée des méduses** / `phen-meduses` | ambiance | quatre à six cloches montent ensemble du fond vers la surface du Gour et s'éteignent une à une | le premier retour au Gour dans une vie, une fois le Gour ouvert dans une vie passée | 15–20 s | une cloche immobile, allumée en éclair |
| 5 | Aven | **Le frôlement** / `phen-frolement` | ambiance | les grains d'éclat proches du héros s'allument en éclair à son passage et s'éteignent derrière lui | la nage du héros dans une bande de l'Aven ; au plus huit grains allumés à la fois | instantané, 0,6 s par grain | aucun allumage ; grains au repos |
| 6 | Fosse | **La résonance** / `phen-resonance` | indice narratif | une onde pâle traverse les arches de glace du haut vers le bas ; une seule note sourde si le son est actif | quand les Aveugles chantent (« ses chants sont des cartes », Codex), puis à l'ouverture d'un creux de la Fosse ; l'onde va toujours **vers le bas** : il reste du profond | 4–6 s | un liseré clair fixe sur les arches |
| 7 | Faille | **La respiration** / `phen-respiration` | ambiance | les fines cheminées soufflent ensemble une colonne de vapeur, la lumière orange monte puis baisse, comme un souffle | cycle de la scène, toutes les 90 à 150 s quand une bande de la Faille est visible | 6–8 s | vapeur figée au repos |
| 8 | Saumure | **La neige de sel** / `phen-neige-de-sel` | progression | des grains nacrés tombent lentement dans le bassin, plus denses à mesure que la Saumure est creusée ; ils ne s'accumulent pas | permanent dans une bande de la Saumure visible, densité selon les creux ouverts de la Saumure dans la vie | continu, très lent | grains fixes, clairsemés |

Remarques :
- **Aucun nouveau canon** : la floraison et la montée des méduses prolongent des éléments déjà au
  Codex (jardins de la Sève, méduses d'eau douce) ; le remous, la résonance, la respiration et la neige
  de sel prolongent l'identité déjà écrite dans les fiches (Courant, chant des Aveugles, cheminées,
  cristaux de sel). L'averse est le seul phénomène nouveau par sa forme : à écarter si l'auteur veut
  garder la pluie pour la crue.
- **La résonance** est le seul indice narratif : elle dit « il y a encore du profond », ce que la pente
  dit déjà (#21/#22). À coordonner avec la troisième passe de #86 (indices de la profondeur suivante) ;
  elle n'apparaît plus une fois la Fosse entièrement creusée dans la vie.
- **La neige de sel** ne doit rien dire de la pierre ni de l'esprit du Sel : c'est de la matière qui
  tombe, pas un signe. À vérifier avec la contrainte « pas de révélation avant l'acte VIII ».
- **Pas de phénomène pour l'eau troublée** : elle reste une alerte sans texte, dessinée comme
  aujourd'hui.

## 4. Déclencheurs et règles de cohabitation

- **Déterministes** : instant de la scène, bandes visibles, lieu ouvert, nombre de renaissances,
  rangs d'amélioration territoriale, saison décidée. Pas de tirage, pas d'heure réelle (sauf la saison
  déjà en place), pas d'état persistant.
- **Cycles de scène** : un phénomène périodique se cale sur une phase dérivée de son identifiant (comme
  les feuilles de la crue, `numero × 31 + tour × 17`), pour que deux lieux ne se déclenchent pas au
  même instant.
- **« Première visite dans une vie »** (floraison, montée des méduses) : mémoire de la scène, pas de la
  sauvegarde. Un rechargement peut la rejouer ; c'est voulu (rien à rater, rien à compter).
- **Un phénomène à la fois par bande visible**, deux au plus à l'écran. Priorité : alerte > gerbe d'un
  geste du joueur > phénomène. Un phénomène en cours se coupe en fondu si une gerbe tombe dans sa bande.
- **Plafond** : 24 points animés par bande et par phénomène, en plus du budget existant ; aucune lumière
  2D de plus (la couleur suit la lumière de la scène, comme les caustiques).
- **Saisons** : la crue renforce le remous ; le gel supprime l'averse ; le frai ne change rien (ses œufs
  suffisent). Pas d'empilement au-delà.
- **Absence et reprise** : rien ne s'accumule pendant l'absence ; au retour, la scène reprend au cycle en
  cours. Le cadrage ne bouge jamais pour un phénomène.

## 5. Trois prototypes (lot A)

Avec du décor et de la faune déjà livrés, sans asset nouveau :

| Prototype | Ce qu'il réutilise | Critères de recette |
|---|---|---|
| **La floraison** (Noue, progression) | fleurs des jardins (`Faune`), étincelles de Sève | se joue une fois à la première visite de la Noue après une renaissance ; ampleur visible entre la 1ʳᵉ et la 6ᵉ renaissance ; aucune avant la première ; statique lisible |
| **Le remous** (Gour, progression) | filets du courant (`Eau.Filet`), caustiques, méduses du décor | perceptible sans le son ; ne déplace aucune tribu ; plus marqué avec les rangs de production du Gour et pendant la crue ; aucune collision |
| **Le frôlement** (Aven, ambiance) | grains d'éclat du décor | suit le héros, en éclair, au plus huit grains ; aucun effet sur le toucher économique ; rien en mouvement réduit |

Forme de code proposée, après arbitrage : un petit registre statique `RegistreDesPhenomenes` (id, lieu,
genre, déclencheur, durée, transition, plafond, pose statique) et une classe pure `Phenomenes` dans
`Jeu/Scene` (le QUAND et le OÙ, testés comme `Faune` et `Saisons`), dessinée par une réserve de points
comme `EauVivante`. Aucun champ de sauvegarde, aucun changement du noyau ni des références.

### 5.1 Prototypes codés, alignés sur la fiche de l'auteur (2026-12-13)

La direction validée est celle de la fiche [`2026-12-12-mare-vivante-phenomenes.md`](2026-12-12-mare-vivante-phenomenes.md) :
ses trois pilotes (pluie sur la Noue, floraison de la Sève, échos du récif) remplacent ceux de cette
proposition. Les prototypes codés le 2026-12-13 suivent la fiche, **à valider en jeu** :

| Fiche | Code | Ce qu'il fait |
|---|---|---|
| phen-pluie (pilote) | `Phenomenes.Pluie` → `FauneDAmbiance` | toutes les 4 min de scène : 2 s d'annonce, 16 s de ronds à la surface, 3 s d'apaisement ; jamais sur la glace du gel, pendant la floraison ou dans l'eau troublée ; six ronds fixes en mouvement réduit. Les loches qui réagissent ne sont pas faites |
| phen-floraison (pilote) | `Phenomenes.EtincelleDeFloraison` → `FauneDAmbiance` | 6 s au premier retour visible de la Noue dans une vie : fleurs d'un stade de plus, bouffée d'étincelles ; l'état permanent des jardins reste celui de `Faune.Jardin` |
| phen-echos (pilote) | `Phenomenes.Echos` → `EauVivante` | 4 creux de l'Aven ouverts ; au premier retour visible de l'Aven dans une vie, puis toutes les 2 min 30 : trois impulsions en arc depuis une paroi (couleur de la magie du lieu) ; un arc pâle fixe en mouvement réduit |
| phen-courant (lot B) | `Phenomenes.PointDuCourant` → `EauVivante` | 3 creux du Gour ouverts ; 8 s toutes les 2 min par bande ; plus riche avec les rangs de `gour-courant`, jamais nécessaires |
| lucioles d'eau (Codex, #88) | `Phenomenes.Frolement` → `EauVivante` | les grains de l'Aven frôlés par le héros s'allument en éclair, huit au plus |

Aucune dépendance à la date réelle (la crue ne module plus rien), aucun état sauvegardé, aucun PRNG du
noyau, aucun changement des références. `PhenomenesTests` : 20 tests purs (suite pure : 512).
**La compilation Unity et le rendu n'ont pas été vérifiés** (pas d'éditeur dans cette session) : à faire
sur le poste Unity, avec les durées, densités et la position des impulsions (la paroi est approchée par
une marge fixe, `MARGE_DE_LA_PAROI`) réglées à l'œil.

## 6. Ensuite

- Lot B : l'averse, la montée des méduses, la respiration (formes simples, peu d'assets).
- Lot C : la résonance (avec #86) et la neige de sel (après lecture de l'acte VIII), qui demandent une
  relecture du récit.
- Étendre aux phénomènes du refuge et du royaume (#73/#91) seulement si l'auteur le demande.

## 7. Recette et dépendances

- [ ] Arbitrer la liste (huit au plus), l'averse, la résonance comme indice, les déclencheurs et les
  durées ; valider les noms de travail (jamais affichés).
- [ ] Prototyper les trois phénomènes du lot A ; tests purs : déclencheur vrai/faux, première visite,
  rechargement, renaissance, absence, saison, mouvement réduit, plafond de points, aucun effet sur
  l'état.
- [ ] Recette dans Unity : téléphone 320/360/390 px et ordinateur, portrait, mouvement réduit, son coupé,
  budget de particules et d'images par seconde (#52), WebGL réel (#53).
- [ ] Vérifier que rien ne cache une alerte, une gerbe d'achat ou un bouton, et qu'aucun phénomène ne
  passe pour un objectif.

Coordination : #88 (faune : les méduses et les grains d'éclat restent les mêmes bêtes), #86 (mystères,
troisième passe), #30 (développement visible des étages), #42/#61 (DA), #59 (son), #46 (pan),
#52/#53 (performances, recette).
