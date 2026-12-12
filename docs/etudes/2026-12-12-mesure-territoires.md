# Les améliorations des six territoires, mesurées (#116, lot A)

Date : 2026-12-12. Statut : **mesure au simulateur, à arbitrer**. Suite de la [mesure de la
Noue](2026-12-12-mesure-noue.md) (#162, Finding 17), étendue aux six lieux comme le demandent les
fiches du [Gour](2026-12-12-fiche-territoire-gour.md), de l'[Aven](2026-12-12-fiche-territoire-aven.md),
de la [Fosse](2026-12-12-fiche-territoire-fosse.md), de la [Faille](2026-12-12-fiche-territoire-faille.md)
et de la [Saumure](2026-12-12-fiche-territoire-saumure.md) (« mesurer les quatre conversions
production seule ; ratios 2/3/4/6 ; contenance, durée des vies, pic et Souffle »). Aucune
constante, aucun registre, aucune sauvegarde ni aucune référence n'a bougé.

Outil : `Assets/IdlePond/Tests/MesureDesTerritoiresTests.cs` (`Explicit`, ~1 min 40) ; tableaux
dans `Logs/mesures/territoires.md`.

## 1. Ce qui a été mesuré

Quinze vies, graine 7, contenu complet, refuge aménagé dès sa proposition, Souffle dépensé le séjour
d'abord, joueur continu sans toucher. Onze variantes :

- **aucune** amélioration de lieu (la référence) ;
- le **registre** actuel (×6 par rang ; remises de coût et production composée), acheté
  « opportuniste » (≤ 10 % du mana) ou « toutes » (dès que payable) ;
- le catalogue candidat **production seule** des fiches, émulé : chaque rang ajoute sa part
  (0,10 / 0,15 / 0,20 / 0,10, selon l'ancien rôle) au facteur du lieu, `L = 1 + Σ part × rang`,
  rangs remis à zéro à chaque vie, prix = coût de base du creux d'ancrage × ratio^rang, ratios
  ×2, ×3, ×4, ×6 ;
- une variante témoin : production seule ×3, mais **sans relever le pic** (le surplus de mana est
  crédité, le pic de production ne le voit pas).

Ce que la mesure de la Noue ne comptait pas, et que celle-ci compte : le **pic de production**. Il
fait le Souffle gagné (`pic^0,5`) et la densité laissée sur les creux (`pic^α`), donc la production
de la vie suivante.

## 2. Les résultats

### 2.1 Le rythme ne bouge pas

| Variante | 15 vies (h) | Fond | Gour | Aven | Fosse | Faille | Saumure |
|---|---|---|---|---|---|---|---|
| aucune | 43,9 | vie 13, 34,6 h | vie 1, 0,45 h | vie 3, 6,8 h | vie 6, 15,8 h | vie 9, 24,2 h | vie 11, 29,3 h |
| registre ×6, toutes | 43,3 | vie 13, 34,1 h | 0,57 h | 6,8 h | 15,5 h | 23,6 h | 28,7 h |
| production seule ×3, toutes | 43,2 | vie 13, 34,0 h | 0,57 h | 6,7 h | 15,5 h | 23,5 h | 28,6 h |
| production seule ×6, opportuniste | 43,6 | vie 13, 34,3 h | 0,45 h | 6,8 h | 15,5 h | 23,8 h | 28,9 h |

Toutes les variantes arrivent dans **la même vie** à chaque lieu, à 40 minutes près sur 44 heures.
Le mana est à la contenance **100 % du temps dès la vie 2** (81 à 85 % en vie 1) : le surplus de
production n'est crédité qu'en vie 1 (et un peu dans la vie qui recommence au refuge), puis il est
perdu au plafond. Acheter « toutes » retarde le Gour de 7 minutes en vie 1, comme pour la Noue.

### 2.2 Tout l'effet passe par le pic, et il se compose de vie en vie

Pic de production et Souffle gagné, rapportés à la variante sans amélioration :

| Variante | Pic vie 2 | Pic vie 5 | Pic vie 8 | Pic vie 12 | Pic vie 15 | Souffle total (15 vies) |
|---|---|---|---|---|---|---|
| registre ×6, opportuniste | ×2,5 | ×18 | ×101 | ×730 | ×9 200 | ×96 |
| registre ×6, toutes | ×4,4 | ×89 | ×640 | ×11 000 | ×234 000 | ×484 |
| production seule ×2, toutes | ×7,8 | ×239 | ×7 000 | ×338 000 | ×19 000 000 | ×4 354 |
| production seule ×3, opportuniste | ×4,5 | ×64 | ×410 | ×10 000 | ×257 000 | ×507 |
| production seule ×3, toutes | ×7,1 | ×194 | ×4 200 | ×183 000 | ×12 500 000 | ×3 530 |
| production seule ×6, opportuniste | ×3,7 | ×41 | ×394 | ×7 900 | ×169 000 | ×412 |
| production seule ×6, toutes | ×5,6 | ×101 | ×966 | ×20 000 | ×922 000 | ×960 |
| **production seule ×3, toutes, sans le pic** | ×1 | ×1 | ×1 | ×1 | ×1 | **×1,00** |

- La variante témoin le prouve : sans le pic, le catalogue production seule ne change **rien**
  (Souffle identique à la référence, à l'unité près). Le mana qu'il ajoute est perdu au plafond.
- Avec le pic, l'effet **se compose** : le pic d'une vie fait la densité, la densité fait la
  production de la vie suivante, qui fait le pic suivant. Un facteur ×1,6 à ×2 en vie 1 devient
  ×170 000 à ×19 000 000 en vie 15.
- Le **registre actuel le fait déjà** (×234 000 en vie 15 par la seule production composée de ses
  six « herbiers ») : le candidat production seule ne crée pas cet emballement, il le renforce,
  jusqu'à ×50 au ratio ×3 et ×80 au ratio ×2.
- Le **ratio** règle l'ampleur, pas le rythme : ×2 et ×3 font 4 000 et 3 500 fois plus de Souffle,
  ×6 en fait 1 000 fois plus. En « opportuniste », les ratios se valent (×400 à ×900).

### 2.3 Sur le front, les achats arrivent une vie trop tard

Rangs achetés du lieu, dans la vie où il est atteint et la suivante (registre ×6, toutes) :

| Lieu | Première vie | Rangs | Vie suivante | Rangs | Dernier achat |
|---|---|---|---|---|---|
| Noue | 1 | 14 / 18 | 2 | 18 | 0,18 h |
| Gour | 1 | 1 | 2 | 10 | 2,87 h |
| Aven | 3 | 0 | 4 | 3 | 0,57 h |
| Fosse | 6 | 0 | 7 | 6 | 0,57 h |
| Faille | 9 | 1 | 10 | 8 | 0,43 h |
| Saumure | 11 | 0 | 12 | 3 | 0,68 h |

À la première rencontre d'un lieu, ses améliorations sont presque toutes **plus chères que la
contenance** : on ne peut rien y acheter (0 ou 1 rang). La vie suivante, elles se rachètent en
quelques minutes, à mesure que la contenance remonte. Le catalogue candidat au ratio ×6 donne la
même chose (0 rang à l'arrivée, 1 à 4 la vie d'après). Le joueur ne voit donc jamais « le lieu
qu'il découvre » s'améliorer : il voit, une vie plus tard, des achats déjà dérisoires.

## 3. Ce que cela veut dire

1. **Les améliorations de lieu ne règlent pas le rythme**, ni dans la Noue (Finding 17), ni
   ailleurs. Le rythme reste fait par le séjour et la contenance (Findings 6 à 8, 19).
2. **Elles règlent l'échelle** : le pic, donc le Souffle et la densité, par un effet composé qui
   grossit de vie en vie. C'est la seule trace qu'elles laissent, et elle est énorme (×100 à ×4 000
   sur le Souffle total). Le seul achat de Souffle qui règle le rythme est le séjour (Finding 19), et le
   surplus ne le fait pas tomber plus tôt : les durées sont identiques.
3. **Leur prix est ancré trop profond** pour la première visite : la contenance du moment ne les
   couvre pas.
4. Le passage à « production seule » est donc **sûr pour le rythme** (aucun lieu atteint plus tôt ni
   plus tard), mais il amplifie la dérive du pic d'un ordre de grandeur ou plus.

## 4. Les choix à soumettre à l'auteur

**Q1. L'emballement du pic.** Le pic croît déjà ×234 000 en quinze vies avec le registre actuel ;
le candidat le porte à ×12 000 000 (ratio ×3, toutes) ou ×19 000 000 (×2). Trois voies :
- **A (recommandé)** — accepter l'échelle, mais **mesurer ce que le Souffle en trop achète** avant de
  fixer les parts : si le Souffle reste sans usage après le séjour, l'emballement n'a pas d'effet
  sur le jeu, seulement sur les nombres affichés.
- **B** — que les améliorations de lieu ne comptent **pas dans le pic** (production d'affichage et de
  mana seulement) : effet nul, mesuré ici (variante témoin). Elles deviendraient purement décoratives
  passé la vie 1.
- **C** — baisser les parts (par exemple diviser par deux) pour garder l'emballement au niveau du
  registre actuel.

**Q2. Le prix à la première visite.** Recommandé : ancrer le prix du rang 1 de chaque lieu **sous la
contenance au moment où le lieu est atteint** (par exemple au creux d'entrée du lieu plutôt qu'aux
creux 2 à 6 du lieu), pour que la découverte s'accompagne d'un premier achat. Comme pour la Noue
(Finding 17, Q1), un prix fixe reste dérisoire dès la vie suivante.

**Q3. Le ratio.** Les ratios ne changent pas le rythme ; ×3 « toutes » est l'emballement le plus fort
après ×2. Recommandé : choisir le ratio d'après Q1, pas avant.

**Q4. Les ajouts des fiches** (achats géographiques, spécialités ciblées) : ils n'auront pas plus
d'effet sur le rythme que les quatre conversions. Recommandé : les juger sur ce qu'ils montrent
(décor, récit), pas sur l'économie.

## 5. Limites

- Une graine, un joueur continu sans toucher et sans absence. Le toucher et l'absence ne changent pas
  la règle « au plafond dès la vie 2 » (Findings 10 et 12), mais l'actif n'est pas mesuré ici.
- Le surplus émulé n'est pas vu par le simulateur quand il estime le gain d'un niveau ; il relève le
  pic au pas près (60 s).
- Les spécialités ciblées (`T = 1 + 0,25 r`) ne sont pas mesurées : le registre ne sait pas cibler une
  tribu.
