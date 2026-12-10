# Les égarés du refuge — prototypes de travail (#133)

Produits par `python3 -I outils/da/egares.py`. **Statut : prototype, à valider** (concepts validés
par l'auteur le 2026-12-10 ; voir `docs/etudes/2026-12-10-egares-d-ambiance.md`). **Dans le jeu depuis
le 2026-12-10, à titre PROVISOIRE** : sprites `Assets/IdlePond/Art/Faune/egare-*.png`, placement pur
`Jeu/Scene/HabitantsDuRefuge.cs`, dessinés par `FauneDAmbiance` dans la cavité du refuge.

| Fichier | Contenu |
|---|---|
| `Art/Faune/egare-lobe-i0..2.png` | le Lobé : marche sur ses nageoires lobées (i0/i1), pique du nez (i2) |
| `Art/Faune/egare-feuille-i0..1.png` | la Feuille : ondule et dérive, de travers |
| `Art/Faune/egare-bossu-i0..2.png` | le Bossu : nageoires qui battent pour rester au fond (i0/i1), clignement (i2) |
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

Ce qui est fait (2026-12-10) : gabarit de la faune (cadre commun, palette dans
`RegistreDArt.FAUNE_DESSINEE`, catalogue d'art) ; places prédéfinies dans la cavité ; présence
déduite de l'état réel du refuge, sans donnée sauvegardée :

| État du refuge | Habitants |
|---|---|
| proposition connue | le Lobé, qui va et vient devant la bouche et pique du nez devant la racine fendue |
| la vie suivante, ou deux creux plus bas dans la même vie | + la Feuille, à la lisière, hors de la cavité |
| aménagement réalisé (et toutes les vies suivantes) | le Lobé posé au fond, la Feuille calée dans la cavité, le Bossu accroché sous le linteau |

Reste : la vérification dans Unity (rendu, ordre de dessin, cadrages 390, 360 et 320 px, mouvement
réduit) et la validation des dessins.
