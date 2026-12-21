# La validation automatique

**Décidé par l'auteur le 2026-12-09 (Q5)** : retrouver une validation automatisée, sans dépense de
licence Unity. Voie retenue : un **runner GitHub auto-hébergé sur le PC** qui a Unity, plus un
runner GitHub ordinaire pour ce qui ne demande pas Unity. Une session MCP for Unity reste la voie
interactive, éditeur ouvert.

Workflow : `.github/workflows/tests.yml`. Rapport : `outils/rapport_ci.py`. Vérification du poste :
`outils/verifier_poste_unity.sh`.

**17 décembre 2026 — lot Explorer :** 583 tests purs .NET passent localement. Les projections
et le dessin de carte/miniature ainsi que les tests de cadrage tournent désormais hors Unity.
Cela ne valide pas le contrôleur UI Toolkit ni le rendu du build ; le runner Unity reste désactivé
sur le dépôt à cette date. Voir [état du lot](EXPLORER-COUPE-CONTINUE.md).

**17 décembre 2026 — lot Mare :** 600 tests purs .NET passent localement, dont les neuf tests
du contexte territorial. Les tests de filtres et les scénarios PlayMode sont ajoutés/adaptés ;
les niveaux de validation Unity et appareils réels restent distincts et non exécutés ici.

## Les niveaux de validation (décision de l'auteur du 2026-12-10)

Ils ne se confondent jamais : un niveau réussi ne vaut pas pour le suivant. Le rapport de chaque
run les liste un par un et écrit « non lancé » ou « non couvert » pour ce qu'il n'a pas fait.

| Niveau | Où | Automatique | État au 2026-12-10 |
|---|---|---|---|
| 1. Tests purs (.NET, hors Unity) | runner GitHub | oui, à chaque push | **479 réussis** |
| 2. Compilation Unity | runner du PC | oui, dès que le runner existe | **réussie** en local le 2026-12-11 (build WebGL de `17ac826`) |
| 3. Tests dans Unity (EditMode, PlayMode, captures) | runner du PC | oui | en local le 2026-12-11 : EditMode 1075/1084, PlayMode 102/104, 0 échec (PR #142) ; captures à faire |
| 4. Recette WebGL (gabarit testé + build joué dans les navigateurs) | runner GitHub + manuel | gabarit oui, build non | gabarit réussi ; build **à faire** |
| 5. Essais sur appareils réels | manuel | non | **à faire** |

Le but, à terme : compilation Unity, EditMode, PlayMode, test du gabarit WebGL, captures, build,
et un rapport rattaché au commit testé — tout cela est déjà décrit dans le workflow et n'attend
que le runner.

## Ce qui tourne, et quand

| Déclencheur | Tests purs .NET et gabarit WebGL (runner GitHub) | Unity (runner du PC) |
|---|---|---|
| Push sur une branche de travail | oui | **rapide** : compilation + EditMode |
| Push sur `main` | oui | **complète** : EditMode, PlayMode, captures |
| Lancement manuel (Actions ▸ Tests ▸ Run workflow) | oui | au choix rapide / complète, **build WebGL** en option |

**Les tests purs hors d'Unity** (2026-12-09) : `dotnet test outils/dotnet/IdlePond.Pur.csproj`
compile le noyau, le simulateur, la partie et la persistance, et les tests EditMode qui ne touchent
pas au moteur : **485 tests** (2026-12-10), dont la parité, le canon, le lexique, l'équivalence de pas et la
sauvegarde, en un peu plus d'une minute. Ils tournent à chaque push sur un runner GitHub, **sans
licence**, et en local avec le SDK .NET 8. Ils ne remplacent pas la suite Unity : l'interface, la
scène, PlayMode et les captures n'y sont pas. Un nouveau fichier qui demande Unity s'ajoute à la
liste `Remove` du projet.

- Tests rapides après chaque lot : automatiques au push.
- Suite complète **avant une fusion importante** : lancer le workflow à la main sur la branche.
- **Avant une publication** : lancement manuel avec « build » coché ; le build et le rapport sont
  gardés comme artefacts du run (`webgl-<sha>`, `resultats-<sha>`).
- Chaque run écrit un **rapport rattaché au commit** (résumé du run et `Logs/rapport.md`) : suites,
  effectifs, échecs, tests ignorés avec leur motif.

## Installer le runner sur le PC (une fois)

Aucune dépense : le runner auto-hébergé de GitHub est gratuit pour un dépôt public, et la licence
Unity reste celle du poste (pas de licence supplémentaire sans l'accord de l'auteur, Q5).

0. Sur le PC, dans Git Bash, au clone du dépôt : `outils/verifier_poste_unity.sh`. Il dit ce qui
   manque (Unity à la version de `ProjectSettings/ProjectVersion.txt`, module WebGL, Python, Node,
   Git Bash, 20 Go libres) sans rien installer. Le workflow le relance à chaque run.
1. GitHub ▸ dépôt ▸ Settings ▸ Actions ▸ Runners ▸ **New self-hosted runner** ▸ Windows x64 : suivre
   les commandes données (télécharger, `config.cmd`). Ajouter les étiquettes **`windows,unity`**.
   Le dossier de travail doit être **distinct** du clone où vous ouvrez l'éditeur.
2. Lancer le runner (`run.cmd`), ou l'installer en service. Git Bash et Python doivent être dans
   le `PATH` du compte qui l'exécute ; Unity est cherché au chemin de `outils/unity.sh` (variable
   `UNITY` pour un autre chemin).
3. Settings ▸ Secrets and variables ▸ Actions ▸ **Variables** : créer `RUNNER_UNITY` = `oui`. Tant
   qu'elle n'existe pas, le travail Unity est sauté (aucun run ne reste en file).
4. Premier run : Actions ▸ Tests ▸ Run workflow, suite complète, « build » coché. Le premier import de `Library/`
   est long ; les suivants le réutilisent (`clean: false`).

## Sécurité — le dépôt est public

Un runner auto-hébergé exécute le code du dépôt sur le PC. Pour qu'un inconnu ne puisse pas s'en
servir :

- le workflow n'a **aucun déclencheur `pull_request`** : une PR venue d'un fork ne l'atteint pas ;
  seuls un push d'un collaborateur et un lancement manuel le font. Ne pas en ajouter ;
- Settings ▸ Actions ▸ General : garder « Require approval for all outside collaborators » ;
- le runner tourne sous un compte Windows sans droits d'administrateur, sans accès à vos fichiers
  personnels.

## Limites

- **L'éditeur ouvert bloque le runner** : Unity refuse d'ouvrir en batch un projet déjà ouvert.
  Le runner travaille dans son propre dossier, pas dans votre clone : les deux coexistent.
- PC éteint : le run attend un runner puis échoue au bout de 24 h. C'est un signal, pas une panne.
- Les captures demandent une session avec affichage (pas de `-nographics`) : le runner doit
  tourner dans une session ouverte, pas en service sans bureau, si l'on veut les captures.
- Rien de cela ne remplace la recette sur appareil réel (`RECETTE-WEBGL.md`).
