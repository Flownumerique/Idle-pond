# Consolidation — décisions et passage au développement
Date : 2026-12-14. Statut : consolidation documentaire, pas nouvelle règle. Les 25 sujets ont reçu un accord de direction pour poursuivre ; les chiffres, prérequis, nouvelles persistances et modifications de mécanique ne sont pas validés en bloc. L'ordre A→D de la [roadmap déjà validée](2026-12-14-roadmap-proposee.md) reste celui de [ROADMAP](../ROADMAP.md) ; ce document n'est pas une seconde roadmap. [Annexe des tickets](../ROADMAP-TICKETS.md) resynchronisée sur les étiquettes GitHub. [PRESEANCE](../PRESEANCE.md) s'applique ; aucune référence, constante, mécanique ou save modifiée, aucun test exécuté ici.

## 1. État de départ
Recherche GitHub des issues ouvertes le 14 décembre : 78 (P0 9, P1 48, P2 21). Étiquettes : 37 à concevoir, 2 prêts à développer, 11 en développement, 5 en attente d'art, 23 en attente de recette. Neuf lignes de l'annexe divergentes réalignées ; les états sont ceux des issues et non une certification de réalisation. Aucun ticket fermé, aucun nouveau ticket, aucune étiquette changée lors de cette consolidation. Le build 75b8d3c et les suites EditMode 1115/1132, PlayMode 114/117, zéro échec sont rapportés par la roadmap proposée ; non revérifiés dans cette session. Les cinq niveaux de preuve de CI restent distincts. Les essais ponctuels sur Vercel ne remplacent pas un rapport #53 complet ni un relevé de partie naturelle #110. Ne pas déclarer une partie ou un appareil recetté sur cette base.

## 2. Index des 25 sujets et leur suite
| Sujet | Source | Ticket(s) | Travail restant / priorité de passage |
|---|---|---|---|
| 1. Achats territoriaux | [revue §1](2026-12-12-revue-des-systemes-de-progression.md) | #162 #116 | C, conversion quatre achats Noue et prix d'entrée ; pic à arbitrer |
| 2. Techniques | [revue §2](2026-12-12-revue-des-systemes-de-progression.md) | #163 | C, rangs et Patience à trancher |
| 3. Connaissances | [revue §3](2026-12-12-revue-des-systemes-de-progression.md) | #164 #99 | C, soulager reconquête, preuve de première rencontre |
| 4. Souffle | [revue §4](2026-12-12-revue-des-systemes-de-progression.md) | #165 | C, courbe séjour et eau ; pas de monnaie nouvelle |
| 5. Corps | [revue §5](2026-12-12-revue-des-systemes-de-progression.md) | #63 #134 | A/D, vérifier les calques et stades déjà intégrés |
| 6. Reliques et voyages | [revue](2026-12-12-revue-des-systemes-de-progression.md) | #43 #65 #84 #102 | A pour existant, mission/pitié RNG à arbitrer après D |
| 7. Civilisation | [revue](2026-12-12-revue-des-systemes-de-progression.md) | #73–#78 #91 #92 | D, refuge réel d'abord |
| 8. Noue | [fiche](2026-12-12-fiche-territoire-noue.md) | #30 #116 #162 | pilote C/D ; nouveaux rangs gelés |
| 9. Gour | [fiche](2026-12-12-fiche-territoire-gour.md) | #75 #89 #116 | après validation Noue ; Lamproies pour abri |
| 10. Aven | [fiche](2026-12-12-fiche-territoire-aven.md) | #89 #116 #131 | enrichir après Gour, pas de nouveau moteur |
| 11. Fosse | [fiche](2026-12-12-fiche-territoire-fosse.md) | #89 #116 #133 | identité/refuge, pas de nouvelle profondeur |
| 12. Faille | [fiche](2026-12-12-fiche-territoire-faille.md) | #89 #116 #91 | après pilotes, aucun artisanat |
| 13. Saumure | [fiche](2026-12-12-fiche-territoire-saumure.md) | #76 #89 #105 #116 | halte après refuge vécu et arbitrage |
| 14. Faune | [étude](2026-12-12-mare-vivante-faune-et-variantes.md) | #88 | choisir un pilote, preuve d'observation à arbitrer |
| 15. Phénomènes | [étude](2026-12-12-mare-vivante-phenomenes.md) | #85 | A : cinq phénomènes déjà codés selon roadmap, recette ; pas de réimplémentation |
| 16. Mystères | [étude](2026-12-12-mare-vivante-mysteres.md) | #86 #114 | arbitrer registre d'observation, choisir un seul pilote |
| 17. Interactions | [étude](2026-12-13-mare-vivante-interactions.md) | #90 #122 #51 | un geste cosmétique, arbitrer pan/toucher |
| 18. Vie collective | [étude](2026-12-13-mare-vivante-vie-collective.md) | #108 #77 | scène réelle #77 en premier, aucun groupe autonome |
| 19. Synergies | [étude](2026-12-13-mare-vivante-synergies-et-revisites.md) | #83 #87 #91 | après refuge et missions, observatoire candidate Gour |
| 20. Rythme des vies | [01](2026-12-13-equilibrage-01-rythme-des-vies.md) | #104 #110 #21 | B : relevés naturels, F17–22 déjà lus |
| 21. Renaissances | [02](2026-12-13-equilibrage-02-renaissances.md) | #115 #165 #58 | C : conserver choix volontaire et expliquer rendement |
| 22. Coûts et rentabilité | [03](2026-12-13-equilibrage-03-couts-et-rentabilite.md) | #162 #163 #116 | C : premier rang accessible ; traiter échelle, pas relancer mesures identiques |
| 23. Découvertes | [04](2026-12-14-equilibrage-04-decouvertes.md) | #104 #114 #164 | B/C : carte62 existante, tester signaux et reconquête |
| 24. Stabilisation | [05](2026-12-14-equilibrage-05-civilisation-et-stabilisation.md) | #73 #76 #84 | D puis étude prix, délai et Souffle ; 55 candidat |
| 25. Fin et accomplissement | [06](2026-12-14-equilibrage-06-fin-et-accomplissement.md) | #105 #104 #110 | A pour fixture/générique, B pour durée des dons, contenu additionnel P2 |

## 3. Décisions déjà contraignantes (pas à redemander)
- Codex, chemin unique, neuf actes, pas de dieu jouable, pas de septième territoire. Les 62 creux et 21 tribus restent. Le registre Chapitres contient **23** entrées (9 I–III, 3 IV dont L'arche tient, 2 V, 2 VI, 3 VII, 3 VIII, 1 IX). Ancien chiffre 21 de la roadmap et 22 de l'étude 06 corrigés dans le présent inventaire ; pas de changement de chapitre.
- Refuge : Q3 et D1–D14, emplacement Noue6, découverte Un endroit, prix mana facteur0,3 ancré37, réveil6. Renaissances volontaires, tribus et achats mana reset. Aucun autre aménagement avant refuge vécu.
- [Questions auteur 9 décembre](../QUESTIONS-AUTEUR-2026-12-09.md) Q15–Q21 : abri au premier retour réussi éligible des **Lamproies vers le Gour** après refuge et prérequis, sans RNG, pas de réveil ; voyage annulé à renaissance. Halte en **Saumure**, prix Souffle déterminé par mesure et fixe une fois arrêté, aucune profondeur inconnue stabilisée, pas d'attente obligatoire de 12–24h. Creux54 seulement témoin de mesure, 55 hypothèse préférée en Saumure. Alcôve après refuge et rencontre réelle Carapaces à VIII dans n'importe quel ordre, réalisation ouvre chapitre illustré, pas relique.
- Q26 et décision 2 décembre : huit dons selon seuils existants, générique puis mare continue ; objectifs facultatifs, pas de prestige supplémentaire. La continuation ne doit pas déclencher une stabilisation gratuite.
- [Décisions 10 décembre](../DECISIONS-AUTEUR-2026-12-10.md) : silhouettes et représentants, éveils1/3/6/10, héros doré reconnaissable, récit au tu, égarés non producteurs, notifications facultatives, architecture fixe et distinction des états de l'arche. Les directions acceptées ensuite ne remplacent pas ces règles.
- Direction acceptée : achats de lieu production locale uniquement, techniques coûts/confort, arbre acquis par usage, mana/Souffle distincts, pas de prix dynamique, premières découvertes manuelles, peuples proposent et joueur construit. Modalités et valeurs à arbitrer avant code. Les mesures F21 montrent que la production a un effet durable **via pic/densité/Souffle**, même si le mana utilisable et la durée restent presque inchangés. Ne pas conclure à une absence totale d'effet économique.

## 4. Lot C — décisions encore à prendre (recommandations, non validées)
Reprendre les 12 choix de la [roadmap §3](2026-12-14-roadmap-proposee.md), les fermer ensemble et reporter dans noyau/amendements avant code. Chaque point a un test et une comparaison ciblée ; régénération des références une seule fois après accord explicite, pas de mise à jour automatique pour masquer régression.
| Lot | Arbitrage recommandé | Critère de sortie |
|---|---|---|
| C1 | Rythme libre (F22), expliquer rendement décroissant dans l'œuf au-delà d'environ90%, sans seuil forcé | afficher réel avant/après ; aucune renaissance automatique, même à gain nul |
| C2 | Échanger Galeries connues et La file (rangs3/5), respecter IDs et acquis ; « connue » = réellement accueillie, nouvelle preuve persistante | creux anciens automatisables dès acquisition, aucun premier accueil auto ; décider migration honnête et état des anciens nœuds |
| C3 | Pause générale des automatismes, pas de catégories/réserve complexes avant preuve | pause immédiatement effective, aucune première action permanente automatique ; arbitrer rachat d'un bonus jamais acheté (règle actuelle permet) |
| C4 | Apprendre à porter : ratio prix ×100 plutôt que ×100000, garder 10 rangs et part10% | comparer F19 et nouvelle partie, effet ressenti plus tôt, pas de modification de τ de base |
| C5 | Améliorer l'eau : facteur global additif 1+0,05r sur débit des tribus, pas toucher/ambiant ; garde des reliques inchangée pour l'instant | rangs anciens conservés après arbitrage, effet partout, pic/Souffle mesurés |
| C6 | 4 achats Noue production seule additive, ancrer rang1 bas et accessible à première visite ; prix fixe ; ratio ×3 à comparer à ×4/×6 déjà mesurés | ne pas choisir ratio définitif indépendamment de l'emballement du pic ; F21 : ×3 tous achats pic vie15 ×12,5M vs sans bonus, Souffle ×3530 ; conserver effet économique du pic par défaut, mesurer emploi du Souffle et comparer parts réduites avant extension |
| C7 | Techniques : pelle5×−8%, geste5×−8%, approche3×−15%, mue5×−5%, approche plus tard, Patience retirée au profit Entretien, pas de Savoir-faire ; exploration préparée reportée | décider traitement des rangs existants et risque pour joueur passif ; tester coûts, absence et plafonds, ne pas appliquer sans accord |
| C8 | Nouveaux achats et spécialités en attente de vraie partie | aucun catalogue270 rangs livré en bloc, pas de nouveaux prix globaux |
Le choix C6 est une nuance volontaire par rapport à la proposition « prix bas, ratio3 et accepter l'échelle » : la direction production seule est acceptée mais l'ampleur mesurée mérite un arbitrage chiffré, pas une constante implicite. Ne pas redemander les décisions du §3. La pause générale et la sémantique connu nécessitent arbitrage d'état ; éviter fausse preuve rétroactive pour saves historiques. Les priorités officielles restent P0/P1/P2 ; pas de label P3 inventé.

## 5. Séquence concrète de travail et gates
A (P0, commence avec B) : #53 grille sur le build effectivement déployé, SHA et date #48, chargement #49, save #50, téléphone #51, performances #52, HUD #55 et achat #56, runner #130. L'auteur effectue les contrôles matériels et installe le runner sur son PC ; l'agent prépare/scinde les cas, rapporte PASS/FAIL/NON TESTÉ, ne ferme pas de ticket sans preuve. Priorité aux 7 tickets de recette P0 (#48–#53 et #56) ; relire les 16 autres selon build et conditions. Aucun test matériel prétendu.
B (P1) : #110 vraie partie naturelle, relevé, premières minutes #21 puis premières renaissances, compare F17–22 ; fixtures avancées séparées (refuge, Saumure, 7/8 dons). Durée réelle du générique encore à mesurer. La recette peut démarrer sans attendre de finir les arbitrages, pas besoin de nouvelle fonctionnalité. 
C (P1) : lot d'arbitrages §4 puis code par commits isolés selon ordre ROADMAP : automatisation, séjour, pilote prix/effets Noue, techniques, eau/connue, lisibilité de l'œuf. Tester chaque changement contre l'existant, baseline versionnée et migration décidée. Ne pas extrapoler à 70 achats/270 rangs, ni déduire une durée réelle d'une simulation. 
D (P1) : #30/#74/#77/#133 et #44/#140, refuge vécu et rendu reconnaissable avant/après, premier retour, deux renaissances, reprise save, aucun achat répété. Ensuite seulement #75 et étude/implémentation #76/#78 selon arbitrages, enrichissement Gour, puis autres territoires. Ne pas bloquer la recette du refuge pour attendre les collections, l'observatoire ou la halte.
P2 et art : #85 existant à recetter sans nouveau code, pour le reste un pilote à la fois après gate. Les pilotes proposés divergent entre études : runes de l'eau Noue (roadmap, faible dépendance) vs étoiles Aven (mission #84), préférer le pilote Noue si auteur valide ; observation sans persistance ne prouve pas chaîne complète. Observatoire Gour nécessairement après Gour et missions, pas un pilote Noue. #140/#141/#134 en priorité car bloquent des fonctions déjà intégrées ; art définitif et licences vérifiées séparément. #105 complétion après base, seulement contenus finis. #139 et monétisation restent reportés.

## 6. Prochaine action
Ne pas créer une 26e étude de conception : commencer par la grille de recette #53 et le lot d'arbitrages §4, en parallèle de la partie naturelle. Après accord, écrire un registre de décisions explicite puis implémenter uniquement les points autorisés. Références, contrats et annexe se tiennent à jour au fil des preuves.
