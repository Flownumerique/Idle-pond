# Vitrine des reliques et déblocage des expéditions en profondeur

Date : 2026-11-28. Taille : petit chantier, deux parties indépendantes.

## Intention

- **La vitrine** doit donner l'envie de tout collectionner et montrer ce qu'il manque en un coup d'œil (mots de l'auteur). La liste de fiches actuelle de la bibliothèque inventorie, mais ne se lit pas d'un regard et toutes les reliques y portent la même icône.
- **Les expéditions** arrivent comme une nouveauté de milieu de partie, dans le Gour, et non plus à la percée vers le Gour.

## Approches considérées (vitrine)

- **A. Une grille en tête de la section Reliques du Journal, à la place de la liste.** Choisie par l'auteur. Elle réutilise le tiroir où l'on inventorie déjà et supprime le doublon.
- B. Un tiroir dédié avec un sixième bouton dans le dock. Écartée : le dock est déjà serré sur téléphone.
- C. Un objet dans la scène de la mare. Écartée pour l'instant : il demande de l'art de décor. Elle reste possible plus tard.

## Ce qui est décidé

### Vitrine
- La section Reliques du Journal devient une **grille de niches rangées par lieu** : un intitulé par lieu, puis ses niches. Un **compteur « trouvées / total »** est placé à côté du titre.
- **Chaque relique a sa propre icône pixel 12×12**, écrite en données dans `Icones.cs` comme les autres.
  - Une relique trouvée s'affiche dans sa couleur.
  - Une relique manquante s'affiche comme la **silhouette** de la même icône, en sombre.
- **Toutes les niches sont visibles dès le départ, même celles des lieux pas encore atteints.** Le joueur doit voir qu'il manque quelque chose. C'est un changement par rapport à aujourd'hui, où une relique n'apparaît qu'une fois son lieu atteint. Pour un lieu non atteint, le nom et l'effet restent cachés.
- **Toucher une niche ouvre sa fiche sous la grille**, à la place de la liste actuelle.
  - Relique trouvée : nom, texte, effet.
  - Relique manquante : « ??? », puis comment l'obtenir.
    - Relique d'expédition : le lieu et les **tribus qui peuvent la rapporter**.
    - Relique d'exploit : la condition.
  - Toucher la même niche une seconde fois referme la fiche.

### Expéditions
- Elles se débloquent quand la profondeur atteinte (`max(ProfondeurMaxAtteinte, PaliersOuverts)`) vaut **au moins 12 paliers**, soit le milieu du Gour. Le seuil est une constante `[P]` du noyau. Aujourd'hui, le déblocage se fait à l'ouverture du palier 7.
- Le déblocage reste permanent d'un cycle à l'autre, comme aujourd'hui.

## Mes choix (à vérifier)
- **La fiche s'affiche dans le tiroir, pas dans une fenêtre** : c'est plus simple au toucher et cohérent avec le reste du Journal.
- **Avant le déblocage, l'interface ne signale pas les expéditions**, pour garder l'effet de découverte. Une annonce marque le moment du déblocage, avec le préfixe d'annonce existant.
- **Les dessins des six icônes sont provisoires**, comme les noms des reliques.
- **Le simulateur partira en expédition plus tard.** La parité bougera donc : les références seront régénérées, une ligne sera ajoutée au journal de `RESULTATS.md` et le Finding 13 sera mis à jour si la mesure change.
- **Les tests existants qui supposent le déblocage au palier 7** seront ajustés au nouveau seuil.

## Non-objectifs
- Pas de nouvelles reliques, pas de réglage des valeurs `[P]` existantes, pas d'objet dans la scène.

## Laissé au constructeur
- Le dessin exact des icônes et la mise en page de la grille (taille des niches, espacement) sur téléphone. Il faut une capture de contrôle.
