# Le refuge sous les racines — planche de recette DA (J3)

16 décembre 2026. Première étape de J3 dans `docs/ROADMAP.md` : la recette DA du refuge (#74,
#133, #140), avant de le vivre dans la vraie partie.

`planche-refuge.png` réunit des **captures Unity réelles** de `main`, sans retouche. Les vues
séparées sont `1-1.png` à `5-5.png`. Pour les régénérer :

```
bash outils/unity.sh captures
python -I outils/da/planche_refuge.py Logs/captures docs/da/travail/2026-12-16-planche-refuge
```

Les captures viennent de `CapturerLeRefuge` dans `TestsDeJeu/CapturesDeControle.cs`. Elles
utilisent une graine fixe et la Noue naturelle (sans amélioration locale), qui est la Noue de la
vie qui se réveille au refuge.

## Ce que la planche a révélé, et qui est corrigé ici

**L'arche n'entrait pas dans le cadrage « le lieu » en portrait.** La spec du refuge demande
qu'elle y entre (§6.5) et que le déplacement latéral permette de l'atteindre (§6.6). Mais ce
déplacement n'existait que dans une Noue **élargie**. Or la vie qui se réveille au refuge commence
dans une Noue **naturelle**, puisque les améliorations locales retombent à la renaissance. Sur
téléphone, l'arche restait donc coupée au bord droit (vue 1-1). On ne la voyait en entier que dans
la vue d'ensemble, où elle fait environ 70 px sur 1 080, ou pendant l'éclosion.

La correction : dès que le refuge est découvert, le creux du refuge se parcourt aussi dans la Noue
naturelle, jusqu'au bord réel du décor et pas plus loin (vue 1-2). Les autres creux d'une Noue
naturelle ne se parcourent toujours pas. Le test PlayMode
`NoueElargieJouableTests.Le_refuge_se_rejoint_dans_la_noue_naturelle` vérifie ce comportement.

## Mesures

- **La cavité** fait environ 230 px de large sur 1 080 dans une capture portrait (k = 3), soit à
  peu près un cinquième de la largeur d'un téléphone.
- **Les égarés** sont des sprites de 17 à 18 × 7 à 10 pixels d'art, soit environ 54 px sur 1 080 :
  5 % de la largeur, environ 5 mm sur un iPhone.

## Questions à l'auteur, en regardant la planche

1. **L'arche affaissée se lit-elle comme une arche ?** Dans la vue 2-1, on voit surtout une poche
   sombre et quelques racines tombées. L'idée « elle cède au passage » ne passe peut-être pas sur
   une image fixe.
2. **Les égarés sont-ils assez visibles ?** Ils sont gris pâle sur l'eau sombre de la poche
   (vues 2 et 3). Faut-il éclaircir leur contour, ou laisser cette discrétion voulue ?
3. **La différence entre « affaissée » et « tenue » est-elle évidente sans lire de texte ?** La
   comparaison est entre les vues 2-2 et 2-3.
4. **L'éclosion sous l'arche** (rang 5) : l'œuf se distingue-t-il de l'arche ? Le trajet de
   l'alevin jusqu'à sa place est-il assez lent pour être vu ?
5. **Le glissement vers la droite est-il découvrable ?** Rien n'indique au joueur qu'on peut
   glisser vers le refuge. Faut-il un indice, par exemple une lueur au bord droit tant que l'arche
   est hors champ ?

## Reste à vérifier sur appareil

À vérifier avec la partie de recette `reveil-au-refuge` (`outils/recette/parties/`) :

- le glissement vers l'arche au doigt ;
- le toucher de l'arche, qui ouvre Explorer sur la fiche du refuge ;
- le mouvement réduit ;
- le rechargement de la partie.

## Arbitrage de l'auteur — 16 décembre 2026

**GO pour poursuivre J3 avec ces ajustements.** L'auteur valide la correction du déplacement
horizontal dans la Noue naturelle. Le refuge doit devenir un lieu auquel le joueur s'attache : c'est
la première construction permanente de sa civilisation et son futur point de renaissance. Les tests
sur appareil restent à faire avant la validation définitive.

1. **Arche affaissée : à retravailler.** On y voit surtout une poche sombre. L'auteur veut garder
   une partie de la structure debout, avec une cassure identifiable, une racine pendante et
   quelques débris. Le joueur doit comprendre d'instinct qu'il peut restaurer cet endroit.
2. **Égarés : à rendre plus visibles.**
   - Garder leur aspect désaturé, mais éclaircir un peu leurs contours.
   - Les agrandir de 15 à 20 %, pour qu'on les reconnaisse un par un sur téléphone.
   - Leur rendre un peu de couleur après la restauration du refuge.
3. **Différence entre les deux arches : validée, avec retouches.** Le refuge aménagé doit avoir
   plus de vie, et donner un sentiment de sécurité et de permanence :
   - des racines tressées plus détaillées ;
   - quelques pousses végétales ;
   - des reflets dorés de Sève ;
   - une lumière intérieure douce ;
   - des égarés au comportement plus serein.
4. **Éclosion : œuf validé, trajet à ralentir.** Le trajet de l'alevin jusqu'à sa place dure
   aujourd'hui 0,88 s, en ralentissant. Il passera à **2,5 s** pour la première éclosion au refuge et
   à **1,5 s** pour les suivantes. En mouvement réduit, l'alevin reste placé immédiatement. Le
   ressenti reste à confirmer en jeu.
5. **Glissement horizontal : ajouter un indice naturel.**
   - Tant que le refuge est hors champ : une légère lueur au bord droit et quelques particules de
     Sève.
   - À la première découverte du refuge : un léger mouvement de caméra vers lui.
   - L'indice disparaît après la première visite volontaire.
   - Aucun bouton ni flèche permanente.

## Les ajustements réalisés — 16 décembre 2026

La planche est régénérée sur `main` après fusion des quatre lots. On peut la comparer à la version
précédente dans l'historique git. Elle a maintenant un rang 6, consacré à l'indice.

| Point | PR | Réalisé |
|---|---|---|
| 1. Arche affaissée | #210 | Un pied de voûte reste debout. On voit une cassure franche avec des échardes, une racine pendante et des débris au fond. L'éboulis ne comble plus que la moitié de la bouche. |
| 2. Égarés | #209 | Ils sont environ 17 % plus grands (le Lobé passe de 18×9 à 21×11) et leurs contours sont éclaircis. Une fois le refuge restauré, une série de sprites un peu colorée prend le relais : vert d'eau pour le Lobé, or Sève pour la Feuille, terre cuite pour le Bossu. Leurs mouvements y sont aussi plus lents et plus amples. |
| 3. Arche tenue | #210 | Racines tressées avec des nœuds, trois pousses, quatre reflets de Sève d'un pixel, lumière intérieure en dégradé tramé. Tout est statique. |
| 4. Éclosion | #208 | Le trajet dure 2,5 s à la première éclosion au refuge, puis 1,5 s. La première éclosion est déduite de l'état : elle a lieu à la renaissance qui suit l'aménagement. En mouvement réduit, l'alevin est placé immédiatement. |
| 5. Indice | #211 | Tant que l'arche est hors champ, une lueur dorée tramée et des grains de Sève apparaissent au bord droit. À la découverte, la caméra fait un aller-retour doux vers l'arche, une seule fois. L'indice disparaît à la première visite volontaire, consignée dans `ScenesJouees`, donc sans nouveau champ de sauvegarde. En mouvement réduit : pas de mouvement de caméra, et une lueur fixe. |

Les suites complètes passent sur `main` (`55e24fc`) : EditMode, 1204 réussis et 0 échec ; PlayMode,
118 réussis et 0 échec.

### Points à regarder

- ~~Le Bossu agrandi chevauchait le haut de l'arche tenue.~~ Corrigé : il est abaissé de 3 px et
  décalé de 9 px vers l'intérieur de la voûte.
- **La lumière intérieure de l'arche tenue est très discrète** à l'échelle du téléphone. On peut
  l'accentuer si tu veux qu'elle se voie au premier regard.
- **L'arche affaissée reste sombre**, parce que la racine et la terre ont des teintes proches. La
  structure se lit de près, moins bien à l'échelle réelle. Pour la renforcer, il faudrait des clairs
  plus marqués.
- **L'indice ne dépend pas du réglage « Indications »** : il reste toujours visible tant que la
  visite n'a pas eu lieu.

### Retouches du 16 décembre (soir)

- **L'indice ressemblait à un repère d'interface** : c'était une colonne de tirets réguliers. La
  lueur est maintenant faite de 26 pixels fixes, semés de façon irrégulière mais toujours aux mêmes
  places, sur 14 px de large. Ils sont denses contre le bord et s'effilochent vers l'intérieur
  (vue 6-2).
- **Le Bossu** ne chevauche plus la voûte ni le pilier droit (vues 2-3 et 3-3).
