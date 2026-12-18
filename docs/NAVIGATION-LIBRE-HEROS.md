# Navigation libre et autonomie du héros — option D

Spécification fonctionnelle fournie par l'auteur et traduction dans le jeu Unity actif.
Le C# reste la référence ; aucune reprise de la version web archivée. Complète
[Monde continu](UI-UX-V2-MONDE-CONTINU.md) et [Navigation](UI-UX-V2-NAVIGATION.md).

## Comportement livré

- Molette : déplacement vertical progressif ; molette horizontale : déplacement latéral.
  Cliquer-glisser ou glisser à un doigt : déplacement continu sur les deux axes.
- Ctrl + molette, pincement et boutons +/− : zoom. Les facteurs d'affichage restent entiers
  pour préserver le pixel art ; la commande de zoom s'accumule entre ces seuils.
- Le centre voulu et le zoom sont séparés de la taille des panneaux. Ouvrir un menu ne
  réinitialise pas le regard. Un glisser détache le suivi ; une nouvelle profondeur ne
  reprend pas de force une caméra détachée.
- Un toucher n'est traité qu'au relâchement. Tout glisser dépassant 8 unités de panneau,
  pincement, annulation de pointeur ou perte de capture annule la récolte. L'interception
  du refuge, des cavités, de la faune et de la carte reste prioritaire sur la récolte.
  Les gestes sont enregistrés exclusivement sur l'eau : défiler un panneau ne déplace
  pas simultanément la caméra.
- Le lieu observé et la localisation du héros sont affichés séparément. Hors champ,
  une indication de direction et de profondeur apparaît. Recentrer rejoint doucement
  le héros puis le suit. Faire venir conserve le regard et ordonne un trajet visible.
- Sur PC : catégories et sous-menus dans une colonne repliable à gauche, monde au centre,
  volet contextuel repliable à droite, dock Héros / Mare / Explorer / Carnet / L'œuf en bas.
  Téléphone et tablette conservent leurs volets adaptatifs. Toutes ces entrées utilisent
  les contrôleurs existants ; les règles de révélation et les validations d'achat restent
  celles du jeu.
- Les ambiances sonores suivent le territoire regardé avec le fondu existant.

## Autonomie retenue pour cette première version

Ces choix sont des paramètres de mise en scène ajustables, sans portée économique :

- position et trajet conservés seulement en mémoire de séance ; aucune migration de save ;
- promenade déterministe après 12 secondes de repos initial, puis pauses de 18 à 27 secondes
  selon le stade du héros ; vitesse de 36 pixels du monde par seconde ;
- trajet par l'axe du puits, puis vers le point local : aucune diagonale entre cavités à
  travers la roche. Les creux ouverts sont les seules destinations verticales ;
- promenade près des habitants des creux voisins, dans le bras de la Noue réellement élargi,
  et dans le passage des loches ouvert lorsque le petit corps tient dans le goulet.
  Les corps plus grands rejoignent le creux d'entrée ; ils ne sont pas rétrécis pour passer ;
- l'appel remplace le trajet précédent. Un nouvel achat de profondeur fait rejoindre le
  nouveau fond au héros, sans reprendre la caméra détachée. À la renaissance, retour au
  fond réellement ouvert et annulation de l'ancien trajet, avec la sortie de l'œuf existante ;
- aucun achat, aucune récolte, aucun ralliement, aucune expédition ni décision autonome ;
- mouvement réduit : pas de promenade spontanée ni de transition de caméra. Un appel
  explicite garde une nage linéaire lente pour être compréhensible sans téléportation.

Les interactions avec les tribus sont pour l'instant des visites contemplatives. Des
chorégraphies distinctes par peuple ou évolution pourront enrichir ce socle sans toucher au noyau.
Aucune nouvelle cavité ou fonction économique n'est inventée : les autres extensions utiliseront
les accès et géométries canoniques lorsqu'ils seront intégrés.

## Performances et validation

La caméra fournit les bandes visibles aux systèmes existants. Lumières et faune sont bornées
au champ ; les nageurs éloignés n'animent plus et leurs renderers sont désactivés. Le héros
continue son trajet même hors champ ; une image suspendue ne provoque pas de téléportation.
Le catalogue d'art reste chargé comme auparavant : cette livraison n'introduit pas de streaming
Addressables ni de mesure WebGL inventée. Profiler un build sur iPhone/iPad avant de décider
si un chargement d'assets par territoire est nécessaire.

`NavigationLibreTests` couvre bornes, indépendance du héros, conservation du regard au
redimensionnement, mouvement réduit, trajet par le puits, remplacement d'appel et suspension.
`GlisserJouableTests` couvre glisser sans commande économique, appel sans déplacement de caméra
et reprise du suivi. La suite .NET vérifie aussi le canon, la parité, la production et les saves.

Recette Unity/WebGL à exécuter sur PC, iPhone et iPad (portrait et paysage) : molette et Ctrl,
pincement à deux doigts puis relâchement successif, annulation du geste, panneaux défilants,
recentrage, appel dans un autre territoire et la cavité ouverte/fermée, renaissance en trajet,
production pendant la visite, mode de mouvement réduit, lisibilité du HUD et profilage mémoire/GPU.
Résultats de cette livraison : **539 tests .NET réussis**, ainsi que les **26 vérifications du
gabarit WebGL** sous Chromium headless, dont Ctrl + molette. Le workflow GitHub a également
réussi ses suites .NET et gabarit sur la première révision. Son job Unity est **désactivé par
la configuration du dépôt** (`RUNNER_UNITY`), donc ni compilation Unity ni PlayMode ne sont
validés ici. L'environnement Cloud ne contient pas l'éditeur Unity : aucune validation
visuelle ou matérielle n'est revendiquée par les tests purs.

## Correctifs après la première compilation Unity (18 décembre 2026)

La PR #218 n'avait pas pu passer PlayMode ; six tests y échouaient. Trois règles en sortent :

- **Le dernier creux, c'est le fond.** `BandeObservee` vaut `null` quand le regard est au
  dernier creux ouvert, comme avant : le lieu actuel (Mare ▸ Améliorations), l'exploration
  latérale et les mises en scène (cortège du refuge) lisent cette convention.
- **Suivre n'est pas décaler.** Tant que la caméra suit le héros (ou l'œuf qui sort sous
  l'arche), `DecalageDuLieu` vaut 0 : seul un regard détaché par le joueur porte un décalage.
  Sinon, la sortie de l'œuf sous l'arche passait pour un « bord droit déjà atteint ».
- **Un saut de plusieurs creux est une autre partie.** Une descente ouvre un creux à la fois ;
  si le nombre de creux augmente de plus d'un (sauvegarde rechargée), le héros est replacé au
  fond au lieu de nager depuis le haut.

Le test de l'indice du refuge compare désormais l'axe latéral au pixel près : la caméra suit le
héros qui rejoint sa place, le vertical est à lui.
