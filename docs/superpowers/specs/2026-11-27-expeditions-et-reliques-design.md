# Les expéditions et les reliques — design

*2026-11-27. Décisions de l'auteur, prises en conversation ; ce qui est marqué **[appel]** est
une proposition de Claude que l'auteur peut corriger. Les valeurs marquées **[P]** sont des
graines, à régler au simulateur.*

## L'intention

**Diversifier les mécaniques.** Aujourd'hui, présent, le joueur touche, rallie, améliore et
creuse ; une fois la mare pleine, il attend. Absent, rien ne se décide. Les expéditions sont une
seconde chose à faire, qui **fait avancer** : elles rapportent du mana, et parfois une
**relique**, un objet unique et nommé du monde qui augmente la production.

Elles remplacent la ligne du 2026-11-18 (`ROADMAP.md`, chantier 6) sur un point : **elles
rapportent du mana** (l'ancienne règle disait « jamais de mana »). Décision de l'auteur.

## Ce que vit le joueur

1. Il ouvre l'expédition, **choisit une tribu** convaincue. Il voit aussitôt les reliques
   qu'elle peut rapporter — en silhouette tant qu'elles ne sont pas trouvées dans cette vie.
2. Il **choisit une destination** parmi les lieux compatibles avec cette tribu. La durée
   découle de la destination : plus profond, plus long. Il n'y a pas de choix de durée
   (« réduire les options pour que ça reste simple », l'auteur).
3. La tribu part. **Elle ne produit plus** pendant le voyage : c'est le coût du choix.
4. Elle revient, qu'il soit là ou non : elle rapporte **du mana**, et **par chance** une relique
   de la destination qu'elle pouvait trouver. Présent, une annonce le dit ; absent, une ligne de
   la carte de retour (« Le chabot est revenu du Gour avec … »).

```
┌ Expédition ─────────────────────────────┐
│ Le chabot          ▸ produit 1.2 k/s    │
│ peut aller :  La Noue (40 min)          │
│               Le Gour (2 h)             │
│ peut rapporter :  ◆ (trouvée)           │
│                   ◇ ????  ◇ ????        │
│              [ Partir vers le Gour ]    │
└─────────────────────────────────────────┘
```

## Les buts, et ce qui serait un échec

**Buts.** Un choix simple qui a du sens (envoyer *la tribu qui peut rapporter la relique qu'on
veut*, pas la moins utile) ; une raison de revenir (le retour d'expédition) ; une progression
par collection.

**Hors de cette version.** Plusieurs expéditions à la fois (plus tard, par amélioration) ; le
choix de la durée ; le risque de perdre la tribu ; les reliques de l'Aven et des lieux suivants
(seuls la Noue et le Gour sont jouables, `PALIERS_LIVRES` = 18) ; le son ; « Le peuple
continue » qui relancerait les expéditions pendant l'absence.

**Échecs, même si ça marche.**
- L'expédition devient une **corvée obligatoire** : si elle rapporte toujours plus que la tribu
  n'aurait produit, le bon jeu est de relancer sans cesse. Le mana rapporté doit rester proche de
  ce que la tribu aurait produit ; le vrai gain est la relique.
- Les reliques **cassent la durée de partie** réglée le 2026-11-27 (≈ 45 h de présence, une à cinq
  semaines de calendrier, `RESULTATS.md` Finding 12). Le simulateur doit jouer les expéditions
  avant toute valeur définitive.
- L'absence redevient **punie** : une tribu arrivée pendant la nuit doit produire dès son retour,
  sans geste à faire.

## Les reliques

- **Uniques et nommées**, liées à un lieu, avec un nom, un texte et une fiche dans la
  bibliothèque, et un **effet fixe** sur la production (décision de l'auteur).
- **Deux sources** (décision de l'auteur) :
  - **l'expédition** : chaque relique d'expédition nomme les tribus qui peuvent la rapporter ;
  - **l'exploit** : une condition de la vie ; v1, une par lieu, « toutes les tribus du lieu au
    niveau 100 » **[appel]** — les niveaux n'ont pas de maximum, 100 est le dernier seuil de
    jalon (`Constantes.SEUILS_DE_JALON`) et celui du drapeau permanent, que le joueur connaît.
- **Perdues à la renaissance** (décision de l'auteur : le temps passe, on recommence à creuser
  et à se réhabituer). Une relique d'exploit se regagne en refaisant l'exploit **[appel]**.
- **En garder une partie** grâce à des améliorations (décision de l'auteur) : achetées avec le
  Souffle, comme les améliorations de renaissance **[appel]** ; elles permettent de garder 1,
  puis 2, puis 3 reliques, et enfin toutes, très tard **[appel]**. Le joueur choisit lesquelles
  sur l'écran de renaissance **[appel]**.
- **Exploits et succès restent distincts** **[appel]** : le succès est consigné une fois pour
  toujours ; l'exploit est une condition qui rend une relique, et se rejoue à chaque vie.

**Le contenu v1** **[appel]** : par lieu, deux reliques d'expédition et une d'exploit — six en
tout. Leurs noms et textes sont à proposer d'après le Codex et la Bible, puis **à valider par
l'auteur** avant d'entrer dans `Textes.cs`. Aucune ne porte un mot mort du Codex §5 (« perle »,
« gemme », « corail »…).

**Les effets v1** **[appel]** : un multiplicateur de production, sur une tribu, sur les tribus
d'un lieu, ou sur tout. Modestes : de ×1,10 à ×1,25 **[P]**. Les reliques tenues se multiplient
entre elles.

## Les expéditions

- **Une à la fois** en v1 **[appel]**.
- **Débloquées à la première percée** (le Gour ouvert) **[appel]** : avant, une seule
  destination et deux tribus, il n'y a rien à choisir.
- **Destination = un lieu** (pas un palier) **[appel]**, puisque les reliques sont par lieu. Le
  lieu doit être ouvert dans cette vie.
- **Compatibilité** (décision de l'auteur : « telle espèce vers tel lieu ») : une tribu peut
  aller dans **son lieu et celui juste au-dessus** **[appel]**. La Noue reçoit donc les deux
  tribus de la Noue et les quatre du Gour ; le Gour, ses quatre tribus seulement.
- **Durée par lieu** : Noue 40 min, Gour 2 h **[P]**.
- **Ce qu'elle rapporte** :
  - du mana : la production de la tribu au départ × la durée × `K`, avec `K` = 1,2 **[P]**,
    versé au retour, borné par la contenance comme toute arrivée de mana ;
  - par chance, une relique : avec la probabilité `p` du lieu (30 % **[P]**), une relique tirée
    parmi celles que cette tribu peut rapporter de ce lieu et qui ne sont pas déjà tenues dans
    cette vie. S'il n'en reste aucune, seulement le mana.
- **Le hasard** passe par le tirage déjà rangé dans l'état (`EtatJeu.Prng`) : reproductible,
  rejouable par le simulateur et les tests, et recharger la partie ne relance pas le dé.
- **À la renaissance**, une expédition en cours s'arrête sans rien rapporter **[appel]** : la
  tribu retourne au niveau 0 avec les autres.

## Précisions (après relecture) — toutes **[appel]**

- **Le temps du voyage est le temps réel.** Le compte à rebours avance du `dt` de chaque pas,
  présent comme absent. Le séjour dégressif de l'absence ne s'applique qu'au séjour, jamais au
  voyage : « 2 h » veut dire deux heures d'horloge, et une tribu partie le soir est rentrée au
  matin. Seul le plafond hors ligne peut retarder un retour, comme tout ce que l'absence crédite.
- **Le mana promis est figé au départ.** C'est un montant, pas un débit : la production de la
  tribu au départ, avec tous ses multiplicateurs (reliques comprises, toucher exclu), × la durée
  nominale × `K`. Rien de ce qui se passe pendant le voyage ne le change.
- **La tribu en voyage reste à toi.** On peut monter ses niveaux (elle ne produit pas pour
  autant) ; elle compte pour l'exploit du niveau 100, qui peut tomber pendant son voyage.
- **Deux mémoires des reliques.** Le panneau d'expédition montre ce qui reste à trouver *dans
  cette vie* (tenue : pleine ; pas encore : silhouette). La bibliothèque montre ce qui a été
  trouvé *au moins une fois* (permanent) : un joueur qui revient revoit ses trouvailles passées.
- **Les reliques d'exploit ne tombent jamais en expédition.** Elles ne sont pas dans le tirage
  et n'apparaissent pas sur la fiche d'une tribu ; la bibliothèque les montre avec leur condition.
- **Les améliorations de garde** : le constructeur les place et les sème librement (rangs, coût
  en Souffle, place dans le registre, en queue pour les saves), puis les règle au simulateur.
- **Le déblocage est permanent.** Après une renaissance, le Gour est refermé : en début de vie,
  seule la Noue est une destination, avec ses deux tribus ; le Gour revient à la percée. Le choix
  est maigre au début de chaque vie, et c'est voulu : il s'élargit en creusant.
- **Les six reliques** : la structure et des textes provisoires d'abord ; la répartition
  « quelle tribu rapporte quelle relique » et les textes définitifs passent par l'auteur.

## La façon de le construire

**Les approches considérées.**

- **A — dans le noyau, avec le temps du jeu** (*choisie par l'auteur*). L'expédition en cours
  est de l'état du cycle. Le pas qui fait monter le mana la fait avancer ; à l'arrivée, il tire la
  relique, verse le mana, rend la tribu. Identique en jeu, en absence et au simulateur.
- **B — la même, avec une récompense à aller chercher** : un geste « Accueillir la tribu ».
  Écartée : une tribu arrivée la nuit ne produirait pas jusqu'au geste, et l'absence redeviendrait
  punie.
- **C — gérée par l'interface, à l'horloge réelle.** Écartée : de la logique hors du noyau,
  invisible au simulateur (`Partie` est un miroir, §5.3).

**Ce que A demande** (les détails restent au constructeur, dans les règles du projet) :

- **L'état.** Dans `EtatCycle` : l'expédition en cours (tribu, lieu, secondes restantes, mana
  promis ou production au départ) et les reliques tenues dans la vie. Dans `EtatPermanent` : ce
  qui a déjà été trouvé une fois (pour la bibliothèque) et les rangs d'amélioration de garde.
  `VERSION_SAVE` monte, avec une migration qui pose « aucune expédition, aucune relique ».
- **Le pas coupé.** Pendant le voyage, la tribu ne produit pas. Si l'arrivée tombe dans un pas
  (une absence de 8 h), le réducteur coupe le pas en deux à l'instant d'arrivée : avant, sans la
  tribu ; après, avec elle et la relique. Le pas unique du hors-ligne (§10) reste exact. Le
  séjour d'absence, déjà additif (`Reducteur.SejourDAbsence`), se coupe de même.
- **La production.** Une ligne de plus dans `Economie.DetailDeCaptation` (et le détail du
  toucher) pour le multiplicateur des reliques : `CaptationTests` exige que le détail montre
  chaque terme.
- **Les gestes.** `Reducteur` : partir en expédition (refusé si la tribu n'est pas convaincue,
  si le lieu n'est pas compatible ou fermé, ou si une expédition est déjà en cours). Garder des
  reliques à la renaissance (la liste choisie, bornée par le rang d'amélioration).
- **Les exploits.** Vérifiés comme les succès, après chaque pas ; ils posent la relique du lieu
  dans la vie, une fois.
- **Les événements.** Retour d'expédition (avec ou sans relique), relique d'exploit : annonce
  si présent, ligne de `RapportDeRetour` si absent.
- **L'interface** **[appel]** : dans le tiroir des espèces, un geste « Partir en expédition »
  sur la fiche d'une tribu convaincue, et l'état du voyage en cours ; les reliques tenues et en
  silhouette dans la bibliothèque. La carte de retour gagne une ligne.
- **Le simulateur** joue les expéditions : il envoie la tribu compatible qui peut rapporter une
  relique manquante, sinon aucune. On mesure, avec `MesureDeLEntretienTests` et la durée sans
  absence, l'effet sur la partie, puis on règle `K`, `p`, les durées et les effets.
- **La parité.** Les références (`Tests/Reference/*.json`) sont régénérées et le changement est
  consigné au journal de `RESULTATS.md`.
- **Le lexique.** « Lieu », jamais « zone » ; ni « palier » ni « assise » dans les textes et
  littéraux du jeu (`LexiqueTests`).

## Ce qui reste au constructeur

L'ordre des lots, les noms des types et des fichiers, la forme exacte de l'état, la place des
textes ; les valeurs **[P]**, une fois le simulateur branché. Les noms et textes des six
reliques passent par l'auteur.

## Amendement du 2026-12-09 — le rendement variable (#65)

Décidé par l'auteur ; étude : `docs/etudes/RENDEMENT-EXPEDITIONS.md` (§3, §4, §7).

- **Référence** B = production de la tribu au départ × durée du voyage.
- **Rendement** R, entier de 95 à 125 inclus, équiprobable. Lu au départ sur la graine courante
  du PRNG salée (`SEL = 0x52454E44`), **sans faire avancer le flux** :
  `R = 95 + min(⌊Tirer(Graine ⊕ SEL).Valeur × 31⌋, 30)`.
- **Mana promis** = B × R / 100, enregistré avec le voyage (`EtatExpedition.RendementPourcent`,
  `Base`) ; R n'est montré qu'au retour ; avant le départ, la fourchette 0,95 B – 1,25 B.
- **Pas de reroll** : le flux n'avance qu'à l'arrivée ; annuler, changer de tribu ou recharger
  redonne le même R jusqu'au prochain retour.
- **Reliques** : mêmes tirages, même graine, même ordre qu'avant.
- **Migration** : champs optionnels ; un voyage sans `RendementPourcent` garde son `ManaPromis`
  figé (1,20 B) et s'affiche « ancien voyage », sans pourcentage inventé.
- **Parité** : les parties de référence n'envoient pas d'expédition ; elles ne doivent pas bouger.
- **Implémenté le 2026-12-09** (`Expeditions.RendementAuDepart`, `Base`, `Fourchette` ;
  `EtatExpedition.RendementPourcent`, `Base` ; persistance ; aperçu « De … à … au retour » ;
  retour « Le voyage a rendu N % … ») avec `RendementDesExpeditionsTests` (11 tests), verts sous
  .NET avec toute la suite pure ; rythme mesuré : `RESULTATS.md`, Finding 16. L'interface reste à
  voir dans Unity.
- **À vérifier avant fusion** : tests de bornes, d'équiprobabilité, de reproductibilité, de
  rechargement, d'absence et de migration ; mesure du rythme au simulateur (K fixe 1,20 contre R),
  consignée dans `RESULTATS.md`.
