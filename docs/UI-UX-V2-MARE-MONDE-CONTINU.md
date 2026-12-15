# Mare — gestion des territoires du monde continu (15 décembre 2026)

**Arbitrage auteur :** choix C validé, gestion locale par défaut et accès aux autres territoires déjà ouverts depuis l'interface. L'auteur approuve la direction générale de Mare. Les maquettes sont des hypothèses d'ergonomie, non des valeurs ou contenus canoniques. Voir [monde continu](UI-UX-V2-MONDE-CONTINU.md), [Héros et adaptations](UI-UX-V2-CORPS-PHASE-B.md), [Espèces](UI-UX-V2-ESPECES.md), [navigation](UI-UX-V2-NAVIGATION.md), #32, #31, #55, #56, #162, #190. Le dernier arbitrage du #32 (Mare remplace Tribus, techniques globales dans Héros, Explorer pour destinations) prime sur les intitulés historiques des documents.

## 1. Gestion géographique — choix C

Mare s'ouvre par défaut sur le territoire réellement observé (à défaut, lieu accessible pertinent). Un sélecteur explicite permet de gérer n'importe quel territoire déjà ouvert sans pan, zoom, déplacement du héros ni téléportation narrative. Distinguer identifiant du territoire géré, territoire observé, position du héros et fond maximal ; indiquer clairement le lieu géré et la portée de l'achat. Changer de sélection ne déplace pas la caméra. Une action volontaire Observer/Visiter peut la recadrer ; retour au contexte. Mémoriser onglet et position de liste par territoire pendant la séance, sans créer de donnée économique ou de sauvegarde nouvelle. Si la sélection devient inaccessible après renaissance, revenir à un lieu autorisé ; aucun accès ni achat à distance dans une cavité fermée. Les achats dont les règles exigent une présence ou un autre prérequis conservent leurs conditions réelles. Un seul territoire accessible : ne pas afficher de sélecteur inutile.

## 2. Trois dimensions, révélées progressivement

- **Tribus** : accueillir et développer les peuples, production de mana réelle. Liste compacte, sprite réel, nom, niveau, contribution autorisée, prix, gain marginal et disponibilité ; détail facultatif avec histoire, représentant, observation, expédition quand réellement débloquée. Préserver les règles de révélation de Compter les siens (#31/#164), aucune tribu future. Conserver les verbes existants et le comportement des lots ; harmonisation du libellé Monter/Améliorer à vérifier avec Codex et UI.
- **Améliorations** : développer le milieu local (coraux, herbier, racines, formations naturelles). Prix/rang/effet réel/portée/reset ; changement de décor aux états/paliers réellement validés, avant-après facultatif, liste compacte. Réutiliser la projection de #30 et la revue #162. Pas de nouveau bonus déduit du dessin ; techniques globales restent dans Héros.
- **Aménagements** : troisième dimension proposée lorsque les projets des peuples deviennent pertinents. Distinguer projet découvert, proposé et réalisé, coût et conditions réels, effet et permanence explicités. Étudier l'onglet tardif montré dans la maquette ou une section dédiée si cela suffit ; l'emplacement final des aménagements dans Mare/Explorer reste à arbitrer pour éviter duplication avec #74. Les peuples proposent, le joueur décide quand, emplacement et effet prédéfinis. Pas de placement libre, de construction autonome, de temps artificiel ni de nouvelle monnaie. Le refuge reste un aménagement permanent existant, non rachetable ; hameau illustratif, pas un site canonique validé. Préserver les exceptions existantes, ne pas transformer un aménagement en bonus répétable.

Début : une première tribu et actions utiles, pas de sections vides. Milieu : Tribus et Améliorations selon révélation réelle. Avancé : gestion des projets lorsque disponibles. Les commandes gardent leur position et la scène reste vivante. Une vue économique globale tardive est une piste facultative, non arbitrée. L'achat se fait dans l'UI de base, jamais par simple toucher dans le décor ; le panneau contextuel reste informatif. Explorer reste dédié aux destinations, découverte et ouverture de nouveaux espaces ; la répartition précise des cibles multiples et aménagements est à revoir lors de cet écran.

## 3. Recette et dépendances

- Partie neuve, premier peuple, première amélioration, plusieurs territoires ouverts, ancien lieu observé depuis un territoire profond ; sélectionner et acheter depuis Mare sans déplacement de caméra obligatoire. Vérifier la cible, la portée, le prix exact, la mise à jour des chiffres et du décor, les achats bloqués et la persistance selon règle réelle.
- Reprise, renaissance avec/sans refuge, sélection devenue inaccessible, retour à la mare, rotation et petit mobile/PC, liste et filtres mémorisés, aucun achat involontaire ni pause de production. Vérifier la distinction entre territoire ouvert, découvert mais fermé et inconnu ; aucune révélation prématurée.
- Construire le prototype avec les composants et données réels, sans refonte redondante de #32/#31/#30. Ne pas modifier le noyau, les constantes, le canon ou les parties de référence avant décision distincte. Les valeurs et noms des maquettes sont fictifs sauf éléments explicitement existants (La Noue, refuge, etc.).

## 4. Récapitulatif de la revue et décisions à venir

| Sujet | État conception | Reste à étudier |
|---|---|---|
| Monde continu | Validé : coupe continue, cavités prédéfinies, révélation progressive, obstacles naturels sans cadenas, accès payant unique ou par étapes, choix libre sous dépendances, caméra indépendante | Fiches canoniques par cavité, graphe, coûts, conditions et prototype La Noue #190 |
| Interface principale | Direction visuelle approuvée, achats UI de base, monde dominant | Maquettes réelles, placement des cibles multiples, seuil Explorer et ergonomie responsive |
| Héros | Direction validée : portrait + liste compacte, croissance, marques, éveil, développements ciblés | Portées/formules/rangs/coûts/seuils et persistance exacte, prototype réel et simulations #63 |
| Mare | Choix C validé : territoire observé par défaut, autres ouverts sélectionnables | Détail Tribus, amélioration locale, aménagements et expéditions, vue globale éventuelle |
| Explorer | Principes du monde validés | Navigation carte/coupe, distinction découverte/ouverture/visite, achats de cavités, dépendances, accès aux aménagements, révélation |
| Carnet | Direction antérieure existante, revue monde continu à faire | Mémoire des découvertes, collections et indices sans spoiler, distinction connu/possédé/conservé, liens vers lieux |
| L'œuf | Reset par défaut et exceptions explicites validés, Sel permanence | Matrice de conservation et nouveaux achats au Souffle, choix et conséquences de renaissance, point de reprise, rythme |
| Transverse | Arbre des connaissances organique déjà retenu dans sa direction | Articulation connaissances/automatismes/expéditions, catalogue des territoires et économie, maquettes et recette réelles |

Cet état porte sur la conception, non sur la livraison du jeu. Avant une implémentation générale, valider la tranche La Noue, les règles chiffrées et les impacts sur les sauvegardes/références. La documentation précédente de revue visuelle signale les trois PNG originaux non transférés au dépôt.
