# Explorer — coupe continue et repères indépendants

Lot de développement du 17 décembre 2026, après la navigation libre de la PR #218.
Poursuit #41 et #55 dans J3 ; réutilise le pilote de la Noue déjà intégré et les miniatures
validées le 16 décembre. Aucune nouvelle cavité, règle économique, migration ou constante.

La carte s'ouvre depuis Explorer ou la vue d'ensemble. Elle ne modifie plus le mode de cadrage,
le centre voulu ou le zoom de la scène. Fermer ou presser Échap rend le regard précédent.
Ouvrir un autre panneau ferme la carte. Coupe et liste gardent leur défilement dans la séance.

Deux vues partagent les mêmes accès :

- **Coupe du royaume** : dessin continu construit à partir de `MiniatureDuLieu`, avec parois et
  largeurs acquises, territoires ouverts, tribus et cavités réellement connues. Un axe horizontal
  commun évite les décalages entre les territoires. Les silhouettes de tribus reprennent les
  règles de la miniature : anonyme, déjà découverte, accueillie. Les noms de lieux ne sont posés
  que pour les territoires ouverts.
- **Liste des profondeurs** : alternative accessible au clavier, avec les informations déjà
  présentes (maîtrise, bonus, bancs, voyage), la fiche du passage connu et les repères combinables.

Le cadre turquoise représente le champ réel de la caméra ; l'anneau doré représente la position
courante du héros ; le trait clair représente le fond ouvert dans cette vie. Le résumé donne
leurs profondeurs en texte, sans dépendre de la couleur. La fiche de lieu reçoit également la
bande réelle du héros au lieu de le placer systématiquement au fond.

Toucher l'eau d'un creux ouvert déplace uniquement la caméra. Le bras de la Noue ne répond
qu'après son élargissement réel. Toucher une cavité connue mais fermée mène à sa fiche existante
dans Explorer ; seul son bouton d'ouverture peut payer. Une cavité ouverte se visite après
revalidation de l'accès. Inconnu, roche et marges ne sont pas des destinations. Un glissement
sur la carte défile et annule la sélection ; il n'est pas transmis à la caméra de la mare.

**Revenir au fond** visite le creux le plus profond actuellement ouvert. **Recentrer** reprend
le suivi du héros là où il se trouve. Ces actions sont distinctes depuis son autonomie.
Sous les creux ouverts, un seul indice anonyme est montré ; tout creusé, aucun faux chemin.
Les accès sont relus à chaque rafraîchissement, notamment après renaissance.

Le fond graphique est mis en cache et ne se repeint que si le territoire, la population ou un
accès change. Les repères de caméra et de héros se déplacent séparément. La texture est libérée
lorsque l'interface est détachée. Le dessin reste une miniature schématique, pas une capture GPU.

La projection `LectureDeLaCarte` a été séparée de son contrôleur Unity pour tourner sous .NET.
Les dépendances pures de la miniature sont également compilées dans cette suite : elle couvre
maintenant la liste, la miniature, la coupe et les conversions de caméra. Les tests de coupe
vérifient les accès latéraux, les cavités inconnues/fermées/ouvertes, l'absence de révélation future,
la continuité des pixels avec les miniatures, la séparation des repères et leur reset.

Validation locale : **583 tests .NET réussis**, dont **44 tests ciblés** de coupe, miniature,
liste et cadrage. La suite gagne 44 contrôles exécutés hors Unity grâce aux projections pures.

Les tests PlayMode de navigation et d'expéditions sont adaptés à l'alternative liste ; un test
vérifie l'ouverture/fermeture sans déplacement, changement de zoom ou récolte. Ils ne sont pas
exécutés dans cet environnement, dépourvu de Unity. Aucun ticket n'est déclaré terminé sur la
seule base des tests purs. Recette restante : compilation Unity, PlayMode, clic et défilement de
la carte longue, clavier/focus, cave ouverte/fermée, retour au fond différent du héros, portrait /
paysage sur iPhone/iPad/PC et contrôle du dessin dans le build WebGL.
