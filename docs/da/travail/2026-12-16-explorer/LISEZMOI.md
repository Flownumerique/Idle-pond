# Explorer à sa première apparition — maquette 4e (#190, #55)

2026-12-16. Statut : **maquette à valider par l'auteur** (roadmap J4, étape 4e). Rien n'est
intégré au jeu ; aucun code d'interface n'a changé.

Faite sur les **captures Unity réelles** de `main` (en-tête, pictogrammes de la barre du bas,
commande de creusement, rocher, scène d'ensemble de la Noue) et le **thème du jeu** (couleurs de
`Theme.uss`, Nunito, pictogramme « boussole » d'`Icones.cs`). Sont dessinés : Explorer dans la barre
du bas, son volet, sa carte, sa liste, le panneau informatif, et la cavité candidate N-4
([fiches 4c](../../../etudes/2026-12-16-monde-continu-4c-fiches-noue.md),
[planche 4b](../2026-12-16-planche-noue/LISEZMOI.md)). Les chiffres sont **illustratifs** ;
seul le prix de N-4 (1,99 k) et celui du creux 4 (829) suivent les fiches et le noyau.

```sh
outils/unity.sh captures
python -I outils/da/maquette_explorer.py Logs/captures docs/da/travail/2026-12-16-explorer
```

| Fichier | Ce que montre l'écran |
|---|---|
| `1-explorer-parait.png` | Les loches sont accueillies, le creux 3 est ouvert : N-4 devient **découverte** (vase et fente). Explorer entre dans la barre du bas avec un point de mana, comme l'onglet Améliorations ; une annonce courte, du même composant que « Un chapitre s'écrit ». **Aucune fenêtre** n'interrompt le jeu. |
| `2-explorer-ouvert.png` | Le volet Explorer : la coupe réelle de la Noue en carte (anneau d'or : le héros au fond ; anneau de mana : N-4 ; un seul « ? » sous le fond, sans nom), puis la liste compacte, une seule cible, avec son prix et **Ouvrir**. |
| `3-panneau-informatif.png` | Toucher la cavité dans la scène : un panneau **qui informe** (où, pour l'ouvrir, ensuite) et renvoie vers Explorer. **Pas de bouton d'achat** (conception §2, interaction B). |
| `maquette-explorer-4e.png` | Les trois côte à côte. |

## Ce qui suit les décisions existantes

- Révélation à la **découverte** de N-4 (prédicat proposé en 4c §4), pas au premier indice ni à
  l'ouverture.
- Achat d'ouverture **dans Explorer** (complément Explorer du 16 décembre), jamais au toucher du
  décor ni de la carte.
- Carte : seulement ce que l'état autorise ; un seul indice anonyme sous le fond ; héros et cible
  distincts.
- Cinq accès dans la barre du bas, dans l'ordre validé le 8 décembre : Héros · Mare · Explorer ·
  Carnet · L'œuf.

## À juger

1. **L'apparition** : le point de mana et l'annonce suffisent-ils, sans fenêtre ?
2. **Le verbe** « Ouvrir » (le lexique des achats n'est pas arbitré : ouvrir, dégager…).
3. **La carte** : la coupe réelle à l'échelle 1 est-elle lisible sur 390 px, ou faut-il une coupe
   simplifiée ?
4. **Le panneau** : les trois lignes (Où, Pour l'ouvrir, Ensuite) et le renvoi vers Explorer.
5. **L'annonce** : « Les loches connaissent un passage. » ; texte à relire (voix, acte).

## Ce que la maquette ne dit pas

- Les états « ouverte » de la carte et de la liste, et le cas de plusieurs cibles.
- Le mode paysage et le PC (trois colonnes, #135).
- Les captures d'en-tête montrent une mare pleine (2,85 k sur 2,85 k) : illustratif.
