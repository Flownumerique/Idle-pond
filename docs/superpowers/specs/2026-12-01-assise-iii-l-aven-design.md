# L'assise III — l'Aven — design

Écrit le 2026-12-01. Décidé en conversation le même jour (trois questions, trois réponses).

## Intention

Demande de l'auteur : « continue le développement des autres zones de jeu ». Le lieu III est le
seul dont le nom et les espèces sont fixés au Codex (§2, 2026-11-26) et dont le décor est déjà
dessiné : c'est lui qu'on livre.

### Ce que l'auteur a tranché

| Question | Réponse |
|---|---|
| La portée | **Jouable de bout en bout** — les douze paliers s'ouvrent (30 en tout) |
| L'ordre des tribus | **Néonelle, archer, hachette, torpillon** : de la plus petite à la plus puissante |
| La dérivation à l'écran | **Proposée par Claude, provisoire**, à valider (Codex §2) |

**Dérogation consignée**, comme pour le Gour : ni la Noue ni le Gour n'ont été mesurés en vraie
partie. La règle d'engagement (GDD §12) vaut de nouveau pour le lieu IV : il attend la mesure.

## §1. La grille (GDD §6.2)

| Ligne | L'Aven |
|---|---|
| **Nom** | l'Aven, /a.vɛ̃/ — le puits naturel du calcaire, qui s'ouvre vers le bas. Identifiant `aven` |
| **Magie** | l'Éclat (`eclat`) : la lumière et la foudre, la décharge — violet électrique, blanc |
| **Lumière** | Elle reprend sous la dernière du Gour (0,20) et descend de 0,19 à 0,135 (GDD §15.2) ; ce qui tient la vue, c'est ce qui luit (membrane, veines d'éclat, luminescence) |
| **Faune propre** | la néonelle (palier 18), l'archer (21), la hachette-miroir (24), le torpillon (27) |
| **Marque** | la luminescence : des photophores violets le long du flanc, avec une petite lumière |

## §2. Ce qui change dans le code

- **Noyau** : `Assises.ASSISES_LIVREES = 3`, `PALIERS_LIVRES` 18 → 30 ; quatre espèces nommées ;
  quatre bonus de lieu (`aven-veines`, `-eclat`, `-recif`, `-fossiles`, au gabarit du Gour décalé
  de son premier palier) ; trois reliques (`relique-aven-1`, `-2`, `-exploit`) ; une durée
  d'expédition de 6 h et une chance de relique de 0,30 ; seize seuils (en queue des seuils) et
  `franchissement-fond-de-l-aven` (en queue du registre). Le rapport du fond du Gour est réécrit :
  sous le Gour, il y a l'Aven.
- **Textes** : noms, « de l'Aven », l'arrivée (« L'Aven. Un récif mort, et l'eau qui crépite… »),
  tribus, reliques, bonus, succès. Tous provisoires pour les tribus.
- **Sauvegarde** : rien à migrer, la limite de contenu est déjà relevée au chargement.
- **Scène** : `ASSISES_DESSINEES` gagne `aven` ; couleurs des quatre espèces ; la marque ; quatre
  réactions (`Constellation`, `Trait`, `Bond`, `Arc`, pures dans `Tribus`, dessinées par
  `ComportementsDesTribus` avec l'éclat teinté) ; trois icônes de reliques.
- **Art** : `outils/da/especes.py` dessine les quatre poissons et leurs représentants dans les
  cadres communs inchangés (39 × 27, 94 × 58 : aucun dessin existant ne bouge) ; `heros.py` la
  marque ; le décor `Fonds/assise-3` devient `Fonds/aven` (le générateur reproduit ses 220
  provisoires à l'octet) ; le catalogue d'art et celui des sons sont complétés à la main, avec des
  `.meta` neufs.
- **Son** : `ambiance-aven` (Synthe) — un bourdonnement grave en quinte, des tintements de verre,
  des crépitements, deux décharges. Fabriqué sous .NET ; les neuf sons d'avant y ressortent à
  l'octet près.

## §3. La parité

Régénérée hors de l'éditeur et consignée (`RESULTATS.md`, journal, 2026-12-01). L'écriture des
flottants de Mono est reproduite : le même générateur, lancé sur le code d'avant, redonne les trois
références d'avant à l'octet près.

## Critère de réussite

1. Sous .NET : 605 tests verts (noyau, parité, tribus, puits, eau, sons) ; `AvenTests`.
2. Dans Unity, à faire : `outils/unity.sh tests EditMode` et `PlayMode` (dont `GabaritsTests`,
   rejoué en Python ici) ; dans l'atelier, creuser sous le Gour : la percée, la membrane violette,
   les quatre tribus, leurs réactions, la luminescence du héros, l'ambiance.

## Hors périmètre

Les lieux IV à VI (noms à fixer) ; le vrai dessin.

## Ajouts du même jour

- **La faune d'ambiance de l'Aven** (provisoire) : les lucioles d'eau. Dans la mare, ce sont
  les grains d'éclat de son décor ; la bibliothèque a leur portrait (`outils/da/faune.py`,
  `Faune.LUCIOLE`) et leur texte.
