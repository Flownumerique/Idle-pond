# Sans capacité de mana, et un Souffle qui récompense la vie — design

**Date** : 2026-12-21. **Statut** : approuvé par l'auteur (« ça me va, fais les deux »).
**Origine** : test du build `7026325` par l'auteur.

## 1. Intention

1. **La capacité de mana est « nulle, tout bonnement »** : l'auteur la retire du jeu.
2. **Bug du Souffle** : après une vraie vie, renaître à la chaîne sans jouer rapporte du Souffle à
   chaque fois (+43 par renaissance de 5 s sur la partie `vie1-prete-a-renaitre`, sans fin). Cause
   reproduite : le gain se calcule sur le pic de production de la vie, et la densité laissée par les
   vies passées fait dépasser à la production ambiante seule, dès la première seconde, le seuil qui
   paie. Choix de l'auteur (option A) : **le Souffle récompense ce qu'on construit pendant la vie**.

## 2. Objectifs, non-objectifs, anti-objectifs

**Objectifs**
- Plus de plafond sur le mana ; plus rien ne se perd dans l'eau.
- Plus de capacité à l'écran : jauge et libellé de la barre, tuiles et explications du Héros,
  « Rester t'a gagné +X % de capacité », lignes du retour d'absence, « Tu es plein », débordement des
  expéditions, objectifs et raisons de blocage qui en parlent.
- Le code de la capacité reste, derrière un interrupteur (`Constantes.CONTENANCE_ACTIVE = false`).
- Une vie vide (renaître sans rien construire) rapporte **0 Souffle**.
- Une vraie vie rapporte presque autant qu'aujourd'hui.

**Non-objectifs** : les autres points de gameplay de l'auteur ; le rééquilibrage des prix.
**Anti-objectifs** : un autre moyen de tirer du Souffle sans jouer ; une partie existante qui ne se
recharge plus ; une parité régénérée sans que le changement soit nommé.

## 3. Décisions

### 3.1 La capacité éteinte
- `Economie.Contenance` rend une valeur sans limite quand l'interrupteur est éteint. Le pas de temps,
  l'absence, les expéditions et le refuge n'ont donc plus de plafond, sans autre changement.
- `Economie.EstBloque` : une vie n'est plus bloquée que quand **tout est creusé** (avec une capacité
  sans limite, le prochain creux n'est jamais « hors de portée »).
- L'acquis de séjour continue d'être calculé (il ne sert plus) ; rien ne le montre.

### 3.2 La fin d'une vie (approuvé)
Plus de mur : on renaît quand le Souffle à gagner vaut le coup. Les signaux qui disaient « prêt à
renaître » (révélation de la pastille du Souffle, objectif « rentrer dans l'œuf », mention « bloqué »
du Héros, troupe qui attend dans la scène) se fondent sur **un Souffle à gagner > 0** au lieu du
blocage ; « bloqué » ne reste que pour « tout est creusé ».

### 3.3 Le Souffle d'une vie (option A, approuvée)
`gain = S(pic de la vie) − S(débit de départ de la vie)`, au plus bas 0, où
`S(x) = ⌊SOUFFLE_BASE · (x / PRODUCTION_DE_REFERENCE)^SOUFFLE_EXPOSANT⌋` si `x > référence`, sinon 0
(la formule d'aujourd'hui). Le **débit de départ** est la production totale au premier instant de la
vie, retenue dans l'état du cycle (`EtatCycle.ProductionDeDepartParSeconde`) par `Renaitre` (et par
l'état initial). Une sauvegarde ancienne, sans ce champ, le relit à 0 : sa vie en cours paie comme
avant, une fois.

### 3.4 La pierre (approuvé)
Une offrande coûte un prix fixe : `CoutBaseDuPalier(NOMBRE_DE_PALIERS + offrandes)`, la pente de
creuser, un cran de plus à chaque offrande. `PeutDedier` : pierre atteinte et mana ≥ prix ;
`Dedier` retire ce prix (plus « tout le mana »).

### 3.5 Le simulateur et la mesure
`DoitRenaitre` : tout est creusé, ou Souffle à gagner > 0 et le prochain creux demande plus de
`Politique.AttenteMaxAvantDeRenaitreSecondes` (30 min par défaut) d'attente au débit courant.
Mesure avant/après (même politique, même graine) : durée des vies, Souffle par vie, temps pour
atteindre le Gour, l'Aven, le fond ; consignée dans `docs/etudes/` et `docs/RESULTATS.md` ;
références de parité régénérées dans le même commit, nommé.

## 4. Approches écartées
- Arracher la capacité du code : l'auteur dit « pour le moment » ; l'interrupteur garde le retour possible.
- Souffle sur record (B) ou condition pour renaître (C) : écartées par l'auteur.
- Débit de départ recalculé à la volée : des multiplicateurs cachés (reliques gardées, refuge) le
  faussent ; retenu dans l'état, il est exact.

## 5. Laissé au builder
Le détail des écrans à nettoyer, les tests à adapter, la forme de la mesure.
