# Étape 1 : nettoyer les bonus et les textes — plan d'implémentation

> À exécuter tâche par tâche. Une case cochée = fait et vérifié. Un commit par tâche.

**But** : chaque bonus a un seul rôle, chaque texte dit vrai. Le jeu reste jouable et finissable à chaque commit.

**Design** : `docs/superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md`, §8 et §11.
**Mesures** : `docs/etudes/2026-12-27-simulation-de-la-boucle-des-reliques.md`, troisième simulation.

## État au 2026-12-27

Codé. Suite pure verte (641 réussis, 0 échec), mesure à 6,8 h en 8 vies. **Reste** : les suites Unity, les captures et la
relecture des textes à l'écran par l'auteur.

Écarts avec le plan :
- Tâche 0 : les références régénérées ne sont pas identiques à l'octet (.NET et Mono n'écrivent pas les nombres
  pareil), mais les valeurs le sont, à 2e-16 près.
- Tâches 1 à 4 dans un seul commit, pour que chaque commit reste vert.
- « La réputation » dit « 5 % de moins » sans « encore » : elle peut s'apprendre avant l'autre branche.
- Le centième niveau annonce son +3 % avant d'être atteint, dans le détail du succès.
- Une dizaine d'autres textes de succès étaient faux ou flous (« Ce creux ne prend plus personne », « 25 dans la Noue »
  qui comptait tous les lieux) : réécrits aussi.
- Vérifié hors d'Unity, sur une copie : tout le code d'interface et les tests PlayMode compilent contre les assemblages
  d'Unity 2021, sans erreur nouvelle ; les tests de logique d'affichage touchés passent.

## Ce que le joueur verra

- Il ne reste que des améliorations de lieu qui **produisent plus**. Les 19 réductions de prix disparaissent (quinze
  dans les lieux, quatre techniques), avec le panneau « techniques » du héros.
- Les succès marquent un moment, sans remise de 2 % cachée derrière.
- Les Connaissances disent leur vrai gain. Plus de texte sur la capacité de mana, supprimée depuis le 22 décembre.
- Un seul verbe dans l'interface : **accueillir**.
- Rythme presque inchangé : le fond de la Fosse passe de 6,2 à 6,8 h au simulateur. **Cette étape ne règle pas la
  vitesse du jeu** ; c'est l'étape 2.

## Hors de cette étape

- **Le bonus de profondeur.** Sa suppression est décidée, mais seul, son retrait bloque le jeu au creux 22. Il part à
  l'étape 2, avec les reliques qui le remplacent (voir en fin de document).
- Les règles propres à chaque lieu, la fouille, les fragments, le corail.
- Le démarrage : le premier creux s'ouvre déjà en 2,7 min en touchant l'eau.

## Contraintes

- `Assets/IdlePond/Noyau` : aucun `UnityEngine`, aucun champ statique modifiable, calcul en un pas (1e-9).
- `VERSION_SAVE` ne bouge pas : un rang de bonus inconnu est déjà ignoré à la lecture, et ces rangs se perdaient de
  toute façon à la renaissance.
- Les références de parité ne se régénèrent qu'à la tâche 4, une fois, avec leur raison dans `docs/RESULTATS.md`.
- Aucun test désactivé pour passer au vert. Un test qui protège une règle retirée est réécrit sur la règle qui reste.
- Vérification courante (environ une minute) : `dotnet test outils/dotnet/IdlePond.Pur.csproj`.
- Unity n'est pas disponible dans le conteneur : les tests marqués **[Unity]** se lancent sur un poste, avec
  `outils/unity.sh`.

## Points à relire en priorité

1. Une sauvegarde qui possède des rangs retirés se charge, et garde ses autres rangs.
2. « Le chemin connu » rachète les bonus déjà achetés : un identifiant retiré ne doit ni bloquer ni dépenser.
3. Le jeu reste finissable après chaque commit.
4. Aucun écran vide : panneau du héros, liste d'un lieu dont trois bonus sur quatre ont disparu.

---

## Tâche 0 — Un générateur de références sans Unity

À faire **avant** tout changement de règle, pour pouvoir le comparer aux fichiers actuels.

- [x] `Tests/Outils/GenerateurDeReferences.cs` ne demande l'éditeur que pour son menu, le rafraîchissement et un message.
  Mettre ces lignes et les deux `using` sous `#if UNITY_EDITOR`, retirer le fichier de la liste `Remove` de
  `outils/dotnet/IdlePond.Pur.csproj`, et l'appeler depuis un test `[Explicit]`.
- [x] Le lancer : les **valeurs** doivent être identiques. Sinon, comprendre l'écart d'abord. Commit.

## Tâche 1 — Retirer les réductions de prix

**Fichiers** : `Noyau/Donnees/RegistreDesBonus.cs`, `Noyau/Donnees/Textes.cs`, `Jeu/UI/AmeliorationsDeLaMare.cs`,
`Jeu/UI/RacineDeLInterface.cs`, `Jeu/UI/Reductions.cs`, et leurs tests.

- [x] Écrire d'abord le test, dans `Tests/CanonTests.cs`. Il doit échouer :

```csharp
[Test, Description("§8 du 2026-12-27 : une amélioration de lieu produit, elle ne baisse jamais un prix")]
public void Une_amelioration_de_lieu_ne_fait_que_produire()
{
    foreach (var bonus in RegistreDesBonus.Tous)
    {
        Assert.That(bonus.Genre, Is.EqualTo(GenreDeBonus.Production), bonus.Id);
        Assert.That(bonus.Assise, Is.Not.Null, $"{bonus.Id} : plus de technique au mana");
    }
}
```

- [x] Retirer du registre les 19 lignes `GenreDeBonus.ReductionDeCout`, et leurs 19 textes :

| Lieu | Identifiants retirés | Il reste |
|---|---|---|
| Gour | `gour-roche-tendre`, `gour-abris`, `gour-vasques` | `gour-courant` |
| Aven | `aven-veines`, `aven-recif`, `aven-fossiles` | `aven-eclat` |
| Fosse | `fosse-glace-friable`, `fosse-cites`, `fosse-silence` | `fosse-gel` |
| Faille | `faille-basalte`, `faille-forges`, `faille-coulees` | `faille-braise` |
| Saumure | `saumure-sel-tendre`, `saumure-ruines`, `saumure-memoire` | `saumure-sel` |
| Partout | `technique-pelle`, `-geste`, `-approche`, `-croissance` | — |

- [x] Garder le genre `ReductionDeCout` et `FacteurDeBonus` pour l'étape 2. S'ils ne servent toujours pas à la fin de
  l'étape 2, les retirer.
- [x] Retirer la classe `TechniquesDuHeros`, son champ et sa création (`RacineDeLInterface.cs:79` et `:328`), l'élément
  `techniques` de l'interface et les textes `TECHNIQUES*`. Chercher les restes : `grep -rn "Techniques()"`.
- [x] `Reductions.PourCreuser` et `PourAmeliorer` rendent désormais toujours vide : les retirer avec leurs appels.
  **Garder `Reductions.De`**, qui affiche le gain réel des améliorations de production.
- [x] Ajouter dans `Tests/PersistanceTests.cs` une vieille sauvegarde : `noue-vase` 3, `gour-roche-tendre` 1 et
  `technique-pelle` 2 donnent, une fois relus, `noue-vase` 3 et rien d'autre, sans erreur. Même contrôle avec ces
  identifiants dans `BonusAchetes` et le nœud « Le chemin connu » appris.
- [x] Réécrire les tests qui citent un bonus retiré. La liste vient d'un essai complet sur une copie du dépôt :

| Test | Ce qu'il devient |
|---|---|
| `BonusTests` : `Acheter_un_rang_retire…`, `Un_bonus_d_un_lieu_pas_encore_atteint…`, `La_sauvegarde_garde_les_rangs` | même règle, vérifiée avec `gour-courant` et `noue-vase` |
| `BonusTests` : `Un_bonus_de_cout_de_lieu…`, `Une_technique_de_cout_vaut_partout`, `L_approche_s_ouvre…` | supprimés avec la règle ; le nouveau test canon prend le relais |
| `PersistanceTests` : `Les_bonus_de_lieu_et_les_techniques…` | bonus de lieu seuls |
| `LieuxProfondsTests` : `Chaque_lieu_profond_a_ses_tribus_et_ses_textes` | un bonus par lieu profond, au lieu de quatre |
| `AvenTests` : `Chaque_succes_bonus_et_relique…` | même contrôle, sur le bonus restant |
| **[Unity]** `ReductionsTests`, `EffetsCourtsTests`, `RevelationTests`, `TiroirsTests`, `AmeliorationsEnUneListeTests` | cas des bonus retirés ôtés, les autres gardés |

- [x] `MesureDesTechniquesTests` mesure un système disparu : le supprimer. Ses résultats restent dans `docs/RESULTATS.md`.
- [x] Suite pure, commit.

## Tâche 2 — Des succès sans effet chiffré

**Fichiers** : `Noyau/Donnees/Succes/{Actes,Seuils,Franchissements}.cs`, `Noyau/Constantes.cs`,
`Noyau/Donnees/Textes.cs`, `Jeu/Bibliotheque.cs`, `Jeu/UI/Succes.cs`.

- [x] Test d'abord, dans `CanonTests` : aucun succès n'a un effet de genre `ReductionCout` ou `Plafond`. Les verbes
  restent permis.
- [x] Remplacer chaque `EffetDeSucces.ReductionCout(…)` par `null` (déjà admis : `acte-premiere-conviction` n'a pas
  d'effet). Retirer `PART_REMISE_D_UN_SUCCES`. Un succès sans effet ne doit laisser ni ligne vide ni « — » à l'écran.
- [x] Sans les remises, le début ralentit un peu : `PlancherDeCadenceTests` signale un trou de 5 min avant « La main est
  faite ». **Ne pas relâcher la limite** : ajouter un succès juste avant `acte-dixieme-niveau`. Essayé sur une copie, il
  suffit à refermer le trou :

```csharp
new Succes(
    "acte-septieme-niveau", FamilleDeSucces.Acte, VisibiliteDeSucces.Ferme, ASSISE,
    new DeclencheurDeSucces(QuoiDeclencheur.NiveauDEspece, 7, "vairon"),
    null),
```

  Texte proposé : « Ils se serrent » / « Améliorer les vairons de sept niveaux » / « Il reste encore de l’eau autour. »
- [x] Suite pure : ne restent rouges que les tests de parité (tâche 4). Commit.

## Tâche 3 — Des textes qui disent vrai

**Fichiers** : `Noyau/Donnees/Textes.cs`, `Tests/TextesVraisTests.cs` (nouveau).

Règles : l'effet d'abord, le vrai gain **de ce rang**, un seul verbe, « cette vie » ou « pour toujours ».

- [x] Test d'abord : le pourcentage écrit doit être celui du registre. C'est ce qui empêchera l'erreur de revenir.

```csharp
[Test, Description("un nœud qui baisse un prix écrit sa vraie baisse, pas le total de la branche")]
public void Un_noeud_de_cout_dit_sa_vraie_baisse()
{
    foreach (var n in NoeudsTechnique.Tous)
    {
        if (n.Branche == BrancheTechnique.Construction) continue; // muette, jamais montrée
        if (n.Effet.Nature != NatureDEffet.Chiffre || !(n.Effet.Facteur < 1)) continue;
        var baisse = Math.Round((1 - n.Effet.Facteur) * 100, 1)
            .ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        Assert.That(Textes.DuNoeud(n.Id).Effet, Does.Contain(baisse + " %"), n.Id);
    }
}
```

- [x] Connaissances :

| Nœud | Nouveau texte |
|---|---|
| L'étaiement | Creuser coûte 10 % de moins. Pour toujours. |
| Le drainage | Creuser coûte encore 11,1 % de moins. Pour toujours. |
| Le percement guidé | Creuser coûte encore 12,5 % de moins. Pour toujours. |
| La répétition | Améliorer une tribu coûte 8 % de moins. Pour toujours. |
| Le geste appris | Améliorer une tribu coûte encore 7,6 % de moins. Pour toujours. |
| La réputation | Améliorer une tribu coûte encore 5 % de moins. Pour toujours. |
| L'approche | Accueillir une tribu coûte 15 % de moins. Pour toujours. |
| La mémoire des gestes | Accueillir une tribu coûte encore 17,6 % de moins. Pour toujours. |
| La renommée grandit | Accueillir une tribu coûte encore 28,6 % de moins. Pour toujours. |
| L'élan | Une tribu accueillie arrive au niveau 5. Pour toujours. |
| La relève / La veille | Ton absence compte deux fois / encore deux fois plus longtemps. Pour toujours. |
| Rentrer à l'heure, Ce qui reste, Coquille épaisse | Toute la mare produit ×1,4. Pour toujours. *(provisoire : étape 2)* |

- [x] Améliorations de Souffle :

| Amélioration | Nouveau texte |
|---|---|
| Améliorer l'eau | Chaque rang ajoute 5 % à la production de base de toutes les tribus. Pour toujours. |
| Ciblée | Cette tribu produit ×1,5 à chaque rang. Pour toujours. |
| Prendre plus fort | Toucher l'eau rapporte plus à chaque rang. Pour toujours. |
| Apprendre à porter | Parle de la capacité de mana, supprimée. Déjà cachée à l'écran : retirer toute mention restante. |

- [x] Les 21 succès « Cent … » disent « Ils/Elles ne repartiront plus. Jamais. » C'est faux : ils partent à la
  renaissance. Un seul gabarit : « Toute la mare produit 3 % de plus, pour toujours. »
- [x] Un seul verbe dans l'interface. Huit textes d'écran avec *rallier* ou *reconvaincre* passent à **accueillir** :
  `RETOUR_RALLIES`, `RALLIER_POUR_PERCER`, `TRIBU_RALLIEE`, `TRIBU_CONNUE_PAS_RALLIEE`, `TRIBU_APERCUE_PAS_RALLIEE`,
  `EFFET_DE_FOND_DE_L_EAU`, `OBJECTIF_RALLIER` et la phrase de renaissance « seront à reconvaincre ». Le récit et les
  descriptions de tribus gardent leurs mots, les noms dans le code aussi. Ajouter à `TextesVraisTests` un contrôle limité
  à `Textes.Ecran`.
- [x] Mettre à jour les tests **[Unity]** qui citent ces phrases mot pour mot (`grep -rn` sur chaque ancien texte).
  Suite pure, commit.

## Tâche 4 — Régénérer les références de parité

- [x] Vérifier que **seuls** ces tests sont rouges : `Le_joueur_scripte…`, `Quinze_cycles_simules…`,
  `La_sequence_de_dt…`, `Trois_renaissances…`, `Les_absences_creditees…`, `Le_registre_des_succes…`. Un autre rouge est un
  défaut à corriger, pas une référence à régénérer.
- [x] Régénérer `donnees.json`, `parties.json`, `hors-ligne.json` avec le générateur de la tâche 0. Relire le diff : seuls
  les prix, le mana qui en découle et le registre des succès doivent bouger.
- [x] Écrire le Finding 29 dans `docs/RESULTATS.md`. Suite pure entièrement verte. Commit.

## Tâche 5 — Mesurer et mettre les documents d'accord

- [x] `outils/simulation-segments/lancer.sh jeu-actuel fouille=0 memoire=1.4 expeditions=1` : fond de la Fosse attendu
  vers **6,8 h** en 8 vies. Plus de 10 % d'écart : chercher pourquoi avant de continuer.
- [x] `docs/CODEX.md`, `docs/GDD.md`, `docs/ROADMAP.md`, noyau : noter, avec la date, les règles que **cette étape**
  remplace (techniques au mana, remises des succès, réductions de prix des lieux).
- [ ] **[Unity]** suites EditMode et PlayMode, puis captures du panneau du héros, d'un lieu profond et des Connaissances.
- [x] Commit, push.

**Fini quand** : suite pure verte, suites Unity vertes, mesure dans la cible, et l'auteur a relu les textes à l'écran.

---

## Première tâche de l'étape 2 : supprimer le bonus de profondeur

> **Remplacé** par le plan de l'étape 2 (`docs/superpowers/plans/2026-12-27-etape-2-boucle-des-reliques.md`) : la mesure a montré que le bonus ne peut
> pas disparaître partout avec six cavités seulement.

À faire **dans la même livraison** que les reliques qui multiplient la production, jamais avant.

- `Densite.Multiplicateur` rend 1 ; `HERITAGE_PAR_PALIER` et `MARGE_D_HERITAGE` disparaissent. Les densités restent
  enregistrées : le succès « La Noue est chargée » et les automatismes de retour les lisent.
- Trois nœuds perdent leur effet et en reçoivent un nouveau, une règle et non un pourcentage. Propositions : *Rentrer à
  l'heure* (une fouille continue pendant l'absence), *Ce qui reste* (un rang de travaux est gardé dans une cavité
  choisie), *Coquille épaisse* (la vie commence avec de quoi accueillir la première tribu de chaque lieu connu).
- Les points des joueurs dans la branche Renaissance ne bougent pas.

**Fini quand** : la boucle complète sort de la Fosse entre 13 et 16 h au simulateur, sans longue suite de vies vides, et
aucun choix de garder ou de briser ne mène à une impasse.
