# IdlePond — la roadmap

**Tenue à jour le** : 2026-12-02
**Objet** : ce qui reste à faire, dans l'ordre, et pourquoi cet ordre.
**Ce document churne.** Le Codex ne bouge presque jamais ; celui-ci bouge à chaque
chantier fini. Ne jamais y écrire de définition — elle irait dans `CODEX.md`.

---

## Où on en est

**Le jeu est dans Unity** ; la version web est archivée dans `archive/web/`. **La Noue et
le Gour** sont jouables de bout en bout : creuser, convaincre, monter, grandir, améliorer,
renaître. La scène est en **pixel art** (URP 2D, lumières 2D), sprites **provisoires**
générés par script (cahier des charges : `docs/da/gabarits.md`). L'écran est celui du
téléphone en portrait — barre, mare au centre, dock, tiroirs — et tient en paysage.

| | Livré | Sur le papier |
|---|---|---|
| Assises | 6 (la Noue, le Gour, l’Aven, la Fosse, la Faille, la Saumure) | 6 |
| Paliers | 62 | 62 |
| Espèces | 21 | 21 |
| Succès | 118 | — |
| Axes permanents | améliorations de renaissance (dont le séjour), densité, succès, arbre de technique (5 branches sur 6 actives) | la branche Construction |
| Achats d'une vie | creuser, convaincre, monter, grandir, bonus de lieu, techniques au mana | — |
| Gestes | toucher la mare (le héros prend ; dix touchers par seconde au plus) | — |
| Absence | le mana monte ; le séjour avance, dégressif (½ deux heures, ¼ jusqu'à huit, 1/10 au-delà) | — |
| Prototype | WebGL dans le navigateur du téléphone, Windows | APK Android (module absent) |

**Tests** : 751 EditMode (745 verts, 6 ignorés) et 48 PlayMode (46 verts, 2 ignorés), lancés dans
Unity le 2026-12-02, plus les mesures à la demande. **Lancé dans Unity le 2026-12-02** : ce qui
avait été écrit hors de l'éditeur du 30 novembre au 1er décembre (export / import, rapport de
retour, menu pause, récit, Aven, lieux IV à VI) compile et passe ; seuls deux tests de gabarits
n'avaient pas suivi la livraison de tous les lieux, corrigés. Pas encore vu à l'œil ni au doigt. **Vu dans Unity le 2026-11-27** : ce qui
avait été écrit hors de l'éditeur les 25 et 26 novembre (parois, membrane, fond du puits, décors
à venir) compile et passe ; « Générer les sprites provisoires » ne change aucun PNG — le portage
Python était fidèle à l'octet — et ne fait que reconstruire le catalogue avec les quatre lieux à
venir ; les captures montrent la membrane, la berge et les corniches comme dans les aperçus.
Le travail écrit hors de l'éditeur les 23 et 24 novembre compile et passe. Les captures de contrôle
(`outils/unity.sh captures`) couvrent désormais aussi les saisons, la percée, la bibliothèque et
Débloquer.
**Pas de CI** depuis le 2026-11-23 (retirée faute de licence Unity fournie, avec la publication
WebGL sur Vercel) : les tests se lancent en local, `outils/unity.sh tests`. La publication
WebGL revient (2026-12-07), lancée à la main depuis le PC : `docs/PUBLIER.md` (un serveur de
build dans Docker a été essayé et abandonné : la licence Personal ne s'y active pas). Les références de
parité sont produites par le C# depuis le Gour (voir `RESULTATS.md`, journal des
références).

**Le descriptif complet du backend** (ce qui existe, ce qui reste, les décisions ouvertes) :
`docs/BACKEND.md`.

**Mesurer une vraie partie** (2026-12-02) : le jeu tient un journal, `journal.jsonl`, à côté de
la save — sessions, absences (réelles et créditées), achats, succès, lieux, mare pleine,
renaissances, une ligne par minute d'application ouverte. Réglages ▸ Jeu ▸ « Envoyer le relevé »
l'envoie au PC (`outils/servir.py`, qui remplace `http.server`), ou le télécharge ;
`outils/lire_releve.py` le résume. Spec : `2026-12-02-telemetrie-d-une-vraie-partie-design.md`.
**Vu le 2026-12-02 dans un navigateur du PC** (build WebGL, format téléphone, `servir.py`) : le
bouton envoie, le relevé arrive dans `Logs/releves/` (absence, session, minute avec ses 15
touchers) ; serveur coupé, le même bouton télécharge le relevé, qui se lit pareil. **Reste à voir
au doigt sur le téléphone**, à la première session.

**Outillage** : MCP for Unity (l'éditeur se pilote depuis Claude Code) et les
**ateliers**, des bacs à sable à sauvegarde redirigée — voir le README.

---

## Les chantiers, dans l'ordre

### 0. La direction artistique et l'esprit du jeu

Le socle est posé (scène en pixel art, gabarits, sprites provisoires), l'écran mobile
aussi (spec `2026-10-07-ecran-mobile-mare-au-centre-design.md`). Restent :

- **Tranché le 2026-11-22 : un monde parallèle** (Codex v1.2, §2). La fantaisie existe —
  peuples, magie, dieux — et le vivant est **dérivé du réel** : reconnaissable, mais pas
  réel. Couleurs franches dès la Noue, merveilleux qui croît avec la profondeur, révélations
  de l'arc inchangées. **Ce qui reste, dans l'ordre** :
  1. ~~La bible du monde~~ — **validée le 2026-11-22 et passée au Codex v1.3** (§2) : six
     magies, tribus, quinze espèces à venir, peuples de l'eau, panthéon, faune d'ambiance.
  2. ~~La dérivation des six espèces livrées~~ — **validée le 2026-11-23** (Codex v1.4, §2 ;
     `docs/da/gabarits.md`) : couleurs, accent, comportement, texte et représentant de chaque
     tribu. **Dans le jeu depuis le 2026-11-23, à 240 px** : les palettes et l'accent de chaque
     espèce. **Depuis le 2026-11-24, les comportements** (`Tribus.cs`, pur et testé ;
     `ComportementsDesTribus.cs` et `Nageurs.cs` pour le dessin) : la vague de rouge du Chœur à
     chaque seuil du vairon, les loches qui frissonnent quand l'eau va se troubler ou la descente
     se rouvrir, un nid-forteresse par seuil de l'épinoche, les chabots pétrifiés dans l'eau
     trouble, les lamproies accrochées aux parois et le fil de mana qui leur vient d'une tribu qui
     monte, le mirage du nouveau venu laissé par une ombre. Provisoire : fait de l'éclat teinté et
     des images d'espèce. **Écrit hors de l'éditeur** : la partie pure passe ses tests sous .NET,
     le dessin n'a pas encore été vu dans Unity — à lancer (`outils/unity.sh tests`, puis l'œil
     sur l'atelier Espèces). **Depuis le 2026-11-24, les poissons de troupe à 24 px**, dessinés
     d'après la maquette validée (`outils/da/especes.py`), dans un cadre commun de 39 × 27.
     **Et les représentants** (le Coryphée, la Doyenne, le Capitaine de la Garde, le Vieux
     Gardien, la Mère pèlerine, le Grand Héraut) : 60 px, quatre images, en tête de leur troupe ;
     ils entrent dans leur bande à la conviction, et leur portrait est dans la fiche du tiroir
     Espèces. **Et la bibliothèque** (2026-11-24, GDD §14.8) : le tiroir « Journal » devient la
     **Bibliothèque** — ceux qu'il a rencontrés (les tribus des lieux atteints : silhouette, puis
     représentant, nom, mœurs et texte une fois convaincues ; connues pour toujours dès le seuil
     de 10) et ce qu'il sait (les succès, dont le détail au toucher dit la condition, l'effet
     chiffré et la vie où il a été noté). Le journal qui raconte viendra avec le récit.
  3. ~~Les palettes de la Noue, du Gour et du héros~~ — **validées le 2026-11-23** (Codex v1.5,
     §2 ; `docs/da/gabarits.md`) et **dans le jeu à 240 px** : le héros en or, ses marques à la
     couleur du lieu, l'eau et le décor de chaque lieu, un calque d'ambiance par bande.
  - **En cours : le héros qui s'éveille** (bible du monde v0.4, d'après les références de
    l'auteur dans `docs/da/reference/`). À l'essai dans le prototype : la lignée `da-2` pour les
    quatre stades, quatre éveils en calques (runes, voile, étoiles, aura) aux renaissances 1, 3,
    6 et 10, et **le renouveau** joué à chaque renaissance (l'œuf, la larve, l'alevin). Produit
    par `outils/da/heros.py`. Reste à trancher : les seuils d'éveil, le partage du corps entre
    runes et marques, le dessin final. Le héros est retiré à l'échelle de 360 px (2026-11-24).
  - **La scène est à 360 px de large depuis le 2026-11-24** (`Gabarits.LARGEUR_VISEE`, retenu le
    2026-11-23 au lieu de 240). Toutes les mesures ont suivi d'un facteur 1,5 (bande de 84 px,
    décor, héros, nage) : la mise en page ne bouge pas à l'écran, le dessin a une fois et demie
    plus de pixels. Le décor provisoire est régénéré à cette échelle ; le générateur encode
    désormais ses PNG lui-même (`Editeur/Png.cs`), pour des octets identiques dans l'éditeur et
    hors de lui. **Fait hors de l'éditeur** : les tests purs passent sous .NET, les assets sont
    vérifiés par script ; à lancer dans Unity (tests EditMode et PlayMode, captures) et à mesurer
    sur un vrai téléphone — repli sur 320 px s'il ne suit pas.
  4. ~~**La faune d'ambiance**~~ — **dans le jeu depuis le 2026-11-24** (`Faune.cs`, pur et
     testé ; `FauneDAmbiance.cs` ; dessins `outils/da/faune.py`) : libellules-lanternes,
     gerris-scribes et leurs runes, grenouilles-chantres plus nombreuses à chaque renaissance,
     hydre, jardins de la Sève qui fleurissent et grandissent à chaque renaissance, procession
     des écrevisses porte-bannière quand une tribu est ralliée ; les méduses du Gour sont dans
     son décor. Et **dans la bibliothèque** (« Ce qui vit autour ») : la faune des lieux atteints,
     en silhouette tant qu'on ne l'a pas vue — les jardins à la première renaissance, la
     procession à la première tribu ralliée —, puis son nom et ce qu'on en sait. Pas encore vu
     dans Unity. **Et une mare qui change à chaque renaissance** (2026-11-24) : une libellule de
     plus à la 3ᵉ et à la 6ᵉ, une seconde hydre à la 4ᵉ (« coupée en deux, elle repousse »), des
     étincelles de Sève qui montent du fond, deux de plus par renaissance.
  Le constat qui a mené à la décision est gardé ci-dessous.
- **L'esprit : fantaisie, couleur, diversité — le constat du 2026-11-22.**
  Constat de l'auteur (2026-11-22) : le jeu a perdu l'esprit fantaisiste, les couleurs et la
  diversité de la première version (l'Étang des Merveilles, web, juin 2026 : 42 espèces sur
  douze profondeurs, du Lac de Surface à la Dimension Quantique, poissons Rubis, Saphir,
  Cristal, un premium et un légendaire par profondeur, l'étang qui change à chaque prestige).
  Aujourd'hui : deux lieux, six espèces, une palette de verts, de bruns et de vase
  (`docs/da/gabarits.md`), et le Codex §6 qui veut un monde « pas exotique, **vieux** ».
  - **Ce que le canon permet déjà, et que l'écran ne montre pas.** Le merveilleux est dans
    la fiction mais caché jusqu'à la fin : une pierre qui fait de l'eau « comme un miracle »,
    une marraine qui voit presque tout, un esprit sorti d'un œuf, une mer scellée, des
    égarés remontés de l'en-dessous, des marques de luminescence et de minéralisation. Et
    l'eau douce réelle n'est pas terne : gorge rouge de l'épinoche au frai, ventre rouge du
    vairon mâle, dorsale irisée de l'ombre, libellules, martin-pêcheur.
  - **Trois directions** :
    1. *Le merveilleux monte des profondeurs* — la surface reste réelle et sobre, chaque
       assise plus bas est plus étrange, plus lumineuse, plus saturée (luminescence au
       III, minéral au IV, chaleur au V, mer relique au VI). Garde le Codex intact ; mais
       les 18 paliers jouables aujourd'hui restent sobres.
    2. *Le réel, vu par un conte* — on garde les vraies espèces et les noms, mais en
       couleurs franches dès la Noue, une faune d'ambiance qui ne produit rien
       (libellules, gerris, grenouilles, écrevisses), et une mare qui change à chaque
       renaissance. Demande d'amender le Codex sur la palette, pas sur les mots.
    3. *Retour à l'Étang des Merveilles* — créatures fantastiques, pierres précieuses,
       profondeurs magiques. Contredit le Codex (§2, §6, mots morts) : il faudrait le
       réécrire.
  - **Recommandation (avant décision)** : 2 puis 1 — de la couleur et de la vie dès la surface, et le
    merveilleux qui grandit à mesure qu'on descend. Tant que ce n'est pas tranché, le vrai
    dessin attend : il dessinerait la mauvaise palette.
  - **Ce qui peut revenir de la version web sans casser le canon** : le bestiaire en
    silhouettes (la bibliothèque du GDD §14.8), une mare qui change visiblement à chaque
    renaissance (les strates de la version web, proches des couches et des marques), plus
    d'espèces par lieu sous forme de faune d'ambiance, et les saisons cosmétiques (frai, gel,
    crue) décidées le 2026-11-18.
- **Des parois qui disent le lieu** (2026-11-26, `DecorDArt.Paroi`) : le puits avait les mêmes
  pierres grises dans la Noue et dans le Gour. La Noue a désormais une **berge de terre** brune —
  lits ondulés, limon clair, humus sombre, galets pris dedans, racines qui sortent de la paroi et
  bourgeonnent sur l'eau ; le Gour un **calcaire en lits épais**, gris-bleu, fendu, croûté de
  calcite le long du bord avec ses draperies, et chaque corniche du Gour retient à son bout une
  flaque derrière un rebord de calcite — un gour. La roche à creuser et la lèvre de la vasque
  suivent la matière de leur lieu. Aperçu : `docs/da/apercu-parois-v1.png` (avant à gauche).
  **Écrit hors de l'éditeur** : le C# n'a pas été compilé ; les PNG ont été produits par un portage
  Python du générateur, vérifié à l'octet sur ce qui n'a pas changé (géométrie des corniches et des
  parois, seuil, encodeur PNG). À lancer dans Unity : `outils/unity.sh tests EditMode`, puis
  « Générer les sprites provisoires » (aucun fichier ne devrait bouger) et les captures.
- **Le fondu et la cassure** (2026-11-26, retour de l'auteur) : l'eau d'un lieu n'a plus d'aplats
  séparés par des bandes tramées ; trois nuances s'intercalent entre deux couleurs du registre
  (`DecorDArt.EauFine`) et le tramage avance pixel à pixel du haut du lieu à son fond — avec la
  lumière qui glissait déjà d'un palier à l'autre, plus aucune marche. Un lieu en fondu mêlera
  tout son premier palier à l'eau d'au-dessus, sur une courbe douce. Aperçu : `docs/da/apercu-fondu-et-bulle.png`.
  **La cassure est une membrane de mana** (décidé par l'auteur le 2026-11-26) : ce qui sépare le
  Gour de la Noue est une barrière tissée du Courant, bombée d'une paroi à l'autre comme le dessus
  d'une bulle (`Lieux.Membrane`, pur et testé). Épaisse de quatre pixels et bordée d'une lueur, elle ondule d'un pixel, un reflet d'écume la
  parcourt, elle luit sans éclairage, en bleu de Courant ; l'eau sombre de la Noue appuie dessus
  dans les coins (`seuil.png`). Elle reste entière : plus de brèche ni de cascade, la percée
  jaillit contre elle. Aperçus : `docs/da/apercu-membrane.png` et `.gif`. Écrit hors de l'éditeur,
  comme les parois : le tracé dans la scène (`PassagesEntreLieux`) n'a pas été vu dans Unity.
  Tout reste dessous (2026-11-26, `Lieux.PlafondDeNage`) : poissons, lamproies accrochées et
  représentants nagent sous la membrane et sa lueur — un nageur trop grand pour tenir près des
  parois nage au milieu, où elle est mince ; les bulles s'arrêtent sous elle et s'y fondent.
- **Les décors des lieux à venir, préparés en avance** (2026-11-26, décidé par l'auteur : le
  décor d'abord, sans toucher au noyau) : `RegistreDArt.DECORS_DESSINES` ajoute aux deux lieux
  jouables les quatre suivants, chacun avec son eau, sa matière, son fond, sa roche, sa membrane
  et ce qui flotte dans son eau. **III · l'Aven** (nom fixé le 2026-11-26, Codex §2), l'Éclat : un
  calcaire sombre à ammonites et coquilles, fendu de veines d'éclat violettes. **IV · la fosse**,
  le Gel : de la glace à facettes, givrée, des glaçons sous les corniches, des cristaux au fond.
  **V · la faille chaude**, la Braise : du basalte en colonnes veiné de lave, des bassins de lave
  au fond. **VI · la mer relique**, le Sel : des lits de sel et de schiste noir, des cubes de sel,
  des corniches croûtées. Chacun s'ouvre par une cassure, sa membrane à la couleur de sa magie
  (`DecorDArt.Magie`). Déjà visible en jeu une fois le catalogue reconstruit : la roche de l'Aven
  sous le Gour, et ses lueurs violettes. Aperçu : `docs/da/apercu-lieux-a-venir.png`. Les valeurs
  de lumière de ces lieux sont de l'art, à valider à l'écran. **Reste, pour les rendre jouables** :
  le noyau (paliers livrés, identifiants, succès, textes, parité), les espèces dessinées, la
  marque du héros, les noms des lieux IV à VI et de leurs espèces.
- **La roche à creuser d'un seul tenant** (2026-11-27) : vue dans les captures, la terre de la
  Noue sous le fond répétait sa tuile de 48 px — une grille de galets alignés. `roche.png` couvre
  désormais le décor (576 × 84) : les galets, les fentes du calcaire et les inclusions des lieux à
  venir sont semés sur toute la largeur (`GabaritsTests` vérifie qu'elle ne se répète à aucune
  période de tuile).
- **Le vrai dessin** : remplacer les provisoires fichier par fichier, au nom exact, selon
  `docs/da/gabarits.md`, sans toucher au code. Les traits de courant du Gour, trop réguliers,
  sont repris (2026-11-26) : ils quittent la tuile d'eau de 48 px pour l'ambiance de 384 px —
  seize traits d'écume semés, effilés, de longueurs diverses (`docs/da/apercu-courant-du-gour.png`).
- ~~**Le budget de lumières**~~ — **réglé le 2026-11-26** : une lumière par nappe — une suite
  de paliers où la lumière glisse sans marche (`RegistreDArt.NappesDeLumiere`) —, et non plus par
  palier : la Noue entière est une lumière, le Gour une autre, coupées à la cassure. À l'écran,
  deux lumières d'eau au plus, plus celle de la roche (quatre au plus avec l'ambiante). Le cookie
  porte toujours seize marches par palier ; rien ne change à l'œil. À mesurer sur un téléphone.
- **Le fond du puits** (2026-11-26) : le sol suit la matière du lieu — un lit de terre ondulé et
  ses herbes semées dans la Noue (plus de motif de 48 px) ; dans le Gour, des gours, bassins en
  terrasses bordés de calcite, et les grosses pierres moussues entre eux. Aperçu :
  `docs/da/apercu-fond-du-puits.png`.
  À mesurer sur un vrai téléphone avant de trancher.
- **Le build téléphone** : les modules Android / iOS ne sont pas installés dans Unity Hub. En
  attendant, un **prototype WebGL** se joue dans le navigateur du téléphone
  (`outils/unity.sh build webgl`, voir le README) ; l'APK sort de `outils/unity.sh build android`
  dès que le module est ajouté.
- **Le passage d'un lieu à l'autre** (décidé par l'auteur le 2026-11-25) :
  - **La percée** : on ne perce vers un nouveau lieu qu'après avoir rallié toutes les tribus du lieu
    actuel dans la vie (`Economie.TribusARallierPourPercer`) ; pas de prix en plus. Le bouton dit
    « Rallie d'abord la loche », puis « Percer vers le Gour ». Une percée fermée n'est pas un
    blocage et ne se met pas en file. Parité régénérée, durées inchangées (`RESULTATS.md`, journal).
  - **La jonction** : la lèvre de roche de la vasque en haut du premier palier d'un lieu
    (`Fonds/{lieu}/seuil.png`), avec la brèche où l'eau du lieu d'au-dessus déborde en cascade.
  - **Voir venir** : sous la roche du lieu actuel, celle du premier palier du lieu suivant, où sa
    magie suinte en lueurs de sa couleur.
  - **Le moment** : la percée jaillit par la brèche (une grande gerbe d'eau) et s'annonce d'une
    ligne : « Le Gour. L'eau file, ici : le Courant porte, pousse, et se souvient du chemin. »
  **Vu dans Unity le 2026-11-25** (captures `portrait-voir-venir`, `-percee`, `-jonction`,
  `ui-telephone-percee-*`). La jonction se lit bien. Deux défauts corrigés : les lueurs n'étaient
  jamais dessinées (elles ne s'allumaient que parmi les bandes d'eau, or la roche est dessous), et
  dès que l'eau dépasse le cadre, la roche qui vient sortait de l'écran — une **rive** d'une
  demi-bande de roche reste maintenant sous l'eau (`Cadrage.RIVE_DE_ROCHE`). **Tranché le 2026-11-25 : ce qui est
  lumière se rend sans éclairage** (`CatalogueDArt.SansLumiere`, le `Sprite-Unlit-Default` d'URP,
  aucune lumière 2D de plus) : les lueurs du lieu qui vient — douze, dans le haut de la roche, avec
  un halo — et, parmi les gerbes, l'écume de la percée, l'or d'un seuil et l'éclair d'un ralliement
  (`Gerbes.Brille`). La roche qui cède et la vase restent éclairées.
- **L'eau vivante** (2026-11-25, `Eau.cs` pur et testé, `EauVivante.cs`) : des **caustiques** —
  le réseau de lumière de la surface, deux motifs générés (`Eau/caustiques-{0,1}.png`) qui glissent
  en sens contraires, sans éclairage, pâlissant avec la lumière du palier et deux fois et demie plus
  vite dans le courant ; des **bulles** dans chaque bande ; le **pollen** qui dérive dans la Noue et
  les **filets du courant** qui filent dans le Gour, lus dans le décor (`Grains`, `Courant`). Et
  **l'eau change de teinte en descendant** : chaque lieu a une `TeinteDuFond` vers laquelle glisse la
  lumière de ses paliers — la Noue du vert doré au vert d'eau, le Gour du bleu vif à l'indigo. La
  brèche du seuil est désormais une entaille sèche (sa nappe dessinée faisait une grille grise dans
  la roche). Vu dans les captures ; aucune lumière 2D de plus.

---

### 1. Jouer et mesurer une vraie partie

**Aucune vraie partie n'a été jouée.** Tout ce qui précède vient du simulateur. Le
prototype WebGL existe depuis le 2026-11-22 : le jouer sur un téléphone jusqu'à la
première renaissance, puis sur plusieurs jours, envoyer le relevé et le lire
(`outils/lire_releve.py`). **Le relevé est prêt depuis le 2026-12-02** ; le jeu est servi par le
Wi-Fi du PC (décidé le même jour). C'est la
condition de l'assise III (règle d'engagement), du réglage du séjour, de la règle
d'absence, de la cadence de toucher et de l'arbre. À relever aussi : la lisibilité sur
téléphone (encoche, barre de geste, taille des boutons) et le budget de lumières.

---

### 2. Régler ce que le Souffle fait gagner

**Tranché le 2026-11-13** (`RESULTATS.md`, Finding 8) : une amélioration de renaissance, **le
séjour**, raccourcit le temps que met la contenance à monter. C'est le premier achat qui change
la durée d'une vie : la descente simulée passe de 91 h à 45 h quand on l'achète en priorité.
Les bonus de lieu ont été renchéris le même jour (Finding 7).

**Ce qui reste, et c'est encore une décision de design.**

- ~~**La durée totale visée.**~~ **Tranché le 2026-11-27 : ≈ 45 h** de séjour, le réglage actuel ;
  la durée en calendrier se règle par l'absence (ci-dessous). Le constat d'origine : avec les dix rangs, les vies redeviennent presque plates (2,4 à
  3,3 h). Choisir entre ≈ 45 h, ≈ 91 h ou un entre-deux, puis régler la part par rang et le rang
  maximal (`Constantes.cs`).
- **Les bonus après la troisième vie.** Tout est tenu dès la quatrième, quel que soit le prix :
  il faut soit de la profondeur (chantier 4), soit un verbe qui les rachète (chantier 3).
- **Une vraie partie.** Rien de tout cela n'a été joué ; le relevé (chantier 1) est là pour ça.

**Le toucher hâte le séjour** (tranché le 2026-11-14, `RESULTATS.md`, Finding 10). Mesuré seul,
il mourait à la deuxième vie : la contenance bloquait la mare en 1 à 3 minutes. Un toucher fait
désormais avancer l'acquis de 0,25 s (plus 10 % par rang de son amélioration, bornée à 10). À deux
touchers par seconde, quinze vies prennent 47 h de jeu actif au lieu de 92 ; à la borne de dix
par seconde, 16 h. **Ce qui reste** : la durée totale visée croise maintenant la cadence de
toucher et l'amélioration de séjour ; décider si un autoclicker peut diviser la partie par six,
ou borner le séjour gagné par seconde. **Tranché le 2026-11-27 : tel quel**, on ne borne pas. Le plancher de cadence suppose un toucher toutes les deux
secondes ; un joueur qui ne touche jamais le troue de 9 s (`PlancherDeCadenceTests`).

**Absent, le séjour avance, de moins en moins vite** (tranché le 2026-11-27, `RESULTATS.md`,
Finding 12, après le séjour figé du 2026-11-15, Finding 11). Absent, le séjour avance à ½ les deux
premières heures, ¼ jusqu'à huit, 1/10 au-delà : une nuit vaut 2 h 30 de séjour. Quinze vies
prennent 7,5 à 31 jours selon le rythme, 6 à 14 h de présence (contre 50 à 366 jours et 92 h
avant). La branche Entretien est réglée sur cette échelle (1000 ; 1250) : son dernier nœud tombe
entre la vie 8 et la vie 13. **Ce qui reste** : juger en jouant si une à cinq semaines est la
bonne longueur ; redéfinir l'avance rapide de la publicité (« calculée comme une absence ») avec
cette règle ; les expéditions (chantier 6) restent la piste pour donner quelque chose à faire
pendant la présence.

**L'outil est en place** : `MesurePolitiquesDAmeliorationTests` et `MesureDesBonusTests`, à
relancer après tout réglage.

---

### 3. L'arbre de technique, ce qui reste

**Transcrit le 2026-11-13** (`RESULTATS.md`, Finding 9) : trente nœuds, six branches, appris
par l'usage. Les verbes tournent, y compris au retour d'absence. La main sûre et la sonde ont
quitté l'onglet « Débloquer ».

**Ce qui reste.**

- **Amélioration est réglée** (2026-11-14, `RESULTATS.md`, Finding 9) : « Tout le monde suit »
  tombe à la vie 10, en assise V, et « L'élan » à la vie 5. Creusement n'a pas bougé :
  « Galeries connues » tombe déjà en assise V, là où le noyau §6.1 le veut (« pas avant
  l'assise V »). **À trancher si on veut ces deux verbes plus tôt** : il faudrait amender le
  §6.1, pas régler un couple.
- **Tous les verbes de l'arbre agissent** depuis le 2026-11-14 : « La file » (trois creux
  demandés d'avance, payés seuls dès que le mana arrive, même hors ligne), « Lire l'eau »
  (sous la jauge, ce que rentrer vaudrait), « Compter les siens » (les débits par espèce ;
  sans lui, une pente sans chiffre). « Compter les siens » est passé en tête d'Entretien ;
  ces calendriers restent des graines non mesurées.
- **Entretien est réglée** (2026-11-27, `RESULTATS.md`, Finding 12) sur le séjour dégressif en
  absence : (1000 ; 1250), nœuds à 6, 21, 54, 114 et 227 h créditées ; le dernier tombe entre la
  vie 8 (un passage par jour) et la vie 13 (quatre par jour) — `MesureDeLEntretienTests`.
- **Mesurer tout l'arbre en vraie partie.**
- **La branche Construction** est muette tant que temples et portails n'existent pas (chantier 5).
- **Les ~4 verbes réservés aux succès** (budget de 15, dont 11 à l'arbre) ne sont pas alloués.

---

### 4. Le contenu des assises III à VI

**Où on en est.** L'assise II, **le Gour**, est livrée (spec
`2026-10-07-assise-ii-le-gour-design.md`) : nom, quatre espèces (épinoche, chabot,
lamproie, ombre), la marque des membranes, son décor, ses succès. **Elle l'a été en
dérogation à la règle d'engagement** : la Noue n'avait été mesurée qu'au simulateur.

**L'assise III, l'Aven, est livrée le 2026-12-01** (spec `2026-12-01-assise-iii-l-aven-design.md`),
dans la même dérogation, à la demande de l'auteur : douze paliers (30 en tout), quatre tribus
(néonelle, archer, hachette, torpillon), quatre bonus de lieu, trois reliques, dix-sept succès, la
marque de la luminescence, une ambiance sonore, ses comportements à l'écran. **La dérivation des
quatre tribus est provisoire** (Codex §2, « Les quatre tribus de l'Aven à l'écran ») : noms de
tribu et de représentant, couleurs, comportements, textes, dessins — à valider par l'auteur.
**Écrit hors de l'éditeur** : le noyau, la parité (régénérée et consignée), les tribus, les
palettes et le générateur de sprites passent sous .NET (605 tests) ; rien n'a été vu dans Unity.
**Les lieux IV à VI — la Fosse, la Faille, la Saumure — sont livrés le 2026-12-01** (spec
`2026-12-01-lieux-iv-a-vi-design.md`), à la demande de l'auteur, dans la même dérogation : tout le
monde est jouable, 62 paliers, 21 tribus. Noms des lieux fixés ; tribus, textes, dessins, réactions
et marques PROVISOIRES. Le contenu du jeu est complet ; ce qui manque est la fin (BACKEND lot 5 : la
pierre, les actes VII à IX), les égarés (lot 4), et une vraie partie.

**Ce qui est déjà prêt.** Les six assises **existent dans la donnée**, avec leur géométrie
complète : `6 / 12 / 12 / 12 / 12 / 8 = 62 paliers` — la seule répartition à 62 paliers
où une espèce s'ancre exactement sur `3 × rang`. Le registre d'art, la roche, les marques
et l'interface (un groupe par lieu livré) suivent `PALIERS_LIVRES` sans changement de code.

**Ce qui manque vraiment** :

- ~~**Les noms** des assises IV à VI~~ — fixés le 2026-12-01 : la Fosse, la Faille, la Saumure.
- ~~**La typologie du mana**~~ — **dans le code depuis le 2026-11-27** : `Assise.TypeMana` vaut
  `seve`, `courant`, `eclat`, `gel`, `braise`, `sel` (Codex v1.3, §2 « Les six magies »).
- ~~**Onze espèces**~~ — livrées le 2026-12-01, avec leurs succès et les marques de
  minéralisation et d'épaississement ; leur dérivation à l'écran reste à valider.
- **Les égarés** des lieux IV et V (BACKEND lot 4) : des espèces qui coûtent et produisent presque
  rien, avec leurs textes. Pas faits.

**La règle d'engagement** : « *aucune assise n'est produite avant que la précédente ait
été mesurée* » (§12). Assise par assise, jamais en bloc.

**Dépend de** : la mesure de l'Aven, et pour l'équilibrage, du chantier 3.

---

### 5. Non ordonnés — la réserve du GDD

Conçus, jamais construits. Le GDD les porte ; aucun n'est bloquant.

| | Ce que c'est | Note |
|---|---|---|
| **Temples et alliés** | Des divinités de seconde zone qui accordent quelque chose contre une **taxe permanente** sur le revenu de Souffle | Le frein est déjà conçu : chaque allié redirige une part définitivement |
| **Portails** | Relier les bassins voisins | Acte IV s'y appuie narrativement |
| **Découplage des chapitres** | Séparer le récit de la profondeur | Repoussé depuis la phase 4 |
| **Miracles** | Ce que le Souffle achetait dans l'ancienne conception | **Gelé** `[P26]`. Coexisteront avec les améliorations de renaissance le jour où ils seront tranchés |
| **Défiscalisation** | — | Le moins spécifié des cinq |

---

### 6. Les fonctionnalités qui restent à construire

Hors économie et hors contenu des lieux. Elles peuvent avancer en parallèle des chantiers
1 à 4, sauf mention contraire.

| Fonctionnalité | Ce que c'est | Dépend de |
|---|---|---|
| **Expéditions** (décidé 2026-11-18) | Faites sur la branche `expeditions` (2026-11-28), reliques et exploits compris : une tribu convaincue part pour un lieu ouvert, rapporte du mana et peut-être une relique ; le simulateur les joue, mesure au Finding 13. Valeurs [P] à régler avec l'auteur, tableau en main | Le récit dans l'état ; la règle d'absence (chantier 2) |
| **Le récit dans l'état** (BACKEND lot 3) | **Commencé le 2026-12-01** (spec `2026-12-01-le-recit-dans-l-etat-design.md`) : décision D4, les chapitres tombent sur des moments de jeu, pas un par renaissance. Un registre (`Chapitres`, neuf chapitres des actes I à III ; 21 avec les actes IV à IX le 2026-12-02), relu en fin de pas comme les succès (`Recit.Verifier`), consigné dans l'état permanent avec sa voix figée, sauvegardé ; chaque chapitre s'annonce d'une ligne, et le **journal qui raconte** ouvre le tiroir de la Bibliothèque (« Ce qui s'est passé »). Textes et seuils PROVISOIRES, à valider. Aucun effet sur l'économie : la parité ne bouge pas. **Reste** : les actes IV à IX (ils attendent les égarés, les lieux profonds, la pierre), et les événements qui ne se déduisent pas — le relais qui ouvre `Dialogue`, la pierre trouvée, l'esprit venu | — |
| **La bibliothèque / le bestiaire** | **Fait le 2026-11-24** pour les six tribus (silhouette puis fiche, représentant, texte) et le détail des succès. Reste : la faune d'ambiance rencontrée, les textes des égarés, le second bestiaire (ce qu'il libère, GDD §6.8) | Le récit dans l'état ; la faune d'ambiance |
| **La fin** (BACKEND lot 5, D3 et D6) | **Faite le 2026-12-02** (spec `2026-12-02-la-fin-la-pierre-et-les-actes-iv-a-ix-design.md`) : quand tout est creusé, « Dédier à la pierre » remplace « Creuser plus bas » ; une offrande vide la mare pleine, se compte pour toujours (`EtatPermanent.Offrandes`, sauvegardé) et ne rend rien. Les offrandes ouvrent les actes VII à IX ; à 5, le relais fait passer la voix au dialogue ; à 8, « Franchir » ouvre un **générique**, puis la mare continue (choix de l'auteur). Les actes IV à VI tombent à l'entrée de la Fosse, de la Faille et de la Saumure : le registre compte 21 chapitres. Textes, seuils et générique PROVISOIRES. Testé (EditMode, et un PlayMode qui joue l'offrande jusqu'au générique) ; pas vu à l'œil. **Reste** : le dessin de la pierre dans la scène, un son d'offrande, les égarés | — |
| **Les saisons cosmétiques** (décidé 2026-11-18) | **Fait le 2026-11-24** (`Saisons.cs`) : selon le mois de l'appareil, le frai au printemps (grappes d'œufs au pied des herbes), la crue à l'automne (feuilles mortes que le courant emporte), le gel l'hiver (glace sur la surface, ni libellules ni grenouilles) ; rien à gagner ni à rater | — |
| **Une mare qui change à chaque renaissance** | **Fait le 2026-11-24** pour la faune et les particules (jardins de la Sève, libellules, hydres, étincelles de Sève). Reste, si on le veut : la lumière, la végétation du Gour | Le chantier 0 |
| **Les retours visuels et le son** | **Retours visuels faits le 2026-11-24** (`Gerbes.cs`, `RetoursVisuels.cs`) : la roche qui cède au creusement, la couronne d'or d'un seuil, l'éclair d'une tribu ralliée, la vase qui monte quand l'eau se trouble ; les chiffres du toucher s'envolaient déjà. **Le son, fait le 2026-11-29** (spec `2026-11-29-le-son-design.md`) : une ambiance en boucle par lieu jouable (la Noue : eau calme, bulles, grenouilles, nappe en quinte ; le Gour : courant, gouttes en écho, nappe froide), croisée en 2 s à la percée et à la renaissance ; sept effets (toucher à hauteur variable, roche, percée, seuil, ralliement, trouble, renaissance), plafonnés (`Sons`, `Limiteur`, `JoueurDeSons`). Les `.wav` sont **provisoires**, fabriqués par `Synthe` (« IdlePond ▸ Générer les sons provisoires ») : un vrai son prend la place d'un fichier au même nom. **Reste** : les vrais sons, à l'oreille sur téléphone ; les sons de l'interface (à décider) ; les ambiances des lieux III à VI | — |
| **Le confort d'application** (BACKEND lot 6) | **Fait le 2026-11-30 : la copie tournante et l'export / import.** Toutes les heures de jeu au plus, l'ancienne sauvegarde devient `idlepond.secours-0.json` (trois copies, la plus vieille part) ; une save absente ou illisible est reprise du `.tmp` resté complet, puis de la copie la plus récente qui se lit, et une annonce le dit (`Persistance.Charger`, `RepriseDe`). Réglages ▸ Jeu, sous Effacer : « Emporter ta partie » copie un code d'une ligne (`IDLEPOND1:` puis le fichier en base64) et le montre dans un champ ; « Reprendre une partie » colle un code, confirmé en deux touchers, avec copie `idlepond.avant-import-…` de la partie remplacée ; l'absence repart de l'import. **Écrit hors de l'éditeur** : la persistance et la partie passent leurs tests sous .NET (13 nouveaux) ; le menu, le champ de saisie (premier `TextField` de l'écran) et le presse-papiers n'ont pas été vus dans Unity — à lancer (`outils/unity.sh tests`), puis à l'œil et au doigt, sur téléphone surtout : dans un navigateur, `GUIUtility.systemCopyBuffer` n'atteint pas toujours le presse-papiers, d'où le champ. **Le rapport de retour détaillé est fait le 2026-12-01** : avec le dernier nœud d'Entretien, « Ce qui s'est passé pendant », la carte de retour gagne « Ce qui a bougé » — les creux ouverts, les tribus ralliées, les crans par tribu, les croissances du héros, les bonus et les nœuds appris pendant l'absence, lus sur les deux états (`MouvementsDeLAbsence`, `Format.LignesDeLAbsence`) ; « Rien d'autre n'a bougé » sinon. Pas vu dans Unity. **Reste** : les notifications locales qui ne punissent pas l'absence | — |
| **Le menu pause et ses réglages** | **Fait le 2026-12-01** (spec `2026-12-01-menu-pause-et-reglages-design.md`) : la roue, Échap et le bouton Retour ouvrent une pause où la mare continue — reprendre, réglages, écran d'accueil, quitter, et trois bascules en un geste (son, économie d'énergie, vibrations). Réglages ajoutés : vibrations, économie d'énergie (30 images, 15 au repos), écran toujours allumé, confirmer la renaissance, raccourcis clavier (Entrée, Échap, Espace, 1 à 5). **Écrit hors de l'éditeur** : les parties pures passent sous .NET, le reste compile contre les assemblys d'Unity 2021.3 (NuGet `UnityEngine.Modules`) ; rien n'a été vu dans Unity ni sur un téléphone | — |
| **La monétisation** | Modèle à choisir (premium, cosmétique F2P, épisodique) ; jamais de puissance ; une seule exception décidée le 2026-11-19, la pub contre avance rapide, plafonnée et obtenable sans pub — à redéfinir avec la règle d'absence. Le GDD §17 n'est pas encore amendé | La durée totale (chantier 2), une vraie partie (chantier 1) |

---

## La dette courante

**Revérifiée dans le C# le 2026-11-27.** Des cinq broutilles laissées par la revue finale du
2026-09-18 (du temps du TypeScript), trois n'existent plus : la scène n'est pas exemptée du
balayage des mots morts (`LexiqueTests` lit tout `Assets/IdlePond/Jeu`), les textes
d'amélioration sont dans la garde de l'écran (`Textes.TousLesTextesAffiches`), et le cadrage
ne divise que par des valeurs bornées à 1 (`Cadrage.cs`). `DetailDeCaptation` est construit en un
seul morceau. Reste, gardée par un test (`CaptationTests`) : `ECHELLE_DE_PRODUCTION` n'a pas de
ligne dans les détails de captation et du toucher ; le test tombe dès qu'elle quitte 1.

---

## Gelé

**`plancher-de-cadence.test.ts`, le test `PARQUÉ`.** Il échoue, c'est voulu, et il ne
ferme qu'à une « tâche 13 » qui résoudra les nombres décidant de l'atteignabilité des
succès — hors de tout ce qui est listé ici. Son propre commentaire démontre par la mesure
qu'aucune valeur de `DEBIT_HEROS` (aujourd'hui `DEBIT_AMBIANT`) ne peut le satisfaire, et que jouer *mieux* aggrave le
trou au lieu de le combler. **Ne pas le « réparer ».**

---

## Comment cette roadmap se tient à jour

Un chantier fini est **retiré**, pas coché — son récit vit dans l'historique git et dans
`amendement-v1.1.md`. Ce qu'on apprend en le faisant (une mesure, un dead end, un lever
qui ne marche pas) va dans le commentaire de la constante qu'il contraint, jamais
seulement ici : un résultat négatif enterré dans un document de planning se refait.
