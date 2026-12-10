# Protocole de mesure des performances (#52)

> Statut : **outil livré, mesures à faire sur appareils réels**. Ce document dit comment
> mesurer, quoi comparer et où ranger les résultats. Il ne fixe aucun objectif chiffré
> tant que les premières mesures ne sont pas faites (Q36 : fluidité et lisibilité avant
> lumières et effets ; cibles 390, 360 et 320 px de large).

## 1. L'outil

- **Réglages ▸ À propos ▸ Mesurer les performances ▸ Lancer la mesure.** Une ligne
  apparaît en haut de l'écran : images par seconde, temps d'image médian et au 95ᵉ
  centile, pire image, nombre de saccades (images de plus de 66 ms), mémoire.
- **Envoyer le relevé** (même page) emporte la mesure en cours dans le champ
  `performances` du paquet. `python3 outils/lire_releve.py` la résume.
- La mesure ne touche ni à la partie ni aux réglages. Elle s'arrête par le même bouton,
  et ne survit pas à la fermeture du jeu.
- Code : `Jeu/MesureDesImages.cs` (pur, testé), `Jeu/MesureDePerformance.cs` (Unity).

Ce que l'outil **ne mesure pas** : la batterie, la température, le GPU seul. Sur WebGL,
la mémoire rapportée est celle du tas Unity, pas celle de l'onglet. Ne rien promettre sur
ces points sans mesure externe (outils du navigateur, réglages du téléphone).

## 2. Le contexte à noter pour chaque mesure

La mesure enregistre seule : version, commit, plateforme, appareil, système, processeur,
carte graphique, taille d'écran, économie d'énergie, cadence visée, creux ouverts.
À noter à la main dans le tableau du §5 :

- le **navigateur** et sa version (WebGL) ;
- l'**état de la mare** : partie neuve, ou mare avancée peuplée (lieu, nombre de tribus) ;
- l'**orientation** et la **disposition** (panneau ouvert ou fermé, PC épinglé ou non) ;
- la **durée** (au moins 5 min ; 30 min pour la séance prolongée) ;
- ce qu'on a fait pendant la mesure (regarder, toucher en rafale, acheter, descendre).

## 3. Les scénarios

| # | Scénario | Économie d'énergie | Durée |
|---|----------|-------------------|-------|
| S1 | Partie neuve, mare regardée sans toucher | non, puis oui | 5 min chacun |
| S2 | Partie neuve, touchers en rafale et achats | non | 5 min |
| S3 | Mare avancée peuplée (sauvegarde de référence importée par fichier, #137) | non, puis oui | 5 min chacun |
| S4 | Mare avancée, panneau Tribus ouvert, défilement | non | 3 min |
| S5 | Mare avancée, vue d'ensemble, zoom et déplacement | non | 3 min |
| S6 | Portrait puis paysage (téléphone) ; fenêtre redimensionnée (PC) | non | 3 min |
| S7 | Onglet en arrière-plan 5 min puis retour (WebGL) | oui | 10 min |
| S8 | Séance prolongée, jeu normal | réglage du joueur | 30 min |

Pour S3 à S5, utiliser toujours le **même fichier de partie** (Réglages ▸ Sauvegarde ▸
Ouvrir un fichier), rangé avec les résultats, pour que les mesures se comparent.

## 4. Lire les résultats

- **Fluidité** : le 95ᵉ centile dit mieux que la moyenne ce que le joueur ressent.
  Une médiane basse avec un 95ᵉ centile haut signale des à-coups (ramasse-miettes,
  rechargement de texture).
- **Économie d'énergie** : comparer S1 et S3 avec et sans ; au repos (20 s sans geste),
  la cadence doit tomber à 15 i/s. Le noyau ne ralentit pas : vérifier dans le relevé que
  la progression (mana, creux) est la même à durée égale.
- **Fuite** : en S8, la mémoire de fin ne doit pas monter sans palier. Une montée
  régulière est à signaler avec le relevé.

## 5. Résultats

Une ligne par mesure. Joindre le relevé (`idlepond-releve-*.json`) dans
`docs/etudes/performances/` ou sur le ticket #52.

| Date | Commit | Appareil | Navigateur | Scénario | Énergie | i/s | Médiane | 95 % | Pire | Saccades | Mémoire max | Remarque |
|------|--------|----------|-----------|----------|---------|-----|---------|------|------|----------|-------------|----------|
| | | | | | | | | | | | | |

## 6. Ce qui reste à décider après les premières mesures

- des objectifs par classe d'appareil (téléphone d'entrée de gamme, tablette, PC) ;
- les profils Économie, Équilibré, Fluidité de la revue #66, seulement si les mesures
  montrent un écart qui les justifie ;
- toute baisse de qualité visuelle, qui reste soumise à arbitrage.
