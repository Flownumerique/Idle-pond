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
