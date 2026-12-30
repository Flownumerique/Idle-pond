# IdlePond — la roadmap

**Tenue à jour le** : 2026-12-28. Réécrite pour reprendre en un seul endroit tout ce qui reste à
faire : la roadmap du 2026-12-09 (archivée : [`archive/ROADMAP-2026-12-09.md`](archive/ROADMAP-2026-12-09.md)),
l'ordre A → D validé le 2026-12-14 ([`etudes/2026-12-14-roadmap-proposee.md`](etudes/2026-12-14-roadmap-proposee.md)),
la [consolidation des 25 sujets](etudes/2026-12-14-consolidation-des-decisions.md), le travail
fusionné du 14 décembre (PR #169 à #191) et la conception du monde continu (#190), fusionnée le
16 décembre avec la PR #189.

**Objet** : ce qui reste à faire, dans l'ordre, et pourquoi cet ordre. C'est **la** roadmap.
Elle se décline par agent, sans recoupement de tickets : [`ROADMAP-CODEX.md`](ROADMAP-CODEX.md)
(conception, planches de DA, monde continu / Explorer) et [`ROADMAP-CLAUDE.md`](ROADMAP-CLAUDE.md)
(recette, refuge et interface de J3, intégration des sprites, outillage). [`ROADMAP-TICKETS.md`](ROADMAP-TICKETS.md) en est l'annexe opérationnelle (l'état de chaque ticket,
tenu avec les étiquettes GitHub, qui font foi). Ne jamais écrire ici de définition (→ `CODEX.md`) ni
de mesure (→ `RESULTATS.md` ou le commentaire de la constante). Un chantier fini est **retiré**,
pas coché.

---

## 0. La refonte des mécaniques passe d'abord (2026-12-27)

Décision de l'auteur, après les premiers tests : progression trop rapide, textes et bonus sans sens. **La refonte
passe avant la recette (J1) et la vraie partie (J2)** : inutile de mesurer un jeu qui va changer. Les jalons J1 à J5
ci-dessous restent valables ensuite. Là où le §1 et le §7 gèlent les nouveaux systèmes, cette section prévaut.

Design : [`trois segments de jeu`](superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md) (creuser, explorer,
voyager, puis fonder : quatre phases qui s'ouvrent l'une après l'autre, §0 du design). La durée n'est pas un objectif : chaque étape doit être bonne à jouer.

| Étape | État |
|---|---|
| 1. Nettoyer les bonus et les textes ([plan](superpowers/plans/2026-12-27-etape-1-nettoyer.md)) | **Codée** le 27 décembre. Restent les suites Unity, les captures et la relecture des textes par l'auteur. |
| 2. La boucle des reliques, dans les six lieux : fouiller, garder ou briser, le corail, les murs, le savoir des expéditions ; le bonus de profondeur disparaît ([plan](superpowers/plans/2026-12-27-etape-2-boucle-des-reliques.md)) | **Codée, éteinte** (`Reglage.BoucleDesReliques`). Restent à voir les écrans dans Unity, à finir la liste du plan (« Où on en est »), puis à allumer. |
| 2 ter. Le corail refait en arbre : un pied, six branches, sept noyaux sans fin (design, §5 bis) | **Codé, éteint** (même interrupteur). Restent à voir : la page à l'écran, et la branche Royaume en partie longue. |
| 2 bis. Les quatre phases, chacune devant le mur de la précédente, annoncées à l'ouverture | **Codées, éteintes** (même interrupteur). À essayer dans `Atelier-Interface`, boutons « Phase 1 » à « Phase 4 ». |
| 3. Le segment II complet | à venir |
| 4. Un premier représentant, celui de l'eau basse | **Règles et carte codées, éteintes.** Sa rencontre a des conditions cachées, et le savoir se dépense au choix (design, §0 bis) : codé, éteint. Restent son personnage et sa place au refuge, à dessiner, et la relecture de ses textes. |
| 5. Les quatre autres, et les éveils | à venir |
| 6. La phase IV, jusqu'à la dernière amélioration | **Première version codée, éteinte** : tâches, sept ouvrages, huit seuils, l'eau pure. Reste le royaume à l'écran. Les cinq représentants et leurs douze chapitres sont codés, éteints (design, §6). |
| 7. Le choix de vie | à venir |

---

## 1. Le cap

**Un jeu réellement jouable, cohérent et agréable, avant de multiplier les mécaniques**
(décision de l'auteur du 2026-12-09). Quatre axes, inchangés :

1. **Consolider et mesurer** le jeu existant.
2. **Terminer l'expérience UI/UX** principale.
3. **Livrer le premier refuge** comme tranche verticale complète, vécue dans une partie.
4. **Produire progressivement** le contenu artistique et narratif définitif.

**Règle d'engagement** (GDD §6.2, étendue au royaume) : rien n'est produit avant que ce qui précède
ait été mesuré. La conception documentaire et les prototypes graphiques peuvent avancer ;
l'intégration de nouveaux systèmes attend.

## 2. Le constat au 16 décembre

**Complément de développement du 17 décembre.** La navigation libre et le héros contemplatif
sont fusionnés dans `main` (PR #218). Le lot suivant poursuit les tickets UI déjà en développement
#41/#55 : coupe interactive d'Explorer issue des miniatures réelles, liste accessible, repères
caméra / héros / fond distincts et maintien du contexte. Voir [état du lot Explorer](EXPLORER-COUPE-CONTINUE.md).
Le complément Mare partage maintenant le territoire géré entre Tribus et Améliorations,
avec un sélecteur fixe, une mémoire d'onglet/liste et des gardes de cible. Voir
[gestion territoriale de Mare](MARE-GESTION-TERRITOIRES.md).
Ce travail ne clôt aucun ticket de recette et n'ajoute aucun système économique. Les conditions
de passage J1 à J5 restent à vérifier, notamment compilation Unity et appareils réels.


**18 décembre — suivi Codex.** Correctifs réversibles de cadrage #29/#34 en attente de Unity et
recette ; [dossier 4d prêt pour arbitrage](etudes/2026-12-18-monde-continu-4d-arbitrages.md),
avec mesure N-4 réexécutée et limites, [séance groupée](etudes/2026-12-18-seance-arbitrage-codex.md)
qui distingue décisions déjà rendues et choix restants, propositions documentaires #100/#114.
Les conditions de J1 à J5 et le gel économique restent ceux ci-dessous.


| | État |
|---|---|
| Tickets ouverts | **79** : 31 à concevoir · 1 prêt à développer · 11 en développement · 1 en attente d'art · **35 en attente de recette** (étiquettes réalignées le 16 décembre). |
| Tickets fermés depuis le 2026-12-09 | **0**. |
| Recette WebGL complète (#53) | **Jamais déroulée.** La grille compte 80 lignes ([`RECETTE-WEBGL.md`](RECETTE-WEBGL.md)), dont 63 à 80 pour les lots du 14 décembre ; aucune n'a de résultat. |
| Vraie partie (#110) | **Aucune trace** dans le dépôt (pas de relevé lu, pas de ligne « observé » dans `RESULTATS.md`). |
| Lot économique C (C1 à C7) | **Codé et fusionné le 14 décembre** : galeries connues au rang 3 et la file au rang 5, « connue » = accueillie, rachat limité au déjà acheté, pause générale des automatismes (#164) ; séjour ×100 et Améliorer l'eau globale (#165) ; quatre achats de la Noue en production seule, 5 / 15 / 30 / 50 mana, ×3 (#162, #116) ; techniques allégées, Patience retirée (#163) ; message de l'œuf au-delà de 90 % (#115). Findings 23 à 26. **À recetter** (lignes 63 à 71). |
| Lot visuel du 14 décembre | Sortie de l'œuf et variante sous l'arche (#140, #44, #74), tribu en voyage et retour animé (#141, #43), organisme des Connaissances (#164 E), onde du toucher (#59, #63). **À recetter** (lignes 72 à 80). |
| Mare vivante | Cinq phénomènes codés (#85) ; pilote faune « gerris-scribes » codé (#88, PR #191). À voir dans Unity. |
| Monde continu (#190) | **Conception fusionnée le 16 décembre** (PR #189), aucun code : [`UI-UX-V2-MONDE-CONTINU.md`](UI-UX-V2-MONDE-CONTINU.md) (coupe continue, cavités, reset par défaut), [`UI-UX-V2-MARE-MONDE-CONTINU.md`](UI-UX-V2-MARE-MONDE-CONTINU.md) (Mare multi-territoires, Aménagements, expéditions simultanées, observatoire global), [`UI-UX-V2-EXPLORATION.md`](UI-UX-V2-EXPLORATION.md) (Explorer en carte, révélé à la première expansion), [`UI-UX-V2-CORPS-PHASE-B.md`](UI-UX-V2-CORPS-PHASE-B.md) (adaptations du héros, écran Héros hybride). |

**Lecture** : la conception et le code ont pris plusieurs semaines d'avance sur la preuve. Le
goulot n'est ni l'idée ni le code, c'est **la recette, la vraie partie et la fermeture des tickets**.
La période qui vient doit **fermer**, pas ouvrir.

---

## 3. La roadmap

Cinq jalons. **J1 et J2 commencent ensemble, maintenant.** J3 démarre dès que la recette de J1 a
trié les régressions. J4 et J5 attendent leurs conditions de passage. La production artistique et
la mare vivante avancent en continu, à petite dose (§4).

### J1 — Fermer la boucle de preuve · P0 · dès maintenant

But : savoir ce qui marche vraiment sur un téléphone, et fermer des tickets.

| # | Action | Qui | Tickets |
|---|---|---|---|
| 1 | Construire et publier un build de `main` à jour (`cf67207` ou plus récent : il contient les lots C et visuel, absents de `75b8d3c` et `b29ca6f`), noter son SHA. | agent / auteur | #48 |
| 2 | Dérouler la grille [`RECETTE-WEBGL.md`](RECETTE-WEBGL.md) lignes 1 à 80 : **iPhone Safari d'abord**, puis ordinateur Chromium, puis iPad. Chaque ligne PASS / FAIL / **non testé**. | auteur sur appareil ; agent prépare les parties de recette et le rapport | #53, #48 à #52 |
| 3 | Lancer les suites Unity complètes (EditMode, PlayMode, captures) sur le build recetté. | auteur / runner | #130 |
| 4 | Installer le runner auto-hébergé et le secret `RUNNER_UNITY` (~15 min), Playwright pour le gabarit. | auteur | #130 |
| 5 | **Trier les 30 tickets en attente de recette** d'après le rapport : fermer ce qui passe, ouvrir un correctif court pour ce qui échoue. | agent | voir liste ci-dessous |

Tickets à trier par la recette (35) : P0 #48 #49 #50 #51 #52 #53 #56 · P1 #20 #21 #22 #28 #31 #43
#44 #63 #65 #74 #77 #99 #115 #124 #131 #135 #140 #141 #162 #163 #164 #165 · P2 #45 #46 #57 #85
#136 #137.

**Sortie de J1** : un rapport de recette daté avec ses « non testé » ; au moins **15 tickets fermés** ;
les suites automatiques tournent à chaque push ; un build stable pour la vraie partie.

### J2 — La vraie partie · P1 · commence avec J1, dure des semaines

La seule source de vérité sur le rythme, le plaisir et la fatigue. Protocole :
[`PROTOCOLE-SESSIONS.md`](PROTOCOLE-SESSIONS.md).

- Une partie principale **naturelle** sur le téléphone, sur le build publié, sans accélération ni
  ressource modifiée. Elle mesure directement l'économie v1.2 (lot C).
- Un relevé exporté chaque fin de semaine, lu avec `outils/lire_releve.py`.
- Questions, dans l'ordre : temps jusqu'à la première descente (#21, hypothèse 3 min) ; première
  renaissance (cible 1 à 3 h de séjour) ; reconquête aux vies 2 à 5, maintenant que les galeries
  arrivent à la vie 2 (#164) ; le message de l'œuf au-delà de 90 % (#115) ; rythme des découvertes
  (#104) ; le refuge vécu, vers la vie 7.
- En parallèle, des **sauvegardes de test avancées** (refuge, Saumure, 7 et 8 dons, générique) pour
  voir la fin sans attendre des semaines.
- À terme, deux ou trois joueurs extérieurs (#20, #21).

**Sortie de J2** (première étape, ~4 semaines) : un tableau « simulé contre observé » dans
`RESULTATS.md` ; la décision C8 (nouveaux achats de la Noue, spécialités) et celle sur
l'emballement du pic deviennent possibles.

### J3 — Le refuge vécu · P1 · dès que J1 a trié les régressions

La tranche verticale du royaume. Le code existe presque entièrement : il reste à le voir, le
corriger et le vivre.

1. Recette DA de la **Noue élargie** (#30) et du **refuge** (#73, #74, #77, #133) : arche en deux
   états lisible sur petit téléphone, égarés, toucher de l'arche, première éclosion sous l'arche
   (#44, #140), premier retour à la Noue.
2. Les trois tickets d'interface qui servent la vraie partie : ligne et fiche d'espèce (#31),
   achats, attente et blocages (#56), reprise du contexte (#124) ; puis le HUD et la révélation de
   la navigation (#55).
3. Finir ce qui est en développement autour de la mare : cadrages et dézoom (#29, #34), carte des
   profondeurs (#41), accueil et réglages (#66), disposition PC (#135). Le lot du 17 décembre
   complète la carte par la coupe interactive et l'alternative liste ; recette Unity encore requise.
4. **Refuge vécu** dans la vraie partie : fondé, deux renaissances, reprise de sauvegarde, aucun
   achat répété.

**Sortie de J3** : le refuge est vécu (pas seulement recetté). Alors seulement : l'**abri des
départs** (#75, Lamproies vers le Gour), puis la **halte de la Saumure** (#76) et l'**alcôve des
Carapaces** (#78), dont les décisions sont prises (spec du refuge §11, Q15 à Q21).

### J4 — Le monde continu, pilote de la Noue · P1 · conception maintenant, intégration après J3

Conception validée et fusionnée (#190, PR #189). Ce qui est **décidé** : coupe continue, cavités
prédéfinies révélées progressivement, obstacles naturels sans cadenas, ouverture unique ou par
étapes, choix libre sous dépendances, panneau contextuel informatif, **achat uniquement dans l'UI de
base**, reset à la renaissance sauf conservation explicitement acquise (le Sel en porte l'idée).
Répartition des écrans :

- **Explorer** : carte interactive de la coupe + liste ; découvertes, ouvertures de passages,
  visites ; apparaît à la **première expansion réellement possible** (peut-être dans la Noue), ce qui
  remplace l'ancien seuil du Gour une fois implémenté (#55).
- **Mare** : territoire observé par défaut, autres territoires ouverts sélectionnables ; Tribus,
  Améliorations (catalogue #162), puis onglet **Aménagements** révélé à la première proposition
  réelle des peuples.
- **Héros** : portrait sélectionnable + liste ; adaptations de phase B (#63) après la phase A.
- Plus tard : **expéditions simultanées** débloquées par connaissances et aménagements (#43, #84) ;
  **observatoire global** facultatif quand plusieurs territoires sont ouverts (#57, réglages des
  automatismes #164).

| Étape | Quand | Contenu |
|---|---|---|
| 4a. Inventaire | **fait le 16 décembre** | [`etudes/2026-12-16-monde-continu-4a-inventaire.md`](etudes/2026-12-16-monde-continu-4a-inventaire.md) : ce qui se réutilise, s'adapte ou manque ; quatre questions pour 4c et 4d. |
| 4b. Planche | **validée avec retouches le 16 décembre** (GO ; conception §10) : [`da/travail/2026-12-16-planche-noue/`](da/travail/2026-12-16-planche-noue/LISEZMOI.md) | petite mare initiale, cavité soupçonnée, découverte, ouverture, développement, accès inférieur, vue d'ensemble ; joindre les trois PNG de la revue visuelle, toujours absents du dépôt. **Validation de l'auteur.** |
| 4c. Fiches | **proposées le 16 décembre**, à valider : [`etudes/2026-12-16-monde-continu-4c-fiches-noue.md`](etudes/2026-12-16-monde-continu-4c-fiches-noue.md) (trois fiches existantes, une candidate, questions Q1 à Q6) | fiche de chaque cavité et passage de la Noue (type d'ouverture, paliers, déclencheur, coût, dépendances sans cycle ni impasse, reset ou conservation), dans le catalogue commun (#114) et la fiche de territoire (#116). |
| 4d. Arbitrages chiffrés | avec 4c ; **prix de N-4 mesuré le 16 décembre** (fiches 4c, §7) | voir §5 : prix, reliques, matrice de conservation, prédicat d'Explorer. Note chiffrée et simulation avant toute modification du noyau. |
| 4e. Maquettes | **composition Explorer validée par l’auteur le 21 décembre** : [maquette](da/travail/2026-12-21-explorer/LISEZMOI.md), [intégration](EXPLORER-REFONTE.md) | En-tête court, sections à plat, cavités en tuiles sombres et miniature repliée sur téléphone. Code du panneau intégré ; compilation Unity, captures et recette restent à faire. Les arbitrages mécaniques de 4c/4d ne sont pas modifiés. |
| 4f. Intégration | **après J3** ; N-4 déjà dans le noyau, la scène et Explorer (PR #203 à #205). **Recette préparée le 23 décembre** : §3.23, lignes 129 à 133, parties `n4-*` ; [prix remesuré sans capacité](etudes/mesures/2026-12-23-passage-des-loches-sans-capacite.md), ×1 tient. Q3 à Q6 rendues le 23 décembre (×1 ; ouvert, le passage propose « Galeries des loches », chiffres à valider) | la tranche Noue seule, sans deuxième moteur de progression ; recette dédiée (partie neuve sans Explorer, cavité soupçonnée puis ouvrable, ouverture unique et par étapes, double achat, reprise à un palier intermédiaire, ancienne sauvegarde, renaissance sans impasse, mobile et PC). |

Après la tranche Noue seulement, et chacun avec sa note chiffrée : l'onglet Aménagements, les
adaptations de phase B, les expéditions simultanées, l'observatoire global.

**Sortie de J4** : la Noue en monde continu est recettée. Pas de déploiement aux autres lieux avant.

### J5 — Le Gour, deuxième lieu enrichi · P1 · après J3 et J4

Fiche du Gour (#89, #116), avec les réglages économiques validés par la vraie partie sur la Noue ;
puis les autres territoires, un à un (Aven, Fosse, Faille, Saumure), sans nouveau moteur.

---

## 4. En continu, à petite dose

### Art en attente — prioritaire sur tout nouvel asset

Il bloque des tickets dont le code est fini.

- **Éveils du héros** (#134, seul ticket « en attente d'art ») : runes I à renforcer, voile II à
  vérifier, dans la mare et le portrait.
- **Validations à l'œil** : les quinze tribus redessinées (#131), les égarés (#133), l'arche (#74),
  les textes relus en jeu (#132, actes I à IX au « tu »).
- Ensuite : sources Aseprite et grenouille dorée (#61, droits avant publication), personnalité des
  espèces (#42), identité des reliques (#102), dessin de la pierre, vrais sons, ambiances III à VI.

### Mare vivante — un pilote par semaine au plus, dans la Noue, sans persistance ni économie

| Revue | Pilote | Condition |
|---|---|---|
| Phénomènes (#85) | les cinq déjà codés | recette seulement (J1) |
| Faune (#88) | gerris-scribes, codé | recette seulement (J1) |
| Mystères (#86) | les runes de l'eau | arbitrer la persistance de l'observation (partagée avec #88) |
| Interactions (#90, #122) | un geste sans récompense | arbitrer le conflit avec le pan |
| Vie collective (#108) | rassemblement au refuge | après J3 |
| Synergies (#83, #87) | observatoire des courants | après J5 (Gour et missions) |

### Études P1 du royaume, en documents seulement

#84 (découvertes des expéditions), #98 (intentions de vie), #100 (stades des aménagements),
#114 (catalogue commun, sert J4). Aucune n'est codée avant que J3 soit sorti.

---

## 5. Les arbitrages à rendre

Regroupés, pour une seule séance. Le lot C (A à J) est **rendu** ; ne pas le redemander.

| # | Question | Quand | Ticket |
|---|---|---|---|
| 1 | Inventaire exact des appareils de recette (Q6) | J1, tout de suite | #51, #53 |
| 2 | Intégrer le monde continu après le refuge **vécu** (proposé) ou seulement recetté ? | J1 | #190, #73 |
| 3 | Planche de la Noue en monde continu (états, vue d'ensemble) — **rendu le 16 décembre** : GO avec retouches, obstacle par territoire, cavités nageables (conception §10) | J4 (4b) | #190 |
| 4 | Prédicat de révélation d'Explorer, sa persistance entre vies, migration des parties passées par le Gour | J4 (4d) | #55, #190 |
| 5 | Cavités de la Noue : prix, ouverture unique ou par étapes, reliques consommées | J4 (4d) | #190, #114 |
| 6 | Matrice de conservation à la renaissance (découvertes, passages, aménagements ; rôle du Sel) | J4 (4d) | #190, #165 |
| 7 | Persistance de l'observation (runes de l'eau, faune) | avant le pilote #86 | #86, #88 |
| 8 | Conflit geste contemplatif / pan | avant le pilote #90 | #90, #122 |
| 9 | Phase B du corps : formules, rangs, coûts, seuils (note chiffrée) | après recette de la phase A | #63 |
| 10 | Expéditions simultanées : plafond, nœuds, coûts, migration du voyage unique | après J4 | #43, #84 |
| 11 | Observatoire global : révélation, achats transversaux, réglages des automatismes | après J4 | #57, #164 |
| 12 | Nouveaux achats de la Noue (C8), spécialités ciblées, emballement du pic | **après J2** | #162, #116, #165 |
| 13 | Textes longs des tribus, lots 2 à 4 (Fosse, Faille, Saumure) | en continu | #131 |

---

## 6. Calendrier indicatif

Une hypothèse : ce qui compte est l'ordre et les conditions de passage.

| Semaine | J1 — preuve | J2 — vraie partie | J3 — refuge | J4 — monde continu | Continu |
|---|---|---|---|---|---|
| 16–22 déc. | build à jour, recette iPhone, runner | partie lancée | — | inventaire 4a | éveils #134 |
| 23–29 déc. | recette Chromium / iPad, tri, ≥ 15 tickets fermés | premier relevé | recette #30, #73, #74, #77, #133 | planche 4b | validations tribus, égarés |
| 30 déc.–5 jan. | correctifs de recette | première renaissance | #31, #56, #124 | fiches 4c, arbitrages 4d, maquettes 4e | pilote #86 si arbitré |
| 6–12 jan. | non-régression | tableau simulé / observé | #55, #29, #34, #41 | — | — |
| ensuite | à chaque publication | refuge vécu (~vie 7), décision C8 | #75, puis #76, #78 | intégration 4f, puis Aménagements, phase B | le Gour (J5) |

---

## 7. Gelé

- **Nouvelles études** : aucune avant que le stock soit tranché. Le monde continu (#190, avec ses
  volets Mare, Explorer, Héros, expéditions et observatoire) est la seule direction nouvelle admise ;
  elle reste au stade de la conception jusqu'à J3.
- Catalogue enrichi des territoires (270 rangs), nouveaux achats de la Noue, spécialités ciblées
  (C8, attendent J2).
- Royaume P2 : #91, #92, #101, #103, #105, #123 ; identité musicale (#109).
- **Réserve** : builds Android et iOS (#139, ni date ni frais avant stabilité), notifications
  natives (#138 ; le planificateur pur existe), monétisation (Q14 : ni publicité, ni accélération
  payante, ni boutique, ni monnaie premium). Temples, portails, miracles : conçus, jamais construits,
  non bloquants.
- **`plancher-de-cadence.test.ts`, le test `PARQUÉ`** : il échoue, c'est voulu ; ne pas le « réparer ».

---

## 8. La méthode (inchangée)

### États d'un ticket

| État | Sens |
|---|---|
| **à concevoir** | Étude, document ou arbitrage à produire. Pas de code. |
| **prêt à développer** | Décidé et spécifié ; on peut coder. |
| **en développement** | Du code reste à écrire pour satisfaire les critères initiaux. |
| **en attente d'art** | Code terminé ; reste un travail artistique. |
| **en attente de recette** | Code terminé ; manque la recette sur build ou appareil réel. Ce n'est **pas** une validation. |
| **terminé** | Critères remplis et recette faite : le ticket se ferme. |

Priorités : `P0` consolider, `P1` utile maintenant, `P2` backlog sans implémentation. La description
initiale d'un ticket ne se réécrit pas ; l'état courant s'ajoute en commentaire « État au … ».

### Ce qui se décide seul, ce qui s'arbitre

- **Autonome** : les détails d'implémentation réversibles.
- **Soumis à l'auteur, regroupés** : nouvelles règles économiques, modifications importantes du
  récit, nouveaux systèmes, toute nouvelle persistance.
- Aucune constante, aucune partie de référence ne bouge sans arbitrage consigné.

### Art et son

Méthode hybride (Q32) : l'agent produit prototypes et planches, l'auteur valide la direction avant
intégration définitive. Quatre statuts à ne jamais confondre : **provisoire**, **prototype
approuvé**, **définitif**, **droits vérifiés**. Aucune prestation payante sans validation.

### Validation

Cinq niveaux toujours distingués (`docs/CI.md`) : tests purs .NET · compilation Unity · tests dans
Unity · recette WebGL · appareils réels. Des tests purs réussis ne valident pas une fonctionnalité
Unity. Recette matérielle dans l'ordre : iPhone Safari, iPad Safari, ordinateur Chromium, Android
Chrome. Largeurs de conception : 390 px CSS (courant), 360 (compact), 320 (repli) ; le PC est une
cible de premier rang (trois colonnes, clavier, focus visible).
