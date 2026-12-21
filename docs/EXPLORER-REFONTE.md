# Explorer — composition validée et intégrée

21 décembre 2026 · #41, #55, #190 · prolongement de la PR #221.
Base actualisée : main `00a5d19`, incluant la refonte du retour d’absence (#238).
La [maquette](da/travail/2026-12-21-explorer/LISEZMOI.md) a reçu la réponse de l'auteur :
**« Oui, intégrer cette composition »**. La validation porte sur les sections de lieux à plat,
les cavités en tuiles sombres, l'action compacte et la miniature repliée sur téléphone.
Elle ne vaut pas recette du rendu Unity ni arbitrage des prix ou effets provisoires de N-4.

## Comportement intégré

Explorer garde son contrôleur et ses identifiants. Son en-tête est plus court, le bouton de
carte sobre, les lieux séparés par un filet. Les noms de lieux et les titres de la carte
utilisent Jersey 15 et les tailles du système existant. Les vues de carte et de liste, les
repères caméra/héros/fond, les règles de révélation et les liens gardent leurs rôles.

Les cavités connues sont des tuiles sur l'abysse. Elles viennent après la maîtrise et sa
miniature, **avant les détails** de jalons, tribus et magie, puis les liens du lieu. Ces détails
restent présents. Le prix est à gauche et le bouton Ouvrir à droite. Le prix et la raison
d'attente restent dans les informations, hors du bouton désactivé : lisibles sans toucher ni
survol, pleine opacité. Une cavité inconnue reste masquée ; une cavité ouverte garde son rappel
sans ligne de paiement. Le prix et la disponibilité viennent des calculs et du réducteur existants.

Les miniatures démarrent repliées sur **téléphone**, en portrait comme en paysage. PC et tablette
les montrent par défaut. « Voir la carte » les déplie ; « Replier la carte » les range.
Un choix explicite prime pendant la séance, même si le format change. Fermer puis rouvrir le
panneau ne l'efface pas ; aucune nouvelle donnée de sauvegarde n'est introduite. Le volet
compact garde sa règle de masquage et ses commandes d'agrandissement. La carte des profondeurs
reste accessible par son bouton, indépendamment du repli des miniatures.

La vue Carte des profondeurs reprend la typographie du système et regroupe ses liens de retour.
La géométrie de la coupe et la sélection des destinations sont celles du composant existant.
Les captures de contrôle produiront `ui-*-explorer.png` aux cinq cadres du générateur, en plus
des fichiers historiques `ui-*-debloquer.png` conservés pour les outils existants.

## Vérification

Tests Unity ajoutés/adaptés :

- Prix et raison placés hors du bouton inactif, tuile et action compacte, ligne de paiement
  masquée après ouverture et rafraîchissement sans mutation de partie.
- Défaut téléphone/PC/tablette et choix de repli conservé au changement de format, sans nouvelle
  persistance entre séances.
- Parcours de la première cavité : ordre avant les détails, toucher du bouton depuis le volet,
  un débit exact, acquis permanents identiques et commande cachée après ouverture.
- Le parcours de miniature commence par son état replié sur téléphone, puis vérifie la demande
  explicite, les hauteurs de volet et les visites sans dépense.

Contrôles exécutés sur le lot : **617 tests purs .NET réussis**, aucun échec ; **26 contrôles
du gabarit WebGL réussis** sous Chromium headless avec Playwright 1.49.1. Syntaxe C# 9 des
414 fichiers analysée sans erreur ; règles jumelles USS vérifiées et numérotation des
101 scénarios concordante entre le document et la grille. Les mesures `Explicit` ne font pas
partie du total ordinaire .NET.

**Ces tests Unity ne sont pas exécutés dans le Cloud.** Compilation Unity, EditMode et PlayMode,
captures réelles, build WebGL et recette PC/iPhone/iPad restent à faire. La maquette HTML
validée ne constitue pas une capture du panneau intégré. Les contrôles .NET et de syntaxe ne
résolvent pas les API Unity.

Sur le poste Unity : lancer les suites complètes, en particulier `PassageDesLochesTests`,
`FicheDeLieuJouableTests`, `VisiteTests`, `PlancheDesComposantsTests`, puis
`outils/unity.sh captures`. Rejouer les lignes **99 à 101** de `RECETTE-WEBGL.md`, et les parcours
de sauvegarde/renaissance du passage des loches. Vérifier les quatre formats de la maquette,
les deux orientations de tablette, taille UI maximale, état inabordable, défilement, clavier,
focus, absence de toucher traversant et absence de révélation future.

Les coûts, les acquis, la sauvegarde et les parties de référence ne sont pas modifiés.
Les autres arbitrages de la Noue et les conditions de J3/J4 restent ceux de la roadmap.

La mise à jour de main arrivée pendant ce lot est intégrée : styles du retour d'absence et
captures de contrôle correspondantes conservés, sans toucher à son crédit ni à ses commandes.
La recette doit couvrir leur coexistence avec les informations et les commandes de scène.
