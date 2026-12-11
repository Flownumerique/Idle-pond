# Rendre visibles les automatismes déjà acquis (#99) — inventaire et proposition

> **Validé par l'auteur le 2026-12-11** : l'écho (main sûre, « Tout le monde suit »), la
> poussière douce (Galeries connues) et la ligne du chemin connu. **Implémentés** :
> `GenreDeGerbe.Echo` / `EchoFixe` / `Poussiere`, `Gerbes.EchoDeTrop`, `Partie.ANNONCE_DU_CHEMIN`.
> L'entrée sans éclair des « habitudes tiennent » n'a pas été demandée : inchangée.
>
> **Statut d'origine : étude.** Aucune règle nouvelle, aucune décision prise par les peuples, aucune
> persistance. Ce qui est proposé ne fait que **montrer** ce que le noyau fait déjà.

## 1. Les automatismes réellement implémentés (relevé du code, 2026-12-11)

Les événements de jeu portent un drapeau `Automatique` (`EvenementDeJeu`) : le journal les compte
déjà à part (« achats des techniques »), les sons d'interface les taisent (#136).

| Technique (arbre) | Ce qu'elle fait seule | Quand | Ce qu'on en voit aujourd'hui |
|---|---|---|---|
| **Galeries connues** | rouvre la roche déjà ouverte dans une autre vie | en jouant | la roche qui cède, comme un creux payé |
| **La main sûre** | fait l'amélioration la moins chère, sans vider la réserve | en jouant | le banc grossit ; rien ne dit que ce n'est pas le joueur |
| **Tout le monde suit** | monte les niveaux jusqu'au prochain bonus de production | en jouant | le seuil franchi sonne et brille, comme un achat du joueur |
| **Les habitudes tiennent** | réaccueille ceux déjà accueillis, dès qu'on peut payer | en jouant | l'entrée du représentant, comme un ralliement |
| **Le peuple continue** | ce qui se fait seul se fait aussi hors ligne | absence | le bilan d'absence (avec « Ce qui s'est passé pendant ») |
| **Le chemin connu** | tout ce qu'on avait refait se refait seul après la renaissance | début de vie | la mare se repeuple vite, sans explication |

Constat : **les automatismes produisent les mêmes signes que les gestes du joueur**. Le joueur
ne sent pas la diminution des tâches : il voit des choses arriver, sans savoir que c'est le
fruit de ce qu'il a appris.

## 2. Principe

Un signe **distinct et plus discret** pour ce qui se fait seul, posé là où ça se fait, et jamais
pour une action qui n'a pas eu lieu. Pas d'étiquette, pas de chiffre de plus, pas de son (#136
les tait déjà). Les peuples ne décident rien : le signe dit « ce que tu as appris travaille ».

## 3. Proposition (une par automatisme, à valider)

| Automatisme | Signe proposé | Où |
|---|---|---|
| La main sûre, Tout le monde suit | un **écho** : un anneau de points pâles, plus petit et plus bref que le « regard » (#31), sans or | sur le banc amélioré |
| Les habitudes tiennent | l'entrée du représentant (existante), **sans** l'éclair de ralliement | sur la bande de la tribu |
| Galeries connues | la roche cède **en poussière douce** (moins d'éclats, couleur de roche seulement) au lieu de la gerbe pleine | sur le creux rouvert |
| Le chemin connu | une **ligne du bilan** au réveil : « Ton chemin se refait seul : N creux, N tribus » | bilan, une fois par vie |
| Le peuple continue | inchangé (le bilan d'absence le dit déjà) | — |

Mouvement réduit : les échos deviennent un seul point fixe, une demi-seconde.
Plafond : au plus un écho par banc et par seconde (une rafale d'achats automatiques ne fait pas
scintiller la mare).

## 4. Prototype proposé d'abord

**L'écho de la main sûre et de « Tout le monde suit »** : c'est le plus fréquent et le plus
confondu avec un geste du joueur. Il réutilise les gerbes (`Gerbes`, pures et testées) avec un
nouveau genre, ne touche ni au noyau, ni à la sauvegarde, ni aux références. Critères : présent
seulement pour un événement `Automatique` réel, absent pour un achat du joueur, plafonné,
mouvement réduit respecté.

## 5. Questions pour l'auteur

1. Le principe (un signe distinct, plus discret, pour ce qui se fait seul) convient-il ?
2. Les signes du §3, ou d'autres ? En particulier : la roche « en poussière douce » pour les
   Galeries connues.
3. La ligne de bilan du Chemin connu : oui, non, ou dans le Carnet plutôt ?
