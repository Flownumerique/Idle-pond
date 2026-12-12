# Le Souffle — les améliorations de renaissance, mesurées (#165)

Date : 2026-12-12. Statut : **mesure au simulateur, à arbitrer**. Suite des mesures de la
[Noue](2026-12-12-mesure-noue.md) et des [techniques](2026-12-12-mesure-techniques.md) ; direction :
[revue des systèmes de progression](2026-12-12-revue-des-systemes-de-progression.md). Aucune
constante, aucun registre, aucune sauvegarde ni aucune référence n'a bougé.

Outil : `Assets/IdlePond/Tests/MesureDuSouffleTests.cs` (`Explicit`, ~1 min 15) ; tableau complet
dans `Logs/mesures/souffle.md`.

## 1. Ce qui a été mesuré

Quinze vies, graine 7, contenu complet (62 creux), refuge aménagé dès sa proposition.

- **« Apprendre à porter »** (le séjour, `τ × 0,9^rang`, dix rangs) : ratio de prix ×10, ×30,
  ×100, ×1 000 et ×100 000 (le registre). Le joueur achète le séjour d'abord, puis le reste comme
  le simulateur. Prix payé par la politique de mesure ; le prix au ratio du registre est vérifié
  égal à celui du noyau.
- **Deux profils** : passif (ne touche jamais) ; actif (un toucher par seconde de présence, « Prendre
  plus fort » acheté). Plus la politique historique, qui n'achète pas le séjour.
- **Par le calcul** : ce que vaut « Améliorer l'eau » tribu par tribu, et quand la garde des
  reliques devient payable.

## 2. Les résultats

### 2.1 Le séjour est le seul achat qui raccourcit la partie

| Politique | Vie 1 | Vie 3 | Vie 5 | Vie 8 | Vie 12 | Vie 15 | Total | Fond |
|---|---|---|---|---|---|---|---|---|
| Passif, sans séjour | 3,13 h | 3,78 | 4,52 | 5,97 | 8,48 | 8,90 | **92 h** | vie 13 |
| Passif, séjour ×100 000 (registre) | 3,13 | 3,07 | 2,97 | 2,57 | 2,97 | 3,12 | **44 h** | vie 13 |
| Passif, séjour ×1 000 | 3,13 | 3,07 | 2,40 | 2,08 | 2,97 | 3,12 | 40 h | vie 13 |
| Passif, séjour ×100 | 3,13 | 2,77 | 1,95 | 2,08 | 2,97 | 3,12 | 39 h | vie 13 |
| Passif, séjour ×30 | 3,13 | 2,48 | 1,58 | 2,08 | 2,97 | 3,12 | 38 h | vie 13 |
| Passif, séjour ×10 | 3,13 | 2,02 | 1,58 | 2,08 | 2,97 | 3,12 | 37 h | vie 13 |
| Actif, sans séjour | 2,52 | 2,62 | 3,02 | 3,98 | 5,65 | 5,93 | **62 h** | vie 13 |
| Actif, séjour ×100 000 (registre) | 2,52 | 2,12 | 1,98 | 1,72 | 1,98 | 2,08 | **30 h** | vie 13 |
| Actif, séjour ×100 | 2,52 | 1,90 | 1,30 | 1,38 | 1,98 | 2,08 | 27 h | vie 13 |

- Le séjour **divise la partie par deux** (92 h → 44 h passif ; 62 h → 30 h actif). Le toucher la
  raccourcit d'un tiers de plus (Finding 10). Les deux s'additionnent sans se gêner.
- Le fond est atteint à la **vie 13** dans tous les cas : ni le séjour ni le toucher ne changent le
  nombre de vies, seulement leur durée.
- Le **ratio** ne déplace que le moment où les rangs tombent (2.2). Entre ×10 et ×100 000, la partie
  passe de 37 h à 44 h : 7 h d'écart, toutes prises dans les vies 2 à 8. Une fois les dix rangs
  tenus, les vies sont les mêmes (2,1 h → 3,1 h, puis le fond).

### 2.2 Quand les dix rangs tombent

Rang du séjour au début de chaque vie :

| Ratio | Vie 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|---|
| ×10 | 2 | 6 | **10** | | | | | |
| ×30 | 2 | 4 | 7 | **10** | | | | |
| ×100 | 1 | 3 | 5 | 8 | **10** | | | |
| ×1 000 | 1 | 2 | 4 | 6 | 8 | **10** | | |
| ×100 000 (registre) | 1 | 2 | 2 | 4 | 5 | 6 | 8 | **10** |

Le prix au ratio du registre passe de 5 à 5 × 10⁴⁵ Souffle sur dix rangs : il n'est pas une erreur,
il étale les rangs jusqu'à la vie 9 (c'est l'intention notée dans `Constantes.cs`). Le profil
actif suit exactement le même calendrier : le Souffle gagné est le même, le toucher ne fait que
hâter le séjour.

### 2.3 « Améliorer l'eau » ne compte que pour la Noue et le Gour

Un rang ajoute 0,05 au **débit de base** de chaque tribu. Rapporté au débit de base de la tribu :

| Tribu | Débit de base | Un rang vaut | Dix rangs |
|---|---|---|---|
| Vairon (Noue) | 0,2 | +25 % | +250 % |
| Épinoche (Gour) | 0,8 | +6 % | +63 % |
| Ombre (Gour) | 6,4 | +0,8 % | +8 % |
| Torpillon (Aven) | 102 | +0,05 % | +0,5 % |
| Esturgeon (Fosse) | 1 600 | +0,003 % | +0,03 % |
| Cœlacanthe (Saumure) | 2,1 × 10⁵ | +0,00002 % | +0,0002 % |

Comme le débit de base double à chaque rang de tribu, « Améliorer l'eau » est une amélioration de
la Noue et du Gour qui porte le nom d'une amélioration globale. Dès l'Aven, elle ne fait plus rien,
alors que son prix (2 × 4^rang) monte comme celui des ciblées. C'est le piège que la revue
signalait (« ne pas traiter +0,05 de débit comme +5 % »).

### 2.4 La garde des reliques est payable dès la vie 2

Prix 50 / 300 / 1 800 / 10 800 Souffle ; la partie de référence gagne 500 Souffle en vie 1 et
9 × 10⁵ en vie 2. Les quatre rangs sont payables **à la fin de la vie 2** : la garde n'est pas une
décision, c'est un achat de la deuxième renaissance.

### 2.5 La production ne règle pas le rythme

Les durées du tableau 2.1 ne dépendent pas de ce que le joueur fait de son Souffle en ciblées et en
globale (Finding 6, confirmé ici : creux identiques et Souffle gagné à un facteur 1,5 près entre les
politiques). Seuls le séjour et le toucher touchent au temps.

## 3. Ce que cela veut dire

1. **Le séjour est le vrai levier**, comme le Finding 8 l'avait vu. Avec le toucher, c'est la seule
   chose que le joueur fait qui raccourcit sa partie. Le ratio règle **quand** il sent l'effet :
   ×100 000 le fait attendre la vie 9, ×100 la vie 6, ×10 la vie 4.
2. **« Améliorer l'eau » ne fait pas ce que son nom dit.** Elle aide les deux premiers lieux et rien
   d'autre. La variante de la revue (+5 % du débit des tribus, `1 + 0,05 × rang`) serait une vraie
   globale ; elle grossirait les chiffres partout, sans toucher au rythme.
3. **La garde des reliques** n'a pas de prix qui compte : elle est payée à la vie 2.

## 4. Les choix à soumettre à l'auteur

**Q1. La courbe du séjour.** Recommandé : **×100**. Les dix rangs à la vie 6 au lieu de 9, la partie
passive à 39 h au lieu de 44 h, l'effet senti dès la vie 3 (2,8 h au lieu de 3,1 h). Garder le
plafond de 10 rangs. ×10 met tout à la vie 4 : le dernier rang n'est plus un horizon. Garder
×100 000 est défendable si l'on veut que le séjour reste à acheter jusqu'à la vie 9.

**Q2. « Améliorer l'eau ».** Recommandé : la passer en **pourcentage du débit des tribus**
(`1 + 0,05 × rang`, sans toucher ni ambiant), comme la revue le proposait. Elle redevient
globale et ne crée pas de deuxième achat global. Migration : les rangs déjà tenus gardent leur
nombre, leur effet change de forme ; les parties de référence bougent (régénération à consigner).

**Q3. La garde des reliques.** Recommandé : la **laisser telle quelle** pour l'instant. Elle n'est pas
un choix, mais elle ne gêne pas ; à revoir avec les expéditions (#84), si les reliques deviennent
plus nombreuses.

**Q4. Une production permanente par territoire** (variante de la revue) : non recommandée. Ce serait
un troisième multiplicateur de production, et la production ne règle pas le rythme.

## 5. Limites

- Joueur simulé continu, sans absence ; l'actif touche **à chaque seconde de présence**, ce qui est
  une borne haute du toucher réel.
- Une graine. Les durées de vie sont des propriétés de la courbe et changent peu d'une graine à
  l'autre (Finding 6).
- « Améliorer l'eau » est lue sur le débit de base ; les multiplicateurs (niveaux, seuils, ciblées)
  s'appliquent après et ne changent pas la proportion.
