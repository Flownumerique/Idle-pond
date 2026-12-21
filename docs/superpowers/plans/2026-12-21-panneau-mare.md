# Panneau Mare refait — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Le panneau Mare d'après le design validé : sélecteur ×1/×5/×10/Max, un seul bouton et une jauge de palier par tribu, une liste de tribus et une liste d'améliorations tous lieux, icônes de lieu, 24 nouveaux noms.

**Architecture:** On refait en place `Mare.cs` et `AmeliorationsDeLaMare.cs`. La quantité achetée est un réglage du joueur (`Reglages.QuantiteDAchat`) ; un module pur (`QuantitesDAchat`) dit le lot et son coût d'après `Economie`. Le sélecteur de territoire de la PR #221 quitte le panneau ; les achats restent gardés par l'accès au lieu.

**Tech Stack:** Unity 6000.6.3f1, UI Toolkit (UXML/USS), C#, NUnit (EditMode, PlayMode), `outils/unity.sh`.

**Spec:** `docs/superpowers/specs/2026-12-21-panneau-mare-design.md` · maquette https://claude.ai/artifact/8uzjaugGVf7GsiByiBMRjR

## Global Constraints

- Aucun prix, effet ni constante économique ne change.
- Style de la refonte du 18 décembre : Jersey 15 pour prix et titres (classe `pixel` / `bouton-cout`), lignes d'achat compactes, chaque `:hover`/`:active`/`:focus` ajouté a sa classe jumelle (`.etat-survol`, `.etat-enfonce`, `.etat-focus`).
- Aucun spoiler : une tribu ou un lieu pas atteint ne se montre pas (sauf l'indice « ??? » de la prochaine rencontre).
- Lexique : aucun mot mort dans un identifiant (`LexiqueTests` : pas de « place », « banc », « population »…).
- Interface sans horloge (`ArchitectureTests`) : pas de `Time` dans `Jeu/UI`.
- Défaut du sélecteur : ×1. Le choix survit au rechargement.
- Seuils de la jauge : `Constantes.SEUILS_DE_JALON` (10, 25, 50, 100, puis chaque 100).
- Effets courts : « +N % de mana », « −N % pour creuser », « −N % pour accueillir », « −N % pour améliorer ».
- Les 24 noms : ceux de la spec §6, mot pour mot.

## Review Focus

1. Max sans de quoi payer un niveau : bouton « +1 » éteint avec le prix d'un niveau, jamais un achat à 0.
2. ×10 avec une tribu proche du niveau maximal : le lot s'arrête au maximum (`LotDeNiveauxExact` le borne), le bouton dit le vrai nombre.
3. Changer de quantité pendant qu'un panneau est ouvert : tous les boutons suivent au rafraîchissement suivant, sans rouvrir.
4. Une partie au Gour : une tribu de la Noue s'achète depuis la liste unique (le garde de territoire ne la bloque plus).
5. Un fichier de réglages ancien, sans `QuantiteDAchat` : relu en ×1, sans erreur.

---

### Task 1: La quantité achetée (réglage et lot)

**Files:**
- Create: `Assets/IdlePond/Jeu/UI/QuantitesDAchat.cs`
- Modify: `Assets/IdlePond/Jeu/Reglages/Reglages.cs` (champ, après `ObjectifReplie`)
- Test: `Assets/IdlePond/Tests/QuantitesDAchatTests.cs` ; `outils/dotnet/IdlePond.Pur.csproj` si le fichier est pur

**Interfaces:**
- Produces: `public enum QuantiteDAchat { Un, Cinq, Dix, Max }` ; `Reglages.QuantiteDAchat { get; init; } = QuantiteDAchat.Un` ; `public static (int Crans, Decimal Cout, bool Payable) QuantitesDAchat.Lot(EtatJeu etat, Espece espece, QuantiteDAchat q)` ; `public static string QuantitesDAchat.Libelle(QuantiteDAchat q)` → « ×1 », « ×5 », « ×10 », « Max ».

- [ ] **Step 1: tests** `Un_cinq_dix_achetent_exactement` (Un → `LotDeNiveauxExact(…,1)`, Cinq → 5, Dix → 10, mêmes crans et coût), `Max_sans_mana_dit_un_niveau_impayable` (mana 0 : Crans 1, Cout = `CoutDeNiveau` du niveau, Payable faux), `Max_paie_autant_que_possible` (= `LotMaximalDeNiveaux`), `Un_reglage_ancien_se_relit_en_x1` (JSON sans le champ → `QuantiteDAchat.Un`), `Libelles`.
- [ ] **Step 2:** `outils/unity.sh tests EditMode QuantitesDAchatTests` → échec (type absent).
- [ ] **Step 3:** implémenter ; `Payable` = `Disponibilites.EnMana(etat, cout).Payable`.
- [ ] **Step 4:** relancer → vert.
- [ ] **Step 5:** commit.

### Task 2: Les icônes des lieux

**Files:**
- Modify: `Assets/IdlePond/Jeu/UI/Icones.cs` (six tableaux 12 × 12, ceux de la maquette)
- Test: `Assets/IdlePond/Tests/IconesDesLieuxTests.cs`

**Interfaces:**
- Produces: `public static string[] Icones.DuLieu(string assise)` (noue, gour, aven, fosse, faille, saumure ; inconnu → `Icones.ESPECES`) ; `public static UnityEngine.Color Icones.CouleurDuLieu(string assise)` (couleurs de la maquette : noue #8fd18f, gour #8fb3c9, aven #6fe0cf, fosse #d6ecf7, faille #f0975a, saumure #e7b9c4).

- [ ] **Step 1: tests** `Chaque_lieu_livre_a_son_icone` (12 lignes de 12 caractères pour chaque `Assises.Toutes` livrée, toutes différentes), `Couleurs_distinctes`.
- [ ] **Step 2–4:** rouge, implémenter (même format que `Icones.GOUTTE`), vert.
- [ ] **Step 5:** commit.

### Task 3: Les noms et les effets courts

**Files:**
- Modify: `Assets/IdlePond/Noyau/Donnees/Textes.cs` (`TEXTES_DE_BONUS`, les 24 noms ; effets longs inchangés) ; `Assets/IdlePond/Jeu/UI/Format.cs`
- Modify (tests qui citent « Vase meuble ») : `Tests/ReductionsTests.cs`, `Tests/MouvementsDeLAbsenceTests.cs`, `TestsDeJeu/TiroirsTests.cs`
- Test: `Assets/IdlePond/Tests/EffetsCourtsTests.cs`

**Interfaces:**
- Produces: `public static string Format.EffetCourt(Bonus bonus)` : Production → « +{Part×100} % de mana » ; ReductionDeCout + CoutCreuser → « −{…} % pour creuser » ; CoutDeblocage → « pour accueillir » ; CoutNiveau → « pour améliorer » ; autre terme → l'effet long (`Textes`) sans « par rang ».

- [ ] **Step 1: tests** `Effets_courts` (noue-vase → « +10 % de mana », gour-roche-tendre → « −8 % pour creuser », gour-abris → « −20 % pour accueillir », gour-vasques → « −10 % pour améliorer »), `Les_24_noms` (chaque id → nom de la spec §6).
- [ ] **Step 2–4:** rouge, implémenter, vert ; adapter les trois tests qui citent l'ancien nom (« Vase nourricière »).
- [ ] **Step 5:** commit.

### Task 4: L'onglet Tribus — sélecteur, une ligne, une jauge

**Files:**
- Modify: `Assets/IdlePond/Jeu/UI/Mare.cs`, `Assets/IdlePond/Jeu/UI/Mare.uss`, `Assets/IdlePond/Jeu/UI/RacineDeLInterface.cs` (rappels d'achat, réglage)
- Test: `TestsDeJeu/EspecesAlleegeesTests.cs` (filtres, au-seuil), `TestsDeJeu/TiroirsTests.cs` (filtres), `Tests/FiltresDEspecesTests.cs` (supprimer avec `Retenue`), nouveau `TestsDeJeu/QuantiteDAchatJouableTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 2.
- Produces: éléments nommés `quantite-achat` (barre), `quantite-un`, `quantite-cinq`, `quantite-dix`, `quantite-max` (puces, classe `actif`), `palier-<espece>` (libellé « niv/seuil »), bouton unique `achat-<espece>` ; `Mare.Quantite` (lecture) ; rappel `Action<string, QuantiteDAchat> surAchat`.

- [ ] **Step 1: tests PlayMode** `Le_selecteur_regle_tous_les_boutons` (×5 choisi : bouton d'une tribu accueillie dit « +5 » et le coût de `QuantitesDAchat.Lot`), `Un_seul_bouton_par_tribu` (aucun `au-seuil-`, `lot-dix-`, `lot-max-`), `Acheter_en_x10_monte_de_dix`, `Max_sans_mana_reste_eteint`, `Le_choix_survit_au_rechargement` (réglage relu), `La_jauge_dit_niveau_sur_seuil` (niveau 12 → « 12/25 »), `Une_tribu_de_la_Noue_s_achete_au_Gour` (Review Focus 4).
- [ ] **Step 2:** `outils/unity.sh tests PlayMode QuantiteDAchatJouableTests` → rouge.
- [ ] **Step 3:** dans `Mare.cs` : barre de quantité en tête (puces `filtre`, comme les onglets fins), la ligne d'une tribu = vignette, icône du lieu (Task 2) à côté du nom, niveau, jauge + `palier-<id>` toujours visibles une fois accueillie, un `BoutonDAchat` (« Accueillir » à 0, sinon « +N » et le coût du lot) ; retirer `AchatAuSeuil`, `AchatDix`, `AchatMax`, les filtres, `Retenue`, `lieuxReplies`, les en-têtes de lieu (les groupes restent des conteneurs, en-têtes cachés) et `TerritoireGere` ; le texte du seuil, la note de stade et « lot en deçà » restent dans `Detail`. Dans `RacineDeLInterface` : le rappel lit `QuantiteDAchat` et appelle `p.Monter`, `p.MonterDe(id, 5|10)` ou `p.MonterAuMaximum` ; la puce écrit le réglage par `magasin.Modifier`.
- [ ] **Step 4:** vert ; adapter `EspecesAlleegeesTests` (plus de filtres, plus d'`au-seuil-`) et les tests de `TiroirsTests` sur les filtres ; supprimer `FiltresDEspecesTests.Les_filtres_restent_dans_le_territoire_gere` et les tests de `Retenue`.
- [ ] **Step 5:** commit.

### Task 5: L'onglet Améliorations — une liste, l'effet d'abord

**Files:**
- Modify: `Assets/IdlePond/Jeu/UI/AmeliorationsDeLaMare.cs`, `Mare.uss`, `RacineDeLInterface.cs` (`LieuDesAmeliorations`, `OuvrirLaMare(page, lieu)`)
- Test: `TestsDeJeu/TiroirsTests.cs` (`Mare_ameliorations_achete_vase_meuble_avant_le_gour` et voisins), `FicheDeLieuJouableTests.cs`, `VisiteTests.cs` (s'ils lisent `LieuDesAmeliorations`)

**Interfaces:**
- Consumes: Task 2, Task 3.
- Produces: `bonus-effet-court-<id>` (effet court, en tête), `bonus-nom-<id>` (nom · lieu, dessous) ; plus de `ameliorations-lieux` ni `ameliorations-lieu-<id>` ; un lien vers un lieu (carte des profondeurs) fait défiler jusqu'à sa première amélioration au lieu de changer de page.

- [ ] **Step 1: test PlayMode** `Toutes_les_ameliorations_des_lieux_atteints_se_suivent` (Noue et Gour atteints : les 8 rangées visibles dans une seule liste, Noue avant Gour ; Aven non atteint : aucune), `L_effet_court_vient_en_tete` (« +10 % de mana » pour noue-vase), `Un_lien_de_lieu_fait_defiler`.
- [ ] **Step 2–4:** rouge ; une seule liste (ordre `Assises`, puis registre), icône du lieu, effet court en gras, nom et lieu dessous, rang, bouton compact ; vert ; adapter les tests existants.
- [ ] **Step 5:** commit.

### Task 6: Retirer le territoire géré, garder l'accès

**Files:**
- Modify: `Assets/IdlePond/Jeu/UI/RacineDeLInterface.Territoires.cs`, `RacineDeLInterface.cs`, `ComparaisonDesEspeces.cs`, `Mare.uss` (`.mare-territoires`)
- Delete: `Assets/IdlePond/Jeu/UI/TerritoiresDeLaMare.cs` si plus rien ne l'utilise
- Test: `TestsDeJeu/TiroirsTests.cs` (tests de `mare-territoires`), `Tests/ContexteDeLaMareTests.cs` (garder ce qui teste `Accessible`)

**Interfaces:**
- Consumes: Tasks 4–5.
- Produces: `TribuDuTerritoireGere` et `BonusDuTerritoireGere` remplacés par `TribuAccessible(string id)` / `BonusAccessible(string id)` : vrais si le lieu de la tribu ou du bonus est atteint (`ContexteDeLaMare.Accessible`).

- [ ] **Step 1:** retirer le sélecteur et son câblage ; garder la position de défilement mémorisée de la Mare (`GarderLaPositionDeLaMare`) si elle ne dépend pas du territoire.
- [ ] **Step 2:** adapter ou supprimer les tests du territoire ; garder ceux de l'accès.
- [ ] **Step 3:** EditMode et PlayMode complets → verts.
- [ ] **Step 4:** commit.

### Task 7: Captures, recette, documentation, fusion

**Files:**
- Modify: `TestsDeJeu/CapturesDeControleDesReglages.cs` (×5 choisi sur une partie à plusieurs tribus), `docs/RECETTE-WEBGL.md` + `outils/recette/grille.html` (lignes 114 à 116 : sélecteur, liste unique, améliorations), `docs/da/travail/2026-12-18-audit-ui/README.md`
- Test: `python -m unittest outils/test_rapport.py`

- [ ] **Step 1:** `outils/unity.sh captures` ; regarder Mare (Tribus, Améliorations) aux cinq formats ; corriger.
- [ ] **Step 2:** lignes de recette, README d'audit, captures `.webp`.
- [ ] **Step 3:** EditMode, PlayMode, `test_rapport` verts ; PR, fusion avec `--match-head-commit`.
