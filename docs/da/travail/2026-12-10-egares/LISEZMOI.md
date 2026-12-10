# Les égarés du refuge — prototypes de travail (#133)

Produits par `python3 -I outils/da/egares.py`. **Statut : prototype, à valider** (concepts validés
par l'auteur le 2026-12-10 ; voir `docs/etudes/2026-12-10-egares-d-ambiance.md`). Rien n'est encore
dans `Assets/` ni dans le jeu.

| Fichier | Contenu |
|---|---|
| `lobe-i0..2.png` | le Lobé : marche sur ses nageoires lobées (i0/i1), pique du nez (i2) |
| `feuille-i0..1.png` | la Feuille : ondule et dérive, de travers |
| `bossu-i0..2.png` | le Bossu : nageoires qui battent pour rester au fond (i0/i1), clignement (i2) |
| `planche-des-egares.png` | les trois sur un fond de travail de la cavité, avec l'alevin pour l'échelle, ×1 et ×6 |
| `egares-anime.gif` | le Lobé va et vient sous l'arche, la Feuille dérive, le Bossu remonte malgré lui puis redescend |

Choix faits pour respecter les précisions de l'auteur :

- **Lobé** : petit corps juvénile, grosse tête, grand œil ; gris d'ardoise, ventre vert-d'eau, taches
  crème. Ni la masse ni le bleu-noir nacré des Gardiens de la mer close : la parenté se devine
  (nageoires lobées, marche sur le fond), elle ne se lit pas.
- **Feuille** : verre pâle cerné d'un trait froid, œil noir, points d'argent : visible sur le brun
  sombre de la cavité sans demi-transparence.
- **Bossu** : rond, doux, un grand œil et une joue ; il cligne ; la remontée est un déplacement en
  jeu, pas une grimace. Il n'apparaît qu'après la réalisation du refuge.
- Aucun éclat ni lumière ; pour le **mouvement réduit**, chacun garde sa pose i0 (le Bossu,
  accroché sous sa racine).

À faire après validation : le passage au gabarit de la faune (`RegistreDArt`, `Art/Faune`), les
places dans la cavité (emplacements prédéfinis, liés à l'état réel du refuge), la vérification à
390, 360 et 320 px de large.
