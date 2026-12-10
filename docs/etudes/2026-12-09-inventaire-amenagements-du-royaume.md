# Inventaire — prérequis des aménagements #75, #76 et #78 du royaume (#73)

Date : 2026-12-09. Statut : inventaire factuel, ancré dans le dépôt à `origin/main` (`8c3db6f`).
Ni code, ni décision de design. La spécification de #73/#74 est écrite ailleurs et n'est pas reprise ici.

Les tickets concernés : #75 (abri des départs), #76 (relais stabilisé à la frontière des eaux salées),
#78 (alcôve de mémoire des Carapaces). Tickets liés lus : #73 (et son commentaire « Ordre de
réalisation » : #74, puis #75, puis #76), #74, #43, #58, #39.

Convention de lecture : les identifiants (`gour`, `lamproie`, `relique-gour-2`…) sont ceux du code.
Dans ce document, « creux » = `palier` du code (mot interdit à l'écran, Codex §5) ; « lieu » = `assise`.
« Rang d'un lieu » = son numéro 1 à 6. « N creux ouverts » = `PaliersOuverts` ou `ProfondeurMaxAtteinte` valant N.

> **Arbitrages de l'auteur du 2026-12-09** (consignés dans la spécification du refuge, §9, et au
> Codex v1.7). L'inventaire reste un relevé factuel ; ses questions (§7) reçoivent ces réponses :
>
> - **Carapaces (#78)** : elles restent réservées à l'acte VIII. Leur alcôve **n'est pas
>   introduite à la fondation du refuge** (acte IV). #78 n'est pas rattaché à l'acte IV ; son
>   moment, ses prérequis et leur ordre feront l'objet d'un arbitrage séparé, après l'acte VIII.
> - **Régression contre refuge** : le refuge est une exception volontaire, inscrite au Codex
>   (acte IV, §5 « Les aménagements »), au GDD (§1.3, §11.1, Annexe B) et au noyau v1.0 (§3.1).
> - **Lexique** : *aménager*, *un aménagement*, *le refuge*, *la halte*. « Relais » reste à
>   l'esprit (acte VIII) ; le site de #76 s'appelle **la halte des eaux salées**.
> - **Souffle** : il pourra plus tard stabiliser certains territoires, jamais creuser (D10). Le
>   premier refuge se paie en mana.
> - **Futurs sites permanents** (#75, #76 — y compris l'emplacement de la frontière salée, Faille
>   ou Saumure — et #78) : **arbitrage séparé**, hors de la première tranche (#73, #74, #77).

---

## 1. Expéditions

### 1.1 Règles du noyau

Sources : `Assets/IdlePond/Noyau/Expeditions.cs`, `Reducteur.PartirEnExpedition` (l. 410),
`Constantes.cs` l. 781-799, `Donnees/Reliques.cs`, `Types.cs` (`EtatExpedition`, `RetourDExpedition`).

- **Déblocage** : `Expeditions.Debloquees` = `max(Permanent.ProfondeurMaxAtteinte, Cycle.PaliersOuverts) >= PROFONDEUR_DES_EXPEDITIONS`
  (= 12). Une profondeur atteinte une fois, dans n'importe quelle vie : le déblocage est permanent.
- **Départ** (`PartirEnExpedition`) : expéditions débloquées, aucune autre en cours (une seule à la fois),
  tribu convaincue dans CETTE vie (`Debloquee` et `Niveau > 0`), lieu dans `LieuxCompatibles`.
- **Destinations** (`LieuxDeLaTribu`) : le lieu de la tribu et celui juste avant lui. Elles doivent être
  **ouvertes dans la vie courante** (`LieuOuvert` : `IndexPremierPalier < Cycle.PaliersOuverts`, donc
  `Cycle`, non `Permanent`). Les tribus de la Noue n'ont que la Noue.
- **Durée** (`DUREES_D_EXPEDITION_SECONDES`, indexée par le rang du lieu visé) : noue 2 400 s (40 min) ;
  gour 7 200 s (2 h) ; aven 21 600 s (6 h) ; fosse 43 200 s (12 h) ; faille 64 800 s (18 h) ; saumure
  86 400 s (24 h).
- **Chance de relique** (`CHANCES_DE_RELIQUE`) : 0,30 à chaque rang. Le tirage a lieu à l'arrivée seulement
  (`Expeditions.Arriver`, seul tirage PRNG pendant un pas) ; une relique n'est rapportée que s'il en reste
  une que la vie ne tient pas (`ReliquesARapporter`). Sinon, mana seul.
- **Mana** : `ManaPromis` = production de la tribu au départ × durée × `PART_DU_MANA_D_EXPEDITION` (1,2),
  figé au départ ; la tribu en voyage ne capte rien (`TermeDeFormule.EnExpedition`).
- **Une renaissance annule le voyage sans rien verser** (`Renaissance.cs`, commentaire de `Renaitre`) ;
  les reliques tenues (`Cycle.Reliques`) sont oubliées sauf celles que le joueur garde (`ReliquesGardables`).
- **Ce que l'état conserve** : `Permanent.ReliquesTrouvees` (journal permanent des reliques trouvées au
  moins une fois). Il n'existe **aucun compteur d'expéditions rentrées** dans `EtatPermanent` : le retour
  n'est exposé que par `ResultatDeTick.Retours` (`RetourDExpedition(Espece, Assise, Mana, Relique, Credite,
  Expire, PremiereDecouverte)`), événement non persisté.
- **Rendement variable 95–125 %** : étude séparée (`docs/etudes/RENDEMENT-EXPEDITIONS.md`, ticket #65),
  non implémenté ; le facteur 1,2 reste en vigueur.

### 1.2 Catalogue (tribu, creux d'ancrage, destinations, relique possible)

Une tribu ancrée au creux `p` se convainc quand `PaliersOuverts > p` (`Reducteur.Debloquer` l. 476 :
`espece.Palier >= PaliersOuverts` refuse). Un lieu est ouvert à partir de : noue 1 creux ; gour 7 ;
aven 19 ; fosse 31 ; faille 43 ; saumure 55.

| Lieu (id) | Tribu (id) | Creux | Destinations possibles (durée) | Reliques d'expédition rapportables |
|---|---|---|---|---|
| noue | `vairon` | 0 | noue (40 min) | `relique-noue-1` |
| noue | `loche` | 3 | noue | `relique-noue-1`, `relique-noue-2` |
| gour | `epinoche` | 6 | noue (40 min), gour (2 h) | noue : `relique-noue-1` ; gour : `relique-gour-1` |
| gour | `chabot` | 9 | noue, gour | noue : `relique-noue-1`, `relique-noue-2` ; gour : `relique-gour-2` |
| gour | `lamproie` | 12 | noue, gour | noue : `relique-noue-1` ; gour : `relique-gour-2` |
| gour | `ombre` | 15 | noue, gour | noue : `relique-noue-1` ; gour : `relique-gour-1` |
| aven | `neonelle` | 18 | gour (2 h), aven (6 h) | aven : `relique-aven-1` ; gour : aucune |
| aven | `archer` | 21 | gour, aven | aven : `relique-aven-2` ; gour : aucune |
| aven | `hachette` | 24 | gour, aven | aven : `relique-aven-1` ; gour : aucune |
| aven | `torpillon` | 27 | gour, aven | aven : `relique-aven-2` ; gour : aucune |
| fosse | `givrin` | 30 | aven (6 h), fosse (12 h) | fosse : `relique-fosse-1` ; aven : aucune |
| fosse | `aveugle` | 33 | aven, fosse | fosse : `relique-fosse-2` ; aven : aucune |
| fosse | `silure` | 36 | aven, fosse | fosse : `relique-fosse-1` ; aven : aucune |
| fosse | `esturgeon` | 39 | aven, fosse | fosse : `relique-fosse-2` ; aven : aucune |
| faille | `cyprin` | 42 | fosse (12 h), faille (18 h) | faille : `relique-faille-1` ; fosse : aucune |
| faille | `salamandre` | 45 | fosse, faille | faille : `relique-faille-2` ; fosse : aucune |
| faille | `dormeur` | 48 | fosse, faille | faille : `relique-faille-1` ; fosse : aucune |
| faille | `bichir` | 51 | fosse, faille | faille : `relique-faille-2` ; fosse : aucune |
| saumure | `myxine` | 54 | faille (18 h), saumure (24 h) | saumure : `relique-saumure-1` ; faille : aucune |
| saumure | `chimere` | 57 | faille, saumure | saumure : `relique-saumure-2` ; faille : aucune |
| saumure | `coelacanthe` | 60 | faille, saumure | saumure : `relique-saumure-1` et `-2` ; faille : aucune |

Constat tiré de `Reliques.cs` : une relique appartient au lieu visé et liste les tribus de CE lieu ; sauf
`relique-noue-1` (qui nomme aussi les six tribus de la Noue et du Gour), **un voyage vers le lieu précédent
ne rapporte jamais de relique** (mana seul). Les reliques d'exploit (`relique-*-exploit`, tribus vides) ne
sont jamais rapportées en expédition.

### 1.3 Couples candidats pour #75

Demande du ticket : une expédition « de découverte » et une destination existante cohérente avec une
anfractuosité « au bord d'un courant ». Le **courant** est la magie du Gour (`Assises.MAGIES[1] = "courant"`,
Codex §2). Les trois couples ci-dessous visent donc le lieu `gour`. Le catalogue ne contient **aucune
expédition « de découverte »** au sens du ticket : une expédition ne produit que du mana et, une fois sur
trois environ, une relique. Il faut donc choisir ce qui, dans le catalogue, tient lieu de « découverte »
(voir 1.4).

| | Tribu | Destination | Durée | Relique possible | Particularité (texte du Codex/`Textes.cs`) |
|---|---|---|---|---|---|
| A | `lamproie` (les Lamproies pèlerines, « la Mère pèlerine ») | `gour` | 7 200 s | `relique-gour-2` (portée Tribu `lamproie`, ×1,20) | « accrochées aux parois » : cohérent avec une anfractuosité ; creux 12, la plus tardive du Gour (13 creux ouverts pour la convaincre) |
| B | `chabot` (les Chabots-gardiens, « le Vieux Gardien ») | `gour` | 7 200 s | `relique-gour-2` (seule candidate pour lui dans le Gour) | « ils deviennent pierre » ; creux 9 (10 creux ouverts) ; sa relique `relique-noue-2` existe aussi vers la Noue |
| C | `epinoche` (la Garde des épinoches, « le Capitaine de la Garde ») | `gour` | 7 200 s | `relique-gour-1` (portée Lieu `gour`, ×1,15) | nid-forteresse : la plus précoce (creux 6, 7 creux ouverts) ; repli (loche → noue, 40 min) écarté : la Noue est la Sève, pas le courant |

### 1.4 Accessibilité du déclencheur avant la construction

Chronologie de référence : `Assets/IdlePond/Tests/Reference/parties.json`, `simulation.instant.telemetrie.cycles`
(politique scriptée en jeu continu, graine 7, monde entier). Seule donnée de calendrier disponible ; les
seuils sont des graines `[P]`, « à revoir avec une vraie partie » (`Chapitres.cs`).

| Vie (index) | Fin à (h cumulées) | Creux ouverts à la fin |
|---|---|---|
| 0 | 3,1 | 11 |
| 1 | 6,6 | 15 |
| 2 | 10,4 | 19 |
| 3 | 14,6 | 24 |
| 4 | 19,1 | 28 |
| 5 | 24,0 | 33 |

- Les expéditions se débloquent à 12 creux : **pendant la vie d'index 1** (la vie 0 s'arrête à 11). Il faut
  donc avoir fait au moins une renaissance dans ce profil de référence. Un joueur qui creuse plus vite
  les débloque avant sa première renaissance.
- Le premier chapitre de l'acte IV (`chapitre-la-fissure`, `ProfondeurMax >= 31`) tombe pendant la vie
  d'index 5, vers 20-24 h de jeu. Il reste donc **quatre vies (environ 17 h de jeu continu)** entre le
  déblocage des expéditions et l'acte IV. Le déclencheur est atteignable avant la construction si la
  chaîne ci-dessous tient.
- Condition par couple, dans la vie d'index 1 (15 creux en fin de vie) : A exige 13 creux (lamproie,
  creux 12) : atteint ; B exige 10 ; C exige 7 ; le lieu `gour` exige 7 creux ouverts dans la vie du départ,
  rouvert à chaque vie.
- **Le déclencheur n'est pas déterministe** si on le fonde sur la relique. Chaque départ vers le Gour rapporte
  la relique avec une chance de 0,30, à condition que la vie ne la tienne pas déjà. Chance d'au moins une
  relique : 1 − 0,7^n, soit 30 % (1 départ), 51 % (2), 66 % (3), 76 % (4), 83 % (5). Avec un départ de
  2 h, un seul voyage à la fois et la tribu à convaincre de nouveau à chaque vie, il n'y a pas de garantie
  de découverte en un nombre borné de vies. `Permanent.ReliquesTrouvees` est en revanche permanent : une fois
  trouvée, `relique-gour-1` ou `-2` reste acquise.
- **Le noyau ne sait pas lire un retour d'expédition comme seuil d'état.** Les chapitres et succès sont des
  seuils relus en fin de pas (`QuoiDeclencheur` : `Renaissances`, `PaliersOuverts`, `ProfondeurMax`,
  `EspecesDebloquees`, `NiveauDEspece`, `NiveauxCumules`, `ProductionParSeconde`, `Souffle`, `DensiteDePalier`,
  `PalierAuComplet`, `Offrandes`), « jamais un événement consommé au vol » (`Types.cs`, `Recit.cs`).
  Aucun déclencheur ne lit `ReliquesTrouvees` ni un nombre d'expéditions. Trois voies factuelles, sans
  préférence : (1) un déclencheur sur `ReliquesTrouvees` (enum en queue, sans migration de sauvegarde, mais
  aléatoire) ; (2) un compteur permanent d'expéditions rentrées (nouveau champ d'`EtatPermanent`, sur le
  modèle d'`Offrandes` : `int = 0`, absent → 0, `Persistance.cs` l. 298 et 514) ; (3) lier la proposition à un
  seuil de profondeur existant, sans lien avec l'expédition.
- **Régression** : une renaissance annule le voyage en cours et ferme le Gour jusqu'à ce qu'il soit recreusé
  (`LieuOuvert` lit `Cycle`). Le ticket veut que le groupe « revienne au même endroit » et que l'abri sert aux
  expéditions : le départ depuis l'abri reste soumis à ces règles, sauf décision contraire de #73.

---

## 2. Actes du récit, creux et renaissances

### 2.1 Chapitres livrés (`Noyau/Donnees/Chapitres.cs`)

Géométrie des lieux (`Assises.cs`, 6/12/12/12/12/8 = 62 creux) : noue 0-5, gour 6-17, aven 18-29,
fosse 30-41, faille 42-53, saumure 54-61. `ProfondeurMax >= N` signifie N creux ouverts, et
`Reducteur.CreuserSansApprendre` (l. 448) met `ProfondeurMaxAtteinte` à jour **à chaque creusement**, pas
seulement à la renaissance : un chapitre s'ouvre pendant la vie.

| Acte (titre) | Chapitre (id) | Déclencheur | Position |
|---|---|---|---|
| IV · Le refuge | `chapitre-la-fissure` | `ProfondeurMax >= 31` | 1er creux de la Fosse |
| | `chapitre-un-endroit` | `>= 37` | 7e creux de la Fosse (sur 12) |
| V · La voix | `chapitre-des-mots` | `>= 43` | 1er creux de la Faille |
| | `chapitre-quelqu-un` | `>= 49` | 7e creux de la Faille |
| VI · La mer | `chapitre-la-frontiere` | `>= 55` | 1er creux de la Saumure |
| | `chapitre-une-mer-scellee` | `>= 59` | 5e creux de la Saumure (sur 8) |
| VII · La pierre | `chapitre-la-source` | `>= 62` | tout creusé (aucune pierre en jeu avant) |
| | `chapitre-donner`, `chapitre-quelque-chose-repond` | `Offrandes >= 1`, `>= 3` | |
| VIII · L'esprit | `chapitre-l-esprit-vient`, `-le-relais`, `-plus-petit` | `Offrandes >= 4`, `5`, `6` | |
| IX · Franchir | `chapitre-franchir` | `Offrandes >= 8` | générique |

Les actes I à III : la dette (renaissances 0, 1 tribu, 3 creux), creuser (5, 70 crans, 10 creux), la
renaissance (1ʳᵉ, 2ᵉ, 3ᵉ renaissance).

### 2.2 Quand : calendrier de la partie de référence

Mêmes données `parties.json` que 1.4 (profil continu, graine 7) :

| Repère | Vie (index) | Heures cumulées à la fin de cette vie | Renaissances déjà faites en entrant |
|---|---|---|---|
| Acte IV, `la-fissure` (31 creux) | 5 (33 creux en fin de vie) | 24,0 | 5 |
| Acte IV, `un-endroit` (37) | 6 (38) | 29,5 | 6 |
| Acte V, `des-mots` (43) / `quelqu-un` (49) | 8 (47) / 9 (51) | 42,0 / 49,1 | 8 / 9 |
| Acte VI, `la-frontiere` (55) | 10 (56) | 56,9 | 10 |
| Acte VI, `une-mer-scellee` (59) | 11 (60) | 65,4 | 11 |
| Tout creusé (62) | 12 | 74,3 | 12 |

Les chiffres sont ceux de la politique simulée, pas d'une vraie partie ; le simulateur n'a pas été comparé
à un joueur sur cette fin de partie (voir `RESULTATS.md`, Finding 14 : « Rien ne demande de réglage avant
d'avoir joué »). Le Codex place les actes IV-VI sous l'état « le fondateur » (§4, tableau des trois états).

### 2.3 Lieux « salés »

- **La Saumure** (`saumure`, rang 6, magie `sel`, creux 54 à 61) est l'unique lieu livré dont le Codex dit
  l'eau salée : « Plus bas, l'eau change de nature. Elle devient salée » (§4, acte VI) ; texte de jeu
  `chapitre-la-frontiere` : « salée, plus lourde, plus vieille ». C'est le « bassin fermé » : « Aucune
  communication avec la mer du monde, sinon la suintance par laquelle les égarés sont venus ».
- **La Faille** (V, `braise`) : le GDD (§6.5, « La mer relique ») parle d'« halocline naissante » et d'un gradient de salinité
  continu vers le bas ; le Codex ne dit pas la Faille salée. Le courant salé de #76 se lit donc, selon la
  source, à partir du creux 43 (GDD) ou 55 (Codex et chapitre `la-frontiere`).
- La frontière « à l'approche de la mer scellée » du ticket #76 tombe dans la Faille (creux 43 à 54), donc
  **avant** `chapitre-la-frontiere` (55). Les chapitres de l'acte VI ne s'ouvrent qu'à l'entrée de la Saumure.

### 2.4 Couples (expédition, destination) pour #76 — éléments factuels

Les deux lieux de départ possibles pour une découverte « à l'approche » :
- tribus de la Faille (`cyprin`, `salamandre`, `dormeur`, `bichir`) vers `faille` (18 h, `relique-faille-1`
  ou `-2`) ou `fosse` (12 h, mana seul) ;
- tribus de la Saumure (`myxine`, creux 54, `chimere` 57, `coelacanthe` 60) vers `faille` (18 h, mana seul).
  Elles ne se convainquent qu'à partir de 55 creux, c'est-à-dire à l'ouverture de `la-frontiere`.

**Durées contre durée de vie** : dans la simulation, une vie dure 7,1 à 8,5 h aux vies 9 à 11
(`dureeEcouleeSecondes` 25 620 à 30 540 s). Un voyage de 12 h, 18 h ou 24 h dépasse donc la durée d'une vie
continue de ce profil, et une renaissance annule le voyage sans rien verser. Rester dans la vie reste
possible (le blocage est doux, noyau v1.0 §2.2), mais l'absence est plafonnée par les règles hors ligne.
`RESULTATS.md`, Finding 14 §5 note déjà que « les six heures de l'Aven ne rentrent qu'aux passages espacés ».

---

## 3. Les Carapaces

### 3.1 Ce que disent les sources

- **Codex §2, « Les peuples de l'eau »** (l. 268-279) : les Carapaces sont l'un des cinq peuples (avec Tritons,
  Ondins, peuple Loutre, Néréides). « Un peuple lent et savant ; ses écailles sont la mémoire écrite des
  bassins, et la bibliothèque est la sienne. » Colonne « Avant l'acte VIII » : **rien**. Chapô : ces peuples
  « vivent à la lisière ou au-dehors. Avant l'acte VIII, on ne voit que des indices ; on ne leur parle qu'à
  l'acte VIII. »
- **Codex §2, règle des secrets** (l. 95-97) : « l'extérieur, les autres bassins, les autres peuples, la place des
  dieux — reste caché jusqu'à l'acte VIII » ; §4, « Ce que le jeu ne dit jamais » : l'extérieur, un continent, d'autres
  bassins franchisés → acte VIII.
- **Codex §5** (Navigation) : « la bibliothèque des Carapaces dans le récit » n'est pas renommée ; `Bibliotheque.cs`
  (l. 32) : « Codex v1.4, les Carapaces en sont les gardiennes ».
- **Ticket #39** (« Sources artistiques ») : « Étudier la tortue pour les Carapaces, mais ne rien révéler avant les actes
  autorisés ; **Carapaces absents avant VIII**. » `docs/UI-UX-V2-CARNET.md` §5 : « Les Carapaces et autres peuples
  extérieurs restent soumis à l'acte VIII ». `docs/da/sources/2026-12-08/README.md` (tortue) : « rien avant acte VIII ».
- **Données** : aucune. Le mot « Carapace » n'apparaît dans aucune donnée du code (`Especes.cs`, `Textes.cs`,
  `Chapitres.cs`, tribus, faune) ; les Carapaces sont un peuple, pas une tribu de production
  (`docs/da/sources/2026-12-08/README.md`). Aucune espèce, aucun identifiant, aucun chapitre ne les nomme.
- **Acte VIII dans le jeu** (`Textes.cs`) : `chapitre-l-esprit-vient` nomme « l'esprit du Sel » ; `chapitre-plus-petit` livre
  la correction d'échelle ; aucun chapitre ne mentionne les Carapaces, même à l'acte VIII.

### 3.2 Moyens de communication selon le moment

Codex §4, « La voix, palier par palier », et `Noyau/Voix.cs` :

| Palier de voix | Déclencheur dans le code | Ce que le Codex dit |
|---|---|---|
| La pente | début | aucun mot |
| Les signes | 1 renaissance (`FRANCHISSEMENTS_POUR_LES_SIGNES`) | des indices non ambigus |
| La voix / « directives » (`PalierDeVoix.Directives`) | 3 renaissances (`..._DIRECTIVES`) ; `[P]` au Codex | des mots, des phrases, elle nomme et presse |
| Le dialogue | 5 offrandes (`OFFRANDES_POUR_LE_RELAIS`), acte VIII | tout, par le relais de l'esprit |

Aux actes IV à VI, le joueur n'a donc que les signes puis les directives de la voix, et jamais de dialogue.
La voix « n'explique rien avant l'acte VIII. Pas de vassalité, pas de tribut, pas de domaine, pas de précédents. »
Il n'existe pas de communication avec un peuple extérieur avant VIII ; au refuge, le Codex ne mentionne que les
**égarés** (§3, acte IV) et, plus tard, les éveillés des autres eaux qui « convergent vers lui » (acte IV, dernier
paragraphe), sans les nommer.

### 3.3 Incohérence centrale pour #78

> **Tranché le 2026-12-09** : les Carapaces restent à l'acte VIII et leur alcôve n'est pas
> introduite à la fondation du refuge (acte IV). Le relevé ci-dessous reste exact ; #78 attend un
> arbitrage séparé.

#78 écrit « Après la rencontre des Carapaces et la fondation du refuge, ce peuple propose un aménagement » et demande
de « respecter le moment où le récit révèle les Carapaces ». Le refuge est un jalon de l'acte IV (creux 31 à 37 ;
vie d'index 5-6 dans la référence). Le Codex, #39, la revue Carnet et les sources artistiques placent la première
rencontre à l'acte VIII (5 à 8 offrandes ; au-delà de la vie 12 dans la référence, après tout creusé et la pierre).
Le jeu n'a, à ce jour, ni récit de rencontre ni donnée d'un peuple Carapace. Les deux prérequis nommés par #78 (« les
deux prérequis, leur ordre d'acquisition ») ne sont pas définis : seul le refuge (#74) existe comme ticket.

---

## 4. Le Souffle

### 4.1 Gain

`Renaissance.GainDeSoufflePrevu` : `floor(SOUFFLE_BASE × (pic / PRODUCTION_DE_REFERENCE)^SOUFFLE_EXPOSANT)` =
`floor(pic^0,5)`, avec `pic` = production de pic du cycle, nul si `pic <= 1`. Il est versé à la renaissance
(`RenaitreSansApprendre`), jamais en restant. Le Souffle est permanent (`Permanent.Souffle`) et ne se perd jamais.
Affichage du gain prévu : seulement avec la capacité « Lire l'eau » (`Renaissance.GainLisible`).

### 4.2 Dépenses actuelles

Seulement par les améliorations de renaissance (`Reducteur.AcheterUneAmelioration`, l. 659 ; `AcheterToutesLesAmeliorations`,
l. 566 ; prix `Economie.CoutDAmelioration` : `base × ratio^rang`) :

| Amélioration (id) | Premier rang | Ratio | Rang max |
|---|---|---|---|
| `amelioration-globale` | 2 | 4 | aucun |
| `amelioration-<espece>` (ciblée, 21) | 3 | 4 | aucun |
| `amelioration-sejour` | 5 | 100 000 | 10 |
| `amelioration-toucher` | 1 | 4 | 10 |
| `amelioration-reliques` | 50 | 6 | 4 |

Aucune dépense de Souffle ne produit de lieu, de site ou de point de reprise. Le Codex (§5) ne reconnaît
qu'un verbe pour le Souffle : « Améliorer » ; le GDD (Annexe B) a **supprimé** « le refuge comme bâti permanent à
achats » en Foi.

### 4.3 Ordre de grandeur

Aucune étude du Souffle disponible à la frontière salée n'existe dans `docs/RESULTATS.md` ni `outils/etudes/`.
La seule donnée : la télémétrie de la partie de référence (`parties.json`, `SouffleGagne` par vie) :

| Vie (index) | Souffle gagné à la renaissance |
|---|---|
| 0 | 4,98e2 |
| 1 | 9,1e5 |
| 5 | 7,0e29 |
| 9 | 1,97e69 |
| 10 | 4,1e81 |
| 11 | 6,9e94 |
| 14 | 4,26e137 |

- Ce Souffle multiplie à peu près par 10^9 à 10^13 d'une vie à la suivante. Le Souffle cumulé à l'ouverture de
  `la-frontiere` (vie d'index 10) est de l'ordre de 2e69 gagnés, **avant dépenses**. Le simulateur dépense en
  continu (le solde final est 1,12e136 pour 4,3e137 gagnés à la dernière vie), donc le solde réel n'est pas connu.
- Conséquence : tout prix fixe en Souffle (par exemple de l'ordre des constantes ci-dessus, 1 à 50) est
  négligeable à cet instant ; la seule échelle crédible est indexée sur les prix d'amélioration à ce moment
  (rangs atteints, `base × ratio^rang`) ou sur le gain prévu. #76 demande « de fixer le prix après essai sur une
  partie arrivée à cette frontière (#58) » : l'essai manque.
- Les commentaires de `Constantes.cs` (l. 270-272 : « le premier cycle rapporte ~5 Souffle, le deuxième ~1 600 ») ne
  correspondent plus à la télémétrie (498 et 9,1e5).

---

## 5. Le Carnet (#39) : ajouter et illustrer une entrée

État du code :
- Les rayons (`Jeu/UI/Succes.cs` l. 11) : `Sommaire`, `Recit`, `Tribus`, `Faune`, `Reliques`, `Savoir`.
- **Le Récit** (`Jeu/UI/JournalDuRecit.cs`) liste les **chapitres ouverts** (`Recit.Ouverts`) : actes ouverts dans l'ordre
  canonique, un lecteur, chapitre lu à l'ouverture. Texte seul : aucun champ ni appel d'illustration dans `Chapitre`
  (`Id, Acte, Declencheur`), `Textes.DuChapitre` (titre, texte) ni `JournalDuRecit`. La revue Carnet prévoit « illustration
  autorisée » dans le lecteur (`docs/UI-UX-V2-CARNET.md` §3) : spécifié, non livré.
- Ajouter une **entrée du Récit** = ajouter un `Chapitre` en queue de `Chapitres.Tous` (identifiants figés, entrées en
  queue, `Chapitres.cs`) + son texte dans `Textes.TEXTES_DES_CHAPITRES` + un acte existant (`TITRES_DES_ACTES`).
  Son déclencheur doit être un `DeclencheurDeSucces` : seuil d'état relu en fin de pas. Les chapitres sont persistés
  dans `permanent.chapitres` (`Persistance.cs` l. 233, 297, 410) ; une table plus longue se lit sur les anciennes
  sauvegardes (les entrées manquantes s'ouvrent au premier pas si le seuil est atteint).
- L'annonce « Un chapitre s'écrit : {titre}. » (`Partie.ANNONCE_DE_CHAPITRE`, `Annonces.cs`) est déjà branchée sur
  tout chapitre ouvert.
- Les autres rayons ne sont pas des registres d'entrées libres : `Bibliotheque.Tribus` (une entrée par espèce du lieu
  atteint), `Faune` (table `FAUNE` à 8 bêtes, `Scene.Faune`), `Reliques` (registre `Reliques`), `Savoir` (succès).
- **Aucun état de « site aménagé »** n'existe : `EtatPermanent` ne porte ni aménagement, ni refuge, ni Carapace. Tout
  aménagement « acquis une seule fois » demande un champ nouveau ou un seuil sur un état existant. Précédent de
  forme : `Offrandes` (`int = 0`, absent → 0, lu et écrit par `Persistance`). `Constantes.VERSION_SAVE = 2`.
- Il existe un nœud d'arbre de technique homonyme du refuge : `recrutement-refuge`, « Le refuge est connu » — renommé à l'écran « La renommée grandit » le 2026-12-09, identifiant inchangé — (rang 5 de
  la branche Recrutement, 30 espèces convaincues, `NoeudsTechnique.cs`, remise de conviction), sans lien avec le refuge de
  l'acte IV.

---

## 6. Risques et incohérences relevés

1. **Carapaces à l'acte IV contre acte VIII.** *Tranché le 2026-12-09 : acte VIII, aucune alcôve à la fondation.* Voir 3.3. #78 contredit le Codex §2, §4, le ticket #39 et la revue Carnet
   (`docs/UI-UX-V2-CARNET.md` §5). Pas de donnée du peuple dans le code.
2. **Régression contre refuge permanent.** *Tranché le 2026-12-09 : exception volontaire, Codex, GDD et noyau amendés.* Codex acte III : « Tout ce qu'il a bâti régresse », « les profondeurs
   redeviennent inaccessibles ». GDD Annexe B : le refuge bâti permanent est « Supprimé ». #73 veut une exception et demande
   d'« aligner le Codex et le GDD » : amendement à consigner avant tout développement. `LieuOuvert` lit `Cycle.PaliersOuverts`.
3. **« Relais » en collision.** *Tranché le 2026-12-09 : « la halte » pour #76.* `relais` désigne déjà la bascule de la voix vers le dialogue : `OFFRANDES_POUR_LE_RELAIS`,
   `chapitre-le-relais` (acte VIII), `Voix`. Le « relais stabilisé » de #76 est un point de reprise ; Codex et GDD §12.2 réservent
   le mot à l'esprit qui relaie.
4. **Dépense de Souffle hors lexique.** *Tranché le 2026-12-09 (D10) : plus tard, stabiliser oui, creuser jamais ; le geste exact et son prix : arbitrage séparé avec #76.* Le Codex (§5) fait du Souffle la monnaie du verbe « Améliorer » (et son contenu ne
   produit que de la production, avec « une ligne dure »). Stabiliser un relais est un second usage ; la ligne dure du Codex
   (« l'amélioration de renaissance monte la production, et c'est la seule chose qu'elle fait ») est à amender, ou le geste
   à dire autrement. #73 exclut « nouvelle monnaie » : le Souffle est la monnaie permanente, sans prix de référence à la frontière.
5. **Déclencheur d'expédition non lisible par le récit.** Voir 1.4 : aucun seuil d'état sur les retours, la relique n'est pas
   garantie (0,30), et il faut un champ permanent ou un nouveau `QuoiDeclencheur` (en queue).
6. **Une renaissance annule le voyage.** Le « retour au même endroit » de #75 suppose un voyage qui survit à la vie. Les
   expéditions du noyau, elles, sont du cycle (`EtatCycle.Expedition`) ; les durées de 12, 18 et 24 h excèdent la vie
   simulée (2.4).
7. **Tribus et destination vers le lieu précédent.** Seul `gour → noue` peut rapporter une relique (`relique-noue-1`) ; pour les
   autres lieux, le voyage « vers le précédent » est sans relique (1.2). Les destinations d'un « relais salé » sans relique
   sont du mana seul.
8. **« À l'approche de la mer scellée (acte VI) ».** Les chapitres de l'acte VI s'ouvrent à l'entrée de la Saumure (55) ;
   « l'approche » est dans la Faille, acte V. Le texte des chapitres (`la-frontiere`) dit déjà que la frontière est
   « salée » : une poche d'eau douce avant elle ne suit pas le chapitre.
9. **Poche d'eau douce contre eau pure.** Codex acte VII : « l'eau pure est la chose la plus rare de ce monde », à la
   pierre ; #76 demande de la distinguer de « la source d'eau pure ». Le jeu interdit de nommer la pierre avant l'acte VII
   (`Textes.cs` l. 276-277 : « avant l'acte VII, la pierre n'est pas nommée ») ; l'eau douce de #76 reste de l'eau douce.
10. **Mots du Codex à surveiller dans les textes.** Interdits à l'écran : `palier`, `assise`, `couche`, `zone`. Mots morts :
    `place`, `strate`, `étage`, `population`, `acclimatation`, `prestige`, `rebirth`. Le Codex §4 emploie lui-même « strate »
    (l'esprit) et « étage » (acte VII), hors écran. Dire « creux » ou le nom propre du lieu.
11. **Aucun lieu salé avant la Saumure dans le Codex** *(arbitrage séparé, avec #76)*, mais le GDD parle de gradient dès la Faille (2.3) : lever avant de
    fixer l'emplacement du relais.
12. **Ordre de #73.** Le commentaire #73 fixe #74, puis #75, puis #76 ; #78 dépend de #74 et du Carnet #39 (qui n'a pas
    d'illustration de chapitre livrée, 5). Le calendrier de référence donne le refuge (vie d'index 5-6) bien avant la
    frontière salée (10-11), soit environ 30 h de jeu simulé d'écart.
13. **Références de parité.** Ajouter un état d'aménagement ou un compteur n'est pas neutre pour `parties.json` / `donnees.json`
    si cela touche la simulation ; le récit, lui, est hors parité (`RecitTests`). Ne rien régénérer sans décision consignée.

---

## 7. Questions pour l'auteur

> **Toutes répondues le 2026-12-09 (bis)** : voir la spec du premier refuge, §11. Q2 → premier retour réussi d'une expédition des Lamproies vers le Gour (couple A), déterministe ; Q3 → l'abri est permanent sans être un point de réveil, l'expédition en cours reste annulée ; Q4 → la Saumure ; Q5 → prix en scénarios, stable, fondé sur le Souffle accessible ; Q6 → pas de voyage obligatoire de 12 à 24 h, déclencheur déterministe à étudier ; Q7 → chapitre illustré du Carnet, l'arche d'abord.

Réponses du 2026-12-09 : Q1 — acte VIII, pas d'alcôve à la fondation, le reste en arbitrage
séparé ; Q4 — le mot est **la halte**, l'emplacement de la frontière est un arbitrage séparé ; Q5 —
le Souffle pourra stabiliser, jamais creuser, prix en arbitrage séparé. Q2, Q3, Q6 (#75, #76) et
Q7 (#78, #39) restent ouvertes, hors de la première tranche ; l'arche (#74) est dessinée avec
l'élargissement de la Noue (#30).

1. **#78** : les Carapaces sont-elles révélées avant l'acte VIII, au prix d'un amendement du Codex (§2 « rien » et §4), de
   #39 et de la revue Carnet ? Sinon, quel autre peuple, ou quel autre moment, porte l'alcôve ? Et que sont « les deux
   prérequis » du ticket : refuge (#74) et quoi ?
2. **#75** : quel événement fait la « découverte » : la première relique du Gour (aléatoire, 0,30), le premier retour d'une
   expédition (nouveau compteur permanent), ou un seuil de profondeur ? Et quel couple retenir parmi A `lamproie → gour`,
   B `chabot → gour`, C `epinoche → gour` ?
3. **#75** : le voyage depuis l'abri survit-il à la renaissance, ou l'exception de #73 ne couvre-t-elle que le point de
   reprise ? Le lieu du départ doit-il rester ouvert après la renaissance sans être recreusé ?
4. **#76** : la frontière salée commence-t-elle à la Faille (GDD §6.5) ou à la Saumure (Codex, chapitre `la-frontiere`) ?
   Quel mot remplace « relais », déjà pris par l'esprit ?
5. **#76** : la ligne dure du Codex (le Souffle ne fait que monter la production) est-elle amendée pour permettre une
   dépense de Souffle qui n'est pas une amélioration ? Quelle règle de prix, vu que les gains passent de 5e2 à 1e69 en dix vies ?
6. **#76** : un voyage de 12 à 24 h doit-il produire la découverte, alors qu'il excède la vie de référence ? Sinon, quelle
   expédition plus courte ?
7. **#78 / #39** : l'écaille illustre-t-elle un chapitre nouveau du Récit (qui n'a pas d'illustration de lecteur
   livrée), ou une nouvelle forme d'entrée du Carnet ? Qui dessine l'arche (#74) en premier ?
