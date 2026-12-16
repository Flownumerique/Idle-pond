# Monde continu — étape 4a : inventaire de l'existant (#190)

**Date** : 2026-12-16 · **Base** : `main` à `a288198` (EditMode 1159/1159, PlayMode 115/115, build WebGL 19 Mo).
**Objet** : l'étape 4a de la roadmap (J4) : ce que le code offre déjà à la tranche Noue du monde
continu ([`UI-UX-V2-MONDE-CONTINU.md`](../UI-UX-V2-MONDE-CONTINU.md) §7.1), ce qu'il faut adapter,
ce qui manque. **Aucune décision ici** : un constat pour préparer la planche (4b), les fiches (4c)
et les arbitrages chiffrés (4d). Les questions soulevées renvoient au §5 de la roadmap.

Légende : **réutiliser** tel quel · **adapter** (le modèle existe, sa forme ne suffit pas) ·
**manque** (rien d'équivalent).

---

## 1. Géométrie : un puits vertical, élargi seulement dans la Noue

| Élément | Où | Ce qu'il fait | Verdict |
|---|---|---|---|
| Bandes et paliers | `Gabarits` (bande 84 px, décor 576 px, largeur visée 360 px), `Assises` (6 / 12 / 12 / 12 / 12 / 8 = 62 paliers) | Le monde est une **pile de bandes** : le palier `i` occupe `[−(i+1)·84 ; −i·84]`. La Noue compte 6 paliers. | **Réutiliser** comme axe vertical. La coupe continue garde l'ordre des paliers. |
| Le puits | `Puits` (parois ondulées 1–23 / 337–359 px, corniches alternées 110–179 px, sol au fond) | Pur, fonction du `y` du monde : les parois se raccordent sans couture d'un palier à l'autre. | **Réutiliser** pour l'axe principal. Les parois sont des **fonctions**, pas des masques : une cavité latérale ne peut pas y être percée telle quelle. |
| La Noue élargie (#30) | `NoueElargie` | 576 → 756 px **vers la gauche** en trois pas (seuils 3 / 8 / 13 rangs, pas de 60 px) ; l'ancienne paroi reste en pilier ; trois aspects (naturel, développé, épanoui) ; relief peint par rang. Pur, ne lit pas l'état. | **Adapter** : c'est le précédent le plus proche d'une « cavité qui s'ouvre », mais elle est **continue** (somme des rangs) et **sur un seul côté**. Une cavité est un objet **discret** à paliers d'ouverture. |
| Découpes et peinture | `Decoupes` (`Partie`, `Paver` en phase, `Peindre` en texture) | Fabrique un décor plus large à partir des PNG existants, sans nouveau dessin. | **Réutiliser** pour les prototypes de cavités (4b) avant tout asset définitif. |
| Jonctions de lieux | `Lieux`, `PassagesEntreLieux`, `JonctionDeLieu { Fondu, Cassure }` | Membrane de mana au seuil d'un lieu « en cassure », lueurs de la magie suivante à travers la roche (« voir venir »). | **Réutiliser** : c'est déjà un **signal naturel** d'un lieu soupçonné, sans cadenas (§2 du document de conception). Modèle pour l'état « soupçonnée ». |
| Cavité du refuge | `Decor` (cavité peinte), `HabitantsDuRefuge`, arche | Seule cavité existante : au dernier creux de la Noue, aménagée quand le refuge est réalisé. | **Adapter** : premier cas réel « découverte → payée → développée », à généraliser plutôt qu'à dupliquer. |

**Constat** : il n'existe **aucune notion de position latérale** dans le noyau. Un palier n'a qu'un
index ; la gauche ou la droite n'existent que dans la scène. Une cavité « à gauche, à droite ou
sous la mare » (§1 de la conception) exige un **ancrage** (palier + côté + gabarit), que la fiche
(4c) devra définir.

## 2. Caméra

| Élément | Où | Verdict |
|---|---|---|
| Trois cadrages `Lieu`, `Heros`, `Ensemble`, molette, puces | `Cadrage`, `ModeDeCadrage` | **Réutiliser** : couvre « suivi du héros, recentrage, vue d'ensemble » (§4). Rien n'est sauvegardé. |
| Décalage horizontal borné | `Cadrage.Cadrer(…, decalage / centre, bords)`, `BordsDuDecor` | **Adapter** : le pan est **horizontal seulement** et borné au décor d'un lieu. Le pan vertical libre n'existe pas ; le vertical passe par les cadrages et la visite. |
| Rapproché en portrait (#34) | `Cadrage.Dimensions`, `LARGEUR_RAPPROCHEE` 144, bande active 2 × 84 | **Réutiliser**. |
| Rive de roche, « voir venir » | `RIVE_DE_ROCHE` (une demi-bande) | **Réutiliser** : garde à l'écran ce que la roche annonce. |
| Visite d'une profondeur (#28) | `Visite`, `SceneDeLaMare.BandeAuPoint` / `PixelAuPoint` | **Réutiliser** : sépare déjà **inspection** et **navigation** (consulter ne récolte rien). |
| Carte des profondeurs (#41) | `LectureDeLaCarte`, `CarteDesProfondeurs` | **Adapter** : liste **verticale** par creux, regroupée par lieu. C'est la base de la liste compacte d'Explorer ; la carte interactive de la coupe manque. |
| Zoom continu, pincement | — | **Manque**. Le pixel art impose un facteur **entier** (`k`) : un dézoom continu devra passer par paliers de `k` ou accepter un rééchantillonnage, à trancher avec la DA. |

## 3. Creusement

| Élément | Où | Verdict |
|---|---|---|
| Creuser (un palier), la file (`CreuxDemandes`), creusement auto | `Reducteur.Creuser`, `DemanderUnCreux`, `Automatismes` | **Réutiliser** pour l'axe principal. |
| Coût de descente | `Economie.CoutBaseDuPalier`, `CoutDeDescente` (technique, succès, bonus de lieu) | **Réutiliser** comme **unité de prix** : le refuge s'y ancre déjà (`Facteur × CoutBaseDuPalier(creux)`). Une cavité peut faire de même (piste pour 4d, pas une décision). |
| Sol qui s'ouvre | `Puits.RocheRestante`, `DUREE_DE_L_OUVERTURE` 1,4 s, `Decor.PalierQuiSOuvre` | **Réutiliser** comme **retour visuel d'ouverture** : même grammaire (la roche recule) pour un obstacle de cavité. |
| Percée d'un lieu | `Economie.EstUnePercee`, `TribusARallierPourPercer` | **Réutiliser** : c'est déjà une **condition hors mana** sur une ouverture ; modèle pour les dépendances des cavités. |

**Garde-fou** (conception §2 : « ne pas créer un deuxième système de creusement ») : l'ouverture
d'une cavité ne doit pas devenir un second `Creuser`. Le précédent sain est `Refuges.Realiser` :
une transition unique, refusée en rendant la **même référence**, sans compteur de technique.

## 4. États visuels et décor

| État proposé (conception §3) | Équivalent existant | Verdict |
|---|---|---|
| Inconnue | Roche à creuser non éclairée (`VueDeRoche`) | **Réutiliser**. |
| Soupçonnée | Lueurs de la magie suivante, membrane (`PassagesEntreLieux`) | **Adapter** : existe pour un **lieu**, pas pour une cavité. |
| Découverte | Proposition d'aménagement connue (`Refuges.Verifier`, `EntreeDAmenagement.DecouvertAuCycle`) | **Adapter** : l'état existe dans le noyau, sans représentation de l'obstacle dans le décor. |
| Débloquée | Refuge réalisé (`RealiseAuCycle`), palier creusé | **Adapter**. |
| Développée | `AspectDuLieu { Naturel, Developpe, Epanoui }` (#30) | **Réutiliser** le principe : l'aspect se **déduit** de rangs réels, la vue ne lit pas l'état. |

La règle `VueDeScene` (projection pure de l'état, aucune référence à Unity, vérifiée par
`VueDeSceneTests`) est exactement la séparation « rendu / état autoritatif » demandée au §7.4.
Une cavité y entrera comme `VueDeLaNoue` et `RefugeRealise` : un champ de la vue, déduit.

## 5. État, sauvegarde, renaissance

| Élément | Où | Verdict |
|---|---|---|
| État de la vie | `EtatCycle` : `PaliersOuverts`, `Bonus` (rangs par id), `CreuxDemandes`, `Expedition`, `Reliques` | **Adapter** : aucun champ pour l'avancement d'une cavité. Le plus proche est `Bonus` (rangs par id, perdus à la renaissance), qui couvre déjà les **paliers intermédiaires sauvegardés et réinitialisés**. |
| État permanent | `EtatPermanent` : `Amenagements` (découverte / réalisation par vie), `ScenesJouees`, `TribusAccueillies`, `BonusAchetes`, `FauneObservee`… | **Réutiliser** le **motif** : champs optionnels en queue, `null` lu comme vide, ordre du registre. C'est ainsi que le refuge et #164 sont entrés sans casser les anciennes sauvegardes. |
| Versionnage | `Persistance`, `VERSION_SAVE = 3`, chaîne `MIGRATIONS` | **Réutiliser** : un champ optionnel n'exige pas de nouvelle version ; un changement de sens, si. |
| Renaissance | `Renaissance` : reset complet du peuplement et de la géométrie ; **seule exception**, les creux tenus par un aménagement réalisé (`Refuges.PointDeReveil`, `CreuxTenus`) | **Adapter** : la règle « reset par défaut, conservation explicitement acquise » (conception §5) est **déjà** la règle du noyau. La matrice de conservation (§5, arbitrage 6) dira quels champs d'une cavité rejoignent cette exception. |
| Registres figés | `Amenagements.Tous`, `MisesEnScene`, `RegistreDesBonus` : ids dans les saves, nouvelles entrées en queue | **Réutiliser** pour le registre des cavités (#114). |

## 6. Achats dans l'UI de base

| Élément | Où | Verdict |
|---|---|---|
| Disponibilité commune (#56) | `Disponibilites` : manque de mana (attente utile ou non), au-delà de la contenance, Souffle, condition nommée | **Réutiliser** : c'est le contenu du panneau contextuel (prix réel, raison du blocage). |
| Achats de la Noue (#162) | `RegistreDesBonus` : `noue-vase` 5, `noue-herbier` 15, `noue-racines` 30, `noue-eau-calme` 50 mana, ratio ×3, additifs | **Réutiliser** : ils pilotent déjà l'élargissement (#30) ; ne pas les doubler par des cavités au même effet. |
| Onglet Améliorations de la Mare | `UI/AmeliorationsDeLaMare`, `Lieu`, `Debloquer` | **Adapter** : l'UI de base existe. Manque la présentation de **plusieurs cibles indépendantes** (conception §2, « reste à définir »). |
| Aperçus et confirmations | `Apercus`, `Confirmation`, `Reductions` | **Réutiliser**. |
| Panneau contextuel informatif sur le décor | `SurLArche`, `GerrisAuPoint` (toucher d'un élément de scène qui ouvre une lecture) | **Adapter** : le toucher d'un objet du décor existe (arche, gerris) ; le panneau « consulter, pas acheter » manque. |

## 7. Phase A du corps, pour la phase B (#63)

`VueDuCorps(Ventre, Croissance, Emplacements, Breloques, Force)` projette ce que le corps montre de
ses achats ; `Grandir` et `CoutDeCroissance` portent la croissance ; les techniques allégées
(#163) et les marques (#20) vivent ailleurs. **Réutiliser** : la phase B ajoute des champs à cette
vue, pas un second registre (conception phase B : « aucune duplication de rang, de prix ou
d'effet »).

---

## 8. Ce qui manque, en une liste

1. Un **ancrage latéral** des cavités (palier, côté, gabarit) : ni le noyau ni la scène n'en ont.
2. Un **registre des cavités** et un **état d'avancement** par cavité (dans la vie / permanent).
3. Le **décor d'un obstacle** à plusieurs paliers d'ouverture (racines, roche, sédiments).
4. Le **pan vertical libre** et un éventuel **dézoom par paliers de `k`**.
5. La **carte interactive** de la coupe (la liste verticale existe).
6. Le **panneau contextuel** informatif et la liste de **cibles multiples** dans l'UI de base.

## 9. Questions pour 4c et 4d (sans réponse ici)

- Une cavité est-elle un **aménagement** (registre existant, prix ancré sur un creux, exception de
  renaissance déjà codée) ou une **nouvelle famille** ? Réutiliser l'aménagement éviterait un
  second moteur ; il faudrait lui ajouter des paliers d'ouverture. → arbitrages 5 et 6.
- Les paliers intermédiaires sont-ils des **rangs** (comme `Bonus`) ou des **étapes nommées** ? →
  fiche 4c.
- L'élargissement #30 devient-il la première « cavité » de la Noue, ou reste-t-il à part ? Le
  fusionner changerait l'effet de quatre achats déjà recettables (#162). → arbitrage 3 (planche).
- Le prédicat d'Explorer (« première expansion réellement possible ») peut-il se lire sur l'état
  existant (`Amenagements` découverts) ou demande-t-il un champ ? → arbitrage 4.
