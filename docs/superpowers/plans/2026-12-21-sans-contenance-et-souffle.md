# Sans capacité de mana, Souffle de la vie — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Éteindre la capacité de mana (code gardé derrière un interrupteur), faire payer au Souffle seulement ce qui est construit pendant la vie, donner un prix à l'offrande, et mesurer l'effet.

**Architecture:** `Constantes.CONTENANCE_ACTIVE` (const) ; `Economie.Contenance` rend +∞ quand il est éteint, si bien que le pas, l'absence, les expéditions et `EstBloque` n'ont plus de plafond sans autre code. `EtatCycle.ProductionDeDepartParSeconde` retient le débit du premier instant de la vie ; `GainDeSoufflePrevu = S(pic) − S(départ)`. Les écrans cachent tout ce qui parle de capacité.

**Tech Stack:** Unity 6000.6.3f1, C#, NUnit (EditMode, PlayMode), simulateur C#, `outils/unity.sh`.

**Spec:** `docs/superpowers/specs/2026-12-21-sans-contenance-et-souffle-design.md`

## Global Constraints

- Les tests de la capacité restent, marqués `[Ignore("capacité éteinte (2026-12-21)")]`, pour un retour.
- Aucun champ statique modifiable (`ArchitectureTests`) : l'interrupteur est `const`.
- Parité : références régénérées seulement dans le commit qui nomme le changement, avec `docs/RESULTATS.md`.
- Une sauvegarde ancienne se recharge ; sans `productionDeDepart`, elle se lit à 0.
- Mesure avant/après consignée avant la fusion.

## Review Focus

1. Une vie vide après une vraie vie : 0 Souffle, chaque fois (le bug).
2. Acheter des améliorations de Souffle en cours de vie puis renaître sans jouer : pas de boucle qui rapporte plus que le prix payé.
3. Une partie chargée d'avant (sans le champ) : se recharge, renaît, puis paie selon la nouvelle règle.
4. L'absence de 10 h sans plafond : le mana crédité reste borné par la durée comptée (6 h), sans infini à l'écran.
5. La pierre : une offrande ne prend que son prix ; sans de quoi payer, rien ne se passe.

---

### Task 1: Mesure avant
- [ ] `Tests/MesureSansContenanceTests.cs` (`[Explicit]`) : `Simuler(8, POLITIQUE_PAR_DEFAUT)` ; écrire par vie : durée, paliers, pic, Souffle gagné ; et les temps cumulés pour atteindre le Gour, l'Aven, le fond, dans `docs/etudes/2026-12-21-sans-contenance/avant.md`. Lancer sur l'état actuel ; commit.

### Task 2: Le Souffle de la vie
- [ ] Tests EditMode (`SouffleDeLaVieTests`) : `Une_vie_vide_ne_rapporte_rien` (après une vraie vie, `Renaitre` puis 5 s de `Tick` : `GainDeSoufflePrevu == 0`, cinq fois de suite) ; `Une_vraie_vie_paie_son_pic_moins_son_depart` (= S(pic) − S(départ)) ; `Le_depart_est_retenu_a_la_renaissance` (= production totale du premier instant) ; `Une_sauvegarde_sans_depart_se_relit_a_zero` ; aller-retour de sauvegarde.
- [ ] `EtatCycle.ProductionDeDepartParSeconde` (optionnel, en dernier, défaut 0) ; `Renaitre` le pose ; `Persistance` l'écrit (`productionDeDepart`) et le relit ; `GainDeSoufflePrevu` selon la spec §3.3.
- [ ] Vert ; commit.

### Task 3: La capacité éteinte et le rééquilibrage (spec §3.1, §3.6)
- [ ] Tests (`SansContenanceTests`) : `L_interrupteur_est_eteint` ; `Sans_capacite_le_mana_ne_plafonne_pas` ; `Bloque_seulement_quand_tout_est_creuse` ; `Le_creux_monte_de_4_5_par_palier` ; `L_heritage_vaut_les_paliers_ouverts_au_plus_haut` ; `Le_multiplicateur_d_heritage_vaut_1_4_au_dela_de_onze_paliers` ; `Une_technique_d_heritage_vaut_un_palier_de_plus`.
- [ ] `Constantes.CONTENANCE_ACTIVE = false` ; `Economie.Contenance` → +∞ si éteint ; `CROISSANCE_DU_COUT_DE_CREUSER` (4,5 éteinte, `g` sinon) pour `Echelles.PuissanceDeG`.
- [ ] `Densite` : `LaisseeParLeCycle(paliersOuverts)` ; `Multiplicateur(etat)` = `HERITAGE_PAR_PALIER^max(0, densité − MARGE_D_HERITAGE)` × facteurs `GainDeDensite` et `DensiteConservee` ; nœuds `renaissance-heure` et `renaissance-ce-qui-reste` → facteur `HERITAGE_PAR_PALIER`. Capacité active : l'ancienne loi, intacte.
- [ ] Simulateur : règle du joueur attentif (spec §3.5), `Politique.VieMinimaleAvantDeRenaitreSecondes`, `AttenteMaxAvantDeRenaitreSecondes`, `PartDeLaVieAvantDeRenaitre`.
- [ ] Les tests qui supposent un plafond ou l'ancienne densité : `[Ignore]` avec le motif ou adaptés, un par un, après lecture.
- [ ] Mesure (`MesureSansContenanceTests`) ≈ `heritage-ancre-joueur-qui-pietine.md` ; vert ; commit.

### Task 4: La pierre a un prix
- [ ] Tests : `L_offrande_coute_le_palier_sous_le_fond` ; `Sans_le_prix_rien_ne_se_passe` ; `L_offrande_ne_prend_que_son_prix`.
- [ ] `Pierre.Prix(etat)` = `CoutBaseDuPalier(NOMBRE_DE_PALIERS + Offrandes)` ; `PeutDedier`, `Dedier` ; textes de la pierre si besoin.
- [ ] Vert ; commit.

### Task 5: La fin d'une vie et le simulateur
- [ ] Signaux « prêt à renaître » sur `GainDeSoufflePrevu > 0` : `Revelation`, `Objectifs`, `FicheDuHeros`, `Scene/Tribus` (vérifier chacun).
- [ ] Vert ; commit.

### Task 6: Les écrans sans capacité
- [ ] Cacher : jauge et libellé de la barre (`Barre`), tuiles/explications (`FicheDuHeros`, `ExplicationsDuHeros`), « Rester t'a gagné », retour (`Retour` : contenance, stock plein), `Renaissance` (contenance gardée), raisons `Disponibilites` (contenance), expéditions (débordement), objectifs, rappels, journal.
- [ ] Tests PlayMode adaptés ; captures ; vert ; commit.

### Task 7: Mesure après, parité, docs, fusion
- [ ] Relancer la mesure → `apres.md` ; comparer ; `docs/RESULTATS.md` ; régénérer les références de parité ; recette (lignes) ; suites complètes ; PR ; fusion.
