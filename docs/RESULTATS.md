# Simulateur IdlePond — ce qu'il a trouvé

```bash
npx tsx src/simulateur.ts   # une passe avec les constantes courantes
npx tsx src/calibreur.ts    # résout ALPHA, THETA et l'échelle
```

Le simulateur et le jeu importeront **le même noyau** (`src/noyau.ts`) et **le
même fichier de constantes**. Le harnais n'ajoute aucune règle : il remplace
seulement le joueur par une politique d'achat.

---

## Finding 1 — la boucle est invariante d'échelle

C'est le résultat principal, et il invalide une hypothèse du noyau v1.0.

Avec un reset complet (`f` = 1), des coûts géométriques (`g` = 2.4) et une
production géométrique (`D` = 2.31), **chaque cycle est le même problème à une
échelle près**. Sa durée est donc constante par construction.

| | Attendu (noyau v1.0) | Mesuré |
|---|---|---|
| Croissance par cycle | ×1.18 | **×0.94 à ×1.00** |
| Durée totale | 182 h | **37,6 h** |
| Cycle le plus long | — | 8 % du total |

Le résultat est **robuste** : il ne bouge pas quand on fait varier `ALPHA`
(0,35 à 0,65), `THETA` (0,05 à 1,2), ni la rampe de marge de contenance
(constante, +1, +2 paliers par éclosion). Le calibreur pousse systématiquement
`THETA` contre sa borne basse — il cherche à *ralentir* le jeu et n'y arrive
pas.

> **La cible de 182 h avec une croissance de 1,18 n'est pas atteignable par
> réglage. Elle est structurellement exclue.**

## Finding 2 — la croissance vient du joueur, pas de l'économie

La politique **relâchée** ne joue pas plus mal : elle joue moins souvent —
un relevé toutes les 4 h au lieu d'un achat continu.

| | Optimale | Relâchée |
|---|---|---|
| Cycle 1 | 3,0 h | 16,1 h |
| Cycle 13 | 2,7 h | 80,0 h |
| Croissance | ×0,94 | **×1,18** |
| Total | 37,6 h | **~600 h** |

C'est exactement la croissance de 1,18 que le noyau v1.0 postulait — mais elle
n'est pas dans l'économie. Elle vient de ce qu'un joueur absent **plafonne sa
contenance et perd la production au-delà**, de plus en plus souvent à mesure
que les cycles demandent plus.

> **Les 182 h n'étaient ni du temps actif ni du temps calendaire : elles
> confondaient les deux.**

Les deux chiffres à retenir désormais :

- **temps actif ≈ 38 h** — la quantité réelle de jeu que le contenu porte ;
- **temps calendaire ≈ 25 jours** — ce que vit un joueur à deux relevés par
  jour.

## Finding 3 — le noyau v1.0 n'avait pas d'amorçage

Production nulle au départ → mana nul → aucune espèce jamais débloquée. La
partie ne démarrait pas.

Corrigé par `DEBIT_HEROS` : le héros capte l'ambiant tout seul. C'est sa
mutation, donc c'est canonique, et le terme devient négligeable dès la
première espèce.

## Finding 4 — 21 espèces, pas 24

La règle « une espèce tous les 3 paliers, à partir du premier de chaque
assise » appliquée à 6/12/12/12/12/8 donne **2 + 4 + 4 + 4 + 4 + 3 = 21**.
Le chiffre de 24 du noyau v1.0 était une estimation, pas un décompte.

## Finding 5 — la loi de l'exposant de densité

Le gain de densité vaut `pointe^ALPHA` et le besoin croît en `g^paliers`. Pour
que la densité suive exactement le besoin, il faut que l'exposant du
multiplicateur vaille `1 / ALPHA`.

- exposant `< 1/ALPHA` → la densité prend du retard, les cycles s'allongent ;
- exposant `= 1/ALPHA` → compensation exacte, cycles plats ;
- exposant `> 1/ALPHA` → surcompensation, les cycles raccourcissent.

D'où le paramètre `THETA` : l'exposant vaut `THETA / ALPHA`, et `THETA` est la
**part du besoin que la densité compense**. C'est le seul bouton qui agisse
sur la forme de la courbe.

---

## Finding 6 — le Souffle ne change pas le rythme (2026-10-07)

Mesuré par `MesurePolitiquesDAmeliorationTests` (à la demande, `Explicit`) : quinze cycles,
graine 7, quatre façons de dépenser le Souffle.

| Politique | Rangs achetés | Ciblée max | Cycle 1 | Cycle 5 | Cycle 10 | Cycle 15 | Fond atteint | Pic du cycle 15 |
|---|---|---|---|---|---|---|---|---|
| la moins chère d'abord (actuelle) | 3476 | 158 | 3,1 h | 4,5 h | 7,0 h | 8,9 h | cycle 13 | 8,8e192 /s |
| la moitié en réserve | 3446 | 157 | 3,1 h | 4,5 h | 7,0 h | 8,9 h | cycle 13 | 1,2e192 /s |
| la globale seule | 90 | 0 | 3,1 h | 4,5 h | 7,0 h | 8,9 h | cycle 13 | 8,5e108 /s |
| la plus profonde + la globale | 924 | 157 | 3,1 h | 4,5 h | 7,0 h | 8,9 h | cycle 13 | 3,4e189 /s |

**Les améliorations de renaissance changent l’échelle des nombres de 84 ordres de grandeur, et le rythme de
zéro.** Durées de cycle, jeu actif (90,9 h) et cycle du fond sont identiques au dixième
d'heure. La raison : le joueur simulé rentre dans l'œuf quand l'acquis de séjour atteint
95 % de son maximum, et l'acquis monte avec le **temps** (`τ₀`), pas avec la production.
C'est le Finding 1 vu de l'autre côté : la boucle est invariante d'échelle, et le Souffle est
une échelle.

**Contre-épreuve : renaître dès qu'on est bloqué.** Même mesure, `FractionDeSaturationPourRenaitre
= 0`. Les cycles dégénèrent (≈ 0 h chacun après le premier, le fond n'est jamais atteint,
1,0 h de jeu actif en quinze cycles) : le blocage tombe presque aussitôt après chaque retour
dans l'œuf. C'est donc bien l'acquis de séjour, borné par le temps, qui donne sa longueur au
cycle — et aucune politique d’amélioration n’y touche.

**Ce que ça défait.** La roadmap (chantier 2) tenait que « tant que la politique de dépense
n'est pas actionnée, toute mesure d'équilibrage en aval est suspecte ». Pour le rythme,
non : la politique ne le touche pas.

**Ce que ça ouvre — une question de design, pas de calibrage.** Dans cette économie, le
Souffle ne fait rien gagner de perceptible **en temps** : il grossit les chiffres. Si le
joueur doit sentir qu'il progresse (consigne « idle incrémental avant tout »), il faut
qu'une dépense de Souffle raccourcisse quelque chose — par exemple que l'acquis de séjour
monte plus vite, ou que la renaissance devienne rentable plus tôt. À trancher avec l'auteur.

---

## Finding 7 — les bonus ne changent pas le rythme non plus, et ils ne sont pas un choix (2026-11-13)

Mesuré par `MesureDesBonusTests` (à la demande, `Explicit`) : six cycles, graine 7, contenu
borné aux 18 paliers livrés. Le joueur simulé prend le bonus ouvert le moins cher s'il coûte
au plus une part donnée de son mana (`Politique.PartDuManaPourUnBonus`) ; les deux verbes sont
laissés de côté, le simulateur achetant déjà en continu.

| Politique | Cycle 1 | Cycle 2 | Cycle 3 | Paliers (cycles 1 / 2 / 3) | Rangs tenus (cycles 1 / 2 / 3) | Pic du cycle 3 |
|---|---|---|---|---|---|---|
| aucun bonus | 3,12 h | 3,48 h | 3,72 h | 10 / 15 / 18 | 0 | 2,7e19 /s |
| au plus 10 % du mana | 3,15 h | 3,55 h | 3,73 h | 11 / 16 / 18 | 41 / 60 / 69 | 1,9e21 /s |
| au plus 50 % du mana | 3,15 h | 3,55 h | 3,73 h | 11 / 16 / 18 | 51 / 66 / 70 | 3,7e21 /s |
| dès qu'il est payable | 3,13 h | 3,55 h | 3,73 h | 11 / 16 / 18 | 54 / 67 / 70 | 3,8e21 /s |

**Trois constats.**

- **Un palier de plus par vie, et c'est tout.** Les bonus font gagner un palier aux cycles 1 et
  2 ; les durées ne bougent pas d'un dixième d'heure. Même cause qu'au Finding 6 : la vie dure
  ce que dure l'acquis de séjour.
- **Tout est acheté, à chaque vie.** Le registre porte 70 rangs hors verbes ; le joueur en tient
  41 à 54 dès la première vie et 69 ou 70 à la troisième. Aux prix actuels (`COUT_DE_BONUS_RELATIF
  = 1`, `RATIO_COUT_DE_BONUS = 2`), un bonus n'est pas une décision : c'est une case à cocher de
  plus à chaque redescente.
- **Les nombres, eux, bougent** : le pic est multiplié par 3 à la première vie, par ~140 à la
  troisième.

**Lecture de la part bloquée.** La mesure rend aussi la part de la vie passée sans pouvoir
creuser : 84 % au cycle 1 (74 % en achetant tout), 94 à 98 % ensuite. Ces chiffres sont gonflés
par la borne des 18 paliers — une fois tout creusé, la vie entière compte comme bloquée — et ne
se comparent pas à la table de l'amendement v1.3, mesurée sur 62 paliers.

**Décidé le 2026-11-13 : des prix plus raides.** `RATIO_COUT_DE_BONUS` passe de 2 à 6 (un rang
de plus coûte à peu près deux paliers de plus). Même mesure, rangs tenus à la fin des vies
1 / 2 / 3, sur 70 :

| Ratio | Acheteur prudent (10 % du mana) | Acheteur avide (dès que payable) |
|---|---|---|
| 2 | 41 / 60 / 69 | 54 / 67 / 70 |
| **6** | **23 / 43 / 58** | **32 / 54 / 65** |

La première vie en tient moins de la moitié : il y a un ordre à choisir. **Limite, mesurée :**
dès la quatrième vie les 70 rangs sont tenus quand même, parce que les prix sont ancrés sur des
paliers livrés et que la production les dépasse. Aucun ratio ne l'empêche ; ce sont les lieux
suivants qui redonneront des rangs chers. Les durées ne bougent toujours pas.

---

## Finding 8 — l'amélioration de séjour est le premier achat qui change le rythme (2026-11-13)

Décision de l'auteur, après les Findings 6 et 7 : une amélioration de renaissance de plus,
**le séjour**, qui raccourcit le temps caractéristique de l'acquis (`τ × (1 − 0,1)^rang`, dix
rangs au plus, donc `τ × 0,35` au dernier). Elle ne monte aucune production et ne baisse aucun
coût. Son rang ne change qu'à l'achat : la forme exponentielle de l'acquis reste exacte en un
pas, et un test d'équivalence de pas le garde.

Mesuré par `MesurePolitiquesDAmeliorationTests`, quinze cycles, graine 7, politique « le séjour
d'abord, puis la moins chère » :

| | Cycle 1 | Cycle 5 | Cycle 10 | Cycle 15 | Fond atteint | Jeu actif |
|---|---|---|---|---|---|---|
| sans le séjour (les quatre politiques du Finding 6) | 3,1 h | 4,5 h | 7,0 h | 8,9 h | cycle 13 | 90,9 h |
| le séjour d'abord, ratio de prix 1 000 | 3,1 h | 2,7 h | 2,4 h | 3,1 h | cycle 13 | 40,7 h |
| le séjour d'abord, ratio de prix 100 000 (retenu) | 3,1 h | 3,3 h | 2,4 h | 3,1 h | cycle 13 | 44,8 h |

**Ce que ça montre.** Pour la première fois, une dépense de Souffle se lit en heures : la
descente complète passe de 91 h à 45 h, et le fond reste au cycle 13. Le ratio de prix ne
déplace que le moment où les rangs tombent (plus tard à 100 000) ; la durée totale tient à la
part par rang et au rang maximal.

**Ce que ça ouvre.** Avec les dix rangs, les vies redeviennent presque plates (2,4 à 3,3 h) :
la croissance voulue par `CROISSANCE_DU_SEJOUR_PAR_PALIER` est en grande partie rachetée. Deux
réglages restent à trancher avec l'auteur : la **durée totale visée** (45 h, 91 h, ou entre les
deux — une part de 5 % par rang donnerait `τ × 0,60`), et si les dernières vies doivent rester
plus longues que les premières.

**Parité.** Les politiques historiques du simulateur n'achètent pas le séjour : les parties de
référence se rejouent au bit près. Seul `donnees.json` gagne l'entrée du registre.

---

## Finding 9 — l'arbre de technique, mesuré (2026-11-13)

Les trente nœuds du noyau v1.0 §6.2 sont transcrits (`NoeudsTechnique.cs`) et appris par
l'usage, sans achat. Les calendriers des deux branches bornées et les couples (A, B) des trois
autres ont été posés par le calcul (`Technique.cs`) ; `MesureDeLArbreTests` dit à quelle vie
chaque nœud tombe au simulateur, graine 7.

| Branche | Rang 1 | Rang 2 | Rang 3 | Rang 4 | Rang 5 |
|---|---|---|---|---|---|
| Creusement | vie 1 | vie 1 | vie 2 (la file) | vie 5 | **vie 11** (galeries connues) |
| Amélioration (avant le 2026-11-14) | vie 1 | vie 1 (la main sûre) | vie 4 | vie 10 (l'élan) | **jamais en 15 vies** (tout le monde suit) |
| Amélioration (réglée le 2026-11-14) | vie 1 | vie 1 (la main sûre) | vie 3 | vie 5 (l'élan) | vie 10 (tout le monde suit) |
| Recrutement | vie 1 | vie 2 (les habitudes tiennent) | vie 3 | vie 4 | vie 5 |
| Renaissance | vie 1 | vie 2 (lire l'eau) | vie 4 | vie 6 | vie 9 (le chemin connu) |
| Entretien | — | — | — | — | — |
| Construction | — | — | — | — | — |

Sur le contenu livré (18 paliers, 8 vies) : les deux derniers nœuds de Creusement et
d'Amélioration et le dernier de Renaissance ne tombent pas ; le reste comme ci-dessus, « le
refuge est connu » à la vie 6 au lieu de 5.

**Ce que ça montre.**

- **Le rythme ne bouge presque pas.** Quinze vies : 92,0 h de jeu actif contre 90,9 h avant
  l'arbre ; 3,2 / 4,5 / 7,1 / 8,9 h aux vies 1, 5, 10 et 15 ; fond à la vie 13. Avec le séjour
  d'abord : 43,9 h contre 44,8 h. L'arbre baisse des coûts et automatise : il ne raccourcit
  rien, c'est l'acquis de séjour qui donne sa longueur à une vie (Findings 6 à 8).
- **Deux verbes arrivent trop tard.** « Galeries connues » à la vie 11 et « Tout le monde suit »
  jamais : ce sont pourtant ceux qui soulagent la redescente. Les couples (A, B) de Creusement
  (3,8 ; 60) et d'Amélioration (1,9 ; 140) sont à resserrer.
  **Réglé le 2026-11-14, pour Amélioration seule.** Le noyau §6.1 veut que « le joueur finisse
  par tout avoir, mais pas avant l'assise V ». « Galeries connues » tombe au début de la vie 11,
  vers le palier 52 : c'est l'assise V (paliers 43 à 54), donc Creusement est déjà à sa place
  et ne bouge pas. Amélioration, elle, ne rendait que 125 points sur 167 en quinze vies. Son
  compteur grossit d'environ ×50 par vie (4e6 à la fin de la vie 1, 6e20 à la fin de la vie 9) ;
  le couple (4,3 ; 20 000) garde la main sûre vers 1e6 de mana dépensé et pose le dernier nœud
  vers 1,5e21, à la vie 10. Les durées de vie ne bougent pas. Un test garde les deux derniers
  nœuds en assise V (`BranchesDeLArbreTests`).
- **Entretien n'est pas mesuré** : le simulateur ne s'absente jamais. Ses moments (6 h, 23 h,
  65 h, 184 h, 640 h d'absence créditée) ne viennent que du calcul.
- **Construction est muette** : rien ne crédite son compteur tant que temples et portails
  n'existent pas.

**Ce que la mesure ne dit pas.** Le simulateur achète en continu et ne fait pas tourner les
verbes : il mesure QUAND un nœud tombe, pas ce que le verbe change pour un joueur. Ça, seule
une vraie partie le dira (`telemetrie.jsonl`).

---

## Finding 10 — le toucher ne comptait qu'au début de la première vie ; il hâte désormais le séjour (2026-11-14)

Le simulateur sait toucher (`Politique.ToucherParSeconde`, 0 par défaut : la parité ne bouge
pas). Une cadence donne autant de touchers par seconde ACTIVE, appliqués par
`Reducteur.Toucher(etat, fois)`, la même règle que le jeu ; les achats comptent ce qu'ils
ajoutent au toucher. Mesuré par `MesureDuToucherTests` (à la demande), graine 7,
`BASE_DU_TOUCHER = 0,1`, achat continu. La valeur d'un toucher étant linéaire en la base, le
tableau se lit aussi comme un balayage de la base à cadence fixe.

| Cadence | Paliers à 15 min | Premier blocage, vie 1 | Part du toucher, 15 premières min | Durée de la vie 1 | Premier blocage, vies 2 / 5 / 15 | Jeu actif, 15 vies |
|---|---|---|---|---|---|---|
| aucun toucher | 3 | 30 min | 0 % | 3,13 h | 3 / 1 / 1 min | 92,0 h |
| 1 par seconde | 3 | 24 min | 23 % | 3,15 h | 3 / 1 / 1 min | 92,0 h |
| 2 par seconde | 5 | 19 min | 29 % | 3,17 h | 3 / 1 / 1 min | 92,1 h |
| 10 par seconde (la borne du jeu) | 9 | 10 min | 8 % | 3,18 h | 3 / 1 / 1 min | 92,1 h |

**Trois constats.**

- **Le rythme ne bouge pas, à aucune cadence.** Les durées de vie et le fond (vie 13) sont
  ceux du Finding 9. Même cause qu'aux Findings 6 et 7 : la vie dure ce que dure l'acquis de
  séjour. La première vie s'allonge même de 2 à 3 minutes, parce que le joueur, plus riche plus
  tôt, creuse un palier de plus avant d'être bloqué.
- **Le toucher ne compte qu'avant le premier blocage de la première vie.** Il y fait jusqu'à
  un tiers du mana et avance le blocage de 30 à 10 minutes. Ensuite la contenance décide, pas
  le mana : dès la vie 2, la mare est bloquée en 1 à 3 minutes, et un toucher ne remplit qu'une
  mare déjà pleine. La part retombe aux fortes cadences pour la même raison : plus vite pleine.
- **L'amélioration du toucher est un puits de Souffle.** Achetée « la moins chère d'abord »,
  elle monte au rang 225 en quinze vies (ratio de prix 4) et n'achète rien de mesurable ; le
  Souffle de la vie 15 baisse de 0,5 %.

**Conséquence.** `BASE_DU_TOUCHER` ne peut pas casser le rythme mesuré : elle ne règle que la
première demi-heure. Le plancher de cadence (un toucher toutes les deux secondes) y est
cohérent. Mais après la première vie, toucher ne sert à rien, et l'amélioration du toucher non
plus. C'est une question de design, pas de réglage : un geste qui meurt à la vie 2 doit soit
gagner un rôle que la contenance ne borne pas, soit assumer d'être un geste de découverte.

**Tranché le 2026-11-14 : le toucher hâte le séjour** (spec
`2026-11-14-le-toucher-hate-le-sejour-design.md`). Un toucher fait avancer l'acquis de 0,25 s par
la courbe du temps, plus 10 % par rang de l'amélioration du toucher, bornée à 10 rangs. Même
mesure, mêmes réglages :

| Cadence | Vie 1 | Vie 2 | Vie 5 | Vie 15 | Jeu actif, 15 vies | Fond | Rang du toucher | Souffle, vie 15 |
|---|---|---|---|---|---|---|---|---|
| aucun toucher | 3,13 h | 3,48 h | 4,52 h | 8,90 h | 92,0 h | vie 13 | 0 | 5,58e136 |
| 1 par seconde | 2,52 h | 2,63 h | 3,02 h | 5,93 h | 62,2 h | vie 13 | 10 | 7,08e136 |
| 2 par seconde | 2,10 h | 2,12 h | 2,27 h | 4,45 h | 47,1 h | vie 13 | 10 | 7,08e136 |
| 10 par seconde (la borne) | 0,90 h | 0,83 h | 0,77 h | 1,48 h | 16,1 h | vie 13 | 10 | 7,92e136 |

- **Le toucher compte à chaque vie.** La première vie suit le dosage choisi (×1,49 à deux par
  seconde) ; les suivantes vont plus vite encore, l'amélioration au rang 10 doublant le séjour
  d'un toucher.
- **Le fond ne bouge pas** (vie 13), et le Souffle ne baisse pas : il monte même un peu, parce
  que le Souffle ne se dépense plus dans un puits.
- **L'amélioration du toucher est tenue dès la deuxième vie** (dix rangs, ratio de prix 4) :
  c'est un choix de la première renaissance, plus un puits.
- **À la borne, quinze vies tiennent en 16 h de jeu actif.** Un autoclicker à dix touchers par
  seconde divise la partie par près de six. C'est le prix de « hâter le séjour » ; si c'est
  trop, le levier est `SECONDES_DE_SEJOUR_PAR_TOUCHER`, ou une borne propre au séjour gagné par
  seconde, plus basse que celle des touchers.

---

## Finding 11 — l'absence finissait les vies à la place du joueur ; elle ne fait plus avancer le séjour (2026-11-15)

`MesureDeLEntretienTests` fait ce que le simulateur ne faisait pas : un joueur part et revient. Une
présence (`Simulateur.JouerUnePresence`, la politique par défaut, sans toucher), puis le vrai
crédit du jeu (`HorsLigne.Crediter`), en boucle, jusqu'à quinze renaissances. Graine 7, monde entier.

**Avant.** L'absence créditée faisait avancer le séjour comme une présence. Une vie de trois à
six heures tenait dans une absence : le joueur finissait à peu près une vie par retour.

| Profil | Quinze vies en | Présence |
|---|---|---|
| Toutes les heures (5 min, puis 1 h) | 4,2 jours | 7,7 h |
| Quatre fois par jour (10 min, puis 6 h) | 5,7 jours | 3,7 h |
| Deux fois par jour (10 min, puis 12 h) | 8,1 jours | 2,7 h |
| Une fois par jour (15 min, puis 24 h) | 16,2 jours | 4,0 h |

**La décision** (utilisateur, 2026-11-15) : le jeu doit garder une vraie phase active. Absent, le
mana monte, mais **le séjour ne bouge plus** (`Reducteur.TickDetaille(…, absent: true)`) : la
mare se remplit jusqu'à ce qu'on portait en partant, et pas plus. Le mur de fin de vie ne
s'atteint qu'en jouant. Le simulateur s'absente de la même façon entre deux relevés.

**Après.** La présence nécessaire ne dépend plus du rythme : c'est le séjour, 92 h sans toucher.

| Profil | Quinze vies en | Présence | Absence créditée |
|---|---|---|---|
| Toutes les heures (5 min, puis 1 h) | 50 jours | 92 h | 1 108 h |
| Quatre fois par jour (10 min, puis 6 h) | 142 jours | 92 h | 3 324 h |
| Deux fois par jour (10 min, puis 12 h) | 281 jours | 92 h | 6 624 h |
| Une fois par jour (15 min, puis 24 h) | plus d'un an (14 vies en 366 jours) | 90 h | 8 568 h |

**Ce que ça ouvre, et c'est une décision de design.**

- **L'absence ne vaut presque plus rien.** La mare est pleine en une à trois minutes (Finding 10) :
  six heures dehors rapportent ce que rapportent trois minutes. Le jeu n'est plus un idle au sens
  du calendrier ; c'est 92 h devant l'écran, 47 h à deux touchers par seconde.
- **Être présent, c'est encore attendre.** La mare est bloquée 94 à 98 % d'une vie (Finding 10) :
  la présence que la règle exige se passe devant une mare pleine, à toucher. La phase active
  demandée n'existe que si quelque chose s'y joue.
- **Le levier, s'il faut doser** : faire avancer le séjour en absence à une fraction de sa vitesse
  au lieu de zéro. Non mesuré.

**La branche Entretien.** Son compteur est l'absence créditée, qui a changé d'échelle. Avec le
couple d'origine (84 ; 100), nœuds à 6, 22, 65, 182 et 630 h :

| Profil | Le peuple continue | Ce qui s'est passé pendant |
|---|---|---|
| Toutes les heures | vie 5 | vie 11, assise VI |
| Quatre fois par jour | vie 2 | vie 5, assise III |
| Deux fois par jour | vie 1 | vie 3, assise III |
| Une fois par jour | vie 2 | vie 3, assise III |

Le dernier nœud tombe donc avant l'assise V pour trois profils sur quatre (§6.1). Un couple
(1750 ; 1000), réglé le même jour sous l'ancienne règle, faisait tout tomber dans la première vie
sous la nouvelle : il a été retiré. **Entretien reste à régler**, une fois la règle d'absence
arrêtée — et aucun couple ne tiendra le §6.1 pour tous les rythmes, puisque le compteur mesure
l'absence et non la profondeur.

## Finding 12 — un séjour dégressif en absence (2026-11-27)

**La décision** (auteur, 2026-11-27). Sous la règle du Finding 11, l'absence ne valait presque
rien, et quinze vies demandaient 92 h de présence devant une mare pleine. Une part fixe a d'abord
été mesurée — au quart, quinze vies en 13 à 26 jours ; au dixième, en 23 à 47 jours —, puis
l'auteur a préféré un **buffer dégressif**, avec un premier palier long « pour que le joueur n'ait
pas la sensation de s'ennuyer » : absent, le séjour avance à **½ pendant les deux premières
heures, ¼ jusqu'à huit heures, 1/10 au-delà** (`Constantes.BORNES_DU_SEJOUR_EN_ABSENCE_HEURES`,
`PARTS_DU_SEJOUR_EN_ABSENCE`, `Reducteur.SejourDAbsence`). Une heure dehors vaut 30 min de séjour,
une nuit de 8 h en vaut 2 h 30, une journée 4 h 06 (sous le plafond d'absence de 6 h, puis 12 h
et 24 h avec la relève et la veille). Le simulateur, qui découpe l'absence en pas, compte le
palier depuis le départ (`dejaAbsentSecondes`) : la fonction est additive.

Le toucher reste tel quel (décision du même jour) : dix touchers par seconde divisent toujours la
partie présente par six. La durée visée sans absence reste ≈ 45 h, le séjour acheté en priorité.

**Après** (`MesureDeLEntretienTests`, graine 7, monde entier, sans toucher) :

| Profil | Quinze vies en | Présence | Absence créditée |
|---|---|---|---|
| Toutes les heures (5 min, puis 1 h) | 7,5 jours | 13,9 h | 167 h |
| Quatre fois par jour (10 min, puis 6 h) | 12,8 jours | 8,3 h | 300 h |
| Deux fois par jour (10 min, puis 12 h) | 19,3 jours | 6,3 h | 432 h |
| Une fois par jour (15 min, puis 24 h) | 31,3 jours | 7,8 h | 624 h |

**La branche Entretien** a changé d'échelle avec l'absence créditée : sous (84 ; 100), le dernier
nœud demandait 630 h et ne tombait plus. Réglée à **(1000 ; 1250)** — nœuds à 6, 21, 54, 114 et
227 h —, « Ce qui s'est passé pendant » tombe à la vie 8 (une fois par jour, assise IV), 10 (deux
fois, assise V), 13 (quatre fois, assise VI), jamais pour le profil horaire, qui ne dort pas.

**Ce qui reste.** La partie est désormais courte en calendrier (une à cinq semaines) : à juger
en jouant, `telemetrie.jsonl` à l'appui. L'avance rapide de la publicité, « calculée comme une
absence », vaut de nouveau quelque chose : à redéfinir avec cette règle.

---

## Finding 13 — les expéditions mesurées (2026-11-28)

**Le contexte.** Les expéditions et les reliques sont construites (branche `expeditions`) : une
tribu convaincue part pour un lieu ouvert, rapporte du mana et peut-être une relique ; l'exploit
d'un lieu en donne une autre. Toutes les valeurs [P] — durées, chances, part de mana, bonus des
reliques — sont des **graines non réglées** : elles seront fixées avec l'auteur, ce tableau en main.
Le simulateur sait jouer les expéditions (`Politique.PartirEnExpedition`, désactivée par défaut :
la parité ne bouge pas) : à chaque relevé, après les achats, il envoie la tribu la moins productive
qui a une relique à rapporter, vers le lieu le plus profond qui en a.

**Pourquoi les jours ne bougent guère.** `Simulateur.DoitRenaitre` demande `EstBloque` ET un
acquis de séjour d'au moins 0,95·A∞. Le séjour suit A∞ + (A − A∞)·exp(−séjour/τ), où le séjour est du
temps seul et τ ne dépend que de `TAU_SEJOUR_HEURES`, de `CroissanceDuSejourParPalier^ProfondeurMaxAtteinte`
et de l'amélioration de séjour. La production ne décide que de l'instant où `EstBloque` tient pour la
première fois, bien avant les 95 % : la longueur d'un cycle est τ·ln(20) quoi que fasse la production.
Un bonus de relique ne peut donc déplacer le calendrier que par τ : par `ProfondeurMaxAtteinte`, ou
par l'amélioration de séjour, achetée au Souffle — un Souffle plus gros peut l'acheter plus tôt.

**Mesure** (`MesureDesExpeditionsTests`, graine 7, monde entier, sans toucher, quinze vies, avec et
sans expéditions : « sans / avec »). La base « sans » contient déjà les reliques d'exploit, qui
tombent d'elles-mêmes en jeu simulé ; seul l'écart tient aux expéditions. Reliques : total (dont
d'expédition), sur 6 (4). Production et Souffle en log10 ; paliers et pic : moyenne des quinze cycles
de la télémétrie. « Premier bloqué » : heure de cycle où `EstBloque` tient d'abord, moyenne ; relevé
seulement en présence continue.

| Profil | Jours | Présence (h) | Reliques | Paliers ouverts | Profondeur max | Pic de production | Souffle gagné total | Premier « bloqué » (h) |
|---|---|---|---|---|---|---|---|---|
| Présence continue | 3,83 / 3,83 | 92,0 / 92,0 | 2 (0) / 6 (4) | 40,6 / 40,6 | 62 / 62 | 112,40 / 112,35 | 136,98 / 136,96 | 0,07 / 0,08 |
| Toutes les heures (5 min, puis 1 h) | 7,54 / 7,54 | 13,9 / 13,9 | 2 (0) / 6 (4) | 40,8 / 40,8 | 62 / 62 | 112,64 / 112,73 | 137,42 / 137,57 | — |
| Quatre fois par jour (10 min, puis 6 h) | 12,85 / 12,85 | 8,3 / 8,3 | 2 (0) / 6 (4) | 41,0 / 41,0 | 62 / 62 | 111,53 / 111,53 | 136,80 / 136,81 | — |
| Deux fois par jour (10 min, puis 12 h) | 19,26 / 19,26 | 6,3 / 6,3 | 2 (0) / 5 (3) | 41,0 / 41,0 | 62 / 62 | 111,36 / 111,37 | 136,52 / 136,53 | — |
| Une fois par jour (15 min, puis 24 h) | 31,32 / 31,32 | 7,8 / 7,8 | 2 (0) / 6 (4) | 41,0 / 41,0 | 62 / 62 | 112,28 / 112,28 | 137,12 / 137,12 | — |

**Ce que dit le tableau.** Les jours identiques ne disent pas « les reliques n'ont aucun effet » : ils
disent que la durée est insensible à la production. Les colonnes de production, elles, bougent, mais
peu : de l'ordre du centième de log10 à ±0,15 sur le pic et le Souffle, dans les deux sens (en présence
continue, le pic baisse de 0,05, probablement parce qu'une tribu absente cesse de produire ; aux rythmes espacés ou
horaires, les reliques gagnées font monter ou stagner). Les paliers ouverts et la profondeur (62
partout, le monde entier est creusé) ne bougent pas : aucun levier de calendrier ne passe par là.

**Ce que ce tableau mesure, et non.** Il ne peut PAS garder la durée de la partie contre les bonus de
relique : celle-ci est fixée par τ. Il mesure l'effet des reliques sur la production et le Souffle, et
combien de reliques chaque rythme rapporte. Le but « ne pas raccourcir la partie » tient par
construction tant que les reliques n'agissent pas sur τ : ni sur la profondeur, ni sur le Souffle au
point d'avancer l'achat de l'amélioration de séjour.

**Ce qui reste.** Régler les [P] avec l'auteur, ce tableau en main : durées et chances (aux rythmes
lents, deux fois par jour ne rapporte que trois reliques d'expédition, une fois par jour quatre), part
de mana et bonus des reliques (effet sur la production et le Souffle : faible, de l'ordre de 0,1 en
log10). Le simulateur ne part qu'à la présence, jamais en s'en allant.

**Le seuil (2026-11-28).** Les expéditions ne s'ouvrent plus à la percée vers le Gour (palier 7) mais à
douze paliers de profondeur (`PROFONDEUR_DES_EXPEDITIONS`, milieu du Gour). Le tableau ci-dessus a été
relevé de nouveau avec ce seuil : seules les colonnes de reliques, de pic et de Souffle bougent un peu,
la durée reste celle de τ. Le profil de mesure part plus tard dans la vie, donc rapporte parfois une relique de plus.

---

## Finding 14 — trois lieux livrés : ce que l'Aven change, mesuré (2026-12-01)

Les six mesures à la demande relancées après la livraison de l'Aven (30 paliers livrés, 10 tribus,
86 rangs de bonus, 9 reliques), graine 7, sous .NET. Rien n'a été réglé : c'est un relevé.

**1. Le contenu livré dure deux fois plus de vies.** Vies au contenu livré (`MesureDeLArbreTests`,
achat continu) : 3,1 · 3,5 · 3,8 · 4,2 · 4,5 · 4,7 · 4,7 · 4,7 h. Le fond du livré tombe à la **vie
6** (paliers ouverts 11 / 15 / 19 / 24 / 28 / 30), contre la vie 3 avec 18 paliers (Finding 7 : 10 /
15 / 18). Six vies font **23,8 h** de jeu actif avant que la descente ne bute sur le fond, contre
≈ 10 h. Sur le monde entier, rien ne bouge : 92,0 h, 3,1 / 4,5 / 7,1 / 8,9 h aux vies 1, 5, 10, 15,
fond à la vie 13 (la durée d'une vie est τ, Finding 13).

**2. L'Aven redonne des rangs chers, comme le Finding 7 le prévoyait.** Rangs de bonus tenus à la
fin des vies (`MesureDesBonusTests`, sur 86) :

| Politique | Vie 1 | Vie 2 | Vie 3 | Vie 4 | Vie 5 | Vie 6 |
|---|---|---|---|---|---|---|
| au plus 10 % du mana | 23 | 43 | 58 | 68 | 76 | 84 |
| dès qu'il est payable | 32 | 54 | 65 | 73 | 82 | 87 |

Avec 18 paliers, tout était tenu dès la quatrième vie ; il faut maintenant la sixième. Les bonus
de l'Aven, ancrés sur les paliers 20 à 25, restent un choix deux vies de plus. Les durées, elles,
ne bougent pas (23,8 h sans bonus, 24,1 h en achetant tout) : un palier de plus par vie, comme avant.

**3. L'arbre tombe aux mêmes vies.** Sur le contenu livré (8 vies), les nœuds tombent aux mêmes vies
qu'avec 18 paliers ; les trois derniers (Galeries connues, Tout le monde suit, Le chemin connu)
ne tombent toujours pas — ils sont en assise V par construction (§6.1). La vie 3 du monde entier
se termine désormais dans l'Aven (palier 19), la vie 5 aussi (28).

**4. Entretien et toucher : inchangés.** Mêmes jours qu'au Finding 12 (« Ce qui s'est passé
pendant » à la vie 8 pour un passage par jour, 10 pour deux, 13 pour quatre ; jamais en quinze vies
pour un passage par heure, qui ne cumule que 167 h créditées sur 227). Toucher : 92,0 / 74,2 / 62,2 /
47,1 / 27,3 / 16,1 h de jeu actif de 0 à 10 touchers par seconde, comme au Finding 10.

**5. Expéditions : une relique de plus à prendre, aucune durée qui bouge.** Les jours sont identiques
avec et sans (τ). Reliques d'expédition rapportées en quinze vies, sur 6 : 3 en présence continue,
4 aux rythmes horaire, quatre fois et deux fois par jour, 2 une fois par jour (les six heures de
l'Aven ne rentrent qu'aux passages espacés). Pic et Souffle : à ±0,06 log10.

**Ce que ça ouvre.** Le contenu livré tient maintenant six vies et ≈ 24 h de jeu actif — assez
pour une vraie partie de plusieurs jours avant le fond (chantier 1). Les bonus redeviennent un
choix sur deux vies de plus. Rien ne demande de réglage avant d'avoir joué.

---

## Finding 15 — le prix du refuge sous les racines, mesuré (2026-12-09)

Mesure `MesureDuRefugeTests.Mesurer_le_prix_et_l_effet_du_refuge` (10 cycles, graine 7, contenu complet ; politique qui épargne pour aménager dès la proposition, sinon identique au simulateur de référence). Prix = facteur × coût de base du creux 37. Le refuge est proposé à la vie 7 (chapitre « Un endroit ») ; le mana y vaut alors 7,0 × 10¹⁴, le creux suivant coûte 1,64 × 10¹⁵ ; la contenance, et non la production, borne ce qui est payable.

| Facteur | Prix | Vie payée | Attente après la proposition | Part de la vie bloquée | Du paiement au creux suivant |
|---|---|---|---|---|---|
| 0,1 | 2,9 × 10¹⁴ | 7 | 0 h | 0 % | 1,17 h |
| 0,2 | 5,8 × 10¹⁴ | 7 | 0 h | 0 % | 1,17 h |
| 0,25 | 7,3 × 10¹⁴ | 7 | 0,03 h | 1 % | 1,13 h |
| **0,3** | **8,8 × 10¹⁴** | **7** | **0,17 h** | **3 %** | **1,00 h** |
| 0,4 | 1,2 × 10¹⁵ | 7 | 0,50 h | 9 % | 0,67 h |
| 0,5 | 1,5 × 10¹⁵ | 7 | 0,88 h | 16 % | 0,28 h |
| 1 | 2,9 × 10¹⁵ | 8 | 5,0 h (vie suivante) | 1 % | 0,02 h |

Les vies 8 à 10 sont identiques, durée, creux, pic et Souffle, avec ou sans refuge : le réveil à six creux ne change rien au rythme mesuré, une vie y revenant de toute façon en quelques minutes.

**Décision (critères de l'auteur du 2026-12-09)** : `FACTEUR_DE_PRIX_DU_REFUGE = 0,3`. Payable dans la vie de la découverte, environ 3 % de la vie bloquée (sous les 10 %), un prix d'environ la moitié du creux suivant : un vrai choix entre creuser et aménager, sans attente excessive. Impact sur les vies suivantes : nul à cette mesure. Les parties de référence ne bâtissent pas le refuge (D11, `PartDuManaPourAmenager = 0`) : parité inchangée. À confirmer sur une vraie partie (`outils/lire_releve.py`), le rythme du toucher réel pouvant décaler l'attente.

## Finding 16 — le rendement variable des expéditions ne change pas le rythme (2026-12-09)

Décision de l'auteur (#65, Q8) : R entier de 95 à 125 %, équiprobable, au lieu de K = 1,20 fixe.
Mesure `MesureDesExpeditionsTests` (quinze vies, graine 7, cinq profils de présence), relancée
**sous .NET 8 hors de l'éditeur** (`outils/dotnet/IdlePond.Pur.csproj`) avant et après le
changement : **le tableau est identique** à la deuxième décimale — jours, présence, reliques (3 à 4
d'expédition selon le profil), paliers moyens, profondeur, pic de production et Souffle (log10).
Attendu : le mana d'une expédition pèse peu devant une production qui croît d'un facteur 10¹¹⁰ sur
la partie, et les tirages des reliques sont restés les mêmes (même graine, même ordre ; le
rendement se lit sur la graine salée sans avancer le flux). Le retour brut moyen baisse de 8,33 %
voyage par voyage ; cela ne se voit pas à l'échelle d'une partie simulée. Ce qui reste à éprouver
est le **ressenti** d'une série de retours modestes, en vraie partie. Aucune référence de parité ne
bouge (les parties de référence n'envoient pas d'expédition) : les 462 tests purs passent, parité
comprise.


## Finding 17 — la Noue ne règle pas le rythme ; aucun prix fixe ne tient deux vies (2026-12-12)

Mesure `MesureDeLaNoueTests` (#162 ; huit vies, graine 7, refuge aménagé dès sa proposition, sous
.NET 8), étude complète : [`etudes/2026-12-12-mesure-noue.md`](etudes/2026-12-12-mesure-noue.md).
Deux catalogues (le registre, et le candidat « production seule » de la revue du 2026-12-12, émulé),
quatre ratios (×2, ×3, ×4, ×6), cinq façons d'acheter, avec ou sans le reste des bonus.

- **La Noue vit 25 minutes, puis une.** Creusée à 0,42 h en vie 1, à 0,02 h ensuite ; Gour à 0,45 h
  puis 0,02 h. Durées de vie (3,13 / 3,48 / 3,78 h ; 5,97 h au refuge) **identiques** dans toutes les
  variantes. Dès la vie 2, le mana est à la contenance **100 %** du temps (85 % en vie 1).
- **Acheter retarde le Gour** (jusqu'à +8 min en vie 1), sans rien raccourcir.
- **Remises du registre** : vase et racines rendent moins de 5 % de leur prix ; herbier 0,4 à 1,3 en
  vie 1 ; eau calme 13 à 20, mais sur du mana perdu au plafond dès la vie 2.
- **Production seule** : 0,2 à 0,6 de son prix en vie 1 (×3 à ×6), **0** ensuite.
- **Ratio** : ne joue que sur la vie 1 ; dès la vie 2 tout est racheté en une ou deux minutes.
- **Prix par amortissement** : la production de la Noue au moment des achats passe de ~1 /s (vie 1)
  à 1,5 × 10⁹ /s (vie 2) ; un prix fixe par rang est un mur en vie 1 ou gratuit en vie 2.

Aucune constante, aucun registre, aucune référence de parité n'a bougé ; `Politique.AcheterUnBonusSelon`
(nouveau, nul par défaut) laisse la mesure payer un autre prix que le registre. Choix soumis à
l'auteur dans l'étude, §4.

## Finding 18 — les techniques valent un creux par vie, et rien en durée (2026-12-12)

Mesure `MesureDesTechniquesTests` (#163 ; douze vies, graine 7, sous .NET 8), étude :
[`etudes/2026-12-12-mesure-techniques.md`](etudes/2026-12-12-mesure-techniques.md).

- **Un creux de plus par vie, au plus**, à partir de la vie 3 (vie 2 seulement si tous les rangs
  étaient gratuits). Les vies **s'allongent** de 1 à 6 minutes.
- Le creux gagné monte le pic et le Souffle : ×1,4 (vie 3), ×4 (vie 8), ×22 à ×33 (vie 12).
- **Tout est acheté** : 30 rangs tenus en vie 8 (opportuniste) ; un choix en vies 1 et 2 seulement.
- **Approche** coûte plus qu'elle n'épargne en vies 1 et 2 (0,27 et 0,16) ; l'épargne utile (hors
  mana perdu au plafond) ne dépasse jamais 0,17 du prix, puis tombe à 0.
- **Recouvrements** : creuser ×0,21 cumulé (arbre, succès, techniques, lieu), niveaux ×0,04,
  accueil ×0,15. **Patience** est inutile une fois la relève et la veille de l'arbre tenues.

Aucune constante ni référence n'a bougé. Choix soumis à l'auteur dans l'étude, §4.

## Finding 19 — le séjour est le seul achat de Souffle qui raccourcit la partie (2026-12-12)

Mesure `MesureDuSouffleTests` (#165 ; quinze vies, graine 7), étude :
[`etudes/2026-12-12-mesure-souffle.md`](etudes/2026-12-12-mesure-souffle.md).

- Le séjour divise la partie par deux : **92 h → 44 h** (passif), **62 h → 30 h** (actif). Le fond
  reste à la **vie 13** : ni séjour ni toucher ne changent le nombre de vies.
- Le ratio du séjour (×100 000 au registre) ne déplace que le moment où les rangs tombent : dix rangs
  en vie 9 au registre, en vie 6 à ×100 ; partie de 44 h à 39 h.
- **Améliorer l'eau** (+0,05 au débit de base) vaut +25 % pour le vairon et presque rien au-delà du
  Gour : c'est un bonus de Noue.
- La **garde des reliques** est payable dès la fin de la vie 2.

Aucune constante ni référence n'a bougé. Choix soumis à l'auteur dans l'étude, §4.

## Finding 20 — l'arbre soulage les crans à l'heure, les creux trop tard (2026-12-12)

Mesure `MesureDesConnaissancesTests` (#164 ; quinze vies, graine 7, passif et actif), étude :
[`etudes/2026-12-12-mesure-connaissances.md`](etudes/2026-12-12-mesure-connaissances.md).

- Calendrier des nœuds identique en passif et en actif ; Renaissance glisse d'une vie par rapport au
  Finding 9 ; Construction ne tombe jamais.
- Une vie ouvre **4 ou 5 creux neufs** et **1 ou 2 tribus neuves** ; le reste est de la redescente
  (10 creux en vie 2, 45 en vie 11). **« Galeries connues » tombe à la vie 11**, après ~300 creux
  rouverts à la main.
- « Connue » (densité sur le creux) laisse passer **une** tribu jamais accueillie, en fin de vie 1.
- Aucun réglage d'automatisme n'existe ; le chemin connu rachète n'importe quel bonus ouvert.

Aucune constante, aucun nœud ni aucune référence n'a bougé. Choix soumis à l'auteur dans l'étude, §4.

## Finding 21 — les améliorations de lieu font l'échelle, pas le rythme (2026-12-12)

Mesure `MesureDesTerritoiresTests` (#116, lot A ; quinze vies, graine 7, six lieux), étude :
[`etudes/2026-12-12-mesure-territoires.md`](etudes/2026-12-12-mesure-territoires.md).

- **Rythme inchangé** dans les onze variantes (aucune, registre, production seule ×2/×3/×4/×6) :
  chaque lieu est atteint dans la même vie, le fond en vie 13, à 40 minutes près sur 44 h. Le mana
  est à la contenance 100 % du temps dès la vie 2.
- **Tout passe par le pic**, qui se compose par la densité : ×234 000 en vie 15 avec le registre
  actuel, ×12 000 000 avec production seule ×3 ; Souffle total ×484 et ×3 530. Sans relever le pic,
  la production seule ne change **rien** (variante témoin, Souffle ×1,00).
- À la **première visite** d'un lieu, ses améliorations dépassent la contenance : 0 ou 1 rang
  acheté ; elles se rachètent la vie suivante en quelques minutes.

Aucune constante, aucun registre ni aucune référence n'a bougé. Choix soumis à l'auteur dans l'étude, §4.

---

## Finding 22 — rester au-delà de 75 % de l'acquis n'achète aucune profondeur (2026-12-13)

Mesure `MesureResterOuRenaitreTests` (#115 ; graine 7, jusqu'au fond, trois profils), étude :
[`etudes/2026-12-13-rester-ou-renaitre.md`](etudes/2026-12-13-rester-ou-renaitre.md).

- Le seuil de renaissance (part de `A∞` attendue une fois bloqué) balayé de 0 à 0,999 : le fond tombe
  en **vie 13 pour tous les seuils de 0,75 à 0,999**. Joueur présent : **17 h** à 0,75, 37,5 h à 0,95
  (la référence), 87 h à 0,999. Rester ne fait que la contenance (×37 → ×49 par vie).
- **Partir dès qu'on est bloqué ne descend jamais** au fond (×6 par vie, 22 vies) ; à 0,5, deux vies
  de plus. L'arbitrage est réel, sans pénalité inventée.
- Le joueur **relâché** (relevé / 4 h) ne fait pas ce choix : l'acquis dépasse 75 % avant son premier
  relevé bloqué ; descente en 8,5 à 11 jours, moins d'une heure d'écran.
- Aucun contenu rendu définitivement inaccessible par une renaissance ; l'expédition en cours est
  perdue, ce que l'écran de l'œuf dit déjà.

Aucune constante, aucun registre ni aucune référence n'a bougé. Choix soumis à l'auteur dans l'étude, §5.

## Finding 23 — galeries connues au rang 3 : la redescente devient automatique dès la vie 2 (2026-12-14)

Mesure `MesureDesConnaissancesTests` (#164 Q1, option A ; graine 7, quinze vies, passif et actif), après l'échange des
rangs 3 et 5 de Creusement (« Galeries connues » ↔ « La file »).

- « Galeries connues » est apprise à la **vie 2** (au lieu de la vie 11) ; « La file » à la vie 11 (au lieu de la vie 2).
  Les autres nœuds ne bougent pas, passif et actif identiques.
- La redescente qui reste à la main tombe des vies 3 à 10 : **223 creux** rouverts à la main dans ces vies (14 à 41
  par vie) que le verbe rouvre désormais seul. Les creux neufs (4 ou 5 par vie) restent à la main, sans la file avant
  la vie 11.
- Le rythme simulé ne bouge pas : le simulateur ne joue pas les automatismes. Seule la liste des nœuds sus change dans
  `parties.json` (l'ordre du registre). Le gain est un gain de gestes et de confort, à confirmer en vraie partie (#110).

Sauvegarde v2 → v3 : une partie qui savait la file sans les galeries garde son rang 3, qui devient les galeries.

**Mis en conformité le 2026-12-14 avec les décisions A à D de l'auteur** (`etudes/2026-12-14-consolidation-des-decisions.md` §7) :
A — la file reste sue en **droit hérité** (`noeudsHerites`), sans points, jusqu'à ce que l'usage apprenne le rang 5 ;
B — une tribu est connue après un **accueil réussi**, enregistré (`tribusAccueillies`) ; une save v2 le déduit de ce
qu'elle prouve (ralliée, seuil 10, cent), jamais de la densité ; C — « Le chemin connu » ne rachète que les bonus déjà
achetés (`bonusAchetes`, déduit des rangs tenus pour une save v2) ; D — une **pause générale** des automatismes dans
Héros ▸ Ce que tu sais, sauvegardée, sans rattrapage. Aucune référence de parité ne bouge (champs écrits seulement
quand ils portent quelque chose).
## Finding 24 — « Améliorer l'eau » en part du débit : même rythme, échelle plus haute (2026-12-14)

Changement #165 Q2 (brouillon) : la globale multiplie le débit de base de chaque tribu par `1 + 0,05 × rang` au lieu
d'y ajouter `0,05 × rang` mana/s. Partie de référence (`parties.json`, quinze vies, graine 7, politique par défaut) :

- **Durées et profondeurs identiques** à la seconde près, vie par vie (331 440 s actives ; fond à la vie 13).
- **L'échelle monte** : Souffle gagné ×1,3 en vie 4, ×1 400 en vie 12, ×16 000 en vie 15 ; `densites[0]` ×2,9·10⁵.
  La politique par défaut achète la globale sans borne (234 rangs à la fin) : ×12,7 au lieu de +11,7 mana/s, qui ne
  valaient plus rien en profondeur.
- C'est l'emballement du pic que la mesure des territoires signale (Finding 21, Q1) : sans effet sur le rythme. Une
  borne de rangs serait un arbitrage distinct.
## Finding 25 — techniques allégées : même rythme, 18 rangs au lieu de 30 (2026-12-14)

Changement #163 Q1 à Q4 (brouillon) : pelle 5 × −8 %, geste 5 × −8 %, approche 3 × −15 % ouverte à dix creux (deuxième
tribu du Gour), mue inchangée ; Patience retirée (plafond d'absence à l'arbre seul). Mesure `MesureDesTechniquesTests`
(douze vies, graine 7) :

- **Durées et creux** identiques à ceux du Finding 18 à quelques minutes près (vie 12 : 60 creux, 8,5 h) ; le creux
  gagné reste en vie 2 et 3. Les 18 rangs sont tenus dès la vie 2 (opportuniste et « toutes »).
- Recouvrements (facteur minimal par coût) inchangés : ×0,659 creuser, ×0,659 niveaux, ×0,614 accueil, ×0,774 croissance.
- Aucune référence de parité ne bouge : la politique de référence n'achète pas de technique.
## Finding 26 — la Noue en production seule, achats de première vie (2026-12-14)

Changement #162 Q1–Q3 et #116 Q2 (décision de l'auteur du 2026-12-14 : les recommandations des études) :

- **La Noue** : ses quatre achats (mêmes identifiants, rangs et maîtrises) deviennent une production locale **additive**
  (`1 + Σ part × rang` : +10 / +15 / +20 / +10 % par rang, ×3,35 au plus) ; plus aucune remise. Prix du premier rang
  5 / 15 / 30 / 50 mana, ×3 par rang : chacun se rembourse en ~1 à 5 min à la production de la Noue au moment où il
  s'ouvre (tableau d'amortissement de `MesureDeLaNoueTests`, vie 1 : 0,2 /s à l'ouverture du vase, 7,5 /s à celle de
  l'eau calme). Les seuils de croissance 3 / 8 / 13 tiennent sur les mêmes 18 rangs.
- **Les autres lieux** gardent leurs effets ; le premier rang de chaque bonus est ancré sur le creux qui l'ouvre
  (premier palier + maîtrise − 1), déjà payé, donc sous la contenance de la première visite : deux creux plus haut
  qu'avant, prix ÷5,76.
- Nouveaux achats de la Noue (lot B) : non codés, ils attendent la vraie partie (Q3).
- Aucune référence de parité ne bouge : la politique de référence n'achète pas de bonus. Effet attendu d'après les
  Findings 17 et 21 : rythme inchangé, pic et Souffle plus hauts (emballement accepté, Q10) ; à vérifier en vraie partie.

Les références de parité (`Assets/IdlePond/Tests/Reference/`) venaient du TypeScript
archivé. Depuis le **2026-10-07**, elles sont régénérées depuis le C#
(`GenerateurDeReferences`, menu « IdlePond ▸ Parité »), sur décision de l'utilisateur. Une
régénération n'a lieu que pour un changement voulu, noté ici.

| Date | Raison | Ce qui a bougé |
|---|---|---|
| 2026-10-07 | L'assise II, le Gour, livrée jouable (spec `2026-10-07-assise-ii-le-gour-design.md`) | Identifiants `assise-2` → `gour`, `espece-2-2/3/4` → `chabot`, `lamproie`, `ombre` ; `paliersLivres` 6 → 18 ; registre des succès 41 → 54 (seuils des trois espèces, fond du Gour). Les nouvelles remises de coût changent l'économie simulée : sur quinze cycles, densités ×1,09 (5,35e115 → 5,85e115), pics de production et Souffle gagnés en hausse. Aucun autre écart : le reste est identique au TypeScript, à un dernier chiffre de flottant près |
| 2026-10-08 | Les insufflations deviennent les améliorations de renaissance (Codex v1.1) | Renommage seul, sans régénération : clef `insufflations` → `ameliorations`, identifiants `insufflation-*` → `amelioration-*`, constantes `*_INSUFFLATION_*` → `*_AMELIORATION_*`, termes `cout_insufflation`, `insufflation_globale`. Aucun chiffre ne bouge |
| 2026-11-13 | L'arbre de technique entier (Finding 9) : trente nœuds, six branches ; la main sûre et la sonde quittent l'onglet « Débloquer » pour l'arbre | `parties.json` et `hors-ligne.json` régénérés : `noeudsTechnique` se remplit, les remises de creusement, de cran et de conviction, « rentrer à l'heure » (`α` 0,60 → 0,65) et la coquille épaisse déplacent mana, compteurs et densités. Quinze cycles : 331 320 s actives contre 327 300 (+1,2 %). `constantes.json` modifié À LA MAIN, il ne se régénère pas : `BUDGET_DE_VERBES_ARBRE` 10 → 11 (« Le peuple continue » compte comme verbe ; le total reste 15) |
| 2026-11-13 | L'arbre de technique s'ouvre : branche Recrutement, cinq nœuds appris par l'usage (`NoeudsTechnique.cs`, calendrier 3 / 6 / 12 / 20 / 30 espèces convaincues) | `parties.json` et `hors-ligne.json` : `noeudsTechnique` n'est plus vide, les remises de conviction (−15 / −30 / −50 %) et de cran (−5 %) déplacent les compteurs et les densités d'environ 0,5 % sur quinze cycles (5,878e115 → 5,847e115). Durées de cycle inchangées au dixième d'heure (3,1 / 4,5 / 7,0 / 8,9 h, fond au cycle 13) |
| 2026-11-13 | L'amélioration de séjour entre au registre (Finding 8) | `donnees.json` seul : une entrée `amelioration-sejour`, portée `sejour`. `parties.json`, `hors-ligne.json` et les autres sont régénérés identiques |
| 2026-11-14 | Toucher la mare (spec `2026-10-11-toucher-la-mare-et-achat-groupe-design.md`) : le débit propre du héros devient un ambiant fixe, sans facteur de niveau ; `amelioration-toucher` entre au registre | `parties.json` seul. Le joueur scripté, qui ne touche jamais, a 1,31e4 mana à 30 min au lieu de 5,91e4, et le héros au niveau 8 au lieu de 9. Quinze cycles simulés : 331 260 s actives contre 331 320 (−60 s, le premier cycle passe de 11 340 à 11 280 s : sans débit propre, Grandir n'est plus estimé que par son multiplicateur, et l'ordre des achats bouge) ; Souffle final 1,574e135 contre 1,576e135. `hors-ligne.json` régénéré identique. `donnees.json` (une entrée `amelioration-toucher`, portée `toucher`) et `constantes.json` (`DEBIT_HEROS` renommé `DEBIT_AMBIANT`, même valeur) modifiés à la main avec le code |
| 2026-11-14 | « Compter les siens » passe en tête de la branche Entretien (sans lui, les débits par espèce ne se lisent plus) ; la relève et la veille glissent d'un rang | `hors-ligne.json` seul : le premier nœud appris est `entretien-compte` au lieu d'`entretien-releve`, donc le plafond d'absence reste à 6 h une absence de plus. Le dernier scénario crédite 6 h au lieu de 12 (21 600 s contre 43 200), et le mana qui en sort passe de 9,37e6 à 5,62e6. `parties.json` ressort identique |
| 2026-11-14 | Le couple (A, B) de la branche Amélioration passe de (1,9 ; 140) à (4,3 ; 20 000) : « Le geste appris » tombe à la vie 3 au lieu de 4, « L'élan » à la vie 5 au lieu de 10, « Tout le monde suit » à la vie 10 au lieu de jamais | `parties.json` et `hors-ligne.json`. Les durées des quinze cycles simulés sont identiques, à la seconde ; les nœuds acquis plus tôt baissent le prix des crans, et le Souffle final passe de 1,574e135 à 1,627e135. Dans `hors-ligne.json`, `amelioration-geste` figure désormais parmi les nœuds acquis des scénarios |
| 2026-11-15 | Absent, le séjour ne bouge plus (Finding 11, décision de l'utilisateur) : `HorsLigne.Crediter` et les absences du simulateur passent par `TickDetaille(…, absent: true)` | `hors-ligne.json` seul : l'acquis de séjour reste celui du départ dans tous les scénarios (13,06 au lieu de 42,55 au deuxième pas), donc contenance et mana au retour baissent. `parties.json` ressort identique : la politique de référence joue en continu. Le couple d'Entretien, essayé à (1750 ; 1000) puis remis à (84 ; 100) le même jour, ne laisse aucune trace |
| 2026-11-25 | La percée (décision de l'auteur) : on ne perce vers un nouveau lieu qu'après avoir rallié toutes les tribus du lieu actuel dans la vie ; le simulateur ne propose plus de creuser une percée fermée | `parties.json` seul, la simulation de quinze cycles : `contenanceMana` 2,65846e28 → 2,65862e28, `manaAmbiant` et la contenance dérivée à 6·10⁻⁵ près ; **durées inchangées** (331 260 s actives, quinze cycles achevés) — le joueur simulé ralliait déjà avant de percer, seul l'ordre de quelques achats bouge. La fixture `EtatDeTravail` rallie maintenant la Noue avant de percer : son état final est identique, `hors-ligne.json` et les scénarios ressortent identiques. Régénéré hors de l'éditeur (.NET 8, même code), seuls ces quatre nombres reportés |
| 2026-11-27 | Absent, le séjour avance de façon dégressive (Finding 12, décision de l'auteur) : ½ les deux premières heures, ¼ jusqu'à huit, 1/10 au-delà ; couple d'Entretien (84 ; 100) → (1000 ; 1250) | `hors-ligne.json` seul : l'acquis de séjour avance pendant les absences créditées (au deuxième pas, 13,06 → 34,40), contenance et mana au retour montent. `parties.json` ressort identique (la politique de référence joue en continu ; la régénération sous Unity n'a changé que l'écriture du dernier chiffre de deux flottants, non reportée) |
| 2026-11-27 | Les six magies du Codex (v1.3, §2) entrent dans le code : `type-mana-1` … `type-mana-6` deviennent `seve`, `courant`, `eclat`, `gel`, `braise`, `sel` | `donnees.json` seul : les six `typeMana`. Les autres références ressortent identiques |
| 2026-11-27 | Les exploits (spec `2026-11-27-expeditions-et-reliques-design.md`) : toutes les tribus d’un lieu au niveau 100 donnent sa relique | `parties.json` seul. Le simulateur atteint l’exploit de la Noue : ×1,25 sur ses tribus, donc densités ×1,98 sur quinze cycles (`densites[0]` 6,50e177 → 1,29e178). `hors-ligne.json` et les autres sont identiques |
| 2026-11-27 | L’amélioration des reliques (`amelioration-reliques`, portée `Reliques`) entre en queue du registre des améliorations | `donnees.json` seul : une entrée de plus dans `ameliorations`. `parties.json` et les autres sont identiques (aucune politique du simulateur n’achète la garde) |
| 2026-11-27 | La relique d’exploit se vérifie aussi au début du pas continu (`Reducteur.TickContinu`) : achevé entre deux pas, un lieu donne sa relique pour tout le pas qui suit, qu’il dure 60 s ou 8 h (revue finale des expéditions, dépendance au pas corrigée) | `parties.json` seul, la simulation de quinze cycles : `manaAmbiant` 2,60228e278 → 2,60248e278 (+7,8·10⁻⁵), aucun autre nombre ne bouge. Le simulateur achève la Noue entre deux pas, sa relique valait jusqu’ici un pas trop tard. `hors-ligne.json` et les autres sont identiques |
| 2026-12-01 | L'assise III, l'Aven, livrée jouable (spec `2026-12-01-assise-iii-l-aven-design.md`, dérogation à la règle d'engagement comme pour le Gour) | Identifiants `assise-3` → `aven`, `espece-3-1/2/3/4` → `neonelle`, `archer`, `hachette`, `torpillon` (et les améliorations ciblées `amelioration-espece-3-*` avec eux) ; `paliersLivres` 18 → 30 ; registre des succès 54 → 71 (seize seuils, en queue des seuils, et le fond de l'Aven en queue du registre). `parties.json` : le joueur scripté a `limiteDeContenu` 30 ; sur quinze cycles, les remises des seuils de l'Aven font monter pics et Souffle gagnés dès le cycle 2 (`densites[0]` 1,29e178 → 3,52e178), le chabot touche ses cent un cycle plus tôt, et les durées sont celles d'avant à la minute près (331 260 → 331 320 s actives : le cycle 10 dure 60 s de plus et ouvre un palier de plus). `hors-ligne.json` identique. **Régénéré hors de l'éditeur** (.NET 8), avec l'écriture des flottants de Mono reproduite : le même générateur, lancé sur le code d'avant, redonne les trois fichiers d'avant à l'octet près |
| 2026-12-01 | Les lieux IV à VI — la Fosse, la Faille, la Saumure — livrés jouables (spec `2026-12-01-lieux-iv-a-vi-design.md`) : tout le monde est livré | Identifiants `assise-4/5/6` → `fosse`, `faille`, `saumure` et les onze `espece-*` nommés ; `paliersLivres` 30 → 62 ; registre des succès 71 → 118 (44 seuils en queue des seuils, trois fonds en queue du registre). `parties.json` : le joueur scripté a `limiteDeContenu` 62 ; sur quinze cycles, les remises des nouveaux seuils montent pics et Souffle (`densites[0]` 3,52e178 → 9,11e178, Souffle final 5,5e135 → 1,1e136), et les cycles 10 et 11 durent une minute de plus (331 320 → 331 440 s actives). `hors-ligne.json` identique. Régénéré hors de l'éditeur, écriture des flottants de Mono reproduite, comme pour l'Aven |
| 2026-11-28 | Les expéditions s'ouvrent à douze paliers de profondeur (`PROFONDEUR_DES_EXPEDITIONS`, spec `2026-11-28-vitrine-des-reliques-design.md`) au lieu de la percée vers le Gour | **Aucune référence de parité ne bouge** : la politique par défaut du simulateur ne part pas en expédition, `parties.json`, `hors-ligne.json` et les autres ressortent identiques (suite EditMode verte sans régénération). Seule la mesure explicite du Finding 13 bouge : reliques d'expédition +1 à deux rythmes, pic et Souffle de quelques centièmes de log10 |
| 2026-12-14 | « Galeries connues » au rang 3 de Creusement, « La file » au rang 5 (#164, Finding 23) ; sauvegarde v3 | `parties.json` seul : `simulation.permanent.noeudsTechnique` suit le nouvel ordre du registre (galeries, percement, file). Aucun nombre ne bouge. Mis à jour à la main (deux lignes échangées), suite EditMode verte |
| 2026-12-14 | « Améliorer l'eau » multiplie le débit de base par `1 + 0,05 × rang` au lieu d'ajouter `0,05 × rang` (#165 Q2, Finding 24) | `parties.json` seul, régénéré sous Unity : durées et paliers identiques, Souffle, pics et densités plus hauts (Souffle final 1,1e136 → 5,3e140) ; `hors-ligne.json` et `donnees.json` identiques |

---

## Ce qu'il reste à décider

Le contenu — 62 paliers, 21 espèces, 15 chapitres — porte **38 h de jeu
actif**. Trois sorties :

1. **Accepter 38 h.** C'est une durée honnête pour un idle narratif, et le
   premier cycle tient en 3 h.
2. **Découpler les chapitres des éclosions.** 45 éclosions de ~2,7 h font
   120 h, avec un chapitre toutes les 3 éclosions. Aucun contenu perdu, et la
   cadence narrative devient réglable indépendamment de l'économie.
3. **Allonger le cycle 1.** 12 h par cycle × 15 donne 180 h — mais un premier
   cycle de 12 h est hors format pour une découverte.

La 2 est la seule qui donne la durée voulue sans casser le premier cycle.

## Finding 27 — une vie vide ne rapporte plus de Souffle (2026-12-21)

**Bug trouvé par l'auteur** : après une vraie vie, renaître à la chaîne sans jouer rapportait du Souffle
à chaque fois (+43 par vie vide de 5 s sur `vie1-prete-a-renaitre`, sans fin). Le gain suivait le pic de
la vie, et la densité laissée par les vies passées faisait dépasser au débit ambiant seul, dès la
première seconde, le seuil qui paie.

**Changement voulu (option A de l'auteur)** : `gain = S(pic) − S(débit de départ)`, où le débit de
départ est la production au premier instant de la vie (`EtatCycle.ProductionDeDepartParSeconde`,
posé par la renaissance, sauvegardé ; une save d'avant le relit à 0). Une vie vide rapporte 0.

**Mesure** (`docs/etudes/2026-12-21-sans-contenance/avant.md` et `apres-correctif-souffle.md`, joueur
de référence, 8 vies) : identique au chiffre près — 728, 3,685 M, 2,751·10¹¹… de Souffle par vie,
mêmes durées, mêmes paliers. Pour un vrai joueur, S(départ) est négligeable devant S(pic) (≈ 47
contre 3,7 M à la deuxième vie). Références de parité régénérées : seuls `souffleGagne`, `souffle` et
`gainDeSoufflePrevu` bougent, dans les scénarios de renaissance.

## Finding 28 — sans capacité, le prix des creux et l'héritage de profondeur tiennent le rythme (2026-12-22)

**Décision de l'auteur** : la capacité de mana est retirée (« la mécanique est nulle ») ; rythme A
(vies d'environ une heure, +4 à +6 paliers par vie) ; « l'attente vient toujours d'un prix en mana
qui la demande ». Spec `2026-12-21-sans-contenance-et-souffle-design.md` §3.6.

**Ce que la mesure a montré** (`docs/etudes/2026-12-21-sans-contenance/2026-12-22-synthese.md`) :
la production d'une vie suivait le prix des creux (`D = 2,31` contre `g = 2,4`), la capacité était le
seul mur ; sans elle le jeu entier se finissait en 0,8 h. L'héritage indexé sur le pic (`pic^θ`)
s'emballe ou s'éteint selon la façon de jouer ; ancré sur la profondeur record, il est stable.

**Changement voulu** :
- capacité éteinte derrière `CONTENANCE_ACTIVE` (le code reste) ; écrans de capacité cachés ;
- creux `60 × 4,5^(p−1)` dès le Gour, les 5 creux de la Noue gardent `g` (plancher de cadence) ;
- densité = paliers ouverts par la vie, multiplicateur `1,4^(densité − 11)` ; « Rentrer à l'heure »,
  « Ce qui reste » et « Coquille épaisse » valent chacun un palier de mémoire ;
- pierre : l'offrande coûte `CoutBaseDuPalier(62) × 1,5^offrandes` (les huit : ~7,8 h au débit du fond) ;
- « prêt à renaître » : on piétine au mur (20 min et 30 % du temps mis, après 45 min de vie) et le
  prochain creux demande encore plus de 20 min au débit courant ; le joueur simulé, qui dépense tout
  en niveaux, juge sur le temps seul ;
- sauvegardes v3 → v4 : les densités d'avant (`pic^0,6`, jusqu'à 1e132) deviennent la profondeur
  maximale atteinte — lues telles quelles, elles rendaient la production nulle ;
- arbre recalé : Creusement (2,35 ; 60), Amélioration (2,7 ; 1840) ;
- « Apprendre à porter » ne s'achète plus.

**Mesure** (`apres-reequilibrage.md`, joueur attentif, graine 1) : 12 paliers en 1,2 h à la première vie,
puis +6, +5, +6, +5, +5, +5, +5, +4, +5, +3, +3 ; vies de 0,8 à 1,5 h ; Gour à 0,6 h, Aven à 3,2 h,
fond à 10,4 h. Avant (avec la capacité) : vies de 3 à 6 h, fond jamais atteint en 36 h. Références
de parité régénérées : toute la trajectoire bouge (prix des creux, densité, règle de renaissance).
Revue finale : quatre corrections (sauvegardes d'avant, signal sur le prix, objectif de la pierre,
prix des offrandes), chacune gardée par un test.

## Finding 29 — un rôle par bonus : les réductions de prix partent, le rythme tient (2026-12-27)

**Décision de l'auteur** : les textes, les bonus et leurs explications n'avaient pas de sens ; on nettoie avant de
construire la boucle des reliques. Design `2026-12-27-trois-segments-de-jeu-design.md`, §8 et §11, étape 1.

**Changement voulu** :
- les quinze réductions de prix des lieux et les quatre techniques au mana sont retirées ; un bonus de lieu ne fait
  que produire. Les sauvegardes qui en portaient les perdent sans bruit (`VERSION_SAVE` ne bouge pas) ;
- les succès ne remettent plus 2 % : ils marquent un moment. Le centième niveau d'une tribu garde son +3 % permanent ;
- un succès s'ajoute, les vairons au niveau 7 : sans les remises, cinq minutes passaient en silence avant le niveau 10
  (`PlancherDeCadenceTests`, limite inchangée) ;
- les textes des Connaissances donnent la vraie baisse du rang (« Le percement guidé » disait presque un tiers, il
  vaut 12,5 %), gardés par `TextesVraisTests`.

**Mesure** (`outils/simulation-segments/lancer.sh jeu-actuel fouille=0 memoire=1.4 expeditions=1`) : fond de la Fosse à
**6,8 h** en 8 vies, contre 6,2 h en 7 vies avant ; aucune vie vide. Cette étape ne règle pas la vitesse du jeu.

**Mesuré aussi, non appliqué** : retirer l'héritage de profondeur seul bloque le jeu au creux 22. Il partira avec la
boucle des reliques (étape 2).

Références de parité régénérées. Elles le sont désormais sans Unity
(`REGENERER=1 dotnet test outils/dotnet/IdlePond.Pur.csproj --filter Name=Regenerer_les_references`) ; .NET et Mono
n'écrivent pas les nombres pareil, un diff peut donc être purement typographique. Avant le changement, le générateur
rendait les mêmes valeurs que les fichiers en place (écart relatif maximal 2e-16).

## Finding 30 — la boucle des reliques tient, et allonge le jeu (2026-12-27)

**Rien ne change pour le joueur** : `Reglage.BoucleDesReliques` est éteint. Ces chiffres sont ceux du vrai noyau, boucle allumée
(`MesureDeLaBoucleTests`), jusqu'au dernier creux.

**Changement voulu** : le bonus de production hérité de la profondeur disparaît. À sa place, dix-huit cavités à fouiller, des reliques
à garder ou à briser, un corail nourri de fragments, vingt-quatre savoirs rapportés par les voyages, et des percées qui
demandent deux cavités du lieu d'avant, et un savoir pour trois d'entre elles.

| Joueur | Temps | Vies |
|---|---|---|
| Jeu actuel | 12,5 h | 15 |
| Boucle, attentif | **23,2 h** | 16, dont 1 vide ; 21 reliques sur 24, 22 savoirs sur 24 |
| … brise tout pendant huit vies, puis garde | 25,0 h | |
| … ne sacrifie jamais un lieu important | 26,5 h | |
| … n'envoie jamais de tribu | jamais, arrêté au creux 30 | |

Les variantes essayées vont de 22,6 à 29,3 h et finissent toutes. L'outil de simulation donnait 17,5 h : il pose les règles sur
l'ancien noyau et reste une approximation ; le noyau fait foi.

**Anciennes parties** : `fond` retrouve son record (creux 62) en 2 vies, `saumure` (creux 55) en 3.

**Piège trouvé en route** : un lieu fouillé ne se visite pas. Le joueur simulé fouillait la Saumure sans fin et n'y voyageait jamais :
50 h, 10 vies vides. Il visite maintenant avant de fouiller. Un vrai joueur peut tomber dans le même piège : à surveiller.

## Finding 31 — quatre phases, et une phase de civilisation de quatre heures (2026-12-28)

**Rien ne change pour le joueur** : `Reglage.BoucleDesReliques` est éteint. Chiffres du vrai noyau, boucle allumée.

**Changement voulu** : cavités au creux 18, voyages au creux 30, royaume au creux 62 ; l'Aven demande deux cavités de la
Noue ; le premier voyage passe de 20 à 10 minutes.

| Joueur attentif | Ouverture |
|---|---|
| Phase 2, Explorer | 3,6 h, 4e vie |
| Phase 3, Voyager | 13,8 h, 14e vie |
| Phase 4, Fonder | 25,2 h, 21e vie (23,2 h avant) |
| L'eau pure | 29 h environ |

Le joueur prudent atteint la pierre en 27,9 h, avec 6 vies vides. Avec l'ancien voyage de 20 minutes, l'attentif demandait
33,9 h ; avec l'ancien mur (deux cavités du Gour), le prudent restait bloqué au creux 18 pour toujours.

**Du fond à l'eau pure** (`RoyaumeTests`) :

| Joueur | Temps |
|---|---|
| Attentif | **4,0 h** |
| Dédie tout, ne monte plus aucun niveau | 3,1 h |
| Met 90 % en niveaux | 5,7 h |
| Ne bâtit rien | 5,1 h |
| Ne confie aucune tâche | 9,7 h |

La meilleure répartition change plusieurs fois d'un seuil à l'autre : c'était le critère du design.

**Corrigé par le Finding 32** : le tableau ci-dessus sur les niveaux est faux, le joueur simulé n'en achetait aucun.

**Limite** : en phase 4, monter une tribu ne rapporte jamais ce qu'il coûte. Le choix « investir ou dédier » n'existe donc
que par les ouvrages. À revoir avec les représentants. Ces temps mesurent un joueur simulé toujours présent, pas le plaisir de jouer.

## Finding 32 — monter une tribu rapporte au royaume, et un premier représentant (2026-12-28)

**Rien ne change pour le joueur** : `Reglage.BoucleDesReliques` est éteint.

**L'erreur du Finding 31** : le joueur simulé du royaume mettait du mana de côté mais n'achetait aucun niveau. Le défaut était
pourtant réel. Calculé sur la partie arrivée au fond, un niveau de plus se remboursait en 2,8 h au mieux, souvent en 5 à 12 h :
les tribus y sont au niveau 550 environ, et leur dernier seuil est au niveau 100.

**Changements voulus** : autour de la pierre, chaque niveau au-delà de 500 ajoute 5 %, cumulés. Les seuils ont été recalés
(premier ×200 le prix du creux, puis ×2,5). Le joueur simulé achète vraiment, tant qu'un niveau se rembourse assez vite.

| Du fond à l'eau pure | Temps |
|---|---|
| Monte ce qui se rembourse en moins d'1 h 30 | **4,5 h** |
| … en moins de 3 h | 4,0 h |
| … en moins de 45 min | 5,9 h |
| … en moins de 15 min | 10,0 h |
| Ne confie aucune tâche | 7,6 h |
| Ne bâtit rien | 9,1 h |

Avec des seuils plus bas, trop monter faisait aussi perdre du temps ; avec ceux-ci, la mesure s'arrête à 3 h et ne le montre plus.

**Le représentant de l'eau basse** : la première expédition le ramène, on lui cède une part du mana, puis il double la première
heure de chaque vie. Jusqu'au fond :

| Joueur attentif | Temps |
|---|---|
| Ne lui cède jamais rien | 25,2 h |
| Lui cède 25 % | 25,0 h |
| Lui cède 50 % | **24,3 h** |

Le prudent finit en 28,0 h, avec 2 vies vides au lieu de 6 ; celui qui brise tout huit vies, en 28,4 h.

## Finding 33 — le savoir se dépense au choix, et un royaume qui dure pareil pour tous (2026-12-29)

**Rien ne change pour le joueur** : `Reglage.BoucleDesReliques` est éteint.

**Changement voulu** : les 24 savoirs pris dans l'ordre (×1,5 chacun) laissent la place à 55 achats libres : 3 lieux, 4 expéditions,
6 améliorations, et les stades III et IV des 21 tribus. L'eau basse n'arrive plus au premier voyage, mais sous conditions cachées.

| Ce que le joueur achète d'abord | Au fond | L'eau basse arrive |
|---|---|---|
| Les tribus (joueur attentif) | 25,6 h | 15,7 h |
| Ce qui rapporte le plus | 26,4 h | 17,2 h |
| Au hasard | 27,4 h | 14,6 h |
| Les améliorations | 29,6 h | 23,4 h |

**À surveiller** : le joueur attentif passe 8 h dans sa vie la plus longue (489 min), contre 4 h avant. Les autres façons de jouer
restent entre 2 et 5 h.

**Un défaut trouvé en route** : avec cette longue vie, la phase 4 passait de 4,5 h à 52 h. Ses tribus arrivaient à des niveaux déjà si
chers que leur production ne montait plus, alors que les seuils, eux, triplaient presque. Les prix étaient calés sur celui d'un creux.
Ils suivent maintenant ce que la mare produit à la première arrivée (3 000 s, puis ×3), et chaque seuil double la mare. Le bonus par
niveau au-delà de 500 passe de 5 à 3 %, un ouvrage de 60 à 30 % de son seuil. Ces chiffres remplacent ceux du Finding 32.

| Du fond à l'eau pure | Arrivée après une vie de 8 h | Arrivée après des vies courtes |
|---|---|---|
| Attentif | **4,0 h** | **3,3 h** |
| Ne bâtit rien | 5,3 h | 4,2 h |
| Ne confie aucune tâche | 6,0 h | 4,9 h |
| Ne monte aucune tribu | 17,6 h | 17,6 h |

## Finding 34 — les cinq eaux, et une phase 4 remesurée (2026-12-29)

**Rien ne change pour le joueur** : `Reglage.BoucleDesReliques` est éteint.

**Changement voulu** : quatre représentants de plus, leur demande, leur service, +25 % de Souffle par peuple accueilli, douze
chapitres. Le joueur simulé les aide dès qu'il peut, sans rien faire pour les attirer. Heures de rencontre > d'accueil :

| Achète d'abord | Au fond | Basse | Orage | Prise | Rouge | Close |
|---|---|---|---|---|---|---|
| Les tribus (attentif) | 24,7 h | 15,7 > 17,7 | 16,5 > 18,5 | 20,6 > — | 21,8 > 23,7 | — |
| Ce qui rapporte | 23,7 h | 16,3 > 18,3 | 15,5 > 17,5 | 19,5 > — | 21,2 > 22,9 | — |
| Au hasard | 24,4 h | 14,6 > 16,6 | 18,6 > 20,0 | 21,5 > — | 23,4 > — | 24,3 > 24,3 |
| Les améliorations | 30,8 h | 23,4 > 25,4 | 24,8 > 26,0 | 23,6 > 26,7 | 27,2 > 27,8 | — |

La plus longue vie du joueur attentif passe de 489 à 149 min : le défaut noté au Finding 33 a disparu.

**Deux défauts trouvés, non corrigés** :
1. **Le service de l'eau rouge ne sert à rien.** Le corail est fini à 14,1 h et rien d'autre n'achète avec des fragments ; l'eau
   rouge arrive après 21 h.
2. **Personne n'arrive au fond avec les cinq.** L'eau prise demande trois renaissances, l'eau close arrive à la toute fin. Voir
   « Cinq eaux » demande donc de renaître encore après avoir touché la pierre.

**Correction du Finding 33.** Il disait la phase 4 stable selon l'arrivée ; c'était faux pour une arrivée après une vie courte
(1,6 h, et bâtir n'y rapportait rien). Nouveaux chiffres : premier seuil 9 000 s, puis ×4 ; chaque seuil multiplie la mare par 3 ;
2 % par niveau au-delà de 500 ; un ouvrage coûte 10 % de son seuil.

| Du fond à l'eau pure | Vie d'arrivée de 1 h | Vie d'arrivée de 8 h |
|---|---|---|
| Attentif | **2,4 h** | 8,6 h |
| Ne bâtit rien | 3,0 h | 12,2 h |
| Ne confie aucune tâche | 3,5 h | non mesuré |

La durée dépend donc encore de l'arrivée ; les parties mesurées aujourd'hui n'ont plus de vie de 8 h.

## Finding 35 — Le corail devient un arbre qu'on ne finit pas (2026-12-30)

38 nœuds et 7 noyaux sans fin, en un pied et six branches ; 5 809 fragments sans compter les noyaux. Simulé jusqu'au dernier creux :

| Ce que le joueur nourrit d'abord | Au fond | Nœuds, sur 38 | Niveaux de noyaux |
|---|---|---|---|
| Le moins cher | 26,0 h | 12 | 14 |
| Les nœuds avant les noyaux | 23,9 h | 17 | 0 |
| Les noyaux | 30,2 h | 5 | 8 |
| Reliques | 22,2 h | 5 | 5 |
| Fouille | 29,4 h | 7 | 8 |
| Mare | 32,8 h | 6 | 5 |
| Voyages | 28,1 h | 9 | 7 |
| Œuf | 27,8 h | 6 | 13 |

- **Le joueur simulé a changé** : après une vie sans rien de neuf, il reste jusqu'à trouver quelque chose, quatre heures au plus.
  Avant, il rejouait la même vie sans fin. Les durées d'avant ce Finding ne se comparent donc pas exactement à celles-ci.
- **Bornes de test desserrées** : le joueur attentif a droit à 28 h (26 avant) et à trois vies sans rien de neuf (deux avant).
- **La phase 4 raccourcit** : 1,8 h pour un joueur attentif, contre 2,4 h. Cause non cherchée.
- **Pas mesuré** : l'effet de la branche Royaume sur la durée de la phase 4, et ce que devient le corail après la fin.

