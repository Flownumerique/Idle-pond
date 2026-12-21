# Stades et aménagements — proposition de dépendances #100

18 décembre 2026 · **document à valider**, aucun branchement des stades dans le jeu.
Sources : [règles retenues](../da/travail/2026-12-16-tribus/LISEZMOI.md#règles-communes),
[catalogue des branches](../da/travail/2026-12-16-tribus/SPECIALISATIONS.md),
[roadmap J4](../ROADMAP.md). Les niveaux seuls restent le comportement provisoire livré.
Les coûts, seuils et effets des spécialisations attendent les relevés J2.

## Proposition sans cycle

Aujourd'hui `StadesDesTribus` utilise 10 /25 /50 pour les stades II /III /IV des tribus
ayant leurs dessins. Ces seuils ne changent pas ici et ne valent pas arbitrage économique
pour les branches. Proposer le chemin suivant pour le pilote futur :

```
tribu accueillie → progression individuelle → stade II
    → premier aménagement associé constructible → branche correspondante ouverte
        + niveau requis du peuple → stade III
            + développement local + niveau avancé du peuple → stade IV
```

La construction initiale **ne demande pas le stade III**, même si la branche est décrite dans
la présentation du III. L'éveil révèle sa proposition, la construction ouvre cette branche,
et le III demeure une lecture du peuple. Aucun effet ne s'applique deux fois au franchissement
d'un stade. Aucun autre aménagement de cette même tribu n'est requis pour construire le premier.

**Premier** signifie n'importe lequel des trois aménagements associés dont les prérequis réels
sont remplis ; aucun choix exclusif. Construire le deuxième ou le troisième garde les branches
existantes. Un niveau de branche ne vaut ni niveau du peuple ni degré d'harmonie.

## Pilote Noue : conditions proposées, précisément séparées

| Peuple | Construction accessible avant III | Construction dépendante d'un système tardif | Développement proposé pour IV |
|---|---|---|---|
| Chœur des vairons | Jardins flottants **ou** Nurserie des racines, dès II et conditions locales remplies | Relais des roseaux après accès aux expéditions ; il n'est pas exigé pour III ou IV | un aménagement associé actif + troisième élargissement existant de la Noue (somme des quatre rangs ≥13) + niveau avancé du peuple |
| Loches devineresses | Cercle des pierres **ou** Galeries de vase, dès II et conditions locales remplies | Sanctuaire englouti seulement quand ses prérequis d'expédition/reliques auront été définis ; pas exigé pour III ou IV | un aménagement associé actif + même développement territorial existant + niveau avancé du peuple |

Le seuil de 13 est **déjà** celui de l'image du bras entièrement élargi ; son utilisation pour
le IV est une **proposition**, à confronter à J2, pas un nouveau seuil adopté. Il n'y a pas de
cinquième achat de production, de rang de branche imposé ou d'harmonie requise.
Un peuple peut être Civilisé sans ses trois branches ; c'est précisément ce qui le distingue de
l'harmonie. Aucune branche non construite n'est accordée gratuitement au IV.

Les six noms ci-dessus sont ceux du catalogue retenu. Les droits de construction, coûts,
conditions exactes des maîtrises locales et sauvegardes **ne sont pas encore codés**.
Pour les 19 autres peuples, reprendre leurs trois associations dans le catalogue commun ;
le critère de développement local reste à définir à partir de leur tranche territoriale.
Ne pas copier « rangs ≥13 » au Gour, à la Fosse ou à la Saumure.

## Reset, acquis et anciennes parties

Proposition par défaut : le stade actif se recalcule sur les niveaux, accès et constructions
**de la vie actuelle**. Une illustration autrefois observée peut rester consultable au Carnet,
si cette mémoire est explicitement décidée ; elle ne restaure aucune construction active.
Un aménagement conservé par une règle acquise doit avoir un support accessible et une tribu
présente avant de compter. La [matrice 4d](2026-12-18-monde-continu-4d-arbitrages.md) fait foi
sur le périmètre actuel ; cette proposition n'ajoute pas de persistance.

À l'intégration, décider le traitement des anciennes parties déjà dessinées au III/IV par
le niveau seul : **ne pas dégrader silencieusement leur apparence** à l'import. Recommander
une compatibilité explicite et documentée avant de remplacer la règle provisoire.
Ce point interdit un simple changement isolé de `StadesDesTribus`.

## Critères à tester au futur branchement

1. Vairons au II, aucun aménagement : Jardins/Nurserie constructibles, Relais indisponible avant
   expéditions ; aucune condition « être III » sur les deux premières fiches.
2. Premier achat au niveau inférieur au seuil III : seule la branche s'ouvre ; quand le niveau
   atteint le seuil, III devient visible sans deuxième débit.
3. Premier achat à un niveau déjà suffisant : III dans la même transition ; import/rechargement
   ne débite rien et ne rejoue aucune mue.
4. Ordres Jardins→Nurserie et Nurserie→Jardins, puis Relais : les branches restent indépendantes.
5. IV avec une seule branche, développement du bras complet et niveau avancé ; les deux autres
   branches restent à construire. Les trois branches seules ne compensent pas le niveau manquant.
6. Renaissance avec/sans refuge, construction conservée sans tribu présente, ancienne sauvegarde,
   achat groupé franchissant plusieurs seuils, mouvement réduit, lecture III/IV sans spoiler.

Les six scénarios sont **à exécuter après validation et développement**. Ils ne sont pas des
résultats de recette de ce lot. Pas de modification des stades, de prix ou de partie de référence.
