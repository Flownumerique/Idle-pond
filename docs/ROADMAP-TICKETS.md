# IdlePond — roadmap des tickets ouverts

**Établie le** : 2026-12-09, à partir des 62 tickets ouverts sur GitHub, de `ROADMAP.md`
(tenue au 2026-12-02), de `UI-UX-V2-ARBITRAGES.md`, de la spec du premier refuge et des études
du 9 décembre.
**Objet** : ranger tout ce qui reste à faire en phases ordonnées, dire ce qui est déjà
partiellement livré et ce qui attend une décision.
**Complément** : les décisions à prendre sont rassemblées dans
[`QUESTIONS-AUTEUR-2026-12-09.md`](QUESTIONS-AUTEUR-2026-12-09.md) (identifiants **Q1…**,
cités ci-dessous).
`ROADMAP.md` reste le journal détaillé des chantiers ; ce document ordonne les tickets.

---

## 1. Le constat

| | État |
|---|---|
| Contenu | Complet sur le papier et dans la donnée : 6 lieux, 62 paliers, 21 tribus, 21 chapitres, la fin et le générique. Tribus III à VI, textes, seuils du récit : **provisoires**. |
| Code écrit hors de l'éditeur | Beaucoup. La vague UI/UX V2 du 8-9 décembre (PR #54 à #129) n'a, selon `UI-UX-V2-ARBITRAGES.md`, **pas été compilée ni jouée dans Unity** dans son ensemble. |
| Vraie partie | **Aucune** jouée sur téléphone. Le relevé (`journal.jsonl`, `lire_releve.py`) est prêt depuis le 2026-12-02. |
| Tickets ouverts | 62. Environ 25 sont **partiellement livrés** (le code a avancé, le ticket reste ouvert pour l'art, l'appareil réel ou une validation). Environ 30 sont des **tickets de conception** créés le 9 décembre (#83 à #124), surtout le « royaume ». |
| `ROADMAP.md` | Arrêtée au 2026-12-02 : ne connaît ni la vague UI/UX V2, ni le refuge, ni la Noue élargie. |
| CI | Aucune (pas de licence Unity en batch distant). Tout repose sur des courses locales. |

**Le risque principal** : l'écart grandit entre ce qui est écrit et ce qui est vérifié. Chaque
nouvelle couche (royaume, aménagements, mystères) se pose sur une interface et une économie qui
n'ont jamais été éprouvées en vraie partie. La règle d'engagement du GDD §12 (« aucune assise
n'est produite avant que la précédente ait été mesurée ») a déjà été levée trois fois.

## 2. Les principes d'ordre

1. **Vérifier avant d'empiler.** On consolide et on joue avant d'ouvrir de nouveaux systèmes.
2. **Une tranche verticale à la fois.** Le royaume avance par le refuge de la Noue (#74), joué
   et validé, avant l'abri (#75), la halte (#76) et l'alcôve (#78).
3. **Concevoir n'est pas construire.** Les tickets d'étude P2 restent des documents tant qu'une
   vraie partie n'a pas montré le besoin.
4. **Aucune constante, aucune partie de référence** ne bouge sans arbitrage consigné (règle
   commune à tous les tickets).

---

## 3. Les phases

### Phase 0 — Consolider ce qui est écrit · *bloquant pour tout le reste*

But : que `main` compile, passe ses suites et se joue dans un navigateur, et que les tickets
reflètent la réalité.

| Ticket | Ce qui reste | État |
|---|---|---|
| — | Lancer `outils/unity.sh tests EditMode` et `PlayMode`, les captures, `node outils/test_gabarit_webgl.js` ; corriger les régressions. | à faire |
| #53 | Dérouler la recette `RECETTE-WEBGL.md` sur le build publié (partie neuve, progression, absence, partie avancée). | doc livré (PR #117) |
| #48 | Vérifier `version.json` et l'affichage À propos après deux publications. | livré, à vérifier |
| #49 | Recette du chargement résilient sur Safari et Chromium réels. | livré (PR #106), à vérifier |
| #50 | Tests de fermeture forcée, verrouillage, IndexedDB ; message d'échec de stockage. | partiel (PR #107) |
| #51 | Encoche iOS, barre d'accueil, rotation, dernière ligne de chaque panneau, sur matériel réel. | partiel (PR #113, #126) |
| #52 | Protocole de mesure, FPS / mémoire, bénéfice de l'économie d'énergie. Décide aussi du repli 320 px. | à faire |
| — | Trier les tickets partiellement livrés : clore, ou réduire au reste (Q1). Mettre `ROADMAP.md` à jour (Q2). | à faire |

**Sortie de phase** : suites vertes, recette WebGL écrite avec ses « non testé », tickets à jour.

### Phase 1 — Jouer et mesurer une vraie partie · *chantier 1 de ROADMAP.md*

But : la première donnée réelle. Condition de tout réglage économique et de la levée de la
règle d'engagement.

| Ticket | Ce qui reste |
|---|---|
| #110 | Protocole (profils actif, mixte, passif ; sessions de 30 s à 1 h), relevés, classement des causes de fatigue. |
| #21 | Mesurer le temps jusqu'à la première descente (actif et peu sollicité) ; l'hypothèse des 3 min. |
| #104 | Carte de rythme des découvertes, pilotée sur une assise, avec les relevés. |
| #115 | Étude « rester ou renaître » et pertinence des achats, simulateur + relevés. |

**Sortie de phase** : un relevé jusqu'à la première renaissance, puis sur plusieurs jours ;
une note qui dit si la durée de 1 à 5 semaines tient (Q7).

### Phase 2 — Finir la mare lisible · *UI/UX V2, P0 et P1*

Peut commencer en parallèle de la phase 1 dès que la phase 0 est sortie. L'essentiel du code
existe ; il reste les compléments, l'art et l'appareil.

| Priorité | Ticket | Ce qui reste |
|---|---|---|
| P0 | #56 | Achats : temps estimé, causes de blocage sur toutes les cartes ; vérifier abordable / inabordable. |
| P0 | #55 | Design system (composants communs dans un atelier), HUD, révélation Mare / Explorer / Carnet à tester sur partie neuve et avancée. |
| P1 | #31 | Ligne d'espèce : niveau, production effective, « Améliorer » ; fiche complète de la tribu (contenu canonique, Q30). |
| P1 | #28 #29 #34 | Pan horizontal et trois cadrages dans les habitats élargis ; dépend de #30. |
| P1 | #41 | Carte : accès à chaque étage, retour au fond, fiche de lieu illustrée. |
| P1 | #43 | Animation discrète du retour d'expédition (art). |
| P1 | #20 #22 | Validation sur build ; taille du portrait sur petit mobile. |
| P1 | #59 | Trois intensités de feedback ; retours propres à chaque peuple (art). |
| P1 | #66 | Restes de l'accueil et des réglages (accueil avec la vraie mare, focus clavier). |
| P1 | #124 | Restaurer le contexte à la reprise, sans empiler de fenêtres. |
| P2 | #35 #39 #45 #46 #47 #57 | Restes mineurs (vue compacte mémorisée, accès aux vies depuis le Carnet, champs non relevés Q13, pan en contemplation). |

### Phase 3 — Le premier refuge, tranche verticale du royaume

But : la première renaissance « permanente » jouée et validée, avant tout autre aménagement.

| Ordre | Ticket | Ce qui reste | Bloqué par |
|---|---|---|---|
| 1 | #30 | Validation DA des trois couches de la Noue élargie ; le geste de glisser ; aperçu avant/après (#32). | Q34 |
| 2 | #73 #74 | Les deux états dessinés de l'arche, les égarés et leurs gestes, la première éclosion au refuge (avec #44), la mesure du prix (spec §5). | art, phase 1 |
| 3 | #77 | Le premier retour à la Noue : le banc descend vers le refuge. | #74 |
| 4 | #116 | Fiche complète de la Noue (première fiche de territoire) et plan de production. | #30 |
| 5 | #114 | Catalogue commun des événements, découvertes et prérequis ; chaîne pilote. | #74 joué |
| 6 | #75 | L'abri des départs. | Q15, Q16 |
| 7 | #76 | La halte des eaux salées, stabilisée au Souffle. | Q17, Q18, Q19 |
| 8 | #78 | L'alcôve de mémoire des Carapaces (acte VIII). | Q20, Q21 |

### Phase 4 — Les arbitrages économiques

À trancher avec les relevés de la phase 1 en main. Aucun code avant décision consignée.

| Ticket / chantier | Décision |
|---|---|
| #65 | Distribution du rendement des expéditions (Q8). |
| ROADMAP chantier 2 | Les bonus de lieu après la troisième vie (Q9). |
| ROADMAP chantier 3 | Les ~4 verbes réservés aux succès (Q10) ; « Galeries connues » et « Tout le monde suit » plus tôt (Q11). |
| #63 | Les quatre associations corporelles de la phase A ; phase B ou non (Q12). |
| — | Monétisation et avance rapide (Q14). |

### Phase 5 — Contenu définitif et direction artistique

Ce qui remplace le provisoire. Largement parallélisable, dépend surtout de qui produit (Q32).

| Ticket / chantier | Ce qui reste |
|---|---|
| — | Valider les tribus III à VI (noms, couleurs, comportements, textes) (Q30). |
| — | Le héros qui s'éveille : seuils, runes et marques, dessin final (Q31). |
| #61 | Sources Aseprite : droits, planche de la grenouille dorée, import (Q33). |
| #42 | Personnalité des espèces et des bancs. |
| #89 | Identité de chaque territoire (après la Noue). |
| #44 | Animation de l'éclosion (art). |
| #102 | Identité des reliques (fiche, illustration). |
| — | Les égarés (BACKEND lot 4) et leurs textes (Q35) ; le dessin de la pierre ; le son d'offrande. |
| — | Les vrais sons ; les ambiances des lieux III à VI ; les sons d'interface (Q28). |
| #109 | Identité musicale et signatures des six magies. |
| — | Le vrai dessin, fichier par fichier (`docs/da/gabarits.md`). |

### Phase 6 — L'enrichissement du royaume · *conception d'abord*

Tickets d'étude créés le 9 décembre. Livrable attendu : un document et un prototype de
conception chacun, **pas de code** avant arbitrage. Proposition : n'en ouvrir que les P1, après
la phase 3 (Q4).

| Priorité | Tickets |
|---|---|
| P1 | #83 synergies de savoir · #84 découvertes d'expédition · #86 mystères · #87 transmission entre vies · #98 intentions de vie · #99 automatismes visibles · #100 stades des aménagements · #108 vie collective · #122 observation contextuelle |
| P2 | #85 phénomènes contemplatifs · #88 faune rare · #90 interactions contemplatives · #91 grands aménagements · #92 monuments · #101 exploits · #103 changements pendant l'absence · #105 après le générique · #123 variantes cosmétiques |

### Hors tickets — la réserve

- Build Android / iOS (modules absents) et cible de publication (Q37).
- CI : revenir à des tests automatiques distants (Q5).
- Notifications locales qui ne punissent pas l'absence (BACKEND lot 6) (Q29).
- Temples, portails, miracles, défiscalisation (GDD, gelés ou non spécifiés).
- La branche Construction de l'arbre, muette tant que ces systèmes n'existent pas.

---

## 4. Calendrier indicatif

Sans date ferme : l'ordre compte plus que la durée.

```
Phase 0  Consolider        ████
Phase 1  Vraie partie          ████████████  (jouée sur plusieurs jours)
Phase 2  Mare lisible          ██████████
Phase 3  Premier refuge              ████████████
Phase 4  Arbitrages éco.                 ████  (dès les premiers relevés)
Phase 5  Contenu & DA          ░░░░░░░░░░░░░░░░░░░░  (en continu, selon Q32)
Phase 6  Royaume (études)                      ░░░░░░░░
```

## 5. Index des 62 tickets

| # | Phase | État |
|---|---|---|
| 20 | 2 | partiel |
| 21 | 1 (mesure), 2 | partiel |
| 22 | 2 | partiel |
| 28, 29, 34 | 2 | partiel, attend #30 |
| 30 | 3 | prototype à valider |
| 31 | 2 | à faire |
| 35 | 2 | partiel |
| 39 | 2 | partiel |
| 41 | 2 | partiel |
| 42 | 5 | à faire |
| 43 | 2 | partiel, attend l'art |
| 44 | 2, 5 | partiel, attend l'art |
| 45 | 2 | partiel, Q13 |
| 46 | 2 | partiel |
| 47 | 2 | partiel |
| 48, 49, 50 | 0 | livré ou partiel, à vérifier |
| 51, 52, 53 | 0 | recette |
| 55, 56 | 2 (P0) | partiel |
| 57 | 2 | partiel |
| 59 | 2 | à faire |
| 61 | 5 | partiel, Q33 |
| 63 | 4 | étude livrée, Q12 |
| 65 | 4 | étude livrée, Q8 |
| 66 | 2 | partiel |
| 73, 74, 77 | 3 | première tranche du code livrée (PR #128) |
| 75, 76, 78 | 3 | bloqués par des questions |
| 83 à 92 | 6 | conception |
| 98 à 105 | 6 | conception |
| 104, 110, 115 | 1 | mesure |
| 108, 109 | 6, 5 | conception |
| 114, 116 | 3 | conception |
| 122, 123 | 6 | conception |
| 124 | 2 | à faire |
