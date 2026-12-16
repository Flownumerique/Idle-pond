# Les 63 spécialisations et les 21 harmonies

Conception du 16 décembre 2026 · [Direction artistique et stades](LISEZMOI.md) · [Roadmap](../../../ROADMAP.md) · #116, #131, #165, #190.

**Décidé.** Trois branches indépendantes par peuple. Un aménagement fixe ouvre chaque branche. Les trois peuvent progresser ensemble. L’harmonie est une scène collective, sans avantage économique prévu pour la première version. Le rôle d’une branche reste distinct du stade du peuple et des variantes rares comme Onde lunaire.

**À mesurer après J2.** Les fonctions des tableaux sont des pistes de conception. Aucun prix, seuil, cumul ou rendement n’est fixé. Aucun changement des quatre achats de base de la Noue. Pour les noms répétés, identifier une branche par son peuple et sa spécialisation. Les Passeuses des épinoches et celles des Chimères sont distinctes.

## Progression des spécialisations — option D retenue

Chaque branche ouverte possède ses propres niveaux. Les améliorations régulières font progresser son effet. Des paliers majeurs rendent cette progression visible par une transformation du groupe, un changement de son aménagement ou une capacité supplémentaire. Une branche peut avancer pendant que les deux autres attendent leur construction.

Le stade décrit le peuple entier. Le niveau et le prochain palier décrivent une branche. L’harmonie réunit les trois branches du peuple. Franchir un palier individuel ne suffit donc pas à faire passer le peuple au stade Civilisé ni à déclencher son harmonie.

### Exemple à éprouver — Cultivateurs du Chœur des vairons

Les seuils 5, 10, 25, 50 et 100 illustrent une cadence possible. Ils ne fixent ni le plafond ni une grille commune aux 63 branches. Les transformations suivantes sont des propositions pour la maquette.

| Niveau indicatif | Ce que le joueur découvre |
| --- | --- |
| 5 | Les premières feuilles des Jardins flottants se déploient. |
| 10 | Des nervures dorées apparaissent sur la queue des Cultivateurs. |
| 25 | Une couronne de fleurs entoure le jardin. |
| 50 | Les Cultivateurs récoltent le pollen en formation autour des fleurs. |
| 100 | Le jardin fleurit entièrement et le banc fait éclore une vague de lumière. |

Conserver des signes fixes en mouvement réduit. La floraison ne fait intervenir que les Cultivateurs. Le Grand Chœur reste reconnaissable à la réunion des trois groupes.

### Proposition d’interface et points de recette

- Sur la fiche du peuple, résumer chaque branche par son niveau, son rôle et sa prochaine action. Dans le détail, annoncer le prochain changement concret, par exemple « Encore 2 niveaux avant les nervures dorées » au niveau 8.
- Pour un achat groupé, afficher le niveau de départ, le niveau atteint, le coût total et les paliers traversés avant confirmation. En passant de 8 à 28, appliquer une seule fois les transformations 10 et 25 et présenter un seul récapitulatif. Une annulation laisse niveaux, monnaie et décor inchangés.
- Tester la sauvegarde et le rechargement au niveau 28. Les nervures et les fleurs restent visibles sans rejouer les récompenses. Les autres branches restent inchangées.
- À arbitrer après les relevés de J2 : cadence, coûts, plafonds, effets et interaction avec les capacités du stade Civilisé. La matrice 4d déterminera ce qui subsiste à la renaissance.

## Quatre degrés par harmonie — principe validé

Les 21 peuples conservent chacun leur harmonie. Ses quatre degrés récompensent le développement des trois branches. Pour atteindre un degré, chacune doit avoir atteint son seuil. Le niveau le plus faible indique donc la progression commune. L’harmonie ne demande aucun achat séparé.

| Degré | Niveau indicatif de chaque branche | Manifestation |
| --- | --- | --- |
| I · Entente | 10 | Animation collective du peuple |
| II · Communion | 25 | Transformation visible du territoire |
| III · Symbiose | 50 | Interaction contemplative |
| IV · Apogée | 100 | Scène exceptionnelle et distinction dans le Carnet |

Les seuils sont des exemples à mesurer après J2. Aucun multiplicateur économique prévu. La persistance des manifestations et distinctions relève de la matrice 4d. En mouvement réduit, préserver les signes fixes et l’accès à la distinction.

**Exemple de lecture.** Avec les Vairons aux niveaux 32, 24 et 10, Entente est acquise. Afficher « Communion · Nourriciers +1, Éclaireurs +15 ». Un achat sur les Cultivateurs seuls ne change pas cette indication. À 32, 25 et 25, déclencher Communion une fois, y compris si le dernier seuil est franchi en achat groupé.

## Achats et automatismes — option D validée

- **Achats de niveaux.** Proposer ×1, ×10, ×100, Max et Prochain palier pour les spécialisations. Ce dernier vise exactement le prochain palier de la branche sélectionnée. Afficher le coût total et le niveau cible. Si le Mana manque, indiquer le manque sans achat partiel silencieux.
- **Automatisation progressive.** Après acquisition des connaissances correspondantes, le joueur active les branches individuellement et choisit entre trois priorités. Une réserve minimale de Mana protège les dépenses manuelles. Les premières constructions, les projets et la renaissance restent à l’initiative du joueur.
- **Contrôle commun.** Réutiliser la pause générale et le moteur existants (#164). La fiche locale et l’Observatoire tardif de Mare (#57) partagent les mêmes réglages. Suspendre ne doit pas effacer les choix individuels. Voir [interface du monde continu, §2 octies](../../../UI-UX-V2-MARE-MONDE-CONTINU.md).

### Budget des automatismes — direction validée

Une branche désactivée reste manuelle. Pour les branches actives, servir les priorités haute, normale puis faible. À priorité égale, alterner après chaque achat. La réserve limite les dépenses automatiques et reste accessible au joueur. Les exemples chiffrés illustrent les règles sans fixer l’équilibrage.

| Mode de réserve | Ce que le joueur protège |
| --- | --- |
| Fixe | Un montant choisi, par exemple 10 000 Mana. En dessous de ce seuil, les automatismes ne dépensent rien. |
| Pourcentage | Une part des nouveaux gains. À 20 %, un gain de 500 ajoute 100 à la réserve, une seule fois. |
| Dynamique | Le coût d’un objectif choisi, par exemple un passage, une expédition ou une construction. Atteindre la cible ne confirme aucun achat manuel. |

**Épargne progressive par défaut.** Si un achat prioritaire coûte trop cher, lui réserver une partie des gains. Les autres branches restent libres d’utiliser le surplus. Dans l’Observatoire avancé, le joueur peut conserver cette règle, passer en mode strict (les priorités inférieures attendent) ou opportuniste (le prochain achat éligible et abordable passe). Seul un manque de Mana justifie une attente budgétaire. Une branche dont un prérequis manque ne bloque pas la file.

### Six profils de dépenses

Déblocage progressif par les connaissances. Le joueur peut enregistrer plusieurs configurations et les rappeler sans reprendre chaque branche. La personnalisation complète arrive tardivement dans l’Observatoire.

| Profil | Orientation |
| --- | --- |
| Croissance | Recrutement et niveaux des tribus |
| Production | Production de Mana |
| Exploration | Préparation des passages et expéditions |
| Renaissance | Préparation de la prochaine vie, déclenchement manuel |
| Équilibré | Répartition du développement entre les peuples |
| Personnalisé | Réglage libre des branches et de leurs priorités |

Les profils utilisent uniquement les automatismes acquis. Ils ne donnent aucune autorisation de première ouverture, de construction ou de renaissance. La pause générale reste prioritaire.

### Changer de profil sans perdre son épargne

Conserver la réserve et l’objectif au niveau du royaume. Un profil règle les priorités des branches déjà activées. Préserver les exclusions manuelles. Avant application, montrer les priorités modifiées, la somme protégée et le disponible. Changer de profil ne lance aucun achat immédiat. Si une épargne automatique en cours doit être réaffectée, proposer explicitement de la garder ou de la libérer.

**Cas de recette.** En pause, avec 1 200 Mana dont 800 réservés à une expédition, passer d’Exploration à Production. Le solde reste de 1 200, la réserve de 800, le disponible de 400. La pause et les branches désactivées restent inchangées. Après reprise, un achat automatique de 450 attend et un achat de 400 ne peut passer que si la stratégie active le permet. Annuler le changement doit restituer la configuration initiale.

À préciser avant développement : part des gains affectée à l’épargne progressive, articulation avec la réserve sans compter deux fois le même Mana, plafond du mode pourcentage, ordre avec les autres automatismes, cadence, calcul détaillé de l’absence, renaissance et migration. Vérifier la pause sur les deux écrans et le cas d’un solde inférieur à la réserve.

### Connaissances et progression des automatismes — direction retenue

Les connaissances acquises restent disponibles après renaissance. Cette progression décrit l’introduction des fonctions. Préserver les acquis des sauvegardes existantes. L’état des objectifs d’une vie à l’autre reste à arbitrer séparément.

| Territoire | Fonction introduite |
| --- | --- |
| Noue | Premières améliorations automatiques |
| Gour | Activation individuelle et priorités |
| Aven | Réserve de Mana et épargne progressive |
| Fosse | Profils prédéfinis |
| Faille | Personnalisation avancée |
| Saumure | Optimisation globale du royaume |

### Objectifs — un objectif actif puis une file successive (A puis C)

Le joueur commence par choisir une cible. Une connaissance ultérieure permet de préparer une suite ordonnée. Seul l’objectif actif ajuste temporairement les priorités du profil. Les suivants attendent leur tour. À la fin de la file, le profil reprend ses priorités habituelles. La réserve, les exclusions du joueur et la pause générale restent prioritaires. Réutiliser le moteur existant et distinguer cette file de la file de descente.

Exemples de cibles : atteindre le prochain degré d’harmonie, amener les trois branches d’un peuple à un niveau choisi, atteindre une production de Mana donnée, épargner le coût d’une expédition, préparer une renaissance ou retrouver un niveau de développement antérieur. Toute cible en file doit avoir une condition de fin observable. « Maximiser la production » reste une orientation de profil tant qu’aucun seuil n’est fixé.

Les premières découvertes, les nouvelles constructions et les renaissances restent manuelles. Préparer une action ne vaut pas autorisation de la déclencher. Les conditions exactes d’apprentissage et les paramètres de simulation restent à chiffrer.

### Cinq rangs de planification validés

| Rang | Connaissance | Capacité totale, objectif actif compris |
| --- | --- | --- |
| I | Intention | 1 |
| II | Organisation | 2 |
| III | Planification | 3 |
| IV | Anticipation | 5 |
| V | Maîtrise | 10 |

La file reste séquentielle. Au rang IV, un objectif actif laisse quatre places. Afficher l’occupation et expliquer pourquoi un ajout est indisponible lorsque la file est pleine.

### Progression hors ligne — option C validée en conception

Pendant l’absence, appliquer la production, les achats automatiques déjà autorisés par les connaissances et les réglages, puis l’enchaînement des objectifs atteints. Terminer les expéditions déjà lancées dont l’échéance est passée. Aucun nouveau départ, première découverte volontaire, chantier, dépense exceptionnelle ou renaissance déclenché par la file. Un objectif d’épargne atteint prépare le départ manuel.

Respecter la pause générale, les exclusions et la réserve. La pause des automatismes laisse la production et les voyages en cours suivre leurs règles normales. Une intervention obligatoire arrête l’enchaînement. Distinguer cette décision du traitement du budget restant pendant le blocage, proposé ci-dessous. Le plafond de gains, la cadence de calcul, les arrivées simultanées et les effets de saturation restent à vérifier avec le moteur existant.

### Bilan de retour et redécouverte de la mare — direction validée (#24, #103)

Enrichir le bilan existant avec quatre rubriques conditionnelles.

| Rubrique | Informations disponibles |
| --- | --- |
| Richesses | Mana crédité, dépensé et disponible |
| Civilisation | Niveaux gagnés, spécialisations et harmonies |
| Exploration | Retours, reliques et découvertes effectivement résolues |
| Royaume | Objectifs terminés et décisions en attente |

Après fermeture, le héros accueille le joueur. Les aménagements modifiés émettent quelques particules, les tribus montrent leur nouvelle apparence et une trace lumineuse indique les lieux concernés. Ces indices temporaires ouvrent au toucher le détail du changement, sans achat ni déplacement forcé. Éviter les signaux sur des lieux inchangés. En mouvement réduit, préférer des repères fixes.

S’appuyer sur les changements enregistrés par le jeu, notamment MouvementsDeLAbsence, et respecter les informations réservées à la connaissance Entretien. Ne rien recalculer ni créditer à l’affichage.

- Résumer le Mana crédité, les achats automatiques et la variation du stock. La réserve est une part du solde disponible dans le royaume, jamais un deuxième gain. Distinguer un stock saturé d’une production nulle.
- Regrouper les niveaux gagnés, les objectifs terminés et les voyages revenus. Montrer une action prioritaire en cas de blocage. Masquer les sections vides.
- Au retour dans la mare, signaler discrètement les lieux modifiés. Permettre de revoir une transformation majeure depuis le bilan ou le Carnet, sans récompense supplémentaire ni lecture imposée. En mouvement réduit, afficher l’état final.

**Recette proposée.** Comparer une absence avec automatismes actifs puis en pause. Tester une file pleine, deux objectifs atteints suivis d’une construction manuelle, un voyage terminé, la saturation et une reprise répétée de la même sauvegarde. Attendre une seule résolution par événement. Vérifier également l’absence courte sans changement, le mouvement réduit et les deux états de la connaissance Entretien.

### Carnet › Chroniques — option D validée

Conserver les moments majeurs à travers les vies et les 100 événements détaillés les plus récents. À la 101e entrée récente, retirer la plus ancienne du fil récent sans perdre son éventuel souvenir permanent. Présenter une seule fois une première découverte encore récente. Regrouper les entrées par vie, territoire ou peuple. Prévoir la première fondation du refuge, le premier stade Civilisé d’un peuple, sa première harmonie, une cavité découverte, une renaissance et une rencontre rare réellement observée.

Le Carnet distingue ce qui est connu, possédé dans cette vie ou conservé. Une trace d’une vie antérieure ne rouvre aucun passage et ne restaure aucun bonus. Ne dévoiler ni lieu inconnu, ni variante non observée, ni chapitre à venir. Une observation rare enregistrée ici ne tranche pas la sauvegarde de toutes les observations ordinaires (#86, #88).

**Présentation proposée.** Ouvrir sur la vie actuelle, entrées récentes en tête. Dans chaque entrée, afficher un court souvenir au « tu », sa vie et son lieu. Proposer « Voir dans la mare » si le lieu est accessible, « Revoir » si une scène existe et un lien vers le chapitre déjà lu si pertinent. Conserver le récit complet dans la Bibliothèque. Regrouper les achats répétitifs d’une absence en une seule entrée par peuple. Ne pas inventer de date pour les anciennes sauvegardes.

**Recette.** Vérifier les limites à 99, 100 et 101 entrées, la survie d’une première découverte à la rotation et à la renaissance, la reprise sans doublon et l’absence de second gain lors d’une relecture. Tester un souvenir d’un lieu redevenu inaccessible.

### Mémoire du royaume — option C validée

Les Chroniques gardent le souvenir des vies. Dans la mare, des vestiges, des réactions instinctives des peuples et des monuments commémoratifs rendent cette histoire visible. Ces signes n’accordent aucun avantage économique. Seules les règles de conservation acquises au Souffle déterminent les gains conservés. Une trace ne rouvre aucune galerie, ne rend aucun ralliement gratuit et ne transforme pas un ancien bâtiment en aménagement actif.

**Vestiges.** Quelques fleurs pour un jardin disparu, des fondations moussues pour une ancienne civilisation, un fragment décoratif après une expédition exceptionnelle, une gravure après une harmonie ou des ruines pour un ancien royaume. Le fragment ne doit pas ressembler à une relique à ramasser. Distinguer une trace du refuge réellement habité et des aménagements conservés. Respecter les lieux accessibles et les révélations du [Codex](../../../CODEX.md), notamment le refuge à partir de l’acte IV.

**Retrouvailles.** À la première rencontre, le peuple observe le héros avec prudence. Aux suivantes, une familiarité apparaît dans les mouvements, puis un accueil collectif. Une ancienne civilisation peut donner lieu à une cérémonie et une Apogée passée à une manifestation exceptionnelle. Le peuple reste à convaincre selon les règles de la vie en cours. Aucun dialogue ne suppose que les mêmes individus ont vécu les vies précédentes.

**Monuments.** Emplacements prédéfinis, souvenir permanent. Les noms ci-dessous sont des appellations de travail. Ne montrer un monument que dans un lieu accessible et au stade narratif approprié.

| Monument envisagé | Accomplissement | Précaution narrative |
| --- | --- | --- |
| Pierre des origines | Première renaissance | Proposer un simple galet sans nom révélateur avant l’acte VII. Il ne révèle pas la source de l’eau. |
| Arche des peuples | Tous les peuples d’un territoire rencontrés | Silhouette distincte de l’arche du refuge. |
| Jardin des souvenirs | Plusieurs civilisations développées | Rester distinct des Jardins flottants et des jardins de Sève. |
| Sanctuaire des harmonies | Harmonies suprêmes accomplies | Nombre d’Apogées à préciser. |
| Trône des profondeurs | Accomplissement narratif final | Arbitrage de récit requis. La fin actuelle du Codex accorde un aller-retour, sans couronnement. Proposition alternative à examiner : le Seuil du retour. |

**Pilote proposé dans la Noue.** Après la renaissance, une fleur pâle subsiste au bord de l’ancien jardin des Cultivateurs, si sa construction passée est attestée et si le jardin a disparu. Le toucher ouvre le souvenir correspondant. À la prochaine rencontre, les Vairons esquissent un cercle avant de se disperser. Une fois le jardin rebâti, intégrer la fleur à sa végétation. Limiter la scène à une trace par emplacement, sans empilement au fil des vies.

**Recette.** Comparer une première vie, une vie après disparition du jardin et une vie avec conservation effective. Vérifier le ralliement, les coûts et le débit à état économique égal. Recharger la sauvegarde sans dupliquer la trace. En mouvement réduit, préférer une posture collective fixe. Ne déduire aucun accomplissement absent de la sauvegarde.

### Événements de la mare — option D validée

La majorité des événements reste contemplative. Trois formes peuvent coexister, chacune avec des règles explicites.

| Forme | Expérience du joueur | Limite |
| --- | --- | --- |
| Ambiance | Observer la pluie, une floraison, une migration, un courant soudain, une nuit lumineuse ou le retrait du banc au passage d’un prédateur | Aucune action obligatoire, aucun malus |
| Bonus temporaire | Profiter d’un effet annoncé et limité dans le temps | Effets, cumul et durée à équilibrer après J2. Aucun bonus implicite par simple observation |
| Rencontre interactive | Examiner un indice, compléter une fiche ou obtenir une récompense annoncée | Rencontre récurrente, aucun clic rapide imposé, aucune dépense cachée |

Aucune perte de ressources en cas d’absence, aucune connexion quotidienne exigée. Préserver les saisons d’ambiance existantes. Ne pas imposer de date réelle aux nouvelles découvertes. Les événements importants réellement vécus sont consultables dans les Chroniques. Aucune interruption de la gestion, aucun dévoilement anticipé et aucun second gain à la relecture.

**Manifestations proposées.** Floraison de la Sève dans la Noue, inversion des courants dans le Gour, orage électrique dans l’Aven, cristallisation silencieuse dans la Fosse, éruption des cheminées dans la Faille et silhouettes du passé dans la Saumure. Ces manifestations restent distinctes des harmonies et des pouvoirs économiques.

**Rencontres à étudier avec #88.** Tortue ancestrale, raie translucide, banc fantôme, Hachette-miroir lunaire et silhouette anonyme. Vérifier la faune existante et le récit avant introduction. La silhouette ne donne ni nom ni accès au territoire suivant.

### Pilote proposé — le pollen de la Sève

Reprendre l’[étude des interactions](../../../etudes/2026-12-13-mare-vivante-interactions.md) et les tickets #86, #88, #90 et #122. Les gerris-scribes disposent déjà d’un pilote d’observation (#191). Préserver leur fonctionnement.

1. Vérifier que le Jardin de la Sève existe et que sa magie est connue. Le distinguer de l’Herbier temporaire et des Jardins flottants des Cultivateurs.
2. Sur le repère du jardin, proposer « Observer » dans une fiche compacte. Au déclenchement, quelques grains de pollen soulignent les nervures puis se dispersent. Avec le mouvement réduit, afficher un reflet fixe. Aucun changement de Mana, de rang ou de renaissance.
3. Proposer une première note dans le Carnet après observation volontaire. Permettre de revoir la scène sans entrée supplémentaire. Tester ce choix avant de généraliser la mémorisation aux runes.
4. Essayer sur téléphone et PC un glissement débutant sur le repère, un toucher bref, la commande Observer et un retour depuis le Carnet. Un glissement doit déplacer la vue sans récolte ni observation. La résolution du conflit entre appui et déplacement reste à vérifier dans le jeu.

### Rythmes de la mare — option D validée

Le jour et la lune suivent une horloge du jeu indépendante de l’heure locale. Les cycles modifient la lumière, les comportements et les événements observables. Aucune pénalité économique, connexion à heure fixe ou découverte indispensable réservée à une saison. La lumière de surface s’atténue avec la profondeur. Garder lisibles le héros, les repères et les chiffres, même de nuit.

**Cadence de départ à tester.** Une journée dure 40 minutes. Les durées sont indicatives.

| Moment | Durée | Signe dans la mare |
| --- | --- | --- |
| Aube | 5 min | Brume légère et reprise des mouvements |
| Jour | 20 min | Rayons visibles et activité des bancs |
| Crépuscule | 5 min | Reflets orangés et migrations |
| Nuit | 10 min | Bioluminescence et faune nocturne |

À deux journées par phase, chaque phase dure 80 minutes et la lunaison complète 5 h 20. La pleine lune couvre deux nuits. Ces durées décrivent l’horloge du jeu. Le traitement des absences reste à arbitrer.

| Phase | Manifestation possible |
| --- | --- |
| Nouvelle lune | Silhouettes mystérieuses |
| Premier quartier | Créatures lumineuses plus actives |
| Pleine lune | Reflets exceptionnels et rencontres lunaires, dont Onde lunaire si les Hachettes sont accessibles |
| Dernier quartier | Souvenirs déjà découverts du royaume |

**Saisons et météo.** Conserver les saisons existantes du calendrier de l’appareil et leurs conditions de faune. Enrichir le printemps par les fleurs et le pollen, l’été par les insectes et la végétation, l’automne par les feuilles et migrations, l’hiver par la glace et une nage visuellement plus lente. Ne modifier aucun débit. Prévoir des épisodes de pluie légère ou forte, d’orage, de brume, de vent, de neige et d’éclaircie. Préserver une lecture stable en mouvement réduit.

### Pouvoirs du héros — direction validée

Une connaissance tardive donne au héros une influence temporaire sur les phénomènes des magies découvertes. L’activation est manuelle au départ. Une automatisation pourra être débloquée très tard. La réserve de charges est commune aux six pouvoirs et se reconstitue naturellement, y compris pendant l’absence. Des runes autour du portrait indiquent les charges sans ajouter de barre permanente. Elles restent un indicateur d’interface, distinct des marques corporelles et des éveils. La Saumure n’ajoute aucune marque au héros. Les charges ne puisent ni dans le Mana ni dans le Souffle.

| Magie | Pouvoir | Effet de référence à équilibrer |
| --- | --- | --- |
| Sève | Éveil de la Sève | Floraison et stimulation temporaire de la production |
| Courant | Appel du Courant | Accélération temporaire des expéditions |
| Éclat | Décharge céleste | Pic de production de Mana |
| Gel | Souffle du Gel | Suspension du décompte des bonus actifs admissibles |
| Braise | Renaissance des Braises | Accélération du développement des tribus, sans déclencher de renaissance |
| Sel | Mémoire du Sel | Réactivation temporaire d’un effet déjà conservé, sans nouvelle conservation |

Chaque activation transforme visiblement l’environnement. Prévoir un état fixe en mouvement réduit. Conserver les conditions de révélation du récit.

| Rang de maîtrise | Possibilité |
| --- | --- |
| I · Sensibilité | Percevoir une manifestation naturelle |
| II · Affinité | Amplifier une manifestation présente |
| III · Invocation | La déclencher volontairement |
| IV · Domination | Étendre son influence à plusieurs territoires |
| V · Harmonie | Combiner des magies selon des associations prédéfinies |

Ce rang de maîtrise est distinct de l’harmonie des trois branches d’un peuple. Associations proposées pour le premier catalogue : Sève et Courant pour la dispersion du pollen, Courant et Éclat pour l’orage sous-marin, Gel et Éclat pour les cristaux conducteurs, Braise et Gel pour les sources thermales, Sel et Sève pour la floraison des souvenirs.

### Apparence du héros — affinité dominante (option D validée)

Le héros reste un poisson doré reconnaissable à ses quatre tailles. Les marques corporelles acquises se cumulent discrètement. Le joueur choisit parmi les magies maîtrisées celle qui domine visuellement. Distinguer la croissance, les éveils, les marques, les adaptations du corps (#63) et la manifestation temporaire d’un pouvoir. Respecter les libellés du [Codex](../../../CODEX.md) et ne préfigurer aucune magie inconnue.

| Affinité | Marque acquise mise en valeur | Pendant l’activation |
| --- | --- | --- |
| Sève | Branchies de la Sève, forme végétale | Floraison lumineuse |
| Courant | Membranes du Courant, voiles fluides | Sillage tourbillonnant |
| Éclat | Lueur de l’Éclat, points lumineux sur les écailles | Arcs électriques |
| Gel | Écailles du Gel, extrémités cristallines | Aura de givre |
| Braise | Cuirasse de la Braise, écailles épaissies | Veines incandescentes |
| Sel | Aucune marque corporelle. Sa marque reste la pierre. | Reflets nacrés autour du héros |

La forme d’équilibre réunit les affinités très tard dans le récit. Préserver la silhouette, l’or et les yeux du héros. Le Sel ne devient jamais une sixième marque corporelle. Le chemin vers cette forme passe par trois hybrides complémentaires.

Trois axes envisagés dans les connaissances : puissance de l’effet, durée d’activation et rayonnement territorial. Leurs coûts, leur articulation avec les cinq rangs de maîtrise et les limites de cumul restent à tester.

**Héros › Apparence.** Quatre modes retenus en conception. Naturelle affiche la silhouette dorée d’origine à la taille actuelle. Évolutive reflète les transformations acquises. Affinité dominante met en valeur une magie maîtrisée tout en gardant les autres marques discrètes. Équilibre réunit les magies en fin de parcours. Changer de mode conserve la progression du héros. Prévisualiser une affinité connue puis confirmer le choix visuel gratuitement, sans déclencher le pouvoir, modifier le rendement ou consommer une charge. Pour le Sel, conserver le corps acquis et réserver la nacre à l’eau autour du poisson. Tester dans la mare et le portrait aux quatre tailles, en mouvement réduit et au retour d’une activation. Vérifier qu’aucune silhouette inconnue ne figure dans le sélecteur.

### Formes mythiques — étude visuelle à valider

Récompenses cosmétiques tardives envisagées. L’étude compare les silhouettes à taille identique. Les noms, les conditions d’obtention et la transposition en sprites restent à valider. Aucun couronnement anticipé. Les formes ne changent ni les coûts, ni la puissance des capacités.

| Forme | Repère de silhouette |
| --- | --- |
| Sève | Queue de feuilles nervurées et fleurs de nénuphar |
| Courant | Deux voiles recourbés en vagues. Les branchies végétales ne sont visibles que si la marque de Sève a été acquise. |
| Éclat | Nageoires découpées en pointes et motif électrique sur le flanc |
| Gel | Ramifications de givre et dorsale de cristal |
| Braise | Cuirasse cuivrée et queue en panache incandescent |
| Sel | Spirales nacrées dans l’eau autour du corps doré, sans nouvelle marque |
| Équilibre | Trois grands voiles dorés et turquoise, nervures de givre et accents violets |

Comparer la lisibilité en petit format, particules désactivées. Pour le Sel, conserver une trace externe fixe en mouvement réduit. Vérifier le cadrage des nageoires dans la mare et le portrait.

### Chemins de l’Équilibre — option D validée

Les six affinités se combinent deux à deux en quinze formes mythiques hybrides. Chaque paire est unique, quel que soit l’ordre. Le joueur collectionne les formes au fil des renaissances et peut revenir librement à une apparence acquise. Distinguer la collection cosmétique de la combinaison temporaire des pouvoirs actifs. Elle ne crée pas quinze pouvoirs supplémentaires.

**Condition d’Équilibre.** Parmi les hybrides acquis, il doit exister trois paires qui couvrent chacune des six magies exactement une fois. Les hybrides supplémentaires permettent de perfectionner l’apparence et d’ouvrir d’autres chemins. Ils ne sont pas requis pour le premier accès. Le choix du trio peut nuancer l’apparence finale. Les conditions d’obtention de chaque hybride et le détail des variations restent à préciser.

**Deuxième chemin validé.** Luciole associe les feuilles et leurs nervures lumineuses. Marée ancestrale réunit les voiles du Courant et les cristaux de Sel dans le sillage. Obsidienne porte une dorsale de verre volcanique bordée de glace et parcourue de fissures incandescentes. Leur Équilibre conserve le visage et le corps dorés.

**Troisième chemin validé — Équilibre céleste.** Jardin de cristal donne à la dorsale ses feuilles givrées. Vapeur prolonge les nageoires cuivrées en volutes claires. Constellation oubliée déploie des voiles indigo étoilés et un sillage de cristaux de sel. Pour le sprite en jeu, alléger la dorsale afin de préserver la silhouette dorée. Tester les étoiles fixes en mouvement réduit.

**Quatrième chemin validé — Équilibre élémentaire.** Phénix végétal déploie des feuilles aux pointes incandescentes et aux nervures dorées. Tempête mêle les vagues et la foudre. Glacier éternel forme une dorsale de glace et laisse les cristaux de sel en suspension dans l’eau. La silhouette d’Équilibre réunit ces trois signes autour du corps doré.

**Cinquième chemin validé — Équilibre primordial.** Racines éternelles tresse les pousses et les racines dorées entre les cristaux de sel en suspension. Cascade de glace dessine une queue en voiles étagés, à alléger au repos pour préserver la nage. Éruption solaire donne à la dorsale ses rayons cuivrés traversés d’éclairs. Les cinq planches de référence couvrent désormais les quinze hybrides.

**Trois états visuels validés pour chaque hybride.** Ils décrivent l’intensité de la manifestation et restent distincts des éveils acquis par renaissance (#134).

| État | Déclenchement | Exemple de Tempête |
| --- | --- | --- |
| Repos | Aspect habituel de la forme choisie | Nageoires bleu profond, bordure d’écume discrète |
| Éveil | Manifestation lumineuse occasionnelle | Un éclair parcourt brièvement la nageoire |
| Déchaînement | Activation effective d’un pouvoir | La grande vague se déploie, traversée par la foudre |

De retour au repos, conserver l’apparence choisie. En mouvement réduit, distinguer les états par des motifs fixes sans flash. Vérifier la lisibilité à taille réelle, la différence entre un Éveil spontané et une activation, et l’absence de dépense lors d’une manifestation décorative.

**Personnalisation avancée validée en principe.** Après la maîtrise de plusieurs chemins, le joueur compose son apparence d’Équilibre à partir des hybrides débloqués, y compris ceux de trios différents. Cinq éléments sont personnalisables. Exemple : dorsale d’Obsidienne, queue de Marée ancestrale, branchies de Floraison, motifs d’Orage de verre et aura de Perle de feu. Le Sel reste visible dans l’eau autour du héros. La composition est cosmétique et ne modifie ni les pouvoirs ni la condition des six magies. Le nombre exact de chemins requis reste à décider.

**Apparences favorites validées.** Dans Héros › Apparence, permettre d’enregistrer plusieurs compositions et de les retrouver sans devoir recomposer les cinq éléments. Rappeler une favorite conserve la croissance actuelle et ne consomme aucune charge. Le nombre d’emplacements reste à déterminer.

**Recette proposée.** Enregistrer deux compositions distinctes, changer de taille puis recharger la partie. Rappeler chaque favorite à la taille actuelle et vérifier que les deux restent disponibles. Prévisualiser les cinq éléments, annuler sans modifier le héros puis appliquer et recharger. Vérifier la lisibilité aux quatre tailles, en portrait et dans la mare. Tester le retour à l’apparence du trio et le mouvement réduit.

**Organisation des études graphiques.** Il existe quinze chemins complets distincts. Les cinq planches proposées ci-dessous permettent de présenter les quinze hybrides une fois chacun. Le joueur peut combiner librement des hybrides de planches différentes. Les noms restent des noms de travail.

| Planche | Magies | Hybride |
| --- | --- | --- |
| 1 | Sève + Courant | Floraison |
| 1 | Éclat + Gel | Orage de verre |
| 1 | Braise + Sel | Perle de feu |
| 2 | Sève + Éclat | Luciole |
| 2 | Courant + Sel | Marée ancestrale |
| 2 | Gel + Braise | Obsidienne |
| 3 | Sève + Gel | Jardin de cristal |
| 3 | Courant + Braise | Vapeur |
| 3 | Éclat + Sel | Constellation oubliée |
| 4 | Sève + Braise | Phénix végétal |
| 4 | Courant + Éclat | Tempête |
| 4 | Gel + Sel | Glacier éternel |
| 5 | Sève + Sel | Racines éternelles |
| 5 | Courant + Gel | Cascade de glace |
| 5 | Éclat + Braise | Éruption solaire |

**Recette.** Floraison, Orage de verre et Perle de feu ouvrent l’Équilibre. Luciole, Cascade de glace et Perle de feu aussi, même si les planches diffèrent. Floraison, Luciole et Perle de feu répètent la Sève et omettent le Gel. Ajouter Cascade de glace doit rendre l’ensemble éligible sans retirer Floraison. Vérifier les 15 trios valides parmi les 455 combinaisons de trois formes distinctes. Ne jamais dévoiler les magies inconnues.

### Après l’Équilibre — les trois destinées et L’Origine

**Option D validée en conception le 16 décembre 2026.** La cinquième planche et les trois destinées sont retenues. Cette progression prolonge la fin actuelle du [Codex](../../../CODEX.md), qui reste inchangée. Le héros demi-dieu garde son corps et peut revenir. L’Équilibre reste une forme accessible sans imposer de conclusion au joueur.

Le joueur accomplit les trois destinées dans l’ordre de son choix, au fil de grands cycles sur la même sauvegarde. Chaque voie propose une conclusion et permet de poursuivre la partie. Les accomplissements majeurs restent acquis d’un cycle à l’autre.

**Mise en scène proposée.** Réunir les 21 peuples autour du héros avant le choix. La reconnaissance collective ouvre trois devenirs de même importance. Seule la troisième voie mène à la divinité pleine. Ni couronnement ni disparition automatiques. Utiliser un motif commun pour comparer les scènes : à la Noue, les Vairons laissent une place vide au centre de leur cercle.

| Destinée | Réponse du héros | Signe dans la mare et continuité de jeu |
| --- | --- | --- |
| Roi des profondeurs | Il revient vivre auprès des peuples. | Il rejoint le cercle. Le joueur continue à incarner le poisson et peut revoir les cérémonies des peuples. |
| Gardien de la source | Il entretient le passage et choisit de revenir. | Un filet d’eau pure traverse le cercle avant son retour physique. Le joueur accompagne ses voyages entre la source et les territoires. |
| Divinité des eaux | Il rejoint sa marraine et renonce au retour physique. | Le cercle reste vide. Une onde répond. Le joueur agit par l’eau, les reflets et les courants. La silhouette lumineuse est un écho. |

**L’Origine.** Une fois les trois destinées distinctes accomplies, le héros peut créer une nouvelle source et faire naître une nouvelle mare. Cette étape ouvre une progression à l’échelle de plusieurs mares interconnectées, avec des royaumes indépendants, des écosystèmes différents et des échanges entre royaumes.

**Points de conception encore ouverts.** Définir les conditions d’accomplissement, la transition entre grands cycles après la perte du corps, le devenir des apparences et pouvoirs, les règles de conservation détaillées et l’économie des échanges. La validation de cette direction narrative ne modifie pas les règles actuelles de renaissance.

### Pilote des charges — proposition à arbitrer

Tester trois charges communes, une charge récupérée toutes les dix minutes, une pour un pouvoir simple et deux pour une combinaison. Conserver la progression partielle jusqu’au plafond, sans crédit supplémentaire au-delà. Au retour, appliquer une seule fois le temps écoulé. Ne jamais activer automatiquement un pouvoir pendant l’absence dans ce pilote.

Depuis le portrait, sélectionner une magie connue, lire l’effet, la cible, la durée et le coût, puis confirmer. Pour une combinaison, prévisualiser le résultat et dépenser les deux charges en une seule opération. Annuler ou perdre la cible avant confirmation ne consomme rien. En l’absence d’expédition, expliquer pourquoi l’Appel du Courant attend. Le Gel ne suspend ni sa propre fin ni la recharge. Aucun cumul récursif via le Sel.

Exemple de recette : partir de trois charges, lancer une combinaison puis quitter avec une charge et aucune progression partielle. Après quinze minutes, retrouver deux charges et cinq minutes avant la suivante. Recharger immédiatement ne crédite rien de plus. Tester aussi le plafond et l’annulation.

Restent à décider après essais : capacité et cadence définitives, durée, chevauchement, périmètre des effets admissibles, prérequis, sort des charges à la renaissance et conditions d’automatisation.

### Proposition de recette — reprendre après une absence

Comparer une reprise à la phase quittée et une horloge qui avance hors ligne. Dans les deux cas, ne jamais inscrire comme observée une rencontre survenue hors écran. Vérifier deux nuits de pleine lune, une sauvegarde à la transition et une reprise répétée sans doublon. Contrôler que la pluie et les reflets ne masquent ni la lecture du Mana ni les indices des cavités.

### Six mystères environnementaux — direction validée (#86, #88, #90, #122)

| Territoire | Mystère | Manifestation |
| --- | --- | --- |
| Noue | Le jardin qui respire | Les plantes pulsent au rythme du héros. |
| Gour | Le courant impossible | Une partie de l’eau remonte en silence. |
| Aven | La constellation oubliée | Les Néonelles dessinent un symbole ancien. |
| Fosse | Le chant emprisonné | Une mélodie semble venir d’un cristal. |
| Faille | Le cœur endormi | La roche volcanique bat comme un cœur. |
| Saumure | Les reflets du passé | Des silhouettes reproduisent les mouvements d’une vie antérieure. |

**Quatre étapes.** Observation d’un phénomène discret, curiosité avec première note après observation volontaire, compréhension grâce à une connaissance acquise, puis révélation par une manifestation complète et un fragment de récit. La compréhension peut intervenir plusieurs vies après le premier indice. Ne révéler aucun nom de lieu, peuple ou élément narratif avant son accès normal.

**Conservation D.** Les indices consignés et les connaissances acquises restent dans le Carnet après renaissance. La manifestation dans la mare exige la présence effective du lieu, de son support et des prérequis dans la vie actuelle. Relire un souvenir ne recrée pas ce support. Réutiliser les identifiants d’observation existants lorsque cela convient. Aucune sauvegarde de chaque réaction décorative.

### Gestes retenus et vérifications à mener

| Geste en vue locale | Résultat attendu |
| --- | --- |
| Toucher bref sur l’eau libre | Une seule récolte de Mana |
| Toucher une créature observable | Réaction de la créature sans récolte |
| Toucher un élément remarquable | Fiche contextuelle avec Observer si disponible |
| Glisser | Déplacement de la caméra |
| Pincer | Zoom, avec molette sur ordinateur |
| Appui long | Contemplation temporaire, accessible aussi par les commandes existantes |

Une séquence de toucher ne produit qu’une commande. Respecter les contrôles d’interface, la sélection des tribus et la navigation de la vue d’ensemble. Aucun achat direct dans le décor.

**Proposition technique à tester.** Répondre immédiatement à l’appui par une onde visuelle. Créditer le Mana au relâchement uniquement si le toucher bref est confirmé. Annuler la récolte potentielle en cas de glissement, second doigt, contemplation, perte de focus ou interruption. Comparer cadence et ressenti des rafales à l’existant avant tout changement du code. L’étude du 13 décembre signale un conflit entre récolte à l’appui et déplacement au relâchement. Cette décision de conception ne démontre pas sa résolution.

**Recette du jardin.** Observer puis renaître. Si le support manque dans la vie suivante, la note reste lisible et aucun effet ne se joue dans la mare. Si le jardin est présent et les conditions remplies, retrouver la manifestation sans doublon. Vérifier également l’accès sans appui long et une version fixe en mouvement réduit.

### Proposition à arbitrer — objectifs en attente

- **Mana insuffisant** — continuer l’épargne selon le réglage choisi. Garder la cible active.
- **Intervention du joueur requise** — mettre la file en attente et afficher la cause et un accès direct à la fiche concernée. Laisser le profil ordinaire fonctionner dans les limites du budget protégé. Proposer « Passer à la suite » sans déplacer la cible de sa propre initiative.
- **Cible déjà atteinte** — valider sans dépense puis examiner la suivante. Ne jamais rejouer un achat après rechargement.
- **Pause générale** — suspendre la file et les achats automatiques. À la reprise, vérifier les conditions avant toute dépense.

**Essai sur les Vairons.** Viser Communion puis épargner pour une expédition. Si le Relais des roseaux manque, indiquer ce prérequis sans construire ni passer à l’épargne. Une fois le relais réalisé par le joueur, reprendre les niveaux autorisés. Quand les trois branches atteignent le seuil, passer à l’épargne. Une fois le coût couvert, conserver la somme pour le départ manuel et restituer les priorités du profil.

## Parcours de gestion proposé pour la recette

Suivre la [fiche 4c](../../../etudes/2026-12-16-monde-continu-4c-fiches-noue.md). Dans **Mare › Tribus**, ouvrir un peuple. Afficher ses trois branches sur sa fiche, sans liste globale des 63 ni onglet principal supplémentaire.

1. **Sauvage** — Conserver la fiche courte. Aucun espace vide réservé aux branches.
2. **Éveillé** — Montrer les trois silhouettes et leurs rôles. Expliquer le prochain prérequis. Vérifier que le premier aménagement nécessaire au stade III peut être réalisé avant ce stade.
3. **Organisé** — Chaque ligne indique le rôle et la prochaine action. « Voir l’aménagement » ouvre la bonne fiche dans **Mare › Aménagements**. Afficher coût, effet avant/après et confirmation avant paiement. Revenir au même peuple. Un toucher dans le décor reste informatif.
4. **Civilisé** — Montrer les améliorations avancées des branches ouvertes. Une branche non construite reste accessible par son aménagement. Indiquer séparément la progression vers l’harmonie.

**Essai sur les Vairons.** Cultivateurs actifs, Nourriciers constructibles, Éclaireurs en attente des expéditions. Afficher « Débloque les expéditions pour construire le Relais des roseaux ». Ouvrir la Nurserie, annuler puis revenir sans dépense. Construire ensuite la Nurserie et vérifier que les Cultivateurs restent actifs. Après le déblocage des expéditions, ouvrir la troisième branche et vérifier la coexistence des trois. Tester sur iPhone, iPad et PC Windows, y compris le retour à la mare et le mouvement réduit.

## Mécaniques territoriales

- **Gour** — Les synergies ne doivent pas prélever le Mana d’une autre tribu. Le fil des Lamproies reste un signe visuel.
- **Aven** — Accumuler, distribuer, décharger. Définir la source de l’énergie et vérifier que le même Mana ne peut être compté deux fois. Chaque branche doit rester utile si elle est ouverte en premier.
- **Fosse** — Cristallisation proposée avec un emplacement initial pour suspendre un bonus, réserver du Mana ou différer une récompense. Définir la restitution et la renaissance avant toute intégration.
- **Faille** — Renforcement, fusion de doublons et émaillage des reliques. Présenter un résultat déterministe et les objets consommés avant confirmation. Vérifier le traitement des reliques uniques et des conditions de passage.
- **Saumure** — Les sceaux orientent la prochaine renaissance selon les conservations achetées au Souffle. Le Sel ne confère aucune conservation gratuite. La pierre reste la marque du lieu. Ne pas la révéler avant l’acte VII.

### Cinq sceaux de conservation

| Sceau | Orientation |
| --- | --- |
| Croissance | Relance des tribus |
| Mémoire | Récupération des connaissances |
| Profondeurs | Redescente |
| Abondance | Production initiale |
| Royaume | Reconstruction territoriale |

Principe retenu. Le nombre d’emplacements, les combinaisons et le sort des découvertes, constructions et rangs restent à trancher dans la matrice 4d. L’aperçu des Visionnaires doit refléter les règles réellement acquises.

## La Noue

### Chœur des vairons

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Cultivateurs | Jardins flottants | Production locale de Mana |
| Nourriciers | Nurserie des racines | Recrutement des Vairons |
| Éclaireurs | Relais des roseaux | Durée des expéditions associées |

**Le Grand Chœur** — Bancs réunis en figure lumineuse.

### Loches devineresses

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Oracles | Cercle des pierres | Apprentissage des connaissances |
| Fouisseuses | Galeries de vase | Coût des cavités de la Noue |
| Chercheuses de vestiges | Sanctuaire englouti | Découverte de reliques en expédition |

**La Mémoire des profondeurs** — Réveil des runes dans la vase.

## Le Gour

### Garde des épinoches

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Tresseuses | Atelier des roseaux | Coût des constructions |
| Veilleuses | Nids-forteresses | Production locale |
| Passeuses | Pont de lianes | Coût des passages |

**La Grande Garde** — Enceinte autour des nids et illumination successive des épines.

### Chabots-gardiens

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Couveurs | Couvoir de galets | Coût du recrutement |
| Sourciers | Source souterraine | Production de Mana |
| Archivistes | Pierres de mémoire | Connaissances territoriales |

**La Mémoire des pierres** — Les gravures rejouent des scènes anciennes.

### Lamproies pèlerines

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Grimpeuses | Échelle des courants | Durée des expéditions |
| Tisseuses | Réseau de filaments | Synergie de production entre tribus |
| Guides | Sanctuaire des chemins | Découvertes en expédition |

**Le Grand Pèlerinage** — Procession lumineuse à contre-courant.

### Ombres-hérauts

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Messagères | Relais des rapides | Coût du ralliement |
| Chantres | Amphithéâtre naturel | Production collective |
| Miroitières | Bassin des mirages | Découverte de reliques |

**Le Ballet des mirages** — Les dorsales projettent les silhouettes des peuples rencontrés.

## L’Aven

### Constellation des néonelles

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Traceuses | Sentier lumineux | Durée des expéditions |
| Tisseuses d’astres | Jardin des constellations | Acquisition des connaissances |
| Balises | Phares du récif | Indices des cavités cachées |

**La Carte céleste** — Une constellation dessine les territoires découverts.

### Archers du récif

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Guetteurs | Promontoire corallien | Annonce des événements temporaires |
| Sculpteurs | Atelier du récif | Coût des aménagements |
| Aiguilleurs | Arche des passages | Ouverture des cavités |

**La Salve lumineuse** — Les ramifications du récif s’éclairent tour à tour.

### Hachettes-miroirs

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Nacrières | Bassin de nacre | Production locale de Mana |
| Ondines | Galerie des reflets | Durée des bonus temporaires |
| Prismières | Prisme des profondeurs | Effets des reliques |

**La Réfraction** — Les ventres alignés dispersent la lumière en faisceaux colorés.

### Torpillons

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Capteurs | Cristaux accumulateurs | Accumulation d’énergie |
| Conducteurs | Réseau de fulgurite | Distribution entre territoires |
| Foudroyants | Cœur de foudre | Surcharge temporaire de production |

**L’Orage silencieux** — Des arcs parcourent les installations de l’Aven.

## La Fosse

### Tailleurs de givre

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Graveurs | Atelier runique | Connaissances |
| Bâtisseurs | Citadelle de glace | Coût des constructions |
| Dentelliers | Jardins de cristal | Intensité des bonus temporaires |

**La Cité cristalline** — Une architecture de glace se révèle.

### Chant des aveugles

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Écouteurs | Chambre des échos | Détection de cavités |
| Solistes | Sanctuaire des voix | Production de Mana par résonance |
| Accordeurs | Cercle harmonique | Synergies entre tribus |

**La Symphonie silencieuse** — Des ondes lumineuses suivent le chant.

### Dormeurs de la Fosse

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Veilleurs | Refuge silencieux | Durée maximale des gains hors ligne |
| Songeurs | Bassin des songes | Rendement hors ligne |
| Anciens | Autel des souvenirs | Conservations déjà acquises |

**Le Grand Sommeil** — Des souvenirs des vies précédentes apparaissent dans l’eau calme.

### Esturgeons de quartz

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Sondeurs | Aiguilles de quartz | Détection des ressources rares |
| Gardiens | Bastion cristallin | Ressources couvertes par une conservation acquise |
| Mémorialistes | Archives minérales | Reconstruction après renaissance |

**La Mémoire des eaux** — Les cristaux rejouent les grandes étapes du royaume.

## La Faille

### Braises vives

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Étincelle | Relais de départ | Durée des expéditions |
| Charbon | Foyer de production de Mana | Production de Mana |
| Tison | Poste de prospection | Découverte de ressources |

**L’Embrasement** — Les bancs réunis illuminent les cheminées volcaniques.

### Salamandres

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Guérisseuses | Sources régénératrices | Récupération des capacités |
| Couveuses | Bassin d’incubation | Développement des tribus |
| Régénératrices | Sanctuaire de la mue | Redémarrage après renaissance |

**La Seconde Peau** — Les enveloppes lumineuses se dissolvent ensemble.

### Dormeurs de boue

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Argile | Atelier de façonnage | Coût de construction |
| Basalte | Chambre des sceaux | Conservations déjà acquises |
| Ocre | Tablettes des anciens | Connaissances |

**Le Réveil des profondeurs** — Les cocons se fissurent le temps de la mue.

### Dragonnets

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Souffleurs | Cheminées thermales | Pic temporaire de production |
| Forgerons | Forge abyssale | Renforcement des reliques |
| Émailleurs | Atelier des émaux | Propriété secondaire des reliques |

**Le Souffle du dragon** — Les souffles synchronisés réveillent la forge.

## La Saumure

### Myxines scelleuses

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Fileuses | Métier de nacre | Liens entre territoires |
| Saunières | Jardins de sel | Concentration de la production de Mana |
| Scelleuses | Chambre des sceaux | Conservations acquises |

**Le Sceau originel** — Un symbole lumineux se tisse autour du sanctuaire.

### Chimères

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Sondeuses | Observatoire abyssal | Détection des découvertes rares |
| Passeuses | Voile des profondeurs | Expéditions exceptionnelles |
| Visionnaires | Miroir des possibles | Aperçu des bénéfices d’une renaissance |

**Les Mondes superposés** — Des fragments des vies précédentes traversent la mare.

### Gardiens de la mer close

| Spécialisation | Aménagement | Effet à étudier |
| --- | --- | --- |
| Marcheurs | Sentier des origines | Redescente |
| Bastions | Citadelle du silence | Territoires stabilisés |
| Témoins | Sanctuaire des premières eaux | Fragments du récit originel |

**La Marche des anciens** — Les cœlacanthes avancent vers la pierre uniquement après sa découverte.
