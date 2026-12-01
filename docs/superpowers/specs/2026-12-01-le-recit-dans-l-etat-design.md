# Le récit dans l'état — design

Écrit le 2026-12-01. Décidé en conversation le même jour.

## Ce que l'auteur a tranché

| Question | Réponse |
|---|---|
| Le chantier | **Le récit en jeu** (BACKEND lot 3), avec des textes provisoires tirés du Codex |
| D4 : quand tombe un chapitre ? | **Sur des moments de jeu**, découplé des renaissances : le registre porte le déclencheur |

## Le modèle

- **`Chapitre(Id, Acte, Declencheur)`** (`Noyau/Types.cs`) : un acte de l'arc (Codex §4) et un
  seuil, lu par le même lecteur que les succès (`RegleDesSucces.EstAtteint`). Jamais d'effet.
- **Le registre** (`Noyau/Donnees/Chapitres.cs`) : neuf chapitres, actes I à III. Identifiants
  figés, nouvelles entrées en queue. Seuls des déclencheurs qui ne redescendent pas sont permis
  (renaissances, profondeur maximale, tribus ralliées dans la vie, crans cumulés dans la vie) :
  relu en fin de pas, un chapitre ne dépend pas de la taille du pas.
- **`Recit.Verifier`**, appelé en dernier dans la fin de pas du réducteur (`Reducteur.Verifier`) :
  ouvre ce qui vient d'être atteint, dans l'ordre du registre, avec la vie et la voix du moment
  (`EntreeDeSucces`, figée, §14.5). Rend le même état si rien ne s'ouvre.
- **L'état** : `EtatPermanent.Chapitres`. Sauvegardé sous `permanent.chapitres` ; absent d'une
  save d'avant, la table est vide et les chapitres déjà mérités s'ouvrent au premier pas.
- **La parité** ne bouge pas : l'instantané de parité ne lit pas la table, et le récit ne change
  rien d'autre qu'elle (`RecitTests`).

## L'écran

- **L'annonce** : « Un chapitre s'écrit : {titre}. » (`Partie.ANNONCE_DE_CHAPITRE`), au présent
  comme au retour d'une absence.
- **Le journal qui raconte** (`JournalDuRecit`) ouvre le tiroir de la Bibliothèque, au-dessus de
  ce qu'elle inventorie : « Ce qui s'est passé », le chapitre le plus récent d'abord, chacun sous
  « Acte I · La dette ». Rien ne se dévoile d'un chapitre fermé.

## Les chapitres (PROVISOIRES)

| Acte | Chapitre | Quand |
|---|---|---|
| I · La dette | La première heure | au premier pas |
| | Ceux qu'on chasse | la première tribu ralliée |
| | La pente | trois creux de profondeur |
| II · Creuser | Élargir | cinq creux |
| | L'eau s'alourdit | 70 crans cumulés dans une vie |
| | Une intention | dix creux (le milieu du Gour) |
| III · La renaissance | Rentrer | la première renaissance |
| | La roche oublie | la deuxième |
| | Des signes | la troisième |

Les textes sont dans `Textes.TEXTES_DES_CHAPITRES`. Ils évitent ce que le lexique interdit
(« ponte », « couche ») et ce que l'arc garde secret.

## Reste

Les actes IV à IX ; les événements qui ne se déduisent pas (le relais qui ouvre `Dialogue`, la
pierre trouvée, l'esprit venu) ; le jugement des seuils en vraie partie.
