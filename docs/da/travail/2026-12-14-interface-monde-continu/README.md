# Interface de base et monde continu — revue visuelle du 14 décembre 2026

**Statut :** l'auteur apprécie la direction des trois concepts illustrés et demande de les argumenter et de les consigner. C'est une base de conception approuvée pour étude, pas une validation pixel à pixel ni un changement du noyau. Voir [monde continu](../../../UI-UX-V2-MONDE-CONTINU.md), #190, #21, #22, #23, #32, #55, #56 et #71.

## Références visuelles

Les trois concepts originaux générés pendant la discussion sont :
- `01-naissance.png` : format portrait, petite mare à la surface, alevin doré, HUD mana/débit et commande de descente.
- `02-premiere-extension.png` : format portrait, deux bassins et passage vertical, végétation et vie émergente, Héros/Mare/Explorer en bas.
- `03-royaume-developpe.png` : format paysage, coupe étendue avec cavités latérales et profondes, habitants, aménagements, végétation et minéraux, HUD et cinq accès.

**État du dépôt :** la description et les critères sont versionnés ici ; les trois PNG originaux n'ont pas pu être transférés directement via le connecteur GitHub. Les noms ci-dessus désignent les fichiers de l'archive fournie à l'auteur, à déposer dans ce dossier. Ne pas traiter des images absentes comme des assets intégrés.

Les chiffres (100/800/25 000 mana, +1/+8/+250 mana/s), l'apparition de chaque onglet, les espèces, structures et profondeurs montrées sont illustratifs. Il s'agit de trois stades, et non de trois variantes concurrentes de l'organisation d'achat. Les concepts sont picturaux et non pixel art : conserver le langage des sprites et assets réels, la coupe 2D et l'identité visuelle du projet. Pas de reproduction littérale des rendus.

## Pourquoi cette direction

1. **Naissance : intimité.** Une seule petite poche d'eau, limites physiques lisibles, alevin doré identifiable. La scène domine ; le joueur découvre la récolte et la production par les réactions de l'eau. Un HUD sobre et une action principale préparent la progression. Ne pas montrer de commande avant qu'elle soit pertinente ni annoncer un débit fictif. Le héros et les réglages gardent des accès stables ; aligner leur emplacement avec la navigation existante.
2. **Première extension : causalité.** Le même relief s'ouvre sous le joueur ; la transformation est la récompense visuelle du creusement. Garder la continuité de l'eau, les repères initiaux et la scène jouable. Corriger la représentation de cascade séparant deux bassins si le lieu canonique est immergé : le passage doit être réellement nageable et cohérent avec l'hydrologie du décor. Un seul héros doré reconnaissable ; les autres poissons correspondent aux tribus et à leur état réel. La commande de descente et la navigation restent stables. Aucun ajout de contenu, d'espèce ou de récompense à la première brasse hors #22.
3. **Royaume : ampleur.** Les cavités de fonctions variées, naturelles puis aménagées, permettent de voir le chemin parcouru. Les aménagements sont fixes et choisis par le joueur. Pas de ville uniforme, de salles en damier, de cadenas ni de dévoilement anticipé. Les silhouettes, niveaux de détail, lumières et mouvements restent lisibles à différents zooms. Le cadrage d'ensemble peut être choisi, pas imposé à chaque achat.

## Hiérarchie de l'interface à étudier

- HUD : mana disponible et débit effectif, profondeur selon les règles de révélation ; données secondaires consultables, pas de nouveau compteur décoratif. En portrait, une mare majoritaire (hypothèse de composition 70 % et cible minimale de recette existante 50 % en jeu normal) ; panneau de gestion temporaire et indépendant. En paysage, exploiter la largeur sans étirer le portrait.
- Conserver une commande principale de creusement stable dans l'UI de base, prix exact et disponibilité selon #71/#56, au vrai fond. Pas de bouton géant systématique si une version compacte suffit. Depuis un ancien lieu, retour au fond avant dépense selon les règles existantes.
- Héros : croissance, techniques/connaissances pertinentes. Mare : tribus et développement local (#32). Explorer : destinations et conditions d'ouverture. Carnet et L'œuf selon révélation réelle (#55). Aucun nouvel onglet de gestion ou réapparition de Débloquer.
- Achats toujours depuis l'UI de base, sans recherche obligatoire d'un objet dans la scène. Consultation du décor informative uniquement. Pour l'expansion latérale, étudier en priorité l'accès via Explorer (option A de la revue), en le comparant à un sélecteur d'expansion ou à Mare ; **choix non définitivement arbitré**. Le joueur doit pouvoir choisir librement entre cibles connues et éligibles, sans ordre économique global.
- Les commandes, prix et états sont autoritatifs ; pas de coûts ou de contenu inventés à partir des illustrations. Les verbes naturels (ouvrir/dégager/développer/aménager) restent des propositions à harmoniser avec le lexique et les commandes existantes.
- Les effets visuels après achat sont non bloquants, sans fermeture forcée du panneau ni déplacement de caméra imposé ; la première descente conserve sa mise en scène spécifique et le mouvement réduit. Aucun second héros, aucune construction autonome et aucun temps de construction artificiel.

## Prochaine tranche de conception / recette

Comparer sur les états réels du jeu : naissance, premier toucher, premier vairon, premier creusement, premières cibles multiples, royaume avancé. Produire des wireframes avec les composants réels du jeu, et adapter la navigation selon le dernier arbitrage #32/#55 (notamment la révélation d'Explorer, pas dès la première brasse par principe). Si des cavités latérales apparaissent avant l'accès actuel à Explorer, faire arbitrer leur accès et le seuil de révélation plutôt que changer ce dernier silencieusement.

Tester en portrait téléphone, tablette et PC : compréhension du solde/débit/action en 5 s, achat courant depuis le contexte pertinent en un geste, comparaison de deux cibles, achat dans un ancien lieu, insuffisance de mana/prérequis, retours, rotation, absence, renaissance, lisibilité sans cadenas et performance du dézoom. Vérifier visuellement avant/après, reprendre les sauvegardes de recette sans les régénérer. Les maquettes ne sont pas un test Unity, une preuve de performance ou un asset de production. Aucun changement de code, d'économie, de canon ou de sauvegarde sans arbitrage distinct.
