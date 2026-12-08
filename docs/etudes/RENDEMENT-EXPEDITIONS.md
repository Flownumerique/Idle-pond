# Étude — rendement variable des expéditions (95–125 %)

Revue [Expéditions](../UI-UX-V2-EXPEDITIONS.md) §3. **Étude seulement** : le noyau, ses constantes,
son PRNG et les parties de référence ne changent pas tant que l'auteur n'a pas arbitré le modèle.
Chiffres exacts produits par `python -I outils/etudes/rendement_expeditions.py` (fractions, aucun
tirage).

K est le facteur du retour brut : retour = B × K, où B = production de la tribu au départ × durée.
Aujourd'hui K vaut 1,20 pour toutes les expéditions.

| Modèle | Espérance de K | Écart au fixe 1,20 | P(K < 1) | Écart-type |
|---|---|---|---|---|
| fixe actuel | 1.2000 | +0.00 % | 0.00 % | 0.0000 |
| uniforme continu 0,95–1,25 | 1.1000 | -8.33 % | 16.67 % | 0.0866 |
| entier 95..125 %, équiprobable | 1.1000 | -8.33 % | 16.13 % | 0.0894 |
| triangulaire, pointe à 1,15 | 1.1167 | -6.94 % | 4.17 % | 0.0624 |
| triangulaire, pointe à 1,25 | 1.1500 | -4.17 % | 2.78 % | 0.0707 |

## Lecture

- Toute distribution dans 0,95–1,25 **baisse l'espérance** du retour par rapport au 1,20 actuel :
  de 8,3 % (uniforme) à 4,2 % (pondérée vers le haut). Garder l'espérance à 1,20 demanderait une
  pointe au-delà de la borne haute : impossible dans cette plage. Si l'intention est « plus de
  surprise, même valeur moyenne », la plage elle-même est à revoir (par exemple 1,05–1,35).
- Une expédition sur six rapporte moins que B avec l'uniforme ; une sur vingt-quatre avec la
  triangulaire pointée à 1,15. C'est le chiffre qui décide du ressenti « mauvaise expédition ».
- L'entier 95..125 % et le continu sont presque identiques ; l'entier se lit mieux à l'écran
  (« 114 % ») et s'arrondit sans ambiguïté.

## Ce que cette étude ne mesure pas

- L'effet sur le rythme de la partie (early/mid/late, renaissances, Souffle) : il faut faire tourner
  le simulateur (`Simulateur/Simulateur.cs`) dans Unity avec chaque modèle. Sa politique par défaut
  n'envoie pas d'expédition ; l'option `PartirEnExpedition` le fait et sert de banc d'essai. Les
  références tournent avec la politique par défaut : le changement de K ne les déplacerait pas,
  mais ne serait pas non plus mesuré par elles.
- La saturation : le retour est plafonné par la contenance libre à l'arrivée, quel que soit K.

## À arbitrer avant tout code

1. La distribution (uniforme, pondérée, autre) et son arrondi (au pour cent ?).
2. L'espérance acceptée : une baisse de 4 à 8 % du retour moyen, ou une plage déplacée.
3. L'instant du tirage : au départ (stable, sauvegardé, montrable au retour seulement) ou à
   l'arrivée (après le tirage de la relique ? avant ?), et sur quel flux de PRNG — sans changer
   l'ordre des tirages de reliques existants.
4. Les voyages en cours au moment de la mise à jour : proposition, honorer le `ManaPromis` déjà figé.
