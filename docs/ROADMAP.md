# IdlePond — la roadmap

**Tenue à jour le** : 2026-12-09 (réécrite après les réponses de l'auteur,
[`QUESTIONS-AUTEUR-2026-12-09.md`](QUESTIONS-AUTEUR-2026-12-09.md)).
**Objet** : ce qui reste à faire, dans l'ordre, et pourquoi cet ordre. C'est **la** roadmap.
[`ROADMAP-TICKETS.md`](ROADMAP-TICKETS.md) en est l'annexe opérationnelle : l'état de chaque
ticket, tenu avec les étiquettes GitHub ; elle ne fixe aucun ordre à elle seule.
**Ce document churne.** Le Codex ne bouge presque jamais ; celui-ci bouge à chaque chantier fini.
Ne jamais y écrire de définition (elle irait dans `CODEX.md`), ni de mesure (elle irait dans
`RESULTATS.md` ou le commentaire de sa constante). L'ancienne roadmap, avec son historique, est
archivée : [`archive/ROADMAP-2026-12-02.md`](archive/ROADMAP-2026-12-02.md).

---

> **2026-12-14 : l'ordre de travail suit désormais
> [`etudes/2026-12-14-roadmap-proposee.md`](etudes/2026-12-14-roadmap-proposee.md)**, validé par
> l'auteur : A preuve (recette, runner) · B vraie partie · C un lot d'arbitrages économiques puis de
> code · D refuge vécu, puis le Gour. Les phases ci-dessous restent la carte des tickets.
> La [consolidation des 25 sujets](etudes/2026-12-14-consolidation-des-decisions.md) indexe les études,
> distingue décisions et arbitrages, et précise les critères de passage sans modifier cet ordre.

## Le cap

**Un jeu réellement jouable, cohérent et agréable, avant de multiplier les mécaniques**
(décision de l'auteur du 2026-12-09). Quatre axes :

1. **Consolider et mesurer** le jeu existant.
2. **Terminer l'expérience UI/UX** principale.
3. **Livrer le premier refuge** comme tranche verticale complète.
4. **Produire progressivement** le contenu artistique et narratif définitif.

Les études et les prototypes avancent en parallèle. On **n'empile pas** de nouveaux systèmes
économiques ou de persistance sur des fondations non vérifiées.

## Où on en est

| | État |
|---|---|
| Contenu | Six lieux jouables (la Noue, le Gour, l'Aven, la Fosse, la Faille, la Saumure), 62 paliers, 21 tribus, 118 succès, 23 chapitres, la fin (offrandes, générique, la mare continue). Tribus III à VI, textes, seuils du récit : **provisoires**. |
| Interface | Écran téléphone en portrait (mare au centre, dock, volet à trois hauteurs), paysage, trois cadrages, carte des profondeurs, Carnet, œuf, réglages en six catégories. Vague UI/UX V2 des 8 et 9 décembre (PR #54 à #129). |
| Royaume | Première tranche du refuge sous les racines (PR #128) et Noue élargie (PR #129) : dans le code, pas encore vécues en partie. |
| Vérifié | Cinq niveaux distincts (décision du 2026-12-10, `docs/CI.md`) : **1. tests purs** .NET 8 : **479 réussis** (2026-12-10) ; **2. compilation Unity** : réussie (build WebGL du 2026-12-11) ; **3. tests dans Unity** : en local le 2026-12-11, EditMode 1075/1084 et PlayMode 102/104 réussis, 0 échec (PR #142) ; **4. recette WebGL** : gabarit réussi (15 scénarios), build à jouer ; **5. appareils réels** : à faire. Des tests purs réussis ne valident pas une fonctionnalité Unity. |
| Vraie partie | **Aucune.** Le relevé (`journal.jsonl`, `outils/lire_releve.py`) est prêt depuis le 2026-12-02. |
| Validation automatique | `.github/workflows/tests.yml` (`docs/CI.md`) : tests purs .NET et gabarit sur runner GitHub à chaque push ; Unity sur un runner auto-hébergé **à installer** sur le PC. |
| Lot du 2026-12-10 | Livrés sans passage dans Unity, **à recetter** : fichier de partie (#137), sons d'interface (#136), clavier et volet épinglé au PC (#135), mesure des performances (#52), pictogrammes des réglages (#66), attente de la pierre (#56), récit des actes I–III au « tu » (#132) ; planificateur pur des rappels (#138, sans programmation). Rédigés, **à valider** : fiches des tribus III à VI (#131), matrice de game feel (#59), planche des éveils (#134), variantes des textes I–III (#132), égarés d'ambiance (#133). |
| Décisions du 2026-12-10 (soir) | Appliquées : tribus III à VI validées (#131) et textes longs de l'Aven ; récit au « tu » à tous les actes (#132) ; éveils redessinés (#134) ; vibrations hiérarchisées (25 ms croissance, 40 ms nouveau stade) ; attente de Dédier sur sa vraie condition (#56) ; rappels réconciliés (#138) ; pictogrammes retouchés (#66) ; prototypes des égarés (#133) ; préparation du runner Unity (#130). Codex v1.8. |
| Prototype | WebGL (navigateur, Vercel à la main : `PUBLIER.md`), Windows. Android / iOS : plus tard (ci-dessous). |

---

## La méthode

### Les états d'un ticket

Chaque ticket ouvert porte une étiquette d'état et une de priorité (`P0` consolider, `P1` utile
maintenant, `P2` backlog sans implémentation).

| État | Sens |
|---|---|
| **à concevoir** | Étude, document ou arbitrage à produire. Pas de code. |
| **prêt à développer** | Décidé et spécifié ; on peut coder. |
| **en développement** | Du code reste à écrire pour satisfaire les critères initiaux. |
| **en attente d'art** | Code terminé ; reste un travail artistique, porté par un ticket d'art lié. |
| **en attente de recette** | Code terminé ; manque la recette sur build ou sur appareil réel. Ce n'est **pas** une validation complète. |
| **terminé** | Critères initiaux remplis et recette faite : le ticket se ferme. |

La description initiale d'un ticket ne se réécrit pas : l'état courant s'ajoute en commentaire
(« État au … » : travail restant, PR associées, tests effectués). L'historique des exigences
reste entier.

### Ce qui se décide seul, ce qui s'arbitre

- **Se tranchent de façon autonome** : les détails d'implémentation réversibles.
- **Se documentent et se soumettent à l'auteur**, regroupés : les nouvelles règles économiques,
  les modifications importantes du récit, les nouveaux systèmes, toute nouvelle persistance.
- Aucune constante, aucune partie de référence ne bouge sans arbitrage consigné.
- **Règle d'engagement** (GDD §6.2, étendue au royaume le 2026-12-09) : rien n'est produit avant que
  ce qui précède ait été mesuré. Le premier refuge est développé, intégré, testé et **vécu dans une
  partie** avant tout aménagement permanent suivant ; la conception documentaire et les prototypes
  graphiques de ceux-ci peuvent avancer.

### Les ressources artistiques et sonores

Méthode hybride (Q32) : l'agent produit prototypes, sprites de travail, déclinaisons, planches de
comparaison et propositions sonores ; l'auteur valide la direction avant intégration définitive.
Quatre statuts à ne jamais confondre : **provisoire**, **prototype approuvé**, **définitif**,
**droits vérifiés** (une validation graphique ne vaut pas licence). Les fichiers se remplacent un
à un, au nom exact (`docs/da/gabarits.md`). On n'attend pas un artiste externe ; aucune prestation
payante sans validation.

### La validation

- Tests rapides (compilation, EditMode, gabarit) après chaque lot ; suite complète (PlayMode,
  captures) avant les fusions importantes et les publications ; build WebGL avant publication.
  Voir `docs/CI.md`.
- Recette sur matériel réel, dans cet ordre : iPhone (Safari), iPad (Safari), ordinateur (Chromium),
  Android (Chrome) dès qu'un appareil est disponible. L'émulation couvre les tailles d'écran ; elle
  ne remplace pas le matériel. Inventaire exact des appareils à compléter avec l'auteur.
- Largeurs de conception : **390 px CSS** (courant), **360** (compact), **320** (repli). Le PC est
  une cible de premier rang : disposition dédiée en trois colonnes, clavier, focus visible.

---

## Les phases

L'état de chaque ticket est dans l'annexe ; ici, l'ordre et ce qui conditionne chaque phase.

### Phase 0 — Consolider · P0

Que `main` compile, passe ses suites et se joue dans un navigateur.

1. Installer le runner et faire tourner la suite complète (#130) ; corriger les régressions.
2. Recette WebGL (#53) sur le build publié : version (#48), chargement (#49), sauvegarde (#50),
   zones sûres et cibles (#51), performances (#52).

**Sortie** : suites vertes, rapport de recette avec ses « non testé », un build assez stable pour la
vraie partie.

### Phase 1 — Jouer et mesurer · P1

**La vraie partie** (Q7) commence dès la sortie de la phase 0 : une partie principale **naturelle**,
sur téléphone, sans accélération ni ressource modifiée. En parallèle, des **sauvegardes de test
avancées** vérifient profondeurs, renaissances et refuge sans attendre des semaines. À terme, deux
ou trois joueurs extérieurs qui ne connaissent pas le jeu (#20, #21).

Tickets : #110 (protocole et qualité des sessions), #21 (temps jusqu'à la première descente),
#104 (rythme des découvertes), #115 (rester ou renaître).

« Une à cinq semaines pour une quinzaine de vies » reste une **hypothèse**, à confronter à la
progression réelle et au plaisir de jouer.

### Phase 2 — La mare lisible · P0 à P2

En parallèle de la phase 1 dès la sortie de la phase 0. L'essentiel du code existe.

- **P0** : achats, attente et causes de blocage (#56) ; design system, HUD, révélation de la
  navigation (#55).
- **P1** : ligne et fiche d'espèce (#31) ; trois cadrages et pan dans la Noue élargie (#28, #29,
  #34) ; carte (#41) ; disposition PC en trois colonnes (#135) ; game feel (#59) ; accueil et
  réglages, pictogrammes des six catégories (#66) ; reprise du contexte (#124) ; recette de #20,
  #22 ; art de l'éclosion (#140, pour #44) et du retour d'expédition (#141, pour #43).
- **P2** : #39, #45, #46, #57 ; sons d'interface très discrets (#136) ; import / export par
  fichier (#137).

Décisions qui s'y appliquent : intitulés de « D'où viennent tes chiffres » (Q23 : Mana par
toucher, Mana par seconde, Contenance, Acquis de séjour, Coûts et réductions) ; aucune nouvelle
donnée sauvegardée pour l'historique des vies (Q13).

### Phase 3 — Le premier refuge · P1

La tranche verticale du royaume, jusqu'à être vécue dans une partie.

1. **La Noue élargie** (#30) : trois couches et seuils validés (Q34) ; recette DA dans Unity.
2. **Le refuge** (#73, #74, #77) : l'arche dessinée en deux états (avant tout dérivé), les égarés
   d'ambiance (#133), la première éclosion au refuge (avec #44 et #140), le premier retour à la Noue.
3. **Fiche de territoire** de la Noue (#116) ; **catalogue commun** des événements et prérequis
   (#114), en document, sans moteur générique.
4. **Ensuite seulement**, une fois le refuge vécu : l'abri des départs (#75), la halte de la Saumure
   (#76), l'alcôve des Carapaces (#78). Leurs décisions sont prises (spec du refuge, §11) ; leur
   conception et leurs prototypes graphiques peuvent avancer.

Puis le **Gour** comme deuxième environnement enrichi, après validation complète de la Noue.

### Phase 4 — Les arbitrages économiques · P1

- **Rendement des expéditions** (#65) : décidé (Q8), consigné dans la spec, **implémenté** le
  2026-12-09 et vérifié sous .NET (déterminisme, migration, parité ; rythme inchangé, Finding 16) ;
  **en attente de recette** dans Unity (aperçu et retour à l'écran).
- **Corps de l'alevin** (#63) : les quatre associations de la phase A sont validées (Q12) ;
  prototypes visuels. Phase B après évaluation de la phase A.
- **Attendre les mesures** de la phase 1 avant de toucher : les bonus de lieu après la troisième
  vie (Q9 — pas de prix gonflés ; à étudier ensuite : améliorations différenciées, conséquences
  environnementales, automatismes de rachat, territoires stabilisés), les ~4 verbes réservés aux
  succès (Q10), la place de « Galeries connues » et « Tout le monde suit » (Q11).
- **Monétisation** : reportée (Q14). Ni publicité, ni accélération payante, ni boutique, ni monnaie
  premium.

### Phase 5 — Contenu et direction artistique · en continu

- **Tribus III à VI** : une fiche de validation par tribu, lieu par lieu, l'Aven d'abord (#131).
- **Textes du récit** repris par lots : actes I-III, IV, V-VI, VII-IX (#132).
- **Éveil du héros** : runes, voile, étincelles et anneau, aura, aux renaissances 1, 3, 6, 10
  (#134 ; Codex §2).
- **Égarés** du refuge (#133), puis, à part, leurs rôles propres (BACKEND lot 4).
- Sources Aseprite et grenouille dorée (#61) ; personnalité des espèces (#42) ; identité des
  reliques (#102) ; des territoires (#89) ; identité musicale (#109).
- Le dessin de la pierre, le son d'offrande, les vrais sons, les ambiances des lieux III à VI.

### Phase 6 — Le royaume, en études

Les propositions du 9 décembre sont gardées. **P1** (études utiles au refuge, à la progression, à la
cohérence) : #83, #84, #86, #87, #98, #99, #100, #108, #122. **P2** (backlog, aucune
implémentation) : #85, #88, #90, #91, #92, #101, #103, #105, #123.
Après le générique (#105, Q26) : continuation libre et objectifs facultatifs ; la fin reste une
vraie fin, sans menace nouvelle, progression infinie obligatoire ni prestige supplémentaire.

---

## La réserve

| | Note |
|---|---|
| Builds Android / iOS (#139) | Faisabilité quand boucle, sauvegarde, interface mobile et performances seront stables ; ni date ni frais avant. |
| Notifications locales (#138) | Facultatives, désactivées par défaut, jamais culpabilisantes. |
| Temples et alliés, portails, découplage des chapitres, miracles (gelés `[P26]`), défiscalisation | Conçus au GDD, jamais construits ; aucun n'est bloquant. La branche Construction de l'arbre reste muette sans eux. |

## La dette courante

Gardée par un test (`CaptationTests`) : `ECHELLE_DE_PRODUCTION` n'a pas de ligne dans les détails de
captation et du toucher ; le test tombe dès qu'elle quitte 1.

## Gelé

**`plancher-de-cadence.test.ts`, le test `PARQUÉ`.** Il échoue, c'est voulu, et il ne ferme qu'à une
« tâche 13 » qui résoudra les nombres décidant de l'atteignabilité des succès. Son propre commentaire
démontre qu'aucune valeur de `DEBIT_HEROS` (aujourd'hui `DEBIT_AMBIANT`) ne peut le satisfaire, et
que jouer *mieux* aggrave le trou. **Ne pas le « réparer ».**

## Comment cette roadmap se tient à jour

Un chantier fini est **retiré**, pas coché : son récit vit dans l'historique git, les specs et
`amendement-v1.1.md`. Ce qu'on apprend en le faisant (une mesure, un dead end, un levier qui ne
marche pas) va dans le commentaire de la constante qu'il contraint, jamais seulement ici. L'annexe
des tickets suit leurs étiquettes GitHub.
