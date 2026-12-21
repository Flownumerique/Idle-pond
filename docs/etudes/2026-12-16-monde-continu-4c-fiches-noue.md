# Monde continu — étape 4c : fiches des cavités et passages de la Noue (#190)

**Date** : 2026-12-16 · **Base** : `main` après la PR #194 (inventaire 4a).
**Statut** : **proposition à valider par l'auteur** ; Q1 et Q2 **décidées oui le 16 décembre**,
N-4 **codée** dans le noyau et dans Explorer (prix et absence d'effet **provisoires** `[P]`, Q3 et Q4
ouvertes ; voir « Mise en œuvre » sous la fiche N-4).
Première rédaction : les trois fiches « existantes » reformulent
ce qui est déjà décidé et codé ; la fiche « candidate » est neuve et n'engage rien. Les prix sont
des **pistes** pour l'arbitrage 5 de la roadmap, la conservation une **proposition** pour
l'arbitrage 6. Aucun code, aucune constante, aucun canon modifié.

**Complément du 18 décembre :** le [dossier 4d](2026-12-18-monde-continu-4d-arbitrages.md)
réexécute la mesure de N-4 et précise stratégies, reliques, conservation et prédicat d'Explorer.
La [séance groupée](2026-12-18-seance-arbitrage-codex.md) rassemble Q3 à Q6 encore ouvertes ;
Q1/Q2 ne sont pas redemandées. Les indications « candidate » ou « aucun code » de la première
rédaction ci-dessous sont historiques : le statut en tête décrit le pilote actuel.

À lire avec : [conception du monde continu](../UI-UX-V2-MONDE-CONTINU.md),
[Explorer, complément du 16 décembre](../UI-UX-V2-EXPLORATION.md),
[inventaire 4a](2026-12-16-monde-continu-4a-inventaire.md),
[fiche de territoire de la Noue du 12 décembre](2026-12-12-fiche-territoire-noue.md) (#116),
[mesure de la Noue](2026-12-12-mesure-noue.md) (Finding 17), Codex (« Les aménagements »).

**Convention** : « creux *n* » désigne l'**index** du palier dans le code (0 à 5 pour la Noue) ;
le joueur, lui, compte à partir de 1. Prix de base : `CoutBaseDuPalier(c) = 60 × 2,4^(c−1)` mana,
soit 60 · 144 · 345,6 · 829,4 · 1 990,7 · 4 777,6 pour les creux 1 à 6.

---

## 1. Ce que la Noue contient déjà

La Noue a six creux. Les vairons vivent au creux 0, les loches au creux 3. Les repères fixés par la
fiche du 12 décembre ne bougent pas : berge et nénuphars, banc du Chœur, vase et terriers, racines,
**cavité de droite au dernier creux**, passage vers le Gour.

Trois éléments jouent déjà le rôle d'une cavité ou d'un passage. Le monde continu les **relit** ;
il ne les remplace pas.

| Fiche | Nature | Ancrage | Statut |
|---|---|---|---|
| N-1 | La percée vers le Gour | sous le creux 5, vers le creux 6 | existante, codée |
| N-2 | Le bras de gauche (#30) | paroi gauche, creux 0 à 5 | existante, codée |
| N-3 | La cavité sous les racines (refuge) | paroi droite, creux 5 | existante, codée |
| N-4 | Le passage des loches | paroi droite, creux 3 | **retenue** (Q2), codée, prix `[P]` |

---

## 2. Les fiches

### N-1 · La percée vers le Gour — existante

| Champ | Valeur |
|---|---|
| Nature | passage vertical, lieu suivant « en cassure » (membrane de Sève) |
| Fonction | accès inférieur : ouvre le Gour |
| Signal naturel | déjà codé : la roche du Gour se voit sous la Noue, la lueur du Courant suinte à travers (`Lieux`, `PassagesEntreLieux`) |
| Découverte | toujours visible quand le creux 5 est le fond (« voir venir ») |
| Ouverture | **unique** : `Creuser` vers le creux 6 |
| Condition | vairons **et** loches ralliés dans la vie (`TribusARallierPourPercer`) |
| Coût | `CoutDeDescente(6)`, base 4 777,6 mana, leviers de technique, succès et bonus inchangés |
| Effet réel | le creux 6 s'ouvre ; le Gour commence |
| Où s'achète-t-il | commande de descente de l'UI de base (inchangée) |
| Sauvegarde | `EtatCycle.PaliersOuverts` (aucun champ nouveau) |
| Renaissance | **refermée** (profondeurs instables, Codex) |
| Dépendances | creux 5 ouvert ; les deux tribus ralliées |

**Pour le monde continu** : rien à changer. C'est l'« accès inférieur connu » de la planche 4b.

### N-2 · Le bras de gauche — existante

| Champ | Valeur |
|---|---|
| Nature | extension de la vie, pas une cavité : la paroi gauche recule de 576 à 756 px |
| Fonction | développement local, visible |
| Ouverture | **progressive**, trois étapes : somme des rangs 3 / 8 / 13 des quatre achats de la Noue (`noue-vase`, `noue-herbier`, `noue-racines`, `noue-eau-calme`) |
| Coût | celui des quatre achats (#162 : 5 / 15 / 30 / 50 mana, ×3 par rang) |
| Effet réel | la production de la Noue (parts additives des quatre achats) ; l'élargissement n'est que leur **image** |
| Où s'achète-t-il | Mare › Améliorations |
| Sauvegarde | `EtatCycle.Bonus` |
| Renaissance | **réinitialisé** (Codex, tableau « Ce que montre la Noue après une renaissance ») |
| Dépendances | maîtrises 1 à 4 de la Noue (déjà codées) |

**Proposition** : le bras **reste un développement de Mare**, et pas une expansion d'Explorer. Le
complément du 16 décembre réserve Explorer aux découvertes, passages et visites ; le bras n'ouvre
aucun lieu nouveau, et l'en faire une cavité doublerait l'effet de quatre achats déjà recettables
(lignes 63 et 64 de la recette). Il ne compte donc **pas** pour la révélation d'Explorer.

### N-3 · La cavité sous les racines — existante (le refuge)

| Champ | Valeur |
|---|---|
| Nature | cavité latérale, la seule de la géométrie d'origine |
| Ancrage | paroi droite, creux 5 (`Amenagements.REFUGE`, `CREUX_DU_REFUGE`) |
| Fonction | refuge : point de réveil, les six creux de la Noue tenus |
| États | **naturelle** (cavité vide) → **découverte** (arche affaissée, à l'ouverture de « Un endroit ») → **débloquée** (arche tenue, après Aménager) → **développée** (égarés, scène #77) |
| Découverte | chapitre « Un endroit » : profondeur maximale 37 atteinte (acte IV) |
| Ouverture | **unique** : `Amenager` |
| Coût | 0,3 × `CoutBaseDuPalier(37)` ≈ 8,8 × 10¹⁴ mana, sans aucun levier (Finding 15) |
| Effet réel | aucun sur la production ni les coûts ; réveil au refuge, creux 0 à 5 tenus |
| Où s'achète-t-il | aujourd'hui l'écran du refuge ; dans le monde continu, **Mare › Aménagements** (le 15 décembre : « Mare porte les tribus, améliorations et aménagements ») |
| Sauvegarde | `EtatPermanent.Amenagements` (découverte et réalisation par vie) |
| Renaissance | **conservé** : la seule exception du noyau |
| Dépendances | creux 5 ouvert dans la vie ; chapitre ouvert |

**Pour le monde continu** : seul son **accès d'achat** change d'écran, quand l'onglet Aménagements
existera. Les quatre états ci-dessus sont exactement les états visuels de la conception (§3) :
c'est le modèle à suivre pour les autres cavités.

### N-4 · Le passage des loches — retenue le 16 décembre (Q2), codée

Le complément Explorer du 16 décembre permet qu'Explorer paraisse « peut-être dans la Noue », **si
une cavité y est validée et disponible**. Aucune ne l'est : le refuge arrive à la profondeur 37, la
percée est déjà l'ancien seuil du Gour. Cette fiche propose la **seule** cavité nouvelle de la
tranche. Elle reprend la mission candidate « Traces dans la vase » de la fiche du 12 décembre
(§6) plutôt que d'inventer un lieu.

| Champ | Proposition |
|---|---|
| Nature | petite cavité latérale, **vestige** d'un ancien passage que les loches connaissent |
| Ancrage | paroi droite, creux 3, sous leurs terriers. La paroi gauche est prise par le bras (N-2), le creux 5 droit par le refuge (N-3). **Localisation à arbitrer** : elle devient canonique si l'auteur la valide. |
| Fonction | exploration : la première expansion de la Noue, celle qui révèle Explorer |
| Signal naturel | loches qui s'agitent près de la paroi, vase qui s'écoule par une fente, particules de vase dans le puits ; **aucune arche, aucune racine taillée**, rien qui annonce le refuge |
| États | inconnue → **découverte** (fente lisible, obstruée de vase) → **débloquée** (vase dégagée, poche nageable, reliée au puits par un goulet large : les loches y entrent et en sortent, le héros peut les rejoindre ; revue du 16 décembre) → développée : hors tranche |
| Découverte | les loches **accueillies** au moins une fois (`TribusAccueillies` contient `loche`) **et** le creux 3 ouvert dans la vie. Aucun champ nouveau. |
| Ouverture | **unique** (petite cavité, choix C de la conception) |
| Coût (piste) | `1 × CoutBaseDuPalier(5)` = **1 990,7 mana**, ancré comme le refuge et sans levier : le prix d'une descente d'avance. En vie 1, c'est un vrai choix contre creuser. À partir de la vie 2, il ne pèse plus rien (Finding 17), comme les achats de la Noue. Variantes à simuler en 4d : 0,5× et 2×. |
| Effet réel | la poche devient nageable et visitable ; une entrée au Carnet ; **elle rend Explorer visible**. **Aucune production, aucune baisse de coût** (proposé, pour ne pas créer un cinquième achat de production). |
| Où s'achète-t-il | **Explorer** (le 16 décembre : « Explorer porte les achats de passage »). Avant qu'Explorer existe, la première ouverture a besoin d'un accès : voir la question Q1. |
| Sauvegarde (piste) | l'ouverture dans la vie : un rang 0/1 dans `EtatCycle.Bonus`, déjà réinitialisé à la renaissance et déjà sauvegardé. Il faudrait un genre de bonus « ouverture » sans effet : un ajout en queue d'énumération, sans migration. Alternative : un champ dédié dans `EtatCycle`. |
| Renaissance (proposé) | **ouverture réinitialisée**, **découverte conservée** (elle se relit sur `TribusAccueillies`) : à la vie suivante, la fente est visible dès le creux 3, la vase s'est refermée |
| Dépendances | creux 3 ouvert ; loches accueillies une fois. **N'est requise par rien** : la percée N-1 ne dépend pas d'elle. |

**Mise en œuvre (16 décembre, #190).** Noyau et Explorer ; le rendu de la scène est un chantier à part.

- **Modèle** : un registre dédié, `Donnees/RegistreDesCavites` (identifiant figé
  `noue-passage-des-loches`, paroi droite, creux 3, tribu `loche`), et `Noyau/Cavites` (lecture,
  ouverture, prédicat d'Explorer). **Pas** de genre de bonus « ouverture » : `RegistreDesBonus`
  est parcouru par une quinzaine de lecteurs (Mare › Améliorations, « Le chemin connu », la carte,
  la révélation de Mare, l'achat automatique…) qui auraient tous dû l'exclure un par un.
- **Découverte** : relue, jamais stockée (`Cavites.EstDecouverte` : `loche` dans
  `TribusAccueillies` et `PaliersOuverts > 3`).
- **Ouverture** : `Reducteur.OuvrirUneCavite`, refusée en rendant la même référence (non
  découverte, déjà ouverte, mana insuffisant) ; sinon une transition qui débite le prix, sans
  compteur de technique ni effet. Elle s'écrit dans `EtatCycle.CavitesOuvertes`, champ optionnel
  en queue (null lu vide) : la save ne porte la clé `cycle.cavitesOuvertes` que si une cavité est
  ouverte, `VERSION_SAVE` ne bouge pas, aucune migration. La renaissance la vide.
- **État pour la scène** : `Cavites.Lire(etat, id)` → `Inconnue` / `Decouverte` / `Ouverte`.
- **Explorer** : une fiche dans la carte de la Noue (nom, état « Découvert », une phrase, l'effet,
  le prix, **Ouvrir** avec la disponibilité commune #56), sur le modèle de la fiche du refuge ; une
  annonce à l'ouverture.
- **Provisoire `[P]`** : le prix `1 × CoutBaseDuPalier(5)` ≈ 1 990,7 mana, sans levier
  (`Constantes.CREUX_D_ANCRAGE_DU_PASSAGE_DES_LOCHES`, `FACTEUR_DE_PRIX_DU_PASSAGE_DES_LOCHES`) ;
  l'absence d'effet ; les textes à l'écran. Q3 et Q4 restent ouvertes.
- **Parité** : le simulateur n'ouvre jamais la cavité ; aucune constante existante ni référence ne
  bouge.

---

## 3. Graphe des dépendances

```
creux 0 ─ vairons ralliés ──────────────────────────┐
creux 3 ─ loches ralliées ──────────────────────────┤
   │                                                ├─► N-1 percée (creux 6) ─► Gour
   ├─ loches accueillies une fois ─► N-4 découverte  │
   │                                 └─ achat ─► N-4 ouverte ─► Explorer visible
creux 0..5 achats de la Noue ─► N-2 bras (3/8/13 rangs)
creux 5 ouvert + profondeur max 37 (« Un endroit ») ─► N-3 découverte ─ Aménager ─► N-3 refuge
```

- **Sans cycle** : aucune flèche ne remonte. N-4 ne dépend ni de N-2 ni de N-3, et rien ne
  dépend de N-4 sauf la révélation d'Explorer.
- **Sans impasse** : N-1 reste atteignable sans N-4. Un joueur qui n'ouvre jamais N-4 voit Explorer
  paraître à la percée du Gour, comme aujourd'hui (voir §4).
- **Après la renaissance** : N-1, N-2 et l'ouverture de N-4 repartent de zéro ; N-3 et la
  découverte de N-4 restent. Le refuge tient les creux 0 à 5, donc le creux 3 est ouvert au réveil
  et N-4 redevient achetable aussitôt. Aucun ordre d'achat ne bloque un autre.
- **Ordre libre** : en vie 1, au creux 3, le joueur choisit entre creuser, monter les loches,
  acheter les améliorations de la Noue ou ouvrir N-4. Aucun ordre global imposé (choix C).

## 4. Prédicat d'Explorer (pour l'arbitrage 4)

**Décidé le 16 décembre (Q1 oui)** et codé : `Cavites.ExplorerEstRevele`, lu par
`Revelation.ExplorerUtile`. Le premier terme est lu comme « découverte dans une vie quelconque »
(`loche` accueillie et `ProfondeurMaxAtteinte > 3`) pour qu'il ne redescende pas après une
renaissance ; l'ancien seuil du Gour reste lu en secours (il est couvert par le nouveau dans toute
partie jouée). Note : `ProfondeurMaxAtteinte` compte les creux ouverts, `≥ 6` veut donc dire
« toute la Noue ouverte », un creux avant le Gour.

Proposé, et lisible sur l'état existant sans champ nouveau : Explorer est visible quand **N-4
est découverte** (loches accueillies une fois, creux 3 ouvert) **ou** quand la profondeur maximale
atteinte dépasse la Noue (`ProfondeurMaxAtteinte ≥ 6`).

- La conception demande « la première expansion réellement **possible** », pas réalisée :
  c'est la découverte, pas l'ouverture, qui révèle.
- **Anciennes sauvegardes** : toute partie passée par le Gour a `ProfondeurMaxAtteinte ≥ 6`,
  donc Explorer reste visible. Aucune migration.
- **Persistance** : les deux termes ne redescendent jamais. Une fois paru, Explorer ne disparaît
  plus, même à la renaissance.
- Sans N-4 (si l'auteur la refuse), le prédicat se réduit au second terme : c'est le seuil actuel.

## 5. Matrice de conservation de la tranche (pour l'arbitrage 6)

| Élément | Dans la vie | À la renaissance | Source |
|---|---|---|---|
| N-1 percée | ouverte | refermée | décidé (Codex) |
| N-2 bras, ses rangs | étendu | réinitialisé | décidé (Codex, 9 décembre) |
| N-3 découverte | connue | **conservée** | décidé (spec du refuge) |
| N-3 réalisation, creux tenus | tenue | **conservée** | décidé (spec du refuge) |
| N-4 découverte | connue | **conservée** (relue sur l'état) | décidé (Q2), codé |
| N-4 ouverture | ouverte | réinitialisée | décidé (Q2), codé |
| Explorer visible | oui | **conservé** | décidé (Q1), codé |

Aucune conservation nouvelle ne passe par le Sel ni par une amélioration de renaissance dans cette
tranche. La conservation acquise (conception §5) attend une cavité qui la justifie.

## 6. Questions pour l'auteur

| # | Question | Proposition |
|---|---|---|
| Q1 | Avant qu'Explorer existe, où s'achète la **première** ouverture (N-4) ? Explorer ne peut pas porter l'achat qui le révèle. | **Décidée oui le 16 décembre** : Explorer paraît à la **découverte** de N-4 ou à `ProfondeurMaxAtteinte ≥ 6` (§4) ; il existe donc déjà quand N-4 devient achetable. Codé. |
| Q2 | Valider N-4 : un vestige des loches, paroi droite, creux 3 ? | **Retenue le 16 décembre** pour la suite de la tranche (revue de la planche 4b : emplacement, vase, goulet). Voir la conception, §10. |
| Q3 | L'ouverture de N-4 n'a **aucun effet de production** ? | **Ouverte** ; codé ainsi à titre provisoire `[P]`. Oui. Un effet ferait un cinquième achat de production pour la Noue, ce que la fiche du 12 décembre et le gel de C8 écartent. |
| Q4 | Le prix de N-4 : 1× `CoutBaseDuPalier(5)` ? | **Ouverte** ; codé ainsi à titre provisoire `[P]`. Oui : mesuré en 4d (§7), 4 min de retard au Gour en vie 1, rien ensuite. |
| Q5 | Le bras de gauche (N-2) reste un développement de Mare, hors Explorer ? | Oui (§2, N-2). |
| Q6 | L'achat du refuge passe à Mare › Aménagements quand l'onglet existera ? | Oui, conformément au 15 décembre ; sans changer son prix ni ses règles. |

## 7. Mesure 4d du prix de N-4 (16 décembre)

Outil : `Assets/IdlePond/Tests/MesureDuPassageDesLochesTests.cs` (`Explicit`, à la demande). Il
tourne dans Unity (`outils/unity.sh tests EditMode IdlePond.Tests.MesureDuPassageDesLochesTests`)
ou sous .NET, et écrit `Logs/mesures/passage-des-loches.md`. Simulateur de référence, graine 7,
trois vies, pas d'une minute. La cavité est **émulée** : son prix est retiré du mana une fois par
vie, sans effet en retour. Aucune constante ni aucun registre ne bouge.

| Prix (vie 1) | Retard au Gour, si le joueur épargne dès la découverte | Retard en fin de vie |
|---|---:|---:|
| ×0,5 = 995 mana | 1 min | 0 |
| ×1 = 1 991 mana | **4 min** | 0 |
| ×2 = 3 981 mana | 7 min | 0 |

- **Vie 1** : les loches sont accueillies et le creux 3 ouvert à **22 min** ; le Gour est percé à
  **27 min** sans la cavité. Au prix ×1, épargner pour elle coûte 4 minutes, soit environ 15 % du
  temps jusqu'au Gour : un vrai choix, sans blocage. Un joueur qui n'achète que s'il lui reste
  du mana (« opportuniste ») l'ouvre juste après le Gour, sans retard.
- **Vies 2 et 3** : tout arrive à la première minute (découverte, achat, Gour). Le prix ne pèse
  plus rien, comme les achats de la Noue (Finding 17).
- **La fin de la vie ne bouge pas** (188 min en vie 1), à aucun prix.

**Ce que cela dit de N-4.** En vie 1, elle ne révélerait Explorer que **cinq minutes** avant la
percée du Gour, qui le révèle de toute façon. Son intérêt pour la navigation est donc mince. Il
reste celui d'une première cavité à ouvrir dans la Noue, avec ses états visuels, avant le Gour.
C'est une donnée pour Q2 : valider N-4 pour ce qu'elle montre, pas pour avancer Explorer.
Pour Q4, si N-4 est validée, **×1** est le seul prix qui pèse sans freiner.

## 8. Ce qui suit

- **4d** : fait pour N-4 (§7). Reste le chiffrage d'éventuelles autres cavités, une fois Q2 tranchée.
- **4b** : la planche de la Noue peut montrer N-4 dans ses états découverte et débloquée, à côté
  de N-3, sans jamais montrer une arche avant « Un endroit ».
- **4e** : maquette d'Explorer à sa première apparition, avec une seule cible (N-4) et la percée
  à venir.
- **4f** (après J3) : l'intégration seulement si Q1 à Q4 sont tranchées.
