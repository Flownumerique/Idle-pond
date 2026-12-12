# Idle Pond — Revue des systèmes de progression
Date : 2026-12-12. Statut : **orientations auteur validées pour les six premiers systèmes ; septième système proposé pour arbitrage**. Ce document consolide les échanges de conception et les tickets #162 à #165, #63, #84 et #102 ; il ne remplace pas le [noyau](../idlepond-noyau-v1_0.md), le [Codex](../CODEX.md), les amendements ni [PRESEANCE](../PRESEANCE.md). Les décisions précédentes sur le refuge, le récit, la DA et la navigation restent applicables. Toute modification mécanique définitive, migration ou régénération des références exige une décision consignée et l'alignement des documents directifs. Aucun code n'est modifié ici.

## 0. Synthèse des décisions
| Système | Fonction | Ressource / acquisition | Persistance | Manifestation |
|---|---|---|---|---|
| Améliorations territoriales (#162) | Production de mana locale exclusivement | Mana | Rangs de la vie ; déblocages progressifs à spécifier | Croissance naturelle et magique du lieu |
| Techniques (#163) | Efficacité des coûts, confort | Mana | Vie | Gestes et certaines parties du héros |
| Connaissances (#164) | Apprentissage, coûts et automatisation | Usage, points propres à chaque branche | Permanente | Organisme ramifié qui grandit comme un corail |
| Améliorations de renaissance (#165) | Production permanente, toucher, séjour, garde | Souffle | Permanente | Eau, tribus et corps |
| Corps (#63) | Rendre visibles les acquisitions existantes | Achats déjà existants, pas de double achat | Selon la source | Taille, éveil, marques, développement |
| Reliques et expéditions (#102/#84/#43) | Production des objets détenus, découverte et collection | Voyage ou exploit | Journal permanent ; possession selon garde | Objets, retour des peuples, Carnet |
| Civilisation (#73/#74/#75/#76/#78/#91/#92) | Royaume durable, services et stabilisation scénarisés | Mana ou Souffle selon projet validé | Selon règle de chaque aménagement | Sites fixes, habités, organiques |

**Décisions de direction retenues** : limiter les doublons, ne pas introduire de monnaie supplémentaire, préserver le chemin unique du récit et les premières découvertes manuelles, faire correspondre les achats à des changements observables. Les valeurs chiffrées nouvelles, plafonds, prix et prérequis sont des **candidats à mesurer**, non des constantes validées. La dernière demande (« Écrit tout ça correctement dans git et on continue ») est traitée comme accord de poursuivre et de formaliser les reliques/expéditions, pas comme autorisation de changer le PRNG ou les constantes. Les mécanismes nouveaux précis restent à arbitrer.

## 1. Territoires — production uniquement (#162)
Remplace l'ancienne piste de retarification des réductions locales de coût et les pistes d'effet sur toucher/durée de voyage. Les réductions de coût relèvent des techniques ; les constructions sont séparées. Garder les IDs actuels pour migration, les 18 rangs et seuils visuels 3/8/13 au premier prototype de la Noue. Les 4 achats actuels : 
| ID | Nom | Maîtrise | Rangs | Ancien effet/rang | Candidat production/rang |
|---|---|---:|---:|---|---:|
| noue-vase | Vase meuble | 1 | 5 | creuser −8% | +10% |
| noue-herbier | Herbier | 2 | 5 | production ×1,25 | +15% |
| noue-racines | Racines | 3 | 3 | recrutement −20% | +20% |
| noue-eau-calme | Eau calme | 4 | 5 | niveaux −10% | +10% |

Facteur local candidat 1 + somme(part × rang), maximum ×3,35, à comparer à la composition actuelle. Ne touche ni toucher, ni débit ambiant, ni coûts, ni contenance. Appliqué à la production des tribus du lieu ; bonus ciblés distincts. Prix à recalibrer : le ratio actuel ×6 et les ancrages 2/3/3/4 donnent des prix initiaux 144/345,6/345,6/829,44 mana, puis coûts très élevés. Les anciennes propositions tarifaires pour remises ne constituent pas une base définitive. Comparer coût marginal et gain réel de mana/s, temps d'amortissement, saturation et intérêt par rapport à un niveau ou une descente.

Catalogue enrichi candidat (pas tous nécessaires au pilote) :
| Achat | Portée | Bonus/rang proposé | Rangs | Ouverture proposée |
|---|---|---:|---:|---|
| Nénuphars | Noue | +5% | 5 | 1 renaissance |
| Fleurs de Sève | Noue | +15% | 5 | 3 renaissances |
| Mousses enchantées | Noue | +10% | 5 | 3 renaissances |
| Jardin aquatique | Noue | +25% | 3 | 5 renaissances |
| Chant du Chœur | Vairons | +25% | 3 | développement de la tribu |
| Cercle des devineresses | Loches | +25% | 3 | développement de la tribu |
| Résonance de la Sève | Noue | +30% | 3 | maîtrise de la magie |

Les nouveaux rangs ne comptent pas dans les seuils d'élargissement existants sans arbitrage. Ne pas confondre jardins permanents de Sève et herbier temporaire. Synergies visuelles gratuites : Herbier 3 + vairons (Jardin du Chœur), Vase 2 + loches (terriers), Racines 2 + deux tribus (habitat partagé). Niveaux 10/25/50/100 existants : manifestations des tribus et première atteinte 100 (+3% global permanent existant), sans double bonus. Hameau éventuel → civilisation (§7). Garder les autres territoires en l'état jusqu'à recette du pilote ; viser à terme une identité propre et un catalogue progressif, pas des copies uniformes. Mare > Améliorations : rang, prix, gain avant/après, manifestation et reset ; pas de compteur HUD supplémentaire.

## 2. Techniques de la vie (#163)
Les techniques s'achètent au mana, globales et réinitialisées. Séparer les connaissances permanentes. 
| Technique | Actuel | Candidat |
|---|---|---|
| Pelle de nacre | 10 × −5% creusement | 5 × −8% |
| Geste sûr | 10 × −4% niveaux | 5 × −8% |
| Approche | 5 × −10% recrutement | 3 × −15% |
| Mue facile | 5 × −5% croissance | conserver |
| Patience | 4 × +50% de la base hors ligne | étudier transfert vers Entretien, sans double effet |
| Savoir-faire | absent | 3 × −10% prix des améliorations territoriales ; jamais son propre prix ni aménagement permanent |
| Exploration préparée | absent | 3 × −10% durée des futurs voyages ; étude alternative permanente |

Remises composées, valeurs à tester ; les prix doivent être rentables dans une vie réelle. L'exploration préparée ne change pas un voyage en cours et conserve le calcul de récompense sur la durée de référence si cette option est validée. Dévoilement progressif : Pelle au début, Geste/Approche au développement des peuples, Mue à la croissance, Savoir-faire au Gour, exploration à l'ouverture des expéditions. Catalogue global compact (environ dix au plus, direction), Héros > Techniques, avant/après réel et portée. Migration des rangs existants si plafonds réduits. Pas de baisse de prix du refuge ou stabilisation.

## 3. Connaissances permanentes (#164)
Conserver six branches de cinq nœuds, IDs, acquisition par usage et points non fongibles, coûts actuels 5/12/25/45/80 à mesurer. Pas de monnaie commune, désapprentissage, automation des premières découvertes ou construction autonome.
| Branche | Étapes proposées (I → V) |
|---|---|
| Exploration | Étaiement −10% ; Drainage −20% cumulé ; File de descente ; Percement guidé −30% cumulé ; Galeries connues |
| Développement | Répétition −8% niveaux ; Main sûre (niveau le moins cher) ; Geste appris −15% cumulé ; Élan (niveau initial des tribus 5) ; Tout le monde suit (seuils) |
| Ralliement | Approche −15% ; Habitudes tiennent (recrutement connu) ; Mémoire des gestes −30% cumulé ; Réputation −5% niveaux (doublon à revoir) ; Renommée grandit −50% cumulé |
| Entretien | Mémoire des absences (historique, remplacement proposé) ; Relève 12h ; Veille 24h ; Le peuple continue (automatismes au retour, pas pendant l'absence) ; Préparation du retour (priorités, remplacement proposé) |
| Civilisation | Fondations (sites connus) ; Chemins du royaume (navigation) ; Signalétique (propositions) ; Relais/accès aux départs (libellé à aligner au Codex) ; Mémoire du royaume (rappel des projets) |
| Renaissance | Rentrer à l'heure (densité) ; Lire l'eau ; Ce qui reste (densité conservée ×1,10) ; Coquille épaisse (contenance initiale ×2) ; Chemin connu (automatisation de reconquête) |

Construction actuellement inactive : ne pas exposer de nœuds factices, activation selon aménagements réellement réalisés après étude. Entretien : lecture du débit et bilan de base disponibles sans achat ; détails avancés en récompense. Les seuils de renaissance actuels 1/2/4/6/9 sont à mesurer.
**Décision visuelle auteur** : acquisition = faire grandir/grossir un organisme comme un corail, six ramifications, une croissance par nœud (nouvelle branche, épaisseur, lueur), persistance dérivée des connaissances ; aperçu puis courte animation, mouvement réduit. Le lexique « corail » est actuellement interdit comme terme de jeu : garder « Connaissances », ne pas ressusciter le Corail de Prestige. Un objet nommé diégétique exige arbitrage canonique.
Contrôle proposé : pause générale, catégories disponibles activables, réserve de mana (part de contenance, à arbitrer), choix de tribu prioritaire/objectif, progression connue seulement par défaut. Le code actuel identifie une espèce connue par densité de son creux, non son accueil réel ; étudier marqueur permanent d'accueil si première rencontre manuelle exigée. Chemin connu rachète le bonus ouvert le moins cher, pas nécessairement connu ; étudier consentement par catégorie/liste. Débits réels par réducteur, réserve respectée après chaque achat, aucune renaissance automatique, aucun aménagement automatique. Préserver #99/#87/#110.

## 4. Souffle (#165)
25 achats actuels (21 ciblés + 4 autres). Le Souffle ne creuse jamais et ne baisse pas le prix de creuser. Stabilisation future d'un site déjà ouvert distincte.
| Achat | Effet actuel | Direction |
|---|---|---|
| Améliorer l'eau | +0,05 débit de base par rang, sans plafond, 2 ×4^r | tester facteur global des tribus 1+0,05r à la place, pas en plus |
| Ciblées | ×1,5 par rang, sans plafond, 3 ×4^r | conserver |
| Apprendre à porter | durée caractéristique de séjour ×0,9 par rang, max10, 5 ×100000^r | recalibrer (×10/30/100 à comparer), garder plafond et rythme |
| Prendre plus fort | toucher ×1,5 par rang, séjour/toucher 0,25 ×(1+0,1r) s, max10, 1 ×4^r | conserver, équilibrer actif/passif |
| Garder ce qu'on rapporte | 1/2/3/toutes les reliques, prix 50/300/1800/10800 | conserver, mesurer accès |

r = rang courant pour les prix ; rang acquis pour les effets. Gain de Souffle actuel : plancher de racine carrée(pic de production / référence) si rapport >1, sinon 0. Attention à la boucle production → Souffle → production. Pas de bonus direct de gain de Souffle, rétention de niveaux, achat de réduction de coûts ou nouvel automatisme. Bonus permanent par territoire optionnel seulement si problème démontré, pas de troisième multiplicateur ajouté par défaut. L'œuf > Souffle : conserver 4 cartes et ciblées groupées par lieu, distinguer solde/gain prévu, rang permanent/niveau temporaire ; révélation des tribus inconnues à arbitrer sans changer les possibilités silencieusement. Lexique « améliorations de renaissance » ; ancien terme « insufflations » non canonique à l'écran.

## 5. Corps (#63)
Quatre axes : croissance temporaire (multiplicateur global 1,15^(niveau−1), tailles 1–3/4–15/16–255/256+) ; éveil permanent (1/3/6/10, runes/voile/anneau et étincelles/aura) ; marques permanentes acquises par découverte ; développement des organes via achats existants. Détails intermédiaires candidats 32/64/128 sans taille ni effet supplémentaire. Respecter ventre, pendeloques et silhouette dorée déjà validés. Œuf/larve = séquence du renouveau.
| Marque (origine) | Achat associé candidat | Portée | Persistance du développement |
|---|---|---|---|
| Branchies de la Sève (Noue) | Améliorer l'eau | Production des tribus | Permanente |
| Membranes du Courant (Gour) | Pelle de nacre | Coût du creusement | Vie |
| Lueur de l'Éclat (Aven) | Prendre plus fort | Toucher/séjour | Permanente |
| Écailles du Gel (Fosse) | Apprendre à porter | Acquisition de séjour | Permanente |
| Cuirasse de la Braise (Faille) | Mue facile | Coût de croissance | Vie |

Saumure : aucune marque supplémentaire. Associations symboliques à vérifier avec DA/canon ; aucun nouveau pouvoir ou débit passif du héros. Ne jamais bloquer les achats existants avant révélation de la marque. Développement visuel 0/1/3/5/maximum pour rangs bornés, étapes finies pour illimités. Même état graphique dans la mare et le portrait. Sélection de partie (liste accessible) → origine, effet réel, persistance, aperçu, lien vers l'achat existant ; pas de double coût, rang, prix ou économie. Après renaissance, marque de base et acquisitions permanentes restent, détails temporaires régressent. Pas d'armure/combat/équipement. Phase B (achats corporels distincts) écartée pour le premier lot.

## 6. Reliques et expéditions (#102/#84/#43)
### Existant vérifié
Déblocage à 12 creux atteints ; une tribu ralliée en voyage, lieu propre ou précédent ouvert. Durées Noue 40 min, Gour 2h, Aven 6h, Fosse 12h, Faille 18h, Saumure 24h. Production suspendue en voyage, promesse figée au départ = débit de départ × durée × rendement entier 95..125%, moyenne 110% sous modèle uniforme, 30% de chance de relique compatible non tenue. Contenance limite le crédit, surplus vers ambiant ; renaissance annule. Les descriptions antérieures du rendement fixe sont dépassées par le code.
| Lieu | Relique d'expédition 1 | Relique d'expédition 2 | Relique d'exploit |
|---|---|---|---|
| Noue | Galet chantant +20% vairons | Plume de héron +15% Noue | Graine de nénuphar +25% Noue |
| Gour | Écaille de cristal +15% Gour | Dent de lamproie +20% lamproies | Vasque de pierre +10% toutes tribus |
| Aven | Ammonite qui luit +15% Aven | Verre de foudre +20% torpillons | Constellation figée +25% Aven |
| Fosse | Cristal de givre +15% Fosse | Écaille de quartz +20% esturgeons | Cité taillée +25% Fosse |
| Faille | Pierre de lave +15% Faille | Coque de boue cuite +20% bichirs | Braise éternelle +25% Faille |
| Saumure | Cube de sel +15% Saumure | Écaille de cœlacanthe +20% cœlacanthes | Statue de sel +25% Saumure |

Conserver les 18 IDs et effets ; troisième objet = exploit, non rapportable en voyage. Carnet : inconnue / découverte mais non détenue / détenue. Perte = savoir conservé, effet et manifestation active perdus ; retour = même entrée, pas un doublon. Vérifier récupération des exploits perdus. Pilote visuel : onde du galet autour des vairons, plume près de la berge, nénuphar distinct de l'herbier. Collection locale complète : illustration ou célébration unique purement visuelle (proposition), aucune nouvelle monnaie/rareté/fusion/équipement.
### Missions proposées
- Exploration ordinaire répétable : mana + relique éventuelle, conserver règles.
- Découverte scénarisée : résultat unique garanti au retour achevé (observation, trace, vestige), pas forcément relique ; prérequis réels.
- Reconnaissance : signal d'un site prédéfini autorisé par le récit ; le joueur réalise ensuite l'aménagement.

Pilotes candidats : jardin de Sève (vairons), traces dans la vase (loches, aucun passage gratuit ni refuge révélé trop tôt), vestiges du Gour (chabots), chant des profondeurs (lamproies), abri des départs et halte selon #75/#76. Déclencheurs/peuples/effets à arbitrer. Une seule mission active ; pas de trajet libre ni nouvelles récompenses économiques implicites.
Protection contre la malchance candidate : sixième retour garanti après cinq échecs éligibles, compteur par destination, persistant de préférence entre vies, reset à obtention. Sans protection, 5 échecs = 16,807%, 10 = 2,825% sous tirages indépendants. Aucun incrément lors d'annulation/rechargement ou absence de candidat. Tester durée, compatibilité, PRNG, migration et farm d'objets perdus avant décision. Pas de garantie implémentée à ce stade.
Interface : entrée tribu/destination, durée, production immobilisée, fourchette, candidats ou découverte annoncée, suivi compact en mare, retour visible, crédit automatique unique, lien Carnet. Pas de nouvelle page principale. Préserver #43 et #65.

## 7. Civilisation — proposition pour la prochaine revue
### Acquis à respecter
Le premier refuge est la tranche décidée (#73/#74/#77, [spec](../superpowers/specs/2026-12-09-premier-refuge-permanent-design.md)) : acte IV, chapitre « Un endroit », cavité fixe de la Noue, achat unique au mana, arche tenue, six creux conservés, réveil au refuge. Égarés d'ambiance persistants, sans production ni gestion. Tribus économiques, niveaux, bonus, techniques et largeur temporaire régressent. Le trajet vers la berge reste accessible. Avant réalisation, aucune exception au reset. Futurs sites #75/#76/#78 conçus séparément, ne pas les présenter comme livrés ni généraliser la stabilisation.
### Proposition de découpage
| Type | Exemple | Effet | Persistance |
|---|---|---|---|
| Développement naturel | Herbier, terriers, racines | Production locale (cf. §1) | Vie |
| Habitat communautaire | Hameau des deux tribus de la Noue | Identité, animation des habitants d'ambiance | Durable candidat |
| Service du royaume | Abri des départs (#75) | Accès et mise en scène des voyages existants | Durable candidat, aucun nouveau réveil |
| Stabilisation | Refuge (#74), halte des eaux salées (#76) | Maintien du trajet validé, point de réveil | Permanent, décision par site |
| Mémoire | Alcôve des Carapaces (#78) | Trace du récit/Carnet | Durable, acte VIII |

**Règle de portée** : pas de construction libre, ouvriers, stocks de matériaux, compteurs de population, chantier autonome ou nouvelle monnaie. Les peuples signalent par des gestes avant acte VIII ; le joueur paie une fois, le script fixe lieu, aspect, effet et conditions. Rendu naturel → proposé (inachevé) → aménagé (organique et utilisé). Achats de mana pour projets ordinaires à étudier, Souffle uniquement pour stabilisations scénarisées déjà ouvertes si autorisées ; aucun prix ou emplacement improvisé. Un service/mémorial n'ouvre pas de creux ni nouveau point de réveil. Ne jamais placer un site durable dans un bras temporaire qui disparaît au reset.
### Projets candidats
- Hameau de la Noue : après refuge et deux peuples accueillis, un seul projet fixe distinct de l'arche ; habitations de racines, espace commun, habitants non productifs. Aucune conservation des tribus économiques ni de l'élargissement temporaire. Prix et persistance à décider ; priorité après recette du refuge.
- Abri des départs : #75, découverte par une expédition existante, courant au départ/retour, accès au système actuel. Pas d'expédition supplémentaire simultanée ni de rendement bonus. Emplacement, mission et coût à arbitrer.
- Halte des eaux salées : #76, acte VI, poche d'eau douce révélée par expédition, coût en Souffle à mesurer ; stabilise uniquement un trajet déjà parcouru selon spécification à venir, garde accès au premier refuge. La source d'eau pure reste liée à la pierre plus tard.
- Alcôve de mémoire : #78, acte VIII, après rencontre réelle des Carapaces et refuge ; écaille gravée de l'arche, entrée Carnet unique, aucune récompense productive.
- Futurs projets collectifs (#91) et monuments (#92) : à choisir après recette ; un projet peut être découvert dans une vie et réalisé dans une autre si sa proposition est conservée selon état permanent. Pas de nouvelle grille de construction ni de progression obligatoire en dehors du récit.

### Expérience et état
Réutiliser registre d'aménagements et états (découvert/réalisé) du refuge si approprié, jamais présumer que le futur projet peut tenir des creux. Accès dans le lieu et Explorer, signal discret seulement si proposition pertinente, fiche prix exact/prérequis/résultat/persistance avant achat. Montrer point de réveil actuel et futur seulement quand connu. Toute étape réellement conservée doit être lisible après renaissance, et aucune acquisition unique ne doit être débitée deux fois.
### Arbitrages
Hameau durable ou temporaire ; effet exact, coût et site ; activation de la branche Civilisation par projets réalisés (nombre de nœuds adapté au contenu réel, pas de progression fictive) ; règles d'accès aux sites non stabilisés, périmètre et prix de la halte ; ordre de réalisation après #74. Aucune extension du canon ou de la mécanique avant accord.

## 8. Plan de réalisation et recette
1. Consigner les choix d'auteur et aligner les documents directifs avant code ; identifier les termes et les IDs de sauvegarde existants, préparer migration explicite. Les tickets GitHub font foi pour l'état opérationnel.
2. Piloter la Noue (#162/#116/#30), tester variante de production et coûts sur référence séparée, première vie et retour après refuge. Projections visuelles avant extension des autres lieux.
3. Équilibrer conjointement #163/#164/#165 (production, prix, coût d'opportunité, contenance, séjour, rythme de vie, gain de Souffle, automatismes, actifs/mixte/passif). Conserver le contrôle du joueur.
4. Mettre en scène #63 et #102 à partir des états réels ; préparer #84 sans modifier les expéditions ordinaires. Prioriser la première tranche de civilisation #74/#77 avant nouveaux projets.
5. Tests unitaires déterministes, EditMode/PlayMode, ancienne save, retour après renaissance, achats groupés et rechargement, état hors ligne, saturation, absence de double débit/crédit, absence de spoilers, portrait 320/360/390px et desktop, mouvement réduit, performances WebGL ; recette #53. Distinguer code lu, simulation, compilation, tests exécutés et vraie partie. Aucun test Unity/WebGL effectué dans cette revue.
