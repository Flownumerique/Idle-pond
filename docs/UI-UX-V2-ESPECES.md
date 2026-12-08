# Revue UI/UX V2 — Tribus et peuples magiques

**Terminologie validée le 2026-12-08** : Héros · Tribus · Explorer · Carnet · L'œuf ; Menu en jeu ; Succès dans le Carnet. Réglages inchangé. Voir [Codex §5](CODEX.md#5-le-lexique-intégral) et [guide §15](UI-UX-V2.md). Les anciens noms et wireframes datés décrivent l'état antérieur, non la cible. Identifiants, récit, verbes d'achat et règles de révélation inchangés.

Décision du 8 décembre 2026 : l'auteur est aligné sur l'approche de l'écran Tribus, avec une précision essentielle : les espèces et leur environnement doivent être résolument fantasy/magiques, dans un monde de mana, de peuples et de dieux. Cette précision confirme la direction existante de [CODEX.md](CODEX.md), §2 ; elle n'introduit aucun nouveau pouvoir ou système. Voir [guide V2](UI-UX-V2.md), [inspirations](da/inspirations/ui-ux-v2/README.md) et [maquette Espèces](da/inspirations/ui-ux-v2/especes-fantasy.svg).

## 1. Trois espaces, trois usages
- **Tribus** : gestion économique immédiate et comparaison ; noms courts canoniques (Vairon, Loche, Épinoche…), véritable sprite du représentant, niveau, production, prochain seuil, prix et gain. Ne pas transformer cet écran en encyclopédie.
- **Mare** : observation, déplacement vers le banc sélectionné, évolution visible des tribus dans leurs habitats. Sélection explicite distincte de récolte, déplacement et achat ; consulter ne dépense rien.
- **Carnet** : connaissance et collection ; nom complet de tribu, représentant, magie du lieu, description canonique, habitat et manifestations, illustrations autorisées. Aucun spoiler.
Navigation entre ces trois espaces avec retour cohérent, conservation de la position de liste, de l'habitat observé et des filtres. Sur PC, gestion à droite et scène jouable à côté ; sur mobile, volet compact/intermédiaire/étendu à la demande.

## 2. Liste principale et fiche
- Compact par défaut, détaillé optionnel, choix mémorisé. Grouper par lieu, sections repliables, filtre Toutes / Lieu actuel / Disponibles. Réserver tri par niveau, contribution, prix, proximité de seuil et amortissement à un mode avancé (#57). Ne pas réordonner les lignes sous le doigt lors d'un achat.
- Résumé : nombre de tribus installées et somme de leur production effective, distinguée de la production totale si d'autres sources existent. Afficher des nombres exacts selon les règles de révélation.
- Modes ×1 et Au seuil existants ; le lot effectivement payable doit être clairement distingué du seuil complet. Quantité seulement après premier ralliement ; aucun ×10/Max ajouté sans décision sur la sémantique du noyau.
- Carte compacte : portrait, nom, niveau, mana/s, prix, bénéfice, progression vers le prochain multiplicateur. Détail : avant/après, montant manquant/condition, navigation habitat, accès à fiche. Un seul indice sur la prochaine rencontre. Avant ralliement, afficher la condition réelle, pas les détails cachés.
- Fiche complète : véritable sprite animé du représentant (identique à celui de la mare), nom complet de tribu et nom du représentant, affinité magique connue avec pictogramme et libellé, court texte canonique, niveau/production/contribution autorisée, seuil et aperçu du changement visuel lorsqu'il est effectivement prévu, action Améliorer, Observer la tribu, Découvrir son histoire, Expédition lorsque accessible. Les formules détaillées et les reliques ne sont pas dans chaque carte de la liste.
- La PR #54 affiche la production individuelle chiffrée et conditionne toujours l'ouverture de la table de captation à « Compter les siens ». Préserver cette distinction en attendant de consigner l'arbitrage de conformité au noyau/Codex ; ne pas révéler la décomposition détaillée prématurément.
- Observer : naviguer vers un habitat découvert, cadrer le banc sans masquer le décor, surlignage temporaire (pas de label permanent par poisson), petit volet économique. L'achat actualise immédiatement le banc/les chiffres ; retour à la liste sans perdre le contexte. Respecter les règles de profondeur et de navigation de #28/#29/#41, sans déplacer ou téléporter arbitrairement le héros dans la fiction.
- Optimisation facultative : comparaison production, gain marginal, prix et amortissement brut prix/gain passif supplémentaire si pertinent (hypothèses explicites, saturation, gain nul, etc.). Aucune recommandation universelle, aucun nouveau calcul économique autonome.

## 3. DA : le merveilleux, pas une simulation réaliste
Racine réelle reconnaissable par la silhouette et les mœurs, dérivation visible (couleurs franches, ornements, organes, magie). L'étrangeté croît avec la profondeur. Les noms canoniques restent inchangés. Les peuples préexistent au héros : convaincre/rallier, jamais capturer, fabriquer ou combattre. Les représentants sont plus petits que le héros adulte. Une tribu brille en éclair sur un événement, jamais en aura continue ; la couleur d'ornement n'est pas une émission lumineuse. Le mana et le Souffle restent les deux faces de la magie, pas six nouvelles monnaies.

| Magie du lieu | Palette canonique | Signature visuelle |
|---|---|---|
| Sève (Noue) | vert tendre, or de pollen | croissance, guérison, respiration ; jardins et sillages |
| Courant (Gour) | bleu clair, écume | mouvement, mémoire du chemin, membranes |
| Éclat (Aven) | violet électrique, blanc | lumière, décharge |
| Gel | bleu glacier, argent | cristallisation, silence |
| Braise | rouge sang, orange, soufre | transformation, forge |
| Sel | nacre, vert-de-gris, noir | conservation, mémoire, scellement |

Les couleurs de magie s'appliquent aux identités et aux événements, pas au remplacement des couleurs fonctionnelles du HUD. Associer texte/pictogramme, éviter de dépendre de la couleur seule.

## 4. Les tribus laissent une empreinte sur le monde
Réutiliser les comportements, représentants, assets, effets et règles déjà définis. Inventorier ce qui est livré avant d'ajouter quoi que ce soit. La croissance logarithmique plafonnée du banc reste la base ; ne pas accroître la taille individuelle indéfiniment. Faire ressentir l'installation, le développement, l'établissement et l'épanouissement par la formation, l'occupation des recoins, les interactions et les traces propres à la tribu. Ces quatre descriptions sont des concepts visuels, pas quatre nouveaux seuils de gameplay. Les niveaux 1/10/50/100 des maquettes sont fictifs ; s'appuyer sur les véritables seuils de jalon.

| Tribu canonique | Représentant | Manifestation canonique à valoriser |
|---|---|---|
| Chœur des vairons | Coryphée | vert vif, ventre rouge, queue en feuille ; nage à l'unisson, vague rouge au seuil |
| Loches devineresses | Doyenne | bronze cuivré, runes turquoise, barbillons crépitants ; agitation avant eau trouble ou descente rouverte |
| Garde des épinoches | Capitaine de la Garde | vert-bronze, gorge carmin, épines de verre rouge ; nid-forteresse d'herbes qui pousse aux seuils |
| Chabots-gardiens | Vieux Gardien | tête de pierre marbrée et lichen d'or ; pétrification durant eau trouble |
| Lamproies pèlerines | Mère pèlerine | lilas, ventouse à runes froides ; fixation aux parois, fil de mana des autres sans prélèvement économique |
| Ombres-hérauts | Grand Héraut | argent, voile-vitrail violet/turquoise ; mirage du nouveau rallié |

Exemple de prototype prioritaire : **nid-forteresse des épinoches**, à comparer dans un même cadre après installation et différents seuils, en conservant ses repères. Vérifier l'existant avant de développer. Les refuges rocheux supplémentaires, constructions ou ornements non canoniques nécessitent validation artistique ; ne pas inventer de cités, pouvoirs, nouveaux bonus ou événements. Les tribus de l'Aven et des lieux IV–VI indiquées comme provisoires dans le Codex le restent.

Le monde et ses peuples doivent paraître plus anciens que le héros. Vestiges et signes mythologiques uniquement s'ils sont autorisés au stade du récit. Ne pas montrer temples actifs, dieux, peuples extérieurs ou esprit du Sel avant leur révélation canonique (acte VIII pour l'extérieur et l'esprit). Pas de dialogue ou de rencontre ajoutée, pas de nouveau combat. L'évolution mythologique du héros relève de la prochaine revue Alevin.

## 5. Recette et dépendances
- Partie neuve : premier ralliement sans spoilers, accès rapide à l'achat ; liste simple sans expédition/relique/formule prématurée.
- Partie avancée : filtres et densité mémorisés, changement de lieu, sélection du banc, retour au fond et à la liste ; achats unitaires/lot et aperçu exact, état disponible/indisponible. Mobile portrait/PC, aucune récolte traversante, scène jouable et lisible.
- Comparer deux tribus à même profondeur et plusieurs états de développement à cadrage identique ; identifier la tribu sans lire son nom. Tester un vrai seuil (vague rouge/nid existant), réouverture et renaissance, mouvement réduit, performance. Pas d'effet permanent inventé ni de doublon après reprise.
- Vérifier les règles de révélation et le canon, les valeurs de captation et l'absence de mutation du noyau par le rendu. Tests EditMode/PlayMode et captures/vidéo en jeu ; rapport #53.
- Tickets #30 #31 #35 #39 #42 #43 #55 #56 #57 #59. Le présent document approfondit les tickets existants, sans lancer un chantier concurrent.


## Apport de sources Aseprite (8 décembre 2026)
Les dix dessins fournis par l'auteur sont archivés sans modification dans [docs/da/sources/2026-12-08](da/sources/2026-12-08/README.md), avec inventaire, empreintes et suggestions de dérivation fantasy. Le [ticket #61](https://github.com/Flownumerique/Idle-pond/issues/61) couvre leur préparation et validation avant intégration Unity. Grenouille-chantre, Cour des Brochets et Carapaces sont des rattachements de conception au Codex ; le banc de sardines est une étude de composition. Les autres créatures et leurs affinités restent à arbitrer, notamment les espèces marines. Pas de changement du bestiaire producteur ni de révélation anticipée.
