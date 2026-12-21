# Explorer — cache et durée de vie des miniatures

21 décembre 2026 · #41 · base main `6d14124`, après la fusion de #221.

Le fond d'une miniature était recalculé et envoyé à la texture quand le regard, le héros ou
une troupe changeait, alors que ces éléments sont dessinés par-dessus. Sa texture n'était
pas libérée au détachement du panneau. Ce lot corrige ces deux points dans `ApercuDuLieu`.

## Comportement

`LectureDeLaMiniature.CleDuDecor` décrit seulement les entrées du dessin : lieu, bandes
ouvertes ou fermées, élargissement, cavités et arche. La clé complète contient aussi les
tribus et les repères. Un changement de caméra, de position ou de stade du héros, ou
d'effectif, actualise les calques sans refaire le tableau de pixels ni peindre la texture.
Un changement de terrain invalide toujours le fond, même quand les dimensions restent
identiques, comme le dernier creux d'un lieu ou l'ouverture du passage des loches.

Une lecture avant l'attachement ne crée pas de texture : seule la dernière lecture est gardée
pour le futur panneau. Au détachement, la référence du style est retirée, la texture est
détruite, les tableaux de
pixels et les calques sont relâchés. En jeu, la destruction suit la fin de l'image ; hors jeu,
elle est immédiate. Un rattachement reconstruit le fond depuis la lecture conservée ; le
rafraîchissement suivant relit la partie. Le changement de dimensions libère aussi l'ancienne
texture. Le filtrage reste `Point` et le dessin ne change pas.

Les clés sont des caches de consultation, jamais des données sauvegardées. Aucun coût,
effet économique, sprite ou état de progression n'est modifié. Ce lot ne mesure aucun gain
de FPS ni de mémoire sur appareil.

## Vérification

Les tests purs comparent les pixels et les clés aux six lieux : mouvement des repères,
croissance du héros et de la troupe ; puis huit changements de terrain, dont le dernier
creux à hauteur identique, la découverte/ouverture d'une cavité, l'arche et la renaissance.

Deux tests PlayMode sont préparés dans `FicheDeLieuJouableTests` :

- le tableau et la texture du fond sont réutilisés alors que le numéro observé et le héros
  bougent ; un changement de terrain repeint le fond ;
- changement de dimensions, détachement et rattachement : anciennes textures détruites,
  références du style retirées, tableau relâché puis contenu reconstruit, filtrage conservé.

Les six tests existants d'`ArchitectureTests` sont inclus dans le projet .NET : ils lisent
les sources et ne dépendent pas du moteur. La CI sans Unity vérifie donc aussi la séparation
du noyau, l'absence d'horloge dans les panneaux et les autres contraintes déjà écrites.

Exécuté localement : **630 tests .NET réussis**, zéro échec, dont les six tests d'architecture ;
**26 contrôles du gabarit WebGL réussis**. Syntaxe C# 9 vérifiée sur 414 fichiers sans erreur,
et 106 scénarios concordants entre la recette et sa grille. Les mesures `Explicit` restent
hors de la suite ordinaire. Ces contrôles ne résolvent pas les API Unity ni les ressources GPU.

**Les deux nouveaux tests PlayMode ne sont pas exécutés dans le Cloud.** Compilation Unity,
tests UI, captures, profilage des textures et recette matérielle restent à faire sur ce lot.
Lancer les suites EditMode et PlayMode, particulièrement `FicheDeLieuJouableTests`, puis
`outils/unity.sh captures` et les lignes **105 à 106** de `RECETTE-WEBGL.md`.

Pour distinguer les preuves : le commit de base
[`54740cb`](https://github.com/Flownumerique/Idle-pond/commit/54740cba00e70bf35705b82aff8a62e3b44e78b1)
rapporte **1276 tests EditMode et 136 PlayMode sans échec** sur le poste Unity avant ce lot.
Ces résultats sont ceux de la base fusionnée ; ils ne valident pas les changements présents.
