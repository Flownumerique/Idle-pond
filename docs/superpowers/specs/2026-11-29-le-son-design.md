# Le son — ambiances des lieux et effets des événements

**Date** : 2026-11-29 · **Statut** : validé par l'auteur le 2026-11-29 · **Taille** : petite

## Pourquoi

Dernier morceau du chantier 6 de la roadmap (« les retours visuels et le son ») : le jeu est
muet. Les réglages de volume existent depuis le 2026-10-08 (`Reglages`, `Son.VolumeEffectif`,
`SourceSonore`, `Boucle.Taire`), mais aucun fichier audio ni `AudioSource`.

## Objectifs

- Une **ambiance** en boucle par lieu jouable (la Noue, le Gour), canal **Musique**, en fondu
  enchaîné quand le lieu du bas change (la percée, la renaissance).
- Des **effets** sur les événements, canal **Effets** : le toucher, la roche qui cède, la
  percée, un seuil, un ralliement, l'eau qui se trouble, la renaissance.
- Des sons **provisoires générés par script**, comme les sprites : remplaçables fichier par
  fichier, au même nom, sans toucher au code.

## Non-objectifs

- Une vraie musique composée. Les ambiances des lieux III à VI. Un `AudioMixer` (Unity n'en
  crée pas par script).
- Des sons pour l'interface (boutons, tiroirs) : à décider plus tard.

## Anti-objectifs

- Un jeu qui crépite : un verbe qui creuse trente fois d'un coup ne doit pas jouer trente
  sons. Plafonné.
- Des octets qui changent d'une machine à l'autre : le `.meta` d'un provisoire bougerait.

## Approches

1. **Générés par script en `.wav` (retenue).** Un synthétiseur C# pur (`Synthe`) et un
   encodeur WAV pur (`Wav`), à l'octet près partout, comme `Png`. Fidèle à la règle du
   projet : tout est généré, un vrai son prend la place d'un provisoire au même nom.
2. *Banques de sons libres* : téléchargement, licences à suivre, casse « tout est généré ».
3. *Synthèse à l'exécution* (`AudioClip.Create`) : rien à remplacer, et du calcul au
   démarrage sur téléphone.

## Le design

- **`Editeur/Wav.cs`** — pur : PCM 16 bits mono 22 050 Hz, échantillons `float[]` → octets.
- **`Editeur/Synthe.cs`** — pur et déterministe (bruit à graine fixe, pas de `System.Random`) :
  sinus, bruit, filtre passe-bas à un pôle, enveloppes, mélange ; une fonction par son.
  - `Sons/ambiance-noue.wav` (16 s, en boucle sans couture) : eau calme (bruit très filtré),
    bulles, deux grenouilles lointaines, une nappe douce en quinte.
  - `Sons/ambiance-gour.wav` (16 s) : courant (bruit plus clair qui ondule), gouttes avec
    écho, nappe plus grave et plus froide.
  - `Sons/toucher.wav` (plop d'eau), `roche.wav` (roche qui cède), `percee.wav` (gerbe),
    `seuil.wav` (cloche d'or), `ralliement.wav` (accord qui monte), `trouble.wav`
    (grondement sourd), `renaissance.wav` (souffle grave qui s'ouvre).
- **`Jeu/Reglages/Sons.cs`** — pur et testé : `EffetDe(EvenementDeJeu)` rend le nom de l'effet
  ou null (la percée se reconnaît par `Lieux.OuvreUnLieu`, comme dans `Gerbes.De`) ;
  `AmbianceDe(assise)` ; le plafond : au plus un même effet par 80 ms et quatre voix
  d'effet à la fois ; la hauteur du toucher varie (± 2 demi-tons, de façon déterministe).
- **`CatalogueDeSons`** (ScriptableObject, rempli par « IdlePond ▸ Générer les sons
  provisoires », référencé par la scène) : les clips par nom.
- **`JoueurDeSons`** (MonoBehaviour, sur la scène de la mare) : deux `AudioSource` d'ambiance
  qui se croisent en 2 s, quatre voix d'effet ; chaque source porte une `SourceSonore` et son
  volume de base. Il écoute `Partie.EvenementsDeJeu` et un nouvel événement `Partie.Touchee`
  (un toucher qui a rapporté).
- WebGL : le navigateur ne laisse jouer le son qu'après un premier geste ; Unity s'en charge.

## Laissé au constructeur

Les timbres exacts et les volumes de base, à l'oreille. La façon de poser le joueur dans la
scène générée (`GenerateurDeScenes`).
