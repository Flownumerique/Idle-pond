# La fin : la pierre, les actes IV à IX, le générique

Date : 2026-12-02. Statut : décidé en conversation. L'auteur a choisi « générique, puis la partie
continue », puis « vas-y » : le reste est le choix du rédacteur, marqué comme tel.

## Intention

Rendre la partie **finissable**. BACKEND lot 5 (décisions D3 et D6) : au fond de tout, la pierre ;
le mana s'y **dédie**, sans rien rendre en production ; les offrandes font avancer les actes VII à
IX ; l'acte IX montre un générique, puis la mare continue. Les actes IV à VI, que les lieux
profonds attendaient, s'écrivent en même temps. Codex §4 fait foi pour le récit.

## Décisions

- **Après l'acte IX** (auteur) : un générique plein écran, puis la partie continue, intacte. La
  pierre reste là ; on peut continuer à dédier.
- **La pierre** (rédacteur, d'après D6) : on l'atteint quand **tout est creusé dans cette vie**
  (`PaliersOuverts` = 62). Une offrande demande **la mare pleine** (mana = contenance) et la vide
  entière : c'est « jusqu'à la contenance du moment ». Le compte d'offrandes est **permanent**
  (`EtatPermanent.Offrandes`), il survit à la renaissance. Aucun effet sur la production, ni sur
  le Souffle : la parité ne bouge pas.
- **Le relais** : la voix passe au palier `Dialogue` à `[P] 5` offrandes (`Constantes`).
- **Les chapitres**, seuils `[P]` à revoir avec une vraie partie :

| Acte | Chapitre | Déclencheur |
|---|---|---|
| IV · Le refuge | la fissure ; un endroit | profondeur 31 (la Fosse), 37 |
| V · La voix | des mots ; quelqu'un | profondeur 43 (la Faille), 49 |
| VI · La mer | la frontière ; une mer scellée | profondeur 55 (la Saumure), 59 |
| VII · La pierre | la source ; donner ; quelque chose répond | profondeur 62, 1 offrande, 3 |
| VIII · L'esprit | l'esprit vient ; le relais ; plus petit | 4, 5, 6 offrandes |
| IX · Franchir | franchir | 8 offrandes → le générique |

- **Ce que le jeu ne dit jamais** (Codex §4) est tenu : avant l'acte VII, aucun texte ne nomme la
  pierre ; avant l'acte VIII, rien sur la marraine ni l'extérieur. « Bénédiction » n'apparaît
  qu'une fois, dans « la bénédiction de l’esprit ».

## Ce qui change

- **Noyau** : `EtatPermanent.Offrandes` (dernier champ), `QuoiDeclencheur.Offrandes` (en queue),
  `Pierre` (`Atteinte`, `PeutDedier`), `Reducteur.Dedier`, `Voix` qui atteint `Dialogue`,
  douze chapitres de plus, les titres des actes IV à IX, les textes.
- **Jeu** : la save lit et écrit `offrandes` (absent → 0 : les saves d'avant se lisent),
  `Partie.Dedier`, un événement `OffrandeFaite` (journal, son, habillage).
- **Écran** : sur la mare, à la place de « Creuser plus bas » quand tout est creusé, le bouton
  **« Dédier à la pierre »** (sa jauge se remplit avec la mare) et le compte des offrandes. À
  l'ouverture du chapitre « Franchir », le **générique** passe devant tout : le texte de la fin,
  « Merci d'avoir joué », et « La mare continue » pour revenir.
- Textes, seuils et générique : **PROVISOIRES**, à valider par l'auteur.

## Hors de ce lot

Les égarés (lot 4, le prochain), le dessin de la pierre dans la scène, un son propre à
l'offrande, l'événement « l'esprit venu » joué à l'écran au-delà de son chapitre.
