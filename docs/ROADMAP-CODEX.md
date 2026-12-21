# IdlePond — la roadmap de Codex

**Tenue au** : 2026-12-21. Déclinaison de [`ROADMAP.md`](ROADMAP.md), qui seule fixe l'ordre, les
jalons J1 à J5 et les principes. En cas d'écart, `ROADMAP.md` fait foi. Roadmap jumelle :
[`ROADMAP-CLAUDE.md`](ROADMAP-CLAUDE.md).

**Le domaine de Codex** : la conception et les arbitrages à préparer, les planches de direction
artistique, et la ligne **monde continu / Explorer** déjà engagée (PR #218, #220). Codex ne touche
pas aux sprites du jeu ni au pipeline `outils/da/` : il livre des planches retenues, Claude les
intègre.

**Lot du 18 décembre — à relire / à recetter.** Correctifs de cadrage #29/#34 : rive au fond,
zoom borné par la hauteur disponible et restitution du regard avant la vue d'ensemble
([détail](CADRAGES-RETOUR-ENSEMBLE.md)). Le [dossier 4d](etudes/2026-12-18-monde-continu-4d-arbitrages.md)
est prêt avec la mesure N-4 réexécutée ; [séance groupée](etudes/2026-12-18-seance-arbitrage-codex.md),
[contrat #100](etudes/2026-12-18-stades-amenagements.md) et
[catalogue commun Noue #114](etudes/2026-12-18-catalogue-commun-noue.md) proposés.
Les trois planches de stades manquantes ont des propositions hors Git à examiner ; aucune
n'est encore retenue. Q1/Q2 et le principe des gestes sont déjà décidés ; Q3 à Q6 restent à rendre.
Aucun jalon, ticket ou résultat de recette Unity n'est déclaré acquis par ce lot.

---

## 1. Les règles du partage

- **Un ticket, un propriétaire.** Les tableaux ci-dessous et ceux de `ROADMAP-CLAUDE.md` ne se
  recoupent pas. Pour prendre un ticket de l'autre, le dire d'abord dans le ticket GitHub.
- **Branches** : `codex/…`, `docs/…`, `da/…` ou `feat/…` pour Codex ; `claude/…` pour Claude.
- **Fichiers partagés** (`RegistreDArt.cs`, `Textes.cs`, `Catalogue.asset`,
  `IdlePond.Pur.csproj`, `RECETTE-WEBGL.md`, `ROADMAP.md`) : petits commits, partir de `main` à jour,
  ne jamais réordonner ni reformater ce qu'on n'a pas écrit. Les lignes de recette se numérotent à
  la suite de la dernière présente sur `main`.
- **Unity n'est pas dans le cloud.** Toute PR qui touche `Assets/` le dit, liste ce qui n'a pas
  compilé et ce que l'auteur doit lancer. Les tests purs (`dotnet test outils/dotnet/IdlePond.Pur.csproj`)
  passent avant chaque PR.
- **Une planche est livrée** quand ses PNG sont dans `docs/da/travail/<date>-<sujet>/references/`
  (WebP), avec un `LISEZMOI.md` qui dit ce qui est **retenu**. Seules les planches retenues sont
  versionnées. Claude n'intègre que ce qui est retenu.

---

## 2. Maintenant — pendant J1 et J2

### 2.1 Monde continu / Explorer (code, J3 puis J4)

| Ordre | Ticket | Travail | Sortie |
|---|---|---|---|
| 1 | #41, #55 | Finir le lot Explorer de la PR #220 d'après la compilation Unity et la recette de l'auteur ; corriger ce qu'elle remonte. | lignes de recette Explorer à PASS |
| 2 | #29, #34 | Cadrages et dézoom de la mare, cohérents avec les repères caméra / héros / fond de #220. | en attente de recette |
| 3 | #190 (4c) | Faire valider les fiches de la Noue (Q1 à Q6) ; reporter les réponses. | fiches 4c validées |

**Après J3 seulement** : 4f, l'intégration de la tranche Noue en monde continu (`ROADMAP.md` J4),
puis l'onglet Aménagements, les expéditions simultanées (#43, #84) et l'observatoire global
(#57, #164), chacun avec sa note chiffrée.

### 2.1 bis Refonte UI — ce que Claude laisse à Codex (19 décembre)

La refonte de l'interface validée le 18 décembre (audit et maquettes :
`docs/da/travail/2026-12-18-audit-ui/`, artifact « Maquettes UI IdlePond — phase 0 ») est
appliquée par Claude partout **sauf sur la ligne Explorer / monde continu**, qui reste à Codex.
Le système de composants est déjà sur `main` (PR #230 à #234) : Codex l'applique, il ne le
redéfinit pas.

| Ordre | Travail | Fichiers | Sortie |
|---|---|---|---|
| 1 | **Recetter le panneau Explorer intégré** d’après la composition validée le 21 décembre : en-tête court, lieux à plat, cavités en tuiles sombres, action compacte et miniature repliée sur téléphone. [État et tests à lancer](EXPLORER-REFONTE.md). Vérifier le [cache des miniatures](EXPLORER-MINIATURES.md) et les [gestes sur les cartes](EXPLORER-GESTES.md). | `Debloquer.cs`, `FicheDeCavite.cs`, `ApercuDuLieu.cs`, `CarteDesProfondeurs.cs` | captures et recette restantes ; lot des gestes à compiler/tester dans Unity |
| 2 | **Recetter les commandes de la coupe sur la scène** (« De près / Le lieu / Ensemble », « Remonter voir », « Redescendre », zoom, « On regarde à … brasses ») : le bloc pixel défilable à droite est fusionné par #221. Vérifier ses limites et le cadrage choisi aux quatre formats. | `Visite.cs`, `CoupeInteractive.cs` | captures `ui-*-explorer` sans chevauchement |

Règles à tenir, vérifiées par les tests de la planche (`PlancheDesComposantsTests`) :

- toute règle `:hover`, `:active` ou `:focus` ajoutée dans `Mare.uss` a sa classe jumelle
  (`.etat-survol`, `.etat-enfonce`, `.etat-focus`) dans le même sélecteur, sinon
  `Chaque_pseudo_classe_a_sa_jumelle` échoue ;
- tailles, marges et couleurs par jetons (`Theme.uss` : `--e-1`…`--e-6`, `--t-*`,
  `--couleur-*`) ; jamais de taille en dur dans la police pixel ;
- captures de contrôle (`outils/unity.sh captures`) avant et après, aux quatre formats, déposées en
  WebP dans le dossier de l'audit ; une ligne d'avancement dans son `README.md`.

Claude, de son côté, fait L'œuf, puis la phase 5 (accueil sur la vraie mare, pause, réglages,
retour d'absence, ressenti) ; il ne touche pas aux fichiers listés ci-dessus.

**21 décembre — code préparé pour recette.** La PR #221 est adaptée à la refonte de `main`
`00a5d19` ; les tests récents et les composants sont préservés. Le bloc caméra est regroupé et
sa disposition calculée sur la scène visible. [État et limites](REFONTE-MARE-EXPLORER.md).
La [composition Explorer aux quatre formats](da/travail/2026-12-21-explorer/LISEZMOI.md) est
validée par l’auteur et intégrée au panneau : [état du lot](EXPLORER-REFONTE.md). Compilation Unity, captures `ui-*-explorer` et recette
restent à faire : aucun résultat n'est déduit de la maquette HTML ou des projections pures.
Le complément clavier de la carte corrige l'accès aux améliorations, le conflit avec Espace,
le défilement au focus et sa restitution vers la navigation visible. Trois scénarios PlayMode
et les lignes de recette 102 à 104 sont préparés, toujours **non testés dans Unity**.

**Suite du 21 décembre — #221 fusionnée dans `main` `6d14124`.** Le commit
[`54740cb`](https://github.com/Flownumerique/Idle-pond/commit/54740cba00e70bf35705b82aff8a62e3b44e78b1)
rapporte 1276 tests EditMode et 136 PlayMode sans échec sur le poste Unity, après corrections
des filtres, du contraste de cadrage et du test d'horloge. Ces résultats complètent l'état
ci-dessus pour la base fusionnée ; ils ne remplacent ni les captures ni la recette sur appareils.
Le nouveau [lot des miniatures](EXPLORER-MINIATURES.md) sépare le cache du décor des repères et
libère les textures au détachement. Ses nouveaux tests Unity et les lignes 105 à 106 restent
à exécuter. Les tests d'architecture existants rejoignent aussi la CI .NET sans moteur.

**Suite — #239 fusionnée dans `main` `03ee13a`.** Le lot des miniatures est intégré, avec le
ressenti des achats de #240 préservé. Le nouveau [lot des gestes](EXPLORER-GESTES.md) harmonise
la sélection sur miniature et coupe : glissement, plusieurs doigts et annulations ne choisissent
pas de destination. Ses trois tests PlayMode et les lignes de recette 114 à 115 restent à
exécuter dans Unity et sur appareils ; aucun PASS matériel n'est déduit des tests purs.

Le lot des gestes est reposé sur `main` `d81d4eb` : Carnet, fenêtres PC et outils de rapport
conservés. La refonte garde ses lignes 107 à 113 ; les gestes viennent ensuite, 114 et 115.

### 2.2 Planches de direction artistique

Prioritaires : elles débloquent du travail d'intégration déjà prêt chez Claude.

| Ordre | Ticket | Planche à faire retenir | Débloque chez Claude |
|---|---|---|---|
| 1 | #131 | Stades I à IV de la **Faille** (Braises vives, Salamandres, Dormeurs de boue au long corps à grande dorsale, Dragonnets), cohérents avec les variantes retenues. | stades de 4 tribus |
| 2 | #131 | Stades I à IV de la **Saumure** (Myxines scelleuses, Chimères, Gardiens de la mer close). | stades de 3 tribus |
| 3 | #131 | Stades II à IV des **Archers** (ramure sans fil au stade I) et des **Hachettes** (Nacre ondoyante au stade I ; Onde lunaire reste une variante, pas un stade). | stades de 2 tribus |
| 4 | #134 | Éveils du héros : runes I renforcées, voile II, lisibles dans la mare et le portrait (seul ticket « en attente d'art »). | intégration des éveils |
| 5 | #134 | Formes mythiques : décider lesquelles sont retenues (étude encore « à valider »). | apparence du héros (plus tard) |
| 6 | #131 | Représentants par stade : oui ou non, et à quoi ressemble un représentant au stade IV. | représentants par stade |

Contraintes de chaque planche : pixel art, cadres de jeu 39 × 27 (troupe) et 94 × 58
(représentant), lisible à 24 px sur fond du territoire, signes distinctifs gardés dans la troupe.

### 2.3 Conception à préparer (documents seulement)

| Ordre | Ticket | Document | Pour |
|---|---|---|---|
| 1 | #100 | Stades des aménagements : quel aménagement ouvre le stade III d'un peuple, quel développement ouvre le IV ; vérifier qu'aucun n'exige le stade qu'il ouvre (`LISEZMOI` du 16 décembre). | brancher les stades sur les aménagements (Claude) |
| 2 | #114 | Catalogue commun des cavités et aménagements, servi par J4. | J4 |
| 3 | #84, #98 | Découvertes des expéditions ; intentions de vie. | après J3 |
| 4 | #131 | Textes longs des tribus, lots 2 à 4 (Fosse, Faille, Saumure). | en continu |

**Gelé pour Codex comme pour Claude** : nouvelles études hors monde continu, spécialisations
chiffrées et C8 (attendent J2), royaume P2, monétisation (`ROADMAP.md` §7).

---

## 3. Ensuite — après J2

- **Les 63 spécialisations** : note chiffrée (coûts, seuils, effets, conservation) d'après les
  relevés de la vraie partie, puis pilote des Cultivateurs du Chœur des vairons. Code partagé :
  Codex conçoit et chiffre, Claude intègre les sprites et l'interface.
- **Héros › Apparence** : spécification de l'écran (affinité dominante, hybrides, favorites)
  une fois les formes retenues.
- **J5, le Gour** : fiche (#89, #116) avec les réglages validés sur la Noue.

---

## 4. Points de passage avec Claude

| Codex livre | Claude fait |
|---|---|
| planche de stades retenue (Faille, Saumure, Archers, Hachettes) | sprites des stades, catalogue, recette |
| décision « représentants par stade » | représentants aux stades II à IV |
| document #100 validé | stades III et IV branchés sur les aménagements |
| planche des éveils retenue (#134) | intégration des éveils |
| lot Explorer prêt pour recette | lignes de recette, parties de recette si besoin |

| Claude livre | Codex fait |
|---|---|
| rapport de recette J1 et tri des tickets | corrige ce qui touche Explorer / monde continu |
| relevés de la vraie partie lus (`RESULTATS.md`) | notes chiffrées 4d et spécialisations |
