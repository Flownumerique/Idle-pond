# Questions pour l'auteur — 2026-12-09

**Statut** : toutes les questions ont reçu leur réponse le 2026-12-09 ; roadmap validée dans son organisation en phases. Objectif : un jeu réellement jouable, cohérent et agréable avant de multiplier les mécaniques. Les décisions sont reportées dans les documents qui font foi (voir la fin de ce document).

Compagnon de [`ROADMAP-TICKETS.md`](ROADMAP-TICKETS.md). Chaque question bloque ou oriente une
phase. Pour chacune : le contexte, les options, **une recommandation** (à défaut de réponse,
c'est ce qui sera fait), et une ligne **Réponse** à remplir.
Les réponses tranchées iront ensuite dans le document qui fait foi (`PRESEANCE.md`) :
Codex, GDD, spec ou commentaire de constante.

Les plus urgentes sont marquées ⚑ : elles conditionnent la phase 0 ou la phase 1.

---

## A. Méthode et gouvernance

**Q1 ⚑ — Les tickets partiellement livrés.** Environ 25 tickets ont reçu du code (PR #54 à
#129) mais restent ouverts pour l'art, l'appareil réel ou une validation.
- a) Les clore et ouvrir un ticket de suivi par reste (art, appareil, validation).
- b) Les garder ouverts et réécrire leur description pour ne laisser que le reste.
- *Recommandation* : b) pour ceux dont le reste est du code, a) pour ceux dont le reste est de
  l'art (un ticket « art » par lot).
- **Réponse (2026-12-09)** : hybride. Reste du développement pour les critères initiaux → ticket ouvert. Code fini et testé, reste l'art → ticket artistique lié. Seule manque la recette sur appareil → état distinct de la validation complète. Toujours garder la description initiale, ajouter une section « reste / PR / tests effectués ». États à distinguer : à concevoir, prêt à développer, en développement, en attente d'art, en attente de recette, terminé. Ne jamais perdre l'historique des exigences.

**Q2 — `ROADMAP.md`.** Elle date du 2 décembre.
- a) La réécrire en reprenant `ROADMAP-TICKETS.md`.
- b) Garder les deux : `ROADMAP.md` journal des chantiers, `ROADMAP-TICKETS.md` ordre des tickets.
- *Recommandation* : a), en gardant les décisions et les résultats négatifs de l'ancienne.
- **Réponse (2026-12-09)** : réécrire `ROADMAP.md` en roadmap principale et actualisée ; décisions, études et résultats négatifs conservés dans les documents appropriés. `ROADMAP-TICKETS.md` peut rester annexe opérationnelle, jamais une seconde roadmap contradictoire.

**Q3 — La règle d'engagement (GDD §12).** Elle a été levée pour les lieux II à VI. S'applique-t-elle
aux systèmes du royaume ? Concrètement : pas de #75, #76, #78 avant que le refuge (#74) ait été
joué sur une vraie partie.
- *Recommandation* : oui.
- **Réponse (2026-12-09)** : oui. Le premier refuge est développé, intégré, testé et vécu dans une partie avant tout aménagement permanent suivant. Conception documentaire et prototypes graphiques peuvent avancer en parallèle.

**Q4 — Les tickets de conception du 9 décembre (#83 à #123).** Les traiter maintenant
(documents), ou les geler jusqu'à la sortie de la phase 3 ?
- *Recommandation* : geler les P2 ; n'ouvrir les P1 qu'après le refuge joué. Exception possible :
  #114 (catalogue commun), utile à #75-#78.
- **Réponse (2026-12-09)** : ne rien abandonner. P0 : consolider l'existant. P1 : poursuivre les études utiles au refuge, à la progression, à la cohérence. P2 : backlog, pas d'implémentation. #114 avance dès maintenant, en document, sans moteur générique d'événements.

**Q5 ⚑ — Qui fait tourner Unity, et la CI.** Les suites ne tournent qu'en local, sur le PC de
l'auteur.
- Pouvez-vous lancer les suites et les captures après chaque lot (ou laisser une session MCP for
  Unity le faire) ?
- Faut-il chercher à rétablir une CI (licence Unity Pro / build server, ou runner auto-hébergé sur
  le PC) ?
- **Réponse (2026-12-09)** : retrouver une validation automatisée. Étudier d'abord un runner auto-hébergé sur le PC (Unity installé), ou une session MCP Unity quand disponible. Couvrir : compilation, EditMode, PlayMode, gabarit WebGL, captures, rapport rattaché au commit, build avant publication. Tests rapides après chaque lot ; suite complète avant fusions importantes et publications. Aucune dépense de licence sans validation.

**Q6 ⚑ — Les appareils réels.** Quels appareils sont disponibles pour la recette : iPhone à
encoche, petit Android, tablette, navigateurs (Safari iOS, Chrome Android) ?
- **Réponse (2026-12-09)** : priorité : iPhone Safari, iPad Safari, ordinateur Chromium, Android Chrome dès qu'un appareil est disponible. Inventaire exact des modèles à compléter avec l'auteur. L'émulation couvre les tailles, ne remplace pas le matériel.

## B. Jouer et mesurer

**Q7 ⚑ — La vraie partie.** Quand commence-t-elle, sur quel appareil, et qui joue (vous seul, ou
aussi des joueurs extérieurs sans explication) ? Le critère « 1 à 5 semaines pour quinze vies »
reste-t-il la cible à confirmer ?
- *Recommandation* : vous, sur téléphone, dès la sortie de la phase 0 ; puis deux ou trois
  joueurs neufs pour #20 et #21 (« montrer son alevin sans explication »).
- **Réponse (2026-12-09)** : dès que la phase 0 donne un build assez stable. Partie principale naturelle sur téléphone, sans accélération ni ressources modifiées. En parallèle, sauvegardes de test avancées pour profondeurs, renaissances et refuge. À terme, deux ou trois joueurs extérieurs. « 1 à 5 semaines pour ~15 vies » reste une hypothèse, à confronter à la progression réelle et au plaisir.

## C. Économie

**Q8 — Le rendement des expéditions (#65).** L'étude est livrée
(`etudes/RENDEMENT-EXPEDITIONS.md`).
- Distribution : facteur fixe 1,20 actuel / uniforme 0,95–1,25 / pondérée ?
- Tirage : caché au départ ou à l'arrivée ?
- Voyages déjà en cours à la mise à jour : honorer l'ancienne promesse ?
- **Réponse (2026-12-09)** : proposition de l'étude validée : uniforme entière de 95 à 125 % inclus (moyenne 110 %), tirage déterministe au départ, caché jusqu'au retour, enregistré et stable au rechargement, aucun reroll ; probabilités et ordre de tirage des reliques inchangés ; anciennes expéditions honorées selon leur promesse. Baisse du brut moyen de 8,33 % acceptée. Valider déterminisme, migration et rythme par tests et simulations ; consigner le modèle dans la spécification mécanique avant intégration.

**Q9 — Les bonus de lieu après la troisième vie.** Tout est tenu dès la quatrième vie, quel que
soit le prix. Ajouter de la profondeur, un verbe qui les rachète, ou accepter ?
- **Réponse (2026-12-09)** : garder le fonctionnement actuel, pas de prix gonflés pour ralentir. Étudier ensuite : améliorations plus différenciées, conséquences environnementales, automatismes de rachat progressifs, articulation avec les territoires stabilisés. Rangs, coûts, effets ne bougent qu'après un problème observé en partie.

**Q10 — Les ~4 verbes réservés aux succès** (budget de 15, dont 11 à l'arbre) : les allouer
maintenant, ou attendre la vraie partie ?
- *Recommandation* : attendre.
- **Réponse (2026-12-09)** : attendre les premières mesures. Un verbe répond à un besoin réel (progression, confort, automatisation), jamais pour remplir le budget.

**Q11 — « Galeries connues » et « Tout le monde suit » plus tôt ?** Il faudrait amender le noyau
§6.1 (« pas avant l'assise V »).
- **Réponse (2026-12-09)** : position actuelle conservée. Mesurer quand ces actions deviennent pénibles, proposer un déplacement si nécessaire ; l'automatisation ne doit pas rendre inutile l'apprentissage des premières vies.

**Q12 — Le corps de l'alevin (#63).** Validez-vous les quatre associations corporelles de
`UI-UX-V2-CORPS-PHASE-A.md` et leurs paliers visuels ? La phase B (rangs corporels indépendants)
reste-t-elle écartée ?
- **Réponse (2026-12-09)** : les quatre associations validées comme base de la phase A : (1) Prendre plus fort → onde et éclat au toucher, seuils visuels 1, 4, 7, 10 ; (2) Apprendre à porter → teinte discrète du ventre, sans confusion avec croissance ou marques ; (3) Garde des reliques → reliques réellement tenues, sans surcharge ; (4) Grandir → apparence enrichie entre les quatre tailles, notamment niveaux 16 à 255. Seuils de prototype, pas de nouveaux seuils économiques. Pendeloques : lisibilité, pas quatre gros ornements. La phase B (améliorations corporelles à effet de jeu) reste une piste importante, après évaluation de la phase A.

**Q13 — L'historique des vies (#45).** Faut-il ajouter à la sauvegarde les espèces rencontrées et
le mana cumulé par vie (nouveau champ, migration) ?
- *Recommandation* : non pour l'instant ; « sans relevé » suffit.
- **Réponse (2026-12-09)** : non, aucune nouvelle donnée sauvegardée pour l'instant. Garder l'existant, dire « non relevé » quand nécessaire.

**Q14 — Monétisation.** Premium, cosmétique F2P ou épisodique ? Et l'avance rapide contre
publicité, à redéfinir avec la règle d'absence dégressive : la garde-t-on ?
- *Recommandation* : décider après la vraie partie ; ne rien coder avant.
- **Réponse (2026-12-09)** : reportée. Ni publicité, ni accélération payante, ni boutique, ni monnaie premium. Jamais de mécanisme qui pénalise la progression pour inciter à payer.

## D. Le royaume (#73 à #78)

Les questions ouvertes de `etudes/2026-12-09-inventaire-amenagements-du-royaume.md` §7.

**Q15 — #75, la découverte de l'abri.** Quel événement la déclenche : la première relique du Gour
(aléatoire, 0,30), le premier retour d'une expédition (nouveau compteur permanent), ou un seuil de
profondeur ? Et quel couple : A `lamproie → gour`, B `chabot → gour`, C `epinoche → gour` ?
- *Recommandation* : premier retour d'expédition (déterministe, pas de hasard sur un jalon) ;
  couple A, cohérent avec « accrochées aux parois ».
- **Réponse (2026-12-09)** : événement déterministe : premier retour réussi d'une expédition éligible des Lamproies vers le Gour, après les prérequis narratifs et la fondation du refuge. Jamais dépendant d'un tirage de relique. Les Lamproies proposent par un geste reconnaissable ; proposition conservée, le joueur choisit quand réaliser, emplacement fixe.

**Q16 — #75, l'abri et la renaissance.** Un voyage parti de l'abri survit-il à la renaissance ?
Le lieu du départ reste-t-il ouvert après la renaissance sans être recreusé ?
- **Réponse (2026-12-09)** : aménagement permanent, pas un point de renaissance. Acquisition et architecture conservées ; visible quand son lieu est ouvert ; galeries non stabilisées régressent ; expédition en cours annulée par la renaissance ; réveil au refuge ou à la halte stabilisée la plus profonde. Expéditions traversant les vies : plus tard, seulement si nécessaire.

**Q17 — #76, l'emplacement de la halte.** La frontière salée commence-t-elle à la Faille (GDD §6.5)
ou à la Saumure (Codex, chapitre `la-frontiere`) ?
- **Réponse (2026-12-09)** : la Saumure, conformément au Codex ; la Faille peut porter des indices environnementaux sans anticiper la Saumure. Harmoniser le GDD. La halte matérialise un changement majeur dans la capacité à stabiliser les profondeurs.

**Q18 — #76, le prix en Souffle.** Quelle règle de prix, sachant que les gains de Souffle passent de
5e2 à 1e69 en dix vies (prix relatif au gain de la vie ? au pic ?) ?
- **Réponse (2026-12-09)** : pas de prix fixe arbitraire. Coût fondé sur le Souffle normalement accessible à ce stade ; références à comparer : gain d'une renaissance représentative à cette profondeur, prix des améliorations permanentes accessibles, réserve après achats habituels. Prix définitif stable et lisible, qui ne monte pas avec l'épargne du joueur. Présenter plusieurs scénarios avant de fixer. Le Souffle stabilise un territoire découvert et creusé, jamais une profondeur inconnue.

**Q19 — #76, la durée du voyage.** Un voyage de 12 à 24 h doit-il produire la découverte, alors
qu'il dépasse la vie de référence ? Sinon, quelle expédition plus courte ?
- **Réponse (2026-12-09)** : pas d'attente obligatoire de 12 à 24 h pour un jalon du récit. Longues expéditions ordinaires conservées. Étudier un déclencheur déterministe (ex. expédition de reconnaissance scénarisée après la découverte de la frontière), durée justifiée par les mesures. Ne pas changer toutes les durées pour ce seul problème.

**Q20 — #78, les deux prérequis de l'alcôve.** Le refuge (#74) et quoi d'autre ?
- **Réponse (2026-12-09)** : (1) premier refuge définitivement fondé ; (2) Carapaces réellement rencontrées dans le récit de l'acte VIII. Ordre indifférent : l'alcôve devient disponible quand les deux sont réunis. Aucun indice sur les Carapaces avant leur révélation canonique.

**Q21 — #78 / #39, l'écaille.** Illustre-t-elle un nouveau chapitre du récit, ou une nouvelle forme
d'entrée du Carnet ? Et qui dessine l'arche (#74) en premier ?
- **Réponse (2026-12-09)** : l'écaille symbolise la mémoire du royaume : objet physique dans l'alcôve, silhouette de l'arche du refuge ; sa réalisation ouvre un chapitre illustré du Carnet ; pas une relique économique ; ni sixième rayon ni inventaire. L'arche est dessinée d'abord (refuge et Noue élargie), l'écaille en dérive.

## E. Récit et interface

**Q22 — Les textes provisoires.** Les 21 chapitres, leurs seuils, le générique, les textes du
refuge sont PROVISOIRES. Qui les valide, et dans quel ordre ?
- *Recommandation* : actes I à IV d'abord (ce qu'une vraie partie atteindra en premier).
- **Réponse (2026-12-09)** : structure narrative conservée, textes repris progressivement : (1) actes I-III, (2) acte IV, (3) actes V-VI, (4) actes VII-IX. L'agent propose plusieurs formulations, l'auteur valide les textes importants. Ne pas bloquer le développement sur les phrases provisoires.

**Q23 — #47, les intitulés** des sous-sections de « D'où viennent tes chiffres » (terminologie du
2026-12-08) : lesquels retenir ?
- **Réponse (2026-12-09)** : intitulés simples : Mana par toucher · Mana par seconde · Contenance · Acquis de séjour · Coûts et réductions (quand l'information existe). Conformes aux connaissances débloquées ; multiplicateurs et formules détaillés à la demande.

**Q24 — Import / export par fichier** (en plus du code d'une ligne) : à faire (P2) ou non ?
- **Réponse (2026-12-09)** : oui, en P2. Garder le code ; le fichier en alternative, format compatible avec les sauvegardes existantes. Validation de l'import, copie de secours et protection contre l'écrasement restent prioritaires.

**Q25 — Pictogrammes des six catégories de réglages** : souhaités ?
- **Réponse (2026-12-09)** : oui : iconographie commune aux six catégories, dans le style des pictogrammes du jeu ; les icônes complètent les textes sans les remplacer.

**Q26 — Après le générique (#105).** La mare continue (décidé). Voulez-vous des objectifs
facultatifs après la fin, ou une continuation sans objectif ?
- **Réponse (2026-12-09)** : le jeu continue librement. Objectifs facultatifs : compléter les collections, développer les territoires, finaliser des aménagements, observer les évolutions du monde, accomplissements supplémentaires. La fin du récit reste une vraie fin : ni nouvelle menace, ni progression infinie obligatoire, ni prestige supplémentaire.

**Q27 — Le PC est-il une cible de premier rang ?** Si oui, la vraie disposition PC en paysage (#26)
et le focus clavier visible (#51, #66) passent en P1.
- **Réponse (2026-12-09)** : oui, cible importante au même titre que tablettes et téléphones. Disposition dédiée en trois colonnes (mare centrale, panneau de gestion indépendant) ; navigation clavier, focus visible, fenêtres redimensionnées font partie de la qualité. Jamais une interface mobile agrandie.

**Q28 — Les sons de l'interface** (boutons, tiroirs) : en veut-on ?
- **Réponse (2026-12-09)** : oui, très discrets : ouverture / fermeture des panneaux, sélection, achat normal, action indisponible, achat ou découverte importante. Pas de fatigue pendant les achats successifs ; volumes et silence respectés.

**Q29 — Les notifications locales** (BACKEND lot 6), qui ne punissent pas l'absence : à faire, et
avec quels messages ?
- **Réponse (2026-12-09)** : oui à terme, facultatives et désactivées tant que le joueur ne les a pas activées. Exemples : expédition rentrée, découverte importante disponible, contenance atteinte. Rien de culpabilisant, aucune récompense perdue ; un événement réel ou une estimation présentée comme telle.

## F. Direction artistique et contenu

**Q30 — Les tribus III à VI.** Noms de tribu et de représentant, couleurs, comportements, textes :
tous provisoires. Pouvez-vous les valider (ou les corriger) lieu par lieu ? La fiche complète d'une
tribu (#31) attend ce contenu.
- **Réponse (2026-12-09)** : lieu par lieu, en reprenant les propositions existantes. Une fiche par tribu : nom d'espèce et de tribu, représentant, animal d'origine, dérivation fantastique, magie, silhouette et palette, comportement individuel et collectif, architecture ou empreinte, animation, texte du Carnet. Commencer par l'Aven, puis dans l'ordre des profondeurs ; validation par lots. Le provisoire n'est pas une validation.

**Q31 — Le héros qui s'éveille.** Restent à trancher : les seuils d'éveil (renaissances 1, 3, 6, 10
à l'essai), le partage du corps entre runes et marques, le dessin final.
- **Réponse (2026-12-09)** : seuils 1, 3, 6, 10 renaissances comme base. Quatre éveils distincts : runes, voile magique, étincelles et anneau, aura. Les marques gardent leur identité ; les runes restent surtout sur le corps pour ne pas masquer les nageoires. Quatre tailles et lignée artistique conservées. Pas de dieu ni de souverain prématuré. Seuils ajustables après la vraie partie.

**Q32 ⚑ — Qui produit le vrai dessin et les vrais sons ?** Vous, un artiste, ou le provisoire
généré par script le plus longtemps possible ? Cela fixe le rythme de toute la phase 5 et des tickets
bloqués « par l'art » (#43, #44, #59, #74…).
- **Réponse (2026-12-09)** : méthode hybride : l'agent produit prototypes, sprites de travail, déclinaisons, planches de comparaison, propositions sonores ; l'auteur valide la direction avant intégration définitive. Distinguer ressources provisoires, prototypes approuvés, définitives, et à droits vérifiés. Ne pas attendre un artiste externe ; fichiers remplaçables un à un. Aucune prestation payante sans validation.

**Q33 — #61, les sources Aseprite.** Les droits de diffusion sont-ils confirmés ? La planche de la
grenouille dorée est-elle validée pour import ?
- **Réponse (2026-12-09)** : poursuivre la dérivation. La grenouille dorée est candidate comme variante des grenouilles-chantres : vérifier la planche dans le rendu réel, ses animations, son contraste et sa cohérence avant import. Provenance et droits documentés avant toute publication commerciale ; une validation graphique ne vaut pas licence. Les autres créatures entrent selon leurs rôles canoniques.

**Q34 — #30, la Noue élargie.** Validez-vous les trois couches de décor et les seuils
(`etudes/2026-12-09-noue-elargie.md`) ? Quel lieu ensuite : le Gour ?
- **Réponse (2026-12-09)** : trois couches validées (géométrie naturelle, extensions de la vie, aménagements permanents). Seuils visuels validés comme base : 0-2 rangs cumulés 576 px, 3-7 636 px, 8-12 696 px, 13-18 756 px, ajustables après recette. Transformations de la vase, de l'herbier, des racines et de l'eau calme distinctes ; refuge et abords permanents, extensions temporaires qui régressent. Vérifier la nage à travers l'ancien bord, la lisibilité du passage, l'absence de couture. Le Gour ensuite, après validation complète de la Noue.

**Q35 — Les égarés** (BACKEND lot 4, lieux IV et V) : quand les produire, et qui écrit leurs textes ?
Le refuge (#74) les met en scène avant qu'ils existent comme espèces.
- **Réponse (2026-12-09)** : d'abord les égarés nécessaires à la vie du refuge, habitants d'ambiance non producteurs, personnalité lisible par leurs comportements et leur occupation du lieu. Espèces ou rôles économiques propres : plus tard, à part. L'agent propose textes et fiches artistiques, validés avant intégration.

**Q36 — Le téléphone de référence.** Sur quel appareil le plus modeste le jeu doit-il tenir (pour
le budget de lumières, la largeur de 360 px ou le repli à 320 px, #52) ?
- **Réponse (2026-12-09)** : confortable sur téléphones modestes. Cibles de conception : 390 px CSS (courant), 360 px (compact), 320 px (repli). Performances mesurées sur appareils réels ; fluidité et lisibilité avant lumières et effets. Modèle de référence choisi après l'inventaire des appareils.

**Q37 — Les builds natifs.** Quand installer les modules Android / iOS, et vise-t-on une
publication en magasin (et à quel horizon) ?
- **Réponse (2026-12-09)** : WebGL prioritaire. Android et iOS gardés comme objectifs à terme : test de faisabilité quand boucle, sauvegarde, interface mobile et performances seront stables. Ni date de publication ni frais de distribution avant.

---

## Où chaque décision est consignée

| Questions | Document |
|---|---|
| Q1 à Q7, Q9 à Q11, Q22, Q30, Q32 | `ROADMAP.md` (méthode, états des tickets, phases) |
| Q3, Q9, Q14, Q16, Q17, Q26, Q29 | `GDD.md`, journal, amendement du 2026-12-09 (bis) |
| Q8 | `etudes/RENDEMENT-EXPEDITIONS.md` §6 et spec `2026-11-27-expeditions-et-reliques-design.md` |
| Q12 | `UI-UX-V2-CORPS-PHASE-A.md` §4 |
| Q15, Q16, Q18 à Q21, Q35 | spec `2026-12-09-premier-refuge-permanent-design.md`, §10 ; `etudes/2026-12-09-inventaire-amenagements-du-royaume.md` §7 |
| Q31 | `CODEX.md` §2, « L'éveil du héros (2026-12-09) » |
| Q34 | `etudes/2026-12-09-noue-elargie.md` |
| Q13, Q23 à Q25, Q27, Q28, Q36, Q37 | `UI-UX-V2-ARBITRAGES.md`, « Décisions de l'auteur du 2026-12-09 » |
| Q5 | `docs/CI.md` |
