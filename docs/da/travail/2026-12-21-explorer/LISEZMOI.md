# Explorer — proposition pour la refonte du 18 décembre

21 décembre 2026 · #41, #55, #190 · **composition validée par l’auteur le 21 décembre 2026**.
[Ouvrir la maquette](maquette.html). Fait suite à `ROADMAP-CODEX.md` §2.1 bis, PR #235.

La maquette HTML compare quatre formats : PC 1200×720, téléphone 390×844, téléphone paysage
844×390 et tablette 1024×768. Ces cadres illustrent la composition CSS ; ils ne sont pas des
captures Unity, ni une preuve de l'échelle UI Toolkit sur appareil réel. Aucun sprite du jeu,
aucun prix et aucun contrôleur d'Explorer ne sont modifiés.

## Proposition

- En-tête court « Explorer », police Jersey 15 en or et fermeture compacte.
- Carte des profondeurs accessible par un bouton sobre ; son composant Unity existant reste
  la référence pour la coupe réelle et ses trois repères.
- Une section par lieu, séparée d'un filet ; nom du lieu en police pixel et maîtrise existante.
- Cavité dans une tuile sombre : description courte, prix en turquoise, action compacte et
  condition d'attente. La commande de paiement restera dans l'interface, pas dans le décor.
- Miniature repliée dans les deux cadres de téléphone de cette proposition, pour garder la
  première cavité et son action accessibles. La carte reste disponible via son bouton.
- Liens secondaires regroupés sous le lieu ; la navigation reste Héros/Mare/Explorer/Carnet/L'œuf.

Trois états comparables : première apparition dans la Noue, deux territoires ouverts et mana
insuffisant. Les chiffres sont illustratifs, sauf le prix provisoire existant de N-4. Le Gour
n'apparaît que dans l'état « plusieurs territoires ouverts ». Le schéma d'eau et de miniature
sert de support de composition : il n'ajoute pas de géométrie au monde canonique.

Les polices et les deux sprites de poisson viennent directement du dépôt. Les commandes de
jeu sont illustratives. Les interactions de revue (format, état, ouverture de l'aperçu de carte,
fermeture et Échap) ont été contrôlées dans Chromium headless sans erreur JavaScript.
Les captures de revue sont livrées dans le workspace, hors Git. La composition est retenue ;
les captures du rendu Unity intégré restent à produire.

## Choix retenus par l'auteur

1. La hiérarchie section à plat → cavité en tuile et l'action compacte.
2. Le repli de la miniature sur téléphone, avec la carte toujours accessible.
3. L'en-tête et le bouton de carte sobres aux quatre formats.

**Réponse : « Oui, intégrer cette composition ».** Ces choix sont appliqués à `Debloquer`, `FicheDeCavite`, `ApercuDuLieu`
et `CarteDesProfondeurs` avec les composants/jetons déjà sur main. Puis captures Unity
`ui-*-explorer` avant/après, compilation, tests et recette tactile/clavier. Le rendu HTML ne
valide aucun de ces niveaux. Le lot actuel ne code pas cette refonte de panneau.

[Intégration et validation restante](../../../EXPLORER-REFONTE.md).
