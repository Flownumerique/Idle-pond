# Rester ou renaître, mesuré (#115)

Date : 2026-12-13. Statut : **mesure au simulateur, à arbitrer**. Suite des mesures du Souffle
(#165, Finding 19) et des territoires (#116, Finding 21). Aucune constante, aucun registre, aucune
sauvegarde ni aucune référence n'a bougé.

Répond en partie au protocole A de l'étude de l'auteur
[`2026-12-13-equilibrage-02-renaissances.md`](2026-12-13-equilibrage-02-renaissances.md) §7
(fractions 0 / 0,50 / 0,75 / 0,90 / 0,95 / 0,99, objectif fixe « fond », profils continu et
relâché) ; la mesure analytique de son §3 (×36,7 à 75 %) est confirmée en simulation (×36,8). Restent
de ce protocole : profil mixte 2–4 visites par jour, sessions courtes avec touchers, critère d'arrêt
d'une boucle sans progrès, distribution de profondeur par vie et temps de reconquête.

Outil : `Assets/IdlePond/Tests/MesureResterOuRenaitreTests.cs` (`Explicit`, ~15 min) ; tableaux
dans `Logs/mesures/rester-ou-renaitre.md` (non versionné).

## 1. Ce qui a été mesuré

La seule vraie décision du joueur (Codex §6.4) est, dans le simulateur,
`FractionDeSaturationPourRenaitre` : une fois **bloqué** (plus rien à acheter), le joueur attend
que l'acquis de séjour atteigne cette part de `A∞` (47,6) avant de rentrer dans l'œuf. Sept seuils :
0 (« dès qu'on est bloqué »), 0,5, 0,75, 0,9, 0,95 (la politique de référence), 0,99, 0,999.

Trois profils, graine 7, contenu complet, jusqu'au fond (toutes les assises ouvertes), 40 vies au
plus. Tous prennent le séjour d'abord (Finding 19), les bonus de lieu jusqu'à la moitié du mana, et
envoient les expéditions :

- **passif** : présent en continu, ne touche jamais ;
- **actif** : présent en continu, un toucher par seconde ;
- **relâché** : un relevé toutes les quatre heures, ne touche jamais.

## 2. Résultats

### Passif (présent en continu)

| Seuil | Fond à la vie | Jusqu'au fond (h) | Vie 1 (h) | Vie moyenne (h) | Contenance ×/vie |
|---|---|---|---|---|---|
| 0 (dès bloqué) | **jamais** (22 vies) | — | 0,53 | 0,10 | ×6,2 |
| 0,5 | 15 | 9,7 | 0,67 | 0,64 | ×25,0 |
| 0,75 | 13 | **17,0** | 1,42 | 1,31 | ×36,8 |
| 0,9 | 13 | 28,5 | 2,40 | 2,19 | ×43,9 |
| 0,95 (référence) | 13 | 37,5 | 3,15 | 2,88 | ×46,3 |
| 0,99 | 13 | 58,1 | 4,90 | 4,47 | ×48,1 |
| 0,999 | 13 | 87,3 | 7,38 | 6,72 | ×48,6 |

### Actif (1 toucher/s)

Même forme, environ 20 % plus court : 13,6 h au seuil 0,75, 30,0 h à 0,95, 69,9 h à 0,999. Fond
en vie 13 dès 0,75, en vie 15 à 0,5, jamais à 0.

### Relâché (un relevé / 4 h)

| Seuil | Fond à la vie | Écoulé jusqu'au fond | Actif | Vie 1 | Contenance ×/vie |
|---|---|---|---|---|---|
| 0 à 0,75 | 13 | 204 h (8,5 jours) | 0,8 h | 24 h | ×40,7 |
| 0,9 | 13 | 208 h | 0,9 h | 24 h | ×47,7 |
| 0,95 | 13 | 212 h | 0,9 h | 24 h | ×48,3 |
| 0,99 | 13 | 216 h | 0,9 h | 24 h | ×48,5 |
| 0,999 | 13 | 268 h (11 jours) | 1,1 h | 24 h | ×48,6 |

## 3. Ce que ça montre

1. **Rester au-delà de ~75 % n'achète aucune profondeur.** Le fond tombe en vie 13 pour tous les
   seuils de 0,75 à 0,999. Rester plus longtemps multiplie la contenance de chaque vie (×37 → ×49),
   mais pas le nombre de vies : la descente ne va pas plus vite. Le joueur présent qui vise le fond
   gagne donc à partir **tôt** : 17 h au lieu de 37,5 h pour la politique de référence, et 87 h s'il
   reste jusqu'à la saturation. La politique du simulateur (0,95) n'est pas l'optimum de vitesse,
   c'est un joueur patient.
2. **Partir dès qu'on est bloqué est un piège.** Au seuil 0, chaque vie dure six minutes, la
   contenance ne gagne que ×6, et le fond n'est **jamais** atteint (22 vies). À 0,5 il coûte deux vies
   de plus. Il y a donc un vrai arbitrage, sans pénalité inventée : partir trop tôt n'avance pas.
3. **Le joueur relâché ne fait pas ce choix.** À un relevé toutes les quatre heures, l'acquis a déjà
   dépassé 75 % au premier relevé où il est bloqué : les seuils 0 à 0,75 donnent la même partie. La
   première vie dure 24 h (six relevés) et la descente 8,5 à 11 jours, pour moins d'une heure d'écran.
   Pour lui, la décision n'a de poids qu'en fin de vie (0,999 : +2,5 jours).
4. **Le toucher raccourcit tout d'environ 20 %** sans changer la forme : il hâte le séjour
   (Finding 10), donc chaque seuil arrive plus tôt.

### Raisons de rester, raisons de renaître (vérifié dans le code)

- **Ce que la renaissance efface** (`Renaissance.Renaitre`, `EtatCycle`) : le mana courant (versé à
  l'ambiant), les paliers ouverts, les niveaux des tribus, les bonus de lieu, les creux demandés,
  l'expédition **en cours** (son mana promis et sa relique éventuelle) et les reliques non gardées.
  L'écran de l'œuf montre déjà l'expédition perdue, l'acquis en pourcentage, et la contenance avant et
  après.
- **Ce qu'elle garde** : profondeur atteinte, densités, Souffle et améliorations, reliques trouvées
  (vitrine), succès, nœuds de technique, chapitres du récit, refuge.
- **Aucun contenu définitivement inaccessible** n'a été trouvé : toute relique perdue avec une
  expédition peut être retrouvée dans une vie suivante ; les exploits se refont.
- **Raisons réelles de rester**, outre la contenance : une expédition en route, l'exploit d'un lieu
  (toutes ses tribus au niveau 100), un seuil de tribu. La mesure ne les pondère pas : la politique
  rentre au seuil même avec une expédition en route.

## 4. Limites

- Une seule graine ; politiques de mesure, pas de joueurs réels.
- Après le fond, les vies suivantes de ces politiques ne se ferment pas (garde-fou de 4 000 h,
  marqué « non convergente » dans les tableaux) : sans incidence sur la mesure jusqu'au fond, mais à
  comprendre avant toute mesure de l'après-fond.
- Le relâché est mesuré à quatre heures seulement ; l'absence est créditée par le séjour dégressif
  (Finding 12).

## 5. Choix soumis à l'auteur

Aucune recommandation de constante : le Codex ne veut ni stratégie obligatoire ni FOMO, et la mesure
montre un arbitrage réel et lisible.

1. **Accepter** que le joueur présent et pressé descende en ~17 h en partant à ~75 %, et le patient
   en 40 à 90 h. C'est un rythme choisi par le joueur, ce que l'idle contemplatif veut. *Recommandé.*
2. **Rendre l'arbitrage lisible sans le dicter** : l'écran de l'œuf montre déjà l'acquis et la
   contenance avant/après. Une piste, à valider : dire quand rester ne gagne presque plus
   (par exemple, au-delà de 90 %, « la mare ne s'élargit presque plus »), sans compte à rebours.
3. Si l'on veut que la patience **compte** en profondeur (et pas seulement en contenance), il
   faudrait toucher à `ACQUIS_MAX`, `τ₀` ou aux prix des creux : arbitrage distinct, hors de cette
   étude.
4. La politique de référence du simulateur (0,95) reste celle de la parité ; elle ne doit pas être lue
   comme « le » joueur. Les durées citées ailleurs (~44 h) sont celles d'un joueur patient.

Scénarios de test proposés en partie réelle : partir à ~50 %, ~75 % et ~95 % sur les vies 2 à 5, et
noter si la contenance ×25 / ×37 / ×46 se sent à l'écran.
