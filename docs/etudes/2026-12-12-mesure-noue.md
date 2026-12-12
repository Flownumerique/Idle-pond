# La Noue — ses améliorations, mesurées (#162)

Date : 2026-12-12. Statut : **mesure au simulateur, à arbitrer**. Volet économique de #162 et de la
[fiche de la Noue](2026-12-12-fiche-territoire-noue.md) §3 ; direction : [revue des systèmes de
progression](2026-12-12-revue-des-systemes-de-progression.md) §1 (« production seule »). Aucune
constante, aucun registre, aucune sauvegarde ni aucune partie de référence n'a bougé.

Outil : `Assets/IdlePond/Tests/MesureDeLaNoueTests.cs` (`Explicit`, à la demande), sous .NET 8 :

```sh
dotnet test outils/dotnet/IdlePond.Pur.csproj --filter "FullyQualifiedName~MesureDeLaNoueTests"
```

Le tableau complet sort dans `Logs/mesures/noue.md` (non versionné, ~1 min 30).

## 1. Ce qui a été mesuré

- **Partie** : simulateur de référence (joueur continu, sans toucher), graine 7, contenu complet,
  huit vies ; le refuge est aménagé dès sa proposition (comme au Finding 15), pour mesurer aussi
  **la première vie au refuge** (la vie 8).
- **Deux catalogues** :
  - **registre** : les quatre achats tels qu'ils sont (vase −8 % creuser, herbier ×1,25 production,
    racines −20 % accueil, eau calme −10 % niveaux) ;
  - **production seule** : le candidat de la revue (+10 / +15 / +20 / +10 % de production des
    tribus de la Noue par rang, `L = 1 + Σ part × rang`, aucune remise). Il est **émulé** par la
    mesure : son surplus est crédité au relevé et ses rangs sont tenus hors de l'état ; il n'entre
    pas dans le pic de production, donc pas dans le Souffle.
- **Quatre ratios** de prix d'un rang au suivant : ×2, ×3, ×4 et ×6 (le registre). Ancres
  inchangées (creux 2, 3, 3, 4) ; le prix est payé par la politique de mesure
  (`Politique.AcheterUnBonusSelon`, nouveau, nul par défaut : parité intacte).
- **Façons d'acheter** : aucune ; opportuniste (le moins cher, s'il coûte ≤ 10 % du mana) ;
  production d'abord (l'herbier dès qu'il est payable) ; creusement d'abord (la vase dès qu'elle
  est payable) ; toutes dès que payables.
- **Deux fonds** : la Noue seule, ou avec les techniques et les améliorations des autres lieux
  prises aussi (au registre, ≤ 10 % du mana). Le fond ne change aucune conclusion ci-dessous.
- **Rapporté** : le mana épargné par les remises de la Noue (creux, accueil, niveaux) plus le mana
  produit en plus, **compté seulement quand le mana n'est pas à la contenance** (au plafond, un
  surplus est perdu).

## 2. Les résultats

### 2.1 La Noue ne vit que 25 minutes, puis une

| Vie | Noue creusée | Arrivée au Gour | Durée de la vie | Part de la vie au plafond de contenance |
|---|---|---|---|---|
| 1 | 0,42 h | 0,45 h | 3,13 h | 85 % |
| 2 | 0,02 h | 0,02 h | 3,48 h | 100 % |
| 3 | 0,02 h | 0,02 h | 3,78 h | 100 % |
| 8 (refuge) | 0,00 h | 0,02 h | 5,97 h | 100 % |

Ces chiffres sont **les mêmes dans toutes les variantes**, au centième d'heure près : aucun
catalogue, aucun ratio, aucune façon d'acheter ne raccourcit une vie. Même cause qu'aux Findings 6
et 7 : la vie dure ce que dure l'acquis de séjour. Dès la deuxième vie, le mana est à la contenance
pendant **toute** la vie.

### 2.2 Acheter dans la Noue retarde le Gour, sans rien raccourcir

Vie 1, Noue seule — arrivée au Gour, sans achat : **0,45 h**.

| Ratio | Opportuniste | Production d'abord | Creusement d'abord | Toutes dès que payables |
|---|---|---|---|---|
| ×2 | 0,45 h | 0,48–0,50 h | 0,53 h | 0,58 h |
| ×3 | 0,45 h | 0,48 h | 0,52 h | 0,57 h |
| ×4 | 0,45 h | 0,47–0,50 h | 0,53 h | 0,55–0,58 h |
| ×6 | 0,45 h | 0,45–0,47 h | 0,52 h | 0,53–0,57 h |

(Fourchettes : registre et candidat.) Tout acheter coûte jusqu'à **8 minutes** de descente dans la
première vie ; aucune façon ne fait arriver plus tôt.

### 2.3 Ce que chaque achat du registre rapporte (vie 1, « toutes dès que payables »)

| Amélioration | Rapporté / dépensé, ×3 | idem, ×6 | Lecture |
|---|---|---|---|
| Vase meuble | 0,03 | 0,009 | Le rang 1 vaut 1,8 fois son prix ; dès le rang 2, la Noue est presque creusée : rien à épargner. |
| Herbier | 1,3 | 0,4 | Le rang 1 se rembourse en ~4 min ; le reste tombe au plafond. |
| Racines | 0,009 | 0,003 | Deux tribus à accueillir, déjà presque payées quand les racines s'ouvrent. |
| Eau calme | 13 | 20 | Seule rentable : les niveaux de la Noue sont l'achat le plus répété. |

Dans les vies suivantes, la vase, l'herbier et les racines ne rapportent **rien** (0 à 0,05) ; la
remise de l'eau calme « rapporte » des montants énormes, mais sur un mana qui serait de toute façon
perdu au plafond : elle n'avance rien.

### 2.4 Le catalogue « production seule »

Vie 1 : rapporté / dépensé **0,2 à 0,6** de ×3 à ×6 ; à ×2 seulement, 0,85 à 1,7. Vies
suivantes : **0**, parce que le mana est toujours à la contenance. Le candidat ne change ni le Gour,
ni la durée des vies, ni la part au plafond.

### 2.5 Les rangs tenus : un achat de vie 1, une case à cocher ensuite

Rangs de la Noue tenus en fin de vie, sur 18 (« toutes dès que payables » / opportuniste) :

| Ratio | Vie 1 | Vie 2 | Vie 3 | Vie 8 (refuge) |
|---|---|---|---|---|
| ×2 | 18 / 17 | 18 (dès la 1ʳᵉ minute) | 18 | 18 |
| ×3 | 18 / 15 | 18 / 18 | 18 | 18 |
| ×4 | 17 / 12 | 18 / 18 | 18 | 18 |
| ×6 | 14 / 11 | 18 / 17 | 18 | 18 |

(Catalogue du registre ; le candidat donne les mêmes nombres à un rang près.) Comme au Finding 7 :
de ×2 à ×4, tout est acheté dès la deuxième vie, en une ou deux minutes ; à ×6, à un rang près à la
deuxième vie, entièrement à la troisième. Le ratio ne change vraiment que la première vie.

### 2.6 Prix par amortissement : aucun prix fixe ne tient deux vies

La fiche (§3) propose de fixer le prix d'un rang par une cible d'amortissement (30 s à 2 min au
début, 2 à 10 min ensuite). Production des tribus de la Noue dans la partie de référence, et prix
d'un rang de +10 % qui se rembourse en 60 s / 5 min :

| Moment | Production de la Noue | +10 % en 60 s | +10 % en 5 min | Prix du rang 1 au registre |
|---|---|---|---|---|
| Vie 1, ouverture de la vase (0 h) | 0,2 /s | 1,2 | 6 | 144 |
| Vie 1, ouverture de l'herbier (0,07 h) | 0,32 /s | 1,9 | 9,6 | 346 |
| Vie 1, ouverture des racines (0,20 h) | 1,0 /s | 6 | 31 | 346 |
| Vie 1, ouverture de l'eau calme (0,35 h) | 7,5 /s | 45 | 225 | 829 |
| Vie 1, arrivée au Gour (0,45 h) | 440 /s | 2 600 | 13 000 | — |
| Vie 2, ouverture (0,02 h) | 1,5 × 10⁹ /s | 8,7 × 10⁹ | 4,4 × 10¹⁰ | — |
| Vie 8, arrivée au Gour (0,02 h) | 2,3 × 10⁹¹ /s | 1,4 × 10⁹² | 7 × 10⁹² | — |

- **En vie 1**, le premier rang du registre coûte **20 à 100 fois** la cible d'amortissement :
  c'est pour cela que l'opportuniste n'achète presque rien avant le Gour.
- **De la vie 1 à la vie 2**, la production de la Noue au moment des achats est multipliée par
  **~10⁹**. Un prix déterministe par rang, fixé une fois, est soit un mur en vie 1, soit gratuit en
  vie 2 ; il n'existe pas de ratio entre les deux.

## 3. Ce que cela veut dire

1. **Le rythme ne se règle pas dans la Noue.** Aucun achat au mana ne raccourcit une vie : après la
   rampe de la première vie, c'est la contenance (le séjour) qui borne tout. Une amélioration de
   production au mana n'a d'effet économique que pendant les ~25 premières minutes de la première
   vie ; une remise de coût, pareil.
2. **Les remises de la Noue ne servent à rien**, sauf l'eau calme en vie 1. La vase et les racines
   ne remboursent pas 5 % de leur prix. Cela **confirme** la direction « production seule » de la
   revue (§1) : une remise sur des coûts qu'on paie en 25 minutes n'a pas de matière.
3. **Le catalogue candidat n'est pas plus « rentable »** que l'herbier du registre : en vie 1, il
   rend moins que ce qu'il coûte aux ratios ×3 à ×6 ; après, rien. Son intérêt est dans ce qu'il
   **montre** (la Noue qui s'élargit, #30) et dans le choix de la vie 1, pas dans le rendement.
4. **Le ratio n'est pas le bon levier.** Il ne joue que sur la vie 1 (14 à 18 rangs tenus) ; dès la
   vie 2, tout est acheté en une minute à n'importe quel ratio testé.
5. **Le prix par amortissement ne peut pas être fixe** : il faudrait qu'il suive la vie (×10⁹ de la
   vie 1 à la vie 2). Ce serait un prix qui dépend de l'état, ce que la fiche exclut (« jamais prix
   dynamique selon joueur ») ; et même ainsi, au plafond de contenance, payer ne coûte rien.

## 4. Les choix à soumettre à l'auteur

Rien n'est décidé ; recommandation en tête.

**Q1. Que doit être le catalogue de la Noue ?**
- **A (recommandé)** — Un achat de **première vie** et un **décor** ensuite. Prix calés sur la vie
  1, bien plus bas qu'aujourd'hui (le rang 1 de l'ordre de la cible 1 à 5 min : ~5 à 50 mana selon
  l'amélioration, ratio ×3), pour que l'élargissement (#30) se voie dès la première demi-heure.
  Dès la vie 2, les rangs se rachètent en une minute, ou par « Chemin connu » (#164) : la Noue
  retrouve son aspect à chaque retour sans gestion. On accepte que ce ne soit plus un choix
  économique après la vie 1, et on le dit dans l'interface (« rachète tout »).
- **B** — Un prix indexé sur la progression permanente (par exemple sur le coût du creux le plus
  profond atteint, ou sur la contenance), pour garder un « vrai prix » à chaque vie. Plus
  cohérent sur le papier, mais il contredit « jamais de prix dynamique », et au plafond de
  contenance payer ne coûte toujours rien : le choix resterait fictif.
- **C** — Garder les prix du registre (×6) : l'opportuniste n'achète presque rien avant le Gour
  en vie 1, puis tout dès la vie 2. C'est le pire des deux.

**Q2. Les parts de la production seule** (+10 / +15 / +20 / +10 %) : la mesure ne permet pas de
les départager, puisqu'elles n'ont d'effet qu'en vie 1, et faible. On peut les garder pour la
lisibilité (« +15 % de production dans la Noue »), sans enjeu d'équilibre.

**Q3. Les nouveaux achats proposés** (nénuphars, fleurs, mousses, jardin, chant, cercle,
résonance ; ouverts après 1, 3 ou 5 renaissances) : d'après cette mesure, ils n'auraient **aucun**
effet économique, puisqu'ils s'ouvrent dans des vies passées entièrement au plafond. Si on les
garde, c'est pour le décor et la collection, et leur prix est symbolique. À décider avant de les
coder.

**Q4. Le vrai levier est ailleurs.** Ce qui règle la durée d'une vie est le séjour (« Apprendre à
porter », #165) et le plafond de contenance. Les études #163 à #165 devraient partir de là ; je
propose de mesurer #165 de la même façon ensuite.

## 5. Limites

- Joueur **simulé** : continu, parfait, **sans toucher**. Un vrai joueur touche (le toucher compte
  beaucoup en vie 1) et s'absente ; la vie 1 réelle peut être plus longue, et la phase hors plafond
  aussi. À confronter à la vraie partie (#110), avec `outils/lire_releve.py`.
- Le catalogue candidat est **émulé** (surplus crédité au relevé, à la minute près) ; son surplus
  ne compte pas dans le Souffle. Vu qu'il est nul après la vie 1, l'écart est négligeable.
- « Rapporté » pour une remise compte le mana non dépensé, même quand ce mana aurait été perdu au
  plafond : il **surestime** les remises, il ne les sous-estime pas.
- Une graine, huit vies. Les conclusions (25 min puis 1 min, 100 % au plafond) ne dépendent pas du
  hasard : elles tiennent à la courbe.
