# Copies de travail des sources du 8 décembre 2026 (ticket #61)

Produites par `python -I outils/da/sources.py` à partir de [../../sources/2026-12-08](../../sources/2026-12-08/README.md).
Le script n'ouvre les `.aseprite` qu'en lecture (empreintes vérifiées avant et après ;
`outils/da/test_aseprite.py` refait la vérification et retrouve les emprises du catalogue).
**Rien n'est déposé sous `Assets/`** : l'import attend la validation des rôles par l'auteur.

| Fichier | Contenu |
|---|---|
| `{nom}.png` | Copie aplatie, recadrée sur l'emprise visible ; les calques « template » sont ôtés. |
| [planche-echelle.png](planche-echelle.png) | Les dix sources à l'échelle de la scène (360 px), à côté des gabarits en place ; la ligne jaune marque la hauteur de bande (84 px). |
| [planche-fonds.png](planche-fonds.png) | Chaque source sur la bande réelle de la Noue, du Gour et de l'Aven (×3). |
| [planche-cadrages.png](planche-cadrages.png) | Chaque source dans le lieu proposé, aux trois cadrages (360 px ×2, 240 px ×3, 180 px ×4), à largeur d'écran constante. |
| `releve.json` | Canevas, emprise, calques, palette, demi-transparence, empreinte de la source, rôle proposé. |

## Ce que montrent les planches

- **L'échelle est celle d'un portrait, pas de la scène.** Neuf sources sur dix sont à la taille
  du héros adulte (97×62) ou au-delà : le brochet fait 99 px de long, l'hippocampe 98 px de haut
  et le banc de sardines 119×99 dépassent la bande de 84 px. La grenouille dorée fait 46×33 quand
  la grenouille-chantre en place fait 14×8. Les gabarits interdisent de réduire en lissant : une
  intégration dans la scène veut un **redessin** à l'échelle (troupe 24 px, représentant 60 px,
  faune de quelques pixels). À cette taille, les sources conviennent telles quelles à des
  **portraits de Bibliothèque** (#39), où la faune a déjà ses vignettes.
- **Règles techniques tenues** : aucun pixel demi-transparent, palettes courtes (3 à 13 couleurs).
  Aucune de ces couleurs n'est encore dans `RegistreDArt` : à y ajouter avant tout dépôt.
- **Contraste** : le calmar, les crabes, la grenouille et le poisson clown se lisent sur les trois
  fonds. La raie manta (vert sombre) se perd presque sur la Noue ; l'hippocampe (bleu) et la
  tortue (brun-vert) perdent du relief sur l'Aven violet. Le brochet tient partout.
- **Silhouettes** : le « brochet » se lit comme une perche (corps haut, dos épineux, rayures) ; le
  catalogue demande déjà de l'allonger pour la Cour des Brochets. Les deux crabes partagent leur
  silhouette au pixel près (même emprise 59×53) : à différencier avant tout usage commun.
- **Calque guide** : dans `crabe-a-pinces-chaudes`, le calque « template » est resté visible ;
  la copie l'ôte, comme pour les autres.

## Ce qu'il reste à l'auteur (rien n'est décidé ici)

1. Confirmer la provenance et les droits de diffusion des dix dessins.
2. Valider ou corriger les rôles proposés (`releve.json`, repris du catalogue) : grenouille dorée
   en variante de la grenouille-chantre, brochet en référence de la Cour, tortue en concept des
   Carapaces, sardines en étude de banc ; les créatures marines restent à arbitrer.
3. Choisir pour chaque rôle validé : portrait de Bibliothèque à la taille d'origine, ou redessin à
   l'échelle de la scène (avec storyboard nage/marche/repos avant toute spritesheet).

Ensuite seulement : export PNG sous `Assets/IdlePond/Art/`, couleurs dans `RegistreDArt`,
`GabaritsTests`, captures et recette WebGL, dans une PR d'intégration distincte.

## Dérivations à l'échelle (rôles validés en provisoire le 2026-12-08)

L'auteur a validé en provisoire les droits et les rôles proposés, en demandant de modifier les
sprites. `python -I outils/da/derives.py` écrit dans [derives/](derives/) les dérivations,
redessinées au pixel, et leur planche de contrôle.

| Dérivation | Cadre | Ce qui est repris | Ce qui change | État |
|---|---|---|---|---|
| [grenouille-doree-i0/i1](derives/planche-grenouille-doree.png) | 14×8, celui de la grenouille-chantre | Robe jaune, ombre orangée, contour orange, taches noires du dos | La silhouette est celle de la grenouille-chantre en place (yeux sur le dessus, deux images, la gorge qui se gonfle au chant) : un premier essai de profil, comme la source, ne se lisait plus à 14 px. Les taches passent au noir commun de la faune (#121C1A). | À valider sur la planche. |

Le brochet, la tortue et les créatures marines restent en planches : la Cour des Brochets et les
Carapaces ne se montrent pas encore (pas avant l'acte VIII pour les Carapaces), et les espèces
marines n'ont ni habitat ni rôle arrêtés.

Une fois la planche validée : déposer les deux images sous `Assets/IdlePond/Art/Faune/`, ajouter
les cinq couleurs à `RegistreDArt.FAUNE_DESSINEE`, et décider où la variante paraît (une
grenouille dorée parmi le chœur, par exemple) — un choix de rendu seul, sans bonus ni règle.
