# Simulation : fouiller, garder ou briser, nourrir le corail

**Date** : 2026-12-27. **Objet** : §5 du design `docs/superpowers/specs/2026-12-27-trois-segments-de-jeu-design.md`.
**Rejouer** : `outils/simulation-segments/lancer.sh` (vingt scénarios, moins d'une minute). L'outil travaille sur
une copie du noyau ; le jeu n'est pas modifié.

## Ce qui est simulé

Du premier creux au fond de la Fosse (42 creux), avec le vrai noyau. S'y ajoutent douze cavités, le mur de
l'Aven, le choix dans l'œuf et sept nœuds de corail. Le joueur simulé achète au mieux, sans pause ni toucher.
Il fouille un lieu quand celui-ci donne au plus 15 % de son mana, et rentre quand il piétine.

**Non simulés** : les reliques « de règle », les règles propres à chaque lieu, le choix de vie, les expéditions, les représentants, la
phase finale. Un humain sera plus lent : seules les **comparaisons** entre scénarios sont solides, pas les heures.

## Résultats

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

## Ce qui ne marche pas encore

- **Les anciens lieux ne sont pas vraiment retravaillés.** À la fin, la Noue a 815 niveaux avec les fouilles,
  720 sans : le joueur l'améliore déjà au passage, car ses niveaux ne coûtent plus rien. Les niveaux ne suffisent
  donc pas comme vitalité. Piste : des **améliorations nouvelles dans les anciens lieux**, au prix du
  moment où leur cavité se découvre, et qui portent l'essentiel de la vitalité.
- **Le rythme reste trop rapide** : 6,9 h contre 6,2 h. La structure est meilleure, pas encore la cadence. Seules
  sept cavités sur douze et trois nœuds sur sept servent avant le fond de la Fosse.
- **Garder et briser ne s'opposent pas assez** : remplir toutes ses places est toujours le meilleur choix. La
  décision porte sur *laquelle* garder.
