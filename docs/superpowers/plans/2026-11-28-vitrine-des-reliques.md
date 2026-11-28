# Vitrine des reliques et expéditions dans le Gour — plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Les expéditions se débloquent à 12 paliers de profondeur, avec une annonce. La section Reliques du Journal devient une vitrine en grille, avec une icône par relique.

**Architecture:**
- La règle de déblocage vit dans le noyau : `Expeditions.Debloquees` lit une nouvelle constante `[P]`.
- L'annonce passe par `Partie.Signaler`, comme la percée.
- La vitrine remplace la liste de fiches dans `Jeu/UI/Succes.cs`. Les icônes sont des grilles 12×12 dans `Icones.cs`.

**Tech Stack:** Unity 6, C# 9, UI Toolkit, NUnit. Tests en batch via `outils/unity.sh tests EditMode|PlayMode [filtre]`, lancés depuis la racine du dépôt avec `PYTHONIOENCODING=utf-8`.

**Spec:** `docs/superpowers/specs/2026-11-28-vitrine-des-reliques-design.md`

## Global Constraints

- Le travail se fait sur la branche `vitrine`, créée depuis `main`.
- Chaque commit se termine mot pour mot par :
  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01EphqWX4bLyqrF2MQDj5YEu
  ```
- Les règles de jeu vivent dans le noyau (`Noyau/`). La couche `Jeu/` ne fait que refléter.
- Aucun littéral de `Jeu/` ne contient « palier », « assise », « couche » ou « zone ». Les textes du joueur vivent dans `Noyau/Donnees/Textes.cs`.
- Les fins de ligne sont en LF.
- Si une référence de parité (`Tests/Reference/*.json`) bouge, il faut :
  - la régénérer ;
  - ajouter une ligne au journal de `docs/RESULTATS.md`, rangé par date croissante ;
  - dire pourquoi elle a bougé.

## Review Focus

1. **Une save d'avant le changement**, avec une profondeur maximale de 7 à 11 et peut-être une expédition en cours. On attend :
   - les expéditions redeviennent verrouillées ;
   - une expédition déjà en route rentre normalement, sans crash ni perte ;
   - aucun nouveau départ n'est possible.

   Test dans la tâche 1.
2. **Une renaissance après le déblocage :** les expéditions restent débloquées, même avec `PaliersOuverts` revenu bas. Test dans la tâche 1.
3. **L'annonce de déblocage ne sort qu'une fois**, au passage de 11 à 12. Elle ne sort ni au chargement d'une save déjà débloquée, ni à une renaissance. Test dans la tâche 2.
4. **Une vitrine sans aucune relique trouvée et avec la Noue seule** : six niches visibles, compteur « 0 / 6 », aucun nom ni effet visible. Test dans la tâche 3.
5. **Toucher deux niches de suite** : la fiche passe de l'une à l'autre. Toucher la même niche une seconde fois referme la fiche. Test dans la tâche 3.

---

### Task 1: Le seuil de déblocage dans le noyau

**Files:**
- Modify: `Assets/IdlePond/Noyau/Constantes.cs` (section « Expéditions », vers la ligne 775)
- Modify: `Assets/IdlePond/Noyau/Expeditions.cs:17-19`
- Modify: `Assets/IdlePond/Tests/Outils/EtatDeTravail.cs`
- Modify: `Assets/IdlePond/Tests/ExpeditionsTests.cs`, ainsi que les autres tests EditMode qui cassent parce qu'ils supposent le déblocage au palier 7
- Regenerate if moved: `Assets/IdlePond/Tests/Reference/*.json`, journal de `docs/RESULTATS.md`, Finding 13

**Interfaces:**
- Produit :
  - `Constantes.PROFONDEUR_DES_EXPEDITIONS` (`public const int`, valeur 12) : le nombre de paliers ouverts qu'il faut avoir atteint. Commentaire : `[P] graine`, milieu du Gour, spec du 2026-11-28.
  - `Expeditions.Debloquees(EtatJeu)` : vrai si `Math.Max(ProfondeurMaxAtteinte, PaliersOuverts) >= PROFONDEUR_DES_EXPEDITIONS`.
  - `EtatDeTravail.AvecExpeditions(EtatJeu etat) : EtatJeu` : remonte `Permanent.ProfondeurMaxAtteinte` à `Math.Max(actuel, PROFONDEUR_DES_EXPEDITIONS)`, sans rien changer d'autre.

**Pourquoi l'aide de test plutôt que la fixture :** `EtatDeTravail.Creer` sert à 28 fichiers, et `ProfondeurMaxAtteinte` entre dans τ. La remonter dans la fixture ferait bouger des tests sans rapport avec les expéditions.

- [ ] **Step 1: Write the failing tests** dans `ExpeditionsTests.cs`

```csharp
[Test]
public void Les_expeditions_s_ouvrent_a_douze_paliers()
{
    var etat = EtatDeTravail.Creer();
    var a11 = etat with { Cycle = etat.Cycle with { PaliersOuverts = 11 }, Permanent = etat.Permanent with { ProfondeurMaxAtteinte = 11 } };
    var a12 = a11 with { Cycle = a11.Cycle with { PaliersOuverts = 12 } };
    Assert.IsFalse(Expeditions.Debloquees(a11));
    Assert.IsTrue(Expeditions.Debloquees(a12));
    Assert.AreEqual(12, Constantes.PROFONDEUR_DES_EXPEDITIONS);
}

[Test]
public void Une_renaissance_ne_les_referme_pas()
{
    var etat = EtatDeTravail.Creer();
    var apres = etat with { Cycle = etat.Cycle with { PaliersOuverts = 1 }, Permanent = etat.Permanent with { ProfondeurMaxAtteinte = 12 } };
    Assert.IsTrue(Expeditions.Debloquees(apres));
}

[Test]
public void Une_expedition_partie_avant_le_nouveau_seuil_rentre_quand_meme()
{
    // Une save d'avant le 2026-11-28 : profondeur 9, l'épinoche partie au Gour.
    var en = Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()), "epinoche", Gour);
    var ancienne = en with { Permanent = en.Permanent with { ProfondeurMaxAtteinte = 9 } };
    Assert.IsFalse(Expeditions.Debloquees(ancienne));
    var resultat = Reducteur.Tick(ancienne, 7200 * 1000L);
    Assert.IsNull(resultat.Etat.Cycle.Expedition);
    Assert.AreEqual(1, resultat.Retours.Count);
    Assert.AreSame(resultat.Etat, Reducteur.PartirEnExpedition(resultat.Etat, "vairon", Noue));
}
```

Avant d'écrire le troisième test, vérifie dans `Reducteur.cs` la signature réelle de `Tick` et le type de `ResultatDeTick.Retours`, puis adapte l'appel. Le test doit prouver que l'expédition rentre et qu'aucun nouveau départ n'est accepté.

- [ ] **Step 2: Run them, verify they fail**

Run : `PYTHONIOENCODING=utf-8 outils/unity.sh tests EditMode ExpeditionsTests`
Attendu : `Les_expeditions_s_ouvrent_a_douze_paliers` échoue, car `PROFONDEUR_DES_EXPEDITIONS` n'existe pas encore (erreur de compilation).

- [ ] **Step 3: Implement** la constante, la nouvelle condition de `Debloquees` et `EtatDeTravail.AvecExpeditions`. Mets aussi à jour le commentaire `///` de `Debloquees`.

- [ ] **Step 4: Fix the tests that assumed the percée**
  - Lance toute la suite EditMode.
  - Pour chaque test qui casse parce qu'il part ou attend des expéditions depuis `EtatDeTravail.Creer()`, enveloppe l'état dans `EtatDeTravail.AvecExpeditions(...)`. Cela couvre notamment `ExpeditionsTests`, `ReliquesTests`, `EquivalenceDePasTests` et les tests de sauvegarde ou d'économie qui font partir une tribu.
  - Renomme `Avant_la_percee_on_ne_part_pas` en `Avant_douze_paliers_on_ne_part_pas`.
  - Dans `Un_lieu_ferme_est_refuse`, `ProfondeurMaxAtteinte = 99` suffit déjà.
  - Ne change pas une assertion pour la faire passer. Si un échec ne vient pas du seuil, arrête-toi et signale-le.

- [ ] **Step 5: Parity**
  - Lance `SimulateurTests` et les tests de parité. Si `parties.json` ou une autre référence bouge, c'est voulu : le simulateur part en expédition plus tard.
  - Régénère la référence avec la méthode documentée en tête du test de parité.
  - Ajoute au journal de `docs/RESULTATS.md` une ligne datée 2026-11-28 qui dit ce qui a bougé et pourquoi.
  - Relance `MesureDesExpeditionsTests` (Explicit) avec `outils/unity.sh tests EditMode MesureDesExpeditionsTests`. Si le tableau du Finding 13 change, mets-le à jour et ajoute une phrase sur le nouveau seuil.

- [ ] **Step 6: Run the full EditMode suite**

Attendu : 0 échec. Le nombre d'ignorés reste 6.

- [ ] **Step 7: Commit**

```bash
git add -A Assets/IdlePond docs/RESULTATS.md
git commit -m "feat(noyau): les expéditions s'ouvrent à douze paliers, au milieu du Gour"
```
Ajoute le trailer.

---

### Task 2: L'annonce du déblocage et les tests de jeu

**Files:**
- Modify: `Assets/IdlePond/Jeu/Partie.cs` (près de `ANNONCE_D_EXPLOIT`, ligne 175, et dans `Signaler`, ligne 180)
- Modify: `Assets/IdlePond/Jeu/UI/Annonces.cs:76-86` (`TexteDe`)
- Modify: `Assets/IdlePond/Noyau/Donnees/Textes.cs` (près de `RELIQUE_A_RAPPORTER`, ligne 491)
- Modify: `Assets/IdlePond/TestsDeJeu/ExpeditionsJouablesTests.cs:26-44` (`EtatAuGour`) et les autres tests PlayMode ou captures qui supposent le déblocage au palier 7
- Test: `Assets/IdlePond/Tests/EvenementsTests.cs` ou le fichier EditMode qui teste déjà `Partie.AAnnoncer` (cherche `ANNONCE_DE_LIEU` dans `Tests/`)

**Interfaces:**
- Consomme : `Expeditions.Debloquees`, `Constantes.PROFONDEUR_DES_EXPEDITIONS`, `EtatDeTravail.AvecExpeditions` (tâche 1).
- Produit :
  - `Partie.ANNONCE_DES_EXPEDITIONS` (`public const string`, valeur `"expeditions-ouvertes"`) : un identifiant complet, sans charge utile.
  - `Textes.Ecran.EXPEDITIONS_OUVERTES` (`public const string`) : `"Les tribus convaincues peuvent maintenant partir en expédition."`

- [ ] **Step 1: Write the failing tests**
  - `Le_deblocage_des_expeditions_s_annonce_une_fois` :
    - mets une `Partie` sur un état où `Debloquees` est faux et où creuser ouvre le 12ᵉ palier, en t'inspirant du test existant qui vérifie l'annonce `ANNONCE_DE_LIEU` d'une percée ;
    - creuse ;
    - attends que `AAnnoncer` contienne `Partie.ANNONCE_DES_EXPEDITIONS` exactement une fois ;
    - creuse encore et attends qu'il n'y ait toujours qu'une occurrence.
  - `Une_save_deja_debloquee_ne_reannonce_pas` : charger un état déjà débloqué ne met pas `ANNONCE_DES_EXPEDITIONS` dans `AAnnoncer`.
  - Dans le test de `Annonces.TexteDe`, ou à côté de lui : `Annonces.TexteDe(Partie.ANNONCE_DES_EXPEDITIONS) == Textes.Ecran.EXPEDITIONS_OUVERTES`.

- [ ] **Step 2: Run, verify they fail.**

- [ ] **Step 3: Implement**
  - Dans `Signaler`, ajoute `aAnnoncer.Add(ANNONCE_DES_EXPEDITIONS)` quand toutes ces conditions sont vraies :
    - `avant != null` et `apres != null` ;
    - `!Expeditions.Debloquees(avant)` et `Expeditions.Debloquees(apres)`.
  - Comme `Debloquees` est permanent, une renaissance ne peut pas redéclencher l'annonce.
  - Ajoute une branche dans `TexteDe`.

- [ ] **Step 4: Fix PlayMode fixtures**
  - Dans `EtatAuGour`, mets `ProfondeurMaxAtteinte = Constantes.PROFONDEUR_DES_EXPEDITIONS`. Le Gour reste ouvert jusqu'au chabot dans le cycle : le déblocage est permanent, l'ouverture des lieux est par cycle.
  - Lance tout PlayMode et corrige de la même façon les autres fixtures qui cassent à cause du seuil, captures comprises.

- [ ] **Step 5: Run EditMode and PlayMode suites.** Attendu : 0 échec dans les deux.

- [ ] **Step 6: Commit** `feat(jeu): l'ouverture des expéditions s'annonce`, avec le trailer.

---

### Task 3: La vitrine des reliques

**Files:**
- Modify: `Assets/IdlePond/Jeu/UI/Icones.cs` : six grilles 12×12, plus `Icones.DeLaRelique(string reliqueId) : string[]`, qui retombe sur `ETINCELLE` pour un id inconnu.
- Modify: `Assets/IdlePond/Jeu/UI/Succes.cs` : remplace `FicheDeRelique`, `CreerLaRelique` et `RafraichirLesReliques` (lignes 75-86, 108-112, 248-301).
- Modify: `Assets/IdlePond/Jeu/UI/Mare.uss` : retire les règles `.carte-de-relique` qui ne servent plus (vers la ligne 1806) et ajoute les styles de la vitrine.
- Modify: `Assets/IdlePond/Noyau/Donnees/Textes.cs` : textes de la vitrine.
- Modify: `Assets/IdlePond/TestsDeJeu/CapturesDeControleDesReglages.cs:225-238` : la capture des reliques vise la vitrine.
- Test: nouveau fichier `Assets/IdlePond/TestsDeJeu/VitrineDesReliquesTests.cs` (PlayMode), avec la même mise en place que `ExpeditionsJouablesTests`.

**Interfaces:**
- Consomme : `Reliques.Toutes`, `Relique.Tribus/Assise/Source`, `EtatPermanent.ReliquesTrouvees`, `Format.NomDeLaRelique`, `Format.EffetDeRelique`, `Format.NomDeLEspece`, `Format.NomDeLAssise`, `Format.DuLieu`, `Textes.NOM_DES_RELIQUES`.
- Produit :
  - noms d'éléments, sur lesquels les tests s'appuient :
    - `vitrine-compte` : le Label du compteur ;
    - `vitrine-lieu-{assiseId}` : l'intitulé d'un lieu ;
    - `niche-{reliqueId}` : une niche ;
    - `vitrine-fiche` : le conteneur de la fiche ;
  - classes :
    - `niche` sur chaque niche ;
    - `trouvee` sur une niche dont la relique est trouvée, `manquante` sinon ;
    - `choisie` sur la niche dont la fiche est ouverte ;
  - textes, dans `Textes.Ecran` :
    - `VITRINE_COMPTE = "{0} / {1}"` ;
    - `RELIQUE_TRIBUS = "Peut la rapporter : {0}."`, avec les noms d'espèces joints par « , » ;
    - `RELIQUE_LIEU_INCONNU = "Un lieu plus profond la garde."`
  - `RELIQUE_A_RAPPORTER` et `RELIQUE_D_EXPLOIT_CONDITION` sont réutilisés tels quels.

**Comportement attendu :**
- Le titre de section `BIBLIOTHEQUE_RELIQUES` est toujours visible. Le compteur se place à côté de lui : nombre de reliques trouvées sur `Reliques.Toutes.Count`.
- Les reliques sont groupées par lieu, dans l'ordre de `Assises.Toutes`. Chaque groupe a un intitulé (`Format.NomDeLAssiseCapitale`) et une rangée de niches. Toutes les niches sont visibles dès le départ.
- Une niche est un carré qui contient `new Icone(Icones.DeLaRelique(id))`. Comme l'icône se dessine dans la couleur du texte :
  - classe `trouvee` : couleur du Souffle ou de l'or du thème ;
  - classe `manquante` : couleur `SILHOUETTE` du fichier, l'ombre de l'eau, sur un fond de niche un peu plus clair pour que la forme se lise.
- Toucher une niche (`Clickable`) l'ouvre. Toucher la niche déjà choisie referme la fiche. La niche choisie est retenue dans un champ et survit aux rafraîchissements, comme `ouvert` pour les succès.
- La fiche contient :
  - pour une relique trouvée : nom, texte (`NOM_DES_RELIQUES`), effet ;
  - pour une relique manquante dont le lieu a été atteint, c'est-à-dire `IndexPremierPalier < max(ProfondeurMaxAtteinte, PaliersOuverts)` :
    - le nom `E.INCONNU` ;
    - pour une relique d'exploit : `RELIQUE_D_EXPLOIT_CONDITION` ;
    - sinon : `RELIQUE_A_RAPPORTER`, puis `RELIQUE_TRIBUS` ;
  - pour une relique manquante dont le lieu n'a pas été atteint : `E.INCONNU` et `RELIQUE_LIEU_INCONNU` seulement ;
  - pour une relique d'exploit trouvée : sa condition, comme aujourd'hui.
- Reconstruis l'affichage seulement quand la signature (trouvées, profondeur, niche choisie) change, comme les tribus le font avec `signatureDesTribus`.

**Icônes :** six silhouettes 12×12 qu'on distingue au premier coup d'œil :
- `relique-noue-1` : une écaille ;
- `relique-noue-2` : un galet troué ;
- `relique-noue-exploit` : une couronne de joncs ;
- `relique-gour-1` : un coquillage spiralé ;
- `relique-gour-2` : une dent ;
- `relique-gour-exploit` : une perle dans une valve.

Les dessins sont provisoires. Ajoute un test EditMode dans le fichier de test d'icônes existant s'il y en a un, sinon dans `VitrineDesReliquesTests`. Il vérifie que chaque relique de `Reliques.Toutes` a une grille de 12 lignes de 12 caractères, différente de `ETINCELLE` et des cinq autres.

- [ ] **Step 1: Write the failing PlayMode tests** dans `VitrineDesReliquesTests.cs`
  - `Sans_relique_six_niches_sombres_et_zero_sur_six` :
    - état : la Noue seule, `ReliquesTrouvees` vide ;
    - ouvre le Journal ;
    - attends 6 éléments `.niche`, tous `manquante`, le texte `"0 / 6"` dans `vitrine-compte`, et `vitrine-fiche` caché.
  - `Une_relique_trouvee_brille_et_compte` :
    - `ReliquesTrouvees = { "relique-noue-1" }` ;
    - attends `niche-relique-noue-1` en `trouvee` et le compte `"1 / 6"`.
  - `Toucher_une_niche_ouvre_sa_fiche_toucher_encore_la_ferme` :
    - touche `niche-relique-noue-2` (avec `Doigt.Toucher`) : la fiche est visible et contient `Format.NomDeLEspece("loche")` ;
    - touche `niche-relique-noue-1` : la fiche montre l'autre relique, et seule `niche-relique-noue-1` porte `choisie` ;
    - touche encore `niche-relique-noue-1` : la fiche est cachée.
  - `Un_lieu_non_atteint_garde_son_secret` :
    - la Noue seule ;
    - touche `niche-relique-gour-1` : la fiche contient `RELIQUE_LIEU_INCONNU` et ne contient aucun nom d'espèce.

- [ ] **Step 2: Run** `PYTHONIOENCODING=utf-8 outils/unity.sh tests PlayMode VitrineDesReliquesTests`. Attendu : échec, les éléments `niche-*` sont introuvables.

- [ ] **Step 3: Implement** les icônes, la vitrine, les textes et les styles décrits ci-dessus.

- [ ] **Step 4: Run** les tests de la vitrine, puis les suites EditMode et PlayMode complètes. Attendu : 0 échec.

- [ ] **Step 5: Capture**
  - Dans `CapturesDeControleDesReglages`, vise `niche-relique-noue-2` au lieu de `fiche-relique-gour-exploit`, touche-la pour ouvrir sa fiche, puis capture.
  - Lance `PYTHONIOENCODING=utf-8 outils/unity.sh captures`.
  - Regarde `ui-telephone-reliques.png` : les niches doivent se lire, les silhouettes se distinguer et la fiche ne doit pas déborder.

- [ ] **Step 6: Commit** `feat(jeu): la vitrine des reliques`, avec le trailer. Inclus la capture régénérée si elle est versionnée.
