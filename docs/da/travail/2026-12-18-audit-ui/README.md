# Audit de l'interface — 18 décembre 2026

Page complète : `index.html` (ouvrir dans un navigateur), avec 16 captures WebGL du build `a40da05`
(PC 1920×1080 et téléphone portrait, partie neuve et partie de recette `aven-echos`).

**Constat.** L'interface est dessinée une fois pour un téléphone portrait (référence UI Toolkit
1080×1920, *Scale With Screen Size*, mélange 0,5) puis agrandie sur PC sans largeur maximale :
boutons de 950 px, jauge de 1 630 px, une seule tribu visible dans Mare au téléphone.

**Sept problèmes**, du plus grave au plus léger : pas de mise en page PC ; pastilles qui se
chevauchent sur la scène ; densité trop faible pour un incrémental ; une interface qui ne parle
pas pixel art ; des états cassés (texte blanc sur blanc au survol, focus après clic, barre de
défilement, pastille coupée) ; un HUD trop bavard ; pas d'échelle typographique.

**Roadmap.** Phase 0 maquettes validées → 1 échelle et grille → 2 système de composants →
3 HUD et scène → 4 panneaux → 5 écrans pleins et ressenti. Captures avant/après aux quatre
formats et suites Unity vertes à chaque phase ; rien sur l'économie ni le noyau.

**À décider par l'auteur** : cadre pixel ou plat ; fonte pixel pour titres et solde (modifie
UI-UX-V2 §7) ; panneau PC fixe ou volet.

**Avancement.** Phases 1, 3 et 4 (Mare) : PR #230 et #231. Phase 2 (19 déc.) : jetons
d'espacement, de rayon et de tailles pixel dans `Theme.uss` ; six états, chaque pseudo-classe
ayant sa classe jumelle (`.etat-survol`, `.etat-enfonce`, `.etat-focus`), vérifié par un test ;
planche « Six états » et « Cadres pixel » (`phase2-composants-*.webp`, normal et contraste).
La planche a révélé trois défauts, corrigés : bouton du Souffle turquoise quand on l'enfonce,
son focus invisible, survol de la colonne et du dock invisible. Phase 4, Héros (19 déc.) : en-tête court, portrait sur l'abysse, tuiles sombres en police
pixel, sections à plat, « Grandir » en ligne d'achat (`phase4-*.webp`). Onglets fins (19 déc.) : fond de surface,
choisi plein, turquoise dans le panneau Mare (`phase4-onglets-*.webp`). L'œuf (19 déc.) : sans maquette,
il reprend le panneau Héros — titre pixel en or, œuf sur l'abysse, tuiles sombres ; les
améliorations du Souffle en lignes d'achat, bouton compact à droite (`phase4-oeuf-*.webp`, avant :
`phase4-oeuf-avant-*`). Le Carnet (21 déc.), sans maquette, reprend à son tour le panneau Héros : rayons en tuiles
sombres, dernier chapitre en tête et son titre en police pixel, ce qui est nouveau dans le cadre
d'or (`phase4-carnet-*.webp`). Phase 5, accueil et pause (19 déc.) : voile
d'abysse plus dense, titre pixel ombré, un seul menu dans le cadre de terre — la partie sur
l'abysse (point, lieu, « ta partie · il y a … », mana en police pixel), « Continuer », Réglages et
Sauvegarde côte à côte ; la pause reprend ce menu, gestes secondaires par paires, réglages rapides
à côté en paysage au doigt (`phase5-*.webp` ; avant : `pc-accueil.webp`, `pc-pause.webp`). Retour
d'absence (21 déc.) : sans maquette, il reprend le menu de l'accueil — durée et gain sur l'abysse,
le gain en police pixel, « Reprendre » en bouton principal ; centré, 900 px au plus, il ne s'étire
plus sur 1 600 px au PC ni ne passe sous le lieu ; en paysage au doigt, « Creuser plus bas » ne
passe plus par-dessus « Reprendre » (`phase5-*-retour*.webp` ; avant : `phase5-retour-avant-*`).
Ressenti (21 déc.) : le prix payé s'envole de tout bouton d'achat — « −15 » en police pixel, qui monte
et s'efface en 0,6 s, sur place en mouvement réduit (`phase5-telephone-achat.webp`) ; les panneaux
glissent déjà en 0,26 s et le mouvement réduit les fige. L'envol part au clic, avec le son `ui-achat`. La phase 5 est faite ; reste la recette sur appareils.
Explorer et la coupe (Codex) sont arrivés avec la PR #221, fusionnée le 21 déc.
Fenêtres de PC (21 déc., #135) : captures à 1366 × 768, 1280 × 720, 1024 × 768 et 2560 × 1440
(`fenetres-*.webp`). Elles ont montré que le bloc caméra ne lisait jamais sa largeur voulue
(`--largeur-commandes` posé sur `.racine`, invisible pour `customStyle`) : il prenait la largeur
de son contenu, et à 1366 sa barre de défilement cachait « Le lieu ». Le jeton est posé sur
`.visite` ; un test PlayMode le garde.


**Codex, 21 décembre.** PR #221 adaptée à la refonte ; sélecteur territorial commun et tests
préservés. Commandes caméra regroupées dans un bloc pixel défilable, placé selon la scène
visible et les informations en flux. [Détail](../../../REFONTE-MARE-EXPLORER.md).
[Composition Explorer](../2026-12-21-explorer/LISEZMOI.md) validée par l’auteur le 21 décembre
et intégrée : sections à plat, tuiles sombres, action compacte et miniature repliée sur téléphone.
[Validation du panneau intégré restant à faire](../../../EXPLORER-REFONTE.md).
Captures HTML aux quatre formats produites pour revue ; **captures Unity avant/après et essais
sur appareils non exécutés**, à réaliser avec `outils/unity.sh captures`.

Panneau Mare refait (21 déc., test de l'auteur) : sélecteur ×1/×5/×10/Max en tête de l'onglet
Tribus, une ligne compacte et un bouton par tribu (icône du lieu, jauge « niveau / seuil », détail
au toucher du nom) ; une seule liste de tribus et une seule d'améliorations, tous lieux ; l'effet
d'abord, 24 nouveaux noms. Design : `docs/superpowers/specs/2026-12-21-panneau-mare-design.md` ;
captures `mare-refait-*.webp`.
