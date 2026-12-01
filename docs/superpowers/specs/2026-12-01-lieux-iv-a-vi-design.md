# Les lieux IV à VI — la Fosse, la Faille, la Saumure — design

Écrit le 2026-12-01. Décidé en conversation le même jour.

## Ce que l'auteur a tranché

| Question | Réponse |
|---|---|
| La portée | **Les trois lieux d'un coup** : tout le monde livré, 62 paliers |
| Les noms | **la Fosse** (IV, le Gel), **la Faille** (V, la Braise), **la Saumure** (VI, le Sel) |
| Les espèces | les noms du Codex v1.3, de la plus petite à la plus puissante ; le cœlacanthe ferme la Saumure |

Dérogation à la règle d'engagement, comme le Gour et l'Aven : aucun lieu n'a été joué en vrai.

## Ce qui change

- **Noyau** : `ASSISES_LIVREES = 6`, `PALIERS_LIVRES = 62`. Onze espèces nommées (Fosse : givrin,
  aveugle, silure, esturgeon ; Faille : cyprin, salamandre, dormeur, bichir ; Saumure : myxine,
  chimere, coelacanthe). Douze bonus de lieu au gabarit du Gour, décalés du premier palier de chaque
  lieu ; neuf reliques au gabarit de l'Aven ; expéditions de 12, 18 et 24 h (continuer à tripler
  ferait une semaine) ; 44 seuils en queue des seuils et trois fonds (`franchissement-fond-de-la-
  fosse`, `-faille`, `-saumure`) en queue du registre.
- **Textes** : noms, « de la Fosse »…, arrivées, tribus (nom, représentant, comportement, texte),
  seuils, bonus, reliques, fonds. Tout ce qui touche aux tribus est PROVISOIRE.
- **Scène** : les décors préparés le 2026-11-26 (`Fonds/assise-4/5/6`) deviennent `Fonds/fosse`,
  `faille`, `saumure` ; le générateur les reproduit à l'octet. Leur lumière continue de baisser sans
  jamais remonter (GDD §15.2) : la Fosse de 0,13 à 0,097, la Faille de 0,094 à 0,061, la Saumure de
  0,058 à 0,037 — très sombre, à juger à l'écran ; ce qui luit sans éclairage tient la vue.
- **Marques** : la minéralisation (Fosse, dos), l'épaississement (Faille, ventre, et une teinte du
  corps). La Saumure n'en a pas : sa marque, au Codex, c'est la pierre ; elle reste hors de
  `ASSISES_DESSINEES`.
- **Tribus à l'écran** : un éclat à la couleur de chaque tribu, sur son moment (seuil, ralliement
  d'une autre tribu, descente rouverte, eau troublée — `Tribus.ECLATS`). Moins singulier que les
  dix premières : à reprendre une par une avec l'auteur.
- **Art** : onze poissons et leurs représentants (`especes.py`, cadres communs inchangés, aucun
  dessin existant ne bouge), deux marques (`heros.py`), neuf icônes de reliques.
- **Son** : trois ambiances (`Synthe`) — la Fosse presque silencieuse (givre qui tinte, glace qui
  craque), la Faille qui gronde (bulles de lave, vapeur), la Saumure qui respire (houle, notes
  longues). Les dix sons d'avant ressortent à l'octet.

## Vérifié

620 tests EditMode purs sous .NET (dont `LieuxProfondsTests`) ; parité régénérée et consignée
(`RESULTATS.md`, journal) ; le code compile contre Unity 2021.3. Le contenu livré est le monde
entier : 92 h de jeu actif, fond à la 13ᵉ vie.

## Hors périmètre

La fin (la pierre, les actes VII à IX, BACKEND lot 5) ; les égarés ; la faune d'ambiance des lieux
IV à VI ; des réactions singulières pour leurs tribus ; le vrai dessin.
