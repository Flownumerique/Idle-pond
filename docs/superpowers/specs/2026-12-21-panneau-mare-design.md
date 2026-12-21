# Le panneau Mare, refait après le test de l'auteur — design

**Date** : 2026-12-21. **Statut** : à valider par l'auteur.
**Origine** : test du build `7026325` par l'auteur, le 21 décembre.

## 1. Intention

L'auteur a joué le build en ligne et juge le panneau Mare mauvais. Trois reproches :

1. **Trop de boutons par tribu.** Chaque tribu affiche jusqu'à quatre boutons : Améliorer,
   « Monter de 6 niveaux » (jusqu'au prochain bonus), ×10 et Max. Pour l'auteur, ça n'a pas de
   sens de voir côte à côte « +6 niveaux », « ×10 », « Max » et « ×1 ».
2. **Trop de clics pour voir ses tribus.** Il faut choisir un lieu (Noue, Gour, Aven…) pour voir
   ses tribus.
3. **Les améliorations sont rangées par lieu**, avec des noms et un affichage qui ne disent pas
   assez ce qu'elles font ni d'où elles viennent.

Ce qu'il veut : choisir une fois, en haut, combien de niveaux on achète (×1, ×5, ×10, Max), et
pouvoir changer ce choix à tout moment. Voir toutes les tribus dans une seule liste, tous lieux
confondus, et toutes les améliorations dans une autre. Reconnaître chaque lieu d'un coup d'œil,
grâce à une icône.

**Pourquoi** : limiter les clics, et rendre la gestion lisible, comme dans un incrémental classique
où la quantité achetée se règle une fois pour toute la liste.

## 2. Objectifs, non-objectifs, anti-objectifs

**Objectifs**
- Un sélecteur de quantité unique en haut de l'onglet Tribus : **×1 · ×5 · ×10 · Max**.
- Un seul bouton d'achat par tribu, qui suit le sélecteur.
- Sur chaque tribu, un indicateur du prochain palier (le prochain bonus de la tribu).
- Onglet Tribus : une seule liste, toutes les tribus de tous les lieux atteints.
- Onglet Améliorations : une seule liste, toutes les améliorations des lieux atteints.
- Une icône par lieu, sur chaque tribu et chaque amélioration.
- Des améliorations plus lisibles : ce qu'elles font, en clair, avant leur nom.

**Non-objectifs**
- Les points de gameplay annoncés par l'auteur : un chantier séparé, après celui-ci.
- Les autres panneaux (Héros, Explorer, L'œuf, Carnet) : pas touchés.
- L'économie : aucun prix, aucun effet, aucune constante ne change. Seule la façon d'acheter et
  de montrer change.

**Anti-objectifs** (ce qui ferait échouer le chantier, même si tout « marche »)
- Retrouver plusieurs boutons d'achat sur une même tribu.
- Devoir cliquer sur un lieu pour voir une tribu ou une amélioration.
- Révéler une tribu ou un lieu pas encore atteint (règle « aucun spoiler » du jeu).
- Un achat qui coûte plus que ce que le bouton affichait.

## 3. Contraintes

- Le style de la refonte du 18 décembre reste la règle : cadre pixel, Jersey 15 pour prix et
  titres, lignes d'achat compactes, six états avec leurs classes jumelles, mouvement réduit.
- Le prix payé qui s'envole (PR #240) doit suivre le nouveau bouton unique.
- L'économie ne change pas : `Economie.LotDeNiveauxExact`, `LotMaximalDeNiveaux` et
  `LotDeNiveaux` existent déjà et donnent le nombre de niveaux et le coût d'un lot.
- Mouvement réduit, clavier (Tab, Entrée, Espace) et focus visible : comme partout.
- Les suites Unity (EditMode, PlayMode) restent vertes. Les captures sont faites aux cinq formats.

## 4. Approches

1. **Refaire en place le panneau Mare existant** (`Mare.cs`, `AmeliorationsDeLaMare.cs`,
   `Mare.uss`). On retire le sélecteur de territoire et les filtres par lieu, on remplace les
   quatre boutons de chaque tribu par un seul, et on ajoute le sélecteur. Garde tout ce qui marche
   déjà (achat, tests, envol du prix, accessibilité).
2. Écrire un nouveau panneau à côté de l'ancien, puis basculer. Plus propre sur le papier, mais
   double le code pendant la transition et oblige à refaire les tests existants.
3. Garder l'ancien panneau derrière un réglage. L'auteur ne veut pas de l'ancien : aucun intérêt.

**Choix : l'approche 1**, la seule qui ait du sens ici. Les deux autres refont ce qui marche
déjà, ou gardent ce que l'auteur rejette.

## 5. Le design

### 5.1 L'onglet Tribus

```
┌ Mare ─────────────────────────────────────────────┐
│ [ Tribus ] [ Améliorations • ]                    │
│                                                   │
│  Acheter :  [×1] [×5] [×10] [Max]                 │  ← sélecteur, un seul choisi
│                                                   │
│ ◆ Vairons        niv. 12   ▰▰▰▱▱▱ 12/25  [+5  120]│  ◆ = icône de la Noue
│ ◆ Loches         niv. 3    ▰▰▱▱▱▱ 3/10   [+5  48] │
│ ▲ Gardons        niv. 1    ▱▱▱▱▱▱ 1/10   [+5  2,1k]│  ▲ = icône du Gour
│ ▲ ???            à 9 brasses                       │  ← seul indice, comme aujourd'hui
└───────────────────────────────────────────────────┘
```

- **Sélecteur ×1 · ×5 · ×10 · Max** : quatre petites cartes, une seule choisie. Le choix reste
  jusqu'à ce que le joueur le change.
  - ×1, ×5, ×10 : le bouton achète exactement ce nombre de niveaux. S'il n'y a pas de quoi tous
    les payer, le bouton est éteint et montre le prix du lot entier (`LotDeNiveauxExact`).
  - Max : le bouton achète autant de niveaux que le mana le permet (`LotMaximalDeNiveaux`) ; il
    affiche « +N » et le coût réel. Sans de quoi payer un niveau : « +1 » et son prix, éteint.
  - Un bouton éteint garde sous lui la raison d'attente du ticket #56 (`Disponibilites`), comme
    aujourd'hui. Le prix qui s'envole est celui que le bouton affichait au clic, donc le payé.
  - Le choix est gardé dans les réglages du joueur (`Reglages`, `MagasinDeReglages`) : il
    survit au rechargement. Par défaut : ×1.
- **Une ligne par tribu**, rangée par profondeur de la tribu (`espece.Palier`), tribus à
  accueillir comprises, à leur place : icône du lieu, nom, niveau,
  indicateur du prochain palier, un seul bouton (« +N » et le prix en police pixel).
- **Indicateur du prochain palier** : une petite jauge et « niveau / prochain seuil » (12/25),
  d'après les seuils existants (`Constantes.SEUILS_DE_JALON` : 10, 25, 50, 100, puis chaque 100 ;
  `ProchainSeuilDeNiveau`). Il remplace le bouton « Monter de 6 niveaux ». Le gain du seuil, la
  note de stade (`StadesDesTribus`) et « lot en deçà » passent dans le détail de la tribu.
- **Tribu pas encore accueillie** : le bouton dit « Accueillir » et son prix. Il ne suit pas le
  sélecteur : on accueille une tribu une seule fois.
- **L'indice « ??? »** reste une seule ligne, la dernière de la liste, comme aujourd'hui.
- **Plus de découpage par lieu** : plus de sélecteur « Territoire géré », plus d'en-têtes de lieu
  repliables, plus de filtres (Toutes / Lieu actuel / Disponibles). L'icône dit le lieu.
- **Le détail d'une tribu** (toucher la ligne) garde ce qu'il montre aujourd'hui : production,
  « jusqu'au prochain bonus », fiche. Seuls les boutons de lot en sortent.

### 5.2 L'onglet Améliorations

```
│ ◆ +10 % de mana dans la Noue        2/5   [ 45 ]  │
│   Vase meuble                                      │
│ ▲ −8 % sur le prix pour creuser le Gour  0/5 [ 6k ]│
│   Roche tendre                                     │
```

- **Une seule liste**, toutes les améliorations des lieux atteints, bout à bout, rangées par
  profondeur du lieu, puis dans l'ordre du registre.
- **Chaque ligne commence par ce qu'elle fait**, court et composé d'après les données (genre,
  terme, part, lieu) : « +10 % de mana », « −8 % pour creuser », « −20 % pour accueillir »,
  « −10 % pour améliorer », avec l'icône du lieu. Pas de texte à écrire par amélioration. Le nom
  vient dessous, en plus petit (voir §6, les noms). Puis le rang (2/5) et le bouton compact.
- Seuls les lieux livrés et atteints paraissent (`LieuxLivres`, `PALIERS_LIVRES`), comme
  aujourd'hui ; la phrase « dans le lieu » (ce que le rang ajoute à la Noue) reste au détail.
- Les améliorations au maximum restent visibles, éteintes, avec « max ».
- Les améliorations d'un lieu pas encore atteint ne paraissent pas.
- Le sélecteur ×1/×5/×10/Max ne s'applique pas ici : une amélioration n'a que 3 à 5 rangs.

### 5.3 Les icônes des lieux

Une icône pixel par lieu, au gabarit 12 × 12 des icônes du dock (`Icones.cs`) : Noue, Gour, Aven,
Fosse, Faille, Saumure. Chacune a sa forme et sa couleur, pour se distinguer même petite.

**Ordre de livraison** : une maquette du panneau (artifact), icônes comprises, validée par
l'auteur avant le code, comme les maquettes du 18 décembre.

### 5.4 Ce qui disparaît

- Les boutons « Monter de N niveaux », ×10 et Max de chaque tribu.
- Le sélecteur « Territoire géré » de la PR #221, et le contexte mémorisé par territoire dans Mare
  (contexte de séance, hors sauvegarde : rien à migrer), ainsi que les lieux repliés.
- Les filtres des tribus et les puces de lieu des améliorations.

## 6. Décisions déjà prises par l'auteur

- Le sélecteur se règle en haut et se change à tout moment (×1, puis ×5, puis retour à ×1…).
- Les tribus : une seule liste, tous lieux confondus. « C'est parfait. »
- Les améliorations : pareil, bout à bout, meilleurs noms, meilleur affichage, icônes par lieu.
- Les noms (option B, 21 décembre) : 24 nouveaux noms qui laissent deviner l'effet, proposés par
  Claude et validés par l'auteur sur la maquette. Un motif par effet : « … qui cède » (creuser),
  « … nourricier » (mana), « … d'accueil » (accueillir), « … de croissance » (améliorer) ; la Noue,
  qui n'a que du mana, a quatre noms qui le nourrissent. Liste proposée :
  - Noue : Vase nourricière, Herbier dense, Racines-abris, Eau dormante.
  - Gour : Roche qui cède, Courant nourricier, Abris d'accueil, Vasques de croissance.
  - Aven : Éclat qui cède, Lueur nourricière, Récif d'accueil, Fossiles de croissance.
  - Fosse : Glace qui cède, Gel nourricier, Cités d'accueil, Silence de croissance.
  - Faille : Basalte qui cède, Braise nourricière, Forges d'accueil, Coulées de croissance.
  - Saumure : Sel qui cède, Saumure nourricière, Ruines d'accueil, Mémoire de croissance.

Maquette : https://claude.ai/artifact/8uzjaugGVf7GsiByiBMRjR (chiffres fictifs).

## 7. Laissé au builder

- Le détail du code : quelles classes retirer, comment brancher le sélecteur.
- Les tests à adapter (filtres, territoire, boutons de lot) et ceux à écrire.
- La mise en page exacte aux cinq formats, dans le style de la refonte.
