# Recette WebGL et non-régression (ticket #53)

À rejouer avant chaque mise en ligne majeure, sur le build réellement publié. Ce document
organise la recette ; il ne recopie pas les procédures : chaque ligne renvoie à sa source.
Règle d'or : **un test non exécuté est écrit « non testé », jamais « OK »**, et l'émulation
(devtools, fenêtre redimensionnée) se distingue du matériel réel.

Sources : [PUBLIER](PUBLIER.md) (version #48, chargement #49, sauvegarde #50) ·
[Guide UI/UX V2](UI-UX-V2.md) §17 (zones sûres, cibles tactiles #51) ·
[Accueil et Réglages](UI-UX-V2-ACCUEIL-REGLAGES.md) §8 (performances #52) ·
[Renaissance](UI-UX-V2-RENAISSANCE.md) · [Expéditions](UI-UX-V2-EXPEDITIONS.md) ·
[Carnet](UI-UX-V2-CARNET.md) · [Navigation](UI-UX-V2-NAVIGATION.md).

## 1. Couches automatisées

Fermer l'éditeur Unity avant (Unity refuse un projet déjà ouvert). Depuis Git Bash, à la racine.
Les effectifs sont **indicatifs** (à relever à chaque course, pas à croire sur parole).

| Couche | Commande | Effectif indicatif | Ce qu'elle couvre |
|---|---|---|---|
| EditMode | `bash outils/unity.sh tests EditMode` | ~963 tests, 7 ignorés | noyau, canon, lexique, déterminisme, parties de référence, sauvegarde/ancien schéma, lecture du gabarit (`GabaritWebGLTests`) |
| PlayMode | `bash outils/unity.sh tests PlayMode` | ~99 tests, 4 ignorés | interface réelle : parcours, tiroirs, cibles tactiles (`CiblesTactilesTests`, ignorés en attente d'arbitrage, voir UI-UX-V2 §17) |
| Filtre | `bash outils/unity.sh tests EditMode <filtre>` ou `methode Espace.Classe.Methode` | — | relancer un sous-ensemble après correction |
| Gabarit WebGL | `node outils/test_gabarit_webgl.js` (Playwright, sans Unity) | ~12 scénarios | chargement normal, loader introuvable + Réessayer (IndexedDB conservé), démarrage raté, bannière d'erreur, WebGL absent |
| Captures | `bash outils/unity.sh captures` | images dans `Logs/captures/` | captures de contrôle (PlayMode avec affichage, dossier vidé avant) |

Les résultats XML sont dans `Logs/batch/resultats-<plateforme>.xml`, le journal dans
`Logs/batch/unity.log`. Les tests ignorés sont à lister dans le rapport avec leur motif, pas
effacés. **Ne pas régénérer les parties de référence ni les constantes** sans décision consignée.

Ce que les suites ne prouvent pas : le comportement dans un vrai navigateur (IndexedDB, perte de
focus, verrouillage), le réseau, la mémoire et la fluidité sur appareil. C'est le rôle de §3.

## 2. Préparation

1. Build : `bash outils/publier-webgl.sh` (ou `--sans-envoi` pour un essai local, servi avec
   `outils/servir.py`). Noter le SHA : `git log -1 --format=%H`.
2. Profil navigateur **dédié** ou fenêtre neuve ; jamais la partie personnelle. Préparer un
   code de partie d'avance (neuve, avancée proche d'une renaissance, ancien schéma) pour
   l'import. **Parties de recette** (versionnées, 2026-12-16) : `outils/recette/parties/` (liste, lignes servies et
   codes dans `parties-de-recette.md` ; un `<id>.txt` et un `<id>.json` par partie). Régénérer :
   `bash outils/unity.sh tests EditMode IdlePond.Tests.PartiesDeRecetteTests` (joueur simulé, graine 7 :
   pour voir un moment, jamais pour mesurer le rythme). Mode d'emploi sur iPhone :
   [recette/MODE-D-EMPLOI.md](recette/MODE-D-EMPLOI.md) ; rapport daté à remplir :
   `python outils/recette/rapport.py modele`, tickets à fermer : `... rapport.py tickets <rapport>`.
   Vider IndexedDB entre deux parcours qui exigent une partie neuve
   (devtools ▸ Application ▸ IndexedDB ▸ `/idbfs`).
3. Matériel : Chromium ordinateur ; Safari iOS (réel) ; Android Chrome ; tablette si possible.
4. Ouvrir le rapport (§5) et le remplir au fil de l'eau.

Légende de la colonne App. : **R** = matériel réel requis, **E** = émulation acceptable
(devtools), **A** = déjà couvert par une couche automatisée (rejouer seulement si doute).

## 3. Checklist manuelle

Résultat attendu à comparer ; consigner OK / KO / non testé et le lien de l'anomalie.

### 3.1 Identité et chargement (#48, #49)

| # | Scénario | Résultat attendu | App. |
|---|---|---|---|
| 1 | `curl -s https://<domaine>/version.json` puis écran d'accueil et Réglages ▸ À propos | SHA et date identiques au commit publié (`git log -1`) ; `arbre_modifie` faux ; le texte affiché dit le build qui tourne | E |
| 2 | Même URL après un nouveau déploiement, sans vider le cache | `version.json` à jour (no-cache) ; l'écran affiche le build réellement chargé, pas un ancien | E |
| 3 | Chargement à froid (cache vidé), réseau normal | jauge réelle sans pourcentage inventé, jeu jouable ; temps de démarrage noté | R |
| 4 | Chargement à chaud (rechargement) | plus rapide qu'à froid ; partie reprise | R |
| 5 | Réseau « Slow 3G » | « Le chargement est lent… » après ~12 s sans progrès, jauge honnête | E |
| 6 | Hors ligne avant chargement ; loader bloqué ; `*.data.unityweb` bloqué | message français adapté + **Réessayer** ; détail technique en console seulement | E, A |
| 7 | Hors ligne puis retour en ligne, **Réessayer** | la page se recharge, une seule instance, sauvegarde toujours dans IndexedDB | E, A |
| 8 | WebGL désactivé (`chrome://flags`) ; navigation privée | message sans Réessayer pour WebGL absent ; en privé le jeu charge (sauvegarde non durable annoncée) | E |

Procédures de simulation détaillées : PUBLIER, section « Le chargement dans le navigateur ».

### 3.2 Partie neuve

| # | Scénario | Résultat attendu | App. |
|---|---|---|---|
| 9 | Première visite : préambule (passable), premiers gestes, descente | aucun spoiler, guide passable et reprenable | R (tactile) |
| 10 | Gain au toucher : rafales, eau claire puis sombre, souris et tactile | gain à chaque geste, pas de double comptage, retour visuel lisible | R |
| 11 | Recrutement, premières brasses, premiers objectifs | achats visibles/aperçus cohérents, menus révélés seulement quand mérités | R |

### 3.3 Sauvegarde, reprise, absence (#50, #24)

| # | Scénario | Résultat attendu | App. |
|---|---|---|---|
| 12 | Jouer 1 min, recharger | partie reprise, au plus ~10 s perdues | R |
| 13 | Changer d'onglet puis revenir | écriture à la perte de focus ; état « Enregistrée à hh:mm:ss » dans Réglages ▸ Sauvegarde | R |
| 14 | Verrouiller le téléphone, déverrouiller, recharger | l'écriture à la perte de focus a eu lieu ; reprise correcte | **R** |
| 15 | Fermeture forcée (tuer l'onglet/l'application) | perte limitée à ~10 s ; jamais de fichier illisible (copie précédente intacte) | **R** |
| 16 | Stockage bloqué/plein (devtools) | état d'échec dit honnêtement avec dernière heure confirmée | E |
| 17 | Export du code de partie, effacer, import valide ; import invalide ; import annulé | valide : partie identique ; invalide/annulé : partie courante inchangée, message clair | E |
| 18 | Import d'un code d'ancien schéma | migré sans perte, aucun message de corruption | A+E |
| 19 | Fermer, revenir après une longue absence | bilan d'absence réel ; **crédit une seule fois** (recharger tout de suite : pas de second crédit) ; le bilan se ferme | R |
| 20 | Sauvegarde corrompue (code altéré) | accueil dit « illisible », propose de recommencer ou reprendre la copie de secours | E |

### 3.4 Progression et partie avancée

| # | Scénario | Résultat attendu | App. |
|---|---|---|---|
| 21 | Achats et aperçus, panneaux non bloquants, défilement jusqu'à la dernière ligne de chaque panneau | aperçu = résultat réel ; panneaux n'empêchent pas le jeu ; dernière ligne atteignable | R |
| 22 | Expéditions : seuil, départ, retour, reprise après reload, annulation par renaissance | une seule à la fois, retour crédité une fois (mana/relique), widget et Carnet cohérents (voir UI-UX-V2-EXPEDITIONS) | E |
| 23 | Renaissance avec bilan : confirmation, annulation, reload au milieu, aperçu | pas de double gain ; acquis/pertes conformes à l'aperçu ; mouvement réduit respecté (voir UI-UX-V2-RENAISSANCE) | E |
| 24 | Reliques, fin du récit, retour après générique | état conservé, retour à la mare | E |

### 3.5 Carte, vues, réglages

| # | Scénario | Résultat attendu | App. |
|---|---|---|---|
| 25 | Carte des profondeurs : anciens étages, pan, rotation, retour fond/surface | cadrages indépendants, aucune révélation d'un lieu non atteint, aucun achat involontaire par geste | R |
| 26 | Vues de contemplation (trois modes/zooms), retour aux anciens lieux | cohérence à profondeur identique ; retour sans mutation | E |
| 27 | Réglages : six catégories, appliqués instantanément, persistés après reload, Rétablir | partie intacte ; taille et contraste appliqués ; aperçu à valeurs d'exemple | E |
| 28 | Mouvement réduit (système puis réglage) | animations remplacées ou atténuées partout (renaissance, mare) | E |
| 29 | Carnet : chapitres non lus, retour avec contexte | voir UI-UX-V2-CARNET ; aucun spoiler | E |

### 3.6 Téléphone réel : zones sûres et cibles tactiles (#51)

À faire sur un vrai iPhone et un vrai Android, **portrait puis paysage** (UI-UX-V2 §17,
« Reste à la charge de l'auteur »).

| # | Scénario | Résultat attendu | App. |
|---|---|---|---|
| 30 | Encoche et barre d'accueil iOS, portrait et paysage | rien de masqué ; fond jusqu'au bord, contenus dans la zone sûre | **R** |
| 31 | Rotation en pleine interaction (achat, tiroir ouvert, carte) | pas de perte d'état, pas de geste fantôme | **R** |
| 32 | Cibles tactiles (boutons, dock, onglets, puces, cases, curseurs) | toucher fiable du pouce, ~44 pt ; consigner les cibles ratées ; les éléments sans classe `bouton` ne sont pas mesurés par le test | **R** |
| 33 | Tiroirs : pas de toucher traversant | un toucher sur le voile ne déclenche rien dessous | R |

### 3.7 Performances (#52)

Protocole de [Accueil et Réglages](UI-UX-V2-ACCUEIL-REGLAGES.md) §8 : appareil, SHA, navigateur,
état neuf et avancé. Mesures ponctuelles seulement ; une mesure indisponible est notée
« indisponible », jamais estimée.

| # | Mesure | Comment | App. |
|---|---|---|---|
| 34 | Démarrage (clic jusqu'à jouable) : froid et chaud | chronomètre ou onglet Performance | R |
| 35 | Fluidité mare, partie neuve puis avancée | FPS/frame time (devtools Performance), cadence visée 30 mobile / 60 PC | R |
| 36 | Modes 30/60/sans limite et économie | cadence change, **débit du jeu inchangé** | R |
| 37 | Mémoire après 10 min ; arrière-plan puis retour ; rotation | pas de croissance anormale, pas de plantage (surtout Safari iOS) | **R** |
| 38 | Température/batterie sur 15 min | noter si mesurable, sinon « indisponible » | **R** |

Aussi à mesurer par le ticket (recette V2) : lecture solde/revenu/action en 5 s, achat courant
en 1 geste, reprise en 30 s.

### 3.8 Lot de décembre (ajouté le 2026-12-14)

Ce que les tickets « en attente de recette » demandent en plus des lignes ci-dessus. La partie
indiquée est un code de `Logs/recette/`.

| # | Ticket | Scénario | Résultat attendu | Partie | App. |
|---|---|---|---|---|---|
| 39 | #31 | ligne et fiche d'espèce, deux tribus | niveau, mana/s, Améliorer ; Observer, Découvrir son histoire ; anneau Regard ; fiche gardée quand le volet change de taille | vie1-deux-tribus | R |
| 40 | #56 | cartes d'achat | temps estimé et cause de blocage ; abordable cohérent mare et panneaux ; Dédier sur sa vraie condition | vie1-prete-a-renaitre | E |
| 41 | #57 | ×10 et Max | prix total annoncé ; un seul retour | vie1-gour | E |
| 42 | #28, #41 | revisiter chaque étage (carte, fiche, flèches, molette, glisser) | fiche du lieu (magie, marque) ; voyage affiché sur sa destination | expedition-en-route | R |
| 43 | #29, #34 | trois cadrages, portrait | lieu ~50 % de l'écran ; largeurs acquises visibles ; rotation | vie1-gour | R |
| 44 | #30 | nager à travers l'ancien bord de la Noue | coutures invisibles ; seuils 3 / 8 / 13 | reveil-au-refuge | R |
| 45 | #20 | portrait sur petit téléphone | lisible ; son alevin reconnu dans la mare | aven-echos | R |
| 46 | #21, #22 | premiers gestes chronométrés | temps jusqu'à la première descente noté (hypothèse 3 min) | neuve | R |
| 47 | #44, #115 | l'œuf | acquis %, contenance avant / après, Rester toujours possible, bilan immédiat | vie1-prete-a-renaitre | E |
| 48 | #45 | Tes vies | historique après une renaissance | vie1-prete-a-renaitre | E |
| 49 | #43, #65 | retour d'expédition | retour chiffré avec rendement ; l'œuf avertit de l'annulation | expedition-en-route | E |
| 50 | #124 | reprise du contexte | même regard à la reprise ; le fond après renaissance ; regard revalidé après import | vie1-gour | R |
| 51 | #137 | fichier de partie | export puis import par fichier ; iPhone via Fichiers | — | R |
| 52 | #136 | sons d'interface | coupés par défaut ; discrets ; rafale limitée | — | R |
| 53 | #135 | PC, clavier | trois colonnes ; Tab, Entrée, Espace ; focus visible ; volet épinglé | — | E |
| 54 | #66 | accueil, pictogrammes | vraie mare ; coffre et accessibilité lisibles | — | E |
| 55 | #63 | corps de l'alevin | ventre, pendeloques, paliers, mare et portrait | aven-echos | E |
| 56 | #134 | éveils | runes, rubans, anneau, aura ; silhouette dorée reconnaissable | saumure | E |
| 57 | #131 | tribus III à VI | silhouettes, noms ; textes longs de l'Aven au seuil 25 | aven-echos | E |
| 58 | #85 | phénomènes | pluie, floraison, échos du récif, danse du Courant, lucioles ; mouvement réduit | aven-echos | E |
| 59 | #73, #74, #133 | refuge proposé | arche affaissée ; toucher l'arche ouvre sa fiche ; Lobé | refuge-propose | R |
| 60 | #74, #133 | bâtir le refuge | éclair de Sève ; arche tenue lisible ; Feuille puis Bossu | refuge-propose | R |
| 61 | #77, #99 | réveil au refuge | premier retour à la Noue ; échos des achats automatiques, poussière douce, « Ton chemin se refait seul » | reveil-au-refuge | E |
| 62 | #132 | récit des actes I à III | relu au Carnet, au « tu » | vie1-gour | E |

### 3.9 Lot économique du 14 décembre (build `b29ca6f`)

| # | Ticket | Scénario | Résultat attendu | Partie | App. |
|---|---|---|---|---|---|
| 63 | #162 | les quatre achats de la Noue | production seule ; 5 / 15 / 30 / 50 mana au premier rang, ×3 ensuite ; effet dit en captation ; élargissement 3 / 8 / 13 | vie1-deux-tribus | R |
| 64 | #116 | premier achat du Gour | payable dès qu'il s'ouvre | vie1-gour | E |
| 65 | #163 | techniques | Pelle et Geste 5 rangs, Approche 3 rangs à dix creux, plus de Patience | vie1-gour | E |
| 66 | #165 | Souffle | Apprendre à porter ×100 par rang ; Améliorer l'eau monte toutes les tribus | expedition-en-route | E |
| 67 | #115 | l'œuf au-delà de 90 % | « Rester n'élargit presque plus ta mare. », sans chiffre ni délai | vie1-prete-a-renaitre | E |
| 68 | #164 | galeries connues | les creux déjà ouverts se rouvrent seuls dès la vie 2 | reveil-au-refuge | E |
| 69 | #164 | retours seuls | seules les tribus accueillies reviennent ; le chemin connu ne rachète que le déjà acheté | reveil-au-refuge | E |
| 70 | #164 | pause des automatismes | rien ne se fait seul, demandes en attente, reprise sans rattrapage, gardée au rechargement | reveil-au-refuge | R |
| 71 | #164 | ancienne sauvegarde | import d'un code de `75b8d3c` sans erreur ; la file gardée avec les galeries | — | E |

### 3.10 Lot visuel du 14 décembre (arbitrages de l'auteur sur les prototypes, build à publier)

| # | Ticket | Scénario | Résultat attendu | Partie | App. |
|---|---|---|---|---|---|
| 72 | #141 | tribu en voyage | absente de la mare, son creux vide ; fiche d'espèce « en expédition » ; elle ne réagit à rien | expedition-en-route | E |
| 73 | #141 | départ | la troupe quitte sa bande par la gauche (~1 s) ; mouvement réduit : elle disparaît | — | R |
| 74 | #141 | retour | la troupe rentre en ralentissant, étincelles d'or pâle ; breloque et éclat en croix seulement avec une relique ; une seule fois ; mouvement réduit immobile | expedition-en-route | R |
| 75 | #164 | organisme des Connaissances | en tête de Héros ▸ Ce que tu sais, liste dessous ; cadrage rapproché au début ; Construction en bourgeon gris | aven-echos | E |
| 76 | #164 | toucher une ramification | sa prochaine pousse en pointillé ; retoucher la cache ; rien sur une branche finie ni sur Construction | aven-echos | R |
| 77 | #164 | apprendre une connaissance | elle pousse une fois (à l'ouverture de la fiche si apprise ailleurs) ; rien au rechargement ; mouvement réduit sans sortie | aven-echos | E |
| 78 | #140 | sortie de l'œuf | 4,4 s : tremblement, fêlure en trois temps, calotte, larve, silhouette de lumière brève, alevin ; un toucher la passe ; mouvement réduit : quatre images | vie1-prete-a-renaitre | R |
| 79 | #140 | au refuge | l'œuf sous l'arche, la caméra l'y suit, puis l'alevin nage à sa place (automatismes en pause, sinon les galeries l'emmènent plus bas) | refuge-realise | R |
| 80 | — | flèche « → » | les aperçus « avant → après » (Grandir, L'œuf, Monter ×10) sans carré | vie1-gour | E |
| 81 | #88 | observer les gerris-scribes | toucher un gerris à la surface : anneau de regard, aucune récolte, « Au Carnet : les gerris-scribes, observés de près. » une fois ; fiche complétée au Carnet ; gardé après renaissance et rechargement ; ensuite le toucher récolte normalement | neuve | R |

### 3.11 Refuge J3, ajustements du 16 décembre (arbitrage DA, PR #208 à #213)

| # | Ticket | Scénario | Résultat attendu | Partie | App. |
|---|---|---|---|---|---|
| 82 | #74, #133 | l'indice du refuge | Noue, creux du refuge, portrait, arche hors champ : au bord droit, une lueur dorée qui s'effiloche et quelques grains de Sève ; ni bouton ni flèche | refuge-propose | R |
| 83 | #74 | la découverte montrée | la caméra glisse vers l'arche (~1,6 s), s'y tient, revient ; une seule fois ; mouvement réduit : rien | refuge-propose | R |
| 84 | #74 | la première visite | glisser au doigt jusqu'à l'arche : l'indice s'éteint pour de bon, rechargement compris | refuge-propose | R |
| 85 | #74, #133 | arche affaissée et égarés | un pilier debout, la cassure lisible, une racine pendante, des débris ; égarés désaturés mais lisibles, contours clairs, plus grands qu'avant ; petit téléphone | refuge-propose | R |
| 86 | #74, #133 | arche tenue | racines tressées, pousses, reflets dorés de Sève, lumière intérieure douce ; égarés un peu recolorés, plus calmes ; le Bossu dans la voûte | refuge-realise | R |
| 87 | #140 | première éclosion au refuge | renaître : le trajet de l'alevin de l'arche à sa place dure ~2,5 s ; mouvement réduit : immédiat | refuge-realise | R |
| 88 | #140 | éclosions suivantes | renaître encore : le même trajet en ~1,5 s | reveil-au-refuge | R |

### 3.12 Stades visuels des tribus (option D, 17 décembre)

Provisoire : le stade suit le niveau de la tribu (II au niveau 10, III au 25, IV au 50). Seules la Noue, le Gour, l'Aven (hors Archers et Hachettes) et la Fosse ont leurs stades dessinés.

| # | Ticket | Scénario | Résultat attendu | Partie | App. |
|---|---|---|---|---|---|
| 89 | #131 | passer au stade II | la carte du vairon (niveau 5) dit « Production ×2 au niveau 10, et la tribu s’éveille » ; monter au 10 : la troupe mue et change de dessin (nageoires claires, points de magie dans l'eau), sans saut de position ni d'effectif ; la carte annonce ensuite « … et la tribu s’organise » | vie1-deux-tribus | R |
| 90 | #131 | stades III et IV côte à côte | vairon et loche au IV (queue-feuille, tresse dorée, rune), épinoche et chabot au III (treillis doré, lichen) ; lisibles sur le fond de la Noue, seuls puis en banc | vie1-prete-a-renaitre | R |
| 91 | #131 | tribus sans stades | Faille, Saumure, Archers et Hachettes gardent leur dessin du stade I au-delà du niveau 50, et leur carte ne promet aucun changement de dessin ; aucune image manquante | fond | E |
| 92 | #131 | la mue | monter la loche du niveau 9 au 10 : une seule mue (~1,4 s), une lueur d'or pâle du représentant au dernier poisson, une gerbe dorée au premier, puis le dessin du stade II ; un achat groupé qui franchit deux stades n'en fait qu'une ; mouvement réduit : le dessin change sans lueur | vie1-gour | R |

Une grille interactive de ces lignes (OK / KO / non testé, notes, codes à copier, rapport au
format §5) est générée depuis `outils/recette/grille.html`.

### 3.13 Cadrages et retour de la vue d'ensemble (18 décembre)

Correctifs #29/#34 : [détail et limites](CADRAGES-RETOUR-ENSEMBLE.md).
**Résultats de ces lignes : non testé.** Tester le commit de la PR, pas l'ancien build publié.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 93 | #34 | au fond de la Noue, portrait puis paysage, vue Lieu, pan vers le bas | dernière bande d'eau et rive à creuser visibles ; surface sans ciel vide si toute la coupe tient ; tout creusé : pas de marge de roche ajoutée | vie1-gour | R |
| 94 | #29 | pan et zoom manuel ; Ensemble puis Retour, immédiatement et après plusieurs images ; répéter depuis Héros détaché | mode, zoom et centre voulu restitués, suivi détaché préservé ; un menu et une rotation ne changent pas le souhait | vie1-gour | R |
| 95 | #34 | zoom maximal puis volet haut / taille UI maximale / paysage court | zoom entier limité par largeur et hauteur disponibles ; corps et bande lisibles si le cadre le permet ; pas de récolte traversante ; contrôler séparément tous les calques d'éveil | fond | R |

### 3.14 Territoires et bloc caméra après refonte (21 décembre)

[État du lot](REFONTE-MARE-EXPLORER.md). Résultats : **non testé** dans Unity et sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 96 | #32, #190 | Mare : choisir Noue/Gour, changer d'onglet, défiler, fermer/rouvrir, renaissance | sélecteur commun et contexte mémorisé ; aucun déplacement, paiement ou ancien territoire inaccessible ; onglets fins et navigation latérale conservés | vie1-gour | R |
| 97 | #29, #34, #55 | voyage actif et informations longues ; panneau Explorer ouvert aux quatre formats ; rotation, taille UI maximale | lieu/objectif/voyage se suivent ; bloc caméra sans chevauchement, contenu défilable jusqu'à chaque commande, au-dessus de Creuser/Dédier | expedition-en-route | R |
| 98 | #29, #41 | défiler le bloc, changer de cadrage, zoomer, visiter puis ouvrir la carte | aucun gain ni achat au glisser ; gestes sur l'eau inchangés ; carte/lieux/cavités et retour de contexte conservés ; clavier et focus visibles | aven-echos | R |

### 3.15 Explorer — composition validée le 21 décembre

[Intégration](EXPLORER-REFONTE.md). Résultats : **non testé** dans Unity et sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 99 | #41, #190 | première cavité découverte, mana suffisant/insuffisant, ouverture, retour et renaissance | lieu à plat ; cavité en tuile avant les détails ; prix/raison lisibles hors du bouton ; un débit exact, aucun second achat ; inconnue jamais montrée | vie1-gour | R |
| 100 | #41, #55 | ouvrir Explorer sur téléphone, PC et tablette ; déplier/replier, changer de format puis revenir | défaut replié sur téléphone, visible ailleurs ; choix explicite conservé pendant la séance ; liens de carte accessibles ; compact/étendu et gestes de miniature conservés | vie1-gour | R |
| 101 | #41, #55 | en-tête et sections aux cinq cadres de capture ; carte/liste, retour au fond/héros, liens de lieu | hiérarchie conforme à la composition validée, titres et prix en police pixel, action compacte ; focus visible, retour et sélection identiques ; aucun achat au toucher de carte/décor | aven-echos | R |

### 3.16 Carte — clavier et restitution du focus (21 décembre)

[Détail du correctif](EXPLORER-REFONTE.md#complément--clavier-de-la-carte). Résultats : **non testé** dans Unity et sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 102 | #41 | carte en liste : Tab jusqu'au lien Améliorations du Gour ; Entrée, pavé Entrée puis Espace sur trois ouvertures | focus visible et lien amené en vue ; Mare › Améliorations vise le Gour ; la rangée ne visite aucun creux ; caméra, héros et partie inchangés | vie1-gour | R |
| 103 | #41 | carte en coupe puis en liste : Espace, touches 1 à 5 ; fermer par Espace puis par Échap ; maintenir puis relâcher Espace | aucune action globale dans la carte ; sa touche de fermeture ne creuse pas dans la même image ; Échap ferme la carte ; après relâchement, les raccourcis de la mare reprennent | vie1-gour | R |
| 104 | #41 | ouvrir la carte depuis Explorer au clavier, fermer ; refaire sur PC et téléphone, puis changer de format pendant la carte | focus rendu à un accès visible et actif : origine si disponible, sinon Explorer dans la navigation PC ou le dock ; jamais dans le volet fermé | vie1-gour | R |

### 3.17 Miniatures — cache et textures (21 décembre)

[Détail du lot](EXPLORER-MINIATURES.md). Résultats : **non testé** dans Unity et sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 105 | #41 | déplier les miniatures ; changer de creux observé, déplacer le héros et faire grandir une troupe ; ouvrir un creux puis une cavité | repères et troupe actualisés, aucun décor figé ; terrain repeint aux ouvertures, y compris à hauteur identique ; dessin pixel inchangé | vie1-gour | R |
| 106 | #41 | répéter jeu → accueil → jeu, puis détacher/rattacher la miniature dans le test dédié ; profiler les textures | anciennes textures libérées, références de style retirées ; rattachement lisible ; aucune accumulation de textures Miniature après destruction des panneaux | vie1-gour | R |

### 3.18 Refonte de l'interface (18 au 21 décembre)

[Audit et avancement](da/travail/2026-12-18-audit-ui/README.md). Suites Unity vertes et captures de contrôle aux cinq formats ; **non testé** sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 107 | #55 | HUD aux cinq formats, partie avancée : solde, débit, Souffle, capacité | une seule ligne ; une seule notation à suffixes (k, M…), jamais « e+25 » ; solde et prix en police pixel, lisibles | fond | E |
| 108 | #135 | PC 1920×1080 puis 1366×768 : ouvrir chaque panneau, replier la colonne de gauche | panneau fixe à droite (424 px), mare au centre, navigation à gauche ; rien d'étiré ; la colonne repliée rend la place à la mare | vie1-gour | E |
| 109 | #55 | Survol, appui, focus au clavier (Tab), bouton indisponible : boutons, onglets, dock ; contraste élevé | six états distincts sur chaque composant ; jamais de texte blanc sur blanc ; focus visible ; le Souffle reste or quand on l'appuie | neuve | E |
| 110 | #55 | Panneaux Héros, L'œuf et Carnet ; un chapitre non lu | en-tête court au titre pixel ; tuiles sombres sur l'abysse ; « Grandir » et le Souffle en lignes d'achat ; ce qui est nouveau dans le cadre d'or | reveil-au-refuge | E |
| 111 | #66 | Accueil puis pause (roue ou Échap), portrait, paysage au doigt, PC | un seul menu dans le cadre de terre : la partie sur l'abysse, « Continuer », gestes secondaires par paires ; en paysage au doigt, réglages rapides à côté du menu | neuve | R |
| 112 | #24 | Revenir après 3 h puis 10 h ; « Voir le détail » ; Reprendre | carte centrée (900 px au plus au PC), le lieu et le bloc caméra en vue ; durée et gain sur l'abysse, gain en police pixel ; au-delà de 6 h, la ligne du plafond ; en paysage au doigt « Creuser plus bas » caché tant que la carte est là, revenu après Reprendre | vie1-deux-tribus | R |
| 113 | #59 | Acheter un cran, un bonus de lieu, une amélioration du Souffle ; achats rapides ; mouvement réduit | « −prix » monte du bouton et s'efface en ~0,6 s, avec le son d'achat ; il ne prend aucun clic ; en mouvement réduit, il s'efface sur place | vie1-gour | R |

### 3.19 Gestes sur les cartes (21 décembre)

[Détail du lot](EXPLORER-GESTES.md). Résultats : **non testé** dans Unity et sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 114 | #41 | miniature dépliée puis coupe : glisser horizontalement/verticalement, revenir au départ, relâcher ; toucher ensuite sans glisser | aucun choix au glisser, carte ouverte et volet conservé, caméra/héros/partie inchangés ; le toucher suivant visite toujours un creux ouvert | vie1-gour | R |
| 115 | #41 | deux doigts dans l'image puis un à l'extérieur ; annuler le toucher, défiler, tourner/redimensionner avant relâchement, détacher/rattacher dans le test dédié | aucun choix après pincement ou annulation, aucun clic périmé ; défilement utilisable ; nouvel appui sélectionnable une seule fois après la fin du geste | vie1-gour | R |

### 3.20 Le panneau Mare refait (21 décembre, test de l'auteur)

[Design](superpowers/specs/2026-12-21-panneau-mare-design.md). Suites Unity vertes et captures aux cinq formats ; **non testé** sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 116 | #56, #57 | Onglet Tribus : choisir ×1, ×5, ×10, Max, acheter, recharger la page | un seul bouton par tribu, qui suit le choix (« +N » et le prix du lot entier) ; ×5/×10 impayables : éteints avec le prix du lot ; Max sans mana : « +1 » éteint ; le choix survit au rechargement | vie1-gour | R |
| 117 | #31 | Onglet Tribus au Gour : la Noue et le Gour dans une seule liste ; toucher le nom d'une tribu | toutes les tribus atteintes à la suite, l'icône du lieu devant le nom, la jauge « niveau / prochain seuil » ; le détail (production, seuil, liens) s'ouvre et se ferme au toucher du nom ; une tribu de la Noue s'achète depuis le Gour | vie1-gour | E |
| 118 | #32 | Onglet Améliorations au Gour ; lien d'un lieu depuis la carte des profondeurs | les améliorations de la Noue puis du Gour à la suite, l'effet d'abord, « Nom · Lieu · rang » dessous (remplacé le 23 décembre : voir 122), nouveaux noms ; le détail s'ouvre au toucher ; un lien amène son lieu en vue ; aucune amélioration d'un lieu non atteint | vie1-gour | E |

### 3.21 Sans capacité de mana (22 décembre, décision de l'auteur)

[Design](superpowers/specs/2026-12-21-sans-contenance-et-souffle-design.md) §3.6, [mesure](RESULTATS.md) Finding 28. Suites Unity vertes et captures ; **non testé** sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 119 | — | Partie neuve puis vie 1 au Gour ; laisser tourner 20 min | aucune jauge de capacité dans la barre ; la fiche du héros n'a ni « Rester t'a gagné » ni tuile de capacité ; le mana monte sans plafond ; le premier creux du Gour coûte nettement plus que ceux de la Noue | vie1-gour | R |
| 120 | — | Vie 1 au mur (rester 20 min sans creuser), puis rentrer dans l'œuf ; jouer la vie 2 | l'objectif devient « La roche résiste : rentrer dans l'œuf » ; la vie 2 rejoint le palier record en quelques minutes puis avance de quelques paliers | vie1-prete-a-renaitre | E |
| 121 | — | Au fond : dédier deux fois à la pierre | le bouton montre le prix ; l'offrande ne prend que lui, le reste du mana reste ; la suivante coûte plus | fond | E |

### 3.22 Améliorations lisibles, Tout effacer, attente au mur (23 décembre)

PR #250 et #251, demandes de l'auteur du 23 décembre. **Ni compilé ni testé** à l'écriture de ces lignes : suites Unity, captures, puis appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 122 | #32 | Mare ▸ Améliorations au Gour ; acheter un rang de « Vase nourricière » | en tête, le gain réel du prochain rang : « +N mana/s (+x %) » pour un bonus de production, « Creuser : a » b » pour une réduction ; dessous « Vase nourricière · tribus de la Noue +10 %/rang · r/5 », le lieu toujours dit ; après l'achat, le mana/s de la barre a monté du chiffre annoncé ; « (+x %) » ne se coupe pas en fin de ligne, sur téléphone comme sur PC | vie1-gour | E |
| 123 | #163 | Héros ▸ Techniques | même rangée que les améliorations de lieu : « Creuser : a » b » (ou améliorer, accueillir, grandir) en tête, « Pelle de nacre · creuser −8 %/rang · r/5 » dessous ; au maximum, la portée en tête | vie1-gour | E |
| 124 | #165 | L'œuf ▸ boutique du Souffle | chaque carte dit ses chiffres : « Toutes les tribus +5 % par rang, additionné · en tout +x % », « Un toucher rapporte ×1,5 par rang, multiplié · en tout ×y » ; une carte de tribu « Cette tribu ×1,5 par rang, multiplié · en tout ×z » ; « Apprendre à porter » absente ; le chiffre « en tout » suit l'achat | refuge-realise | E |
| 125 | — | Première renaissance d'une partie neuve | le chapitre « Rentrer » commence par « Tu étais allé aussi loin que cette vie le pouvait. » (plus « Tu contenais plus que tu ne pouvais porter ») | vie1-prete-a-renaitre | E |
| 126 | #56 | Vie 1 au mur (rester 20 min sans creuser) ; ouvrir Tribus et Améliorations | sous un achat dont l'attente dépasse 20 min : « Manque … · environ … · l'œuf peut aussi t'accueillir » ; sous Creuser : « Long à réunir · l'œuf peut t'accueillir » ; un achat proche n'en dit rien ; aucune cause « plus que la mare ne peut contenir » nulle part | vie1-prete-a-renaitre | E |
| 127 | — | Réglages ▸ Sauvegarde : « Tout effacer », confirmer ; recharger la page | sous « Effacer la partie », la ligne « Tout effacer », confirmation en deux temps ; après : partie neuve, réglages par défaut (son, affichage), la mare vue comme au premier lancement ; après rechargement, rien de l'ancienne partie ne revient (ni partie, ni réglages, ni copie de secours proposée) | vie1-gour | R |
| 128 | — | « Effacer la partie » (l'ancien bouton) puis recharger | inchangé : partie neuve, réglages gardés, copie de l'ancienne partie à côté de la sauvegarde | vie1-gour | R |

### 3.23 Monde continu : le passage des loches (#190, étape 4f)

Tranche pilote de la Noue ([dossier 4d](etudes/2026-12-18-monde-continu-4d-arbitrages.md)). Prix 1 991 mana (×1, Q4 rendue le 23 décembre), achat unique ; ouvert, il propose une amélioration de la Noue, « Galeries des loches » (Q3 rendue le 23 décembre, chiffres à valider). Quatre parties dédiées, tirées du joueur simulé puis de la vraie transition du noyau. Résultats : **non testé** sur appareils.

| # | Ticket | Geste / état | Attendu | Partie | Mode |
|---|---|---|---|---|---|
| 129 | #190, #55 | ouvrir Explorer ; regarder la paroi droite du creux 3 ; toucher la fente | Explorer présent (il n'existe pas dans une partie neuve) ; tuile « Passage des loches · Découvert », la phrase des loches, prix 1 991 et ce qui manque, « Ouvrir » éteint ; dans la scène, une fente obstruée, sans cadenas ; le toucher n'offre aucun paiement ; Mare ▸ Améliorations : « Galeries des loches » verrouillée, « s'ouvre avec le passage des loches (Explorer) » | n4-decouvert | E |
| 130 | #190, #56 | Explorer ▸ Passage des loches ▸ « Ouvrir » | un débit de 1 991 mana exactement ; la tuile passe à « Ouvert » avec sa phrase, sans bouton ; la poche s'ouvre dans la scène ; production et Souffle inchangés ; dans Mare ▸ Améliorations, « Galeries des loches » devient achetable | n4-payable | E |
| 131 | #190 | double appui rapide sur « Ouvrir » ; refaire au clavier (Entrée puis Espace) | un seul débit, aucun second achat | n4-payable | R |
| 132 | #190, #50 | recharger la page ; puis rentrer dans l'œuf et renaître | après rechargement, toujours ouvert ; après la renaissance, Explorer reste, la tuile du passage a disparu, la poche est refermée, « Galeries des loches » absente de Mare ▸ Améliorations et ses rangs perdus | n4-ouvert | R |
| 134 | #190, #162 | Mare ▸ Améliorations ▸ « Galeries des loches », acheter les trois rangs | en tête « +N mana/s (+x %) », dessous « Galeries des loches · tribus de la Noue +25 %/rang · r/3 » ; la barre monte du chiffre annoncé ; la carte des profondeurs n'en fait pas un jalon de maîtrise | n4-ouvert | E |
| 133 | #190 | Explorer, puis creuser jusqu'au creux 3 | Explorer visible, aucune tuile ni poche dessinée tant que le creux 3 est fermé ; Creuser reste possible (aucune impasse) ; au creux 3 rouvert, « Découvert » revient, prix inchangé, à repayer | n4-hors-d-atteinte | E |

## 4. Après chaque correction

Rejouer EditMode et PlayMode complets, le script gabarit, puis seulement les lignes de §3
touchées. Un échec bloquant non résolu interdit la mise en ligne.

## 5. Modèle de rapport de recette

Copier dans le ticket #53 (ou un commentaire), un rapport par session d'appareil.

```
Recette WebGL — <date>
Commit / build : <SHA complet> (version.json : oui/non identique)   URL : <...>
Appareil : <modèle, OS>   Navigateur : <nom, version>   Réel / émulé : <...>
Partie utilisée : <neuve / avancée / import, isolée de la partie personnelle>

Suites automatisées
- EditMode : <passés/ignorés/échecs>   PlayMode : <...>   Gabarit node : <.../...>
- Captures : <dossier ou lien>   Ignorés et motif : <liste>

Matrice (n° de §3 : OK / KO / non testé, remarque, lien d'anomalie)
 1: ...   2: ...   ...

Mesures (§3.7) : démarrage froid/chaud, FPS, mémoire — ou « indisponible »
Anomalies ouvertes : #<n> <titre> (bloquante oui/non)
Non testé (et pourquoi) : <liste>
Décision : prêt / pas prêt
```
