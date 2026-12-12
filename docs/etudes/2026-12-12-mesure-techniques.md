# Les techniques du héros, mesurées (#163)

Date : 2026-12-12. Statut : **mesure au simulateur, à arbitrer**. Suite de la
[mesure de la Noue](2026-12-12-mesure-noue.md) (Finding 17) ; direction :
[revue des systèmes de progression](2026-12-12-revue-des-systemes-de-progression.md) §2. Aucune
constante, aucun registre, aucune sauvegarde ni aucune référence n'a bougé.

Outil : `Assets/IdlePond/Tests/MesureDesTechniquesTests.cs` (`Explicit`, ~20 s) ; tableau complet
dans `Logs/mesures/techniques.md`.

```sh
dotnet test outils/dotnet/IdlePond.Pur.csproj --filter "FullyQualifiedName~MesureDesTechniquesTests"
```

## 1. Ce qui a été mesuré

Douze vies, graine 7, contenu complet, joueur simulé continu sans toucher, refuge aménagé dès sa
proposition. Les quatre techniques de coût du registre (pelle, geste, approche, mue ; 30 rangs),
achetées de quatre façons : **aucune**, **opportuniste** (la moins chère si elle coûte ≤ 10 % du
mana), **toutes dès que payables**, et une **borne** : les 30 rangs au maximum dès le début de
chaque vie, gratuits. Aucun catalogue de techniques au mana ne peut faire mieux que cette borne ;
le candidat de la revue (5 × −8 %, 5 × −8 %, 3 × −15 %, 5 × −5 %) a des maxima égaux ou plus
faibles que le registre (tableau 2.4), donc il est couvert.

Pour chaque technique : le mana dépensé, le mana qu'elle a retiré des prix payés (« épargné »), et la
part épargnée pendant que le mana n'était **pas** au plafond de contenance (seul ce mana-là pouvait
servir ailleurs).

## 2. Les résultats

### 2.1 Un creux de plus par vie, au plus ; la durée ne bouge pas

| Vie | Aucune : creux / durée | Opportuniste | Toutes dès que payables | Borne gratuite |
|---|---|---|---|---|
| 1 | 11 / 3,13 h | 11 / 3,15 h | 11 / 3,13 h | 11 / 3,20 h |
| 2 | 15 / 3,48 h | 15 / 3,50 h | 15 / 3,50 h | **16** / 3,53 h |
| 3 | 19 / 3,78 h | **20** / 3,83 h | **20** / 3,85 h | **20** / 3,85 h |
| 8 (refuge) | 42 / 5,97 h | **43** / 6,07 h | **43** / 6,07 h | **43** / 6,07 h |
| 12 | 60 / 8,48 h | **61** / 8,55 h | **61** / 8,55 h | **61** / 8,55 h |

Les techniques font gagner **un creux** par vie à partir de la troisième ; la borne gratuite ne
fait pas mieux, sauf un creux en vie 2. Les vies s'allongent de 1 à 6 minutes (le creux gagné se
paie en séjour). Le pic de production et le Souffle gagné montent, eux, d'autant plus que la partie
avance (Souffle ×1,4 en vie 3, ×4 en vie 8, ×22 à ×33 en vie 12 ; pic jusqu'à ×1 000 en vie 12) :
un creux de plus vaut un multiplicateur de lieu de plus, et le Souffle suit le pic. C'est par là,
et non par la durée, que les techniques comptent.

C'est la seule chose qu'une remise de coût sait faire et qu'une production ne sait pas : abaisser
un prix **sous la contenance**. Mais au rythme du simulateur, cela vaut un creux.

### 2.2 Tout est tenu dès la vie 3, quel que soit le prix

Rangs tenus en fin de vie, sur 30 : opportuniste 10 / 18 / 24 / 30 (vies 1, 2, 3, 8) ; toutes dès
que payables 14 / 22 / 27 / 30. Dès la vie 8, les 30 rangs sont achetés à la première minute.
Comme les améliorations de lieu (Findings 7 et 17), les techniques ne sont un choix qu'en vie 1 et
2.

### 2.3 Ce que chaque technique rapporte

Épargné / dépensé, « toutes dès que payables » (opportuniste entre parenthèses) :

| Technique | Vie 1 | Vie 2 | Vie 3 |
|---|---|---|---|
| Pelle de nacre (creuser) | 0,94 (4,1) | 1,2 (5,8) | 0,55 (18) |
| Geste sûr (niveaux) | 7,2 (23) | 19 (77) | 49 (250) |
| Approche (accueil) | **0,27** (1,2) | **0,16** (0,79) | 25 (25) |
| Mue facile (croissance) | 0,78 (3,3) | 1,1 (5,1) | 92 (92) |

- **Le geste sûr** est le seul achat franchement rentable partout : les niveaux sont l'achat le
  plus répété.
- **L'approche coûte plus qu'elle n'épargne** en vies 1 et 2 dès qu'on l'achète tôt : il reste trop
  peu d'espèces à accueillir. C'est le cas que #163 voulait vérifier (« un achat de recrutement ne
  doit pas coûter systématiquement plus que les économies restantes ») : il est réel.
- **Épargné hors plafond / dépensé** vaut au plus **0,17** (pelle, vie 1), et **0** dès la vie 2 :
  presque tout ce qu'épargne une technique est du mana qui serait resté au plafond. Son seul effet
  utile est le creux de plus (2.1).

### 2.4 Les recouvrements

Facteur minimal de chaque source sur chaque coût (produit de tous ses rangs ou nœuds) :

| Coût | Arbre (permanent) | Succès (permanents) | Techniques, registre | Techniques, candidat | Un lieu (ses coûts) | Tout ensemble |
|---|---|---|---|---|---|---|
| Creuser | ×0,70 | ×0,75 | ×0,60 | ×0,66 | ×0,66 | ×0,21 |
| Niveaux | ×0,81 | ×0,13 | ×0,67 | ×0,66 | ×0,59 | ×0,04 |
| Accueil | ×0,50 | — | ×0,59 | ×0,61 | ×0,51 | ×0,15 |
| Croissance | — | — | ×0,77 | ×0,77 | — | ×0,77 |

Trois couches (arbre, succès, techniques), plus les lieux, retirent chacune 25 à 50 % des mêmes
coûts. Les succès dominent déjà les niveaux (×0,13). Le candidat de la revue change peu les
maxima (de −10 % à +10 % selon le coût) : son intérêt est la lisibilité (moins de rangs), pas
l'équilibre.

### 2.5 Patience (calcul : le simulateur ne s'absente pas)

Plafond d'absence = 6 h × arbre (relève ×2, veille ×2) × (1 + 0,5 × rang de Patience), borné à 24 h.

| Arbre | Patience 0 | 1 | 2 | 3 | 4 |
|---|---|---|---|---|---|
| rien | 6 h | 9 h | 12 h | 15 h | 18 h |
| la relève | 12 h | 18 h | 24 h | 24 h | 24 h |
| relève et veille | 24 h | 24 h | 24 h | 24 h | 24 h |

La relève tombe vers 21 h d'absence créditée et la veille vers 54 h (`Technique.cs`, Entretien),
soit dans les deux ou trois premières vies d'un joueur qui revient une fois par jour. Ensuite,
Patience ne sert plus à rien : les rangs 3 et 4 n'ont jamais d'effet une fois la relève apprise.
La revue proposait d'étudier son transfert vers Entretien : la mesure le soutient.

## 3. Ce que cela veut dire

1. **Les techniques ne règlent pas le rythme non plus.** Au mieux, un creux de plus par vie ; la
   durée d'une vie reste celle du séjour (Findings 6, 7, 17). Ce creux nourrit le Souffle, et
   l'écart grandit avec les vies : c'est le seul effet durable, et la borne gratuite ne fait pas
   mieux que l'opportuniste dès la vie 3.
2. **Le prix et le nombre de rangs n'ont d'enjeu qu'en vies 1 et 2.** Ensuite tout est racheté à la
   première minute. Réduire à 5 / 5 / 3 / 5 rangs, comme la revue le propose, ne change aucun
   résultat ci-dessus : c'est un choix de lisibilité, et il est sans risque.
3. **Les doublons sont réels** : arbre, succès, techniques et lieux retirent tous une part des
   mêmes quatre coûts. Comme chacun ne fait gagner qu'un creux au mieux, c'est leur **lisibilité**
   qui souffre, pas l'équilibre.
4. **L'approche est mal placée** : achetée tôt, elle ne se rembourse pas en vies 1 et 2.
5. **Savoir-faire** (−10 % sur les améliorations de territoire) n'aurait pas de matière : ces prix
   sont négligeables dès la vie 2 (Finding 17).

## 4. Les choix à soumettre à l'auteur

**Q1. Le catalogue des techniques.** Recommandé : **le candidat de la revue** (pelle 5 × −8 %,
geste 5 × −8 %, approche 3 × −15 %, mue 5 × −5 %). Moins de rangs, maxima presque identiques,
aucun effet mesurable sur le rythme. Migration : un rang au-delà du nouveau plafond est ramené au
plafond (les rangs sont de la vie, donc perdus à la renaissance de toute façon).

**Q2. L'approche.** Recommandé : l'**ouvrir plus tard** (à la deuxième tribu du Gour, par exemple,
au lieu de 4 creux), pour qu'il reste assez d'espèces à accueillir après l'achat. Autre voie : la
retirer des techniques, puisque l'arbre (Recrutement) retire déjà 50 % au même coût.

**Q3. Patience.** Recommandé : la **retirer des techniques** et laisser le plafond d'absence à
l'arbre seul (relève, veille), qui le porte à 24 h dans les premières vies. Aucun joueur n'y perd
au-delà de la vie 3. Une sauvegarde qui tient des rangs de Patience les perd à la renaissance
suivante (ils sont de la vie) ; à la mise à jour, on peut les ignorer.

**Q4. Savoir-faire.** Recommandé : **ne pas l'ajouter** (rien à réduire après la vie 1).

**Q5. Exploration préparée** (durée des voyages). Pas mesurée ici ; si elle est retenue, plutôt
comme **apprentissage permanent** (#164) qu'au mana : au mana, elle serait rachetée à la première
minute de chaque vie, comme le reste.

## 5. Limites

- Joueur simulé continu, parfait, **sans toucher ni absence**. Patience est calculée, pas jouée.
- « Épargné » compte le mana non dépensé même quand il aurait été perdu au plafond : la colonne
  « hors plafond » corrige cela, et elle est presque nulle.
- La borne gratuite applique les remises du registre ; le candidat a des maxima égaux ou plus
  faibles, donc ses effets sont au plus ceux de la borne.
- Une graine ; les écarts (un creux) sont à la limite de ce qu'une graine peut dire, mais les
  durées de vie et les rangs tenus sont stables.
