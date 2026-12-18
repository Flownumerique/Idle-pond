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
