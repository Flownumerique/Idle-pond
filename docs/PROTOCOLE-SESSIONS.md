# Mesurer la qualité des sessions sur de vraies parties (#110)

Complète la recette technique ([RECETTE-WEBGL](RECETTE-WEBGL.md), #53) et le rythme des lieux
(#104). Aucune nouvelle télémétrie : le relevé existant (`journal.jsonl`, Réglages ▸ Jeu ▸
« Envoyer le relevé ») suffit, lu par `outils/lire_releve.py`. Il reste **volontaire** et ne
contient ni identité, ni position des touchers, ni contenu regardé.

**Règle** : une mesure manquante s'écrit « non mesuré ». On distingue toujours
**observé** (une vraie partie), **simulé** (`Simulateur`) et **extrapolé**. Aucune constante ni
partie de référence ne bouge avant une décision consignée.

## 1. Ce que le relevé donne (depuis le 2026-12-11)

Par partie : sessions, absences et part perdue au plafond, touchers par minute, progression
(lieux, renaissances), achats par genre, achats des techniques, mare pleine.
**Par vie** (`lire_releve.py`, section « Vies ») : durée de jeu, achats du joueur et des
techniques, touchers, **navigations** (tiroirs ouverts, et les trois plus ouverts), temps avant
le premier achat, nombre de succès et écart médian entre deux succès.

Pas dans le relevé, à noter à la main : l'appareil s'il n'est pas reconnu, le profil du
joueur, les gestes jugés répétitifs, les incompréhensions, le ressenti.

## 2. Les profils et les scénarios

| Profil | Ce qu'il fait | Sessions à jouer |
|---|---|---|
| **Actif** | touche, achète, navigue souvent | 5 min, 20 min, 1 h |
| **Mixte / occasionnel** | quelques sessions par jour, courtes | 30 s, 5 min, plusieurs fois par jour |
| **Passif** | revient après de longues absences | 30 s après 3 h, 8 h, 24 h |

Les durées sont des **scénarios de recette**, pas des promesses de progression. Chaque scénario
se joue sur une partie **neuve** et sur une partie **avancée** (au moins une renaissance, si
possible le refuge réalisé), sur téléphone et sur PC.

## 3. Ce qu'on vérifie

- **Session courte (30 s)** : en 5 s, le joueur lit son solde, son revenu et l'action utile ;
  il fait une action utile si elle existe. Le bilan d'absence se ferme et rend la mare.
- **Session longue (20 min, 1 h)** : il reste des décisions intéressantes ; noter les moments
  où l'on attend sans rien à décider, et les gestes répétés sans décision.
- **Interruption volontaire** (cinquième passe) : quitter juste après un accomplissement
  (achat, départ en expédition, percée, renaissance, aménagement) ; à la reprise, le contexte
  revient (#124) et les signaux ne s'empilent pas.
- **Jamais** : punir l'absence, inventer un événement à heure fixe.

## 4. Le relevé d'une session de test

```
Session de test — <date>
Commit : <SHA> (version.json)   Appareil / navigateur : <...>   Profil : <actif / mixte / passif>
État initial : <neuf / avancé : renaissances, lieu, refuge>   Scénario : <30 s / 5 min / 20 min / 1 h / retour après N h>

Relevé (lire_releve.py, section Vies) : durée, achats (techniques), touchers, navigations,
premier achat, succès et écart médian — collés tels quels.

Observé à la main :
- temps avant : première rencontre <…>, premier lieu <…>, renaissance <…> (ou « non atteint »)
- gestes répétitifs : <lesquels, combien de fois>
- moments sans décision : <quand, combien de temps>
- incompréhensions : <…>
Fatigue (1 à 5) et cause principale : <…>
Recommandation (sans toucher aux constantes) : <…>
```

## 5. Ce qu'on livre

Un tableau des sessions (une ligne par scénario et profil), le classement des causes de
fatigue, les frictions supprimables et les décisions à préserver, la comparaison avant / après
les techniques de retour rapide et le refuge (#73, #99). Les recommandations économiques
attendent une décision distincte.
