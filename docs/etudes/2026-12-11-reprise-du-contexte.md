# La reprise du contexte de jeu (#124) — inventaire et options

> **Décision de l'auteur (2026-12-11) : option B** ; aucun tiroir ne se rouvre ; après une
> renaissance, toujours le fond. **Implémenté** : `Jeu/DernierRegard.cs` (`regard.json`, à côté
> des réglages), écrit avant chaque sauvegarde, repris une fois au démarrage et revalidé.
>
> **Statut d'origine : étude, à arbitrer.** Le ticket l'exige : « toute nouvelle persistance exige un
> arbitrage préalable ». Rien n'est codé. Les options B et C ajoutent une donnée gardée entre
> deux sessions ; l'option A n'en ajoute aucune.

## 1. Ce qui survit aujourd'hui à une fermeture (relevé du code, 2026-12-11)

| Quoi | Où | Survit à la fermeture ? |
|---|---|---|
| La partie : mana, tribus, creux, bonus, Souffle, reliques, **expédition en cours**, aménagements, scènes jouées | sauvegarde (`EtatJeu`, `Persistance`) | oui |
| Le bilan d'absence | calculé à la reprise (#24) | — (une fois, puis fermé) |
| Les réglages : volumes, format, taille, notation, mouvement réduit, contraste, objectif replié/affiché… | `Reglages` (fichier à part, jamais la partie) | oui |
| La hauteur du volet, tiroir par tiroir | `Volet` | **non** : le temps de la session |
| Le défilement de chaque tiroir | `MemoireDeDefilement` | **non** : le temps de la session |
| Le cadrage (de près / le lieu / l'ensemble), la bande observée, le décalage dans la Noue élargie | `SceneDeLaMare` | **non** |
| Le tiroir ouvert, l'onglet (Tribus / Améliorations), le lieu des améliorations, le rayon du Carnet | interface | **non** |

À la reprise, le joueur retrouve donc **sa partie entière**, puis l'accueil, le bilan d'absence,
et la mare **au cadrage par défaut** (le lieu, au fond, tiroirs fermés). Il perd où il regardait.

Ce qui n'existe pas encore et que le ticket cite : l'intention de vie (#98, à concevoir). Les
propositions d'aménagement (le refuge) sont dérivées de l'état : elles se retrouvent seules.

## 2. Ce que le ticket demande, et ses garde-fous

- Reprendre **le dernier lieu consulté s'il est encore accessible**, son cadrage, et un accès
  rapide aux objectifs et voyages valides ; sinon le lieu par défaut.
- **Jamais** : changer le point de renaissance, contourner un verrou, restaurer un panneau
  devenu faux, empiler des fenêtres après le bilan d'absence, créditer quoi que ce soit.
- Distinguer **état de jeu** (la sauvegarde) et **préférence d'interface**.

## 3. Trois options

| | Ce qu'on garde | Où | Ce que le joueur retrouve | Coût / risque |
|---|---|---|---|---|
| **A. Rien de plus** | rien | — | le cadrage par défaut, comme aujourd'hui ; mais le bilan d'absence propose « Revoir *le lieu* » vers le lieu **le plus bas atteint** et le voyage en cours, déduits de la partie | aucune persistance ; ne rend pas *son* dernier regard |
| **B. Le dernier regard, en préférence d'interface** | le cadrage, la bande observée (par son **lieu et creux**, pas un index), le décalage de la Noue | à côté des réglages, dans un fichier d'interface distinct de la partie | la mare comme il l'a laissée, **revalidée** à la reprise : creux fermé depuis (renaissance, import) → le fond ; lieu non atteint → le fond | une petite persistance, hors de la partie ; ne voyage pas avec un export de partie (c'est voulu) |
| **C. Le dernier regard dans la sauvegarde** | la même chose | `EtatJeu` | idem, et il suit la partie à l'export | mélange interface et jeu, que le ticket demande de séparer ; touche le schéma de sauvegarde et sa migration |

Dans les trois cas : **pas de tiroir rouvert** à la reprise (l'accueil, puis le bilan, puis la
mare : une seule chose à la fois), pas de défilement restauré (le contenu a pu changer pendant
l'absence), aucun effet sur la partie.

## 4. Recommandation

**B**, réduit au regard sur la mare (cadrage, creux observé, décalage de la Noue), revalidé à
chaque reprise contre la partie réelle, et **A** en complément dans le bilan d'absence (un lien
vers le voyage qui revient). C'est ce qui rend le contexte sans rien mélanger au jeu, et la
revalidation interdit par construction de montrer un creux fermé ou un lieu non atteint.

## 5. Questions pour l'auteur

1. B (préférence d'interface, hors partie), C (dans la sauvegarde), ou A seulement ?
2. Le tiroir ouvert à la fermeture doit-il se rouvrir ? (Proposé : non.)
3. Après une **renaissance**, la reprise suit-elle le dernier regard (revalidé) ou revient-elle
   toujours au fond, là où l'alevin vient d'éclore ? (Proposé : au fond, toujours.)
