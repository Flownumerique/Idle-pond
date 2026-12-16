# Éveils du héros : runes (I) et voile (II) — prototype à valider (#134)

**Statut : prototype à valider par l'auteur.** Rien n'est intégré : aucun asset d'`Assets/`, aucun
code de jeu, aucune mécanique ni effet économique n'ont changé. Tout est généré en mémoire par
`python -I outils/da/eveils.py` (Pillow) à partir des sprites validés (`Art/Heros/corps-*`,
`marques/*`, `eveil/*`). La silhouette dorée, la palette (turquoise `#1EA8B8`, turquoise clair
`#7FE6E8`, crème `#FFF4D0`) et les seuils (renaissances 1, 3, 6, 10) ne changent pas.

## Constat sur les éveils actuels

- **I · runes** : deux ou trois glyphes de 3 à 5 px, turquoise sur orange, sans contour. Au cadrage
  réel de la mare (1 px d'art = 1 px d'écran, 34 à 97 px de long) ce sont quelques pixels ; à
  l'échelle du portrait ils ressemblent à des taches. La couleur est bonne (complémentaire de l'or),
  c'est la **taille** et le **manque de contraste local** qui sont en cause : pas de liseré, les
  glyphes se mélangent aux hachures de la marque et au dégradé du flanc.
- **II · voile** : trois fils d'un pixel, crème pointillé au bord. Plus tassé qu'en 2026-12-09 (corrigé le
  2026-12-10), mais fin et pâle : à taille réelle il se lit comme du bruit autour de la queue,
  surtout au stade 0 (12 px de marge seulement). L'écart avec l'éveil III (anneau) est net, celui
  avec I n'est pas le problème ; c'est la **présence** du voile qui manque.
- Contrainte de cadre : le voile ne peut pas dépasser la marge d'éveil (12, 15, 21, 27 px). Les
  variantes en tiennent compte ; les agrandir demanderait de changer `MARGES_D_EVEIL` (hors périmètre).

## Fichiers

| Fichier | Contenu |
|---|---|
| `planche-eveil-1-runes.png` | éveil 0, I actuel, I-A, I-B, I-C. Colonnes : taille réelle de la mare (4 stades) ; x3 plus proche voisin ; portrait de la fiche (stade 1, toile 300 px de haut). Les cinq marques sont posées pour vérifier qu'aucune n'est masquée. |
| `planche-eveil-2-voile.png` | II actuel, V1, V2, puis deux combinaisons (A + V1, B + V2). Mêmes colonnes, portrait au stade 2, image 1 sur 2 de l'ondulation. |
| `voile-anime.gif` | actuel / V1 / V2 au stade 2, x4, deux images à 3 Hz (la cadence de `HerosEnPixels`). |

## Variantes

**Éveil I (runes)**, tous les glyphes restent sur le flanc, hors contour, hors marques, hors œil :
- **A · liseré profond** : glyphes un cran plus grands (3, 4, 5, 6 px selon le stade), turquoise
  clair avec cœur crème, cerclés d'un liseré turquoise sombre `#083E56`. Le plus lisible.
- **B · glyphes lumineux** : mêmes tailles, glyphes crème avec une lueur turquoise de 1 px. Plus
  « magique », moins net sur fond clair (le ventre pâle).
- **C · frise** : plus de glyphes (3 à 4), plus petits, liseré comme A, répartis sur toute la
  longueur du flanc. Raconte « une inscription » mais se lit en bruit à taille réelle.

**Voile II** :
- **V1 · rubans épais** : mêmes trois rubans, mais 2 px à la racine, crème puis turquoise clair puis
  turquoise, ondulation plus ample, bout effiloché. Reste dans le vocabulaire validé (rubans fluides).
- **V2 · nappe** : une étoffe tramée (Bayer) qui s'évase derrière la queue et s'efface, fils crème
  sur les bords. Très visible, mais lourde : elle masque la queue et s'éloigne de « rubans ».

## Recommandation

**I-A + V1.** A est la seule variante qui gagne en lisibilité à tous les stades et dans le portrait
sans changer de langage visuel ; V1 donne au voile la présence qui lui manquait en conservant
des rubans (Q31, 2026-12-10 : « rubans fluides et assez longs »). B est une bonne alternative si l'on
veut un éveil I plus lumineux (en jeu, le halo se verrait mieux sous le point de lumière du héros) ;
V2 est écartée car elle couvre la caudale et tire vers l'éveil IV (aura). Coût d'intégration d'A + V1 :
seuls les fichiers `eveil/runes-s*.png` et `eveil/voile-s*-i*.png` seraient régénérés
(`outils/da/heros.py`), aucun code.

## Questions à juger

1. Les runes A (liseré sombre) sont-elles acceptables, ou le liseré dénature-t-il la douceur du pixel
   art du héros (B, sans liseré, serait l'alternative) ?
2. Veut-on 2 ou 3 runes (aujourd'hui 2, 2, 3, 3 selon le stade) ou toujours 2, plus grosses ?
3. Voile : rubans épais (V1) ou nappe (V2) ? Acceptes-tu de ne pas élargir la marge d'éveil ?
4. Les runes doivent-elles rester statiques, ou pulser (clignotement lent) ? Ce n'est pas prototypé.

## Limites du prototype

Rendu approché : fond d'eau en dégradé (pas la vraie mare, ni l'éclairage du héros), portrait
mis à l'échelle au plus proche voisin (Unity lisse). Les runes sont placées par un script (zone du
flanc déduite du corps et des marques), le placement final serait à retoucher à la main si validé.
Les captures de contrôle d'Unity (`portrait-eveil-*.png`) n'ont pas pu être régénérées pendant ce
prototype ; la comparaison « actuel » est faite avec les sprites eux-mêmes.
