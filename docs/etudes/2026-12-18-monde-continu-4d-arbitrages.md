# Monde continu — dossier 4d pour la Noue

18 décembre 2026 · #190, #55, #114, #165 · base `main` : `9f6457b`.
**Note prête pour arbitrage ; aucune nouvelle règle appliquée.** Lire la
[roadmap](../ROADMAP.md), les [fiches 4c](2026-12-16-monde-continu-4c-fiches-noue.md)
et la [préséance](../PRESEANCE.md). Le pilote N-4 existe déjà ; 4f reste conditionné à J3.

## Prix et ouverture de N-4

La mesure existante a été **réexécutée** le 18 décembre, sans changer l'outil, le registre,
les constantes ni les parties de référence. [Sortie complète](mesures/2026-12-18-passage-des-loches.md).
Commande : `dotnet test outils/dotnet/IdlePond.Pur.csproj --filter FullyQualifiedName~MesureDuPassageDesLochesTests`.

Protocole : graine 7, trois vies, pas d'une minute, politique du simulateur de référence,
refuge aménagé dès sa proposition. Un achat est **émulé** par un retrait de mana par vie,
sans effet ; ce relevé ne teste ni l'interface ni la transition réelle de la cavité.
L'épargne est une réserve expérimentale bornée à la contenance. Aucun relevé de vraie partie J2
n'est fourni : ces résultats sont **simulés**, pas observés.

| Prix de N-4 | Achat vie 1 avec épargne | Gour vie 1 | Retard au Gour | Vie 1 |
|---|---:|---:|---:|---:|
| Sans achat | — | 27 min | — | 188 min |
| ×0,5 = 995 mana | 24 min | 28 min | 1 min | 188 min |
| ×1 = 1 991 mana | 25 min | 31 min | 4 min | 188 min |
| ×2 = 3 981 mana | 29 min | 34 min | 7 min | 188 min |

Découverte à 22 min dans les quatre cas. Vies 2 et 3 : découverte, achat et Gour à la
première minute ; durées 209 et 227 min, identiques au témoin. La résolution d'une minute
ne permet pas de conclure à un coût nul à l'intérieur de cette minute.

**Sensibilité à la stratégie.** À ×1, « dès que payable » ne retarde le Gour que d'une minute
(achat à 25 min, Gour à 28 min). « Opportuniste ≤10 % du mana » achète à 28 min et ne le retarde
pas. L'effet de 4 min appartient donc à la politique d'épargne, pas à tout joueur.
À ×2, « dès que payable » atteint même le Gour sans retard ; le calendrier des achats peut
compenser une dépense. Trois prix et une graine ne démontrent aucun optimum universel.

**Recommandation Q3/Q4 :** conserver pour le pilote le prix actuel ×1, un seul achat,
**aucun effet de production**. C'est une ouverture nageable et contemplative ; un effet économique
ajouterait un cinquième achat de production à la Noue alors que C8 attend J2.
Le prix représente 2,4 fois la base du creux d'index 4 (829,44), et 41,67 % de la percée
vers le Gour (4 777,5744), avant les remises qui s'appliquent au creusement seulement.
Ces rapports de prix ne sont pas des temps d'attente.

| Question | Option recommandée | Alternative et conséquence |
|---|---|---|
| Q3, effet | aucun rendement, aucune remise, aucune récompense | effet de production : C8/J2, note distincte nécessaire |
| Q4, prix | ×1, soit 1 990,656 mana non arrondis dans le noyau | ×0,5 : choix plus léger ; ×2 : report fréquent après le Gour |
| Type d'ouverture | achat unique de N-4 | étapes : aucune utilité démontrée pour cette petite poche, à réserver à une autre fiche validée |
| Reliques | aucune requise, aucune consommée dans la Noue pilote | une relique nécessaire peut dépendre d'une expédition tardive et empêcher le pilote précoce |

Le registre actuel ne permet qu'un prix en mana. Pour une future cavité, recommander une
relique **possédée comme prérequis**, sans consommation, tant qu'aucune fiche ne prouve l'utilité
d'une consommation. Aucun choix n'est appliqué aux autres territoires. Si consommation retenue :
quantité, choix explicite, effet sur bonus/collection, annulation et ordre de débit devront être
spécifiés avant code ; une relique découverte dans le Carnet ne vaut pas possession.

## Explorer : arbitrage 4 déjà rendu

Q1 et Q2 ont été décidées le 16 décembre. Ne pas redemander leur validation.
`Cavites.ExplorerEstRevele` utilise :

```
ProfondeurMaxAtteinte >= 6
OU (loche accueillie au moins une fois ET ProfondeurMaxAtteinte > 3)
```

Les profondeurs sont des **comptes de creux ouverts**, les ancrages des index à partir de zéro.
6 signifie toute la Noue, 7 son premier creux du Gour. L'ancien secours à 6 est conservé.
Explorer peut être visible alors que N-4 n'est plus accessible dans cette vie ; sa fiche ne
révèle pas une cavité dans un creux refermé. L'accessibilité actuelle demande `PaliersOuverts > 3`.
Ni mana disponible ni achat de N-4 ne conditionne l'apparition de l'onglet.

| État | Explorer | N-4 dans la vie |
|---|---|---|
| Partie neuve, maximum <4 | masqué | inconnue |
| Creux 3 atteint, loche jamais accueillie, maximum <6 | masqué | inconnue |
| Loche connue et maximum ≥4, creux 3 ouvert | visible | découverte ou ouverte si payée |
| Même acquis, renaissance sans refuge, creux 3 refermé | visible | inaccessible jusqu'au retour au creux 3 |
| Ancienne partie passée par le Gour (maximum ≥7) | visible | selon acquis et accès actuels |
| Maximum =6, sans loche connue | visible par secours existant | inconnue |

Aucun champ de révélation ni migration nouveau nécessaire pour ce périmètre. Une ancienne save
incohérente ne doit pas recevoir artificiellement une loche ou un passage ouvert.

## Matrice de conservation et rôle du Sel

La [matrice 4c §5](2026-12-16-monde-continu-4c-fiches-noue.md#5-matrice-de-conservation-de-la-tranche-pour-larbitrage-6)
décrit déjà les règles du pilote. Le tableau suivant explicite les dépendances ; il ne crée pas
d'exception permanente.

| Élément | Souvenir permanent | État actif après renaissance | Dépendance à revalider |
|---|---|---|---|
| N-1, percée vers le Gour | profondeur maximale | refermée, sauf creux tenus par une exception existante applicable | fond réel et tribus exigées pour la prochaine percée |
| N-2, bras et quatre achats | aucun rang conservé | rangs remis à zéro ; bras naturel | maîtrises et conditions d'achat réelles |
| N-3, refuge | découverte et réalisation conservées | creux tenus selon `Refuges.PointDeReveil` | ne pas retirer les règles du refuge existant |
| N-4, découverte | relue sur tribu connue et maximum | visible seulement quand creux 3 rouvert | ne pas dessiner la poche dans la roche inaccessible |
| N-4, ouverture | aucun droit d'ouverture conservé | refermée, coût à repayer | découverte dans la vie, mana, ouverture unique |
| Reliques | découvertes du Carnet conservées | seules les reliques tenues et sélectionnées dans la limite acquise passent | `Renaissance.ReliquesGardables` ; pas de copie depuis le Carnet |
| Connaissances et acquis permanents existants | conservés selon noyau | ne paient ni ne rouvrent une cavité | une capacité donne l'éligibilité, pas l'ouverture |
| Futurs aménagements et spécialisations | à arbitrer par fiche après J2 | aucune conservation nouvelle décidée ici | construction, accès, support, effet et rang doivent être distingués |

**Sel :** aucune monnaie ni conservation gratuite à la découverte. Pour le pilote, zéro nouvelle
amélioration de conservation. Plus tard, une exception acquise au Souffle devra nommer exactement
ce qu'elle garde : mémoire, passage, construction ou rang. Un souvenir n'active pas un bâtiment.
Une ouverture conservée inaccessible après le reset est une impasse de conception : conserver
explicitement le chemin indispensable, ou différer sa réactivation jusqu'au retour autorisé.
Ne pas attribuer aujourd'hui un prix, un rang ou une portée à ces exceptions.

## Conditions avant 4f

- Q3/Q4 rendues ; Q5/Q6 confirmées dans la séance groupée ; J3 passé selon la roadmap.
- Compilation Unity, EditMode et PlayMode du commit candidat ; recette des gestes et des cadrages.
- Saves isolées : neuf, loche connue sans accès courant, N-4 fermée/ouverte, mana insuffisant,
  double achat, import ancien, renaissance sans/avec refuge, aller-retour Explorer.
- Contrôler qu'un reset ferme N-4, garde la mémoire d'Explorer, ne retire pas le refuge et ne donne
  aucun bonus de relique perdue. Pas de passage par étapes prétendument testé : N-4 est unique.

Les scénarios de conservation par Sel et d'ouverture par étapes restent non exécutables dans
cette tranche. Aucun ticket de recette ne se ferme à partir de cette note.
