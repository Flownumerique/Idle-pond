# UI/UX V2 — arbitrages et propositions en attente

Ce journal suit le [guide UI/UX V2](UI-UX-V2.md). Il distingue trois choses : ce qui est
appliqué, ce qui est seulement proposé et attend l'auteur ou le Codex, et ce qui contredit un
acquis et doit être tranché. Rien ici ne modifie une constante, une partie de référence ou un
texte canonique.

## Appliqué (ticket #55)

- **Séparateur décimal français.** Tout ce que l'écran écrit passe par `Format.Chiffres`,
  l'invariante avec une virgule : « 1,25 M », « 0,3 mana/s », « 1,50e+6 ». Les trois notations
  (suffixes, scientifique, ingénieur) restent disponibles, et leurs arrondis sont inchangés : un
  coût est arrondi vers le haut, un gain vers le bas. Les sauvegardes, relevés et `version.json`
  gardent le point. Les tests ont été mis à jour, et l'un d'eux vérifie la virgule sous `fr-FR`
  comme sous `en-US`.
- **HUD.**
  - On y lit le solde (dominant), le débit effectif par seconde et, nouveau, le gain d'un
    toucher (« +0,1 par toucher »).
  - L'étiquette du lieu dit le lieu et la profondeur **observés**, et non plus le fond atteint
    (§4 : « la profondeur observée n'est pas le maximum atteint »).
  - La jauge de contenance est nommée (#23).
  - Le Souffle et le gain de renaissance n'apparaissent qu'avec leur révélation.

## Validé par l'auteur, non appliqué au code : noms de navigation (2026-12-08)

Le Codex v1.6 et le guide §3 font foi : **Héros / Tribus / Explorer / Carnet / L'œuf** ; **Menu** en jeu et **Succès** dans le Carnet. Réglages inchangé. Les libellés anciens (Toi, Espèces, Bibliothèque, Pause) décrivent l'implémentation actuelle ou les anciennes maquettes, pas la cible. Débloquer a déjà quitté le dock ; Explorer doit regrouper les accès carte/lieux/améliorations sans rétablir l'ancien écran lourd.

- Héros est un titre d'écran ; l'adresse narrative « toi » et les stades du héros sont conservés.
- Les noms propres, les verbes d'achat, les mots morts et les règles de révélation restent inchangés. Les sous-sections « Ton corps », « Tes acquis », « Savoir », etc., et les verbes Rallier/Améliorer n'ont pas fait l'objet de la sélection explicite : arbitrage distinct si nécessaire. Ne pas modifier le lexique des marques, des techniques ou des achats au passage.
- Centraliser les nouveaux textes dans `Textes.Ecran`, vérifier libellés, titres, retours, raccourcis et accessibilité ; pas de renommage des identifiants ni sauvegardes. Préserver #23, accès contextuels et conditions actuelles. La disposition mobile/PC, la nouvelle entrée Explorer et sa règle de révélation sont à préciser par la revue de navigation globale, pas des seuils décidés ici.

## À trancher : la production par espèce toujours chiffrée

- **Ce que dit le canon.**
  - Noyau v1.0 : le nœud Entretien n° 3 porte le verbe `lecture_debits`.
  - Décision du 2026-11-14 (RESULTATS, ROADMAP) : sans « Compter les siens », les débits par
    espèce ne se lisent pas, et l'écran montre une part sans chiffre.
- **Ce qui est livré.** Depuis #31 (PR #54), chaque carte d'espèce affiche sa production
  chiffrée (`Mare.cs`). « Compter les siens » n'ouvre plus que la table de captation.
- **Le conflit.** Le verbe `lecture_debits` perd une partie de son effet visible : il ne garde
  que la décomposition, ce qui est déjà ce que le guide demande de préserver (UI-UX-V2-ESPECES).
- **Décision attendue.**
  - Option a : confirmer #31, et amender la description du nœud en « lire le détail de
    captation ».
  - Option b : revenir à la part sans chiffre tant que le nœud n'est pas appris.
- **Comportement actuel.** Celui de #31 est conservé tel quel en attendant. Le code n'est pas
  modifié.

## L'œuf (ticket #58)

- **Appliqué.**
  - Deux pages : « Préparer la renaissance » et « Dépenser le Souffle » (`PagesDeLOeuf`).
    Les deux panneaux d'avant sont gardés tels quels, achats groupés compris (Tout améliorer).
  - Les améliorations sont rangées selon leur **portée au noyau** : toute la mare, une espèce
    à la fois, ton toucher, ton séjour, tes reliques.
  - Chaque carte dit l'effet réel d'un rang de plus, avant » après. Il est lu sur une copie de
    la partie par le réducteur, et rien n'est affiché au maximum ni quand l'effet ne se voit
    pas encore.
- **Proposé, non appliqué.** Les familles du guide (captation / croissance / exploration /
  héritage) attendent la validation du noyau. Le rangement par portée n'invente ni bonus ni
  famille.

## Retours : inventaire et intensités (ticket #59)

Inventaire de ce qui existe déjà. Rien n'est refait.

| Événement | Intensité | Son (`Sons`) | Vibration (`Vibrations`) | Gerbe (`Gerbes`) |
|---|---|---|---|---|
| Toucher la mare | courant | toucher, hauteur variée | 12 ms | onde |
| Creux ordinaire | courant | roche | — | roche qui cède |
| Première brasse (#22) | seuil | roche | — | roche qui cède, plongée suivie par la caméra |
| Achat (cran, bonus, amélioration) | courant | — | — | — (confirmation dans la carte, #25) |
| Eau troublée, contenance pleine, descente bloquée/rouverte | courant | trouble (eau troublée seule) | — | vase (eau troublée seule) |
| Seuil d'espèce | seuil | seuil | 25 ms | couronne d'or |
| Tribu ralliée | seuil | ralliement | 40 ms | éclair d'eau claire |
| Héros grandi, nœud appris, succès, offrande | seuil | — | — | — (annonces) |
| Percée vers un lieu | exceptionnel | percée | 60 ms | percée contre la membrane |
| Renaissance | exceptionnel | renaissance | 90 ms | — (éclosion, #44) |

- **Appliqué.**
  - La table `IntensitesDeRetour` est la référence.
  - Des tests vérifient qu'un retour courant ne vibre jamais, qu'un retour exceptionnel sonne
    et vibre, et qu'un retour plus fort ne vibre jamais moins qu'un plus faible.
  - Le mouvement réduit, les volumes et la file d'annonces (#25) ne changent pas.
- **À faire avec l'art et le son.** Le retour de seuil propre à chaque peuple (vague du Chœur,
  nid de la Garde…) et le changement visuel du lieu synchronisé à l'achat. Ces nouveaux
  éléments de DA doivent suivre la Bible et être validés (#30, #42, #44). Aucun effet générique
  n'a été ajouté en attendant.

## Revue des compléments du 2026-12-08

Les tickets ont reçu un « Complément UI/UX V2 », et certains une « Revue Espèces — fantasy ».
Voici ce qui est traité dans le code, et ce qui attend l'art, l'auteur ou un appareil réel.
Rien de cela n'a encore été compilé ni joué dans Unity.

| Ticket | Traité dans le code | En attente |
|---|---|---|
| #22 | La première brasse est un retour de seuil (`IntensitesDeRetour`). La plongée, la caméra et l'anti-double-achat de #54 sont gardés. | Validation sur un build. |
| #26 | Chaque tiroir retrouve sa position de défilement ; un lien explicite repart du haut. | Volet compact/intermédiaire/étendu, vraie disposition PC en paysage, tests de rotation sur appareil. |
| #27 | Virgule décimale, raisons d'indisponibilité lisibles sans survol (#56). | Contraste et glyphes à vérifier en jeu. |
| #28 #29 #34 | La profondeur observée est distinguée du fond atteint (HUD) ; la navigation de #54 est réutilisée. | Pan horizontal et trois cadrages : ils dépendent des habitats élargis (#30). |
| #31 | Arbitrage « Compter les siens » consigné ci-dessus. | Fiche complète de la tribu (sprite, magie, histoire) : contenu canonique à fournir. |
| #32 #41 | La carte dit la maîtrise, les bonus à prendre ou la maîtrise qui ouvre le prochain, avec un lien vers les bonus du lieu. | Onglet Explorer (nom validé, intégration à réaliser) ; aperçu visuel avant/après, qui attend #30. |
| #35 | Filtres Toutes / Lieu actuel / Disponibles, lieux repliables, défilement gardé. | Vue compacte/détaillée mémorisée ; le tri par production attend l'arbitrage de #31. |
| #40 | L'objectif dit le prix du prochain pas, à côté de sa jauge. | — |
| #44 | Préparer la renaissance est séparé du Souffle (#58). | Animation d'éclosion (art). |
| #55 #56 #58 #59 | Voir les sections plus haut. | Retours propres à chaque peuple (art). |
| #30 #42 | — | Art et validation par l'auteur (habitats, signatures des six peuples). |
| #46 | Contemplation et affichage minimal, depuis la pause ; Échap ou « Revenir » en sortent ; raccourcis coupés, annonces suspendues ; jamais au lancement. | Pan dans un habitat étendu (#30) ; essais sur tablette et en rotation. |
| #47 | Section repliable « D’où viennent tes chiffres » dans la fiche : toucher et capacité terme à terme, avec leur source, lus sur le noyau ; seulement avec « Compter les siens ». | Coûts et absence ; observatoire complet (#57). |
| #43 | Widget du voyage en cours sous l’objectif (tribu, lieu, temps, part faite), qui ouvre la fiche de la tribu ; retour par les annonces et le bilan existants. | Animation discrète du retour (art). |
| #45 | « Tes vies » dans la fiche : vies relevées à la renaissance (durée, profondeur, débit au plus fort, Souffle), la vie en cours à côté ; vieilles parties « sans relevé ». Schéma de sauvegarde inchangé. | Espèces rencontrées et mana cumulé : non relevés par le noyau, à décider avant d’ajouter un champ. Accès depuis le Carnet (#39). |
| #39 | La Bibliothèque s’ouvre sur un sommaire de cinq rayons (Récit, Tribus, Faune et flore, Reliques, Succès) ; chacun s’ouvre seul, avec un retour, et reste choisi d’une ouverture à l’autre ; l’annonce d’un chapitre (#25) mène au Récit. Comptes seulement sur Récit (chapitres, à lire), Reliques et Succès : tribus et faune n’en ont pas, un total trahirait ce qui reste. | Accès aux vies (#45) depuis le Carnet (nom validé, accès facultatif P2). |
| #57 | Le lot au seuil dit quand le mana l’arrête avant le seuil. Comparaison repliée sous les filtres d’Espèces : tribus accueillies seulement, prix du prochain niveau, gain marginal (le réducteur sur une copie), part de la production (avec « Compter les siens »), amortissement brut, distance au seuil ; six tris, sans réordonner la liste ni désigner un meilleur achat ; hypothèses dites en dessous. ×1 et lot au seuil inchangés. Décision de l’auteur (9 décembre 2026) : ×10 et Max s’ajoutent, dans le détail de la tribu, sous « jusqu’au prochain bonus ». ×10 achète dix niveaux ou rien (impayable : prix des dix et raison habituelle) ; Max autant que le mana en paie (aucun payable : prix d’un niveau). Niveau visé et prix entier lus avant d’acheter (`Economie.LotDeNiveauxExact`, `LotMaximalDeNiveaux`), achat en un acte du réducteur (`AmeliorerDe`, `AmeliorerAuMaximum` : `Ameliorer`, répété). Aucun sélecteur mémorisé, aucune sauvegarde ni constante touchée ; le noyau n’a pas de niveau maximal. | Accès depuis Toi, et observatoire complet (coûts, contenance qui déborde). |
| #51 #52 #53 | — | Appareils réels, recette. |
| #41 #32 (revue Exploration) | Le lien « Bonus du lieu » de la carte vise le lieu de sa rangée : « Lieux » s'ouvre sur sa carte, qui se signale ; rien n'est acheté. | Fiche de lieu complète, coupe illustrée (#30). |
| #58 (revue Renaissance) | Aperçu de « Tout améliorer » : rangs avant → après, Souffle dépensé et restant, par le réducteur sur l'état courant ; confirmer revalide, annuler ne dépense rien ; une tribu jamais approchée n'est pas nommée. Algorithme inchangé. | Nommer ou masquer les tribus futures dans la liste complète des améliorations ciblées (arbitrage de la revue). |
| #44 #58 (revue Renaissance) | Le tiroir de la renaissance montre la réserve d'avant et d'après, distinctes du gain prévu ; un gain nul s'explique sans bloquer ; le conseil ne dit plus que l'attente fait monter le Souffle (le gain suit le pic de la vie, `GainDeSoufflePrevu`). | Prochain pic nécessaire (P2), bilan court après le renouveau, sélection visuelle des reliques. |
| #39 #25 (revue Carnet) | Récit : sommaire chronologique par acte, dernier chapitre en avant, lecteur avec précédent/suivant parmi les seuls ouverts ; un chapitre est lu à son ouverture dans le lecteur, plus à la fermeture de la Bibliothèque ; l'annonce ouvre ce chapitre. Vitrine : plus de total ni de rangée pour un lieu jamais atteint, compte des seules trouvées, état tenue/trouvée (seule la tenue agit), tribus inconnues non nommées, la vitrine suit les reliques tenues. | Illustrations de chapitres et thème papier ; fiches de tribus et faune enrichies ; accomplissements illustrés ; persistance des non-lus entre séances (à décider). |
| #43 (revue Expéditions) | Le retour porte, mesurés à l'instant de l'arrivée, le mana crédité, ce qui a débordé la contenance et si la relique est une première découverte ; l'annonce et le bilan d'absence les disent (« Une première. » / « Retrouvée. », « +N mana. », « N n'ont pas tenu… »). Aucune règle changée ; les annonces anciennes se lisent encore. | Rendement variable 95–125 % : étude chiffrée livrée ([etudes/RENDEMENT-EXPEDITIONS.md](etudes/RENDEMENT-EXPEDITIONS.md)), arbitrage de la distribution, de l’espérance et du tirage avant tout changement du noyau ; centre des expéditions et préparation à double entrée. |
| #63 | Phase A : cartographie des effets existants et quatre associations corporelles proposées ([UI-UX-V2-CORPS-PHASE-A.md](UI-UX-V2-CORPS-PHASE-A.md)). Aucun code, aucun changement de noyau. | Validation des associations ; phase B non engagée. |
| #61 | Lecteur Aseprite (`outils/da/aseprite.py`, testé contre l’inventaire), copies de travail recadrées et planches d’échelle, de fonds et de cadrages dans `docs/da/travail/2026-12-08/` ; sources intactes ; constats d’échelle, de contraste et de silhouette. Rien sous Assets. Grenouille dorée redessinée au cadre de la grenouille-chantre (`outils/da/derives.py`). | Droits et rôles validés en provisoire ; planche de la grenouille dorée à valider, puis import et choix de son apparition. |
| #66 (revue Accueil et réglages) | Réglages en six catégories (Son et vibrations, Affichage et performances, Expérience de jeu, Accessibilité, Sauvegarde et données, À propos) : sommaire en liste titre/description, page avec retour, catégorie gardée pendant la séance ; la taille de l'interface n'est plus que dans Accessibilité, avec un aperçu à valeurs d'exemple déclarées ; Rétablir les réglages au sommaire, sans toucher la partie. Sauvegarde et données : état du suivi, « Sauvegarder maintenant » sur le chemin de la sauvegarde périodique (refusé tant qu'une confirmation du navigateur est attendue), stockage sur l'appareil expliqué, code de partie, puis Effacer la partie seul dans un cadre « Recommencer ». À propos : identité du build et SHA complet sélectionnable (#48), relevé envoyé seulement sur demande, contenu dit. « Copié. » n'est dit que si le presse-papiers relu le confirme (jamais dans un navigateur) ; sinon le champ du code invite à le sélectionner (#50). Accueil : plus de Nouvelle partie à côté de Continuer (accès discret Sauvegarde et données), vie dite après une renaissance, sauvegarde illisible dite comme telle (Commencer, sans résumé à zéro), reprise d'une copie de secours dite. Menu : état de sauvegarde réel, réglages rapides avec état écrit (« Son coupé : Oui »). Aucun schéma, constante ni noyau changé. | Appellations de navigation (lexique) ; préambule (#21/#22) ; export/import fichier et profils de performances (P2, après #52) ; crédits et licences (#61) ; chargement WebGL (#49) ; recette Unity et appareils (#53). |
| #66 §4 §5 (aide et bilan) | Aide courte relisible dans Expérience de jeu (quatre phrases sur les premiers gestes : toucher, espèces accueillies qui produisent même loin, creuser, la roue), sans rejouer le guidage ni rien réinitialiser. Bilan d'absence : le plafond (« Tu es resté loin… ; au-delà… ») passe en avant, hors du détail replié, pour ne pas confondre durée créditée et durée réelle ; un lien « Lire dans la Bibliothèque » paraît seulement si un succès, une relique d'exploit ou une relique d'expédition est tombé. | Préambule narratif (#21/#22) : à décider s'il faut autre chose que l'annonce du premier chapitre ; liens vers une fiche ou un chapitre précis. |
| #66 §6 #26 (Échap/Retour) | Dans un tiroir à pages, Échap (et Retour sur Android) remonte d'abord d'une page — chapitre → récit, rayon → sommaire de la Bibliothèque, catégorie → sommaire des réglages — puis ferme le tiroir (ou rend la pause) comme avant. Décision pure dans `Raccourcis.Echap`. | Focus clavier visible entre éléments (Tab) : non engagé, à voir avec #51. |
| #50 #66 §9 (import) | L'import d'un code se fait en deux temps : « Lire ce code » l'analyse sans rien écrire (même lecteur que l'import, `Partie.Examiner`) et montre ce qu'il contient (lieu le plus bas, vie, mana) ; seul « Remplacer ma partie », à confirmer, écrit — avec la copie locale déjà gardée avant import. Annuler, refermer le tiroir ou modifier le code efface l'examen ; un code refusé ne propose rien. Le texte invite à copier d'abord le code de la partie actuelle. | Import et export par fichier (P2, à étudier). |
| #49 #66 §3 (chargement) | Gabarit WebGL : titre et sous-titre de l'accueil, « La mare s'éveille doucement… » pendant la progression réelle (aucun délai ni pourcentage inventé) ; les messages ne promettent plus une sauvegarde intacte, ils disent que réessayer n'efface rien ; la perte du contexte WebGL en cours de jeu se dit, avec Réessayer (rechargement, une seule instance) ; à l'échec, l'identité du build lue dans `version.json` (#48), ou « version inconnue ». Police Nunito si présente, sinon celle du système (aucune police embarquée). Vérifié par `node outils/test_gabarit_webgl.js` (18 vérifications, Chromium). | Safari et mobile réels, coupure puis rétablissement réseau, cold/warm sur build (#53) ; diagnostic du stockage (quota, navigation privée) non engagé. |
| #46 #66 §6 (cadrage à la demande) | En contemplation et en affichage minimal, un bouton discret « Cadrer » (en bas à gauche, dès deux profondeurs ouvertes) rend les seuls gestes de la visite (#28/#29 : plus haut, plus bas, au fond, vue d'ensemble, carte) ; « Masquer le cadrage » les range, revenir en vue normale aussi. Caméra seule : aucun achat ni bouton de jeu ne revient. | Pan borné dans l'habitat étendu après #30 (art). |
| #55 #66 (réglages rapides) | Les réglages rapides du menu portent un pictogramme en données (haut-parleur, pile, vibreur — grilles 12×12 comme le dock) en plus de leur état écrit ; le pictogramme suit la couleur du libellé. | Pictogrammes des six catégories du sommaire, si souhaité. |
| Navigation (Codex v1.6, UI-UX-V2-NAVIGATION) — lot 1 | Libellés à l'écran : Héros, Tribus, Explorer, Carnet, L'œuf, Menu (ex-Pause) ; « ‹ Carnet » et « Lire dans le Carnet » remplacent Bibliothèque côté interface. Dock à cinq entrées dans l'ordre validé ; Explorer ouvre le tiroir historique `Debloquer` et, en tête, « Voir la carte des profondeurs » (dès deux profondeurs : le volet se ferme, la mare passe en vue d'ensemble, la carte s'y pose — caméra seule). Raccourcis 1–5 dans l'ordre du dock (4 = Carnet, 5 = L'œuf : inversés par rapport à avant). Identifiants internes, noms d'éléments et sauvegardes inchangés. **Révélation d'Explorer** : `PaliersOuverts > 1` OU un bonus acheté OU un bonus payable (`Debloquer.Achetables`). Vérification contre le noyau : la seconde moitié est exactement l'ancienne règle de Débloquer, donc rien de révélé ne disparaît ; la première ajoute la première descente, ce qui révèle Explorer en même temps que le Carnet (même condition de second creux). Conflit noté : la charge de mana de départ peut déjà payer le premier bonus de la Noue (« noue-vase »), donc Explorer peut paraître dès les premières secondes d'une partie neuve, avant toute descente ; c'est le comportement de l'ancienne règle, conservé. Si l'auteur veut Explorer strictement après la première descente, retirer la clause `Achetables` (une ligne, `Revelation.ExplorerUtile`). Après une renaissance, tout reste montré (inchangé). | Clause `Achetables` à garder ou non (voir conflit). |
| Navigation (#46) — lot 2, trois cadrages | Trois cadrages indépendants des menus, en puces sous la visite : « De près » (le héros, k entier toujours plus grand que celui du lieu, sa bande entière, centré sur l'alevin sans sortir du décor), « Le lieu » (vue principale, par défaut, inchangée) et « Ensemble » (dès deux profondeurs, comme avant). « De près » et « Le lieu » sont offerts dès la première profondeur ; « Cadrer » (contemplation, affichage minimal) aussi. Visiter une autre bande repasse au lieu ; la vue de près ignore la visite. Caméra seule, aucun état sauvegardé ; le mode reste celui choisi tant que la scène vit. | Seuils exacts (120 × 92 px de monde visés) à ajuster sur appareil ; la puce visible dès l'ouverture peut se discuter avec le guidage des premiers gestes. |
| Navigation (#26) — lot 3, volet et colonnes | Volet de gestion à trois hauteurs au téléphone en portrait (compact 34 %, intermédiaire 58 % = l'ancien volet, étendu 80 %) ; en paysage (tablette, téléphone couché, PC) les mêmes en largeur (34 %, 46 %, 60 %). On choisit par la poignée (glisser : la plus proche au lâcher ; toucher la tête : la suivante) ou par deux boutons explicites (Réduire, Agrandir). La mare se range dans ce qui reste et reste jouable ; chaque tiroir s'ouvre à sa hauteur (Héros, Tribus, Explorer, Carnet à l'intermédiaire ; L'œuf étendu, NAVIGATION §2) puis garde, tiroir par tiroir, celle choisie le temps de la session, à travers les changements d'orientation. Au PC en paysage : trois colonnes — la navigation (dock en colonne à gauche, sur toute la hauteur), la mare, le volet — ; le volet s'épingle (les fermetures voulues — croix, onglet actif, Échap — le ferment toujours, conformément à NAVIGATION §5 ; une interruption — Menu, vue réduite — le range et il revient ensuite au même tiroir) et se replie en bande (sa tête seule, la mare reprend la place). Rien n'est sauvegardé. | Parts et seuils à régler sur appareil ; mémoriser la hauteur entre deux sessions (réglage) si souhaité ; captures Unity à faire en portrait, paysage, tablette et PC. |
| #21 #22 — lot 4, préambule et premiers gestes | Préambule : à la toute première entrée par l'accueil d'une première partie, le premier chapitre du récit (« La première heure », ouvert à la naissance) se lit en grand, à la place de son annonce, une seule fois. Aucun texte neuf hors du bouton « Entrer dans la mare » ; passable d'un toucher n'importe où, d'Échap ou d'Entrée ; relisible au Carnet. Jamais rejoué : partie reprise, renaissance, retour d'absence. Guidage dans la mare : nouvelle étape « Toucher » avant le premier compagnon — une onde douce autour de l'alevin toutes les 4 s (corrige l'arbitrage #21 « l'onde du toucher suffit ») ; l'objectif #40 reste visible pendant cette étape (il dit déjà le premier compagnon), puis se tait pendant l'observation et la pente comme avant, et reprend après la première descente. Réglage « Indications » respecté. | Rythme de l'onde et lisibilité à vérifier sur appareil ; « Recommencer » depuis les réglages rouvre une première partie, donc le préambule — voulu. |
| #65 #43 — aperçu avant départ | Sous chaque bouton de départ, une ligne : « {promis} au retour, au lieu de {production sur la durée} en restant ». Les deux montants viennent du noyau (`Expeditions.ManaPromis`, `Economie.ProductionDeLEspece` × durée) ; aucun pourcentage ni « +20 % » affiché. Le retour dit déjà crédit et surplus. Quand la distribution sera arbitrée, le premier montant deviendra la fourchette (0,95 B–1,25 B) et le rendement exact se dira au retour. | Arbitrage de la distribution (#65). |
| #47 — production effective | « D'où viennent tes chiffres » (savoir « Compter les siens ») gagne un troisième bloc, Mana par seconde : la phrase « le héros ne produit rien lui-même », la ligne du multiplicateur global du héros (`Economie.DetailDuHeros`), la production effective de toute la mare (`ProductionTotaleParSeconde`) et, capacité pleine, ce qui se perd. Lignes du noyau, aucun calcul ajouté. | Coûts et absence détaillés : seulement si le noyau en expose le détail ; intitulés des sous-sections à arbitrer (Terminologie 2026-12-08). |
| #20 — portrait du héros | Le portrait de la fiche reprend toute l'apparence de la mare sur une seule toile de pixels : corps du stade (teinté comme dans la scène), marques, et l'éveil — runes, voile, anneau, aura — dans l'ordre de rendu de la scène. Avec le voile ou plus (éveil II), la toile déborde du corps de la marge d'éveil comme dans la mare ; sans, elle est le corps seul, pour qu'il reste grand. Il nage (6 images/s, voile 3 images/s), immobile en mouvement réduit. Les étoiles qui tournent sur l'anneau ne sont pas reprises. | Étoiles de l'éveil III dans le portrait ; grand portrait (taille de la vignette) à arbitrer avec la fiche Héros. |
| #56 — Grandir : niveau visé et effet sur la mare | La carte Grandir dit le niveau visé (« Niveau N → N+1 ») et, quand il existe, ce que grandir ajoute à toute la mare (« +X par seconde pour toute la mare »), en plus du gain par toucher déjà affiché. Les deux montants viennent du noyau (`Economie.ValeurDuToucher`, `ProductionTotaleParSeconde`) sur un état hypothétique ; rien n'est dépensé, aucun pourcentage. | Effet affiché nul tant que la mare ne produit rien : la ligne se tait. |
| #58 (revue Renaissance) — préparer | Dans la garde des reliques, chaque relique tenue dit son effet réel sous son nom (`Format.EffetDeRelique`, celui de la vitrine), sans détour par le Carnet. Tant qu'on peut en choisir encore, une ligne avertit « Encore N à choisir. Celles que tu ne choisis pas restent ici. » ; elle ne bloque rien. « Tu laisses » nomme l'expédition en cours, qui ne rapportera rien, seulement quand il y en a une (le noyau l'efface déjà à la renaissance). | Portrait des reliques dans la garde (art) ; bilan court après le renouveau (#44/#59). |
| #20 — portrait central et étoiles | Revue auteur du 2026-12-09 : le portrait reprend aussi les étoiles de l'éveil III, sur la même ellipse et à la même vitesse que dans la mare, immobiles à leur départ en mouvement réduit ; il ne déborde jamais de la toile d'éveil (corps + marge), donc rien n'est coupé. Dessiné, il devient le centre de la fiche Héros : sur toute la largeur (300 px, 260 px sur PC), le nom dessous ; sans dessin, la petite vignette et l'icône restent. Prépare #63. | Taille sur petit mobile à vérifier sur capture. |
| #56 — Grandir, revue auteur 2026-12-09 | La carte sépare : niveau actuel → visé ; par toucher, avant → après (`ValeurDuToucher`) ; ce que captent les tribus, avant → après par seconde (`ProductionTotaleParSeconde`), suivi de « Toi, tu ne produis rien : ta taille multiplie ce que captent tes tribus. » ; le prix sur le bouton, avec sa disponibilité ; « À ce niveau, ton corps change. » seulement quand le niveau suivant franchit un seuil de stade de la mare (`Gabarits.SEUILS_DE_STADE`). Le pourcentage cumulé du héros reste. Remplace la ligne « +X par seconde pour toute la mare » de la veille. | Nommer la forme suivante (larve, alevin…) : attend le canon des stades. |
| #58 — Dépenser le Souffle, décision auteur 2026-12-09 | Quatre cartes principales, dans l'ordre : Améliorer l'eau, Prendre plus fort, Apprendre à porter, Garder ce qu'on rapporte ; puis une entrée « Les tribus, une à une » vers un sous-écran (retour « ‹ Les quatre améliorations »), un groupe par lieu dans l'ordre des lieux. Chaque carte dit son rang (« rang r / max » seulement s'il y a un plafond réel, sinon « rang r »), sa portée, son prix en Souffle avec la disponibilité, et son effet réel avant » après par le noyau. Une tribu pas ralliée dit son effet de fond exact (×a » ×b sur ce qu'elle capte, `MultiplicateurDAmelioration`) ; l'eau sans rien qui capte le dit aussi. | Familles du guide (captation / croissance…) toujours non retenues ; illustrations des quatre cartes (art). |
| #58 — tribus inconnues, décision auteur 2026-12-09 | `VueDesTribus` reprend les règles du Carnet : ralliée dans cette vie (nommée, « son rang agit ») ; connue d'une vie d'avant (succès de seuil 10) mais pas ralliée (nommée, « pas encore ralliée dans cette vie : son rang l'attend ») ; aperçue, son lieu atteint (anonyme : « Une tribu aperçue de la Noue ») ; inconnue (aucune carte, et le titre d'un lieu sans carte visible est caché). Aucun compteur. Le noyau garde tous ses achats ; « Tout améliorer » n'est pas modifié. | — |
| Aperçu de « Tout améliorer » complété | Chaque ligne : nom (selon `VueDesTribus`), rangs avant → après, son coût exact (somme rang par rang de `CoutDAmelioration`), son effet avant » après ; puis l'effet sur toute la mare, la dépense totale et le Souffle restant. Simulation par `Reducteur.AcheterToutesLesAmeliorations` sur l'état, rien dépensé avant confirmation, revalidation à la confirmation. Les tribus inconnues tiennent en une seule ligne « Des tribus pas encore rencontrées » avec leur seul coût, sans rang, effet ni nombre. | **Incompatibilité documentée** : comme l'algorithme du noyau achète aussi les tribus inconnues (le moins cher d'abord), une part du Souffle peut partir vers elles sans que le joueur voie quoi ; l'aperçu le rend visible par cette ligne et son coût. Changer l'algorithme (ne viser que les tribus connues) est une décision d'économie, non prise. |
| NAVIGATION §5 — Échap hiérarchique dans l'œuf | Échap / Retour remontent d'un cran dans la page de l'œuf à l'écran avant de fermer le volet : sur « Préparer la renaissance », la confirmation « Rentrer / Rester » s'annule (Rester) ; sur « Dépenser le Souffle », l'aperçu de « Tout améliorer » s'annule, puis le sous-écran des tribus rend les quatre cartes. Un recul ne confirme ni ne dépense jamais ; un cran d'une page cachée ne retient pas Échap. Même mécanisme que le Carnet et les Réglages (`SousPageOuverte`, `RemonterDansLeTiroir`). Dans Tribus, la comparaison dépliée (#57) se replie avant que le volet se ferme. | — |

## #44 (revue Renaissance) : bilan immédiat du retour

Après « Rentrer », la fiche de l'œuf montre un bilan refermable : Souffle réellement gagné et réserve, capacité de mana avant → après, « plus dense » seulement si une densité a monté, reliques gardées. Il se lit sur l'état d'avant et l'état rendu par le noyau, une fois par renaissance, sans rien sauvegarder : un rechargement ne le rejoue pas et ne rend aucun gain. La transition animée (œuf, larve, alevin) attend l'art validé.

## #20 (revue Alevin) : les marques du héros nommées (arbitrage du 2026-12-09)

La fiche Héros nomme désormais les marques réellement acquises : La Noue « Branchies de la Sève », Le Gour « Membranes du Courant », L'Aven « Lueur de l'Éclat », La Fosse « Écailles du Gel », La Faille « Cuirasse de la Braise ». La Saumure n'ajoute aucune marque corporelle (la pierre garde son rôle). Les identifiants internes (ceux des lieux) et la sauvegarde ne changent pas ; les libellés vivent dans `Textes.MARQUES_DU_HEROS`.

Le portrait porte un point discret par marque acquise, à son ancrage (celui de la scène), et une liste équivalente en dessous (revue #51 : points + liste) ; toucher l'un ou l'autre ouvre la fiche de la marque : partie du corps, apparence, origine, magie, effet. Le noyau ne lit aucune marque : toutes disent « Sans effet sur la mare : une trace du voyage », jamais un bonus. Rien d'une marque non acquise n'est nommé ni dessiné. Deux notes distinguent ce qui n'est pas une marque : grandir (la forme du corps) et l'éveil (visible une fois commencé). Les améliorations corporelles du ticket #63 ne sont pas implémentées et n'ont aucune place dans la fiche. Le Codex est mis à jour à part.

## Décisions de l'auteur du 2026-12-09 (questions de la roadmap)

Texte complet : `QUESTIONS-AUTEUR-2026-12-09.md`.

| Sujet | Décision |
|---|---|
| Historique des vies (#45) | Aucune donnée de sauvegarde nouvelle pour l'instant ; « non relevé » quand l'information manque. |
| « D'où viennent tes chiffres » (#47) | Intitulés : **Mana par toucher**, **Mana par seconde**, **Contenance**, **Acquis de séjour**, **Coûts et réductions** (quand l'information existe). Conformes aux savoirs débloqués ; multiplicateurs et formules à la demande. |
| Import / export par fichier | Oui, en P2, en plus du code ; format compatible avec les sauvegardes existantes ; validation de l'import, copie de secours et protection contre l'écrasement d'abord. |
| Pictogrammes des réglages | Oui : une iconographie commune aux six catégories, dans le style des pictogrammes du jeu ; ils complètent les libellés. |
| PC | Cible importante, au même titre que tablette et téléphone. Disposition dédiée **en trois colonnes** (mare centrale, panneau de gestion indépendant) ; navigation clavier, focus visible, fenêtres redimensionnées. Jamais une interface mobile agrandie. |
| Sons d'interface | Oui, très discrets : ouverture / fermeture d'un panneau, sélection, achat normal, action indisponible, achat ou découverte importante. Jamais fatigants en rafale ; volumes et silence respectés. |
| Largeurs de conception | **390 px CSS** (courant), **360 px** (compact), **320 px** (repli). Performances mesurées sur appareils réels ; fluidité et lisibilité avant lumières et effets. |
| Builds natifs | WebGL prioritaire ; faisabilité Android / iOS quand boucle, sauvegarde, interface mobile et performances seront stables. Ni date ni frais avant. |
| Textes provisoires | Structure du récit gardée ; textes repris par actes (I-III, IV, V-VI, VII-IX) ; l'agent propose des formulations, l'auteur valide les textes importants ; le développement n'attend pas chaque phrase. |

## #65 : le rendement variable, à l'écran (2026-12-09)

Appliqué : sous chaque bouton de départ, « De {0,95 B} à {1,25 B} au retour, au lieu de {B} en
restant » (`Expeditions.Fourchette`, `Base`) — jamais le rendement tiré. Au retour, l'annonce et
le bilan d'absence ajoutent « Le voyage a rendu N % de ce qu'elle aurait capté sur place. » ; un
voyage parti avant le changement n'a pas de rendement et n'en affiche pas. À voir dans Unity.
