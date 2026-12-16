# Roadmap proposée après les études de Codex

> **2026-12-16** : reprise et prolongée dans [`ROADMAP.md`](../ROADMAP.md) (jalons J1 à J5). Le lot C du §3 a été rendu et codé le 14 décembre.

Date : 2026-12-14. Statut : **ordre validé par l'auteur le 2026-12-14** ; les arbitrages du §3 restent à rendre. Une fois validée, elle remplace
l'ordre de [`ROADMAP.md`](../ROADMAP.md) (tenue au 2026-12-09) et [`ROADMAP-TICKETS.md`](../ROADMAP-TICKETS.md)
se remet à jour. Les arbitrages listés au §3 restent à trancher. Voir la [consolidation des 25 sujets](2026-12-14-consolidation-des-decisions.md) : décisions antérieures, index, critères de passage et nuance concernant le pic/Souffle.

Base de l'analyse : les 78 tickets ouverts, les 26 études et mesures arrivées du 2026-12-12 au
2026-12-14 (Findings 17 à 22), les décisions du 2026-12-09 et du 2026-12-10, et l'état du build
publié le 2026-12-14 (`75b8d3c`, EditMode 1115/1132, PlayMode 114/117, 0 échec).

---

## 1. Le constat

### 1.1 Le goulot n'est plus la conception, c'est la preuve et la décision

| | Nombre |
|---|---|
| Tickets ouverts | 78 |
| à concevoir | 37 |
| en attente de recette | 23 |
| en développement | 11 |
| en attente d'art | 5 |
| prêts à développer | 2 |
| Tickets fermés depuis le 2026-12-09 | **0** |
| Études ou mesures écrites du 12 au 14 décembre | 26 |
| Vraies parties enregistrées | **0** |
| Recette WebGL complète (#53) | **jamais faite** |

En cinq jours, la conception a avancé plus vite que tout le reste. Chaque étude de Codex se termine
par « direction acceptée pour poursuite ; valeurs et conditions à arbitrer » : la direction est
d'accord, mais aucun chiffre ni aucune règle n'est tranché. Les études s'enchaînent donc sans rien
débloquer. Dans le même temps, 23 tickets attendent une recette que personne n'a déroulée, et la
règle d'engagement du projet (« rien n'est produit avant que ce qui précède ait été mesuré ») n'est
plus tenue dans les faits.

**Conclusion : la prochaine période doit fermer des choses, pas en ouvrir.** Il n'y a plus besoin
de nouvelles études avant que celles qui existent soient tranchées.

### 1.2 Les mesures disent toutes la même chose

Les six mesures au simulateur (Findings 17 à 22) convergent :

1. **Le rythme du jeu ne dépend que du séjour et de la contenance.** Aucun achat au mana ne
   raccourcit une vie : ni les améliorations de lieu (F17, F21), ni les techniques (F18). Dès la
   vie 2, tout ce qui coûte du mana est racheté en une minute, à n'importe quel prix testé.
2. **Le seul levier de durée que le joueur achète est le séjour** (« Apprendre à porter », F19).
   Son prix (×100 000) fait sentir l'effet seulement à la vie 9.
3. **Le vrai choix du joueur est quand renaître** (F22) : partir dès qu'on est bloqué n'atteint
   jamais le fond ; rester au-delà de ~75 % de l'acquis ne fait pas descendre plus vite. Le choix
   existe, sans pénalité inventée.
4. **La corvée principale est la reconquête** (F20) : de la vie 4 à la vie 10, le joueur rouvre à
   la main 18 à 41 creux par vie pour 4 ou 5 neufs, parce que « galeries connues » n'arrive qu'à
   la vie 11.
5. **Les achats de lieu en « production seule » sont sûrs pour le rythme**, mais ils emballent le
   pic (et donc le Souffle) de ×234 000 à ×12 000 000 en quinze vies (F21).

Conséquence : les catalogues enrichis (270 rangs de territoire, nouveaux achats de la Noue,
spécialités ciblées) n'ont **presque aucun effet sur le mana utilisable ni sur le rythme** après la vie 1 dans ces mesures. Le pic, la densité et le Souffle peuvent néanmoins croître fortement ; les rangs supplémentaires ne sont pas encore mesurés. Leur intérêt visuel et narratif reste à évaluer. Ce n'est pas une raison de les abandonner, mais
c'en est une de ne pas les coder avant d'avoir réglé ce qui compte : le séjour, la reconquête et
la vie 1.

### 1.3 Ce qui est prêt et n'attend qu'un regard

- Le build en ligne (Vercel) contient tout le lot de décembre : refuge, Noue élargie, égarés,
  corps de l'alevin, éveils, phénomènes de la mare, sons, clavier, fichier de partie. **Rien de
  cela n'a été vu sur un téléphone.**
- La vraie partie peut commencer tout de suite : le build en ligne tourne sur téléphone sans le PC.
  En ligne, le relevé se télécharge sur l'appareil au lieu d'être envoyé (`PUBLIER.md`, Limites).

---

## 2. La roadmap

Quatre étapes, dans l'ordre. Les étapes A et B commencent ensemble ; C et D attendent ce
qu'elles indiquent.

### Étape A — Fermer la boucle de preuve · P0 · dès maintenant

But : savoir ce qui marche vraiment, et fermer des tickets.

1. **Recette WebGL complète (#53)** sur le build `75b8d3c`, en suivant
   [`RECETTE-WEBGL.md`](../RECETTE-WEBGL.md) : iPhone Safari d'abord, puis ordinateur Chromium.
   Elle couvre #48 à #52 et la plupart des 23 tickets « en attente de recette ».
   *Auteur sur appareil ; l'agent prépare la grille, les sauvegardes de test et le rapport.*
2. **Trier les 23 tickets en attente de recette** d'après le rapport : fermer ceux qui passent,
   ouvrir un correctif court pour ceux qui échouent. Objectif : une quinzaine de tickets fermés.
3. **Runner Unity (#130)** : installer le runner sur le PC et créer `RUNNER_UNITY` (action de
   l'auteur, ~15 min) ; installer Playwright pour que le test du gabarit tourne au lieu d'être
   sauté.
4. **Remettre les étiquettes d'accord** : #115 et #162 à #165 sont « à concevoir » sur GitHub,
   « mesuré, à arbitrer » dans l'annexe ; #31, #59 et #63 divergent aussi.

**Sortie** : rapport de recette, tickets fermés, suites automatiques à chaque push.

### Étape B — La vraie partie · P1 · commence avec A, dure des semaines

La seule source de vérité sur le rythme réel, le plaisir et la fatigue (#110, #21, #104).

- Une partie principale **naturelle** sur le téléphone, sur le build en ligne, sans accélération.
- Un relevé exporté à chaque fin de semaine, lu avec `outils/lire_releve.py`.
- Questions à lui poser, dans cet ordre : temps jusqu'à la première descente (#21, hypothèse
  3 min) ; première renaissance (cible 1 à 3 h de séjour) ; ressenti de la reconquête aux vies 2
  à 5 ; le refuge vécu (vers la vie 7).
- En parallèle, des sauvegardes de test avancées pour voir le refuge, la Saumure et le fond sans
  attendre des semaines.

**Sortie** : un premier tableau « simulateur contre partie réelle » dans `RESULTATS.md`.

### Étape C — Un seul lot de décisions économiques, puis un seul lot de code · P1

Les arbitrages des études #115 et #162 à #165 sont **petits, indépendants de la vraie partie pour
la plupart, et vont tous dans le même sens**. Les trancher ensemble (§3) permet de coder un seul
lot « économie v1.2 », de régénérer les parties de référence **une seule fois**, et de mesurer
avant/après en une fois.

Ordre de code proposé, par effet sur l'expérience :

1. **Galeries connues au rang 3 de Creusement** (#164 Q1) : retire la corvée de reconquête dès la
   vie 2. C'est le plus fort gain d'expérience mesuré, et il ne touche à aucun prix.
2. **Courbe du séjour** (#165 Q1) : l'effet de l'achat se sent plus tôt.
3. **Améliorations de lieu en production seule, prix de vie 1** (#162/#116 Q1, Q2) : les quatre
   achats existants seulement (lot A1 de l'étude 03). Pas de nouveaux achats.
4. **Techniques allégées** (#163) : catalogue candidat, Patience retirée, approche plus tard.
5. **« Améliorer l'eau » globale** (#165 Q2) et **« connue » = accueillie** (#164 Q2, nouvelle
   persistance avec migration).
6. **Lisibilité de l'œuf** (#115 point 2) : dire quand rester n'apporte presque plus rien, sans
   compte à rebours.

Chaque point : un ticket, des tests purs, la parité vérifiée, une mesure consignée (Finding 23 et
suivants). Les constantes bougent seulement après la décision écrite.

Ce qui **attend la vraie partie** (étape B) : les nouveaux achats de la Noue (lot B), les
spécialités ciblées, les catalogues des autres lieux (lot C), et toute retouche de τ,
`ACQUIS_MAX` ou du prix des creux.

### Étape D — Finir la tranche verticale du refuge, puis le Gour · P1

La règle d'engagement reste : **le refuge vécu avant tout aménagement suivant**.

1. Recette DA de la Noue élargie (#30) et du refuge (#73, #74, #77, #133) dans le build : arche
   en deux états, égarés, toucher de l'arche.
2. Première éclosion au refuge (#74 avec #44) : demande l'art de l'éclosion (#140).
3. Ligne et fiche d'espèce (#31) ; achats, attente et causes de blocage (#56) ; reprise du
   contexte (#124). Ce sont les trois tickets d'interface qui servent la vraie partie.
4. **Ensuite**, refuge vécu : l'abri des départs (#75), puis la halte de la Saumure (#76),
   l'alcôve des Carapaces (#78).
5. **Puis le Gour** comme deuxième lieu enrichi (fiche du Gour, #89), avec les réglages du lot
   économique déjà validés sur la Noue.

### En continu, à petite dose : la mare vivante et la DA

Les six revues de la mare vivante (faune, phénomènes, mystères, interactions, vie collective,
synergies) sont **validées en direction**. Les produire toutes maintenant reviendrait à empiler du
contenu sur un rythme non mesuré. Proposition : **un pilote par revue, dans la Noue seulement**,
au rythme d'un par semaine au plus, et seulement ceux qui ne demandent ni persistance ni économie :

| Revue | Pilote | Condition |
|---|---|---|
| Phénomènes (#85) | les cinq déjà codés | **recette** seulement (étape A) |
| Mystères (#86) | les runes de l'eau (Noue) | arbitrer la persistance de l'observation |
| Faune (#88) | un des trois pilotes | choisir lequel |
| Vie collective (#108) | rassemblement au refuge | après le refuge vécu (D) |
| Interactions (#90/#122) | un geste sans récompense | arbitrer le conflit avec le pan |
| Synergies (#83/#87) | observatoire des courants | après le lot économique (C) |

L'art en attente (#140 éclosion, #141 retour d'expédition, #134 éveils) passe avant tout nouvel
asset de la mare vivante, parce qu'il bloque des tickets dont le code est fini.

### Gelé jusqu'à nouvel ordre

- **Nouvelles études** : aucune avant que les arbitrages du §3 soient rendus. Le stock suffit
  pour des semaines.
- Catalogue enrichi des territoires (270 rangs), nouveaux achats de la Noue, spécialités ciblées.
- Royaume P2 : #91, #92, #100, #101, #103, #105, #123 ; identité musicale (#109).
- Réserve inchangée : builds Android et iOS (#139), notifications natives (#138), monétisation.

---

## 3. Les arbitrages à rendre (un seul lot)

Recommandation des études en tête. Les cocher suffit à débloquer l'étape C.

| # | Question | Recommandé | Source |
|---|---|---|---|
| 1 | Rester ou renaître : accepter le rythme choisi par le joueur (~17 h pressé, 40 à 90 h patient) | oui | #115 §5.1 |
| 2 | Dire dans l'œuf quand rester n'apporte presque plus rien (au-delà de ~90 %) | oui, sans compte à rebours | #115 §5.2 |
| 3 | Galeries connues ↔ la file (rangs 3 et 5 de Creusement) | échanger | #164 Q1 |
| 4 | « Connue » = tribu accueillie au moins une fois (nouvelle persistance) | oui | #164 Q2 |
| 5 | Réglages d'automatisme | une seule pause générale, si voulue | #164 Q4 |
| 6 | Ratio de prix du séjour | ×100 | #165 Q1 |
| 7 | « Améliorer l'eau » | % du débit des tribus (1 + 0,05 × rang) | #165 Q2 |
| 8 | Rôle du catalogue de la Noue | achat de première vie puis décor ; prix bas, ratio ×3 | #162 Q1 |
| 9 | Prix du premier rang dans chaque lieu | sous la contenance à l'arrivée dans le lieu | #116 Q2 |
| 10 | Emballement du pic | A : accepter, et mesurer ce que le Souffle en trop achète | #116 Q1 |
| 11 | Techniques | catalogue candidat ; Patience retirée ; approche plus tard ; pas de Savoir-faire | #163 Q1 à Q4 |
| 12 | Nouveaux achats de la Noue (lot B) | attendre la vraie partie | #162 Q3 |

---

## 4. Calendrier indicatif

| Semaine | A — preuve | B — vraie partie | C — économie | D — refuge |
|---|---|---|---|---|
| 1 (14–20 déc.) | recette #53, tri des 23 tickets, runner | partie lancée | arbitrages §3 rendus | — |
| 2 (21–27 déc.) | correctifs de recette | premier relevé | points 1 et 2 codés et mesurés | recette #30, #73, #74, #133 |
| 3 (28 déc.–3 jan.) | — | relevé, première renaissance | points 3 et 4 | #31, #56 |
| 4 (4–10 jan.) | recette du lot économique | tableau simulateur / réel | points 5 et 6, références régénérées | éclosion au refuge si art |
| ensuite | — | refuge vécu | lot B selon la partie | #75, puis le Gour |

Ce calendrier est une hypothèse ; ce qui compte est l'ordre et les conditions de passage.
