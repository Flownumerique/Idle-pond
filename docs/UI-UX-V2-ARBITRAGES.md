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

## Proposé, non appliqué : noms de la navigation

Le guide (§3) propose **Alevin / Espèces / Explorer / Carnet / Œuf**. Le dock actuel garde
**Toi / Espèces / L'œuf / Bibliothèque** (tiroir `Journal`), et Débloquer n'est plus un bouton du dock depuis #32.

| Aujourd'hui | Proposition | Remarque |
|---|---|---|
| Toi | Alevin | Le nom suit le héros, mais « Alevin » n'est juste qu'au premier stade (#20, 4 tailles). Il faudrait alors un libellé qui suive la croissance, ou garder « Toi ». |
| Espèces | Espèces | Inchangé. |
| — | Explorer | Il regrouperait la carte des profondeurs (#41), la vue d'ensemble et Creuser. Aujourd'hui ces gestes sont sur la mare. |
| Bibliothèque | Carnet | Simple renommage, avec un risque de confusion avec le « carnet » des fiches d'espèces (UI-UX-V2-ESPECES). |
| L'œuf | Œuf | Inchangé ; #58 en sépare la préparation de la renaissance. |

À faire valider par l'auteur et le Codex avant de changer quoi que ce soit. Il faut aussi
conserver l'ordre de révélation (#23), pour qu'un bouton qui apparaît ne déplace pas les autres.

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
