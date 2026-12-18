# Cadrages de la mare — correctifs #29 et #34

18 décembre 2026 · base `main` `9f6457b`, après les lots #218 et #220.
Code proposé pour compilation Unity et recette. Aucun changement de noyau, de constante
économique, de sauvegarde ou de partie de référence.

## Comportement

La navigation libre bornait le bas du champ à l'eau ouverte : elle ignorait la rive de roche
que le cadrage précédent réservait sous le fond. `NavigationLibre.Avancer` reçoit désormais le
nombre de bandes réellement dessinées. Elle autorise au plus une demi-bande de roche, cède
cette place avant de rogner la dernière bande d'eau et n'ajoute pas cette marge quand il n'y a
plus de roche dessinée. Un champ plus haut que la coupe commence à la surface, sans ciel vide.
Le souhait de caméra reste dans l'eau : menus et redimensionnements ne le déplacent pas.
Le mode rapproché Héros conserve son centrage sans rive supplémentaire.

Le zoom libre est aussi limité par la **hauteur** disponible, en plus de la largeur. Dans un
paysage ou un volet court, la caméra recule avant que le corps et sa bande soient coupés.
Le facteur reste entier ; le zoom demandé demeure en mémoire pour le retour au grand cadre.
Un cadre plus petit que le dessin ne peut pas tout montrer même à facteur 1 : contrôler le
repli de l'interface sur appareil. Cette borne garantit un espace minimal pour le corps et
sa bande, pas le contour exact de chaque calque d'éveil : leur contrôle visuel reste requis.

La vue d'ensemble mémorise le mode, le centre voulu, le suivi et le zoom **au choix du joueur**,
et les restitue au retour vers le mode précédent. Avant, le centre n'était retenu qu'à l'image
suivante et un retour depuis Héros reprenait de force le suivi. Un aller-retour entre deux
images conserve maintenant aussi le regard détaché. Choisir explicitement un autre cadrage
ou une destination garde son comportement de navigation volontaire.

## Validation

- Tests purs .NET : **601 réussis**, aucun échec ; les mesures `Explicit` ne sont pas incluses.
  Les 30 tests ciblés de `NavigationLibreTests` et `CadrageTests` passent, dont dix nouveaux cas
  couvrant rive, dernier creux, coupe entière, absence de roche et cadres courts.
- Syntaxe C# 9 : sept fichiers modifiés analysés avec Roslyn, aucune erreur de syntaxe ;
  ce contrôle ne résout pas les API Unity.
- PlayMode ajouté dans `GlisserJouableTests` : retour d'ensemble normal et entre deux images,
  avec mode Héros détaché et zoom manuel ; rive visible dans un cadre portrait imposé.
- Gabarit WebGL : **26 vérifications réussies** sous Chromium headless, Playwright 1.49.1
  comme dans le workflow du dépôt. Le faux loader ne compile ni ne charge le jeu Unity.
- **Non exécutés : compilation Unity, EditMode/PlayMode Unity, captures, build WebGL et essais
  PC/iPhone/iPad.** Unity n'est pas installé dans cet environnement.

Dans Unity, lancer `GlisserJouableTests`, `ScenePixelTests`, les tests d'Explorer, puis la suite
complète avant intégration. Rejouer les lignes **93 à 95** de `RECETTE-WEBGL.md`, plus la visite
d'un creux en vue d'ensemble, Recentrer, Revenir au fond, le passage des loches, les menus et
rotations, la renaissance et le mouvement réduit. Vérifier les silhouettes et les calques du
héros à chaque stade, ainsi que l'absence de récolte au glisser.

Ces corrections n'établissent ni la lisibilité à taille réelle, ni la place majoritaire de la
mare dans tous les volets. #29/#34 et #41/#55 restent ouverts ; aucun PASS de recette n'est déduit
des tests .NET. Voir la [roadmap Codex](ROADMAP-CODEX.md) pour les étapes dépendantes de l'auteur.
