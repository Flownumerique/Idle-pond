# Mare — territoire géré commun et mémoire de séance

Lot du 17 décembre 2026 après la fusion d'Explorer (PR #220). Réalise le choix C de
[gestion géographique](UI-UX-V2-MARE-MONDE-CONTINU.md#1-gestion-géographique--choix-c),
dans la continuité de la répartition des panneaux déjà livrée par #32. Aucun ticket fermé
n'est rouvert et aucun nouveau projet, coût, effet ou automatisme n'est ajouté.

## Comportement

Mare s'ouvre sur le territoire regardé, même si le fond ou le héros est ailleurs. Son en-tête
indique le territoire **géré**. Si les contextes diffèrent, il précise aussi le territoire
observé et celui du héros. Le sélecteur commun ne montre que les territoires ouverts dans
la vie courante ; avec un seul territoire, il est masqué.

Tribus et Améliorations partagent cette sélection. Les filtres de tribus et leur comparaison
restent dans le territoire géré ; les prix, niveaux, débits et prérequis viennent des composants
et calculs existants. L'ancien sélecteur propre aux améliorations est masqué dans cette interface.
Les techniques globales restent chez le héros. Les liens depuis Explorer ou une fiche de tribu
sélectionnent explicitement le territoire et l'onglet concernés.

Changer de territoire ou d'onglet ne déplace ni la caméra ni le héros et ne paie rien.
**Observer ce territoire** est l'action explicite de recadrage lorsqu'un autre territoire est
regardé. Le territoire géré reste stable pendant les déplacements libres de caméra et du héros.

Le sélecteur et les onglets restent dans l'en-tête fixe, accessibles pendant le défilement.
Chaque territoire retrouve son dernier onglet ; chaque couple territoire/onglet retrouve sa
position de liste. Fermer puis rouvrir Mare choisit à nouveau le territoire regardé et en
restaure le contexte. Les restaurations différées sont liées à une révision de contexte : une
ancienne demande ne peut pas faire défiler le territoire ou l'onglet choisi entre-temps.
En volet compact, l'en-tête est réduit au territoire géré ; les contrôles reviennent en
agrandissant le volet avec ses commandes existantes.

À la renaissance ou à l'import, la sélection est revalidée. Un territoire devenu fermé est
remplacé par un territoire accessible, et ses anciennes positions sont oubliées. Une nouvelle
vie remet les positions de liste à zéro, même si le refuge conserve l'accès à la Noue. Aucun
lieu connu d'une vie passée n'est rendu accessible par la seule mémoire d'interface.

Les commandes locales vérifient au clic la cible, l'onglet et l'accès courant : une commande
restée en attente pour la tribu ou le bonus d'un autre territoire est ignorée. Cela s'ajoute
aux validations du réducteur, qui reste seul responsable du prix et des prérequis économiques.

## État et validation

`ContexteDeLaMare` est une mémoire pure en séance ; ni l'état économique ni le schéma de
sauvegarde ne sont modifiés. Le branchement de l'interface est isolé dans la partie
`RacineDeLInterface.Territoires.cs`, sans deuxième gestionnaire de progression.

**600 tests .NET réussis**, dont neuf tests du contexte territorial : territoire observé par
défaut, indépendance du regard, sélection fermée refusée, mémoire par onglet et territoire,
retour de panneau, reset, invalidation des cibles et coordonnées de liste non finies.
La syntaxe C# 9 des 412 fichiers du projet est également analysée, sans erreur ; cela ne vérifie
pas les API Unity et ne remplace pas leur compilation.

Deux tests PlayMode vérifient le sélecteur partagé sans déplacement/récolte, le fallback après
renaissance, et le retour à l'onglet et au défilement de chaque territoire. Le test de reprise
des rangs utilise le sélecteur commun ; un test EditMode complète les filtres locaux.
Ces tests Unity ne sont pas exécutés ici : l'éditeur n'est pas installé dans le Cloud et le
runner Unity du dépôt est désactivé. Restent compilation Unity, suites EditMode/PlayMode et
recette sur PC/iPhone/iPad, notamment petit volet, rotation, achats locaux et changement rapide
de territoire. L'onglet Aménagements et les nouvelles règles de progression attendent leurs
conditions et arbitrages propres ; ils ne sont pas ajoutés par ce lot.


**21 décembre — adaptation à la refonte.** Le code de cette PR est rebasé sur main `39a9729`.
Les règles de la refonte (onglets fins, lignes compactes, navigation latérale et états) restent
celles de main ; espacements du sélecteur en jetons. [Rapport](REFONTE-MARE-EXPLORER.md).
Les résultats chiffrés ci-dessus décrivent le lot initial ; la validation du lot actuel se
trouve dans ce rapport. Aucun nouveau résultat Unity n'est revendiqué.
