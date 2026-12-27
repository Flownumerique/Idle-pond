# Simulation : fouiller, garder ou briser, nourrir le corail

**Date** : 2026-12-27. **Objet** : §5 du design `docs/superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md`.
**Rejouer** : `outils/simulation-segments/lancer.sh` (tous les scénarios, une demi-minute environ). L'outil travaille sur
une copie du noyau ; le jeu n'est pas modifié.

> **Huit simulations.** Le réglage à retenir est celui de la **seconde** ; la troisième le vérifie sur le jeu nettoyé, la
> quatrième sur l'étape 2 seule (six cavités), la cinquième y ajoute les expéditions, la sixième le savoir, la septième tout le contenu, la huitième six savoirs qui changent une règle : **c'est elle qui fixe l'étape 2**. Les scénarios
> de la première portent le préfixe `1-`, ceux de la seconde `2-`.

## Ce qui est simulé

Du premier creux au fond de la Fosse (42 creux), avec le vrai noyau. S'y ajoutent douze cavités, le mur de
l'Aven, le choix dans l'œuf et sept nœuds de corail. Le joueur simulé achète au mieux, sans pause ni toucher.
Il fouille un lieu quand celui-ci donne au plus 15 % de son mana, et rentre quand il piétine.

**Non simulés** : les reliques « de règle », les règles propres à chaque lieu, le choix de vie, les expéditions, les représentants, la
phase finale. Un humain sera plus lent : seules les **comparaisons** entre scénarios sont solides, pas les heures.

## Première simulation

| Scénario | Aven | Fond de la Fosse | Vies | Vies sans rien de neuf |
|---|---|---|---|---|
| Jeu actuel | 3,2 h | 6,2 h | 7 | 0 |
| Jeu actuel, mémoire de profondeur ×1,2 | 2,1 h | **jamais** (creux 35 à 47 h) | 60 | 48 |
| Design v2, tel qu'écrit, mémoire ×1,2 | 3,1 h | 6,5 h | 6 | 0 |
| … sans corail | 3,1 h | 6,6 h | 6 | 0 |
| … en brisant tout | 3,1 h | 6,0 h | 4 | 0 |
| **Réglage retenu** | 3,1 h | **6,9 h** | 7 | 0 |
| … sans corail | 3,1 h | 8,3 h | 8 | 0 |
| … sans éveil des reliques gardées | 3,1 h | 9,0 h | 8 | 0 |
| … en brisant tout | 3,2 h | 11,1 h | 8 | 0 |
| … en brisant tout, sans corail | 3,2 h | 19,7 h | 16 | 3 |
| … mémoire d'aujourd'hui (×1,4) | 2,4 h | 4,9 h | 5 | 0 |
| … joueur qui refuse de perdre du mana | jamais | jamais (creux 18) | 60 | 57 |

**Réglage retenu** : mémoire ×1,2 par creux au lieu de ×1,4 ; première fouille six fois plus longue que dans
la v2 ; reprise deux fois plus courte (et non cinq) ; une relique gagne +50 % de sa force par vie où elle est gardée.
Décalé (travail −20 à +50 %, forces, reprise ×3, mémoire ×1,15), il donne entre 6,9 et 8,7 h, toujours sans vie vide.

## Ce qu'on apprend

1. **La mémoire de profondeur doit baisser.** Au taux actuel, les reliques ne font qu'accélérer un jeu déjà trop
   rapide. À ×1,2, le jeu ne se finit plus sans elles : elles deviennent bien la source de progression.
2. **Dans la v2, garder était un faux choix.** Reprendre une relique prenait quelques minutes, et tout briser
   allait même plus vite (6,0 h contre 6,5 h). Le réglage retenu inverse cela, et le corail compte enfin.
3. **Première fouille sans solde.** Fouiller son seul lieu productif bloque le début : le Gour passait de 0,6 h
   à 6,5 h. La fouille ne doit se montrer **qu'après l'ouverture du Gour**.
4. **Le mur doit se lire.** Un joueur qui refuse de perdre un peu de mana reste bloqué sans fin au creux 18. L'écran
   doit dire ce que la fouille coûte, et que c'est elle qui ouvre la roche.

## Ce qui ne marchait pas encore

- **Les anciens lieux ne sont pas vraiment retravaillés.** À la fin, la Noue a 815 niveaux avec les fouilles,
  720 sans : le joueur l'améliore déjà au passage, car ses niveaux ne coûtent plus rien. Les niveaux ne suffisent
  donc pas comme vitalité. Piste : des **améliorations nouvelles dans les anciens lieux**, au prix du
  moment où leur cavité se découvre, et qui portent l'essentiel de la vitalité.
- **Le rythme reste trop rapide** : 6,9 h contre 6,2 h. La structure est meilleure, pas encore la cadence. Seules
  sept cavités sur douze et trois nœuds sur sept servent avant le fond de la Fosse.
- **Garder et briser ne s'opposent pas assez** : remplir toutes ses places est toujours le meilleur choix. La
  décision porte sur *laquelle* garder.

# Seconde simulation : des travaux dans les anciens lieux

Chaque cavité ouvre maintenant ses propres **travaux**, payés en mana, qui portent seuls l'avancée de la fouille.
S'ajoute une règle du design oubliée la première fois : **quitter la Fosse demande les trois reliques de voyage**.
Avec cette seule règle, le premier réglage passe de 6,9 h à 10,6 h : les heures des deux parties ne se
comparent donc pas directement.

| Scénario | Aven | Sortie de la Fosse | Vies | Vies vides | Cavités |
|---|---|---|---|---|---|
| Niveaux seuls (premier réglage) | 3,1 h | 10,6 h | 11 | 2 | 11/12 |
| Travaux sans limite de rangs | 1,7 h | 6,5 h | 7 | 1 | 11/12 |
| **Réglage retenu : 5 rangs par cavité, sans mémoire de profondeur** | 1,8 h | **13,2 h** | 14 | 1 | 12/12 |
| … mémoire ×1,1 par creux | 1,6 h | 9,0 h | 10 | 0 | 10/12 |
| … mémoire ×1,2 par creux | 1,7 h | 8,6 h | 10 | 1 | 10/12 |
| … sans éveil | 2,4 h | 19,3 h | 21 | 6 | 12/12 |
| … en brisant tout | 2,6 h | 21,5 h | 15 | 0 | 12/12 |
| … sans corail | 1,8 h | jamais (creux 31) | 60 | 51 | 6/12 |
| … reliques sans force | 3,2 h | jamais (creux 24) | 60 | 49 | 8/12 |

« Vie vide » : ni creux nouveau, ni relique, ni nœud de corail.

**Réglage retenu [P]** : cinq rangs par cavité ; le premier coûte un quart du creux record au moment de la découverte,
chaque rang ×4,5 ; première fouille de 360 000 unités pour la cavité 1 de la Noue, ×2 et ×4 pour les cavités 2 et 3,
×1,2 par lieu, à 100 unités par rang et par seconde ; reprise deux fois plus courte ; éveil de +50 % par vie gardée,
**deux fois au plus**. Décalé d'environ 20 % (travail, forces), avec un prix ×4 ou 8 rangs, il reste entre 12,5 et 15,2 h, avec une
ou deux vies vides. À trois rangs, 16,5 h.

## Ce qu'on apprend

1. **Un prix ne protège rien, un nombre de rangs si.** Sans limite, le joueur montait jusqu'à 59 rangs par cavité et
   tout s'effondrait à 6,5 h. Avec cinq rangs, une fouille a une durée plancher que la richesse n'efface pas.
2. **Les anciens lieux revivent.** Trois des six reliques de la Noue et du Gour se trouvent alors que le record est
   déjà dans l'Aven ou la Fosse, et la Noue reçoit 130 des 330 rangs de la partie.
3. **La mémoire de profondeur peut disparaître.** Avec elle, la descente arrive au fond bien avant les reliques
   (3,5 h d'attente sur place à ×1,2, 1 h sans elle). Sans elle, creux et fouilles avancent ensemble.
4. **Les trois systèmes portent le jeu** : sans force des reliques ou sans corail, le joueur ne finit pas le segment.
5. **Éveil plafonné** : sans plafond, le joueur garde toujours les mêmes reliques et deux cavités ne servent jamais.
6. Un mur supplémentaire à l'entrée de la Fosse a été essayé, puis retiré : il ne changeait rien.

## Limites

- Le joueur simulé est présent sans pause et achète au mieux.
- Les reprises prennent encore 27 % du temps (3,6 h sur 13,2) : c'est la part la plus répétitive. Elle doit s'automatiser tôt
  (nœud « les cavités connues se fouillent seules », ici à la vie 7).
- Supprimer la mémoire de profondeur vide de leur effet trois nœuds de Connaissances qui en dépendent : à redéfinir.
- Les représentants et la phase finale ne sont pas simulés.

# Troisième simulation : le jeu nettoyé, sans bonus de profondeur

L'étape 1 retire toutes les réductions de prix des lieux, des techniques et des succès. `NETTOYE=1` les retire aussi de la
copie simulée.

| Scénario (jeu nettoyé) | Sortie de la Fosse | Vies | Vies vides |
|---|---|---|---|
| Jeu actuel, bonus de profondeur gardé | 6,8 h (fond) | 8 | 0 |
| Boucle des reliques, joueur qui refuse de fouiller son meilleur lieu | 27,4 h | 31 | 17 |
| **Boucle des reliques, joueur qui l'accepte quand il est bloqué** | **14,5 h** | 16 | 2 |
| … travail ±20 %, forces ±10 % | 13,3 à 15,7 h | 14 à 18 | 0 à 3 |
| … en brisant tout | jamais (creux 41 à 60 h) | 34 | 21 |
| … sans corail | jamais (creux 30 à 60 h) | 58 | 47 |

1. **Le bonus de profondeur ne peut pas partir seul.** Dans le jeu d'aujourd'hui, sans lui et sans les nouvelles reliques,
   le joueur reste au creux 22 à 60 h de jeu. Il part donc dans la même livraison que la boucle des reliques.
2. **Le nettoyage peut partir seul** : le fond de la Fosse passe de 6,2 à 6,8 h.
3. **Le mur doit parler.** Une fois le jeu nettoyé, le Gour donne une grande part du mana au moment où il faut le fouiller. Un
   joueur qui n'ose pas tourne en rond une vingtaine de vies vers le creux 23. L'écran doit dire que rien d'autre n'ouvrira la
   suite.
4. **Tout briser sans jamais changer d'habitude** ne finit pas le segment. Ce n'est pas une impasse : voir la quatrième
   simulation, qui corrige aussi l'idée d'une place de garde obligatoire.
5. **Le début est déjà vif** : avec trois touchers par seconde, le premier creux s'ouvre à 2,7 min (4,8 min avec un toucher par
   seconde, 10,2 min sans toucher). Rien à accélérer.

# Quatrième simulation : l'étape 2 seule

Six cavités (Noue et Gour), cinq nœuds de corail, partie menée jusqu'au dernier creux. Le prix des travaux part du creux de la
vie en cours : une partie déjà profonde aurait sinon des travaux impayables. Les trois connaissances de mémoire ne valent
plus rien, sauf dans le jeu actuel.

| Scénario | Creux 62 | Vies | Vies vides |
|---|---|---|---|
| Jeu actuel | 12,5 h | 15 | 0 |
| Six cavités, plus aucun bonus de profondeur | jamais (creux 35 à 47 h) | 60 | 49 |
| **Réglage retenu : ×1,35 par creux au-delà du 18e** | **10,3 h** | 12 | 0 |
| … ×1,3 / ×1,4 | 21,7 h / 8,8 h | 27 / 10 | 9 / 0 |
| … ×1,4 au-delà du 24e | 14,1 h | 17 | 0 |
| … travail ±20 % | 10,1 à 11,2 h | 12 à 13 | 0 |
| … forces ±10 % | 9,5 à 11,9 h | 11 à 14 | 0 |
| … joueur qui refuse de fouiller son meilleur lieu | 13,2 h | 15 | 0 |
| … sans corail | jamais (creux 57 à 47 h) | 60 | 37 |
| … en brisant toujours tout | jamais (creux 59 à 60 h) | 46 | 22 |
| … en brisant tout, puis en gardant dès la vie 20 | 27,6 h | 23 | 1 |

1. **Le bonus de profondeur ne peut pas disparaître partout à l'étape 2.** Il disparaît là où les reliques le remplacent, et
   reste plus bas jusqu'aux cavités de l'étape 3.
2. **Il n'y a pas d'impasse.** Sur les douze cavités, un joueur qui brise tout pendant vingt vies puis garde ses plus fortes
   reliques sort de la Fosse trois à quatre vies plus tard. Ses fragments ne sont pas perdus.
3. **Obliger à garder une relique ne protège pas** : s'il garde toujours la plus faible, il reste au creux 41 après 60 h. Mieux
   vaut cocher d'avance les plus fortes et laisser le choix libre.
4. Le réglage est sensible au bonus restant (×1,3 double presque le temps, avec neuf vies vides) : à remesurer dans le vrai noyau.

**Non simulé** : la plume et la dent (reliques de règle), les nouveaux effets des trois connaissances, les touchers.

# Cinquième simulation : des expéditions qui rapportent

Demande de l'auteur : une expédition doit rapporter autre chose que du mana. Un premier essai (découvrir une cavité, reprendre une
relique connue, ramasser des fragments) **ne changeait rien** : 10,3 h avec ou sans voyages. Le second leur donne des reliques
que la fouille ne donne pas, une par lieu profond, et un relevé qui avance une première fouille d'un quart. Le voyage passe la renaissance.

Réglage retenu : reliques profondes ×2, voyages de 20 à 45 min, bonus de profondeur ×1,3 au-delà du creux 18.

| Scénario | Creux 62 | Vies | Vies vides |
|---|---|---|---|
| **Réglage retenu** | **11,5 h** | 13 | 0 |
| … sans voyage | 21,7 h | 27 | 9 |
| … sans relique profonde | 21,4 h | 27 | 9 |
| … voyage annulé par la renaissance | 22,4 h | 27 | 10 |
| … sans relevé | 12,6 h | 13 | 0 |
| … forces ±10 % | 10,6 à 16,9 h | 11 à 18 | 0 à 2 |
| … travail ±20 % | 11,8 à 12,4 h | 13 | 0 |
| … joueur qui refuse de fouiller son meilleur lieu | 13,7 h | 15 | 0 |
| … voyages de 10 / 40 min pour la Noue | 11,4 / 14,2 h | 9 / 15 | 0 / 1 |
| … reliques profondes ×1,5 | 14,6 h | 16 | 1 |
| … bonus ×1,35 / ×1,25 | 9,2 h / jamais (creux 60) | 10 / 60 | 0 / 42 |
| … en brisant tout, puis en gardant dès la vie 20 | 31,1 h | 24 | 7 |

1. **Une expédition ne compte que si elle donne ce que rien d'autre ne donne.** Doubler la fouille ne sert à rien.
2. **Elle doit passer la renaissance** : sinon elle arrive trop rarement pour compter.
3. Le relevé pèse peu sur le temps (une heure) : son intérêt est de ne pas faire taire le lieu.
4. Le bonus restant peut descendre à ×1,3, plus près de sa suppression. À ×1,25, le jeu ne se finit plus.

**Non simulé** : le mana des voyages et l'absence de la tribu partie.

# Sixième simulation : le savoir remplace le bonus de profondeur

Décision de l'auteur : le savoir rapporté par les expéditions achète de nouvelles améliorations, et il est nécessaire pour vraiment
progresser. Le relevé de la cinquième simulation disparaît, et **tout le bonus de profondeur avec lui**.

Réglage retenu : douze savoirs de ×3 chacun, 3 savoirs pour le premier, 10 % de plus par suivant ; un voyage rapporte le rang de
son lieu (1 à 6) ; percer vers la Fosse, la Faille et la Saumure en demande 2, 5 et 8 ; le premier voyage dans un lieu profond
rapporte sa relique en plus.

| Scénario | Creux 62 | Vies | Vies vides |
|---|---|---|---|
| **Réglage retenu** | **10,7 h** | 10 | 0 |
| … sans voyage | jamais (creux 30) | 60 | 53 |
| … savoirs acquis mais sans effet | jamais (creux 39) | 60 | 45 |
| … voyage annulé par la renaissance | 36,5 h | 45 | 23 |
| … relique profonde rapportée sans savoir | 13,2 h | 15 | 1 |
| … sans relique profonde | 11,3 h | 12 | 0 |
| … sans les trois murs | 10,7 h | 10 | 0 |
| … sans corail | 13,3 h | 14 | 1 |
| … prix +25 % / hausse de 30 % au lieu de 10 % | 12,4 / 25,5 h | 11 / 32 | 0 / 15 |
| … travail ±20 % | 10,5 à 10,8 h | 9 à 10 | 0 |
| … forces +10 % / −10 % | 9,4 / 22,2 h | 10 / 6 | 0 / 0 |
| … voyages de 15 / 25 min pour la Noue | 8,5 / 12,8 h | 7 / 13 | 0 / 2 |
| … joueur qui refuse de fouiller son meilleur lieu | 11,2 h | 10 | 0 |
| … en brisant tout, puis en gardant dès la vie 20 | 13,5 h | 9 | 0 |

1. **Le savoir est nécessaire** : sans voyage, la partie s'arrête à l'entrée de la Fosse.
2. **La hausse des prix décide du rythme**, bien plus que leur niveau. Trop raide, elle crée de longues vies sans rien de neuf.
3. **Une relique ne doit pas coûter un voyage de savoir**, sinon elle ralentit le joueur (13,2 h au lieu de 11,3 h sans relique du
   tout). Le premier voyage rapporte donc les deux.
4. **Les trois murs ne ralentissent personne** : ils servent à dire au joueur pourquoi le savoir compte.
5. **Briser tout ne bloque plus** : le joueur finit en 13,5 h, avant même de changer d'habitude.
6. **Forces −10 %** : 22,2 h, dont une seule vie de 17 h. Le joueur simulé ne se croit jamais bloqué tant que des savoirs arrivent. Le vrai
   jeu devra proposer de renaître quand même.

# Septième simulation : ajouter du contenu, ne pas en retirer

L'auteur a refusé la sixième : un nouvel axe de jeu ne peut pas raccourcir la partie. Elle donnait des multiplicateurs sans
donner assez à faire. Ici : dix-huit cavités au lieu de six, vingt-quatre savoirs de ×1,5, une relique de voyage par lieu, sept nœuds de
corail, et chaque percée demande deux cavités du lieu d'avant. Aucune fouille avant l'ouverture du Gour.

| Scénario | Creux 62 | Vies | Vies vides |
|---|---|---|---|
| Jeu actuel | 12,5 h | 15 | 0 |
| **Réglage retenu** | **18,4 h** | 19 | 1 |
| … sans voyage | jamais (creux 30) | 79 | 68 |
| … sans corail | jamais (creux 30) | 66 | 46 |
| … savoirs de ×1,4 / ×1,6 | 22,9 / 16,7 h | 23 / 17 | 0 / 0 |
| … forces hautes / basses | 16,0 / 22,0 h | 15 / 23 | 0 / 0 |
| … travail −20 / +20 / +50 % | 16,8 / 21,7 / 22,1 h | 16 / 22 / 21 | 0 / 1 / 0 |
| … prix du savoir +30 % | 23,7 h | 25 | 2 |
| … une seule cavité par percée | 17,3 h | 18 | 0 |
| … joueur qui refuse de fouiller son meilleur lieu | 20,7 h | 22 | 2 |
| … éveil plus fort | 16,1 h | 15 | 0 |
| … en brisant tout, puis en gardant dès la vie 20 | 28,8 h | 17 | 1 |

1. **Aucun réglage essayé ne finit plus vite que le jeu actuel.**
2. **Demander trois cavités par percée bloque** : 52 à 58 h et 38 à 45 vies vides, ou jamais. Deux suffisent.
3. **Le joueur qui refuse de fouiller son meilleur lieu** n'atteint l'Aven qu'à 12,6 h au lieu de 4,1 h. L'écran doit lui montrer
   que cela vaut le coup.
4. **Pas simulé** : les six reliques qui changent une règle, les trois connaissances modifiées, les fragments des exploits. Tous
   accélèrent un peu.

# Huitième simulation : un savoir par lieu change une règle

Les six règles validées par l'auteur, sur le réglage de la septième.

| Scénario | Creux 62 | Vies | Vies vides |
|---|---|---|---|
| Septième simulation, voyages relancés aussitôt | 18,9 h | 20 | 1 |
| **Les six règles** (vrai noyau : 23,2 h, 16 vies, 1 vide — Finding 30) | **16,7 h** | 14 | 0 |
| … Noue seule (une seule tribu fouille) | 17,6 h | 17 | 0 |
| … Gour seul (traverser deux lieux) | 17,3 h | 17 | 0 |
| … Aven seul (recreuser) | 18,7 h | 17 | 0 |
| … Fosse seule (la glace) | 17,4 h | 19 | 1 |
| … Faille seule (fondre) | 19,4 h | 21 | 1 |
| … Saumure seule (deux voyages) | 18,7 h | 20 | 1 |
| Les six, savoirs de ×1,4 | 19,4 h | 17 | 0 |
| Les six, prix du savoir +30 % | 21,4 h | 17 | 0 |
| Les six, forces hautes / basses | 16,3 / 16,6 h | 14 / 14 | 0 / 0 |
| Les six, travail −20 % | 15,9 h | 11 | 0 |

1. **La partie raccourcit un peu et reste plus longue que le jeu actuel** (12,5 h) dans tous les essais. Plus aucune vie vide.
2. **Recreuser est la règle la plus jouée** : une vingtaine de fois. Fondre une relique n'arrive qu'une à trois fois.
