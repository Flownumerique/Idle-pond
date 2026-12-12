# L'arbre des connaissances, mesuré (#164)

Date : 2026-12-12. Statut : **mesure au simulateur et relevé du code, à arbitrer**. Suite des
mesures de la [Noue](2026-12-12-mesure-noue.md), des [techniques](2026-12-12-mesure-techniques.md)
et du [Souffle](2026-12-12-mesure-souffle.md) ; direction : [revue des systèmes de
progression](2026-12-12-revue-des-systemes-de-progression.md) §3. Aucune constante, aucun nœud,
aucune sauvegarde ni aucune référence n'a bougé.

Outil : `Assets/IdlePond/Tests/MesureDesConnaissancesTests.cs` (`Explicit`, ~20 s) ; tableau dans
`Logs/mesures/connaissances.md`. La branche Entretien a sa propre mesure (`MesureDeLEntretienTests`,
Finding 12) : le simulateur ne s'absente pas.

## 1. Ce qui a été mesuré

Quinze vies, graine 7, contenu complet, refuge aménagé, Souffle dépensé le séjour d'abord (au
registre) ; un profil passif et un profil actif (un toucher par seconde). Pour chaque vie : les
gestes que le joueur a faits, séparés en **neufs** (un creux jamais ouvert, une tribu jamais
accueillie) et **de redescente** (déjà faits dans une vie passée) — c'est ce que les verbes de
l'arbre peuvent retirer sans toucher à la découverte.

## 2. Les résultats

### 2.1 Quand les nœuds tombent

Passif et actif donnent **exactement** le même calendrier (le toucher ne change ni les creux, ni
les accueils, ni les renaissances) :

| Branche | Rang 1 | Rang 2 | Rang 3 | Rang 4 | Rang 5 |
|---|---|---|---|---|---|
| Creusement | vie 1 | vie 1 | vie 2 (la file) | vie 5 | **vie 11** (galeries connues) |
| Amélioration | vie 1 | vie 1 (la main sûre) | vie 3 | vie 5 (l'élan) | vie 10 (tout le monde suit) |
| Recrutement | vie 1 | vie 2 (les habitudes tiennent) | vie 3 | vie 4 | vie 5 |
| Renaissance | vie 2 | vie 3 (lire l'eau) | vie 5 | vie 7 | vie 10 (le chemin connu) |
| Entretien | — (absence ; Finding 12 : relève vers 21 h créditées, veille vers 54 h) | | | | |
| Construction | jamais (aucun compteur crédité) | | | | |

Par rapport au Finding 9 (novembre) : Renaissance glisse d'une vie (le refuge et le séjour ont
déplacé le compte des renaissances) ; le reste est inchangé.

### 2.2 Les gestes d'une vie : la redescente prend toute la place

Passif (l'actif diffère de quelques crans) :

| Vie | Creux neufs | Creux de redescente | Accueils neufs | Accueils de redescente | Crans de niveau | Croissance |
|---|---|---|---|---|---|---|
| 1 | 10 | 0 | 3 | 0 | 190 | 9 |
| 2 | 4 | 10 | 2 | 3 | 370 | 13 |
| 3 | 4 | 14 | 2 | 5 | 692 | 17 |
| 5 | 4 | 23 | 2 | 8 | 1 485 | 26 |
| 8 (refuge) | 4 | 32 | 1 | 13 | 3 141 | 40 |
| 10 | 4 | 41 | 1 | 16 | 4 621 | 49 |
| 11 | 5 | 45 | 2 | 17 | 5 610 | 53 |
| 13 (fond) | 2 | 54 | 1 | 20 | 7 283 | 62 |

- Une vie ouvre **4 ou 5 creux neufs** et accueille **1 ou 2 tribus neuves**, de la vie 2 à la vie
  12. Tout le reste est de la redescente : 10 creux en vie 2, **45 en vie 11**.
- Les **crans** dominent tout : de 190 à plus de 7 000 par vie. La main sûre (vie 1) les prend en
  charge dès le début ; sans elle, l'arbre serait une corvée.
- **« Galeries connues » tombe à la vie 11**, quand le joueur a déjà rouvert à la main près de 300
  creux de redescente (vies 2 à 10). La file (vie 2) aide, mais il faut toujours demander chaque
  creux.
- **« Les habitudes tiennent »** (vie 2) arrive au bon moment : la première vie où il y a des
  tribus à réaccueillir.

### 2.3 « Connu » laisse passer une tribu jamais accueillie

Relevé du code (`Automatismes.EstConnue`) : une tribu est « connue » si son creux porte de la
densité ; or une renaissance laisse de la densité sur **tous** les creux ouverts
(`Densite.AppliquerGain`), accueil fait ou non. Une tribu dont le creux a été ouvert mais qui n'a
pas été accueillie avant la renaissance devient donc « connue », et « Les habitudes tiennent » (ou
« Le chemin connu ») l'accueillera seule à la vie suivante, sans premier geste.

Mesuré : **une** tribu dans ce cas, à la fin de la vie 1 (son creux ouvert, son accueil pas encore
payable), dans les deux profils ; aucune ensuite. Le cas est rare, mais il tombe exactement sur la
première rencontre que la règle veut garder manuelle.

### 2.4 Inventaire des automatismes (relevé du code)

`Automatismes.Appliquer`, appelé par la partie après chaque pas (jamais pendant l'absence, sauf
« Le peuple continue », au retour) ; au plus un geste par verbe et par appel, dans cet ordre :

1. **La file** : un creux demandé d'avance, s'il est payable.
2. **Les habitudes tiennent** (ou le chemin connu) : réaccueille la tribu « connue » la moins
   profonde, si elle est payable.
3. **Galeries connues** (ou le chemin connu) : rouvre le creux suivant s'il est « connu » et
   payable.
4. **Tout le monde suit** (sinon **la main sûre**, ou le chemin connu) : monte la tribu dont le cran
   est le moins cher, s'il coûte moins de 10 % du mana (jusqu'au prochain seuil pour « tout le
   monde suit »).
5. **Le chemin connu** : rachète l'amélioration de lieu ou la technique ouverte la moins chère, si
   elle coûte moins de 10 % du mana — **n'importe laquelle**, pas seulement celles achetées dans une
   vie passée.

Il n'existe **aucun réglage** : pas de pause, pas de catégorie à couper, pas de réserve. La seule
borne est la part de 10 % du mana (`PART_DU_MANA_POUR_UN_ACHAT_AUTO`), appliquée achat par achat,
sans budget commun. Aucun verbe ne renaît, ne paie un aménagement ni une amélioration de Souffle.

## 3. Ce que cela veut dire

1. **L'arbre est à l'heure là où il faut** (main sûre, habitudes), et **en retard là où la corvée est
   la plus lourde** : rouvrir les creux. De la vie 4 à la vie 10, le joueur rouvre 18 à 41 creux
   par vie à la main (ou par la file), pour 4 ou 5 creux neufs.
2. **La règle « connu » a un trou**, petit mais exactement sur la première rencontre.
3. **Les réglages d'automatisme proposés par #164 n'existent pas** dans le code ; ils seraient du
   travail neuf (interface et état), pas un réglage d'un système existant.
4. **Lire l'eau** (vie 3) et **le chemin connu** (vie 10) suivent les renaissances ; les avancer
   n'a pas de raison mesurée ici. La fatigue des renaissances reste à mesurer en vraie partie (#110).

## 4. Les choix à soumettre à l'auteur

**Q1. Galeries connues.** La règle des assises (§6.1, Finding 9) veut que le dernier nœud d'une branche ne tombe « pas avant
l'assise V » ; c'est ce qui le met à la vie 11. Deux voies :
- **A (recommandé)** — échanger les rangs 3 et 5 de Creusement : « galeries connues » à la vie 2,
  « la file » à la vie 11. Le joueur ne rouvre plus à la main ce qu'il a déjà ouvert ; la file,
  utile pour les creux **neufs**, devient l'horizon. Les creux neufs restent à la main.
- **B** — garder l'ordre et resserrer le couple (A, B) de Creusement pour le rang 5 vers la vie 5
  (contredit §6.1 : arbitrage à consigner).

**Q2. « Connu ».** Recommandé : « connue » = **accueillie au moins une fois** (un marqueur permanent
par tribu, rempli à l'accueil), au lieu de la densité du creux. Nouvelle persistance : migration
qui marque comme accueillies les tribus des creux chargés (comportement actuel pour les sauvegardes
existantes), tests du cas mesuré. Les creux restent « connus » par la densité (le geste neuf y
est de creuser, pas d'accueillir).

**Q3. Le chemin connu et les bonus.** Recommandé : le laisser racheter **n'importe quel** rang
ouvert (comportement actuel). Après les Findings 17 et 18, ces achats n'ont plus d'enjeu dès la
vie 2 : une liste des achats passés serait de la persistance sans effet.

**Q4. Réglages d'automatisme** (pause, catégories, réserve). Recommandé : **une seule pause générale**
dans Héros ▸ Connaissances, si l'auteur la veut ; pas de réserve ni de catégories avant une vraie
partie qui montre le besoin (#110).

**Q5. Construction.** Recommandé : **ne pas montrer la branche** tant qu'aucun aménagement ne la
crédite (comme la revue le dit), et décider de son activation avec le refuge vécu (#74).

## 5. Limites

- Joueur simulé continu : il ne fait pas tourner les verbes (il achète déjà tout seul). Les gestes
  comptés sont ceux qu'un joueur sans verbe ferait ; ce que les verbes retirent réellement se lira
  en vraie partie (`journal.jsonl`).
- Une graine ; le calendrier des nœuds tient à des compteurs, il varie peu.
