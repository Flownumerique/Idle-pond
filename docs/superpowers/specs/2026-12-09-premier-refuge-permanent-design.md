# Le premier refuge permanent — design

Date : 2026-12-09. Statut : **proposition, à trancher par l'auteur** (section 9). Tickets : #73
(épopée), #74 (le refuge sous les racines, première renaissance permanente), #77 (premier retour à
La Noue). Articulation seulement, hors de cette tranche : #75 (abri des départs), #76 (halte des
eaux salées, payée en Souffle), #78 (alcôve des Carapaces). Liens : #30, #43, #44, #58, #71.

Aucun code n'est écrit ici. Le ticket #73 demande, **avant tout développement**, de spécifier les
accès préservés et les compteurs réinitialisés, d'aligner le Codex et le GDD sur cette exception à
la régression, et de préciser l'articulation avec le Souffle avant de fixer seuils et prix. C'est
l'objet de ce document. Les propositions de texte pour le Codex et le GDD (section 8) **ne sont pas
appliquées** : elles attendent la décision.

## Intention

Jusqu'ici, la renaissance fait tout régresser sauf l'être : « *Le monde se souvient de la densité.
La roche ne se souvient pas des galeries.* » (Codex §4, acte III). L'acte IV fait du héros un
**fondateur** : « un royaume existe qui n'existait pas ». La tranche rend ce changement d'état
**jouable une fois, à un seul endroit** : un lieu bâti dans une vie tient pendant la renaissance,
et le héros s'y réveille. Le reste régresse comme avant.

Trois règles encadrent tout ce qui suit, reprises de #73 :

- **Les peuples proposent, le joueur choisit quand, le script fixe le reste** — le lieu,
  l'apparence, l'effet. Aucun placement libre, aucune construction ouverte, aucune monnaie nouvelle.
- **Un seul site, une seule exception.** Les aménagements futurs feront l'objet d'un choix séparé.
- **Sans refuge réalisé, la renaissance est exactement celle d'aujourd'hui.** C'est ce qui garde la
  parité intacte et rend le changement réversible jusqu'à la décision.

---

## 1. Ce que le joueur vit

La tranche tient en cinq temps. Chacun se rattache à l'acte IV du Codex (« Le refuge ») et aux deux
chapitres qui l'ouvrent déjà dans le registre (`chapitre-la-fissure`, profondeur 31 ;
`chapitre-un-endroit`, profondeur 37).

| Temps | Ce qui se passe | Ce que le joueur voit | Rattachement |
|---|---|---|---|
| **Découverte** | Le chapitre « Un endroit » s'ouvre (le héros a atteint la Fosse une fois). Dans la même fin de pas, la proposition du refuge devient connue. | Une annonce d'une ligne, au présent comme au retour d'absence (« Sous les racines, une arche a cédé. » — PROVISOIRE). Au pied de la Noue, la souche montre une racine fendue retombée dans le courant ; un égaré passe dessous. | Acte IV : les égarés arrivent ; « il bâtira un endroit où l'être ne coûte pas la vie » (texte du chapitre) |
| **Proposition** | La proposition reste ouverte, sans délai ni pression. Elle n'est portée que par des gestes : aucun dialogue avant l'acte VIII (Codex §4, « La voix, palier par palier »). | Toucher l'arche quand on la regarde ouvre une fiche courte : ce que l'aménagement fera, son prix, un bouton. La même entrée existe dans la fiche de la Noue (Explorer). Rien de permanent sur l'écran de la mare (#71). | « Les peuples proposent, le joueur valide » (#73) |
| **Réalisation** | Le joueur paie une fois. Le refuge est acquis pour toujours. | L'arche change d'état : des racines entrelacées tiennent l'ouverture ; les égarés la traversent. Un chapitre du récit peut s'écrire (décision D8). | Acte IV : « la seule décision morale du jeu », rendue concrète |
| **Renaissance dans le refuge** | À la renaissance suivante, les creux que le refuge tient restent ouverts ; tout ce qui est plus bas se referme comme avant. | Le renouveau (#44) se joue sous l'arche ; la main revient à l'alevin dans le refuge habité. La surface reste à portée, au-dessus. | « Le fondateur » : un royaume qui subsiste pendant une renaissance |
| **Premier retour à La Noue** (#77) | Au premier retour volontaire à la berge après ce réveil, le premier vairon y est ; la troupe s'engage sous les racines et descend vers l'arche. Une fois, puis le trajet rejoint les nages ordinaires. | La scène ne bloque rien : on peut regarder ou continuer. | Acte I (« Ceux qu'on chasse ») rejoint l'acte IV : ceux de chez lui viennent au refuge |

**Ce que la tranche ne promet pas** : ni que le refuge rende la remontée plus rapide de façon
sensible (section 3.4), ni que les égarés produisent (section 4.3), ni d'autre site.

---

## 2. Le modèle d'état

### 2.1 Le registre (contenu pur)

Un nouveau registre `Noyau/Donnees/Amenagements.cs`, sur le modèle de `Chapitres.cs` : identifiants
figés, nouvelles entrées en queue, textes dans `Textes.cs`. Un seul enregistrement dans cette
tranche.

```
Amenagement(
    string Id,                         // "refuge-sous-les-racines" — entre dans les saves, figé
    int Acte,                          // 4
    string Lieu,                       // "noue" (décision D1)
    int Palier,                        // index du creux où se trouve le site : 5 (le dernier de la Noue)
    DeclencheurDeSucces Decouverte,    // seuil qui ne redescend pas (décision D2)
    int CreuxTenus,                    // creux qui restent ouverts à la renaissance : 6 (Palier + 1)
    PrixDAmenagement Prix)             // monnaie et ancrage, sans valeur fixée ici (décision D3)
```

- `CreuxTenus` vaut `Palier + 1` pour un refuge, **0** pour un aménagement qui ne tient aucun creux
  (l'abri des départs de #75 : « le point de renaissance actif reste celui du refuge »).
- `Decouverte` réutilise `DeclencheurDeSucces` et `RegleDesSucces.EstAtteint`, comme les chapitres.
  Seuls les déclencheurs qui ne redescendent pas sont admis (test de registre). Pour suivre un
  chapitre plutôt qu'une profondeur, un `QuoiDeclencheur.Chapitre` (en queue d'énumération, `Espece`
  portant l'id du chapitre) est la forme la plus simple ; voir D2.
- Le noyau ne porte **aucun** texte, aucune coordonnée d'écran : la position de l'arche dans la
  bande vit dans le registre d'art du jeu (`RegistreDArt`), comme les jonctions.

### 2.2 L'état permanent

Un champ de plus dans `EtatPermanent`, **en dernier** (après `Offrandes`), sur le précédent des
offrandes et des chapitres :

```
IReadOnlyDictionary<string, EntreeDAmenagement> Amenagements = null   // null lu comme vide

EntreeDAmenagement(int DecouvertAuCycle, int? RealiseAuCycle)
```

| Champ | Sens | Défaut |
|---|---|---|
| clé | l'id du registre ; table reconstruite **dans l'ordre du registre** (déterminisme de la chaîne de save, comme `Chapitres`) | — |
| `DecouvertAuCycle` | `NombreDeRenaissances` au moment où la proposition est devenue connue | — |
| `RealiseAuCycle` | `NombreDeRenaissances` au moment de la réalisation ; `null` tant que la proposition est ouverte | `null` |

Pourquoi des numéros de vie et pas deux listes : #78 exige de vérifier « l'ordre d'acquisition » de
deux prérequis (Carapaces rencontrées, refuge fondé), et #77 a besoin de savoir si **une
renaissance a eu lieu depuis la réalisation** (`NombreDeRenaissances > RealiseAuCycle`). Le Carnet
peut aussi dater l'événement, comme il le fait des chapitres.

**Ce qui n'est pas stocké, mais déduit** :

```
Refuges.PointDeReveil(etat) =
    min( LimiteDeContenu,
         max( PALIERS_OUVERTS_AU_DEPART,
              max(CreuxTenus des aménagements réalisés) ) )
```

Un seul endroit calcule « où l'on se réveille ». #76 n'aura qu'à ajouter une entrée au registre :
la plus profonde réalisée gagne, ce qui donne « le refuge ou le dernier relais stabilisé » (#75).

Un champ optionnel de plus est proposé pour #77 (décision D7) :
`IReadOnlyList<string> ScenesJouees = null`, la liste des mises en scène uniques déjà jouées, dans
l'ordre d'un petit registre `Scenes` du jeu.

### 2.3 Les gestes du noyau

| Geste | Où | Contrat |
|---|---|---|
| Découvrir | `Refuges.Verifier(etat)`, appelé dans `Reducteur.Verifier` **après** `Recit.Verifier` (il peut lire un chapitre qui vient de s'ouvrir dans le même pas) | Ajoute l'entrée `Decouvert` des aménagements dont le seuil est atteint. Rend **la même référence** si rien ne s'ouvre. Indépendant de la taille du pas (le seuil ne redescend pas). |
| Aménager | `Reducteur.Amenager(etat, id)` | Refusé — **même référence** — si l'id est inconnu, non découvert, déjà réalisé, si le site n'est pas ouvert dans cette vie (`Cycle.PaliersOuverts <= Palier`), ou si le prix n'est pas payable. Sinon, **dans un seul `with`** : débit, `RealiseAuCycle = NombreDeRenaissances`. Aucun compteur de technique crédité (ce n'est pas du creusement), aucun effet de production. |
| Renaître | `Renaissance.Renaitre`, modifié (section 3) | Lit `PointDeReveil` sur l'état d'avant ; l'aménagement est permanent, donc le même après. |
| Consigner une scène (D7) | `Reducteur.ConsignerUneScene(etat, id)` | Idempotent : rend la même référence si déjà consignée. Aucun effet économique. |

### 2.4 « Acquis une seule fois, jamais débité deux fois »

- La garde est **dans le noyau**, pas dans l'écran : un second `Amenager` sur un id réalisé rend la
  même référence, donc aucun débit. Un double appui, une rafale, un rechargement entre l'appui et
  la sauvegarde ne peuvent rien payer deux fois : `Partie.Amenager` passe par `Appliquer`, qui ne
  publie un événement `RefugeAmenage` que si l'état a changé.
- Le débit et la marque `RealiseAuCycle` sont dans la même transition : il n'existe aucun état
  sauvegardable « payé mais non réalisé » ni « réalisé mais non payé ».
- La renaissance ne débite rien et ne retire rien de la table : une deuxième, une dixième
  renaissance relisent la même entrée.

### 2.5 La sauvegarde et les saves d'avant

- Écrite sous `permanent.amenagements` :
  `{ "refuge-sous-les-racines": { "decouvertAuCycle": 7, "realiseAuCycle": 9 } }`
  (`realiseAuCycle` absent tant que la proposition est ouverte). `permanent.scenesJouees` : liste de
  textes (D7).
- **Pas de nouvelle `VERSION_SAVE`** (elle reste 2) : c'est une clé optionnelle, sur le précédent
  de `chapitres` (2026-12-01) et `offrandes` (2026-12-02). Aucune entrée dans `MIGRATIONS`.
- **Clé absente** (toute save antérieure) : table vide. Au premier pas, `Refuges.Verifier` découvre
  ce que la partie a déjà mérité — un joueur déjà passé par la Fosse voit la proposition dès le
  chargement, comme il rattrape les chapitres. **Rien n'est jamais réalisé par migration.**
- **Lecture défensive** : id inconnu ignoré ; entrée réalisée sans `decouvertAuCycle` lue comme
  découverte au même cycle ; `realiseAuCycle` négatif ou non entier ignoré (proposition ouverte) ;
  table reconstruite dans l'ordre du registre.
- Une vie en cours dans une vieille save garde ses `PaliersOuverts` : le refuge n'agit qu'à la
  renaissance.
- Export/import (`IDLEPOND1:`) et copies de secours transportent la clé sans changement de format.

---

## 3. La renaissance avec refuge

### 3.1 Ce que le code fait aujourd'hui

`Renaissance.RenaitreSansApprendre` remplace tout le cycle par `CycleInitial()` (les reliques
gardées mises à part) et met à jour le permanent. `Technique.Apprendre(…, Renaissance)` suit.

### 3.2 Le tableau exhaustif

« Avec refuge » ne diffère d'« aujourd'hui » que sur **une seule ligne** : `PaliersOuverts`. Tout
le reste est une conséquence de cette ligne ou n'est pas touché.

| Élément d'état | Aujourd'hui | Avec refuge réalisé |
|---|---|---|
| **Cycle** | | |
| `PaliersOuverts` (les creux ouverts) | `PALIERS_OUVERTS_AU_DEPART` (1) | **`PointDeReveil`** : 6, toute la Noue. Plus bas, tout se referme |
| `ManaCourant` | `MANA_A_LA_SORTIE_DE_L_OEUF` ; l'ancien expire vers l'ambiant | inchangé |
| `Especes` (tribus et crans) | vide : il faut reconvaincre | inchangé — **le vairon et la loche sont à reconvaincre**, même sous le refuge |
| `ProductionPicParSeconde`, `DureeSecondes`, `AcquisDeSejour` | 0 | inchangé |
| `NiveauDuHeros` | `NIVEAU_DU_HEROS_AU_DEPART` | inchangé |
| `Bonus` (bonus de lieu et techniques, payés en mana) | vide | inchangé — y compris ceux de la Noue |
| `CreuxDemandes` (la file) | 0 | inchangé |
| `Expedition` | annulée, ne verse rien | inchangé |
| `Reliques` | celles que le joueur garde, dans la limite de `ReliquesGardables` | inchangé |
| **Permanent** | | |
| `Densites` | gain appliqué sur les creux ouverts **à la fin** de la vie | inchangé (le gain lit la vie qui s'achève) |
| `Souffle` | + `GainDeSoufflePrevu` (pic de la vie) | inchangé — le refuge ne change pas le Souffle gagné |
| `ContenanceMana` | `ContenanceAFixer` | inchangé |
| `Couches` | marques des lieux atteints dans la vie | inchangé |
| `ProfondeurMaxAtteinte` | max conservé | inchangé |
| `NombreDeRenaissances`, compteur Renaissance | +1 | inchangé |
| `NoeudsTechnique`, `Succes`, `Chapitres`, `Offrandes`, `ReliquesTrouvees`, `EspecesAyantAtteintCent`, `AmeliorationsDeRenaissance` | conservés | inchangés |
| `ManaAmbiant` | + mana courant | inchangé |
| `Amenagements` (nouveau) | — | conservé, jamais débité de nouveau |
| **Télémétrie** | une `MesureDeCycle` de plus | inchangé |

### 3.3 La règle de régression des profondeurs encore instables

- **Stable** : un creux d'index `< PointDeReveil`. Il reste ouvert à la renaissance.
- **Instable** : tout creux d'index `>= PointDeReveil`. Il se referme comme aujourd'hui, galeries
  et peuple compris.
- Le refuge tient **même si la vie qui s'achève était moins profonde** que lui (le joueur a pu
  renaître à 3 creux) : le refuge est bâti, il ne dépend pas de la dernière descente. Décision D5.
- `PointDeReveil` est borné par `LimiteDeContenu` (jeu d'essai sur un contenu réduit).
- Aucune « profondeur partiellement tenue » : pas de fraction, pas de décroissance, pas de
  chance. La règle reste lisible sur une image : au-dessus de l'arche tout tient, plus bas tout se
  referme.

### 3.4 Ce que la ligne change, en vrai (et pourquoi c'est petit)

Avec le site au pied de la Noue (D1), la nouvelle vie commence avec six creux au lieu d'un. Les
effets, tous mesurables au simulateur et tous modestes :

- les cinq creux de la Noue ne se repaient pas (le poste le moins cher de la partie) ;
- `MultiplicateurDeProfondeur` part de `PuissanceDuMultiplicateurDePalier(5)` au lieu de 0, et
  l'ambiant lit la densité de six creux (`Densite`, l.60) : un peu plus de mana dans les premières
  minutes ;
- la maîtrise de la Noue vaut 6 dès le réveil : ses bonus de lieu sont **proposés** tout de suite
  (ils restent payés en mana et perdus à la renaissance) ;
- le compteur de technique « Creusement » n'est plus crédité de ces cinq creux.

**Ce qui ne change pas** : la percée vers le Gour exige toujours le vairon et la loche ralliés
(`Economie.TribusARallierPourPercer`) ; le Souffle, la densité, la contenance et les marques ne
bougent pas. C'est voulu : la tranche démontre **le mécanisme** et le passage d'état. Le poids
économique viendra des sites plus profonds (#76), mesurés avant d'être chiffrés.

### 3.5 L'accès à la mare de départ

Rien n'est à construire dans le noyau : la Noue entière est ouverte au réveil. Le jeu :

- place l'alevin **au site du refuge** (bande du creux 6, à l'arche), et « Revenir au fond »
  ramène là ;
- laisse la berge et les creux 1 à 5 visitables par les gestes existants (remonter, vue
  d'ensemble, carte — `Visite`, #28/#29/#41) ; ce trajet est celui que #77 met en scène ;
- montre plus bas la roche refermée comme aujourd'hui (aucune galerie fantôme).

### 3.6 Parité et simulateur

- Sans aménagement réalisé, `Renaitre` doit rendre **un état sérialisé identique octet pour octet**
  à celui d'aujourd'hui (test, section 7). `PariteTests` et `PariteHorsLigneTests` ne changent pas,
  aucune référence n'est régénérée.
- Le simulateur n'appelle pas `Amenager` dans cette tranche : ses courbes sont inchangées. Lui
  apprendre à réaliser le refuge est une décision séparée (D11), à prendre avec la mesure de #76.

---

## 4. La découverte et l'emplacement

### 4.1 Le déclencheur, depuis ce qui existe

Le noyau ne connaît ni les égarés (BACKEND lot 4 non fait) ni d'événement « un habitant passe ».
Ce qui existe et ne redescend pas :

| Candidat | Seuil | Pour | Contre |
|---|---|---|---|
| **`chapitre-un-endroit`** (recommandé) | profondeur 37 aujourd'hui | Son texte est la décision même : « il bâtira un endroit où l'être ne coûte pas la vie ». Suivre le chapitre (et non le nombre 37) garde la découverte alignée si l'auteur déplace le seuil `[P]`. | Demande `QuoiDeclencheur.Chapitre` (une valeur en queue) ou une lecture de `Recit.EstOuvert` |
| `chapitre-la-fissure` | profondeur 31 | Arrivée des égarés, plus tôt | Le texte ne parle pas encore de bâtir ; la proposition précéderait l'intention |
| `ProfondeurMax ≥ 37` direct | 37 | Aucun type nouveau | Se désaligne du récit si le chapitre bouge |
| Premier égaré recueilli | — | Le plus juste au Codex | N'existe pas : dépend du lot 4 |

### 4.2 L'emplacement fixe

**Recommandé : au pied de la Noue, sous la souche, dans le dernier creux du lieu (index 5).** Une
cavité latérale du dernier creux, fermée par une arche de racines, à une abscisse fixe du registre
d'art, du côté opposé à la brèche de la percée (`Lieux.XDeLaBreche`) pour ne pas se confondre avec
elle.

Pourquoi là :

- **Les racines** : #74 et #77 parlent d'une souche, de racines, d'une arche ; la Noue est le lieu
  des « racines qui bourgeonnent » (Codex §2). Aucun autre lieu n'a de racines dans le canon.
- **Le trajet de #77** : la troupe part de la berge et « descend vers le refuge par le passage » ;
  c'est un trajet à l'intérieur d'un même lieu, lisible sur un seul écran en portrait.
- **La rencontre des deux peuples de l'acte IV** : les égarés remontés de la fissure et « ceux de
  chez lui », chassés de leur troupe à l'acte I, se rejoignent à la lisière du monde du héros.
- **L'économie** : six creux tenus, le minimum qui montre le mécanisme sans toucher la courbe
  (3.4).
- **#30** : une cavité latérale est un cas concret d'extension horizontale, dans la continuité du
  lieu.

Alternatives (D1) : le premier creux du Gour, juste sous la jonction (7 creux tenus ; l'arche
serait au seuil, ce qui la confond avec la membrane de la cassure) ; l'entrée de la Fosse, là où
arrivent les égarés (31 creux tenus ; fidèle au GDD §6.2, mais trois lieux sautés à chaque vie,
une refonte de la courbe, et pas de racines à cette profondeur).

### 4.3 Qui habite le refuge

Dans cette tranche, les **égarés sont des habitants, pas une tribu** : faune d'ambiance du refuge,
projetée depuis `Amenagements` (découvert → un égaré passe sous la racine ; réalisé → plusieurs
traversent l'arche), sans production, sans coût, sans fiche dans Tribus. Ils ne préjugent pas du
lot 4 (« des espèces qui coûtent et produisent presque rien ») ni de leur nombre. D6.

---

## 5. L'articulation avec le Souffle

### 5.1 Aujourd'hui

Le Souffle n'achète que des **améliorations de renaissance** (production, séjour, toucher,
reliques). La règle dure du Codex §2 : « le Souffle n'achète jamais de creusement. Il ouvre une
catégorie d'actions séparée — ce qui reste quand tout le reste a régressé. » Le GDD (Annexe B) a
**supprimé** « le refuge comme bâti permanent à achats en Foi », parce que la persistance passait
par le savoir, la densité et le plafond.

### 5.2 Le premier refuge : pas de Souffle

- Le premier refuge est **un jalon du récit** (#73) : il ne se paie pas en Souffle. Le ticket
  réserve le Souffle à « certains relais ultérieurs ».
- Il ne réintroduit pas ce que l'Annexe B a supprimé : ce n'est pas un arbre d'achats, c'est une
  liste finie de lieux écrits ; la **population** régresse toujours (tribus et crans), seule une
  portion de roche fixée par le récit tient.
- Sa monnaie recommandée est **le mana**, ancré sur le coût d'un creux comme les bonus de lieu
  (`PalierDePrix`), valeur `[P]` fixée après essai (D3). Un précédent existe pour un débit au mana
  au résultat permanent : l'offrande (`Offrandes`, compte permanent). Le prix ne baisse par aucune
  technique ni aucun succès (une seule transaction, pas un poste de coût récurrent).

### 5.3 Pour #76 : « stabiliser » n'est pas « creuser »

Ce que la règle dure doit dire pour que #76 soit possible sans la trahir (proposition, section 8) :

- **Creuser** ouvre de la roche ; il se paie en mana, à chaque vie, et régresse.
- **Stabiliser** fait tenir un lieu **déjà ouvert**, à un emplacement **fixé par le récit**, pour
  toutes les vies suivantes. Il n'ouvre rien, ne baisse aucun coût de creux, ne monte aucune
  production. C'est littéralement « ce qui reste quand tout le reste a régressé ».
- Le Souffle peut payer une stabilisation, **jamais un creux**. Le prix d'une stabilisation se
  fixe sur le trajet qu'elle épargne, mesuré sur une vraie partie arrivée à cette frontière (#58),
  et se compare à ce que la même quantité de Souffle achète en améliorations : un relais ne doit pas
  devenir le seul achat raisonnable.
- Le modèle de la section 2 sert tel quel : `PrixDAmenagement` porte la monnaie, `CreuxTenus` le
  point de réveil, `PointDeReveil` prend le plus profond.

Aucun seuil ni prix n'est fixé ici.

---

## 6. Ce que l'écran montre

Intentions seulement ; la DA valide les dessins.

### 6.1 L'arche, deux états reconnaissables (#74)

| État d'état | Ce qu'on voit | Ce qu'on peut faire |
|---|---|---|
| non découvert | la souche et ses racines, comme aujourd'hui : **aucun indice** (pas de repère de prochaine découverte, #71) | rien |
| **avant** — découvert | la même silhouette d'arche, une racine fendue retombée dans le courant, l'ouverture affaissée ; un égaré passe dessous | toucher l'arche ouvre la proposition |
| **après** — réalisé | la même arche, tenue par des racines entrelacées ; les égarés la traversent ; une lueur de Sève en éclair à la réalisation seulement (« une tribu brille en éclair, jamais en continu ») | toucher l'arche rappelle ce qu'elle tient (aucun bouton) |

La **silhouette** de l'arche est la même dans les deux états, pour que #78 puisse la graver et que
le joueur la reconnaisse. La différence se lit **sur une image fixe** : forme de l'ouverture, et
présence ou non d'habitants qui la traversent.

### 6.2 La proposition, dans le contexte du lieu

- Une fiche courte, ouverte depuis l'arche ou depuis la fiche de la Noue (Explorer) : ce que les
  habitants montrent (une phrase de narrateur, PROVISOIRE), **l'effet en clair** (« À ta prochaine
  renaissance, tu te réveilleras ici, et la Noue restera ouverte au-dessus de toi. Plus bas, tout
  se refermera. »), le prix réel, un bouton **Aménager** et sa raison d'indisponibilité.
- **Pas** de badge permanent, de compteur, de projection avant/après sur la mare, ni de nouvelle
  entrée de dock. Le bouton « Creuser plus bas » et son coût ne changent pas (#71).
- Une annonce à la découverte, une à la réalisation ; intégrées au bilan d'absence sans doublon.

### 6.3 L'œuf et le renouveau

- Page de préparation (#58) : dans les acquis, une ligne seulement si le refuge est réalisé
  (« Le refuge tient : tu te réveilleras sous les racines. ») ; dans les pertes, « Plus bas que le
  refuge, tout se referme. » À la toute première renaissance après réalisation, la ligne est mise
  en avant une fois.
- Renouveau (#44) : l'œuf est placé sous l'arche ; l'éclosion de l'alevin se fait dans le refuge
  habité. Même transaction unique du noyau, animation consécutive et passable.

### 6.4 Le premier retour à La Noue (#77)

- **Éligible** : refuge réalisé, au moins une renaissance depuis (`NombreDeRenaissances >
  RealiseAuCycle`), scène non consignée.
- **Déclenché** par un retour **volontaire** : la caméra amenée par le joueur (remonter, carte, vue
  d'ensemble) sur la berge, pas le suivi automatique de l'alevin.
- **Joué** : le premier vairon près de la berge, la troupe s'engage sous les racines et descend
  vers l'arche, puis disparaît dans le refuge. Aucun verrou d'entrée ; quitter la berge l'interrompt
  sans la rejouer. Consignée dès qu'elle commence (D7).
- **Ensuite** : le trajet berge → arche rejoint les nages ordinaires des vairons (rare, aléa visuel
  semé, sans effet).
- Sur l'écran, la troupe s'appelle **le Chœur** ou « les vairons », jamais « le banc » (section 8).

### 6.5 Mouvement réduit et portrait

- Mouvement réduit : arche et égarés **posés** (pas de traversée animée), l'état se lit par la
  disposition ; la scène de #77 devient une composition fixe — les vairons alignés de la berge vers
  l'arche — le temps d'un regard, puis l'état ordinaire.
- Portrait : l'arche entre dans le cadrage « lieu » du dernier creux sans pan obligatoire ; le
  trajet de #77 tient dans la vue d'ensemble.

---

## 7. Les tests à écrire

### 7.1 Noyau (EditMode)

- **`AmenagementsTests` — registre** : ids uniques et stables ; `Lieu`/`Palier` cohérents
  (`Assises.DuPalier(Palier).Id == Lieu`) ; `CreuxTenus ∈ {0, Palier + 1}` ; déclencheur parmi ceux
  qui ne redescendent pas ; aucun effet de production (aucun `TermeDeFormule` de production n'est
  touché — `CanonTests`).
- **Découverte** : rien avant le chapitre ; découverte dans le pas où il s'ouvre, avec
  `DecouvertAuCycle` juste ; même résultat en un pas de 8 h ou en 480 pas de 60 s ; `Verifier` rend
  la même référence quand rien ne s'ouvre ; jamais de réalisation implicite.
- **Aménager** : refus (même référence) si inconnu, non découvert, site fermé dans cette vie, prix
  non payable, déjà réalisé ; succès : débit exact, `RealiseAuCycle` juste, Souffle et compteurs de
  technique intacts ; deux appels successifs → un seul débit.
- **Renaître sans refuge** : chaîne sérialisée identique à celle d'avant le changement (garde de
  parité).
- **Renaître avec refuge** : une assertion par ligne du tableau 3.2 ; `PaliersOuverts == 6` ;
  Souffle gagné, densités, contenance et couches **égaux** à ceux d'une renaissance sans refuge à
  partir du même état ; expédition annulée sans versement ; reliques gardées selon la règle actuelle.
- **Deuxième renaissance** : toujours 6, aucune entrée modifiée, aucun débit.
- **Vie moins profonde que le refuge** (renaître à 3 creux) → réveil à 6 (D5).
- **`LimiteDeContenu`** inférieure au point de réveil → bornée.
- **Persistance** : aller-retour exact ; save sans la clé → table vide puis découverte au premier
  pas si le chapitre est ouvert ; id inconnu ignoré ; entrée réalisée sans date de découverte
  normalisée ; ordre du registre quel que soit l'ordre du fichier ; `DeterminismeTests` étendus.
- **Récit** (si D8) : le chapitre s'ouvre à la réalisation, une fois, dans l'ordre du registre.
- **Lexique** : les nouveaux textes ne contiennent aucun mot mort ni interdit à l'écran (`palier`,
  `assise`, `couche`, `zone`, `étage`, `banc`…).
- **Scènes** (D7) : `ConsignerUneScene` idempotent ; aller-retour de save.

### 7.2 Projections du jeu (EditMode)

- État de l'arche (`ordinaire` / `cede` / `tenue`) en fonction de l'état ; nombre d'égarés posés.
- Éligibilité de la scène #77 : avant fondation, après fondation sans renaissance, après
  renaissance, déjà consignée.
- Lignes de la page de l'œuf : absentes sans refuge, présentes avec.
- Position de réveil de l'alevin et cible de « Revenir au fond ».

### 7.3 Jeu (PlayMode)

- **`RefugeJouableTests`** : save fixture au-delà de la Fosse → annonce, arche « avant » en
  visitant le bas de la Noue ; toucher → fiche → Aménager (double appui) → un seul débit, arche
  « après » ; rechargement → toujours réalisée, solde inchangé ; renaître → réveil dans le refuge,
  berge visitable, creux plus bas fermés ; deuxième renaissance → idem.
- **Save antérieure** (fixture versionnée d'avant le changement) : se charge, proposition
  découverte, rien de réalisé.
- **Premier retour** : avant fondation → aucune scène ; après réveil, remonter à la berge → la scène
  se joue une fois ; rechargement → pas rejouée ; deuxième visite → nage ordinaire.
- **Mouvement réduit** et **portrait** : captures de contrôle des deux états de l'arche et de la
  composition fixe de #77 (`CapturesDeControle`).

---

## 8. Ce qu'il faudrait changer au Codex et au GDD (propositions, non appliquées)

### 8.1 Codex

**§2, « Les deux énergies », règle dure** — remplacer le paragraphe par :

> **Règle dure, qui ne se négocie pas** : le Souffle n'achète jamais de creusement. Il n'ouvre pas
> de roche et ne rend aucun creux moins cher. Il ouvre une catégorie d'actions séparée — ce qui
> reste quand tout le reste a régressé : ce qu'il est (les améliorations de renaissance), et, à des
> endroits que le récit a fixés, **ce qui tient**.

(La seconde moitié n'est à écrire qu'avec la décision de #76 ; pour cette tranche, la première
phrase suffit et rien ne change.)

**§4, acte III** — après « *Tout ce qu'il a bâti régresse.* », ajouter :

> Pour l'instant.

**§4, acte IV** — après « Personne n'occupait cette place. **C'est de là que lui vient sa
légitimité — pas de sa puissance.** », ajouter :

> Le refuge est la première chose qu'il bâtit et qui ne régresse pas. Sous les racines, au pied de
> la Noue, une arche que les égarés traversaient a cédé ; il la fait tenir. À la renaissance
> suivante, les galeries se referment comme toujours, plus bas — mais pas celles que l'arche tient,
> et c'est là qu'il se réveille. *La roche ne se souvient pas des galeries. Les racines, si.*

**§5, nouvelle table « Les aménagements »** (après « L'arbre de technique ») :

| Fiction | Écran | Code |
|---|---|---|
| Un lieu que le récit a écrit, proposé par un peuple, réalisé par le héros quand il le choisit | **un aménagement** | `Amenagement`, `Amenagements` |
| Le réaliser | **Aménager** | `Amenager()` |
| Le premier, sous les racines | **le refuge** | `refuge-sous-les-racines` |
| Où il se réveille, en dessous duquel tout se referme | **jamais nommé** — « sous les racines », « le refuge » | `PointDeReveil` |
| Les creux que l'aménagement tient | **jamais nommé** | `CreuxTenus` |

> Un aménagement ne monte jamais la production et ne baisse aucun coût. Il est acquis une fois, ne
> se perd pas et ne se rachète pas. Le premier se paie en mana ; aucun ne se paie en Souffle tant
> que la règle dure n'a pas été amendée.

**§5, « Les cinq achats »** — ajouter une sixième ligne, ou une phrase sous la table : « Aménager,
payé une fois en mana, ne se perd pas : c'est la seule exception, et elle tient au récit. »

**§5, mots morts** — préciser l'entrée existante : « `banc` (comme champ d'état, et à l'écran pour
une tribu : on dit la troupe, ou son nom) ».

**§5 ou §4 — collision à lever avant #76** : « **le relais** » désigne déjà l'événement de l'acte
VIII (`chapitre-le-relais`, `OFFRANDES_POUR_LE_RELAIS`). Le lieu de #76 doit porter un autre mot à
l'écran et dans le code (proposition : **la halte**, `halte-des-eaux-salees`).

**Journal** : « v1.7 — 2026-12-xx. L'acte IV gagne le refuge, première chose bâtie qui tient
pendant une renaissance. Nouvelle table des aménagements. La règle dure du Souffle est précisée
(n'ouvre pas de roche). Aucun identifiant existant ni aucune sauvegarde ne change ; une clé
optionnelle s'ajoute. »

### 8.2 GDD

**§1.3, pilier « Ce qu'il est persiste, ce qu'il a bâti régresse »** — ajouter à la conséquence
mécanique : « Exception unique et écrite : les aménagements du récit (Codex §5) tiennent la roche
qu'ils occupent, jamais la population. »

**§4.1 et §6.4, le puits « Aménager »** — le mot nomme aujourd'hui un puits de redescente jamais
construit (et dépassé par le noyau v1.0, PRESEANCE). Proposition : le renommer **« Rendre
habitable »** dans le GDD, et noter : « Le verbe *Aménager* appartient désormais aux aménagements
permanents du récit (Codex §5). »

**§11.1** — remplacer « Ce qui régresse : la roche et la population. Rien d'autre. » par :

> Ce qui régresse : la roche et la population. Rien d'autre — sauf la roche qu'un aménagement du
> récit tient, et elle seule. La population, elle, régresse toujours : sous le refuge aussi, il
> faut reconvaincre.

**Annexe B, ligne « Le refuge comme bâti permanent à achats en Foi — Supprimé »** — ajouter au
motif : « Rouvert sous une autre forme le 2026-12-xx (#73) : non un arbre d'achats, mais une liste
finie de lieux écrits ; le premier payé en mana ; la population n'y persiste pas ; le Souffle ne
paie qu'une stabilisation, jamais un creux, sous réserve de #76. »

**§7.4, les égarés** — ajouter : « Avant le lot 4, ils paraissent comme habitants du refuge, sans
production ni coût. »

**Annexe D** — ouvrir une question : « P30 — Prix et seuils des aménagements, et part du Souffle
dans les stabilisations (#73, #76). À fixer après essai sur une vraie partie (#58). »

**Journal** : « v2.5 — Le refuge permanent (#73) : exception écrite à la régression de la roche ;
le verbe Aménager change de sens. »

---

## 9. Décisions de l'auteur

| # | Question | Recommandation | Alternatives |
|---|---|---|---|
| **D1** | Où est le refuge ? | **Au pied de la Noue**, cavité latérale du dernier creux, sous la souche ; 6 creux tenus | Premier creux du Gour (7 tenus ; l'arche se confond avec la membrane de la cassure) · Entrée de la Fosse (31 tenus ; fidèle au GDD §6.2, refonte de la courbe, pas de racines) |
| **D2** | Qu'est-ce qui révèle la proposition ? | **L'ouverture de `chapitre-un-endroit`**, lue par un `QuoiDeclencheur.Chapitre` en queue | `chapitre-la-fissure` (plus tôt) · `ProfondeurMax ≥ 37` en dur · attendre les égarés du lot 4 |
| **D3** | Combien, et en quoi ? | **Mana, une fois**, ancré sur le coût d'un creux comme un bonus de lieu ; valeur `[P]` après essai | Gratuit (pur jalon de récit ; mais alors « jamais débité deux fois » n'a plus d'objet) · Souffle (contredit #73 et la règle dure actuelle) · « la mare pleine » (empiète sur le geste de l'acte VII, *Donner*) |
| **D4** | Que tient le refuge ? | **Seulement la roche** au-dessus de lui ; tribus, crans, bonus de lieu régressent | Garder aussi les tribus de la Noue (contredit « il faudra reconvaincre ») · garder les bonus de la Noue (mana devenu permanent) |
| **D5** | Réveil au refuge même si la dernière vie a été moins profonde ? | **Oui** : le refuge est bâti, il ne dépend pas de la descente | Réveil à `min(PointDeReveil, PaliersOuverts de la vie)` (plus « physique », moins lisible) |
| **D6** | Les égarés dans cette tranche | **Habitants d'ambiance**, sans production ni fiche | Attendre le lot 4 et livrer le refuge vide (perd « habité ») · en faire une tribu tout de suite (hors périmètre) |
| **D7** | Où consigner la scène de #77 ? | **Dans l'état permanent** (`ScenesJouees`), par un geste idempotent du noyau : la save, l'export et les secours ne transportent que `EtatJeu` | Un fichier ou une clé propre au jeu (se désynchronise à l'import/export) · ne rien consigner (rejouée au rechargement, contraire à #77) |
| **D8** | Un chapitre de récit à la réalisation ? | **Oui, un** (acte IV, en queue : « L'arche tient », PROVISOIRE), déclenché par un `QuoiDeclencheur.AmenagementsRealises` | Aucun (l'annonce suffit) · deux (réalisation, puis premier réveil) |
| **D9** | Les mots | **Aménager** (verbe), **un aménagement**, **le refuge** ; « la troupe » ou « le Chœur » au lieu de « banc » ; **la halte** au lieu de « relais » pour #76 | Un verbe propre à l'arche (« Faire tenir l'arche ») · garder « relais » en distinguant par le contexte (collision avec l'acte VIII) |
| **D10** | Le Souffle peut-il payer une stabilisation (#76) ? | **Oui, sous la règle « stabiliser n'est pas creuser »** (5.3), à inscrire au Codex **avec** #76, pas avant | Jamais de Souffle : les haltes se paient en mana · ou en offrande |
| **D11** | Le simulateur réalise-t-il le refuge ? | **Pas dans cette tranche** ; parité inchangée. À ajouter avec la mesure de #76 | L'ajouter tout de suite et régénérer les références (effet attendu négligeable, coût de régénération réel) |
| **D12** | Nouvelle version de save ? | **Non** : clé optionnelle, comme `chapitres` et `offrandes` | Passer en v3 avec une migration vide (trace explicite, aucun gain fonctionnel) |
| **D13** | Quel peuple propose ? | **Les égarés** (premier peuple du refuge, Codex §3) ; le vairon n'intervient qu'en #77 | Une tribu de la Noue (le Chœur) · aucun peuple nommé, l'arche seule |
| **D14** | Textes | Annonces, fiche et chapitre **PROVISOIRES**, dans `Textes.cs`, à valider | — |

## Hors de cette tranche

L'abri des départs (#75), la halte des eaux salées et tout achat en Souffle (#76), l'alcôve et
l'écaille gravée (#78), les égarés comme espèces (lot 4), tout autre site, la politique du
simulateur, tout prix ou seuil chiffré.
