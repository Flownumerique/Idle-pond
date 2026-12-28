# IdlePond

Jeu idle/incrémental narratif. Le joueur **descend** dans des assises
sous-marines de plus en plus profondes, **convainc** des espèces qui deviennent
ses générateurs, et recueille le **Souffle** qu'exhale le vivant. Quand le
palier suivant coûte plus que ce que sa contenance peut porter, il rentre et
revient plus grand : c'est la **renaissance**.

Unity 6 (`6000.6.3f1`) · C# 9 · UI Toolkit · NUnit (Unity Test Framework) ·
Newtonsoft.Json. Cibles : **mobile (Android, iOS) et PC**, une seule interface
qui s'adapte au portrait et au paysage.

## État

**Les six lieux** — la Noue, le Gour, l'Aven, la Fosse, la Faille, la Saumure (62 paliers, 21
espèces ; les lieux III à VI depuis le 2026-12-01, leurs tribus provisoires) — sont jouables de bout
en bout dans Unity : creuser, convaincre, monter, grandir, améliorer, renaître, quitter,
revenir et recevoir le crédit hors ligne. La scène est en **pixel art** (URP 2D,
360 px de large, lumières 2D) : l'eau des paliers ouverts, la roche obscure de ceux
qu'il reste à creuser, le héros et ses marques. Le héros et les six tribus sont
dessinés (`outils/da/heros.py`, `outils/da/especes.py`) ; le décor est **provisoire**, généré par
script ; le cahier des charges du vrai dessin est `docs/da/gabarits.md`.

L'écran est pensé pour le **téléphone en portrait** : une barre fine (mana, Souffle,
jauge), la mare au centre — on la touche, et le héros prend : le gain s'envole du
doigt —, « Creuser plus bas » posé dessus, un dock de cinq boutons
(Toi, Espèces, Débloquer, L'œuf, Bibliothèque) qui ouvrent des tiroirs. La Bibliothèque montre
ceux qu'il a rencontrés — les tribus, leur représentant et leur texte —, ce qui vit autour — la
faune d'ambiance — et ce qu'il sait — les succès, chacun avec son moment. Débloquer montre les
lieux et leur maîtrise ; les bonus de lieu, achetés au mana, sont dans Mare. Le tiroir Toi
liste ce que le héros a appris pour toujours (l'arbre de technique : trente nœuds, appris par
l'usage, dont les verbes qui automatisent la redescente). En paysage, le tiroir s'ouvre
à droite. Police : Nunito. Specs : `docs/superpowers/specs/2026-10-07-*.md`.

Le portage depuis le web est fini — spec
[`docs/superpowers/specs/2026-09-27-portage-unity-design.md`](docs/superpowers/specs/2026-09-27-portage-unity-design.md).
Le C# est la seule vérité de la mécanique ; l'ancienne version web (React,
Phaser, Vite) dort dans [`archive/web/`](archive/web/README.md) et ne sert plus
ni à jouer ni à tester.

Ce qui reste à faire, dans l'ordre : [`docs/ROADMAP.md`](docs/ROADMAP.md).
L'état de chaque ticket : [`docs/ROADMAP-TICKETS.md`](docs/ROADMAP-TICKETS.md) ; les décisions de
l'auteur du 2026-12-09 : [`docs/QUESTIONS-AUTEUR-2026-12-09.md`](docs/QUESTIONS-AUTEUR-2026-12-09.md). Le
lexique et la fiction : [`docs/CODEX.md`](docs/CODEX.md). Qui fait foi sur quoi :
[`docs/PRESEANCE.md`](docs/PRESEANCE.md).

La navigation libre et le héros contemplatif sont décrits dans
[`docs/NAVIGATION-LIBRE-HEROS.md`](docs/NAVIGATION-LIBRE-HEROS.md) : molette, glisser,
pincement, recentrage et appel du héros, sans décision économique autonome.

Explorer possède une coupe interactive des territoires ouverts et une liste accessible :
[`docs/EXPLORER-COUPE-CONTINUE.md`](docs/EXPLORER-COUPE-CONTINUE.md). La carte distingue la caméra,
le héros et le fond et se consulte sans réinitialiser le cadrage.

Mare partage un [territoire géré et une mémoire de séance](docs/MARE-GESTION-TERRITOIRES.md)
entre Tribus et Améliorations, indépendamment de la caméra.

## Commandes

**Éditeur ouvert** — le projet embarque MCP for Unity (`com.coplaydev.unity-mcp`,
v10.3.0) : Claude Code compile, lance les tests, génère, joue et capture dans l'éditeur
ouvert. Les **ateliers** (`Assets/IdlePond/Scenes/Ateliers/`) sont des bacs à sable :
on ouvre `Atelier-Heros`, `-Especes`, `-Economie` ou `-Interface`, on appuie sur Play,
et un panneau change l’état (stades, espèces, mana, vitesse, absence de 8 h…). `-Interface`
ouvre aussi chacune des quatre phases, boucle des reliques allumée (« Phase 1 » à « Phase 4 »). Leur
sauvegarde va dans un dossier temporaire : la vraie partie n'est jamais touchée.

**Éditeur fermé** — tout ce qui passe en batch :

```sh
outils/unity.sh tests EditMode                 # noyau, simulateur, jeu, parité, canon
outils/unity.sh tests EditMode PariteTests     # un filtre
outils/unity.sh tests PlayMode                 # la mare se joue
outils/unity.sh methode IdlePond.Editeur.GenerateurDeScenes.Generer
outils/unity.sh methode IdlePond.Editeur.GenerateurDeSprites.Generer   # les sprites provisoires
outils/unity.sh captures                                              # les PNG de contrôle dans Logs/captures/ (dont portrait-surface.png et portrait-mue.png)
outils/unity.sh build webgl                                           # prototype navigateur → Build/webgl/
outils/unity.sh build windows                                         # prototype PC → Build/windows/IdlePond.exe
outils/unity.sh build android                                         # APK → Build/android/ (module Android requis)
```

**Tester le prototype sur téléphone** (sans module Android) : `outils/unity.sh build webgl`,
puis `python outils/servir.py`, et ouvrir l'adresse qu'il affiche (`http://<IP du PC>:8080`)
dans le navigateur du téléphone, sur le même Wi-Fi. Le gabarit
`Assets/WebGLTemplates/IdlePond/` met la toile plein écran ; la save vit dans le stockage du
navigateur (IndexedDB) et survit au rechargement. « Ajouter à l'écran d'accueil » l'ouvre
sans barre d'adresse. Un build modifie au passage `DefaultVolumeProfile.asset`,
`PipelineIdlePond.asset` et `UniversalRenderPipelineGlobalSettings.asset` (préfiltrage URP
recalculé) : à ne pas versionner, `git checkout --` les remet.

**Mesurer une vraie partie** (2026-12-02) : le jeu tient un journal (`journal.jsonl`, à côté de
la save : sessions, absences, achats, succès, lieux, mare pleine, renaissances, une ligne par
minute). Réglages ▸ Jeu ▸ **Envoyer le relevé** l'envoie au PC qui sert le jeu
(`outils/servir.py` le range dans `Logs/releves/`), ou le télécharge sur l'appareil si le PC ne
répond pas. `python outils/lire_releve.py` résume le plus récent (`--csv` pour les minutes) ;
`python -m unittest outils/test_releve.py` teste le lecteur.

Menus de l'éditeur : « IdlePond ▸ Générer les scènes », « Générer les sprites
provisoires », « Parité ▸ Régénérer les références » (changement voulu seulement).

Les scènes (`Assets/IdlePond/Scenes/`) sont **produites par le générateur**,
menu « IdlePond ▸ Générer les scènes », et versionnées telles quelles. On ne les
retouche jamais à la main : on modifie `GenerateurDeScenes.cs` et on relance.

**Validation automatique** (2026-12-09, `docs/CI.md`) : le workflow `.github/workflows/tests.yml`
teste le gabarit WebGL sur un runner GitHub et, sur un runner auto-hébergé du PC qui a Unity,
compile et lance EditMode (à chaque push), PlayMode et les captures (sur `main` ou à la demande),
avec un rapport par commit (`outils/rapport_ci.py`). Sans ce runner, tout se lance en local :
`outils/unity.sh tests EditMode|PlayMode`. Les tests purs (462, parité comprise) tournent aussi
sans Unity : `dotnet test outils/dotnet/IdlePond.Pur.csproj` (SDK .NET 8).

**Prototype en ligne** : le WebGL se construit sur le PC (Unity en batch) et part sur
Vercel en une commande, `outils/publier-webgl.sh` — voir `docs/PUBLIER.md`. `vercel.json`, à
la racine, empêche Vercel de construire lui-même à chaque push : il ne reçoit que des builds
déjà faits.

## Découpage

```
Assets/IdlePond/
├── Noyau/        PUR (asmdef sans moteur). Reducteur.Tick(etat, dt) -> etat.
│                 Decimal (break_infinity porté), PRNG, données, constantes.
├── Simulateur/   Éditeur seulement. Réutilise le noyau tel quel.
├── Jeu/          Le monde impur : Partie, Persistance, Horloge, HorsLigne,
│                 Boucle, Amorce ; Scene/ (VueDeScene pure, SceneDeLaMare) ;
│                 UI/ (UI Toolkit : Mare.uxml, un contrôleur par panneau).
├── Atelier/      Les bacs à sable — éditeur seulement (contrainte UNITY_EDITOR).
├── Editeur/      Générateurs : scènes, sprites provisoires, catalogue d'art.
├── Scenes/       Demarrage.unity, Mare.unity, Ateliers/ — générées.
├── Art/          Sprites provisoires générés, remplaçables fichier par fichier.
├── Tests/        EditMode. Reference/ : les parties figées que PariteTests et
│                 PariteHorsLigneTests rejouent — produites par le C# depuis le
│                 2026-10-07 (GenerateurDeReferences), par le TypeScript avant.
└── TestsDeJeu/   PlayMode.
```

## Le contrat

Le document de référence est le **prompt de lancement v1.0** (Tier 2). Il n'est
pas dans le dépôt ; il est à relire avant chaque session de build. Ses règles se
vérifient par des tests :

1. `Noyau/` est pur : aucune horloge, aucun `System.Random`, aucun `UnityEngine`,
   aucun champ statique modifiable (`ArchitectureTests`, et l'asmdef).
2. Toute mécanique du cœur se calcule en **un seul pas** pour `dt = 8 h`
   (`EquivalenceDePasTests`).
3. La technique baisse les **coûts** et automatise ; l'amélioration de renaissance monte la
   **production**, et c'est la seule chose qu'elle fait. Aucun nœud, **aucun
   succès** ne franchit cette ligne (`CanonTests`). Une exception, voulue le 2026-10-10 :
   un **bonus de lieu** (payé en mana, perdu à la renaissance) monte la production des
   espèces de *son* lieu, et d'aucune autre ; depuis le 2026-12-27, il ne fait que cela, et un
   succès ne porte plus aucun chiffre. Une seconde, voulue le 2026-11-13 :
   l'amélioration **de séjour** ne monte pas la production, elle raccourcit le temps que met
   la contenance à monter, sur dix rangs au plus.
4. Cent individus d'une espèce valent **×16**, jamais ×1024 — `D = 2.31` est
   calibré contre cette lecture (`SeuilsTests`).
5. Le plafond ne monte **que** par séjour prolongé en mana dense : le ×47,1 par
   renaissance émerge de `A∞` et `τ₀`, il n'est écrit nulle part
   (`ContenanceTests`).
6. Aucun paramètre « à mesurer » n'est inventé : il est une constante nommée,
   commentée `// [P] graine`, dans `Noyau/Constantes.cs` — un seul endroit.
7. **Parité** : les parties de référence se rejouent à 1e-9 près. Elles venaient
   du TypeScript ; depuis le 2026-10-07 (le Gour), elles sont régénérées depuis le
   C#. Une parité rouge ne se corrige ni en relâchant la tolérance, ni en
   régénérant par réflexe : on cherche l'écart, et on ne régénère que pour un
   changement voulu, consigné dans `docs/RESULTATS.md`.
8. **Sauvegarde** : rien d'autre que le jeu n'écrit dans `persistentDataPath`. Les
   ateliers et les tests qui font vivre une `Boucle` redirigent leur sauvegarde
   (`ServicesDePartie.RedirigerLaSauvegarde`).

Le lexique du Codex §5 s'applique **au code, aux identifiants et à l'écran** ;
`LexiqueTests` et `CanonTests` balaient le noyau, le jeu, les `.uxml`, les `.uss`
et `Textes.cs` contre les mots morts et les mots interdits à l'écran.

## Documents à la racine

`Game design.pdf` et `ZONES ET BIOMES v4.docx` sont des sources anciennes. Les
notes de l'ancien projet (gemmes, perles, zones) sont dans
`docs/archive/ancien-projet/` et **ne font plus autorité**.
