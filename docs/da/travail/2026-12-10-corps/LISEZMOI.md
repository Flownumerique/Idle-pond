# Le corps de l'alevin, phase A — prototypes (#63) — 2026-12-10

> **Réponses de l'auteur (2026-12-10)** : teinte du ventre au rang 10 **discrète, validée** ;
> pendeloques **lisibles, validées** ; paliers de croissance 48 / 96 / 160 / 220 **validés pour le
> moment** (ajustables après la vraie partie). L'onde du toucher n'a pas fait l'objet d'une remarque.
>
> **Statut d'origine : PROTOTYPES À VALIDER À L'ŒIL** (décision Q12 : les quatre associations sont la base
> de travail). Rien n'est écrit dans `Assets` ; aucune règle, aucun seuil économique, aucune
> donnée de sauvegarde. Les seuils de la planche servent au dessin seulement.
> Régénérer : `python3 -I outils/da/planche_corps.py`.

`planche-phase-a.png` (×4, sur l'eau de la Noue), à partir des sprites réels du héros :

| Ligne | Association | Ce que montre le prototype |
|---|---|---|
| 1 | Prendre plus fort → l'interaction | l'onde du toucher s'élargit aux rangs 1, 4, 7, 10 ; un second cercle dès 4 ; l'éclat gagne deux étincelles par palier. Un retour au toucher, aucun calque permanent. |
| 2, 2b | Apprendre à porter → le ventre | le tiers bas du tronc se réchauffe (corail) aux rangs 4, 7, 10 ; la silhouette ne change pas, pour ne pas se confondre avec la croissance. Vu aux quatre tailles. |
| 3, 3b | Garde des reliques → les pendeloques | un fil par emplacement (rang), sous la gorge ; une perle à la couleur du lieu de la relique seulement si elle est **réellement tenue** ; 1 px aux petits stades, 2 × 2 aux grands. |
| 4 | Grandir → 16 à 255 | 48 : écailles sur l'avant ; 96 : sur tout le flanc ; 160 : une ligne d'or depuis la nuque ; 220 : la ligne jusqu'à la queue et un liseré clair aux nageoires. Mêmes gabarit et silhouette. |

Points à trancher à l'œil : la teinte du ventre (corail) est-elle assez discrète au rang 10 du
grand stade ? Les pendeloques se lisent-elles parmi les nageoires basses ? Les paliers de
croissance (48, 96, 160, 220) sont-ils assez espacés ? Rien n'est intégré au jeu avant validation.

## Intégration (2026-12-11)

Les trois calques validés sont dans le jeu : `outils/da/planche_corps.py --ecrire` écrit
`Art/Heros/ameliorations/` (ventre ×4 paliers ×4 stades, croissance ×4 au stade 2, un fil et une
breloque blanche par emplacement), ramenés à la palette du héros + `RegistreDArt.TONS_DU_VENTRE`.
`Scene/CorpsDeLAlevin` lit l'état (rang de séjour, rang des reliques, reliques tenues, niveau) ;
`HerosEnPixels` et `PortraitDuHeros` posent les mêmes calques, la breloque teintée de la couleur
du lieu de sa relique. Aucune donnée nouvelle, aucun seuil économique.

2026-12-14 : l'onde du toucher (association 1, base de travail Q12) est intégrée à celle de #59 :
`VueDuCorps.Force` (palier de Prendre plus fort, rangs 1, 4, 7, 10) élargit l'anneau de 3 px par
palier, ajoute un second cercle dès le deuxième et deux étincelles par palier (`Gerbes.cs`).

Vocabulaire : « perle » et « corail » sont des mots morts du Codex §5 — on dit **breloque** et
**tons chauds du ventre**.

