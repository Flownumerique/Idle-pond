# Explorer — choisir sur une image au relâchement

21 décembre 2026 · #41 · base main `d81d4eb`, incluant le Carnet et les fenêtres PC.

La miniature du lieu utilisait un `Clickable` générique, tandis que la coupe gérait déjà le
déplacement entre appui et relâchement. Ce lot leur donne un traitement commun : un geste de
défilement ne doit pas se terminer par une visite ou un repli du volet.

## Comportement

`SelectionSurUneCarte` reconnaît les séquences sans moteur. Le seuil est celui déjà utilisé
par les gestes de la mare, en coordonnées du panneau. Un déplacement qui atteint ce seuil
annule le choix, même si le doigt revient à son départ. Le relâchement vérifie aussi la
distance, car certains appareils n'envoient pas de dernier déplacement. Plusieurs doigts
ne choisissent rien ; un relâchement ne choisit jamais deux fois.

`ToucherUneCarte` branche ce calcul sur les deux images sans capturer le pointeur ni arrêter
les événements de défilement. Seul un appui principal relâché dans l'image peut appeler la
destination existante. Sortie, annulation du pointeur, perte de capture, molette, changement
de géométrie, détachement, repli ou changement du décor annulent l'appui en cours. Un second
appui hors de l'image annule aussi le premier. Si le ScrollView reçoit le relâchement à sa
place, la séquence est terminée sans visite. Les observateurs du panneau sont retirés au
détachement et reposés au rattachement.

Les choix de creux ou cavité restent ceux des projections existantes ; les liens de liste
au clavier et la règle d'agrandissement d'une petite miniature gardent leurs actions. Aucun
paiement dans le décor, nouvelle persistance, appui long spécial ou règle économique.

## Vérification

Les 15 tests purs couvrent le seuil et sa limite, la diagonale, l'absence de dernier déplacement,
le retour au départ après glissement, les deux ordres de relâchement de plusieurs doigts,
l'annulation, les pointeurs étrangers, la reprise après un relâchement absorbé et les positions
illisibles. Ils tournent aussi dans le projet .NET sans Unity.

Exécuté localement : **645 tests .NET réussis**, zéro échec, et **26 contrôles du gabarit
WebGL réussis**. Syntaxe C# 9 vérifiée sur 417 fichiers sans erreur ; les 115 scénarios de
recette concordent avec la grille, sans trou ni doublon. Les métadonnées des trois nouveaux
fichiers C# ont des GUID uniques. Les **16 tests Python** des outils de recette et de relevé
passent après le rebase sur main. Ces contrôles ne résolvent pas les API Unity.

Trois scénarios PlayMode sont ajoutés :

- glisser dans la miniature : caméra, partie et hauteur du volet conservées ; le toucher
  suivant visite encore un creux ;
- glisser dans la coupe : carte ouverte, caméra, héros et partie conservés ; le toucher
  suivant choisit encore sa destination ;
- annulation du pointeur, redimensionnement à doigt immobile, détachement/rattachement :
  aucun choix périmé, puis une seule activation lors d'un nouvel appui.

**Ces trois tests Unity ne sont pas exécutés ici.** Unity n'est pas installé dans le Cloud.
Restent compilation, EditMode/PlayMode complets, notamment `FicheDeLieuJouableTests` et
`VisiteTests`, puis les lignes **114 à 115** de `RECETTE-WEBGL.md`. La recette sur iPhone/iPad
doit vérifier le défilement tactile réel, le pincement, les captures du ScrollView et la
rotation ; les événements souris synthétiques ne prouvent pas ces comportements matériels.
