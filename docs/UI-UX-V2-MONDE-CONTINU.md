# Monde continu, cavités et progression territoriale — arbitrage auteur du 14 décembre 2026

**Statut :** direction de conception validée par l'auteur à partir de ses deux croquis et de ses réponses aux huit questions. Dévoilement B + C validé ; interaction B (panneau contextuel) et absence de cadenas dans le décor validées lors du complément du 14 décembre ; ouverture C (achat unique ou investissements successifs selon la cavité), signaux naturels combinés, achat conservé dans l'UI de base et liberté d'investissement avec dépendances prédéfinies (choix C) validés. Ce document consigne les décisions et propose une première tranche de réalisation ; il ne signifie pas que les mécaniques sont déjà intégrées.

À lire avec [PRESEANCE](PRESEANCE.md), [CODEX](CODEX.md), [BIBLE-DU-MONDE](BIBLE-DU-MONDE.md), [UI-UX-V2-EXPLORATION](UI-UX-V2-EXPLORATION.md) et le noyau. Les changements de règles, migrations et parties de référence doivent être explicitement consignés avant réalisation. Ne pas changer le canon, les valeurs économiques ou les identifiants au seul titre de la DA.

## 1. Vision validée

Le monde est représenté en coupe 2D continue. Au départ, petite mare à la surface, alevin visible, rives et sol entourant l'eau. La progression fait apparaître des cavités de différentes tailles à gauche, à droite et sous la mare, avec des silhouettes et obstacles naturels lisibles lorsqu'elles sont découvertes mais inaccessibles. Les cadenas des croquis étaient uniquement explicatifs : aucune icône de cadenas dans la scène. Les territoires profonds apparaissent à mesure de la progression ; les régions futures ne sont pas toutes révélées dès le départ. On doit pouvoir revenir vers les territoires accessibles et constater leur développement, sans succession de décors indépendants.

Le terrain combine de la matière réelle (terre, roche, obstacles transformables) et des zones inconnues (cavités préexistantes masquées). La géographie et les fonctions des cavités sont écrites à la conception : aucune génération procédurale, construction libre ou initiative autonome des peuples. Les peuples proposent des aménagements à partir de découvertes ; le joueur décide de leur réalisation et le lieu est fixé.

## 2. Découverte et ouverture (choix D)

Trois déclencheurs coexistent selon la cavité : exploration, progression du héros/du jeu, expédition. Découvrir ne signifie pas automatiquement ouvrir. L'ouverture est une étape de jeu incrémental : coût en mana, expédition ou relique nécessaire selon la fiche. Ne pas transformer toutes les découvertes en récompenses gratuites. Le détail des combinaisons coût + prérequis, de la consommation éventuelle des reliques et des prix est à arbitrer par contenu ; aucune monnaie additionnelle.

Interaction B validée : toucher la cavité ou son obstacle ouvre un panneau contextuel léger montrant le nom si connu, le prix réel ou la condition réelle, la raison du blocage et le résultat attendu. Le panneau contextuel sert à consulter, pas à acheter. **L'achat reste dans l'interface de base du jeu**, avec ses commandes et conditions existantes ; aucune commande de paiement sur le décor ni dans un panneau d'achat parallèle. Le joueur peut donc investir sans devoir chercher ou toucher l'obstacle dans la scène. Coordonner #71/#56 ; la présentation des cibles multiples dans l'UI de base reste à définir. Aucun achat involontaire au toucher de récolte ou lors du déplacement. Pas de cadenas graphique ni de catalogue général obligatoire. Le caractère interactif et l'inaccessibilité doivent être lisibles dans le décor par des signes naturels (exemples à prototyper : racines, roche, sédiments, contrastes ou mouvement discret), sans dépendre uniquement de la couleur. Réutiliser la disponibilité et les aperçus du noyau (#56). Chaque étape est achetée une seule fois ; le débit, l'état et le changement de décor doivent correspondre.

Signaux naturels combinés validés : indice lumineux ou mouvement discret pour une cavité soupçonnée, obstacle lisible pour une cavité découverte, habitants près d'une découverte liée à leur peuple, animation un peu plus marquée lorsqu'un investissement est disponible. La sélection ouvre la fiche informative. Pas de flèche permanente, point d'exclamation ou clignotement envahissant. Les manifestations précises sont à prototyper et ne remplacent pas la disponibilité explicite dans l'UI de base.

### Ouverture unique ou progressive — choix C validé

Les petites cavités peuvent être ouvertes par un achat unique. Les grands passages et cavités majeures peuvent nécessiter plusieurs investissements successifs prédéfinis. Chaque achat transforme visiblement l'obstacle ou le milieu (racines qui se retirent, roche qui se désagrège, eau qui gagne de l'espace : exemples graphiques, non catalogue canonique). Le panneau contextuel indique l'étape actuelle, le coût ou prérequis suivant et l'effet réel ; l'UI de base porte l'action d'achat et le prix correspondant. Le passage ne devient franchissable qu'au palier prévu ; la progression intermédiaire est sauvegardée et réinitialisée à la renaissance sauf conservation explicitement acquise. Aucun délai artificiel de construction ajouté : l'accumulation des ressources rythme l'ouverture, sans supprimer les durées des expéditions existantes. Nombre de paliers, coûts, conditions et éventuels accès intermédiaires à définir par fiche ; ne pas créer un deuxième système de creusement ni modifier les constantes existantes sans arbitrage.

### Ordre des investissements — choix C validé

Le joueur choisit librement parmi les cavités découvertes dont les conditions sont remplies. Aucun ordre global imposé aux investissements indépendants : il peut privilégier la production de mana, le développement territorial ou la poursuite de l'exploration. Les dépendances nécessaires sont écrites à la conception par cavité et par palier (connaissance, découverte, relique, aménagement préalable ou autre condition déjà autorisée). Les dépendances géographiques et narratives restent obligatoires ; la liberté de choix ne permet pas de contourner le chemin canonique ni de construire librement. L'UI de base présente les cibles connues et leurs conditions réelles ; la fiche informative du décor reste facultative. Le graphe des prérequis, les coûts et les effets précis restent à définir par fiche avec #114/#116. Vérifier l'absence de cycles ou d'impasses, les ordres d'achat alternatifs, et la cohérence des dépendances après renaissance avec ou sans conservation. Aucun nouveau système de progression.

## 3. États visuels — modèle proposé pour le prototype

| État | Représentation | Accès |
|---|---|---|
| Inconnue | terrain opaque, pas de silhouette révélatrice | non |
| Soupçonnée | signe discret, fissure ou indice naturel autorisé | non |
| Découverte | silhouette de cavité lisible, passage naturellement obstrué ou en cours d'ouverture ; prochain coût/condition dans le panneau | non |
| Débloquée | connexion réellement ouverte, eau et relief continus | oui |
| Développée | végétation, coraux, racines, faune, habitat ou aménagement selon état réel | oui |

L'étape « soupçonnée » peut être omise si le déclencheur ne le justifie pas. Les états sont une proposition de représentation, pas cinq nouvelles monnaies ou cinq actions obligatoires. Aucun cadenas dans le décor, quel que soit l'état ; ne pas révéler une récompense narrative future. Le décor ne doit jamais annoncer un effet non acquis.

Trois catégories graphiques proposées : terrain permanent non modifiable, terrain inconnu à révéler, terrain transformable à l'achat ou à l'événement. Préférer des contours naturels irréguliers, continuité de la terre, de la roche et de l'eau, profondeur rendue par la lumière et le décor ; pas de grille de cases, de carte de niveaux ni de bordure visible entre scènes.

## 4. Caméra — B + C validé

- Suivi du héros, pan libre horizontal/vertical, zoom/dézoom, action de recentrage explicite.
- Départ cadré sur la petite mare ; étendre les bornes explorables et le dézoom avec le territoire révélé. Les cavités proches connues peuvent apparaître verrouillées ; les grandes régions futures restent cachées.
- Vue d'ensemble de la géographie réellement découverte, avec accès aux territoires ouverts, et retour au cadrage précédent ; distinguer navigation et ouverture/achat.
- La caméra n'est pas le déplacement du héros : séparer inspection et navigation ; ne pas franchir un passage verrouillé. Réutiliser les comportements existants #28/#29/#54 et conserver les alternatives accessibles au pincement.
- Tester souris, tactile, portrait, paysage, recentrage, reprise et limites aux différents états de la vie. Ne pas interrompre la production pendant la consultation.

## 5. Renaissance : réinitialisation par défaut, exceptions explicites

Toute progression territoriale de la vie revient à son état initial, sauf améliorations de conservation acquises qui déclarent explicitement ce qu'elles préservent. Ne pas introduire une permanence implicite parce qu'un territoire a été vu ou construit. Les acquis permanents du noyau existant (dont améliorations de renaissance et connaissances) ne sont pas supprimés par cette règle territoriale ; respecter également les exceptions canoniques du refuge #73 et du relais #76, et les règles réelles de reliques #165.

Matrice à préciser par fiche : connaissance de la cavité, ouverture du passage, développement local, aménagements des peuples, point de reprise, accès dépendants, reliques et autres acquis existants. Un passage conservé doit rester atteignable de manière cohérente après reset ; définir les dépendances avant l'implémentation.

Pistes non validées individuellement : conservation des découvertes, des passages, des aménagements naturels, des installations de peuples, ou d'un territoire complet. Étudier leur articulation avec les mécanismes de Souffle existants plutôt que créer une seconde progression permanente. Noms, prix, rangs et conditions restent ouverts. La renaissance doit rester une décision incrémentale intéressante et ne pas supprimer la reconquête trop tôt.

## 6. Développement visuel sans agrandir la carte

Les cavités existantes évoluent aussi sur place : croissance des coraux et racines, végétation, apparition et développement d'habitations, lumière liée à la profondeur, habitants et faune qui occupent les zones accessibles. Chaque transformation est liée à un état réel ; garder les repères existants. Les fonctions sont prédéfinies (production locale, refuge, exploration, vestige, passage ou territoire majeur : exemples, pas catalogue canonique). Respecter la revue de #162 et les effets validés des améliorations ; aucune modification économique déduite d'un sprite.

## 7. Tranche verticale proposée : La Noue

1. Inventorier géométrie, décor, caméra, creusement, améliorations et états existants. Réutiliser les acquis de #30/#162 ; ne pas casser les parties actuelles.
2. Produire une planche à partir des états réels et une maquette de coupe : mare initiale, cavité latérale verrouillée, ouverte, développée, premier accès inférieur connu, vue d'ensemble. Indiquer clairement les éléments illustratifs non canoniques.
3. Définir la fiche de la première cavité canonique et du premier passage : ID, ancrage, géométrie, fonction, déclencheur de découverte, coût/condition, effet, état de sauvegarde, reset, conservation éventuelle, dépendances. S'appuyer sur #114/#116. Ne pas ajouter de localisation canonique sans arbitrage.
4. Après validation de la planche et de la fiche, intégrer une tranche jouable avec les commandes de caméra, inaccessibilité réelle, panneau contextuel informatif, achat dans l'UI de base et feedback d'ouverture naturel. Séparer rendu et état autoritatif, pas de deuxième registre parallèle.
5. Tester avant/après, lisibilité sans cadenas, signaux naturels, panneau contextuel informatif, achat depuis l'UI de base sans sélection obligatoire dans la scène, achat unique et ouverture par étapes, choix entre plusieurs cibles indépendantes, dépendances respectées et absence d'impasse, sauvegarde/reprise à un palier intermédiaire, mana insuffisant, prérequis, double toucher, réouverture, sauvegarde ancienne/reprise, absence, aller-retour, renaissance avec/sans conservation, performances sur téléphone et PC. Si aucun mécanisme de conservation de cette cavité n'est déjà validé, le scénario correspondant reste au stade de conception.
6. Étendre ensuite aux autres lieux canoniques, pas de refonte globale en une seule livraison.

## 8. Revue de l'interface et des concepts visuels

Voir [les trois concepts de progression et leur argumentaire](da/travail/2026-12-14-interface-monde-continu/README.md) : naissance, première extension, royaume développé. L'auteur apprécie la direction et demande sa consignation ; les placements, coûts, proportions et style de rendu sont des hypothèses de maquette. L'organisation des achats doit encore être étudiée, en préservant #32/#55/#71. Pas de changement d'économie, de canon ou de code.

## 9. Gestion territoriale et état de la revue

Choix C validé le 15 décembre : Mare ouvre le territoire observé par défaut et permet de gérer les autres territoires déjà ouverts sans déplacement obligatoire. Voir [spécification Mare et récapitulatif des arbitrages](UI-UX-V2-MARE-MONDE-CONTINU.md) et [adaptations corporelles et Héros](UI-UX-V2-CORPS-PHASE-B.md). Les achats restent dans l'UI de base. Arbitrage auteur du 16 décembre : Explorer adopte une carte interactive de la coupe continue avec liste compacte et porte les découvertes, ouvertures de passages et visites ; Mare porte les tribus, améliorations et aménagements. Explorer se révèle à la première expansion territoriale réellement possible, éventuellement dans la Noue avant le Gour si une cavité y est validée et disponible. Voir [spécification Explorer](UI-UX-V2-EXPLORATION.md), dont le complément du 16 décembre prime sur le seuil historique du Gour. Ne pas modifier le prédicat de révélation ou la persistance avant leur définition et recette dans #55/#190.

## 10. Revue de la planche de la Noue — arbitrage auteur du 16 décembre 2026

Sur la [planche 4b](da/travail/2026-12-16-planche-noue/LISEZMOI.md) (captures 02, 03 et 06). **GO pour poursuivre la tranche 4b** : la géométrie générale et le principe de fonctionnement conviennent.

- **Lisibilité validée avec retouches.** La distinction fermée / ouverte fonctionne sans cadenas. La cavité ouverte ne doit pas être plus claire ni plus uniforme que l'eau du puits : variation de profondeur, végétation et graviers, transition naturelle avec la paroi ; particules de vase tant qu'elle est fermée.
- **Obstacle naturel par territoire.** La Noue garde la vase (les loches fouisseuses). La logique se généralise, pour renouveler la mécanique au fil de la descente :

| Territoire | Obstacle naturel |
|---|---|
| La Noue | vase et racines |
| Le Gour | galets et éboulis |
| L'Aven | cristaux et formations calcaires |
| La Fosse | glace et roche gelée |
| La Faille | basalte et lave solidifiée |
| La Saumure | cristallisations de sel |

- **Emplacements.** Deux creux d'écart entre deux cavités d'une même paroi suffisent (le refuge a sa propre architecture). Les prochaines cavités **varient les côtés, les formes et les dimensions** : un monde naturel et asymétrique.
- **Les cavités sont des extensions de l'espace de nage** (élément important du monde continu). Le passage vers le puits est conservé : assez large pour que la circulation soit crédible ; les tribus du lieu y entrent et en sortent, le héros peut les rejoindre. L'ouverture peut s'accompagner d'une courte animation de dispersion de la vase (à concevoir avec l'intégration, 4f, et le mouvement réduit).
- **Piste, non arbitrée** : certaines cavités pourraient accueillir les aménagements des spécialisations tribales.

Ce qui n'est pas tranché par cette revue : le prix de N-4, l'absence d'effet de production, le prédicat d'Explorer (fiches 4c, Q1, Q3, Q4) et les palettes de chaque obstacle.

## 11. Coordination

- #29 caméra et vue d'ensemble, #30 extension naturelle et peuplement, #162 La Noue : réutiliser et compléter.
- #73 refuge, #76 relais, #165 améliorations de renaissance : préciser persistance et exceptions.
- #84 expéditions, #114 catalogue d'événements et prérequis, #116 fiches territoriales : intégrer les cavités aux contenus existants.
- #56 conditions d'achat, #71 commandes de base, #53 recette, #110 mesure du rythme : vérifier sans rééquilibrer silencieusement.

**Hors périmètre de cet arbitrage :** chiffres, consommation des reliques, liste exhaustive des cavités, déplacement précis du héros, nouvelles améliorations de conservation individuelles et sprites définitifs. Ne pas régénérer les parties de référence ni modifier les constantes avant décision distincte. Les croquis de l'auteur ont servi de référence à la description ; ils ne sont pas joints à ce commit.
