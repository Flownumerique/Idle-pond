# La Noue élargie — mapping des améliorations locales vers le lieu (#30)

Date : 2026-12-09. Statut : **prototype à valider par l'auteur et la DA**. Premier lot de #30, la
Noue seulement. Décisions d'origine : décisions de l'auteur du 2026-12-09, §2 ; coordination avec
le refuge : `docs/superpowers/specs/2026-12-09-premier-refuge-permanent-design.md` §6.6.

Convention : « creux » = `palier` du code, « lieu » = `assise` (Codex §5). Les x et les y sont en
pixels du monde de la scène (y monte ; la bande `i` occupe [−(i+1)·84 ; −i·84] ; la largeur visée
va de 0 à 360).

## 1. Ce qui existe déjà (relevé du code)

### 1.1 Les améliorations locales de la Noue

`Noyau/Donnees/RegistreDesBonus.cs`, achetées au mana dans Mare → Améliorations
(`Jeu/UI/AmeliorationsDeLaMare.cs`), rangées dans `EtatCycle.Bonus`, lues par
`Economie.RangDeBonus`. Elles **retombent à zéro à la renaissance** (`Renaissance.Renaitre` repart
d'un dictionnaire vide).

| Id (figé) | Nom à l'écran | Genre | Rang max | Ouvert à (creux de la Noue) |
|---|---|---|---|---|
| `noue-vase` | la vase | réduction du coût de creuser | 5 | 1 |
| `noue-herbier` | l'herbier | production du lieu (×1,25 par rang) | 5 | 2 |
| `noue-racines` | les racines | réduction du coût d'accueillir | 3 | 3 |
| `noue-eau-calme` | l'eau calme | réduction du coût d'améliorer | 5 | 4 |

Soit **R = vase + herbier + racines + eau calme**, de 0 à **18** rangs.

### 1.2 La scène

- Le décor est un puits : `Gabarits.LARGEUR_DU_DECOR = 576` (de x = −108 à 468), l'eau entre deux
  parois dont le bord ondule (`Puits.BordGauche` 1 à 23, `Puits.BordDroit` 336 à 358), une
  corniche par creux (`Puits.CornicheDe`), le sol au fond seulement. Les parois, corniches, eaux,
  berge et sol sont des PNG produits par `Editeur/GenerateurDeSprites.cs`, larges de 576 (la berge
  et l'ambiance pavent par 384, l'eau par 48, le sol par 192).
- Les jardins de la Sève, la faune de surface et les étincelles sont posés par `FauneDAmbiance`
  d'après `Faune` (pur) ; les nageurs par `Nageurs` d'après `Nage` (pur).
- Caméra (`Cadrage`, pur) : **De près** (`DimensionsDuHeros`, centré sur l'alevin en x = 225),
  **Le lieu** (centré sur la largeur visée ; en portrait, rapproché sur l'alevin),
  **Ensemble** (`DimensionsDEnsemble`, k entier où toutes les bandes ouvertes tiennent, en largeur
  visée 360). Molette (#29) : vers le haut on se rapproche, vers le bas on recule.

## 2. Le principe

- **Trois couches qui ne se mélangent pas** (décisions complémentaires de l'auteur du
  2026-12-09 ; spec du refuge §6.6) :

  | Couche | Ce qu'elle contient | Entrée pure | À la renaissance |
  |---|---|---|---|
  | **1 · géométrie naturelle** | le puits de 576 px, ses parois, corniches, berge ; la cavité du refuge creusée, vide et sans indice | les creux ouverts | suit les creux, comme avant |
  | **2 · extensions de la vie** | la largeur (576 → 756), le bras, l'ancien bord en pilier, terriers, herbier, racines, abris, Sève, excursions | `VueDeScene.Noue` (`VueDeLaNoue`, rangs de `EtatCycle.Bonus`) | **perdue** : rangs à 0 → **Naturel** |
  | **3 · aménagement permanent** | la cavité aménagée et ses abords directs : seuil de vase tassée sous la bouche, lueurs de la cavité habitée, racines tenues au linteau, chemin de Sève de la berge à la cavité ; plus tard (#74) l'arche et les égarés | `VueDeScene.RefugeRealise` (`EtatPermanent`) | **reste** |

  Seuls le refuge et ses abords sont permanents ; ni les améliorations locales ni la largeur de
  756 px ne le deviennent. Une Noue au refuge, revenue à l'état naturel après une renaissance, se
  distingue au premier regard d'une Noue d'avant la fondation (le chemin de Sève le long de la
  paroi droite se voit à chaque creux). Les peuples ne bâtissent jamais librement : emplacements,
  aspects et effets sont prédéfinis (`NoueElargie.Abords`, positions fixes).
- **Entrée de la couche 3** : `VueDeScene.RefugeRealiseDans(etat)`. TODO #74 — la branche
  `claude/73-refuge-premiere-tranche` (pas encore sur main) ajoute `EtatPermanent.Amenagements` ;
  la fonction lira alors l'entrée `refuge-sous-les-racines` et rendra `RealiseAuCycle != null`.
  D'ici là, elle rend `false`, et la couche se teste par le constructeur de `VueDeScene`.
- **Aucune** nouvelle monnaie, aucun seuil économique, aucun champ de sauvegarde : la projection
  est une fonction pure de l'état.
- **La largeur ne suit pas chaque achat.** Elle avance par trois pas, aux seuils de R ; entre deux
  pas, chaque rang change autre chose, selon l'amélioration achetée (§4).
- **L'agrandissement se fait vers la gauche**, du côté de la brèche, à l'opposé de la cavité du
  refuge. Tout ce qui existait garde son x : l'alevin (225), la paroi droite et ses corniches, la
  cavité, les nénuphars, l'hydre, les corniches gauches.

## 3. Les trois états et la largeur

| R | Largeur du décor | Extension à gauche | État |
|---|---|---|---|
| 0 – 2 | 576 | 0 | **Naturel** |
| 3 – 7 | 636 | 60 | **Développé** — la paroi gauche s'ouvre en fente derrière l'ancien bord |
| 8 – 12 | 696 | 120 | **Développé** — la fente devient un bras d'eau |
| 13 – 18 | 756 | 180 | **Épanoui** — le bras devient un bassin habité |

Code : `NoueElargie.SEUILS_D_EXTENSION = {3, 8, 13}`, `PAS_D_EXTENSION = 60`,
`NoueElargie.AspectDe(R)`.

Pourquoi ces seuils : le premier pas vient tôt (trois rangs, la vase et l'herbier sont ouverts dès
deux creux) pour que l'élargissement soit vu dans une première vie ; le dernier exige presque
toutes les améliorations du lieu (13 sur 18). Les seuils ne sont **pas** des achats : ils se lisent
sur la somme, quelle que soit la voie.

### Géométrie (Développé et Épanoui)

- **L'ancien bord reste** : un pilier de terre, à sa place, qui porte les corniches gauches et les
  jardins. Sa face droite est l'ancienne paroi gauche (`Puits.BordGauche`) ; sa face gauche
  reprend, décalée de −372, la face de la paroi droite à la même hauteur (`Puits.BordDroit − 372`,
  de −36 à −14). Les deux découpes se joignent à x = −6, dans la roche. Le pilier fait 14 à 58 px,
  continu sur les six creux, et se prolonge sans raccord dans la paroi gauche du Gour, juste
  dessous.
- **La paroi extérieure** est la paroi gauche d'origine, la même découpe, déplacée de −extension :
  son bord est `Puits.BordGauche(y) − extension`.
- **Le bras d'eau** va de la paroi extérieure au pilier : 2 à 46 px (fente), 62 à 106 px, puis
  122 à 166 px. L'eau, la berge, l'ambiance et le sol sont pavés **dans la phase d'origine**
  (découpe d'une première tuile partielle) : pas de joint visible à x = −108.
- **Le fond du bras** : le sol de la Noue (la vase et ses herbes) pavé au bas de la dernière bande
  ouverte de la Noue, y compris quand le puits continue dans le Gour.
- **Sous la Noue** (le Gour et la suite), à gauche de −108 : la roche profonde des parois du lieu
  comble le côté, pour que la vue d'ensemble ne montre jamais de vide.

Rien de tout cela n'est un nouvel asset : la scène découpe les PNG existants
(`Sprite.Create` sur une partie de leur texture, comme `Eclairage` crée déjà ses sprites) et
peint le relief ajouté dans une texture créée au dessin (§4).

## 4. Rang → transformation

Chaque rang de chaque amélioration change **une chose différente**, visible avant même le premier
pas de largeur. Positions par cases fixes : un rang de plus ajoute, il ne déplace rien.

| Amélioration | Dans la Noue d'origine (dès le rang 1) | Dans le bras élargi |
|---|---|---|
| **la vase** (`noue-vase`) | des terriers de loches dans la paroi gauche, vers le creux des Loches devineresses (creux 4) : un par rang | un terrier sur deux passe dans la paroi extérieure ; des mottes de vase sur le fond, une par rang |
| **l'herbier** (`noue-herbier`) | des herbes sur les corniches de la Noue, deux par corniche et par rang | l'herbier du fond : 4 + 5 × rang herbes, plus hautes à chaque rang ; des fleurs de la Sève dès le rang 2 (rang − 1 fleurs ; bourgeon, fleur à 3, grande fleur à 5) |
| **les racines** (`noue-racines`) | une racine de plus qui pend de la berge, près de la paroi gauche, par rang | 2 + 3 × rang racines qui pendent de la berge sur le bras, plus longues à chaque rang ; **abris de racines** au fond, un au rang 2, deux au rang 3 |
| **l'eau calme** (`noue-eau-calme`) | une étincelle de Sève de plus par bande et par rang (avant même la première renaissance) | deux étincelles par rang dans le bras ; des mousses lumineuses sur la face gauche du pilier, trois par rang ; au rang 3, la pointe des herbes de l'herbier brille |

**Déplacements** : dès Développé, un poisson sur quatre de chaque tribu de la Noue (les vairons au
creux 1, les loches au creux 4) fait l'aller-retour entre son trajet d'origine et le bras : il
traverse l'ancien bord, gagne les racines ou l'herbier, puis revient vers les siens. Épanoui : un
sur deux. Vitesse moyenne 16 px/s. Le représentant ne quitte pas sa place.

**Épanoui** : une libellule-lanterne de plus survole le bras.

**Ce qui n'est pas inventé** : aucune construction productive, aucun bâtiment de tribu. Les
terriers sont ceux d'une loche de vase, les abris sont des racines, les fleurs et étincelles sont
celles de la Sève déjà au Codex. À faire valider par la DA (ticket #42 pour les constructions
canoniques).

## 5. Repères fixes

Ne bougent jamais quand la Noue s'élargit (testé) :

- l'alevin (x = 225) et ce qui se cadre sur lui ;
- la paroi droite, ses corniches, ses racines ;
- les corniches gauches et leurs jardins (portées par l'ancien bord) ;
- les nénuphars de la berge (51, 180, 307), l'hydre (132), les rayons ;
- la cavité du refuge ;
- ce que chaque rang a posé (cases fixes).

Ce qui bouge : la seule paroi extérieure, qui recule vers la gauche.

## 6. La cavité du refuge (réservée)

- **Où** : creux 6 de la Noue (index 5), dans la paroi **droite**, à l'opposé de la brèche
  (x = 130) et de l'élargissement. Une ellipse de 36 × 18 (demi-axes) centrée en x = 376, 34 px
  au-dessus du bas de la bande, creusée depuis le bord d'eau (`Puits.BordDroit`) : la bouche
  s'ouvre là où l'ellipse atteint l'eau (≈ 25 px de haut), plus haut et plus bas la poche reste
  fermée dans la terre ; des racines pendent du linteau. Données : `RegistreDArt.CAVITE_DU_REFUGE`.
  Couche 1.
- **Toujours là** dès que le creux 6 est ouvert, dans les trois états, **sans indice** : de
  l'eau dans l'ombre, rien d'autre. Elle ne dépend ni de la largeur ni des rangs.
- **Réalisée** (couche 3, `NoueElargie.Abords`) : seuil de vase tassée sous la bouche, six
  lueurs de pollen à des places fixes dans la cavité, deux racines tenues au linteau, et le chemin
  de Sève — une mousse lumineuse tous les 9 px sur la face de la paroi droite, de la berge à la
  cavité. Indépendant des rangs et de la largeur ; reste après la renaissance.
- **#74** n'a qu'à poser l'arche (ses deux états) et les égarés dans cette cavité, et brancher
  `VueDeScene.RefugeRealiseDans` sur `EtatPermanent.Amenagements` ; aucun système de construction.
- **Caméra** : la cavité (x 340 à 413) est à droite de la largeur visée. Le cadrage « le lieu »
  ne se déplace latéralement aujourd'hui **que** dans une Noue élargie ; #74 étendra la condition
  « explorable » à la Noue dont le refuge est découvert, et la vue d'ensemble pourra alors
  inclure la cavité (bord droit 414 au lieu de 360). Laissé à #74 pour ne rien montrer avant la
  découverte.

## 7. Caméra

| Cadrage | Règle |
|---|---|
| **De près** | inchangé : suit l'alevin, borné au décor. |
| **Le lieu** | le cadrage d'origine, plus un **décalage latéral** choisi par le joueur (`À gauche` / `À droite` sous les puces de cadrage, ou la molette horizontale), par pas d'un tiers du champ (48 px au moins). Borné aux limites réelles du décor : de −108 − extension à 468. Seulement quand le lieu regardé est la Noue élargie. Le décalage se garde d'un cadrage à l'autre, se reborne quand la largeur change (renaissance) ; il ne se sauvegarde pas. |
| **Ensemble** | toute la largeur du lieu : la largeur visée plus l'extension (`Cadrage.LargeurDEnsemble`), centrée sur le décor. Avec une Noue naturelle, identique à avant. |

Sans décalage, chaque cadrage est **exactement** celui d'avant : les repères sont au même endroit
de l'écran après un agrandissement.

## 8. Tests

EditMode (`Tests/NoueElargieTests.cs`) :
- largeur et état d'après les rangs (bornes 2/3, 7/8, 12/13, 18) ; les seuils ne dépendent que de
  la somme ; chaque rang seul ne suffit pas à élargir ;
- `VueDeScene.Depuis` lit les quatre rangs ; la clef change à l'achat ; la renaissance ramène
  Naturel ;
- déterminisme du relief ; un rang de plus n'enlève ni ne déplace aucun pixel posé ;
- la cavité : mêmes pixels quelle que soit l'extension, dans la paroi droite, loin de la brèche ;
- le bras a toujours de l'eau entre paroi extérieure et pilier ; le pilier rejoint la paroi
  gauche d'origine ;
- caméra : sans décalage, cadrages identiques à avant ; le décalage est borné aux limites du
  décor ; l'ensemble montre toute la largeur ;
- excursion : le trajet garde son bout droit et atteint le bras ;
- couche 3 : rien sans refuge réalisé ; des abords dès qu'il l'est, dans une Noue naturelle ; le
  drapeau entre dans la clef de la vue.

PlayMode (`TestsDeJeu/NoueElargieJouableTests.cs`) : avec une Noue épanouie, « À gauche » emmène
la caméra jusqu'au bord gauche réel et pas plus loin ; une renaissance la ramène dans la Noue
naturelle.

Captures (`outils/unity.sh captures`, dans `Logs/captures/`) :
`noue-{naturel,developpe,epanoui}-{portrait,paysage}-{lieu,a-gauche,a-droite,ensemble}.png`, les six
creux de la Noue ouverts, même profondeur, même cadrage (pas de `a-gauche`/`a-droite` pour la
Noue naturelle, qui ne se parcourt pas). La couche 3 se capturera quand #74 branchera l'entrée.

## 9. Décision de l'auteur (2026-12-09)

Les trois couches sont validées (géométrie naturelle, extensions de la vie, aménagements
permanents), ainsi que les seuils du §3 comme **première base** (576 / 636 / 696 / 756 px),
ajustables après recette. Les transformations de la vase, de l'herbier, des racines et de l'eau
calme restent distinctes ; le refuge et ses abords sont permanents, les extensions temporaires
régressent. À vérifier particulièrement : la nage à travers l'ancien bord, la lisibilité du
passage, l'absence de couture. **Le Gour** est le deuxième lieu enrichi, après validation complète
de la Noue.

## 10. Ce qui reste (hors de ce lot)

- Validation DA des trois états (captures) et des seuils.
- Les autres lieux (Gour, Aven…) d'après la Bible du monde, une fois la Noue validée.
- #74 : l'arche et les égarés dans la cavité, l'extension de la condition d'exploration.
- Le geste de glisser pour explorer (aujourd'hui : boutons et molette horizontale).
- Un aperçu avant/après dans la fiche d'amélioration (#32).
