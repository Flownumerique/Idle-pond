# Le premier refuge permanent — design

Date : 2026-12-09. Statut : **décidé par l'auteur le 2026-12-09** (D1 à D14, section 9) ; plan
de la première tranche, prêt à implémenter. Tickets de la tranche : #73 (épopée), #74 (le refuge
sous les racines, première renaissance permanente), #77 (premier retour à La Noue). Hors de la
tranche, chacun en **arbitrage séparé** : #75 (abri des départs), #76 (halte des eaux salées),
#78 (alcôve des Carapaces, acte VIII). Liens : #30 (élargissement de la Noue), #43, #44, #58, #71.

Ce document ne contient pas de code. Le canon a été aligné **avant** l'implémentation, comme
l'exige l'auteur : Codex v1.7 (acte III, acte IV, §2 règle dure, §5 « Les aménagements »), GDD
(amendement du 2026-12-09 : §1.3, §4.1, §7.4, §11.1, Annexe B, P30), noyau v1.0 §3.1 (amendé).
La section 8 récapitule ces changements ; en cas d'écart, la préséance de `docs/PRESEANCE.md`
s'applique (le Codex pour la fiction et le lexique, le noyau et ses amendements pour la
mécanique).

## Intention

Jusqu'ici, la renaissance fait tout régresser sauf l'être : « *Le monde se souvient de la densité.
La roche ne se souvient pas des galeries.* » (Codex §4, acte III). L'acte IV fait du héros un
**fondateur**. La tranche rend ce changement d'état **jouable une fois, à un seul endroit** : un
lieu bâti dans une vie tient pendant la renaissance, et le héros s'y réveille. Le refuge est une
**exception volontaire** à l'ancienne règle de régression, et **le début d'une civilisation
durable** : il reste reconnaissable, habité et visuellement développé d'une vie à l'autre — la
renaissance ne doit jamais donner l'impression qu'on a seulement conservé quelques mètres de
galerie vide.

### La civilisation durable : quatre choses distinctes

| Couche | Ce que c'est dans la tranche | À la renaissance | Ce qui la pilote |
|---|---|---|---|
| **Les aménagements permanents** | le refuge : l'arche tenue, la cavité aménagée, les six creux de la Noue qu'il tient | **restent**, toujours visibles et accessibles | `EtatPermanent.Amenagements` seulement |
| **Les habitants d'ambiance** | les égarés qui vivent au refuge, sans production ni coût | **restent** | `EtatPermanent` seulement (D6) |
| **Les tribus et achats économiques de la vie** | tribus ralliées, crans, bonus de lieu, techniques payées en mana — y compris ceux de la Noue | **régressent** : il faut reconvaincre, même sous le refuge | `EtatCycle` |
| **Les profondeurs instables** | tout creux plus bas que le refuge | **se referment** comme avant | `PointDeReveil` |

Règle d'affichage qui en découle : **l'apparence du refuge ne dépend que de l'état permanent**,
jamais d'un rang, d'une tribu ou d'un bonus de la vie courante. La Noue autour peut revenir à son
état « naturel » de #30 après une renaissance ; le refuge, lui, reste bâti et habité.

Trois règles encadrent tout ce qui suit :

- **Les peuples proposent, le joueur décide quand, le récit fixe le reste** — l'emplacement,
  l'apparence, l'effet. Aucun placement libre, aucune construction ouverte, aucune monnaie nouvelle.
- **Un seul site, une seule exception.** Les futurs sites permanents (#75, #76, #78) feront chacun
  l'objet d'un arbitrage séparé.
- **Sans refuge réalisé, la renaissance est exactement celle d'aujourd'hui.** C'est ce qui garde la
  parité intacte.

---

## 1. Ce que le joueur vit

Cinq temps, rattachés à l'acte IV du Codex et au chapitre `chapitre-un-endroit` (« Un endroit »,
`Noyau/Donnees/Chapitres.cs`, acte 4, `ProfondeurMax >= 37` ; texte dans `Textes.cs`).

| Temps | Ce qui se passe | Ce que le joueur voit | Décisions |
|---|---|---|---|
| **Découverte** | Le chapitre « Un endroit » s'ouvre. Dans la même fin de pas, la proposition du refuge devient connue. | Une annonce d'une ligne (PROVISOIRE : « Sous les racines, une arche a cédé. »), au présent comme au retour d'absence. Au dernier creux de la Noue, dans la cavité latérale sous les racines, une racine fendue retombe dans le courant ; un égaré passe dessous. | D2, D14 |
| **Proposition** | Les **égarés** la portent par leurs **gestes** — aucun dialogue avant l'acte VIII. Elle reste ouverte, sans délai ni pression. | Les égarés tournent autour de l'arche affaissée, y reviennent, y déposent une brindille (gestes PROVISOIRES, la DA valide). Toucher l'arche ouvre une fiche courte : ce que l'aménagement fera, son prix, un bouton **Aménager**. La même entrée existe dans la fiche de la Noue (Explorer). Rien de permanent sur l'écran de la mare (#71). | D13, D6 |
| **Réalisation** | Le joueur paie **une fois**, en mana, quand il le décide. Le refuge est acquis pour toujours. | L'arche change d'état : des racines entrelacées tiennent l'ouverture, la cavité s'aménage ; les égarés la traversent. Un **chapitre supplémentaire** s'écrit. | D3, D8 |
| **Renaissance dans le refuge** | À chaque renaissance suivante, les six creux de la Noue restent ouverts ; plus bas, tout se referme. Le héros se réveille **toujours au refuge**, quelle qu'ait été la profondeur de la vie. | Le renouveau (#44) se joue sous l'arche ; la main revient à l'alevin dans le refuge habité. Les tribus sont à reconvaincre. | D4, D5 |
| **Premier retour à La Noue** (#77) | Au premier retour volontaire à la berge après ce réveil, le premier vairon y est ; la troupe s'engage sous les racines et descend vers l'arche. **Une fois**, consignée dans l'état permanent. | La scène ne bloque rien : on peut regarder ou continuer. | D7 |

**Ce que la tranche ne promet pas** : ni que le refuge rende la remontée sensiblement plus rapide
(3.4), ni que les égarés produisent (D6), ni aucun autre site.

---

## 2. Le modèle d'état

### 2.1 Le registre (contenu pur)

Nouveau registre `Noyau/Donnees/Amenagements.cs`, sur le modèle de `Chapitres.cs` : identifiants
figés, nouvelles entrées en queue, textes dans `Textes.cs`. **Une seule entrée** dans cette
tranche.

```
Amenagement(
    string Id,                         // "refuge-sous-les-racines" — entre dans les saves, figé
    int Acte,                          // 4
    string Lieu,                       // "noue" (D1)
    int Palier,                        // 5 : index du dernier creux de la Noue
    DeclencheurDeSucces Decouverte,    // (QuoiDeclencheur.Chapitre, Espece: "chapitre-un-endroit") (D2)
    int CreuxTenus,                    // 6 (= Palier + 1)
    PrixDAmenagement Prix)             // (Monnaie.Mana, PalierDAncrage, Facteur) — valeur [P] (D3)

PrixDAmenagement(MonnaieDAmenagement Monnaie, int PalierDAncrage, double Facteur)
    // prix = Facteur × Economie.CoutBaseDuPalier(PalierDAncrage) ; aucun levier (technique,
    // succès, bonus) ne le baisse. MonnaieDAmenagement = { Mana } dans cette tranche.
```

- `CreuxTenus` vaut `Palier + 1` pour un refuge ; 0 est réservé à un futur aménagement qui ne
  tient aucun creux (arbitrage séparé, #75).
- **Déclencheur (D2)** : `QuoiDeclencheur.Chapitre` est ajouté **en queue** de l'énumération
  (`Noyau/Types.cs`, après `Offrandes`) ; `Espece` porte l'id du chapitre. `RegleDesSucces.EstAtteint`
  le lit comme « ce chapitre est dans `Permanent.Chapitres` » — un seuil qui ne redescend pas.
  Suivre le chapitre plutôt que le nombre 37 garde la découverte alignée si le seuil `[P]` du
  chapitre bouge. Aucun succès n'utilise ce déclencheur (test de registre).
- Le noyau ne porte **aucun** texte ni coordonnée d'écran : la position de la cavité et de l'arche
  vit dans `Jeu/Scene/RegistreDArt.cs`, dans le repère du décor élargi de #30 (section 6.6).

### 2.2 L'état permanent (D12, D7)

Deux champs **optionnels**, ajoutés **en dernier** dans `EtatPermanent` (après `Offrandes`), sur
le précédent de `Chapitres` (2026-12-01) et `Offrandes` (2026-12-02) :

```
IReadOnlyDictionary<string, EntreeDAmenagement> Amenagements = null   // null lu comme vide
IReadOnlyList<string> ScenesJouees = null                              // null lu comme vide (D7)

EntreeDAmenagement(int DecouvertAuCycle, int? RealiseAuCycle)
```

| Champ | Sens | Défaut |
|---|---|---|
| clé de `Amenagements` | l'id du registre ; table reconstruite **dans l'ordre du registre** (déterminisme de la chaîne de save, comme `Chapitres`) | — |
| `DecouvertAuCycle` | `NombreDeRenaissances` quand la proposition est devenue connue | — |
| `RealiseAuCycle` | `NombreDeRenaissances` à la réalisation ; `null` tant que la proposition est ouverte | `null` |
| `ScenesJouees` | ids des mises en scène uniques déjà jouées, dans l'ordre d'un petit registre `Scenes` (une entrée : `premier-retour-a-la-noue`) | vide |

Des numéros de vie plutôt que des booléens : #77 doit savoir si une renaissance a eu lieu depuis
la réalisation (`NombreDeRenaissances > RealiseAuCycle`), et le Carnet peut dater l'événement.
(Un futur aménagement qui dépendrait de l'ordre de deux événements, comme #78 à l'acte VIII,
trouvera la date ici ; ce n'est pas un besoin de la tranche.)

**Ce qui n'est pas stocké, mais déduit** — un seul endroit calcule où l'on se réveille :

```
Refuges.PointDeReveil(etat) =
    min( LimiteDeContenu,
         max( PALIERS_OUVERTS_AU_DEPART,
              max(CreuxTenus des aménagements réalisés) ) )
```

### 2.3 Les gestes du noyau

| Geste | Où | Contrat |
|---|---|---|
| Découvrir | `Refuges.Verifier(etat)`, appelé dans `Reducteur.Verifier` **après** `Recit.Verifier` (il lit le chapitre ouvert dans le même pas) | Ajoute l'entrée `Decouvert` des aménagements dont le seuil est atteint. Rend **la même référence** si rien ne s'ouvre. Indépendant de la taille du pas. Ne réalise jamais rien. |
| Aménager | `Reducteur.Amenager(etat, id)` | Refusé — **même référence** — si l'id est inconnu, non découvert, déjà réalisé, si le site n'est pas ouvert dans cette vie (`Cycle.PaliersOuverts <= Palier`), ou si le prix n'est pas payable. Sinon, **dans un seul `with`** : débit du mana, `RealiseAuCycle = NombreDeRenaissances`. Aucun compteur de technique crédité, aucun effet de production, Souffle intact. |
| Renaître | `Renaissance.RenaitreSansApprendre`, modifié (section 3) | `PaliersOuverts = PointDeReveil(état d'avant)` au lieu de `PALIERS_OUVERTS_AU_DEPART`. Rien d'autre ne change. |
| Consigner une scène (D7) | `Reducteur.ConsignerUneScene(etat, id)` | Idempotent : même référence si déjà consignée ou id inconnu. Aucun effet économique. |

Côté jeu : `Partie.Amenager(id)` et `Partie.ConsignerUneScene(id)` passent par le même chemin
d'application que les autres gestes, qui ne publie un événement (`RefugeAmenage`) et ne sauvegarde
que si l'état a changé.

### 2.4 « Acquis une seule fois, jamais débité deux fois »

- La garde est **dans le noyau** : un second `Amenager` sur un id réalisé rend la même référence,
  donc aucun débit. Double appui, rafale, rechargement entre l'appui et la sauvegarde ne peuvent
  rien payer deux fois.
- Débit et `RealiseAuCycle` sont dans la même transition : aucun état sauvegardable « payé mais non
  réalisé » ni « réalisé mais non payé ».
- La renaissance ne débite rien et ne retire rien de la table.

### 2.5 La sauvegarde et les saves d'avant (D12)

- Écrite sous `permanent.amenagements` :
  `{ "refuge-sous-les-racines": { "decouvertAuCycle": 7, "realiseAuCycle": 9 } }`
  (`realiseAuCycle` absent tant que la proposition est ouverte), et `permanent.scenesJouees` :
  liste de textes.
- **`VERSION_SAVE` reste 2**, aucune entrée dans `MIGRATIONS` : clés optionnelles, aucun champ
  existant ne change de sens (noyau §8.3). Si un test montre qu'une clé optionnelle ne suffit pas
  (aller-retour inexact, import refusé), on s'arrête et on revient vers l'auteur avant de passer en
  v3 — c'est la condition de D12.
- **Clé absente** (toute save antérieure) : tables vides. Au premier pas, `Refuges.Verifier`
  découvre ce que la partie a déjà mérité (un joueur dont le chapitre est ouvert voit la
  proposition dès le chargement). **Rien n'est jamais réalisé par migration.**
- **Lecture défensive** : id inconnu ignoré ; entrée réalisée sans `decouvertAuCycle` lue comme
  découverte au même cycle ; `realiseAuCycle` négatif ou non entier ignoré ; scène inconnue
  ignorée ; doublons retirés ; ordre du registre quel que soit l'ordre du fichier.
- Une vie en cours dans une vieille save garde ses `PaliersOuverts` : le refuge n'agit qu'à la
  renaissance.
- Export/import (`IDLEPOND1:`) et copies de secours transportent les clés sans changement de format.

---

## 3. La renaissance avec refuge (D4, D5)

### 3.1 Ce que le code fait aujourd'hui

`Renaissance.RenaitreSansApprendre` remplace le cycle par un cycle initial (`PaliersOuverts:
PALIERS_OUVERTS_AU_DEPART`, les reliques gardées mises à part) et met à jour le permanent.
`Technique.Apprendre(…, Renaissance)` suit.

### 3.2 Ce qui reste, ce qui est réinitialisé

« Avec refuge » ne diffère d'« aujourd'hui » que sur **une seule ligne** : `PaliersOuverts`.

| Élément d'état | Aujourd'hui | Avec refuge réalisé |
|---|---|---|
| **Cycle** | | |
| `PaliersOuverts` (les creux ouverts) | `PALIERS_OUVERTS_AU_DEPART` (1) | **`PointDeReveil`** : 6, toute la Noue ; plus bas, tout se referme |
| `ManaCourant` | `MANA_A_LA_SORTIE_DE_L_OEUF` ; l'ancien expire vers l'ambiant | inchangé |
| `Especes` (tribus et crans) | vide : il faut reconvaincre | **inchangé — réinitialisé**, même sous le refuge |
| `ProductionPicParSeconde`, `DureeSecondes`, `AcquisDeSejour` | 0 | inchangé |
| `NiveauDuHeros` | `NIVEAU_DU_HEROS_AU_DEPART` | inchangé |
| `Bonus` (bonus de lieu et techniques payés en mana) | vide | **inchangé — réinitialisé**, y compris ceux de la Noue |
| `CreuxDemandes` | 0 | inchangé |
| `Expedition` | annulée, ne verse rien | inchangé |
| `Reliques` | celles que le joueur garde, dans la limite de `ReliquesGardables` | inchangé |
| **Permanent** | | |
| `Densites` | gain sur les creux ouverts **à la fin** de la vie | inchangé (lit la vie qui s'achève) |
| `Souffle` | + `GainDeSoufflePrevu` | inchangé |
| `ContenanceMana` | `ContenanceAFixer` | inchangé |
| `Couches` (marques) | marques des lieux atteints dans la vie | inchangé |
| `ProfondeurMaxAtteinte` | max conservé | inchangé |
| `NombreDeRenaissances`, compteur Renaissance | +1 | inchangé |
| `NoeudsTechnique`, `Succes`, `Chapitres`, `Offrandes`, `ReliquesTrouvees`, `EspecesAyantAtteintCent`, `AmeliorationsDeRenaissance`, `ManaAmbiant` | conservés / mis à jour comme aujourd'hui | inchangés |
| `Amenagements`, `ScenesJouees` (nouveaux) | — | conservés, jamais débités de nouveau |
| **Télémétrie** | une `MesureDeCycle` de plus | inchangé |

### 3.3 Les profondeurs instables

- **Stable** : un creux d'index `< PointDeReveil`. Il reste ouvert.
- **Instable** : tout creux d'index `>= PointDeReveil`. Il se referme comme aujourd'hui.
- **Réveil au refuge même si la vie a été moins profonde** (D5) : le refuge est bâti, il ne dépend
  pas de la dernière descente.
- `PointDeReveil` est borné par `LimiteDeContenu`.
- Aucune profondeur « partiellement tenue » : au-dessus de l'arche tout tient, plus bas tout se
  referme.

### 3.4 Ce que la ligne change, en vrai (et pourquoi c'est petit)

La nouvelle vie commence avec six creux au lieu d'un. Effets attendus, tous à **mesurer** (5.3) :

- les cinq creux de la Noue ne se repaient pas (le poste le moins cher de la partie) ;
- `MultiplicateurDeProfondeur` part du creux 5 au lieu de 0, et l'ambiant lit la densité de six
  creux : un peu plus de mana dans les premières minutes ;
- la maîtrise de la Noue vaut 6 dès le réveil : ses bonus de lieu sont **proposés** tout de suite
  (toujours payés en mana et perdus à la renaissance) ;
- le compteur de technique « Creusement » n'est plus crédité de ces cinq creux.

**Ce qui ne change pas** : la percée vers le Gour exige toujours les tribus de la Noue ralliées
(`Economie.TribusARallierPourPercer`) ; Souffle, densité, contenance et marques ne bougent pas.

### 3.5 L'accès à la mare de départ

Rien n'est à construire dans le noyau. Le jeu :

- place l'alevin **au refuge** (cavité du creux 6) au réveil, et « Revenir au fond » ramène là ;
- laisse la berge et les creux 1 à 5 visitables par les gestes existants (remonter, vue
  d'ensemble, carte — `Jeu/UI/Visite.cs`) ; ce trajet est celui que #77 met en scène ;
- montre plus bas la roche refermée comme aujourd'hui (aucune galerie fantôme).

### 3.6 Parité et simulateur (D11)

- Sans aménagement réalisé, `Renaitre` rend **un état sérialisé identique octet pour octet** à
  celui d'aujourd'hui (test). `PariteTests` et `PariteHorsLigneTests` ne changent pas ; aucune
  référence (`parties.json`, `donnees.json`) n'est régénérée.
- Le simulateur **n'intègre pas** le refuge aux parties de référence dans cette tranche : la
  politique par défaut ne l'aménage jamais. Seule la mesure de prix (5.3) l'active, à la demande.

---

## 4. La découverte, la proposition et l'emplacement

### 4.1 Le déclencheur (D2)

L'ouverture de `chapitre-un-endroit` (acte IV ; « tu bâtiras un endroit où l'être ne coûte pas la
vie », au « tu » depuis le 2026-12-10). Lue par `QuoiDeclencheur.Chapitre` (2.1). Conséquences : rien avant ce chapitre ; la
découverte arrive dans le même pas que lui ; un joueur qui charge une save où le chapitre est déjà
ouvert voit la proposition au premier pas.

### 4.2 La proposition par les égarés (D13, D6)

Le noyau ne connaît pas les égarés (BACKEND lot 4 non fait) : dans cette tranche, ils sont une
**projection du jeu** depuis `Amenagements` — faune d'ambiance du refuge, sans production, sans
coût, sans fiche dans Tribus. Ils ne préjugent pas du lot 4.

| État | Ce que font les égarés (PROVISOIRE, la DA valide) |
|---|---|
| découvert, non réalisé | un, puis deux égarés vont et viennent sous l'arche affaissée, s'arrêtent devant la racine fendue, y reviennent : **le geste est la proposition** |
| réalisé | plusieurs égarés traversent l'arche tenue et s'installent dans la cavité aménagée |

**Précisé par l'auteur le 2026-12-10 (#133).** Trois habitants, noms de travail jamais affichés
(`docs/etudes/2026-12-10-egares-d-ambiance.md`, prototypes dans
`docs/da/travail/2026-12-10-egares/`) : le *Lobé* découvre et fréquente la cavité (le « un ») ; la
*Feuille* le rejoint peu à peu (le « puis deux ») ; le joueur réalise l'aménagement ; le *Bossu*
vient alors s'installer (le « plusieurs ») ; les renaissances suivantes gardent refuge et
habitants. Leur présence se déduit de l'état réel du refuge (`decouvert`, `realise`), à des
places prédéfinies ; aucun dialogue, aucune production, aucune gestion individuelle, aucune
nouvelle donnée de sauvegarde.
| vies suivantes | ils sont là au réveil, chaque fois ; leur nombre et les détails de la cavité ne dépendent que de l'état permanent (par exemple des renaissances depuis la réalisation, borné) — jamais des tribus ou des bonus de la vie |

Aucun mot n'est prononcé : la voix n'a pas de dialogue avant l'acte VIII (Codex §4). La fiche de
la proposition est écrite par le narrateur.

### 4.3 L'emplacement fixe (D1)

**Le dernier creux de la Noue (index 5), dans une cavité latérale sous les racines**, fermée par
une arche, à une abscisse fixe du registre d'art, du côté opposé à la brèche de la percée
(`Lieux.XDeLaBreche`) pour ne pas se confondre avec elle. Raisons : la Noue est le lieu des
racines (Codex §2) ; le trajet de #77 reste à l'intérieur d'un même lieu ; les égarés et « ceux
de chez lui » se rejoignent à la lisière du monde du héros ; six creux tenus montrent le mécanisme
sans toucher la courbe. L'intégration au relief élargi est traitée en 6.6 (#30).

---

## 5. Le prix et le Souffle

### 5.1 Aujourd'hui

Le Souffle n'achète que des améliorations de renaissance. Le GDD (Annexe B) avait **supprimé** « le
refuge comme bâti permanent à achats en Foi ». Le refuge ne le rétablit pas : ce n'est pas un arbre
d'achats, c'est une liste finie de lieux écrits, et la population de la vie régresse toujours.
(GDD amendé le 2026-12-09.)

### 5.2 Le premier refuge : mana, une fois (D3)

- Monnaie : **le mana**, débité **une seule fois**. Précédent d'un débit en mana au résultat
  permanent : l'offrande (`Offrandes`).
- Prix : `Facteur × Economie.CoutBaseDuPalier(PalierDAncrage)`, **fixe** (il ne suit pas la
  profondeur de la vie courante), sans aucune réduction (technique, succès, bonus).
- Valeur **provisoire** pour le développement, à remplacer par la mesure : ancrage sur le creux
  qui ouvre le chapitre, `PalierDAncrage = 37`, `Facteur = 1` — « autant que le dernier creux
  creusé pour arriver là ». Constante unique `[P]` dans `Constantes.cs`, commentée « provisoire,
  mesure 2026-12-xx ».
- **Aucune validation sans mesure documentée** (décisions de l'auteur, §5 « Ordre ») : la valeur
  définitive est fixée après la mesure 5.3 et consignée dans `docs/RESULTATS.md`.

### 5.3 Comment mesurer le prix

Avec les outils existants, sans toucher aux parties de référence :

1. **Un réglage de politique, éteint par défaut.** Ajouter à `Simulateur.Politique` un champ
   `double PartDuManaPourAmenager = 0`, sur le modèle de `PartDuManaPourUnBonus` et
   `PartirEnExpedition` : 0 est la politique historique (le simulateur n'aménage jamais), et c'est
   ce que la parité fige (D11). Au-dessus, à chaque relevé, le simulateur appelle
   `Reducteur.Amenager` dès que le prix est payable et ne dépasse pas cette part du mana courant.
   Un test vérifie que la politique par défaut ne change aucune référence.
2. **Une mesure à la demande**, `Tests/MesureDuRefugeTests.cs`, `[Explicit("mesure, à la
   demande")]`, sur le modèle de `MesureDesBonusTests` : `Simulateur.Simuler(cycles, politique,
   graine, observer)` sur la graine de référence et assez de cycles pour couvrir la découverte
   (vie d'index 5-6 dans la référence, inventaire §2.2) et au moins trois vies après. Elle écrit
   son tableau dans `Logs/mesures/refuge.md`.
3. **Ce qu'elle mesure**, pour chaque candidat `Facteur ∈ {0,1 ; 0,5 ; 1 ; 2 ; 5}` (ancrage 37),
   et pour la partie sans refuge :
   - au moment de la découverte : mana courant, production par seconde, coût du prochain creux ;
   - le **délai de paiement** : secondes de jeu entre la découverte et la réalisation, et la part
     de la vie que ce délai représente ; dans quelle vie le refuge est réalisé ;
   - l'**éviction** : de combien la réalisation retarde le creux suivant de la même vie ;
   - l'**effet sur les vies suivantes**, comparé à la partie sans refuge : durée de vie, profondeur
     de fin de vie, temps pour revenir au Gour, pic de production, Souffle gagné.
4. **Critères proposés à l'auteur** (à confirmer avec la mesure) : le refuge se paie dans la vie de
   la découverte ou la suivante, sans bloquer plus de ~10 % d'une vie ; l'éviction ne dépasse pas
   le temps d'un creux ; l'effet sur les vies suivantes reste petit (de l'ordre de quelques % de
   durée de vie), conformément à 3.4. Le facteur retenu est le plus élevé qui respecte ces trois
   critères.
5. **Confirmation en vraie partie** (#58) : le relevé de télémétrie (`outils/lire_releve.py`) donne
   le mana et le temps réels à l'ouverture d'« Un endroit » ; à comparer avec la mesure avant de
   publier.

### 5.4 Le Souffle (D10)

- Le premier refuge ne se paie **pas** en Souffle.
- **Plus tard**, le Souffle pourra **stabiliser certains territoires** — faire tenir un lieu déjà
  ouvert, à un emplacement fixé par le récit — **jamais creuser directement** : il n'ouvre pas de
  roche et ne baisse aucun coût de creux. C'est inscrit au Codex (§2, règle dure, précisée le
  2026-12-09).
- La première stabilisation (la halte des eaux salées, #76), son geste, son prix et son
  emplacement font l'objet d'un **arbitrage séparé**. Le modèle de la section 2 la recevra sans
  refonte (`PrixDAmenagement.Monnaie`, `CreuxTenus`, `PointDeReveil` prend le plus profond).

---

## 6. Ce que l'écran montre

Intentions ; la DA valide les dessins. Tous les textes sont **PROVISOIRES** (D14), dans
`Textes.cs`, et passent le test de lexique.

### 6.1 L'arche et la cavité (#74)

| État | Ce qu'on voit | Ce qu'on peut faire |
|---|---|---|
| non découvert | la cavité sous les racines, comme le reste du relief : **aucun indice** (pas de repère de prochaine découverte, #71) | rien |
| **avant** — découvert | la même silhouette d'arche, une racine fendue retombée dans le courant, l'ouverture affaissée ; les égarés y font leurs gestes (4.2) | toucher l'arche ouvre la proposition |
| **après** — réalisé | la même arche tenue par des racines entrelacées ; la cavité aménagée et habitée ; une lueur de Sève **en éclair** à la réalisation seulement | toucher l'arche rappelle ce qu'elle tient (aucun bouton) |

**Décision de l'auteur (2026-12-10, reprise de l'arche)** : la différence doit se percevoir
**immédiatement, même sur un petit téléphone, sans connaître les trois états**. Non découverte :
une cavité naturelle, sans signe de construction. Découverte : l'affaissement accentué — une
ouverture plus basse, des racines cassées, une structure inachevée. Construite : une arche plus
haute, des racines tressées plus épaisses, une ouverture dégagée et quelques signes discrets
d'aménagement. On doit sentir que les habitants ont transformé le lieu naturel en refuge, dans
une esthétique **organique** — jamais un bâtiment artificiel. La construction procure une
satisfaction visuelle et matérialise l'investissement, d'autant qu'elle est permanente. (Ce
paragraphe remplace « la silhouette de l'arche est la même dans les deux états ».) Après une renaissance, l'état « après » est
intact : c'est la preuve visible de la civilisation durable.

### 6.2 La proposition

- Une fiche courte, ouverte depuis l'arche ou depuis la fiche de la Noue (Explorer) : ce que les
  égarés montrent (une phrase de narrateur), **l'effet en clair** (« À chaque renaissance, tu te
  réveilleras ici, et la Noue restera ouverte au-dessus de toi. Plus bas, tout se refermera. Les
  tribus, elles, seront à reconvaincre. »), le prix réel, un bouton **Aménager** et sa raison
  d'indisponibilité.
- **Pas** de badge permanent, de compteur, de projection sur la mare, ni d'entrée de dock. Le
  bouton « Creuser plus bas » et son coût ne changent pas (#71).
- Une annonce à la découverte, une à la réalisation ; intégrées au bilan d'absence sans doublon.

### 6.3 Le chapitre supplémentaire (D8)

Un chapitre en queue de `Chapitres.Tous`, acte 4 — id `chapitre-l-arche-tient`, titre PROVISOIRE
« L'arche tient » —, déclenché par un `QuoiDeclencheur.AmenagementsRealises` (seuil 1, ajouté en
queue après `Chapitre`). Il s'ouvre à la fin du pas qui suit la réalisation, une fois, et
s'annonce par l'annonce de chapitre existante (`Partie.ANNONCE_DE_CHAPITRE`). Ses textes ne nomment
ni les Carapaces ni aucun peuple de l'eau.

### 6.4 L'œuf et le renouveau

- Page de préparation (#58) : dans les acquis, une ligne si le refuge est réalisé (« Le refuge
  tient : tu te réveilleras sous les racines. ») ; dans les pertes, « Plus bas que le refuge, tout
  se referme. Les tribus seront à reconvaincre. » À la première renaissance après réalisation, la
  ligne est mise en avant une fois.
- Renouveau (#44) : l'œuf est sous l'arche ; l'éclosion de l'alevin se fait dans le refuge habité.
  Animation consécutive et passable.

### 6.5 Le premier retour à La Noue (#77)

- **Éligible** : refuge réalisé, au moins une renaissance depuis (`NombreDeRenaissances >
  RealiseAuCycle`), scène absente de `ScenesJouees`.
- **Déclenché** par un retour **volontaire** : la caméra amenée par le joueur (remonter, carte, vue
  d'ensemble) sur la berge — pas le suivi automatique de l'alevin.
- **Joué** : le premier vairon près de la berge, la troupe s'engage sous les racines et descend
  vers l'arche, puis disparaît dans le refuge. Aucun verrou ; quitter la berge l'interrompt sans la
  rejouer. **Consignée dès qu'elle commence** (`ConsignerUneScene`, D7).
- **Ensuite** : le trajet berge → arche rejoint les nages ordinaires des vairons (rare, aléa visuel
  semé, sans effet).
- À l'écran, on dit « les vairons » ou le nom de la tribu, pas « le banc ».
- Mouvement réduit : arche et égarés posés, état lisible par la disposition ; la scène devient une
  composition fixe — les vairons alignés de la berge vers l'arche — le temps d'un regard. Portrait :
  l'arche entre dans le cadrage « lieu » du dernier creux ; le trajet tient dans la vue d'ensemble.

### 6.6 Coordination avec l'élargissement de la Noue (#30)

L'auteur fait passer l'élargissement de la Noue (#30, décor de 576 à 756 px, trois états visuels
naturel / développé / épanoui, caméra « de près / le lieu / ensemble ») **avant** le refuge. La
cavité du refuge s'y intègre ainsi :

- **Elle fait partie du relief élargi**, dessinée avec lui, au dernier creux, du côté opposé à la
  brèche : **aucune couture**, aucune pièce rapportée, **aucun système de construction
  supplémentaire**. Son abscisse est une donnée du `RegistreDArt` dans le repère du décor élargi.
- **#30 réserve la cavité** dès son premier lot (relief creusé sous les racines, vide et sans
  indice tant que le refuge n'est pas découvert), pour que #74 n'ait qu'à poser les deux états de
  l'arche et les égarés.
- **Deux couches qui ne se mélangent pas** : les états naturel / développé / épanoui de #30
  suivent les améliorations locales de la vie (ils régressent à la renaissance) ; l'état de
  l'arche et de la cavité suit **seulement** `Amenagements` (il reste). Une Noue revenue à
  « naturel » montre un refuge toujours bâti et habité.
- **Caméra** : le cadrage « le lieu » permet d'atteindre la cavité par le déplacement latéral
  borné de #30 ; « ensemble » la montre avec toute la Noue. Les repères restent les mêmes après
  chaque agrandissement : la cavité ne bouge pas quand le décor s'élargit.

---

## 7. Critères d'acceptation et tests

### 7.1 Critères d'acceptation de la tranche

1. Sans refuge réalisé, aucune partie ne change : parité octet pour octet, aucune référence
   régénérée, simulateur par défaut inchangé.
2. À l'ouverture d'« Un endroit », la proposition devient connue ; les égarés la montrent par leurs
   gestes au dernier creux de la Noue ; rien ne la révèle avant.
3. Aménager débite le mana **une seule fois**, quel que soit le nombre d'appuis ou de
   rechargements ; le refuge est réalisé pour toujours.
4. À chaque renaissance suivante : réveil au refuge, Noue ouverte, plus bas refermé, tribus, crans
   et bonus réinitialisés, Souffle/densité/contenance/marques identiques à une renaissance sans
   refuge.
5. Le refuge reste visuellement bâti et habité après chaque renaissance, indépendamment des achats
   de la vie.
6. Le premier retour à La Noue se joue une seule fois, et pas de nouveau après rechargement,
   export ou import.
7. Un chapitre supplémentaire s'ouvre à la réalisation.
8. Les saves antérieures se chargent sans migration ; `VERSION_SAVE` reste 2.
9. Aucune mention des Carapaces ni d'un peuple de l'eau ; aucun mot mort ni interdit à l'écran.
10. Le prix provisoire est remplacé par une valeur mesurée (5.3) et consignée dans
    `docs/RESULTATS.md` **avant** publication.

### 7.2 Noyau (EditMode)

- **`AmenagementsTests` — registre** : ids uniques et stables ; `Assises.DuPalier(Palier).Id ==
  Lieu` ; `CreuxTenus == Palier + 1` ; déclencheur parmi ceux qui ne redescendent pas ; aucun
  effet de production (`CanonTests`) ; aucun succès n'utilise `Chapitre` ni `AmenagementsRealises`.
- **Découverte** : rien avant le chapitre ; découverte dans le pas où il s'ouvre, `DecouvertAuCycle`
  juste ; même résultat en un pas de 8 h ou en 480 pas de 60 s ; même référence quand rien ne
  s'ouvre ; jamais de réalisation implicite.
- **Aménager** : refus (même référence) si inconnu, non découvert, site fermé dans cette vie, prix
  non payable, déjà réalisé ; succès : débit exact, `RealiseAuCycle` juste, Souffle et compteurs de
  technique intacts ; deux appels successifs → un seul débit ; prix insensible aux techniques,
  succès et bonus.
- **Renaître sans refuge** : chaîne sérialisée identique à celle d'avant le changement.
- **Renaître avec refuge** : une assertion par ligne du tableau 3.2 ; `PaliersOuverts == 6` ;
  Souffle, densités, contenance, couches égaux à ceux d'une renaissance sans refuge depuis le même
  état ; expédition annulée sans versement ; reliques selon la règle actuelle.
- **Deuxième renaissance** : toujours 6, aucune entrée modifiée, aucun débit.
- **Vie moins profonde que le refuge** (renaître à 3 creux) → réveil à 6 (D5).
- **`LimiteDeContenu`** inférieure au point de réveil → bornée.
- **Persistance** : aller-retour exact ; save sans les clés → tables vides puis découverte au
  premier pas si le chapitre est ouvert ; id inconnu ignoré ; entrée réalisée sans date de
  découverte normalisée ; ordre du registre ; `ScenesJouees` sans doublon ; export/import ;
  `DeterminismeTests` étendus.
- **Récit** (D8) : le chapitre s'ouvre au pas qui suit la réalisation, une fois, dans l'ordre du
  registre ; `RecitTests` étendus.
- **Lexique** (D9, D14) : les nouveaux textes ne contiennent aucun mot mort ni interdit à l'écran
  (`palier`, `assise`, `couche`, `zone`, `étage`, `population`…), ni « relais », ni le nom d'un
  peuple de l'eau.
- **Scènes** (D7) : `ConsignerUneScene` idempotent, id inconnu refusé ; aller-retour de save.
- **Simulateur** (D11) : la politique par défaut n'aménage jamais ; `PariteTests` inchangés.

### 7.3 Projections du jeu (EditMode)

- État de l'arche (`ordinaire` / `cede` / `tenue`) et égarés posés en fonction de l'état
  permanent seul (même résultat quels que soient les bonus et tribus de la vie).
- Éligibilité de la scène #77 : avant réalisation, après réalisation sans renaissance, après
  renaissance, déjà consignée.
- Lignes de la page de l'œuf : absentes sans refuge, présentes avec.
- Position de réveil de l'alevin et cible de « Revenir au fond ».
- Abscisse de la cavité dans les bornes du décor élargi de #30, distincte de la brèche.

### 7.4 Jeu (PlayMode)

- **`RefugeJouableTests`** : save fixture au-delà d'« Un endroit » → annonce, arche « avant » en
  visitant le bas de la Noue ; toucher → fiche → Aménager (double appui) → un seul débit, arche
  « après », chapitre écrit ; rechargement → réalisé, solde inchangé ; renaître → réveil au refuge,
  berge visitable, creux plus bas fermés, refuge habité ; deuxième renaissance → idem.
- **Save antérieure** (fixture versionnée d'avant le changement) : se charge, proposition
  découverte, rien de réalisé.
- **Premier retour** : avant réalisation → aucune scène ; après réveil, remonter à la berge → la
  scène se joue une fois ; rechargement → pas rejouée ; deuxième visite → nage ordinaire.
- **Mouvement réduit** et **portrait** : captures de contrôle des deux états de l'arche et de la
  composition fixe de #77 (`CapturesDeControle`).

---

## 8. Le canon, aligné avant l'implémentation

Appliqué le 2026-12-09 dans cette même PR :

| Document | Changement |
|---|---|
| `docs/CODEX.md` v1.7 | §2 règle dure du Souffle précisée (n'ouvre pas de roche ; plus tard stabiliser, jamais creuser — D10) ; acte III « Pour l'instant » ; acte IV « Le refuge » (exception volontaire, civilisation durable, réveil au refuge, il faut reconvaincre, Carapaces à l'acte VIII) ; §5 « Les aménagements » (aménager, aménagement, refuge, halte ; quatre couches ; futurs sites en arbitrage séparé) ; phrase sous « Les cinq achats » ; journal. Et, hors refuge : §2 « Les marques du héros nommées » et la ligne du lexique Héros (#20). |
| `docs/GDD.md` | Amendement du 2026-12-09 au journal ; §1.3 pilier (exception) ; §4.1 et glossaire : sens ancien d'« Aménager » signalé ; §7.4 égarés habitants d'ambiance qui proposent ; §11.1 (sauf la roche qu'un aménagement tient) ; Annexe B (refuge rouvert sous une autre forme) ; Annexe D, **P30** (prix du refuge, part du Souffle). |
| `docs/idlepond-noyau-v1_0.md` | §3.1 « Reset complet » amendé : le point de réveil, rien d'autre ne change, clés optionnelles. |
| `docs/etudes/2026-12-09-inventaire-amenagements-du-royaume.md` | Arbitrages du 2026-12-09 en tête ; incohérences 1 à 4 et 11 et questions 1, 4, 5 annotées. |

---

## 9. Décisions de l'auteur (2026-12-09)

| # | Question | Choix retenu (2026-12-09) |
|---|---|---|
| **D1** | Emplacement | Dernier creux de la Noue, dans une cavité latérale sous les racines ; 6 creux tenus. Intégrée au relief élargi de #30 (6.6). |
| **D2** | Déclencheur | Ouverture du chapitre « Un endroit » (`chapitre-un-endroit`), lue par `QuoiDeclencheur.Chapitre` en queue. |
| **D3** | Prix | Mana, payé une seule fois. Valeur provisoire (`Facteur 1 × CoutBaseDuPalier(37)`), définitive après la mesure 5.3. |
| **D4** | Permanence | Le refuge, son architecture et les six creux restent accessibles. Les niveaux des tribus et les bonus économiques temporaires sont réinitialisés. |
| **D5** | Réveil | Toujours au refuge une fois celui-ci réalisé, indépendamment de la profondeur de la dernière vie. |
| **D6** | Égarés | Habitants d'ambiance non producteurs pour cette première tranche. |
| **D7** | Mise en scène | Consignée dans l'état permanent (`ScenesJouees`), jouée une seule fois. |
| **D8** | Récit | Un chapitre supplémentaire lors de la réalisation (`chapitre-l-arche-tient`, PROVISOIRE). |
| **D9** | Terminologie | Aménager, aménagement, refuge et halte (Codex §5). |
| **D10** | Souffle | Autorisé ultérieurement pour stabiliser certains territoires, jamais pour creuser directement. Rien en Souffle dans cette tranche. |
| **D11** | Simulateur | Le refuge n'est pas intégré automatiquement aux parties de référence ; la mesure l'active à la demande. |
| **D12** | Sauvegarde | Champs optionnels rétrocompatibles, sans changement de version si les tests le permettent. |
| **D13** | Proposition | Les égarés proposent l'aménagement par leurs gestes. |
| **D14** | Textes | Textes provisoires acceptés pour le développement. |

## 10. Contradictions relevées et leur sort

| Contradiction | Sort |
|---|---|
| #78 place l'alcôve des Carapaces à la fondation du refuge (acte IV) ; le Codex, #39 et la revue Carnet les réservent à l'acte VIII | **Tranché** : Carapaces à l'acte VIII ; aucune alcôve à la fondation ; #78 en arbitrage séparé. Rien dans cette tranche ne les nomme. |
| Le GDD (Annexe B) avait supprimé le refuge permanent ; Codex acte III et GDD §11.1 : tout ce qu'il a bâti régresse | **Tranché** : exception volontaire, Codex, GDD et noyau amendés (section 8). |
| Le Codex réservait le Souffle à « Améliorer » | **Tranché pour la tranche** : pas de Souffle (mana). Principe pour plus tard inscrit (stabiliser, jamais creuser) ; le geste et le prix : **arbitrage séparé** avec #76. |
| « Relais » déjà pris par l'esprit (acte VIII) | **Tranché** : le site de #76 s'appelle **la halte**. |
| Emplacement de la frontière salée (Faille selon le GDD §6.5, Saumure selon le chapitre `la-frontiere`) | **Arbitrage séparé**, avec #76. |
| Le verbe « Aménager » nommait au GDD un puits de redescente jamais construit | **Tranché** : le verbe appartient aux aménagements (Codex fait foi) ; le GDD signale le sens ancien. |
| Le nœud de technique `recrutement-refuge` (« Le refuge est connu ») porte le même mot, sans lien avec l'acte IV | **Résolu le 2026-12-09** : libellé visible renommé « La renommée grandit » ; identifiant, effet et conditions inchangés. |

## 11. Décisions du 2026-12-09 (bis) pour la suite du royaume

Réponses de l'auteur aux questions de la roadmap (voir `QUESTIONS-AUTEUR-2026-12-09.md`). Elles **ne lèvent pas** la règle
d'engagement : rien de ce qui suit n'est construit avant que ce refuge ait été joué dans une vraie
partie ; la conception et les prototypes graphiques peuvent avancer.

| Sujet | Décision |
|---|---|
| **#75 — découverte de l'abri** | Événement déterministe : le **premier retour réussi d'une expédition éligible des Lamproies vers le Gour**, après les prérequis narratifs et la fondation du refuge. Jamais lié au tirage d'une relique. Les Lamproies proposent par un geste reconnaissable ; la proposition reste ouverte, le joueur choisit quand réaliser, à un emplacement fixe. |
| **#75 — abri et renaissance** | Aménagement permanent (acquisition et architecture conservées, visible quand son lieu est ouvert), **pas un point de réveil**. Les galeries non stabilisées régressent ; une expédition en cours reste annulée par la renaissance ; le réveil reste au refuge ou à la halte stabilisée la plus profonde. Des voyages qui traversent les vies : seulement si un besoin apparaît. |
| **#76 — emplacement** | **La Saumure** (Codex, chapitre `la-frontiere`) ; la Faille peut annoncer la transition par des indices environnementaux, sans anticiper. La halte marque un changement important dans la capacité du héros à stabiliser les profondeurs. |
| **#76 — prix en Souffle** | Jamais un prix fixe arbitraire. Fondé sur le Souffle normalement accessible à ce stade ; références à comparer en scénarios : gain d'une renaissance représentative à cette profondeur, prix des améliorations permanentes accessibles, réserve après les achats habituels. Une fois fixé, le prix est **stable et lisible** et ne monte pas avec l'épargne du joueur. Le Souffle stabilise un territoire découvert et creusé, **jamais** une profondeur inconnue. |
| **#76 — déclencheur** | Pas d'attente obligatoire de 12 à 24 h pour un jalon du récit. Les longues expéditions ordinaires restent. À étudier : un déclencheur déterministe (par ex. une reconnaissance scénarisée après la découverte de la frontière), dont la durée est justifiée par les mesures. Les autres durées ne bougent pas. |
| **#78 — prérequis** | (1) le premier refuge fondé ; (2) les Carapaces réellement rencontrées dans le récit de l'acte VIII. Dans n'importe quel ordre ; l'alcôve devient disponible quand les deux sont réunis. Aucun indice sur les Carapaces avant leur révélation. |
| **#78 — l'écaille** | Objet physique dans l'alcôve, à la silhouette de l'arche du refuge ; sa réalisation ouvre un **chapitre illustré** du Carnet. Ni relique économique, ni sixième rayon, ni inventaire. L'arche est dessinée d'abord (refuge, Noue élargie) ; l'écaille en dérive. |
| **Égarés** | D'abord ceux qui font vivre le refuge : habitants d'ambiance non producteurs, dont la personnalité se lit dans leurs comportements et leur occupation du lieu. Leurs espèces ou rôles économiques propres (lot 4) restent un chantier distinct. Textes et fiches proposés par l'agent, validés avant intégration. |

## Hors de cette tranche

L'abri des départs (#75), la halte des eaux salées et toute dépense de Souffle (#76), l'alcôve et
l'écaille gravée des Carapaces (#78, acte VIII), les égarés comme espèces (lot 4), tout autre site,
l'intégration du refuge aux parties de référence, tout prix définitif avant mesure.
