# IdlePond — annexe : l'état des tickets

**Tenue au** : 2026-12-16 ; 79 tickets ouverts (étiquettes de #115, #162, #163, #165, #85 et #190 corrigées le 16 décembre), états et priorités relus sur GitHub. Les anciennes notes de travail restent historiques ; un état GitHub n'est pas une preuve de recette. Voir [consolidation des études](etudes/2026-12-14-consolidation-des-decisions.md). Ordre de travail : [`ROADMAP.md`](ROADMAP.md) (jalons J1 à J5, réécrite le 2026-12-16). Annexe opérationnelle de [`ROADMAP.md`](ROADMAP.md), qui seule fixe l'ordre
et les principes. Ce tableau reprend les étiquettes GitHub `état : …` et `priorité : …` posées le
2026-12-09 et le commentaire « État au 2026-12-09 » de chaque ticket (travail restant, PR, tests).
Quand une étiquette change sur GitHub, ce tableau suit ; en cas d'écart, **GitHub fait foi**.

Les états sont définis dans `ROADMAP.md`, « La méthode ». Décisions : [`QUESTIONS-AUTEUR-2026-12-09.md`](QUESTIONS-AUTEUR-2026-12-09.md).

| État | Tickets |
|---|---|
| à concevoir | 31 |
| prêt à développer | 1 |
| en développement | 11 |
| en attente d'art | 1 |
| en attente de recette | 35 |

Mis à jour le 2026-12-10 : lot « Empile tout, on vérifiera plus tard » (#52, #59, #131, #134,
#135, #136, #137), puis #56, #66, #132, #133, #138 ; le soir, décisions de l'auteur appliquées (#130, #131 à #134, #138). Le code d'interface de ce lot n'a pas été compilé dans Unity.

## Phase 0 — Consolider

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #48 | Identifier le commit et la date du build WebGL déployé | P0 | en attente de recette | Comparer l'écran À propos, `version.json` et le SHA construit après deux publications successives (`PUBLIER.md`). |
| #49 | Rendre le chargement WebGL résilient et permettre de réessayer | P0 | en attente de recette | Simuler loader inaccessible, coupure réseau et navigateur incompatible sur Safari iOS et Chromium réels. Le test du gabarit passe (`node outils/test_gabarit_webgl.js`, 15 scénarios, 2026-12-09). |
| #50 | Afficher l’état de sauvegarde et fiabiliser la reprise sur navigateur | P0 | en attente de recette | Fermetures rapides et forcées, verrouillage, changement d'onglet, rechargement sur Safari et Chromium réels ; échec de stockage simulé ; tests PlayMode à faire tourner dans Unity. |
| #51 | Valider les zones sûres, la lisibilité et l’accessibilité tactile sur mobile | P0 | en attente de recette | Matériel réel (décision Q6) : iPhone Safari, iPad Safari, ordinateur Chromium, Android Chrome dès que disponible ; encoche, barre d'accueil, rotation, dernière ligne de chaque panneau. Largeurs de conception 390 / 360 / 320 px CSS (Q36). |
| #52 | Mesurer les performances WebGL et l’efficacité du mode économie d’énergie | P0 | en attente de recette | Outil de mesure livré (Réglages ▸ À propos), protocole `docs/etudes/PROTOCOLE-PERFORMANCES.md` ; mesures sur appareils réels à faire. |
| #53 | Organiser la recette WebGL complète et les tests de non-régression après intégration | P0 | en attente de recette | Dérouler `RECETTE-WEBGL.md` sur le build publié, une fois les suites Unity vertes ; compléter l'inventaire des appareils avec l'auteur (Q6). |
| #130 | Rétablir la validation automatique : runner auto-hébergé sur le PC Unity | P0 | en développement | 2026-12-10 (décision de l'auteur) : vérification du poste (`outils/verifier_poste_unity.sh`), travail Unity après les tests purs, rapport par niveaux de validation ; reste l'installation sur le PC. Créé le 2026-12-09 à partir des décisions de l'auteur. |
| #139 | Faisabilité des builds Android et iOS | P2 | à concevoir | Créé le 2026-12-09 à partir des décisions de l'auteur. |

## Phase 1 — Jouer et mesurer

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #21 | Guider les premiers gestes par la mare et la pente | P1 | en attente de recette | Code livré (préambule, onde du premier toucher, guidage). Reste : mesurer sur partie neuve le temps jusqu'à la première descente, actif et peu sollicité (hypothèse : 3 min), puis essai avec des joueurs neufs (Q7). |
| #104 | Cartographier et équilibrer le rythme des découvertes par assise | P1 | à concevoir | Carte des 62 creux écrite et direction acceptée ; reste recette Noue→Gour, arbitrage et relevés réels. |
| #110 | Mesurer la qualité des sessions et la fatigue des renaissances sur de vraies parties | P1 | à concevoir | Protocole de la vraie partie (Q7) : partie principale naturelle sur téléphone, sans accélération ; sauvegardes de test avancées en parallèle ; deux ou trois joueurs extérieurs à terme. |
| #115 | Évaluer la pertinence des investissements et l'arbitrage rester ou renaître | P1 | en attente de recette | 2026-12-16 : C1 codé (message de l'œuf au-delà de 90 %), recette ligne 67. Mesuré, arbitrage attendu. Seuil de renaissance mesuré (Finding 22, `etudes/2026-12-13-rester-ou-renaitre.md`) : au-delà de 75 % de l'acquis, rester n'avance plus le fond ; partir dès bloqué n'y arrive jamais. Reste : comparaison des investissements par phase, choix de l'auteur (§5) ; aucune constante ne bouge sans arbitrage. |

## Phase 2 — La mare lisible

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #55 | UI/UX V2 — formaliser le design system, le HUD et les repères de navigation | P0 | en développement | 2026-12-16 : Explorer se révèle à la première expansion réellement possible (`UI-UX-V2-EXPLORATION.md`, complément), prédicat et migration à définir avec #190. Composants communs (catalogue dans un atelier), HUD, révélation Mare / Explorer / Carnet à tester sur partie neuve, au seuil et sur sauvegarde avancée. |
| #56 | UI/UX V2 — standardiser les achats, l'attente et les causes de blocage | P0 | en attente de recette | 2026-12-10 (soir) : l'attente de Dédier suit `Pierre.PeutDedier` (contenance du moment), sans estimation trompeuse. 2026-12-10 : la pierre dit aussi l'attente avant de pouvoir dédier. Temps estimé et causes de blocage sur toutes les cartes d'achat ; vérifier abordable / inabordable dans la mare et les panneaux. |
| #20 | Faire reconnaître l’alevin du joueur dans la mare et sa fiche | P1 | en attente de recette | Portrait et marques livrés. Reste : taille du portrait sur petit mobile, et l'essai « montrer son alevin sans explication » avec un joueur neuf. |
| #22 | Faire ressentir l’ouverture de la première brasse | P1 | en attente de recette | Séquence livrée, mouvement réduit compris. Reste : validation sur build. |
| #28 | Permettre de remonter et de revisiter chaque étage découvert | P1 | en attente de recette | Pan horizontal dans les habitats élargis (#30 livré), accès depuis la fiche d'espèce et la carte ; à jouer sur build. |
| #29 | Dézoomer pour voir la mare entière et retrouver ses espèces | P1 | en développement | Trois cadrages dans la Noue élargie, largeurs acquises visibles ; à jouer sur build. |
| #31 | Afficher le niveau et le mana par seconde de chaque espèce, avec une action Améliorer | P1 | en attente de recette | Ligne d'espèce (niveau, production, « Améliorer ») et fiche complète de la tribu ; le contenu canonique de la fiche vient des fiches de tribus (Q30). |
| #34 | Recadrer la mare sur le poisson et l’étage actif en format portrait | P1 | en développement | Vue du lieu majoritaire (~50 % de l'écran) avec la Noue élargie ; 390 × 844, petit téléphone, tablette, rotations. |
| #41 | Ajouter une carte verticale des profondeurs et des lieux découverts | P1 | en développement | 2026-12-17 : coupe interactive et liste, repères indépendants du héros/caméra/fond, cavités connues et accès réels, consultation sans recadrage ; projections et dessin vérifiés sous .NET, compilation Unity et recette restent à faire (EXPLORER-COUPE-CONTINUE.md). Accès à chaque étage et retour au fond depuis la carte ; fiche de lieu illustrée. |
| #43 | Centraliser le suivi des expéditions et mettre en scène leur retour | P1 | en attente de recette | 2026-12-16 : expéditions simultanées, direction D validée, à arbitrer après #190. 2026-12-14 : **retour animé intégré** (PR #181) : la tribu en voyage quitte la mare, départ et retour animés, breloque seulement avec une relique ; recette lignes 72 à 74. Code livré (widget du voyage, retour chiffré). Reste l'animation discrète du retour : voir le ticket d'art lié. |
| #44 | Mettre en scène la renaissance et l’éclosion de l’alevin | P1 | en attente de recette | 2026-12-14 : **sortie de l'œuf intégrée** (PR #183), passable, mouvement réduit, variante sous l'arche ; recette lignes 78 et 79. Code livré (préparer / dépenser séparés, bilan immédiat). Reste l'animation de l'éclosion (œuf, larve, alevin) : voir le ticket d'art lié. |
| #59 | UI/UX V2 — harmoniser le game feel visuel et sonore | P1 | prêt à développer | 2026-12-14 : l'onde du toucher dit la taille, la marque, l'éveil et Prendre plus fort (PR #186, #187). Sons d'interface (#136) répartis ; matrice `docs/UI-UX-V2-GAME-FEEL.md`. Reste : retours propres à chaque peuple (art #61), vibration du héros qui grandit (à valider), recette. |
| #66 | UI/UX V2 — repenser l’accueil, le menu et l’organisation des réglages | P1 | en développement | 2026-12-10 (soir) : pictogrammes validés dans leur principe ; coffre et accessibilité redessinés pour la lisibilité. 2026-12-10 : pictogrammes des six catégories posés (à recetter). Accueil avec la vraie mare ; pictogrammes des six catégories (Q25) ; focus clavier visible ; import / export par fichier en P2 (Q24, ticket lié). |
| #124 | Restaurer le contexte de jeu à la reprise sans interrompre la mare | P1 | en attente de recette | Restaurer le contexte de jeu à la reprise ; toute nouvelle persistance exige un arbitrage. |
| #135 | Disposition PC dédiée en trois colonnes, navigation clavier et focus visible | P1 | en attente de recette | Clavier complet (Tab, Entrée, Espace), focus visible, volet épinglé par défaut au PC. À vérifier dans Unity. |
| #39 | Réorganiser la Bibliothèque en encyclopédie et journal du récit | P2 | en développement | Illustrations des chapitres et thème papier (art) ; accès aux vies depuis le Carnet. |
| #45 | Conserver un historique consultable des vies précédentes | P2 | en attente de recette | « Tes vies » livré, sans nouvelle donnée de sauvegarde (Q13 : on garde « non relevé »). Reste : recette. |
| #46 | Ajouter un mode contemplation et un affichage minimaliste de la mare | P2 | en attente de recette | Pan dans l'habitat étendu ; essais tablette et rotation. |
| #57 | UI/UX V2 — approfondir les achats groupés et l'observatoire économique optionnel | P2 | en attente de recette | 2026-12-16 : devient l'observatoire global facultatif du monde continu (`UI-UX-V2-MARE-MONDE-CONTINU.md` §2 octies), après #190. ×10 et Max livrés ; recette. |
| #136 | Sons d'interface très discrets | P2 | en attente de recette | Six sons provisoires, limiteur de rafale, catalogue à jour. À écouter dans Unity. |
| #137 | Import et export de la partie par fichier | P2 | en attente de recette | Export et import par fichier (navigateur et PC), même examen et copie de secours que le code. À vérifier dans Unity et WebGL. |
| #138 | Notifications locales facultatives | P2 | à concevoir | 2026-12-10 (soir) : direction validée ; réconciliation pure (annuler / reprogrammer après renaissance, import, expédition) ; aucun crédit par un rappel. Créé le 2026-12-09 à partir des décisions de l'auteur. 2026-12-10 : planificateur pur (expédition rentrée, mare pleine estimée) ; programmation native et réglage attendent #139. |

## Phase 3 — Le premier refuge

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #30 | Élargir les étages et peupler les extensions dans la continuité du lieu | P1 | en développement | Trois couches et seuils validés (Q34). Reste : recette DA dans Unity (nage à travers l'ancien bord, passage, coutures), geste de glisser, aperçu avant / après. Le Gour ensuite. |
| #73 | Faire du premier refuge permanent le passage de la mare au royaume | P1 | en développement | Première tranche du code livrée. Reste : #74 et #77 joués et vécus dans une partie (règle d'engagement étendue au royaume, Q3). |
| #74 | Aménager le refuge sous les racines et y vivre la première renaissance permanente | P1 | en attente de recette | 2026-12-14 : la première éclosion au refuge est faite (sous l'arche, PR #183). 2026-12-10 (nuit) : l'arche est dessinée en deux états, puis **reprise à la demande de l'auteur** pour se lire d'un coup d'œil sur téléphone (affaissée : ouverture basse, éboulis, racines cassées, tressage inachevé ; tenue : arche haute, racines tressées épaisses, ouverture dégagée, lueurs, natte, mousse — `NoueElargie.Arche`, `docs/da/travail/2026-12-10-arche/`), à valider à l'œil ; égarés intégrés (#133). L'éclair de Sève de la réalisation court le long de l'arche (`Gerbes`, genre `Refuge`). 2026-12-11 : toucher l'arche (affaissée ou tenue) dans la scène ouvre Explorer sur la fiche du refuge, au lieu de récolter (`NoueElargie.SurLArche`, `Cadrage.PixelAuPoint`, `SceneDeLaMare.SurLArche`) ; la cavité cachée ne se touche pas. Reste : la première éclosion au refuge (avec #44), la recette. |
| #75 | Aménager l’abri des départs et rendre les expéditions visibles dans la mare | P1 | à concevoir | Décidé (Q15, Q16) : premier retour réussi d'une expédition des Lamproies vers le Gour ; abri permanent, pas un point de réveil. Construction après le refuge vécu (Q3). |
| #77 | Mettre en scène le premier retour à La Noue après la fondation du refuge | P1 | en attente de recette | Reste : la mise en scène du premier retour, vue sur build, portrait et mouvement réduit. |
| #114 | Formaliser le catalogue commun des événements, découvertes et prérequis du royaume | P1 | à concevoir | Peut avancer dès maintenant, en document, sans moteur générique d'événements (Q4). |
| #116 | Structurer la production de contenu en fiches complètes par territoire | P1 | à concevoir | Six fiches de territoire écrites (direction acceptée pour les six). 2026-12-12 : lot A (quatre conversions production seule) **mesuré** sur les six lieux (`docs/etudes/2026-12-12-mesure-territoires.md`, Finding 21) : rythme inchangé, effet composé sur le pic et le Souffle, achats hors de portée à la première visite. Reste : arbitrage de l'auteur (§4). |
| #133 | Les égarés du refuge : habitants d'ambiance, fiches et comportements | P1 | à concevoir | 2026-12-10 : concepts **validés** ; prototypes graphiques et animation dans `docs/da/travail/2026-12-10-egares/` ; 2026-12-10 (nuit) : intégrés au refuge (`HabitantsDuRefuge`, Lobé → Feuille → réalisation → Bossu), mouvement réduit respecté ; reste la validation des dessins et la recette dans Unity. Créé le 2026-12-09 à partir des décisions de l'auteur. 2026-12-10 : trois fiches proposées (docs/etudes/2026-12-10-egares-d-ambiance.md), à arbitrer. |
| #76 | Stabiliser avec du Souffle un relais à la frontière des eaux salées | P2 | à concevoir | Décidé (Q17-Q19) : la Saumure ; prix en Souffle par scénarios, stable ; déclencheur déterministe sans attente de 12 à 24 h. Construction après le refuge vécu. |
| #78 | Aménager l’alcôve de mémoire des Carapaces et y déposer l’écaille du refuge | P2 | à concevoir | Décidé (Q20, Q21) : refuge fondé + Carapaces rencontrées à l'acte VIII ; l'écaille ouvre un chapitre illustré. Construction après le refuge vécu. |

## Phase 4 — Arbitrages économiques

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #63 | Concevoir les améliorations corporelles de l'alevin — mutations visibles et effets de jeu | P1 | en attente de recette | 2026-12-16 : phase B, direction validée (`UI-UX-V2-CORPS-PHASE-B.md`), note chiffrée avant tout code. 2026-12-14 : phase A intégrée en entier (l'onde de Prendre plus fort, PR #187) ; phase B soumise à arbitrage. 2026-12-11 : ventre, pendeloques (breloques des reliques tenues) et détails de croissance **intégrés** à la scène et au portrait (`Scene/CorpsDeLAlevin`, `Art/Heros/ameliorations/`), à voir dans Unity ; l'onde du toucher reste un prototype. 2026-12-10 (nuit) : prototypes visuels des quatre associations (`outils/da/planche_corps.py`, `docs/da/travail/2026-12-10-corps/`), validés par l'auteur le 2026-12-10 (ventre, pendeloques, paliers de croissance pour le moment) ; reste l'intégration en calques dans `HerosEnPixels`. Les quatre associations de la phase A sont validées (Q12) : prototypes visuels. Phase B après évaluation. |
| #162 | La Noue — diversifier le catalogue d'améliorations et mesurer sa progression | P1 | en attente de recette | 2026-12-16 : C6 codé (5 / 15 / 30 / 50 mana, ×3, additifs ; Finding 26), recette ligne 63 ; C8 gelé jusqu'à la vraie partie ; catalogue réutilisé par Mare ▸ Améliorations (#190). 2026-12-12 : **mesuré** au simulateur (`docs/etudes/2026-12-12-mesure-noue.md`, Finding 17) : la Noue ne règle pas le rythme, aucun prix fixe ne tient deux vies. Reste : arbitrage de l'auteur (§4 : rôle du catalogue, prix, nouveaux achats), puis recette en vraie partie. |
| #163 | Revoir les techniques du héros et leur complémentarité avec l’arbre permanent | P1 | en attente de recette | 2026-12-16 : C7 codé (Finding 25), recette ligne 65. 2026-12-12 : **mesuré** (`docs/etudes/2026-12-12-mesure-techniques.md`, Finding 18) : un creux de plus par vie, aucune durée gagnée ; tout acheté dès la vie 3–8. Reste : arbitrage de l'auteur (§4 : catalogue candidat, approche, Patience). |
| #164 | Revoir l’arbre de connaissances permanentes et la maîtrise des renaissances | P1 | en attente de recette | 2026-12-14 : décisions A à E codées (PR #169 à #176, #182 pour l'organisme des Connaissances) ; recette lignes 68 à 71 et 75 à 77. 2026-12-12 : **mesuré** (`docs/etudes/2026-12-12-mesure-connaissances.md`, Finding 20) : « galeries connues » à la vie 11, trou dans « connue », aucun réglage. Reste : arbitrage de l'auteur (§4). |
| #165 | Revoir les améliorations de renaissance au Souffle et leurs courbes de progression | P1 | en attente de recette | 2026-12-16 : F et G codés (Finding 24), recette ligne 66. Conservation à la renaissance et rôle du Sel : à étudier sous #190. 2026-12-12 : **mesuré** (`docs/etudes/2026-12-12-mesure-souffle.md`, Finding 19) : le séjour seul raccourcit la partie (92 h → 44 h) ; « Améliorer l'eau » ne sert que la Noue. Reste : arbitrage de l'auteur (§4 : ratio du séjour, Améliorer l'eau). |
| #65 | Étudier le rendement variable des expéditions (95–125 %) | P1 | en attente de recette | Implémenté et vérifié sous .NET (11 tests, parité, rythme inchangé : Finding 16). Reste : voir l.aperçu et le retour dans Unity. |

## Phase 5 — Contenu et DA

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #42 | Renforcer la personnalité visuelle des espèces et des bancs | P1 | à concevoir | Après les fiches de tribus (Q30). |
| #61 | DA — préparer et valider les dix sources Aseprite pour le bestiaire fantasy | P1 | en développement | Grenouille dorée : vérifier dans le rendu réel (animations, contraste) avant import ; droits documentés avant toute publication commerciale (Q33). |
| #102 | Donner aux reliques une identité narrative et visuelle | P1 | à concevoir | — |
| #131 | Fiches de validation des tribus III à VI, lieu par lieu (l'Aven d'abord) | P1 | en attente de recette | 2026-12-10 (nuit) : les quinze tribus **redessinées** d'après les fiches (`docs/da/travail/2026-12-10-tribus/`, avant/après), cadre et six premières tribus inchangés ; textes longs de l'Aven visibles au Carnet au seuil de 25 ; reste la validation à l'œil. 2026-12-10 : **validé** par l'auteur (noms, représentants, silhouettes, comportements, empreintes) ; textes longs de l'Aven écrits par l'auteur ; textes longs des lots 2 à 4 proposés, à valider ; dessins à reprendre. Fiches rédigées : Aven (lot 1) et Fosse, Faille, Saumure (lots 2 à 4), dans `docs/etudes/2026-12-10-fiches-tribus-*.md`. Validation de l'auteur attendue. |
| #132 | Reprendre les textes du récit, actes I à III d'abord | P1 | à concevoir | 2026-12-10 : **tranché** et appliqué (A partout, La pente C, Rentrer corrigé) ; actes IV à IX passés au « tu » ; à relire en jeu. Créé le 2026-12-09 à partir des décisions de l'auteur. 2026-12-10 : actes I–III passés au « tu » dans le jeu ; variantes dans docs/etudes/2026-12-10-textes-actes-I-III.md, à arbitrer. |
| #134 | Les quatre éveils du héros : runes, voile, étincelles et anneau, aura | P1 | en attente d'art | 2026-12-10 : runes en glyphes, rubans recadrés, aura autour du corps (`heros.py`) ; planche des combinaisons ; à vérifier dans Unity (mare, portrait). Planche de comparaison `docs/da/travail/2026-12-10-eveils/` : runes (I) trop discrètes, voile du stade 2 à vérifier. |
| #140 | Art : l'animation de l'éclosion (œuf, larve, alevin) | P1 | en attente de recette | 2026-12-14 : prototype validé (4,4 s, silhouette brève, variante sous l'arche) et intégré (PR #183). Créé le 2026-12-09 à partir des décisions de l'auteur. |
| #141 | Art : l'animation discrète du retour d'expédition | P1 | en attente de recette | 2026-12-14 : prototype validé (breloque et éclat, tribu retirée de la mare) et intégré (PR #181). Créé le 2026-12-09 à partir des décisions de l'auteur. |
| #89 | Différencier l'identité visuelle, sonore et exploratoire des territoires | P2 | à concevoir | Le Gour après la Noue (Q34). |
| #109 | Concevoir une identité musicale évolutive et les signatures sensorielles des six magies | P2 | à concevoir | — |

## Monde continu

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #190 | Monde continu — prototyper la coupe territoriale et les cavités à débloquer | P1 | à concevoir | 2026-12-16 : conception fusionnée (PR #189) : `UI-UX-V2-MONDE-CONTINU.md`, `UI-UX-V2-MARE-MONDE-CONTINU.md`, `UI-UX-V2-EXPLORATION.md` (complément), `UI-UX-V2-CORPS-PHASE-B.md`. Roadmap J4 : inventaire, planche, fiches de cavités, arbitrages chiffrés et maquettes maintenant ; intégration de la tranche Noue après le refuge (J3). PNG de la revue visuelle à joindre. |

## Phase 6 — Le royaume (études)

| # | Ticket | Priorité | État | Reste |
|---|---|---|---|---|
| #83 | Concevoir les synergies de savoir entre peuples et leurs aménagements | P1 | à concevoir | — |
| #84 | Diversifier les découvertes des expéditions au-delà du mana et des reliques | P1 | à concevoir | — |
| #86 | Concevoir des mystères environnementaux à révélation progressive | P1 | à concevoir | 2026-12-12 : proposition (`docs/etudes/2026-12-12-mysteres-environnementaux.md`) : six mystères calés sur les actes, prototype « les runes de l'eau » (Noue), indices de la profondeur suivante (prototype Noue → Gour), état d'observation partagé avec #88. À arbitrer. |
| #87 | Étudier la transmission des connaissances entre les vies du héros | P1 | à concevoir | — |
| #98 | Proposer des intentions facultatives pour chaque vie de l'alevin | P1 | à concevoir | — |
| #99 | Rendre visibles dans le royaume les automatismes déjà acquis | P1 | en attente de recette | — |
| #100 | Concevoir les stades successifs des aménagements du royaume | P1 | à concevoir | — |
| #108 | Mettre en scène la vie collective et la reconnaissance du héros par les peuples | P1 | à concevoir | — |
| #122 | Concevoir l'observation contextuelle et les manifestations magiques interactives | P1 | à concevoir | — |
| #85 | Enrichir la mare par des phénomènes naturels et magiques contemplatifs | P2 | en attente de recette | 2026-12-16 : cinq phénomènes codés, recette seulement. 2026-12-12 : proposition (`docs/etudes/2026-12-12-phenomenes-contemplatifs.md`) : huit phénomènes (un par lieu au moins), trois prototypes sans asset nouveau (floraison, remous, frôlement), aucun état persistant. 2026-12-13 : direction acceptée (fiche de l'auteur `2026-12-12-mare-vivante-phenomenes.md`) ; ses trois pilotes **codés** (pluie, floraison, échos du récif) plus la danse du Courant et le frôlement des lucioles (`Phenomenes`, 20 tests purs), branchés dans la scène ; compilation Unity et rendu à vérifier sur le poste Unity. |
| #88 | Concevoir les découvertes naturalistes rares et variantes de faune | P2 | en développement | 2026-12-14 : pilote gerris-scribes codé (PR #191), à recetter. 2026-12-12 : étude de l'auteur (`docs/etudes/2026-12-12-mare-vivante-faune-et-variantes.md`), direction acceptée ; trois pilotes à arbitrer. |
| #90 | Ajouter des interactions contemplatives sans récompense économique | P2 | à concevoir | — |
| #91 | Concevoir les grands aménagements collectifs de plusieurs peuples | P2 | à concevoir | — |
| #92 | Étendre la mémoire visible du royaume par des monuments liés au parcours | P2 | à concevoir | — |
| #101 | Enrichir les succès par des exploits facultatifs liés au parcours | P2 | à concevoir | — |
| #103 | Valoriser les changements réellement survenus pendant l'absence | P2 | à concevoir | — |
| #105 | Définir l'accomplissement facultatif du royaume après le générique | P2 | à concevoir | Décidé (Q26) : continuation libre, objectifs facultatifs ; la fin reste une vraie fin. Étude 06 écrite et direction acceptée ; durée des offrandes, critères de complétion accessibles et recette à valider. |
| #123 | Concevoir des variantes cosmétiques limitées aux aménagements facultatifs | P2 | à concevoir | — |
