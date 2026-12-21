# IdlePond — la roadmap de Claude

**Tenue au** : 2026-12-21 (état ci-dessous) ; plan du 2026-12-18. Déclinaison de [`ROADMAP.md`](ROADMAP.md), qui seule fixe l'ordre, les
jalons J1 à J5 et les principes. En cas d'écart, `ROADMAP.md` fait foi. Roadmap jumelle :
[`ROADMAP-CODEX.md`](ROADMAP-CODEX.md), qui fixe aussi les règles du partage (§1) : un ticket,
un propriétaire ; branches `claude/…` ; fichiers partagés en petits commits ; Unity absent du cloud.

**Le domaine de Claude** : la preuve (recette, parties de recette, rapport, tri des tickets), le
**refuge vécu** et les tickets d'interface de J3, l'**intégration des sprites** à partir des
planches retenues (`outils/da/`, catalogue d'art, stades des tribus), l'outillage et les tests.
Claude ne conçoit pas de nouvelle direction : il intègre ce qui est retenu et signale ce qui manque.

---

## 0. État au 21 décembre

- **Refonte de l'interface (phases 0 à 5) : faite.** HUD, composants et six états, panneaux Héros,
  Mare, L'œuf et Carnet, accueil et pause, retour d'absence, prix qui s'envole à l'achat
  (PR #230 à #241). Avancement et captures : `docs/da/travail/2026-12-18-audit-ui/README.md`.
- **PR #221 (Codex, territoires et bloc caméra) et #239 fusionnées** après correctifs (filtres au
  deuxième lieu, test Explorer, `Time` hors de l'interface).
- **#135** : fenêtres de PC 1366 à 2560 capturées ; le bloc caméra lit enfin sa largeur (#243).
- **Recette prête** : `RECETTE-WEBGL.md` §3.18 couvre la refonte (lignes 107 à 113, 113 en tout) ;
  `rapport.py` lit toute la grille, ses tests tournent en CI (#242). Parties de recette régénérées
  le 21 : identiques, donc au format courant.
- **Mesures** : la mesure de la Noue suit les prix du pilote #162 (#245).
- **Bloqué** : la recette sur appareils (étape 6 de l'auteur), avant toute publication ; les
  planches de Codex (§4) ; le runner Unity (#130, à activer par l'auteur).

## 1. Maintenant — J1 : fermer la boucle de preuve

| Ordre | Ticket | Travail | Sortie |
|---|---|---|---|
| 1 | #53, #48 | Préparer la recette du build de `main` à jour : vérifier que chaque ligne 1 à 92 de `RECETTE-WEBGL.md` a sa partie de recette, régénérer celles qui manquent (`outils/recette/parties/`), grille prête à remplir. | grille et parties prêtes — **fait** (#223, 18 déc.) |
| 2 | #130 | Aider l'installation du runner Unity : `outils/verifier_poste_unity.sh`, workflow, rapport par niveaux. | suites Unity à chaque push |
| 3 | #53 | Dès que l'auteur a joué : rapport de recette daté (`outils/recette/rapport.py`), PASS / FAIL / non testé ligne à ligne. | rapport dans `docs/recette/` |
| 4 | les 35 « en attente de recette » | Trier d'après le rapport : fermer ce qui passe, ouvrir un correctif court pour ce qui échoue, et le faire (sauf Explorer / monde continu → Codex). | ≥ 15 tickets fermés |
| 5 | #131 | Corriger ce que Unity remonte sur les stades des tribus (PR #219) : compilation, `GabaritsTests`, `TribusTests`, `.meta` et `Catalogue.asset` écrits sans l'éditeur. | stades verts dans Unity — **fait** le 18 déc. : compilation, `GabaritsTests`, `TribusTests`, `StadesDesTribusTests` verts, rien réécrit par l'éditeur (#224) |

Le 18 déc., la première passe Unity après #218 (navigation libre, écrite sans éditeur) a
remonté 6 échecs PlayMode, corrigés par #225 : **EditMode 1244/1244, PlayMode 124/124**. Tant
que #130 n'est pas installé, Claude lance les deux suites en local avant chaque fusion.

## 2. En parallèle — J2 : la vraie partie

| Ticket | Travail |
|---|---|
| #110 | Lire chaque relevé hebdomadaire (`outils/lire_releve.py`) et tenir le tableau « simulé contre observé » dans `RESULTATS.md`. |
| #21, #115, #104 | Répondre, relevé après relevé, aux questions de J2 : première descente, première renaissance, reconquête, message de l'œuf, rythme des découvertes. |
| — | Maintenir les sauvegardes de test avancées (refuge, Saumure, 7 et 8 dons, générique) au format courant. |

## 3. Ensuite — J3 : le refuge vécu

Dès que J1 a trié les régressions.

| Ordre | Ticket | Travail |
|---|---|---|
| 1 | #30, #73, #74, #77, #133, #44, #140 | Corrections de la recette DA de la Noue élargie et du refuge. |
| 2 | #31 | Ligne et fiche d'espèce. |
| 3 | #56 | Achats, attente et blocages. |
| 4 | #124 | Reprise du contexte. |
| 5 | #66, #135 | Accueil et réglages ; disposition PC. |
| 6 | #73 | Refuge vécu dans la vraie partie : fondé, deux renaissances, reprise de sauvegarde, aucun achat répété. |
| 7 | #75, puis #76, #78 | Après le refuge vécu : l'abri des départs, puis la halte de la Saumure et l'alcôve des Carapaces. |

(#55, #29, #34, #41 sont à Codex, avec la ligne Explorer.)

## 4. En continu — l'art retenu, intégré

Chaque ligne attend une planche retenue de Codex (`ROADMAP-CODEX.md` §2.2).

| Ticket | Quand la planche est retenue |
|---|---|
| #131 | Stades II à IV de la Faille, de la Saumure, des Archers et des Hachettes : sprites dans `especes.py`, catalogue, palette, tests, recette. `StadesDesTribus.TRIBUS_DESSINEES` s'allonge d'autant. |
| #131 | Représentants aux stades II à IV, si l'auteur le retient. |
| #134 | Éveils du héros (runes I, voile II). |
| #100 | Stades III et IV branchés sur les aménagements, à la place des seuils de niveau provisoires (10, 25, 50), une fois le document de Codex validé. |

Et sans planche : les **validations à l'œil** demandées par l'auteur (#131, #133, #74), préparées
en planches de contrôle (`especes.py --voir`, captures), jamais présentées comme une recette.

## 5. Outillage et dette

- Tenir les tests purs verts sur `main` ; y ajouter chaque nouveau fichier pur
  (`outils/dotnet/IdlePond.Pur.csproj`).
- Ne pas « réparer » le test `PARQUÉ` de `plancher-de-cadence.test.ts` (`ROADMAP.md` §7).

## 6. Après J2

- **Spécialisations** : interface de la fiche du peuple (branches, prochain palier, achat groupé
  qui traverse des paliers), sprites des branches et pilote des Cultivateurs, sur la note chiffrée
  de Codex.
- **Héros › Apparence** : écran et sprites, une fois les formes retenues et l'écran spécifié.
- **J5** : intégration du Gour enrichi, territoire par territoire.

**Gelé** comme pour Codex (`ROADMAP.md` §7) : pas de nouveau système avant que J1 et J2 l'autorisent.
