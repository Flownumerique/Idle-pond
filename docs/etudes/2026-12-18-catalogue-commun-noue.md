# Catalogue commun — pilote Noue #114

18 décembre 2026 · **schéma documentaire proposé**, pas de deuxième registre exécuté.
Base : [inventaire 4a](2026-12-16-monde-continu-4a-inventaire.md),
[fiches 4c](2026-12-16-monde-continu-4c-fiches-noue.md), [note 4d](2026-12-18-monde-continu-4d-arbitrages.md).

## Des fiches communes, des responsabilités distinctes

Chaque fiche porte : identifiant stable existant (ou mention « non attribué »), nature,
territoire/ancrage, preuve de découverte, conditions de construction **actuelles**, prix et
monnaie, effet exact, commande de paiement, projection dans la scène, sauvegarde, reset,
exception de conservation et dépendances. Indiquer séparément **décidé**, **codé**, **recetté**.
Un nom de travail n'est pas un identifiant à écrire dans une sauvegarde.

| Fiche | Nature et source d'autorité | Achat / effet | Sauvegarde et reset | État |
|---|---|---|---|---|
| N-1 | passage vertical, `Reducteur.Creuser`, prix de descente | commande Creuser ; prochain creux, Gour après la Noue | `Cycle.PaliersOuverts`, reset selon refuge existant | existant, recette J1 |
| N-2 | développement, quatre bonus existants de la Noue | Mare › Améliorations ; production additive et image du bras | `Cycle.Bonus`, reset des rangs | codé, lignes 63–64 |
| N-3 | refuge, registre des aménagements existant | commande actuelle du refuge ; tient la Noue à la renaissance | acquis permanents du refuge et point de réveil | codé, recette J3 ; transfert vers Aménagements à confirmer Q6 |
| N-4 | cavité, `noue-passage-des-loches` dans `RegistreDesCavites` | Explorer › Ouvrir ; poche nageable, aucun rendement provisoire | `Cycle.CavitesOuvertes`, ouverture remise à zéro ; découverte relue | canon retenu Q2 ; prix/effet Q3/Q4 encore provisoires |
| Branches Vairons | projets, noms dans le catalogue des 63 branches ; **IDs non attribués** | Jardins flottants, Nurserie des racines, Relais des roseaux ; ouvrent chacune leur branche | aucune sauvegarde nouvelle définie | conception, J2 puis J4 |
| Branches Loches | idem, **IDs non attribués** | Cercle des pierres, Galeries de vase, Sanctuaire englouti | idem | conception, J2 puis J4 |

Ces fiches ne doivent pas devenir six entrées supplémentaires dans `RegistreDesCavites` :
N-1, N-2 et N-3 ont déjà leurs moteurs. Un index de consultation peut les réunir ; il doit
rediriger chaque achat vers son réducteur d'origine. Le décor et les cartes restent informatifs.

## Contrat proposé pour les dépendances

- Séparer la mémoire d'une découverte, son support accessible, sa disponibilité et son paiement.
- Chaque condition nomme un acquis existant ou une fiche. Une condition non définie reste
  « à concevoir », jamais `true` par défaut.
- Aucune flèche vers le stade qu'une construction ouvre ; les premières constructions #100
  sont accessibles avant III. Le stade IV n'exige pas les trois spécialisations.
- Aucun passage de progression obligatoire ne dépend de N-4 ou d'une branche facultative.
- Aucune première ouverture automatique ; un rachat reste limité aux acquisitions autorisées
  dans le moteur existant. Pause générale des automatismes conservée.
- Avant une exception de conservation : vérifier le chemin d'accès après reset, le support,
  la présence du peuple, les bonus actifs et la représentation. Une trace n'est pas un bâtiment.

## Tranche suivante, après décision et J3

1. Faire retenir Q3 à Q6 et le contrat de #100 ; mesurer les coûts de branches après J2.
2. Maintenir les quatre fiches N-1 à N-4 sans doublon de mécanique. Réutiliser les disponibilités
   communes pour prix/conditions ; revalider au clic dans les réducteurs.
3. Avant d'étendre hors Noue : recette d'une partie neuve, d'une ancienne save et d'une renaissance,
   ordres d'achat alternatifs, absence de cycle, retour d'une fiche vers son bon territoire.

Aucune définition du Gour, de prix de spécialisation ou de conservation Sel n'est inventée ici.
Le catalogue des 63 associations reste la source documentaire des noms ; son déploiement est gelé
jusqu'aux jalons prévus. #114 reste à concevoir tant que ces contrats ne sont pas retenus.
