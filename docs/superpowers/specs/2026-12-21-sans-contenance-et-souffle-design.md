# Sans capacité de mana, et un Souffle qui récompense la vie — design

**Date** : 2026-12-21, amendé le 2026-12-22 (§3.5, §3.6). **Statut** : approuvé par l'auteur (« ça me va, fais les deux » ; rééquilibrage : « A »).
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

**Non-objectifs** : les autres points de gameplay de l'auteur.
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
Une offrande coûte un prix fixe : `CoutBaseDuPalier(NOMBRE_DE_PALIERS) × 1,5^offrandes` (amendé le
2026-12-22 : la pente des creux, ×4,5, rendait la huitième hors d'atteinte ; les huit prennent
environ 7,8 h au débit du fond). `PeutDedier` : pierre atteinte et mana ≥ prix ;
`Dedier` retire ce prix (plus « tout le mana »).

### 3.5 Le simulateur et la mesure
Sans capacité, le joueur simulé renaît comme un joueur attentif (mesure du 2026-12-22) : tout est
creusé ; ou, avec du Souffle à gagner et au moins 45 min de vie, il piétine sur le palier courant
depuis plus de 20 min et plus de 30 % du temps mis à l'atteindre.
Mesure avant/après (même politique, même graine) : durée des vies, Souffle par vie, temps pour
atteindre le Gour, l'Aven, le fond ; consignée dans `docs/etudes/` et `docs/RESULTATS.md` ;
références de parité régénérées dans le même commit, nommé.

### 3.6 Le rééquilibrage sans capacité (2026-12-22, option A de l'auteur)
Mesures : `docs/etudes/2026-12-21-sans-contenance/2026-12-22-synthese.md`. Règle de l'auteur :
**l'attente vient toujours d'un prix en mana qui la demande**.
- **Le creux** coûte `60 × 4,5^(p−1)` (`CROISSANCE_DU_COUT_DE_CREUSER_SANS_CONTENANCE = 4,5`) ; la
  production par palier garde `D`. Le déblocage et la croissance du héros, qui suivent le prix du
  palier, suivent aussi ; l'offrande de la pierre (§3.4) aussi.
- **L'héritage** : la densité qu'une vie laisse n'est plus `pic^α` mais **le nombre de paliers
  ouverts** (« la mare se souvient de la profondeur atteinte »), toujours au plus haut, jamais en
  baisse. Le multiplicateur vaut `1,4^max(0, densité − 11)` (`HERITAGE_PAR_PALIER`, `MARGE_D_HERITAGE`).
  L'indexation sur le pic s'emballait ou s'éteignait selon la façon de jouer ; celle-ci est stable.
- **Les deux techniques de densité** (« Pondre à l'heure », « Ce qui reste ») valent chacune un
  palier de mémoire de plus : facteur `HERITAGE_PAR_PALIER` sur le multiplicateur.
- Cible mesurée : environ 12 paliers en 1 h à la première vie, puis +4 à +6 paliers par vie de
  45 min à 1 h, le fond vers 12 h (marge 11 : les deux techniques d'héritage, apprises tôt, valent deux paliers).

## 4. Approches écartées
- Arracher la capacité du code : l'auteur dit « pour le moment » ; l'interrupteur garde le retour possible.
- Souffle sur record (B) ou condition pour renaître (C) : écartées par l'auteur.
- Rééquilibrage : mur de prix au-delà du record, densité sur le prix, production ralentie partout,
  marge plus grande, densité `pic^θ` à θ réduit (mesures dans `docs/etudes/2026-12-21-sans-contenance/`).
  Vies plus longues par une raison de rester au mur (option B) : non retenue pour l'instant.
- Débit de départ recalculé à la volée : des multiplicateurs cachés (reliques gardées, refuge) le
  faussent ; retenu dans l'état, il est exact.

## 5. Laissé au builder
Le détail des écrans à nettoyer, les tests à adapter, la forme de la mesure.
