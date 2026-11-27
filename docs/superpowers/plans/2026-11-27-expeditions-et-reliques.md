# Les expéditions et les reliques — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal :** une tribu convaincue part en expédition vers un lieu compatible, ne produit plus pendant
le voyage, et revient avec du mana et, par chance, une relique qui augmente la production ; des
exploits donnent aussi des reliques ; on les perd à la renaissance sauf celles qu'une amélioration
permet de garder.

**Architecture :** tout vit dans le noyau pur (`Assets/IdlePond/Noyau`). L'expédition est de l'état
du cycle ; `Reducteur.TickDetaille` la fait avancer du `dt` réel et coupe le pas à l'instant
d'arrivée pour rester exact ; le tirage passe par `EtatJeu.Prng`. `Partie` (Jeu) ne fait que
relayer gestes et événements ; l'interface lit l'état.

**Tech Stack :** Unity 6 (6000.6.3f1), C# 9, UI Toolkit, NUnit. Tests par
`outils/unity.sh tests EditMode [filtre]` / `PlayMode`, captures par `outils/unity.sh captures`
(fermer l'éditeur avant).

**Spec :** `docs/superpowers/specs/2026-11-27-expeditions-et-reliques-design.md`

## Global Constraints

- Noyau pur : aucune horloge, aucun `System.Random`, aucun `UnityEngine`, aucun champ statique mutable ; `static readonly IReadOnlyList` permis.
- Le PRNG n'est jamais tiré sur le chemin continu : seulement à l'arrivée d'une expédition (`Prng.Tirer`).
- Lexique (`LexiqueTests`) : « lieu », jamais « zone » ; ni « palier », « assise », « couche » dans les littéraux de `Assets/IdlePond/Jeu` (classes USS comprises) ni dans les textes affichés ; aucun mot mort (« perle », « gemme », « corail », « place »…).
- Textes d'écran seulement dans `Noyau/Donnees/Textes.cs` ; le noyau ne fabrique aucune phrase.
- Identifiants de registre figés (ils entrent dans les saves) ; nouvelles entrées **en queue**.
- Valeurs graines **[P]** dans `Constantes.cs` : durées Noue 2400 s, Gour 7200 s ; chance de relique 0,30 par lieu ; `K` = 1,2 ; effets de relique entre 1,10 et 1,25.
- `Partie` reste un miroir : aucune règle de jeu dans `Assets/IdlePond/Jeu`.
- Parité : la politique par défaut du simulateur ne lance pas d'expédition et n'achète pas l'amélioration de garde ; si une référence `Tests/Reference/*.json` change, la régénérer (`outils/unity.sh methode IdlePond.Tests.Outils.GenerateurDeReferences.Regenerer`), annuler le bruit de `parties.json` (`git checkout` si seuls deux flottants changent d'écriture) et consigner au journal de `docs/RESULTATS.md`.
- Commits en français, `type(portée): message`, terminés par les deux lignes `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` et `Claude-Session: https://claude.ai/code/session_01EphqWX4bLyqrF2MQDj5YEu`.

## Review Focus

- **Arrivée pendant une absence plafonnée** : une absence de 48 h sous plafond de 6 h ne crédite que 6 h ; une expédition de 2 h partie juste avant revient bien dedans, une qui restait 7 h ne revient pas. → Task 4.
- **Plusieurs arrivées dans un même pas impossibles mais arrivée pile sur la borne du pas** (`SecondesRestantes == dt`) : la tribu rentre, une seule fois. → Task 4.
- **Save d'avant la fonctionnalité** : se charge sans expédition ni relique, sans migration qui casse. → Task 2.
- **Renaissance pendant un voyage** : l'expédition s'efface, rien n'est versé, la tribu n'est pas « en voyage » dans la vie suivante. → Task 7.
- **Garder plus de reliques que permis ou une relique non tenue** : `Renaitre` tronque à l'allocation et ignore les ids inconnus ou non tenus. → Task 7.

---

### Task 1 : Les reliques et les graines

**Files :**
- Create : `Assets/IdlePond/Noyau/Donnees/Reliques.cs`
- Modify : `Assets/IdlePond/Noyau/Types.cs` (types), `Assets/IdlePond/Noyau/Constantes.cs` (graines), `Assets/IdlePond/Noyau/Donnees/Textes.cs` (noms et textes provisoires)
- Test : `Assets/IdlePond/Tests/ReliquesTests.cs`

**Interfaces :**
- Produces :
  - `enum SourceDeRelique { Expedition, Exploit }`, `enum PorteeDeRelique { Tribu, Lieu, Tout }` (Types.cs)
  - `sealed record Relique(string Id, string Assise, SourceDeRelique Source, IReadOnlyList<string> Tribus, PorteeDeRelique Portee, string Cible, double Multiplicateur)` — `Tribus` vide pour un exploit ; `Cible` = id d'espèce (Tribu), id d'assise (Lieu), null (Tout).
  - `static class Reliques { IReadOnlyList<Relique> Toutes; Relique ParId(string id); IReadOnlyList<Relique> DuLieu(string assiseId); Relique DExploit(string assiseId); }`
  - `Constantes.DUREES_D_EXPEDITION_SECONDES = {2400, 7200}`, `CHANCES_DE_RELIQUE = {0.30, 0.30}` (indexées par rang d'assise), `PART_DU_MANA_D_EXPEDITION = 1.2`.
  - `Textes.NOM_DES_RELIQUES : IReadOnlyDictionary<string, (string Nom, string Texte)>`.

Contenu v1 (ids figés, noms provisoires à faire valider par l'auteur) : Noue — `relique-noue-1` (expédition, tribus vairon, loche, épinoche, chabot, lamproie, ombre ; portée Tribu vairon, ×1,20), `relique-noue-2` (expédition, tribus loche, chabot ; portée Lieu noue, ×1,15), `relique-noue-exploit` (exploit ; portée Lieu noue, ×1,25) ; Gour — `relique-gour-1` (expédition, épinoche, ombre ; Lieu gour ×1,15), `relique-gour-2` (expédition, chabot, lamproie ; Tribu lamproie ×1,20), `relique-gour-exploit` (exploit ; Tout ×1,10). Ids d'assise : `Assises.Toutes[rang].Id`, jamais en littéral.

- [ ] **Step 1 : écrire `ReliquesTests`**

```csharp
[Test] public void Six_reliques_trois_par_lieu_jouable()  // Noue et Gour : 2 Expedition + 1 Exploit chacun
[Test] public void Les_ids_sont_uniques_et_ont_un_texte() // Textes.NOM_DES_RELIQUES contient chaque id, Nom et Texte non vides
[Test] public void Une_relique_d_expedition_nomme_des_tribus_compatibles()
// chaque tribu listée est du lieu de la relique ou du lieu juste en dessous (Espece.Assise rang = lieu.Rang ou lieu.Rang+1)
[Test] public void Une_relique_d_exploit_ne_nomme_aucune_tribu()
[Test] public void Les_effets_restent_modestes() // 1.10 <= Multiplicateur <= 1.25
[Test] public void Les_graines_d_expedition() // DUREES {2400,7200}, CHANCES {0.3,0.3}, K 1.2
```

- [ ] **Step 2 :** `outils/unity.sh tests EditMode ReliquesTests` → échec de compilation (types absents).
- [ ] **Step 3 :** implémenter types, registre, constantes `[P]` (doc-commentaire « graine, à régler au simulateur »), textes provisoires (sans mot mort).
- [ ] **Step 4 :** `outils/unity.sh tests EditMode` → tout passe (y compris `LexiqueTests`, `CanonTests`). Si `donnees.json` couvre les registres et change, régénérer et consigner.
- [ ] **Step 5 :** commit `feat(noyau): les six reliques de la Noue et du Gour`.

### Task 2 : L'état et la sauvegarde

**Files :**
- Modify : `Noyau/Types.cs` (`EtatCycle`, `EtatPermanent`), `Noyau/Renaissance.cs:57` (`CycleInitial`), `Noyau/Reducteur.cs:45` (`EtatInitial`), `Jeu/Persistance.cs:~232` (écriture) et `:~418-440` (lecture)
- Test : `Assets/IdlePond/Tests/PersistanceTests.cs` (ou le fichier de tests de save existant)

**Interfaces :**
- Produces :
  - `sealed record EtatExpedition(string Espece, string Assise, double SecondesRestantes, Decimal ManaPromis)`
  - `EtatCycle` gagne en queue `EtatExpedition Expedition` (null = aucune) et `IReadOnlyList<string> Reliques` (tenues dans la vie, jamais null).
  - `EtatPermanent` gagne en queue `IReadOnlyList<string> ReliquesTrouvees` (au moins une fois, jamais null).
  - Save : clés `expedition` (objet ou absente), `reliques`, `reliquesTrouvees`, lues avec repli comme `creuxDemandes` — pas de montée de `VERSION_SAVE` (le repli suffit).

- [ ] **Step 1 : tests**

```csharp
[Test] public void Une_expedition_et_des_reliques_font_l_aller_retour()
// état avec Expedition("chabot", idGour, 1234.5, Decimal.Parse("4.2e6")), Reliques {"relique-gour-1"}, ReliquesTrouvees {"relique-gour-1","relique-noue-1"}
// sérialiser puis charger : champs égaux (ManaPromis comparé en ToString())
[Test] public void Une_save_d_avant_les_expeditions_se_charge_sans_rien()
// supprimer les trois clés du JObject sérialisé, charger : Expedition null, Reliques vide, ReliquesTrouvees vide
```

- [ ] **Step 2 :** lancer → échec.
- [ ] **Step 3 :** implémenter ; `CycleInitial` pose `Expedition: null, Reliques: Array.Empty<string>()`, `EtatInitial` pose `ReliquesTrouvees: Array.Empty<string>()`.
- [ ] **Step 4 :** `outils/unity.sh tests EditMode` → tout passe ; les références de parité qui sérialisent l'état changent peut-être : régénérer, vérifier que seul l'ajout des clés vides apparaît, consigner.
- [ ] **Step 5 :** commit `feat(noyau): l'expédition et les reliques dans l'état et la save`.

### Task 3 : Partir en expédition

**Files :**
- Create : `Assets/IdlePond/Noyau/Expeditions.cs`
- Modify : `Noyau/Reducteur.cs` (geste), `Noyau/Economie.cs:131` (`DebitDeLEspece` : 0 en voyage)
- Test : `Assets/IdlePond/Tests/ExpeditionsTests.cs`

**Interfaces :**
- Consumes : Task 1 (`Reliques`, constantes), Task 2 (`EtatExpedition`, `Cycle.Reliques`).
- Produces (`static class Expeditions`) :
  - `bool Debloquees(EtatJeu etat)` — `Math.Max(Permanent.ProfondeurMaxAtteinte, Cycle.PaliersOuverts) > Assises.Toutes[1].IndexPremierPalier`.
  - `bool LieuOuvert(EtatJeu etat, Assise lieu)` — `lieu.IndexPremierPalier < Cycle.PaliersOuverts`.
  - `IReadOnlyList<Assise> LieuxCompatibles(EtatJeu etat, Espece espece)` — son lieu et celui de rang −1, ouverts, dans l'ordre des rangs.
  - `double DureeSecondes(Assise lieu)`.
  - `IReadOnlyList<Relique> ReliquesARapporter(EtatJeu etat, Espece espece, Assise lieu)` — reliques `Expedition` du lieu dont `Tribus` contient l'espèce, non tenues dans `Cycle.Reliques`.
  - `Decimal ManaPromis(EtatJeu etat, Espece espece, Assise lieu)` — `Economie.ProductionDeLEspece(etat, espece) × DureeSecondes(lieu) × PART_DU_MANA_D_EXPEDITION`.
  - `bool EnVoyage(EtatJeu etat, string especeId)`.
  - `Reducteur.PartirEnExpedition(EtatJeu etat, string especeId, string assiseId) : EtatJeu` — rend **la même référence** si refusé (pas débloquées, tribu non convaincue ou niveau 0, lieu non compatible ou fermé, expédition déjà en cours).

- [ ] **Step 1 : tests** (état de base `EtatDeTravail.Creer()`, Gour ouvert)

```csharp
[Test] public void Avant_la_percee_on_ne_part_pas()           // Reducteur.EtatInitial(1) : Debloquees false ; geste → même référence
[Test] public void Une_tribu_du_Gour_va_au_Gour_et_a_la_Noue() // LieuxCompatibles(chabot) = [noue, gour] ; vairon = [noue]
[Test] public void Partir_fige_le_mana_promis_et_la_duree()
// ManaPromis == ProductionDeLEspece(avant, chabot) * 7200 * 1.2 (ToString égal) ; SecondesRestantes == 7200
[Test] public void En_voyage_la_tribu_ne_produit_plus()       // ProductionDeLEspece(apres, chabot) == 0 ; les autres inchangées
[Test] public void Une_seule_expedition_a_la_fois()           // second départ → même référence
[Test] public void Les_departs_refuses_rendent_le_meme_etat()  // tribu non convaincue ; vairon vers le Gour ; lieu fermé
[Test] public void Le_mana_promis_ne_bouge_plus()             // après Ameliorer(chabot) en voyage, Expedition.ManaPromis inchangé
```

- [ ] **Step 2 :** lancer → échec.
- [ ] **Step 3 :** implémenter.
- [ ] **Step 4 :** `outils/unity.sh tests EditMode` → tout passe (`CaptationTests` inclus).
- [ ] **Step 5 :** commit `feat(noyau): partir en expédition`.

### Task 4 : Le retour, dans le pas

**Files :**
- Modify : `Noyau/Reducteur.cs:8` (`ResultatDeTick`), `:139-191` (`TickDetaille`), `Noyau/Expeditions.cs` (arrivée)
- Test : `Assets/IdlePond/Tests/ExpeditionsTests.cs`, `Assets/IdlePond/Tests/EquivalenceDePasTests.cs`

**Interfaces :**
- Consumes : Task 3.
- Produces :
  - `sealed record RetourDExpedition(string Espece, string Assise, Decimal Mana, string Relique)` — `Relique` null si rien trouvé.
  - `ResultatDeTick(EtatJeu Etat, IReadOnlyList<string> Declenches, IReadOnlyList<RetourDExpedition> Retours = null)` ; propriété ou appelants : `Retours ?? vide`.
  - `static (EtatJeu Etat, RetourDExpedition Retour) Expeditions.Arriver(EtatJeu etat)` — verse `ManaPromis` (borné par `Economie.Contenance`, le surplus vers `Permanent.ManaAmbiant`), tire `Prng.Tirer` une fois ; si valeur < `CHANCES_DE_RELIQUE[lieu.Rang]` et qu'il reste des candidates (`ReliquesARapporter`), tire une seconde fois pour l'index `(int)(v * n)` ; ajoute la relique à `Cycle.Reliques` et, si absente, à `Permanent.ReliquesTrouvees` ; pose `Expedition = null`.

Coupure du pas : dans `TickDetaille`, si `Cycle.Expedition != null` et `SecondesRestantes <= dt`, faire `TickDetaille(etat, r, absent, deja)` sans l'expédition qui arrive (elle a encore `r` restantes → la décompter à 0 dans ce premier morceau), puis `Arriver`, puis `TickDetaille(·, dt − r, absent, deja + r)` ; concaténer `Declenches` et `Retours`. Sinon, décompter `SecondesRestantes -= dt`. Le décompte suit le `dt` réel, jamais le séjour.

- [ ] **Step 1 : tests**

```csharp
[Test] public void La_tribu_revient_au_bout_de_sa_duree()
// partir (Gour, 7200 s), Tick 7199 → toujours en voyage ; Tick 1 → Expedition null, Retours.Count == 1, chabot produit de nouveau
[Test] public void Le_retour_verse_le_mana_promis() // mana après = min(avant + production·dt + promis, contenance) à 1e-9 relatif près
[Test] public void Le_tirage_est_reproductible()   // même graine, mêmes gestes → même Relique ; Prng avancé de 1 ou 2 tirages
[Test] public void Sans_relique_a_trouver_seulement_le_mana() // Cycle.Reliques contient déjà les candidates → Relique null
[Test] public void Une_relique_trouvee_entre_au_journal_permanent()
[Test] public void Un_retour_pile_sur_la_fin_du_pas()   // SecondesRestantes == dt → un seul retour, Expedition null
[Test] public void Une_absence_plafonnee_ne_ramene_que_ce_qui_tient_dedans()
// HorsLigne.Crediter, absence de 48 h sous plafond de 6 h :
//   départ normal (7200 s restantes) → revenue, un seul retour ;
//   état forgé avec SecondesRestantes = 7 h → pas revenue, SecondesRestantes == 3600
// EquivalenceDePasTests :
[Test] public void Une_expedition_ne_coupe_pas_l_equivalence_de_pas()
// départ chabot ; 480 pas de 60 s vs un pas de 8 h → Comparer(...) ; même Relique
```

- [ ] **Step 2 :** lancer → échec.
- [ ] **Step 3 :** implémenter.
- [ ] **Step 4 :** `outils/unity.sh tests EditMode` → tout passe ; parité inchangée (aucune référence ne part en expédition).
- [ ] **Step 5 :** commit `feat(noyau): la tribu revient, le pas coupé à son arrivée`.

### Task 5 : Les reliques dans la production

**Files :**
- Modify : `Noyau/Types.cs` (`TermeDeFormule.MultiplicateurDeReliques`, `QuoiSource.Reliques` en queue), `Noyau/Economie.cs:131-141` et `:277-316`
- Test : `Assets/IdlePond/Tests/CaptationTests.cs`, `ExpeditionsTests.cs`

**Interfaces :**
- Produces : `double Economie.MultiplicateurDesReliques(EtatJeu etat, Espece espece)` — produit des `Multiplicateur` des reliques de `Cycle.Reliques` qui visent l'espèce (Tribu = espece.Id, Lieu = espece.Assise, Tout). Appliqué dans `DebitDeLEspece` (`.Fois(...)`) ; ligne `LigneDeCaptation(MultiplicateurDeReliques, valeur, SourceDeTerme(QuoiSource.Reliques, nombre de reliques qui la visent))` dans `DetailDeCaptation`. Le toucher n'est pas visé (il ne dépend pas des tribus) : pas de ligne dans `DetailDuToucher`. Texte de la ligne dans `Textes` (comme les autres termes).

- [ ] **Step 1 : tests**

```csharp
[Test] public void Une_relique_de_tribu_multiplie_sa_tribu_seule() // relique-gour-2 tenue : lamproie ×1.20, chabot ×1
[Test] public void Une_relique_de_lieu_multiplie_les_tribus_du_lieu()
[Test] public void Les_reliques_se_multiplient_entre_elles()       // deux reliques visant la même tribu → produit
// CaptationTests : le test existant « produit des lignes == production » doit passer avec des reliques tenues — ajouter un cas
```

- [ ] **Step 2 :** lancer → échec. **Step 3 :** implémenter. **Step 4 :** `outils/unity.sh tests EditMode` → tout passe. **Step 5 :** commit `feat(noyau): les reliques multiplient la production`.

### Task 6 : Les exploits

**Files :**
- Modify : `Noyau/Expeditions.cs` (ou `Noyau/Exploits.cs` si le fichier dépasse ~200 lignes), `Noyau/Reducteur.cs` (`TickDetaille`, après `VerifierSucces`)
- Test : `Assets/IdlePond/Tests/ExploitsTests.cs`

**Interfaces :**
- Produces : `static (EtatJeu Etat, IReadOnlyList<string> Reliques) Exploits.Verifier(EtatJeu etat)` — pour chaque lieu dont toutes les espèces (`Especes.DeLAssise`) sont débloquées au niveau ≥ `Constantes.SEUIL_DU_DRAPEAU_PERMANENT` et dont la relique d'exploit n'est pas dans `Cycle.Reliques` : l'ajoute (et à `ReliquesTrouvees`). Une tribu en voyage compte. `ResultatDeTick` gagne `IReadOnlyList<string> Exploits = null`.

- [ ] **Step 1 : tests**

```csharp
[Test] public void Toute_la_Noue_au_niveau_100_donne_sa_relique() // vairon et loche à 100, Tick 1 → Cycle.Reliques contient relique-noue-exploit, Exploits == [id]
[Test] public void Une_tribu_a_99_ne_suffit_pas()
[Test] public void L_exploit_ne_tombe_qu_une_fois_par_vie()       // deuxième Tick → Exploits vide
[Test] public void Une_tribu_en_voyage_compte_pour_l_exploit()
```

- [ ] **Steps 2-5 :** échec ; implémenter ; `outils/unity.sh tests EditMode` → tout passe ; commit `feat(noyau): les exploits rendent la relique du lieu`.

### Task 7 : Garder des reliques à la renaissance

**Files :**
- Modify : `Noyau/Types.cs:93` (`PorteeDAmelioration.Reliques` en queue), `Noyau/Donnees/AmeliorationsDeRenaissance.cs` (`RELIQUES_ID = "amelioration-reliques"`, en queue du registre), `Noyau/Economie.cs:412` (coût) et `:480` (`AmeliorationAuMaximum`), `Noyau/Constantes.cs`, `Noyau/Renaissance.cs:93`, `Simulateur/Simulateur.cs` (les politiques d'achat existantes ignorent cette portée), `Noyau/Donnees/Textes.cs`, `Jeu/UI/AmeliorationsDeRenaissance.cs` si elle a besoin du texte
- Test : `Assets/IdlePond/Tests/ReliquesALaRenaissanceTests.cs`

**Interfaces :**
- Produces :
  - `Constantes.SOUFFLE_COUT_D_AMELIORATION_DES_RELIQUES`, `RATIO_COUT_D_AMELIORATION_DES_RELIQUES`, `RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES = 4` **[P]** (valeurs libres au constructeur, chères : la garde n'arrive pas avant plusieurs vies).
  - `int Renaissance.ReliquesGardables(EtatJeu etat)` — rang 0..3 → rang ; rang 4 → `int.MaxValue`.
  - `Renaissance.Renaitre(EtatJeu etat, IReadOnlyList<string> gardees = null)` — `Cycle.Reliques` de la vie suivante = les ids de `gardees` tenus dans la vie, sans doublon, dans l'ordre donné, tronqués à `ReliquesGardables` ; l'expédition en cours s'efface (via `CycleInitial`), rien n'est versé.

- [ ] **Step 1 : tests**

```csharp
[Test] public void Sans_amelioration_on_perd_tout()
[Test] public void Au_rang_2_on_garde_les_deux_premieres_choisies() // gardees = 3 ids tenus → 2 premiers
[Test] public void On_ne_garde_ni_une_relique_non_tenue_ni_un_id_inconnu()
[Test] public void Au_dernier_rang_on_garde_tout()
[Test] public void Une_renaissance_en_voyage_efface_l_expedition()  // Expedition null, aucun mana ajouté au cycle suivant
[Test] public void Les_politiques_du_simulateur_n_achetent_pas_la_garde() // AcheterAuMieux avec Souffle énorme : rang reliques 0
```

- [ ] **Steps 2-5 :** échec ; implémenter ; `outils/unity.sh tests EditMode` → tout passe, `parties.json` inchangé ; commit `feat(noyau): garder des reliques à la renaissance`.

### Task 8 : La partie, les annonces et la carte de retour

**Files :**
- Modify : `Jeu/Partie.cs` (gestes, annonces, `RapportDeRetour`), `Jeu/HorsLigne.cs` (`RetourDeHorsLigne` porte les retours), `Jeu/UI/Annonces.cs:76` (`TexteDe`), `Jeu/UI/Retour.cs` (une ligne), `Noyau/Donnees/Textes.cs`
- Test : `Assets/IdlePond/Tests/EvenementsTests.cs`

**Interfaces :**
- Consumes : Tasks 3, 4, 6, 7.
- Produces :
  - `Partie.PartirEnExpedition(string especeId, string assiseId)` ; `Partie.Renaitre(IReadOnlyList<string> gardees = null)` (signature existante étendue).
  - Annonces, sur le modèle de `ANNONCE_DE_LIEU` : `Partie.ANNONCE_D_EXPEDITION = "expedition:"` + `espece|assise|relique` (relique vide si aucune) ; `Partie.ANNONCE_D_EXPLOIT = "exploit:"` + id de relique. `Annonces.TexteDe` les traduit par `Textes.RetourDExpedition(espece, assise, relique)` et `Textes.ReliqueDExploit(id)`.
  - `RetourDeHorsLigne(..., IReadOnlyList<RetourDExpedition> Retours = null, IReadOnlyList<string> Exploits = null)` ; `RapportDeRetour` gagne en queue `IReadOnlyList<RetourDExpedition> Expeditions`, et `Retour.cs` montre une ligne par retour (même texte que l'annonce).
  - Textes : `RETOUR_D_EXPEDITION = "{0} est revenu de {1}."`, `RETOUR_D_EXPEDITION_AVEC = "{0} est revenu de {1} avec {2}."`, `RELIQUE_D_EXPLOIT = "{0} te revient."` (noms de tribu et de lieu via `Format.NomDeLAssise` / noms d'espèce existants).

- [ ] **Step 1 : tests**

```csharp
[Test] public void Un_retour_present_s_annonce()           // partie, départ, Avancer(7200) → AAnnoncer contient "expedition:chabot|<gour>|..."
[Test] public void Un_retour_absent_va_au_rapport()        // départ, horloge +3 h, Reprendre → Rapport.Expeditions.Count == 1, rien dans AAnnoncer pour lui
[Test] public void Un_exploit_s_annonce()
[Test] public void Chaque_annonce_a_son_texte()            // TexteDe ne lance pas pour les deux préfixes ; textes passent LexiqueTests
```

- [ ] **Steps 2-5 :** échec ; implémenter ; `outils/unity.sh tests EditMode` puis `PlayMode` → tout passe ; commit `feat(jeu): les retours d'expédition s'annoncent et se racontent`.

### Task 9 : L'interface — partir, voir le voyage, choisir quoi garder

**Files :**
- Modify : `Jeu/UI/Captation.cs` (tiroir des espèces), `Jeu/UI/Renaissance.cs`, `Jeu/UI/Succes.cs` (bibliothèque), `Jeu/UI/Mare.uss`, `Noyau/Donnees/Textes.cs`, `TestsDeJeu/CapturesDeControleDesReglages.cs`
- Test : un test PlayMode dans `TestsDeJeu/MareJouableTests.cs` (ou nouveau `ExpeditionsJouablesTests.cs`)

**Interfaces :**
- Consumes : `Expeditions.*` (Task 3), `Partie.PartirEnExpedition`, `Partie.Renaitre(gardees)`, `Renaissance.ReliquesGardables`, `Textes.NOM_DES_RELIQUES`.
- Ce que l'écran montre (spec, croquis) : sur la fiche d'une tribu convaincue, si `Debloquees` — les lieux compatibles avec leur durée (bouton « Partir vers {lieu} · {durée} »), les reliques qu'elle peut rapporter (tenue : nom ; sinon silhouette « ? ») ; pendant un voyage, « En expédition vers {lieu} — revient dans {durée} » sur sa fiche et aucun bouton de départ ailleurs. Écran de renaissance : si `ReliquesGardables > 0` et des reliques tenues, une case par relique, au plus `ReliquesGardables` cochées, transmises à `Partie.Renaitre`. Bibliothèque : une section « Reliques » — trouvées au moins une fois (nom, texte, effet), les autres en silhouette ; les reliques d'exploit montrent leur condition. Les éléments sont construits une fois et mis à jour (règle de `Elements`), classes USS sans mot interdit.

- [ ] **Step 1 : test PlayMode**

```csharp
[UnityTest] public IEnumerator Partir_en_expedition_depuis_la_fiche()
// partie avec Gour ouvert (EtatDeLaNoue + percée, comme les captures), ouvrir Tiroir.Especes,
// Doigt.Toucher(bouton de départ du chabot vers le Gour) → partie.Etat.Cycle.Expedition.Espece == "chabot"
```

- [ ] **Step 2 :** lancer `outils/unity.sh tests PlayMode` → échec.
- [ ] **Step 3 :** implémenter les trois écrans.
- [ ] **Step 4 :** `outils/unity.sh tests EditMode`, `PlayMode` → tout passe ; ajouter aux captures d'interface `ui-telephone-expedition.png` (fiche avec choix), `ui-telephone-en-voyage.png`, `ui-telephone-reliques.png` (bibliothèque) ; `outils/unity.sh captures` et relire les PNG (rien ne se chevauche, lisible).
- [ ] **Step 5 :** commit `feat(ui): partir en expédition, le voyage et les reliques à l'écran`.

### Task 10 : Le simulateur joue les expéditions, et la mesure

**Files :**
- Modify : `Simulateur/Simulateur.cs` (`Politique` + boucle `Simuler` au relevé)
- Create : `Assets/IdlePond/Tests/MesureDesExpeditionsTests.cs` (`[Explicit]`, écrit `Logs/mesures/expeditions.md`)
- Modify : `docs/RESULTATS.md` (nouveau Finding avec le tableau mesuré), `docs/ROADMAP.md` (chantier 6 : expéditions faites, valeurs [P] à régler)
- Test : `Assets/IdlePond/Tests/SimulateurTests.cs`

**Interfaces :**
- Produces : `Politique` gagne en queue `bool PartirEnExpedition = false` ; `static (string Espece, string Assise)? Simulateur.ExpeditionAuMieux(EtatJeu etat)` — parmi les tribus convaincues hors voyage ayant au moins une relique à rapporter dans un lieu compatible : la moins productive ; vers le lieu compatible le plus profond qui a des candidates ; null s'il n'y en a pas ou si une expédition est en cours. Appelée à chaque relevé, après `Depenser`.

- [ ] **Step 1 : tests**

```csharp
[Test] public void Par_defaut_le_simulateur_ne_part_jamais() // Simuler(3) : aucune ReliquesTrouvees ; parties.json inchangé (parité)
[Test] public void Avec_la_politique_il_rapporte_des_reliques() // PartirEnExpedition = true, 6 cycles, monde entier : ReliquesTrouvees non vide
```

- [ ] **Step 2 :** échec. **Step 3 :** implémenter.
- [ ] **Step 4 :** `outils/unity.sh tests EditMode` → tout passe ; `outils/unity.sh tests EditMode MesureDesExpeditionsTests` → `Logs/mesures/expeditions.md` : pour les quatre profils de `MesureDeLEntretienTests` et la présence continue, quinze vies avec et sans expéditions (jours, présence, reliques trouvées).
- [ ] **Step 5 :** reporter le tableau dans `RESULTATS.md` (Finding 13), noter dans `ROADMAP.md` ; commit `feat(simulateur): les expéditions mesurées`. **Les valeurs [P] ne sont réglées qu'avec l'auteur**, tableau en main.

---

## Hors de ce plan

Les noms et textes définitifs des six reliques et la répartition des tribus (provisoires en Task 1, à valider par l'auteur) ; le réglage des [P] (après Task 10) ; plusieurs expéditions à la fois ; les reliques de l'Aven.
