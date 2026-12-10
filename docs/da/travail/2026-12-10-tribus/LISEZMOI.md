# Les quinze tribus des lieux III à VI, redessinées (#131) — 2026-12-10

> **Statut : PROPOSITION À VALIDER À L'ŒIL.** Les fiches (noms, silhouettes, palettes) sont
> validées ; ces dessins les appliquent. Rien n'est figé : `outils/da/especes.py` les régénère.

Planches : `representants-avant-apres.png` (≈ 60 px, ×3) et `troupe-avant-apres.png` (24 px, ×5).
Dans chaque paire, **à gauche l'ancien dessin, à droite le nouveau** (fond plus sombre).

Contraintes tenues : le cadre commun ne bouge pas (39 × 27 pour la troupe, 94 × 58 pour les
représentants) ; les six premières tribus sont identiques au pixel près ; la palette est
reportée dans `RegistreDArt.ESPECES_DESSINEES`.

| Tribu | Ce qui la distingue maintenant (fiche) | Le représentant |
|---|---|---|
| néonelle | minuscule (× 0,8), indigo, trait néon cyan | l'Étoile-mère : nageoires longues, trait dédoublé |
| archer | corps haut et plat, bouche tournée vers le haut, barres, œil violet | la Sentinelle : une barre de plus, œil cerclé de blanc |
| hachette | profil de hachette (ventre en lame), ventre-miroir, quille violette | le Miroir ancien : tain terni |
| torpillon | long, anale ondulante sous tout le ventre, zigzags | le Grand Foudroyé : cicatrice blanche en zigzag |
| givrin | fuseau clair, arête et côtes visibles | le Maître tailleur : dorsale en lame de givre |
| aveugle-qui-chante | rose pâle, **sans yeux**, ligne latérale argent | le Premier Chanteur : gorge plus large |
| silure | tête large, barbillons-racines qui traînent | l'Ancêtre : givre fin |
| esturgeon | museau en éperon, écussons de quartz | le Gardien : plaque fendue |
| cyprin | minuscule (× 0,75), orange, ventre soufre | l'Étincelle : nageoires blanc chaud |
| salamandre | rose-rouge, panache de branchies de braise | la Mère : plus grande, branchies sombres |
| dormeur | long, brun-gris, nageoires filiformes | le Scellé : éclats de croûte |
| bichir | cuirasse en losanges brun-rouge, crête de pinnules | le Vieux Dragon : crête ébréchée |
| myxine | anguille nacrée, sans nageoires visibles | la Plus-Ancienne : cristaux de sel |
| chimère | grosse tête, queue en fouet, yeux d'argent immenses | l'Œil d'argent : l'œil plus clair |
| cœlacanthe | massif, bleu-noir taché de nacre, nageoires lobées, queue à trois lobes | le Premier Gardien : le plus sombre |

Limites connues : à 24 px, la néonelle et le cyprin (minuscules) n'ont qu'un pixel d'œil ; les
arêtes du givrin et les fils du dormeur se lisent surtout chez le représentant. Translucidité
du givrin et de la chimère rendue par des teintes claires (pas d'alpha partiel dans la palette).
