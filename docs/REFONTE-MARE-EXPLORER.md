# Mare et commandes de caméra — adaptation à la refonte UI

21 décembre 2026 · base main `39a9729` (PR #237) · poursuite de #221, #29, #34, #41 et #55.
Aucun changement économique ni nouvelle sauvegarde.

## Territoires de Mare

La PR #221 a été rebasée sur la refonte : navigation latérale et état d'onglet conservés,
styles et six états existants gardés, espacements du sélecteur commun passés en jetons.
Le comportement territorial et la mémoire de séance restent décrits dans
[MARE-GESTION-TERRITOIRES](MARE-GESTION-TERRITOIRES.md).

Les tests récents de main sont préservés. Le test de percée garde la Noue comme territoire
géré et vérifie que le Gour entre dans le sélecteur ; il ne demande plus deux territoires dans
une même liste locale. Le test de mémoire de liste utilise un espace de test pour forcer le
défilement sans dépendre de la hauteur des cartes redessinées. Le lien Explorer→Améliorations
vérifie la sélection dans le nouveau sélecteur commun.

Les correctifs du [lot précédent de cadrage](CADRAGES-RETOUR-ENSEMBLE.md) sont repris sans retirer
les ajustements de navigation intégrés sur main depuis leur écriture.

## Un bloc de commandes sur la scène

Lieu, objectif et expédition se suivent dans un conteneur de flux : leur place ne dépend plus
d'une hauteur de texte supposée. Les commandes de caméra sont regroupées dans un seul cadre
pixel à droite, avec une liste défilable. Les noms et les actions des commandes restent ceux du jeu.

`DispositionDeLaVisite` calcule le rectangle sur le cadre **réel de la scène**, donc tient compte
du panneau ouvert. Le bloc se resserre à droite des informations si la place suffit ; sinon il
passe dessous. Sa hauteur s'arrête avant Creuser/Dédier et le bord de la scène. Les changements
de géométrie, de format, de texte et de contenu recalculent la disposition. La largeur souhaitée
vient d'un jeton USS, séparée de la largeur provisoirement contrainte ; agrandir le cadre permet
ainsi de la retrouver. Les cibles au doigt réutilisent la hauteur de bouton du format.

Le calcul est pur ; le branchement UI Toolkit mesure les rectangles et applique largeur,
position et hauteur de défilement. Le glisser du ScrollView ne traverse pas vers l'eau, qui est
un élément frère. La carte interactive d'Explorer et ses paiements ne changent pas.

## Validation et limites

La projection pure couvre cinq tailles de cadre (PC, téléphone portrait/paysage, tablette et
petit téléphone), la contraction puis l'agrandissement et le cadre vide. Les tests PlayMode de
visite font défiler le bloc avant de toucher une commande ; un scénario vérifie ses limites,
l'absence de chevauchement avec les informations et le défilement sans mutation de partie.

Vérifications exécutées sur ce lot : **617 tests purs .NET réussis**, zéro échec ; les mesures
`Explicit` restent hors de la suite ordinaire. Les 46 tests ciblés de contexte, cadrage,
navigation et disposition passent. **26 vérifications du gabarit WebGL** passent avec
Playwright 1.49.1 et Chromium headless. Analyse de syntaxe C# 9 : 414 fichiers, zéro erreur ;
les API Unity ne sont pas résolues par ce contrôle. Règles jumelles USS vérifiées et UXML
analysé comme XML. La grille interactive et le document de recette portent les mêmes numéros
1 à 98 sans doublon.

**À exécuter dans Unity :** compilation, EditMode et PlayMode complets, en particulier
`TiroirsTests`, `VisiteTests`, `GlisserJouableTests`, `PlancheDesComposantsTests`, puis
`outils/unity.sh captures` aux quatre formats. Contrôler absence de chevauchement et de saut de
mise en page, visibilité du scroll et de toutes les commandes, focus, glisser/pincement/roulette,
réglage de taille UI, panneaux, rotation, voyage actif et retour du héros. Les captures HTML de
la maquette ne prouvent pas le placement de ce contrôleur Unity.

Unity reste absent du Cloud. Aucun PASS de recette matérielle ni succès de compilation Unity
n'est déclaré ici. Les lignes 96 à 98 de la recette restent « non testé ».

## Suite d'Explorer

La [maquette des quatre formats](da/travail/2026-12-21-explorer/LISEZMOI.md) est prête pour revue.
Le panneau ne sera refondu qu'après validation, comme demandé par la roadmap. La maquette ne
modifie aucune décision de révélation ou de conservation, ni la géométrie canonique des lieux.
