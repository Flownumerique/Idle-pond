# Menu pause, et les réglages qui vont avec

Date : 2026-12-01. Statut : décidé en conversation (trois questions, trois réponses).

## Intention

Demande de l'auteur : « un menu start et un pause avec tous les réglages qui vont avec ».
Le menu start existait (spec `2026-10-08-ecran-d-accueil-design.md`) ; il gagne le retour
depuis le jeu et la touche Entrée. Le menu pause est neuf.

## Décisions

- **La mare continue pendant la pause.** Un idle ne s'arrête pas pour un menu, comme sous
  l'accueil. « Pause » est la pause du joueur ; aucune règle d'économie ne bouge.
- **On l'ouvre par la roue de la barre, par Échap et par le bouton Retour d'Android** (qu'Unity
  lit comme Échap). La roue n'ouvre plus directement les réglages : ils sont un geste de la pause.
- **Réglages ajoutés** : vibrations, écran toujours allumé, raccourcis clavier, confirmer la
  renaissance, et une économie d'énergie (demandée en plus par l'auteur : « réduire la
  consommation du jeu »).

## Le menu pause (`Jeu/UI/Pause.cs`)

Une couche comme celle de l'accueil (mêmes classes, voile, fondu de 0,25 s), au-dessus de la
mare, sous l'accueil. Titre « Pause », « La mare continue de vivre pendant ce temps. », puis :

- **Reprendre** (principal) ;
- **Réglages** — le tiroir passe devant, la couche s'efface ; le refermer ramène la pause ;
- **Écran d'accueil** — l'accueil s'ouvre avec le résumé de la partie ;
- **Quitter** — hors mobile et navigateur, comme sur l'accueil ;
- **En un geste** : trois puces qui basculent un réglage — son coupé, économie d'énergie, et
  vibrations sur mobile. Elles passent par le magasin, le tiroir les voit aussitôt.

Les annonces attendent la fin de la pause, comme elles attendent la sortie de l'accueil.

## Échap et le clavier (`Jeu/UI/Raccourcis.cs`, pur)

Échap recule d'un cran : un tiroir ouvert se ferme (ouvert depuis la pause, on y revient),
sinon la pause se ferme, sinon elle s'ouvre. Sous l'accueil, il ne fait rien. Il répond
toujours, raccourcis coupés compris : c'est le bouton Retour d'Android.

Raccourcis (réglage « Raccourcis clavier », PC seulement, oui par défaut) : Entrée continue
depuis l'accueil ; Espace creuse ; 1 à 5 ouvrent ou ferment Toi, Espèces, Débloquer, L'œuf,
Bibliothèque. Ces touches ne jouent ni sous l'accueil ni sous la pause, ni quand on écrit dans
un champ (le code d'une partie contient des chiffres). La liste est affichée dans les réglages.

## Les réglages ajoutés (`Reglages`, toujours en version 1 : un fichier ancien prend les défauts)

| Onglet | Réglage | Défaut | Effet |
|---|---|---|---|
| Son (mobile) | Vibrations | oui | `Vibrations` (pur) → `Vibreur` |
| Affichage | Économie d'énergie | non | `Energie` (pur), appliquée par la `Boucle` |
| Affichage (mobile) | Écran toujours allumé | non | `Screen.sleepTimeout` |
| Jeu | Confirmer avant de rentrer dans l'œuf | oui | sans, un toucher fait renaître |
| Jeu (PC) | Raccourcis clavier | oui | ci-dessus |

Les nouvelles lignes sont ajoutées en fin de page : « Effacer » ne bouge pas (les tests PlayMode le touchent).

**Vibrations.** Brèves, et seulement pour ce qui compte : toucher de la mare 12 ms, seuil 25,
ralliement 40, percée 60, renaissance 90. Un palier ordinaire ne vibre pas (la file creuse
seule). Un lot d'événements vibre une fois, de sa plus longue durée. Android par le `Vibrator`
du système (JNI ; `Handheld.Vibrate` dure une demi-seconde) ; iOS `Handheld.Vibrate` aux grands
moments seulement ; WebGL `navigator.vibrate` (`Plugins/WebGL/Vibrer.jslib`, rien sur Safari).

**Économie d'énergie.** 30 images au plus, et 15 après vingt secondes sans geste (toucher,
clic, touche, molette, souris qui bouge) ; le premier geste rend la cadence. Pas de
synchronisation verticale en économie, pour que la cadence soit tenue. La partie avance au
même pas : le pas du noyau ne dépend pas des images.

## Tests

EditMode `MenuPauseTests` (pur, passé sous .NET) : défauts et aller-retour des réglages,
fichier ancien, cadences, repos, Échap, permission des touches, Entrée, table des touches,
vibrations par événement et par lot.

À faire dans Unity : tests EditMode et PlayMode, puis à l'œil et au doigt : la pause en
portrait et en paysage, Échap et Retour, les vibrations sur un vrai téléphone, la cadence
qui tombe au repos.

## Hors périmètre

Remappage des touches ; manette ; arrêter vraiment le temps ; des effets de scène allégés en
économie d'énergie (caustiques, faune) — à mesurer d'abord sur un téléphone.
