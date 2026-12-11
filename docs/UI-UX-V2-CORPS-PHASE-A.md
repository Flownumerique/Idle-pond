# #63 — Phase A : ce que le corps peut déjà raconter

**Terminologie validée le 2026-12-08** : Héros · Tribus · Explorer · Carnet · L'œuf ; Menu en jeu ; Succès dans le Carnet. Réglages inchangé. Voir [Codex §5](CODEX.md#5-le-lexique-intégral) et [guide §15](UI-UX-V2.md). Les anciens noms et wireframes datés décrivent l'état antérieur, non la cible. Identifiants, récit, verbes d'achat et règles de révélation inchangés.

Cartographie des effets **existants** du noyau, pour décider lesquels le corps de l'alevin peut
montrer sans rien ajouter à l'économie. Relevée dans le code de `main` le 8 décembre 2026 ; chaque
ligne renvoie à sa source de vérité. Les colonnes « Traduction possible » sont des **propositions
à valider** par l'auteur, pas des décisions. Voir [revue Alevin](UI-UX-V2-ALEVIN.md) §6,
[revue Renaissance](UI-UX-V2-RENAISSANCE.md) §5 et [arbitrages](UI-UX-V2-ARBITRAGES.md).

Règle commune : une traduction visuelle **montre** un achat qui existe déjà. Elle n'ajoute ni
bonus, ni rang, ni prix, ni compteur ; la sélection d'une partie du corps n'achète rien et ne
mène, au plus, qu'à l'achat existant.

## 1. Ce que le corps montre déjà (à préserver)

| Axe | Source | Ce qui se voit | Persistance |
|---|---|---|---|
| Croissance | `Cycle.NiveauDuHeros` → `Gabarits.StadeDuNiveau` (seuils 4, 16, 256) | Quatre tailles du corps | La vie ; retour au niveau 1 à la renaissance |
| Éveil | `Permanent.NombreDeRenaissances` → `Gabarits.SEUILS_D_EVEIL` (1, 3, 6, 10) | Runes, voile, étincelles, aura | Permanent |
| Marques | `Permanent.Couches` (complétées par `Renaissance.CouchesApres`) | Branchies (Noue), membranes des nageoires (Gour) ; les autres lieux à dessiner | Permanent |

Ces trois axes restent indépendants : aucune proposition ci-dessous ne les modifie.

## 2. Les effets achetables aujourd'hui

| Effet | Source de vérité | Terme de formule | Rang réel | Portée | Persistance | Traduction possible (à valider) | Compatibilité |
|---|---|---|---|---|---|---|---|
| Grandir | `Reducteur` (croissance), `Economie.MultiplicateurDuHeros` | `MultiplicateurHeros`, `Niveau` (toucher) | Niveau du héros, sans plafond | Globale : toute la production et le toucher | La vie | **Déjà montrée** par la taille. Piste : détails dans la longue plage 16–255 (écailles, ligne d'or), sans changer de gabarit ni de seuil. | Se superpose aux marques et à l'éveil |
| Prendre plus fort (amélioration du toucher) | `Economie.MultiplicateurDuToucher`, `Economie.SejourDuToucher`, `RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER` = 10 | multiplicateur du toucher ; séjour par toucher | 0 à 10 | Le toucher seul | Permanent (Souffle) | La bouche ou les barbillons, ou l'onde du toucher qui s'élargit par paliers de rang — **l'interaction plutôt qu'un organe** : retour au toucher, pas de calque permanent obligatoire. | Calque séparé ; ne touche ni stade ni marques |
| Apprendre à porter (amélioration de séjour) | `Economie` (acquis de séjour), `RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR` = 10 | `AcquisDeSejour` (vitesse) | 0 à 10 | La contenance fixée à la renaissance | Permanent (Souffle) | Le ventre ou la vessie natatoire qui s'arrondit (ce qu'on porte) ; reste discret, l'acquis réel ne se fixe qu'à la renaissance. | Risque de confusion avec la taille : à différencier par la couleur, pas la silhouette |
| Améliorer l'eau (amélioration globale) | `Economie` (`AmeliorationGlobale`) | `AmeliorationGlobale` (base des espèces) | Sans plafond | Toutes les tribus, pas le héros | Permanent (Souffle) | **Pas le corps** : c'est la production des tribus. Plutôt l'eau ou le halo de la mare. | — |
| Amélioration ciblée d'une tribu | `Economie` (`MultiplicateurAmelioration`) | `MultiplicateurAmelioration` | Sans plafond | Une espèce | Permanent (Souffle) | **Pas le corps** : la tribu (son représentant). | — |
| Garde des reliques | `RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES` = 4 | capacité de garde | 0 à 4 | Les reliques gardées à la renaissance | Permanent (Souffle) | Les reliques gardées portées en pendeloques, ou une poche dorsale : un emplacement visible par rang ; seulement les reliques réellement tenues. | Ornement séparé du corps |
| Bonus de lieu (production) | `RegistreDesBonus` : `noue-herbier`, `gour-courant`, `aven-eclat`… | `MultiplicateurDeLieu` | 0 à 5 | Les espèces du lieu | La vie (`Cycle.Bonus`) | **Le lieu, pas le corps** : élargissement ou décor du lieu (#30). | — |
| Bonus de lieu (coûts) | `RegistreDesBonus` : vase, racines, eau calme… | `CoutCreuser`, `CoutDeblocage`, `CoutNiveau` | 0 à 3 ou 5 | Le lieu | La vie | Le lieu (#30). | — |
| Techniques au mana | `RegistreDesBonus` (`technique-*`) | coûts, `CapHorsLigne` | 0 à 4, 5 ou 10 | Globale | La vie | **Rien sur le corps** : ce sont des savoir-faire, pas des organes. | — |
| Arbre (connaissances) | `NoeudsTechnique` : six branches, nœuds chiffres et verbes | coûts, confort, capacités (`LectureDebits`, `LectureEau`…) | Nœuds débloqués par compteurs | Globale | Permanent | Pas d'organe. Éventuellement les yeux pour « Lire l'eau » (`LectureEau`) — proposition fragile, à n'adopter que si l'auteur y tient. | — |
| Contenance de départ (« Coquille épaisse ») | nœud `renaissance-coquille`, `Economie.Contenance` | `ContenanceDeDepart` | Un nœud | Globale | Permanent | Écailles plus épaisses : proche de la minéralisation (marque du Gel) — **à éviter** pour ne pas brouiller les marques. | Conflit avec la marque de la Fosse |

## 3. Associations proposées (phase A)

Priorités de la revue Renaissance : d'abord le toucher et le séjour.

1. **Prendre plus fort → l'interaction.** L'onde du toucher et l'éclat de récolte s'élargissent
   aux rangs 1, 4, 7 et 10 ; la fiche montre l'avant/après. Aucun calque permanent sur le corps.
2. **Apprendre à porter → le ventre.** Une teinte du ventre, plus chaude à chaque tiers du rang
   maximal ; la fiche dit que l'acquis ne se fixe qu'à la renaissance.
3. **Garde des reliques → les pendeloques.** Un emplacement par rang (quatre au plus), occupé
   seulement par une relique réellement tenue ; vide sinon. Jamais une relique inventée.
4. **Grandir → la croissance déjà dessinée.** Étude de détails intermédiaires entre 16 et 255.

Dans la fiche (portrait + liste accessible), chaque partie mène à l'achat existant (amélioration du
toucher, de séjour, des reliques ; Grandir), sans second bouton d'achat ni prix recopié.

Écartés de la phase A : l'eau, les tribus et les lieux ne passent pas par le corps ; les
techniques et l'arbre non plus. La Saumure n'ajoute aucune marque.

## 4. Décision de l'auteur (2026-12-09)

Les quatre associations sont validées comme **base de travail de la phase A** : (1) Prendre plus
fort — l'onde et l'éclat au toucher, seuils visuels 1, 4, 7, 10 ; (2) Apprendre à porter — une
teinte discrète du ventre, sans confusion avec la croissance ni les marques ; (3) la garde des
reliques — éventuellement les reliques réellement tenues, sans surcharge ; (4) Grandir — une
apparence enrichie entre les quatre tailles, notamment des niveaux 16 à 255. Ces seuils servent
aux prototypes : **ce ne sont pas des seuils économiques**. Pendeloques : lisibilité d'abord, pas
quatre gros ornements sur un petit héros. La **phase B** (de vraies améliorations corporelles à
effet de jeu) reste une piste importante, étudiée après évaluation de la phase A.

## 4 bis. Calques validés et intégrés (2026-12-10, 2026-12-11)

L'auteur a validé la teinte du ventre, les pendeloques et les paliers de croissance (48, 96, 160,
220 — pour le moment) sur la planche `docs/da/travail/2026-12-10-corps/`. Ils sont posés dans la
scène et le portrait (`Scene/CorpsDeLAlevin`, `Art/Heros/ameliorations/`). L'onde du toucher
reste un prototype.

## 5. Ce qui restait à décider (avant le 2026-12-09)

- Valider ou rejeter chacune des quatre associations, et leurs paliers visuels.
- Phase B (rangs corporels indépendants) : **pas engagée**. Elle n'est utile que si la phase A
  paraît insuffisante une fois dessinée ; elle demanderait alors une note de décision chiffrée
  (formules, courbes, sauvegarde, références) avant tout code.
- Les dessins : calques séparés, mêmes données en scène et en portrait, mouvement réduit.
