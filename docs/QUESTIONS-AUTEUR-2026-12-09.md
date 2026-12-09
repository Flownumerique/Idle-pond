# Questions pour l'auteur — 2026-12-09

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
- **Réponse** :

**Q2 — `ROADMAP.md`.** Elle date du 2 décembre.
- a) La réécrire en reprenant `ROADMAP-TICKETS.md`.
- b) Garder les deux : `ROADMAP.md` journal des chantiers, `ROADMAP-TICKETS.md` ordre des tickets.
- *Recommandation* : a), en gardant les décisions et les résultats négatifs de l'ancienne.
- **Réponse** :

**Q3 — La règle d'engagement (GDD §12).** Elle a été levée pour les lieux II à VI. S'applique-t-elle
aux systèmes du royaume ? Concrètement : pas de #75, #76, #78 avant que le refuge (#74) ait été
joué sur une vraie partie.
- *Recommandation* : oui.
- **Réponse** :

**Q4 — Les tickets de conception du 9 décembre (#83 à #123).** Les traiter maintenant
(documents), ou les geler jusqu'à la sortie de la phase 3 ?
- *Recommandation* : geler les P2 ; n'ouvrir les P1 qu'après le refuge joué. Exception possible :
  #114 (catalogue commun), utile à #75-#78.
- **Réponse** :

**Q5 ⚑ — Qui fait tourner Unity, et la CI.** Les suites ne tournent qu'en local, sur le PC de
l'auteur.
- Pouvez-vous lancer les suites et les captures après chaque lot (ou laisser une session MCP for
  Unity le faire) ?
- Faut-il chercher à rétablir une CI (licence Unity Pro / build server, ou runner auto-hébergé sur
  le PC) ?
- **Réponse** :

**Q6 ⚑ — Les appareils réels.** Quels appareils sont disponibles pour la recette : iPhone à
encoche, petit Android, tablette, navigateurs (Safari iOS, Chrome Android) ?
- **Réponse** :

## B. Jouer et mesurer

**Q7 ⚑ — La vraie partie.** Quand commence-t-elle, sur quel appareil, et qui joue (vous seul, ou
aussi des joueurs extérieurs sans explication) ? Le critère « 1 à 5 semaines pour quinze vies »
reste-t-il la cible à confirmer ?
- *Recommandation* : vous, sur téléphone, dès la sortie de la phase 0 ; puis deux ou trois
  joueurs neufs pour #20 et #21 (« montrer son alevin sans explication »).
- **Réponse** :

## C. Économie

**Q8 — Le rendement des expéditions (#65).** L'étude est livrée
(`etudes/RENDEMENT-EXPEDITIONS.md`).
- Distribution : facteur fixe 1,20 actuel / uniforme 0,95–1,25 / pondérée ?
- Tirage : caché au départ ou à l'arrivée ?
- Voyages déjà en cours à la mise à jour : honorer l'ancienne promesse ?
- **Réponse** :

**Q9 — Les bonus de lieu après la troisième vie.** Tout est tenu dès la quatrième vie, quel que
soit le prix. Ajouter de la profondeur, un verbe qui les rachète, ou accepter ?
- **Réponse** :

**Q10 — Les ~4 verbes réservés aux succès** (budget de 15, dont 11 à l'arbre) : les allouer
maintenant, ou attendre la vraie partie ?
- *Recommandation* : attendre.
- **Réponse** :

**Q11 — « Galeries connues » et « Tout le monde suit » plus tôt ?** Il faudrait amender le noyau
§6.1 (« pas avant l'assise V »).
- **Réponse** :

**Q12 — Le corps de l'alevin (#63).** Validez-vous les quatre associations corporelles de
`UI-UX-V2-CORPS-PHASE-A.md` et leurs paliers visuels ? La phase B (rangs corporels indépendants)
reste-t-elle écartée ?
- **Réponse** :

**Q13 — L'historique des vies (#45).** Faut-il ajouter à la sauvegarde les espèces rencontrées et
le mana cumulé par vie (nouveau champ, migration) ?
- *Recommandation* : non pour l'instant ; « sans relevé » suffit.
- **Réponse** :

**Q14 — Monétisation.** Premium, cosmétique F2P ou épisodique ? Et l'avance rapide contre
publicité, à redéfinir avec la règle d'absence dégressive : la garde-t-on ?
- *Recommandation* : décider après la vraie partie ; ne rien coder avant.
- **Réponse** :

## D. Le royaume (#73 à #78)

Les questions ouvertes de `etudes/2026-12-09-inventaire-amenagements-du-royaume.md` §7.

**Q15 — #75, la découverte de l'abri.** Quel événement la déclenche : la première relique du Gour
(aléatoire, 0,30), le premier retour d'une expédition (nouveau compteur permanent), ou un seuil de
profondeur ? Et quel couple : A `lamproie → gour`, B `chabot → gour`, C `epinoche → gour` ?
- *Recommandation* : premier retour d'expédition (déterministe, pas de hasard sur un jalon) ;
  couple A, cohérent avec « accrochées aux parois ».
- **Réponse** :

**Q16 — #75, l'abri et la renaissance.** Un voyage parti de l'abri survit-il à la renaissance ?
Le lieu du départ reste-t-il ouvert après la renaissance sans être recreusé ?
- **Réponse** :

**Q17 — #76, l'emplacement de la halte.** La frontière salée commence-t-elle à la Faille (GDD §6.5)
ou à la Saumure (Codex, chapitre `la-frontiere`) ?
- **Réponse** :

**Q18 — #76, le prix en Souffle.** Quelle règle de prix, sachant que les gains de Souffle passent de
5e2 à 1e69 en dix vies (prix relatif au gain de la vie ? au pic ?) ?
- **Réponse** :

**Q19 — #76, la durée du voyage.** Un voyage de 12 à 24 h doit-il produire la découverte, alors
qu'il dépasse la vie de référence ? Sinon, quelle expédition plus courte ?
- **Réponse** :

**Q20 — #78, les deux prérequis de l'alcôve.** Le refuge (#74) et quoi d'autre ?
- **Réponse** :

**Q21 — #78 / #39, l'écaille.** Illustre-t-elle un nouveau chapitre du récit, ou une nouvelle forme
d'entrée du Carnet ? Et qui dessine l'arche (#74) en premier ?
- **Réponse** :

## E. Récit et interface

**Q22 — Les textes provisoires.** Les 21 chapitres, leurs seuils, le générique, les textes du
refuge sont PROVISOIRES. Qui les valide, et dans quel ordre ?
- *Recommandation* : actes I à IV d'abord (ce qu'une vraie partie atteindra en premier).
- **Réponse** :

**Q23 — #47, les intitulés** des sous-sections de « D'où viennent tes chiffres » (terminologie du
2026-12-08) : lesquels retenir ?
- **Réponse** :

**Q24 — Import / export par fichier** (en plus du code d'une ligne) : à faire (P2) ou non ?
- **Réponse** :

**Q25 — Pictogrammes des six catégories de réglages** : souhaités ?
- **Réponse** :

**Q26 — Après le générique (#105).** La mare continue (décidé). Voulez-vous des objectifs
facultatifs après la fin, ou une continuation sans objectif ?
- **Réponse** :

**Q27 — Le PC est-il une cible de premier rang ?** Si oui, la vraie disposition PC en paysage (#26)
et le focus clavier visible (#51, #66) passent en P1.
- **Réponse** :

**Q28 — Les sons de l'interface** (boutons, tiroirs) : en veut-on ?
- **Réponse** :

**Q29 — Les notifications locales** (BACKEND lot 6), qui ne punissent pas l'absence : à faire, et
avec quels messages ?
- **Réponse** :

## F. Direction artistique et contenu

**Q30 — Les tribus III à VI.** Noms de tribu et de représentant, couleurs, comportements, textes :
tous provisoires. Pouvez-vous les valider (ou les corriger) lieu par lieu ? La fiche complète d'une
tribu (#31) attend ce contenu.
- **Réponse** :

**Q31 — Le héros qui s'éveille.** Restent à trancher : les seuils d'éveil (renaissances 1, 3, 6, 10
à l'essai), le partage du corps entre runes et marques, le dessin final.
- **Réponse** :

**Q32 ⚑ — Qui produit le vrai dessin et les vrais sons ?** Vous, un artiste, ou le provisoire
généré par script le plus longtemps possible ? Cela fixe le rythme de toute la phase 5 et des tickets
bloqués « par l'art » (#43, #44, #59, #74…).
- **Réponse** :

**Q33 — #61, les sources Aseprite.** Les droits de diffusion sont-ils confirmés ? La planche de la
grenouille dorée est-elle validée pour import ?
- **Réponse** :

**Q34 — #30, la Noue élargie.** Validez-vous les trois couches de décor et les seuils
(`etudes/2026-12-09-noue-elargie.md`) ? Quel lieu ensuite : le Gour ?
- **Réponse** :

**Q35 — Les égarés** (BACKEND lot 4, lieux IV et V) : quand les produire, et qui écrit leurs textes ?
Le refuge (#74) les met en scène avant qu'ils existent comme espèces.
- **Réponse** :

**Q36 — Le téléphone de référence.** Sur quel appareil le plus modeste le jeu doit-il tenir (pour
le budget de lumières, la largeur de 360 px ou le repli à 320 px, #52) ?
- **Réponse** :

**Q37 — Les builds natifs.** Quand installer les modules Android / iOS, et vise-t-on une
publication en magasin (et à quel horizon) ?
- **Réponse** :
