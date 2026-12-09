# Étude — rendement variable des expéditions (95–125 %)

Revue [Expéditions](../UI-UX-V2-EXPEDITIONS.md) §3, et consigne de l'auteur du 2026-12-08 : rendement
variable de 95 à 125 % de la production théorique de la tribu sur le voyage, calculée sur son débit
au départ ; étudier d'abord une distribution **uniforme** (moyenne 110 % contre 120 % aujourd'hui) ;
déterministe, stable au rechargement, sans reroll volontaire ; probabilités de relique inchangées.

**Étude seulement.** Le noyau, ses constantes, son PRNG, ses sauvegardes et les parties de référence
ne changent pas tant que la distribution exacte n'est pas arbitrée (l'un des deux arbitrages restés
ouverts). Tout ce qui suit est reproductible : `python -I outils/etudes/rendement_expeditions.py`.

K est le facteur du retour brut : retour = B × K, où B = production de la tribu au départ × durée,
c'est-à-dire exactement ce que la tribu aurait produit en restant (sa production est suspendue
pendant le voyage). Aujourd'hui K = 1,20 (`Constantes.PART_DU_MANA_D_EXPEDITION`).

## 1. Comparaison économique (exacte)

| Modèle | Espérance de K | Écart au fixe 1,20 | Avantage moyen sur rester | P(K < 1) | Écart-type |
|---|---|---|---|---|---|
| fixe actuel | 1.2000 | +0.00 % | +20.0 % de B | 0.00 % | 0.0000 |
| uniforme continu 0,95–1,25 | 1.1000 | -8.33 % | +10.0 % de B | 16.67 % | 0.0866 |
| **entier 95..125 %, équiprobable (proposé)** | 1.1000 | -8.33 % | +10.0 % de B | 16.13 % | 0.0894 |
| triangulaire, pointe à 1,15 | 1.1167 | -6.94 % | +11.7 % de B | 4.17 % | 0.0624 |
| triangulaire, pointe à 1,25 | 1.1500 | -4.17 % | +15.0 % de B | 2.78 % | 0.0707 |

Lecture :

- L'uniforme **divise par deux l'avantage moyen** d'une expédition sur le fait de rester (+10 % de B
  au lieu de +20 %) ; le retour brut moyen baisse de 8,3 %. C'est l'effet principal à arbitrer.
- Environ **une expédition sur six** (5 rendements sur 31 : 95 à 99 %) rapporte moins que si la tribu
  était restée. Avec le plafond de contenance, le mana effectivement crédité peut être plus bas
  encore, comme aujourd'hui — quel que soit K.
- La relique reste ce qui motive l'expédition au-delà du mana : ses chances (30 % par rang) et son
  tirage ne changent pas (§3).
- Si l'intention est « plus de surprise, même valeur moyenne », c'est la plage qu'il faudrait déplacer
  (1,05–1,35 garde 1,20) ; ce n'est pas la consigne, noté pour mémoire.

## 2. Ce que le joueur voit (rappel de la revue, sans changement de règle d'affichage)

| Moment | À afficher | Source |
|---|---|---|
| Avant le départ | Fourchette brute 0,95 B – 1,25 B ; production suspendue pendant le voyage (= B, et le débit par seconde) ; estimation « environ 1,10 B » libellée comme moyenne | débit de la tribu × durée, connus au départ |
| Pendant | Référence B figée, temps restant ; jamais le rendement | sauvegardé avec le voyage |
| Au retour | Rendement exact (« 114 % »), brut obtenu, mana réellement crédité, surplus expiré vers l'ambiant | `RetourDExpedition` (déjà : promis, crédité, expiré) + le rendement |

Exemple de la revue : B = 24 000 → fourchette 22 800–30 000 ; résultat 114 % = 27 360 brut ; avec
10 000 de place, crédit 10 000 et surplus 17 360. Catégories visuelles illustratives (< 100 modeste,
100–114 favorable, ≥ 115 fructueux) sans effet de jeu.

## 3. Règle de tirage proposée (déterministe, sans reroll, reliques intactes)

1. **Au départ**, le rendement R (entier, 95..125) se lit sur la graine courante du PRNG **salée**,
   sans faire avancer l'état : `R = 95 + min(⌊Tirer(Graine ⊕ SEL).Valeur × 31⌋, 30)`,
   `SEL = 0x52454E44`. Rien n'est tiré de plus dans le flux du noyau.
2. R est **enregistré avec le voyage** (`EtatExpedition`) ; le mana promis devient B × R / 100.
   Un rechargement relit R : il ne change jamais en route. Il n'est montré qu'au retour.
3. **Pas de reroll** : le flux du PRNG n'avance qu'à l'arrivée d'une expédition. Annuler (par une
   renaissance) puis repartir, changer de tribu ou de lieu, recharger : la graine est la même, donc
   R aussi, jusqu'au prochain retour. Le joueur ne peut pas « relancer le dé ».
4. **Reliques inchangées** : à l'arrivée, les deux tirages existants (y a-t-il une relique, laquelle)
   restent les mêmes, sur la même graine, dans le même ordre. Les parties de référence n'envoient pas
   d'expédition (politique par défaut du simulateur) : elles ne bougent pas.

Vérification (200 000 départs successifs, rejoués avec un portage exact de `Prng.cs`, contrôlé
contre une implémentation JavaScript de référence) :

- rendement moyen 109,98 % (attendu 110) ; 95–99 % : 16,17 % des départs (attendu 16,13 %) ;
- χ² = 30,6 pour 30 degrés de liberté : équiprobable ;
- relique 30,20 % quand R < 100, 30,28 % quand R ≥ 115 : **indépendante** du rendement.

## 4. Migration des voyages en cours (proposition)

- Sauvegarde : `EtatExpedition` gagne `RendementPourcent` (entier, absent dans les sauvegardes
  existantes) et `Base` (B). Version de sauvegarde incrémentée, lecture des anciennes sans erreur.
- Un voyage parti avant la mise à jour **garde son `ManaPromis` figé** (1,20 B) : on honore ce qui
  a été promis, sans rétroactivité ni rattrapage. Au retour, il s'affiche comme aujourd'hui
  (« ancien voyage », sans pourcentage), sans inventer un rendement.
- Le premier départ après la mise à jour suit la nouvelle règle.
- Un code de partie exporté avant la mise à jour se relit de même (voyage ancien honoré).

## 5. Ce que cette étude ne mesure pas

- Le rythme de la partie (early/mid/late, renaissances, Souffle) avec une politique qui envoie des
  expéditions : à faire tourner dans Unity avec `Simulateur/Simulateur.cs` et l'option
  `PartirEnExpedition`, pour K fixe 1,20 contre la règle proposée.
- Le ressenti d'une série de retours modestes : à éprouver en jeu.

## 6. À arbitrer (seul point resté ouvert sur ce sujet)

1. La distribution exacte : **uniforme entière 95..125 % proposée** ; ou pondérée vers le haut.
2. L'avantage moyen accepté : +10 % de B au lieu de +20 % (uniforme).
3. La règle de tirage du §3 et la migration du §4 — proposées, réversibles tant que rien n'est codé.

## 7. Décision de l'auteur (2026-12-09)

Proposition validée telle quelle : distribution **uniforme entière de 95 à 125 % inclus**
(moyenne 110 %), tirage déterministe au départ (§3), caché jusqu'au retour, enregistré avec le
voyage et stable au rechargement, aucun reroll ; probabilités et ordre de tirage des reliques
inchangés ; voyages partis avant la mise à jour honorés à leur promesse (§4). La baisse du retour
brut moyen (−8,33 % contre le facteur fixe 1,20) est acceptée comme première cible : les reliques
restent un intérêt des expéditions. **Avant intégration** : le modèle est consigné dans la spec
`2026-11-27-expeditions-et-reliques-design.md` ; le déterminisme, la migration et l'impact sur le
rythme (§5) sont vérifiés par les tests et le simulateur.
