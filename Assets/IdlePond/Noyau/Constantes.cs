using System;
using System.Collections.Generic;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — tous les paramètres, un seul endroit (§5.3).
    ///
    /// Trois sections, et elles ne se mélangent pas :
    ///   §13.1 FIXÉS    — décision de canon. Ne pas toucher sans en ouvrir une.
    ///   §13.2 DÉRIVÉS  — recalculés ici, jamais saisis à la main.
    ///   §13.3 GRAINES  — marqués « à mesurer ». Une graine n'est pas une valeur :
    ///                    elle est là pour être réfutée par le simulateur ou la
    ///                    télémétrie, et tout code qui la traite comme fixée est
    ///                    en faute.
    ///
    /// Règle du §2.3 : aucune décision de canon n'est prise dans le code. Une valeur
    /// manquante devient une constante nommée et commentée, jamais un nombre magique.
    /// </summary>
    public static class Constantes
    {
        /* ═══ §13.1 — FIXÉS ═════════════════════════════════════════════════════════ */

        /// `g` — coût de palier. Chaque palier coûte ×2.4 le précédent.
        public const double G_COUT_PALIER = 2.4;

        /// Coût de niveau, achat répétable.
        public const double RATIO_COUT_NIVEAU = 1.15;

        /// <summary>
        /// Seuils, et leur MULTIPLICATEUR CUMULÉ — amendement v1.1 §2.C.
        ///
        /// La colonne est le multiplicateur cumulé LU AU SEUIL : chaque seuil double, et
        /// le total à 100 individus vaut ×16, jamais ×1024. Toute lecture « ×4
        /// supplémentaire » est fausse, et `D = 2.31` a été calibré contre celle-ci.
        ///
        /// Les seuils portent sur le NIVEAU depuis le noyau v1.0 §1.3. Il n'y a plus de
        /// population qui converge : le seuil tombe à l'instant où le niveau est payé,
        /// et le multiplicateur se reperd à la renaissance avec le niveau lui-même.
        /// </summary>
        public static readonly IReadOnlyList<SeuilDeJalon> SEUILS_DE_JALON = new[]
        {
            new SeuilDeJalon(10, 2), new SeuilDeJalon(25, 4), new SeuilDeJalon(50, 8), new SeuilDeJalon(100, 16),
        };

        /// <summary>
        /// Niveau au-delà duquel une espèce pose un drapeau PERMANENT (§2.C).
        ///
        /// L'unique exception à « le multiplicateur de seuil se reperd à la renaissance » :
        /// avoir déjà porté une espèce au niveau cent accorde un bonus définitif,
        /// conservé à la renaissance. C'est un drapeau par espèce, distinct du
        /// multiplicateur de seuil, et il ne se repose jamais.
        /// </summary>
        public const int SEUIL_DU_DRAPEAU_PERMANENT = 100;

        /// Une espèce apparaît tous les N paliers, à partir du premier de son assise.
        public const int ESPECE_TOUS_LES_N_PALIERS = 3;

        /// <summary>
        /// Débit de base d'une espèce, rapporté à celui de la précédente.
        ///
        /// « Chaque espèce nouvelle a un débit de base égal à la somme de toutes les
        /// précédentes : elle double donc l'assiette additive à niveaux égaux. » C'est
        /// la valeur du harnais qui a produit `RESULTATS.md` ; à elle seule elle ne
        /// porte PAS `D`, et c'est voulu — le reste vient de `multiplicateurDePalier`.
        /// </summary>
        public const double DEBIT_RATIO_ESPECE = 2;

        /// 62 paliers, distribution plate.
        public const int NOMBRE_DE_PALIERS = 62;

        /// Six assises. Chacune son type de mana, ses assets complets.
        public const int NOMBRE_D_ASSISES = 6;

        /// ~4,4 paliers par cycle.
        public const double PALIERS_PAR_CYCLE_VISE = 4.4;

        /// <summary>
        /// Nombre de renaissances que l'AXE DE PROFONDEUR porte — ce n'est pas la longueur
        /// du jeu, c'est la longueur de la descente.
        ///
        /// Mesuré le 2026-09-16 sous la loi de contenance v1.3, politique par défaut,
        /// graine 1 : le héros gagne 10 paliers au premier cycle puis 4 à 5 par cycle,
        /// et le fond des 62 paliers tombe au CYCLE 13. Le quatorzième n'ouvre plus
        /// rien : c'est la moisson, la vie qui convertit en Souffle et en densité la
        /// profondeur que la treizième a atteinte. D'où 14.
        ///
        /// | cycle |  1 |  2 |  5 | 10 | 13 | 14 |
        /// |-------|----|----|----|----|----|----|
        /// | paliers | 10 | 15 | 28 | 50 | 62 | 62 |
        /// | durée | 3,12 h | 3,48 h | 4,50 h | 6,95 h | 8,88 h | 8,90 h |
        ///
        /// Total : ~82 h de jeu actif sous le joueur optimal.
        ///
        /// La valeur a été 15 (nombre de CHAPITRES du récit, confondu avec les
        /// renaissances), puis 45 (décision de durée du spec §3, prise avant qu'on mesure
        /// ce que le monde peut nourrir). 45 était un chiffre qui mentait dans toutes
        /// les mesures : le monde est épuisé trois fois plus tôt, et les 31 cycles
        /// restants ne voyaient plus rien s'ouvrir.
        ///
        /// Passé la treizième, la partie continue — mais sur d'AUTRES axes que la
        /// profondeur : le Souffle et l'arbre de technique (phases 4 et 5). C'est ce que
        /// cette constante ne dit pas, et ne doit pas dire.
        /// </summary>
        public const int NOMBRE_DE_RENAISSANCES_VISE = 14;

        /// ~21 espèces de base + ~6 divergences.
        public const int NOMBRE_D_ESPECES_DE_BASE = 21;
        public const int NOMBRE_DE_DIVERGENCES = 6;

        /// Plafond hors ligne : 6 h au départ, 24 h par la branche Entretien.
        public const double CAP_HORS_LIGNE_HEURES_INITIAL = 6;
        public const double CAP_HORS_LIGNE_HEURES_MAXIMUM = 24;

        /// Coûts par nœud, identiques dans toutes les branches.
        public static readonly IReadOnlyList<int> COUTS_DE_NOEUD = new[] { 5, 12, 25, 45, 80 };

        /// §13.4 — cibles de courbe fixées.
        public const double DUREE_DU_CYCLE_1_HEURES = 3;
        public const double CROISSANCE_PAR_CYCLE_VISEE = 1.18;

        /* ═══ §13.2 — DÉRIVÉS ═══════════════════════════════════════════════════════ */

        /// <summary>
        /// `g/D` = croissance_par_cycle ^ (1 / paliers_par_cycle).
        /// Un écart de 4 %, et il produit toute la forme de la courbe (§6.3).
        /// </summary>
        public static readonly double RAPPORT_G_SUR_D = Math.Pow(CROISSANCE_PAR_CYCLE_VISEE, 1 / PALIERS_PAR_CYCLE_VISE);

        /// <summary>
        /// `D` — production totale d'un palier, rapportée au palier précédent.
        /// Se mesure sur le palier entier, jamais par espèce : sinon le nombre
        /// d'espèces par palier fait dériver le ratio sans que personne ne le voie.
        /// </summary>
        public static readonly double D_PRODUCTION_PAR_PALIER = G_COUT_PALIER / RAPPORT_G_SUR_D;

        /// <summary>
        /// `m_p` — multiplicateur global accordé par chaque palier ouvert.
        ///
        /// Sur les trois paliers qui séparent deux espèces, la production totale doit
        /// être multipliée par `D³`, faute de quoi le rapport `g/D` — donc toute la
        /// forme de la courbe — cesse de tenir. L'espèce nouvelle apporte
        /// `DEBIT_RATIO_ESPECE` ; les paliers apportent le reste. Donc
        /// `m_p³ × ratio = D³`.
        ///
        /// Sans ce terme, la production croîtrait en `D_RATIO^(1/3)` par palier — 1.26
        /// — pendant que le coût croît en `g` — 2.4. L'écart se compose : le cycle 8
        /// demanderait déjà des milliers d'heures. C'est la seule façon de garder les
        /// deux tiers de paliers qui ne portent aucune espèce du bon côté du calibrage.
        /// </summary>
        public static double MultiplicateurDePalier()
        {
            var parPalier = Math.Pow(
                Math.Pow(D_PRODUCTION_PAR_PALIER, ESPECE_TOUS_LES_N_PALIERS) / DEBIT_RATIO_ESPECE,
                1.0 / ESPECE_TOUS_LES_N_PALIERS);
            // Spec 2026-09-17 [D3] : le héros grandit d'un niveau par palier sous le
            // joueur optimal, et chaque niveau multiplie tout par (1 + b). Cette part
            // sort du multiplicateur de profondeur pour que `D` par palier ne bouge pas.
            return parPalier / (1 + BONUS_PAR_NIVEAU_DU_HEROS);
        }

        /// <summary>
        /// Contenance par renaissance : `g ^ paliers_par_cycle` = ×47,1.
        ///
        /// Dérivé, et atteint VIA l'acquis de séjour — jamais écrit dans le code de
        /// la renaissance. C'est la cible que le test de contenance vérifie à 2 % près.
        /// </summary>
        public static readonly double CONTENANCE_PAR_RENAISSANCE = Math.Pow(G_COUT_PALIER, PALIERS_PAR_CYCLE_VISE);

        /* ═══ §13.3 — GRAINES, À MESURER. NE JAMAIS TRAITER COMME FIXÉES ════════════ */

        /// [P] graine — `α`, gain de densité. Mesuré en v0.3, conjointement avec `θ`.
        public const double ALPHA_GAIN_DE_DENSITE = 0.6;

        /// <summary>
        /// `θ` — part du besoin que la densité compense. Borne dure [0, 1].
        /// Amendement v1.1 §2.A. C'est le seul bouton qui agisse sur la FORME de la
        /// courbe ; `D` agit sur son niveau.
        ///
        /// [P] graine — mesuré en v0.3, conjointement avec `α`.
        /// </summary>
        public const double THETA_PART_COMPENSEE = 0.8;

        /// <summary>
        /// Exposant du multiplicateur de densité — DÉRIVÉ, jamais saisi.
        ///
        /// La chaîne, à ne pas perdre de vue en le lisant :
        ///   1. à chaque renaissance, la production de pointe est multipliée par
        ///      `g^paliers_gagnés` ;
        ///   2. le gain de densité vaut `pointe^α`, donc la densité est multipliée par
        ///      `g^(paliers × α)` ;
        ///   3. pour que le multiplicateur de densité suive EXACTEMENT le besoin
        ///      (`g^paliers`), l'exposant doit valoir `1/α` ;
        ///   4. `θ` est la fraction de ce besoin qu'on choisit de compenser.
        ///
        /// θ = 1 → compensation exacte, cycles plats.
        /// θ = 0 → aucune compensation, les cycles s'allongent sans fin.
        /// </summary>
        public static double DensiteExposant() => THETA_PART_COMPENSEE / ALPHA_GAIN_DE_DENSITE;

        /// <summary>
        /// `d₀` — densité de référence du multiplicateur de densité, forme
        /// `(1 + densité / d₀) ^ (θ/α)` (contraintes globales du plan).
        ///
        /// [P] graine — seed neutre à 1, à résoudre quand les nombres seront calibrés.
        /// </summary>
        public const double DENSITE_DE_REFERENCE = 1;

        /// <summary>
        /// [P] graine — bonus global accordé par espèce ayant déjà atteint le niveau
        /// cent. Définitif, conservé à la renaissance. Mesuré en v0.3.
        ///
        /// [P] — le §2.C dit « +3 % de production globale » par espèce sans dire si
        /// plusieurs espèces s'additionnent ou se composent. L'addition est retenue :
        /// elle ne compose pas, donc elle ne peut pas surprendre à vingt et une espèces.
        /// </summary>
        public const double BONUS_GLOBAL_A_CENT_INDIVIDUS = 0.03;

        /* ─── L'axe héros — spec 2026-09-17 §3.1 ────────────────────────────────────
         * Le quatrième achat en mana. Le héros grandit pendant la vie ; son niveau se
         * reperd à la renaissance, comme les galeries. Ce qu'il apporte est un
         * multiplicateur global nommé (`multiplicateur_heros`), et sa part de `D` est
         * retirée au multiplicateur de profondeur — voir `MultiplicateurDePalier`.
         */

        /// Le héros sort de l'œuf au niveau 1. Pas une graine : le niveau 0 n'existe pas.
        public const int NIVEAU_DU_HEROS_AU_DEPART = 1;

        /// <summary>
        /// [P] graine — ce que chaque niveau du héros ajoute à TOUTE la production.
        /// `(1 + b) ^ (niveau − 1)`. À 0,15, un niveau par palier vaut un sixième de la
        /// croissance par palier ; le reste vient de la profondeur. À mesurer.
        /// </summary>
        public const double BONUS_PAR_NIVEAU_DU_HEROS = 0.15;

        /// <summary>
        /// [P] graine — coût de croissance, en fraction du coût du palier de même rang :
        /// `coût(niveau n → n+1) = COUT_CREUSER_AU_PALIER_1 × ratio × g^(n − 1)`.
        ///
        /// Borné par le bas : le premier niveau (60 × 1,75 = 105) DOIT coûter plus que la
        /// charge de l'œuf (36), sinon le joueur naïf grandit avant de convaincre le
        /// vairon et le plancher de cadence tombe. `tests/heros.test.ts` le vérifie.
        /// Si le plancher tombe quand même, monter par pas de 0,25 et consigner.
        ///
        /// MESURÉ — tâche A5, 2026-09-17. Après avoir câblé `grandir` dans le joueur
        /// headless (`tests/joueur.ts`), le trou du plancher de cadence s'est déplacé :
        /// le premier niveau du héros (75 de mana à 1,25) devenait le candidat le moins
        /// cher, et le joueur s'y détournait avant `acte-deuxieme-niveau`, allongeant le
        /// trou au lieu de le fermer — contre-intuitif, mais mesuré :
        ///
        /// | ratio | coût niv. 1 | trou mesuré                          |
        /// |-------|-------------|---------------------------------------|
        /// | 0,75  | 45          | 5,9 min avant acte-premier-creusement |
        /// | 1,00  | 60          | 5,6 min avant acte-deuxieme-niveau    |
        /// | 1,25  | 75          | 6,2 min avant acte-deuxieme-niveau    |
        /// | 1,50  | 90          | 6,8 min avant acte-deuxieme-niveau    |
        /// | 1,75  | 105         | AUCUN — le niveau 1 du héros (105)    |
        /// |       |             | dépasse alors le niveau 2 du vairon   |
        /// |       |             | (≈101,43), donc le joueur achète ce   |
        /// |       |             | dernier directement, sans détour      |
        ///
        /// Retenu à 1,75 — première valeur qui ferme le trou, sans dépasser. Le second
        /// test de ce fichier (`it.fails` PARQUÉ, silence de fin) reste flipped à
        /// cette valeur, et c'est attendu et hors scope de ce plan — voir ruling du
        /// contrôleur, tâche A5 ; il ne se ferme qu'à une future tâche 13, hors GDD.
        /// </summary>
        public const double RATIO_COUT_DE_CROISSANCE = 1.75;

        /* ─── Les améliorations — noyau v1.0 §4, spec 2026-09-17 §3.2 ────────────────
         * L'écran d'améliorations permanentes du jeu, payé en Souffle. Toutes ces valeurs
         * sont des graines : le premier cycle rapporte ~5 Souffle, le deuxième ~1 600, et
         * c'est contre cette échelle qu'elles seront réfutées.
         */

        /// [P] graine — une ciblée multiplie son espèce par `(1 + c)` à chaque rang.
        public const double AMELIORATION_CIBLEE_PAR_RANG = 0.5;

        /// <summary>
        /// [P] graine — la globale multiplie le débit de base de CHAQUE espèce par
        /// `1 + k × rang` : +5 % par rang, partout (#165 Q2, 2026-12-14). Avant, elle ajoutait
        /// `k × rang` mana/s : +25 % au vairon, plus rien de visible à la dixième espèce.
        /// </summary>
        public const double AMELIORATION_GLOBALE_PAR_RANG = 0.05;

        /// [P] graine — coût du premier rang, en Souffle.
        public const double SOUFFLE_COUT_D_AMELIORATION_CIBLEE = 3;
        public const double SOUFFLE_COUT_D_AMELIORATION_GLOBALE = 2;

        /// <summary>
        /// [P] graine — chaque rang coûte ce facteur de plus que le précédent.
        ///
        /// MESURÉ — tâche B4. Faire monter ce ratio par pas de +2 depuis la graine (4)
        /// ne fait que ralentir, sans jamais borner, le total de rangs d'amélioration
        /// achetés par la politique simulée optimale d'ici le cycle 5 :
        ///
        /// | ratio | rangs achetés (cycle 5) |
        /// |-------|--------------------------|
        /// | 4     | 684                      |
        /// | 6     | 511                      |
        /// | 8     | 435                      |
        /// | 10    | 391                      |
        /// | 12    | 357                      |
        ///
        /// Décroissant, mais ne converge vers aucune cible raisonnable. Aucune valeur
        /// plausible de ce ratio ne peut vraiment plafonner le total sans rendre la
        /// première amélioration impayable au cycle 1 — exigence dure et séparée : la
        /// première amélioration doit rester payable dès la première renaissance.
        ///
        /// Le vrai levier, si ce point revient : la politique de dépense gloutonne du
        /// SIMULATEUR (`Simulateur.AcheterAuMieux`, `src/simulateur/simulateur.ts`), pas ce facteur
        /// de coût — changer la politique est une décision de design plus large,
        /// volontairement laissée ouverte, non tentée ici.
        /// </summary>
        public const double RATIO_COUT_D_AMELIORATION = 4;

        /* ─── L'amélioration de séjour — 2026-11-13 ─────────────────────────────────
         * RESULTATS.md, Findings 6 et 7 : ni le Souffle ni les bonus ne changent la durée
         * d'une vie, parce qu'elle est celle de l'acquis de séjour, qui ne dépend que du
         * temps. Cette amélioration est le seul achat qui touche ce temps : chaque rang
         * multiplie `τ` par `(1 − part)`. Elle est BORNÉE en rangs — un `τ` qui pourrait
         * tendre vers zéro referait de la contenance un forfait (amendement du 2026-09-11).
         */

        /// [P] graine — part du temps de séjour retirée par rang. Dix rangs : `τ × 0,35`.
        public const double AMELIORATION_DE_SEJOUR_PAR_RANG = 0.1;

        /// [P] graine — le dernier rang. Au-delà, le noyau refuse l'achat.
        public const int RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR = 10;

        /// [P] graine — coût du premier rang, en Souffle. La première vie en rapporte ~5.
        public const double SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR = 5;

        /// <summary>
        /// [P] graine — chaque rang coûte ce facteur de plus que le précédent. Bien plus
        /// raide que les autres : le Souffle gagné est multiplié par plusieurs milliers
        /// d'une vie à la suivante, et dix rangs doivent s'étaler sur la descente au lieu
        /// de tomber tous à la troisième vie.
        ///
        /// MESURÉ le 2026-11-13 (`MesurePolitiquesDAmeliorationTests`, RESULTATS.md
        /// Finding 8), quinze cycles, politique « le séjour d'abord » :
        ///
        /// | ratio   | cycle 5 | cycle 10 | cycle 15 | jeu actif |
        /// |---------|---------|----------|----------|-----------|
        /// | (sans)  | 4,5 h   | 7,0 h    | 8,9 h    | 90,9 h    |
        /// | 1 000   | 2,7 h   | 2,4 h    | 3,1 h    | 40,7 h    |
        /// | 100 000 | 3,3 h   | 2,4 h    | 3,1 h    | 44,8 h    |
        ///
        /// Le ratio ne déplace que le moment où les rangs tombent ; la durée totale tient
        /// à la part par rang et au rang maximal.
        ///
        /// ×100 depuis le 2026-12-14 (#165 Q1 ; Finding 19) : les dix rangs à la vie 6 au lieu
        /// de la vie 9, l'effet senti dès la vie 3. ×10 les mettait tous à la vie 4 : le
        /// dernier rang n'était plus un horizon.
        /// </summary>
        public const double RATIO_COUT_D_AMELIORATION_DE_SEJOUR = 100;

        /// <summary>
        /// [P] graine — le séjour en absence est dégressif (décision de l'auteur, 2026-11-27,
        /// RESULTATS.md Finding 12) : les premières heures comptent pour une part de leur
        /// durée, les suivantes pour moins. `PARTS_DU_SEJOUR_EN_ABSENCE[i]` vaut à partir de
        /// `BORNES_DU_SEJOUR_EN_ABSENCE_HEURES[i]` heures d'absence. Une heure vaut 30 min de
        /// séjour, une nuit de 8 h en vaut 2 h 30, une journée 4 h 06 : on revient toujours avec
        /// du progrès, et être là reste le plus rentable. À 0 (règle du 2026-11-15), l'absence
        /// ne valait que quelques minutes de production ; à 1 (avant), une vie entière se
        /// finissait pendant une absence.
        /// </summary>
        public static readonly IReadOnlyList<double> BORNES_DU_SEJOUR_EN_ABSENCE_HEURES = new[] { 0.0, 2.0, 8.0 };

        /// [P] graine — voir `BORNES_DU_SEJOUR_EN_ABSENCE_HEURES`.
        public static readonly IReadOnlyList<double> PARTS_DU_SEJOUR_EN_ABSENCE = new[] { 0.5, 0.25, 0.1 };

        /* ─── Graines d'échelle économique ──────────────────────────────────────────
         * Le prompt de lancement fixe les RATIOS (g, D, ×1.15) mais aucune échelle
         * absolue. Ces graines fixent l'origine des trois courbes géométriques ; elles
         * ne changent aucune forme et seront réfutées par le calibreur.
         */

        /// <summary>
        /// [P] graine — débit de base de la PREMIÈRE espèce, mana/s par niveau.
        ///
        /// Recalé au jalon v0.2, et pas par goût : à 1 mana/s, tout coûtait moins que
        /// quelques secondes de production et le premier cycle se figeait au bout de dix
        /// minutes, faute d'avoir quoi que ce soit à acheter. Le plancher de cadence du
        /// §8.4 est ce qui l'a fait apparaître. À remesurer en v0.3.
        /// </summary>
        public const double TAUX_BASE_AU_PALIER_0 = 0.2;

        /// [P] graine — coût de creusement du palier 1. Croît ensuite en g^index.
        public const double COUT_CREUSER_AU_PALIER_1 = 60;

        /// <summary>
        /// [P] graine — ancre d'échelle du coût de niveau, au rang d'espèce 0.
        ///
        /// Remplace `COUT_DEBLOCAGE_AU_PALIER_0` et `COUT_DE_PLACE_AU_PALIER_0`, qui
        /// chiffraient la conviction d'un banc et sa première place. Le déblocage n'a
        /// plus d'ancre à lui — il est une fraction du coût de son palier, voir
        /// `COUT_DEBLOCAGE_RATIO` — et c'est le NIVEAU qui porte l'échelle.
        ///
        /// Recalé au 2026-09-09 contre le plancher de cadence du §8.4, comme
        /// `TAUX_BASE_AU_PALIER_0` l'avait été au jalon v0.2, et il est encadré des deux
        /// côtés :
        ///
        ///   trop bas  — la Noue s'épuise en sept minutes et la première demi-heure
        ///               finit sur vingt minutes de silence ;
        ///   trop haut — le deuxième achat de la partie tombe au-delà de la cinquième
        ///               minute, et la cadence du §8.4 est trouée dès le début.
        ///
        /// La fenêtre mesurée est étroite : au-delà de ≈95, l'intervalle entre le
        /// premier creusement et le deuxième cran dépasse les 300 s. Le harnais de
        /// `RESULTATS.md` porte l'équivalent de 500 s de débit là où on en met 450 ;
        /// l'écart est celui d'une échelle absolue, pas d'une forme. À remesurer en v0.3.
        /// </summary>
        public const double COUT_DU_PREMIER_NIVEAU = 90;

        /// <summary>
        /// Ce que coûte de débloquer une espèce, en fraction du coût de son palier.
        ///
        /// Le déblocage suit le palier plutôt qu'une échelle à lui : c'est le palier qui
        /// dit à quelle profondeur l'espèce vit, et donc ce qu'il en coûte de l'y
        /// atteindre.
        /// </summary>
        public const double COUT_DEBLOCAGE_RATIO = 0.6;

        /// <summary>
        /// DÉRIVÉ — un niveau coûte autant que 450 s du débit de base de SON espèce.
        ///
        /// Écrit comme un rapport, et pas comme un montant, pour que le coût d'un niveau
        /// suive le débit de l'espèce qu'il monte : le temps de remboursement d'un
        /// niveau est alors le même pour la première espèce et pour la vingt et unième,
        /// et aucune ne devient un piège en profondeur. C'est ce qui remplace l'ancien
        /// `g^palier` du coût de place, dont le rôle est passé au multiplicateur de
        /// profondeur.
        /// </summary>
        public static readonly double COUT_NIVEAU_PAR_DEBIT = COUT_DU_PREMIER_NIVEAU / TAUX_BASE_AU_PALIER_0;

        /// Nombre de paliers ouverts au début d'un cycle. Le héros démarre dans la mare.
        public const int PALIERS_OUVERTS_AU_DEPART = 1;

        /// <summary>
        /// [P] graine — mana porté à la sortie de l'œuf.
        ///
        /// DEUX mécanismes tiennent l'amorçage, et ils ne sont PAS interchangeables —
        /// c'est une mesure de la tâche 9, pas une hypothèse :
        ///
        ///   `MANA_A_LA_SORTIE_DE_L_OEUF` (cette constante) tient §8.4 (premier succès
        ///   quasi immédiat) et §4.2 (aucun clic obligatoire). C'est une charge
        ///   UNIQUE, calée sur le coût du premier déblocage — « ni plus ni moins » —
        ///   qui bootstrappe puis cesse de compter : une fois dépensée, elle
        ///   n'influence plus jamais le rythme du jeu.
        ///
        ///   `DEBIT_AMBIANT`, plus bas, tient `RESULTATS.md` finding 3 — mais le
        ///   contenu réel de finding 3 est l'état DÉGÉNÉRÉ (production exactement
        ///   nulle, donc plus rien n'est jamais affordable après que la charge
        ///   ci-dessus a été dépensée), pas la vitesse du premier achat. Un débit
        ///   minuscule suffit à fermer ce trou-là ; il n'a jamais eu besoin d'être
        ///   grand.
        ///
        /// La tâche 9 a d'abord tenté de remplacer la charge par un débit
        /// suffisamment grand pour, À LUI SEUL, tenir §8.4. Mesuré et réfuté : un
        /// débit PERMANENT (ajouté à l'assiette à chaque tick, pour toujours, pas
        /// seulement au démarrage) assez grand pour financer le premier déblocage en
        /// moins de 120 s accélère aussi, en permanence, toute la suite de la partie
        /// — l'avance initiale se compose sur des dizaines d'achats dans une économie
        /// à paliers géométriques — et épuise le registre fini de succès de la Noue
        /// bien avant la trentième minute (voir le rapport de la tâche 9, mesures à
        /// l'appui : aucune marge testée entre 0.17× et 2× le plancher arithmétique ne
        /// satisfait simultanément « premier succès < 120 s » et « aucun trou > 5 min
        /// sur 30 min »). Une charge UNIQUE n'a pas ce défaut : elle ne pousse
        /// personne en avant après avoir été dépensée. D'où les deux mécanismes,
        /// délibérément, plutôt qu'un seul répondant à deux besoins différents.
        ///
        /// Calé sur le coût du premier déblocage, ni plus ni moins — c'est aussi ce
        /// qui permet à `tests/voix.test.ts:73` d'appeler `debloquer` avant tout
        /// tick : à `manaCourant` égal au coût pile, l'achat réussit sans qu'aucune
        /// seconde de jeu se soit écoulée.
        /// </summary>
        public static readonly double MANA_A_LA_SORTIE_DE_L_OEUF = COUT_CREUSER_AU_PALIER_1 * COUT_DEBLOCAGE_RATIO;

        /// <summary>
        /// [P] graine — débit AMBIANT, mana/s. L'eau donne un peu d'elle-même, sans espèce
        /// ni toucher. Jusqu'au 2026-11-14 c'était le débit propre du héros (`DEBIT_HEROS`),
        /// multiplié par son niveau ; la spec du toucher (2026-10-11) en a fait un ambiant
        /// FIXE, au même chiffre : ce que le héros capte, il le capte désormais quand on
        /// touche la mare (`BASE_DU_TOUCHER`).
        ///
        /// Ferme le TROU DÉGÉNÉRÉ de `RESULTATS.md` finding 3 : une fois la charge de
        /// `MANA_A_LA_SORTIE_DE_L_OEUF` dépensée, si plus aucune production
        /// n'existait, le mana resterait à zéro pour toujours et aucune espèce ne
        /// serait plus jamais débloquée. Un débit minuscule suffit à l'empêcher — il
        /// n'a jamais eu besoin d'être assez grand pour, À LUI SEUL, tenir le
        /// plancher de cadence du §8.4 : c'est le rôle de la charge ci-dessus. Voir
        /// son commentaire pour la mesure qui sépare les deux rôles.
        ///
        /// Le terme devient négligeable dès que la première espèce est montée de
        /// quelques niveaux (`AmorcageTests`). À remesurer, comme `TAUX_BASE_AU_PALIER_0`.
        /// </summary>
        public const double DEBIT_AMBIANT = 0.05;

        /// [P] graine — « La file » (arbre, Creusement) : les creux qu'on peut demander d'avance.
        /// Décidé le 2026-11-14 ; trois, pour que la file soulage sans creuser à la place du joueur.
        public const int CREUX_EN_ATTENTE_AU_PLUS = 3;

        /* ─── Toucher la mare — spec du 2026-10-11 ──────────────────────────────────
         * Le héros est actif : un toucher rapporte `BASE × niveau × multiplicateurs
         * globaux × multiplicateur du toucher`, plafonné par la contenance, et — spec du
         * 2026-11-14 — il fait avancer l'acquis de séjour. Mesuré (`RESULTATS.md`, Finding 10,
         * `MesureDuToucherTests`) : le mana du toucher ne règle que la première demi-heure de
         * la première vie ; c'est le séjour qui donne au toucher son rôle ensuite (47 h au
         * lieu de 92 h sur quinze vies, à deux touchers par seconde).
         */

        /// [P] graine — ce qu'un toucher rapporte au niveau 1, avant multiplicateurs. Le
        /// double de l'ancien débit du héros par seconde : quelques touchers valent une
        /// minute d'ambiant au départ, et rien dès que le vairon monte.
        public const double BASE_DU_TOUCHER = 0.1;

        /// Au plus ce nombre de touchers par seconde. La fenêtre glissante qui l'applique vit
        /// dans le jeu (`Partie.Toucher`) ; le simulateur s'y borne aussi (`Politique`).
        public const int TOUCHERS_PAR_SECONDE_AU_PLUS = 10;

        /// [P] graine — le séjour d'un toucher, en secondes (spec du 2026-11-14, « le toucher
        /// hâte le séjour »). À deux touchers par seconde, l'acquis monte ×1,5 ; à la borne,
        /// ×3,5. Il avance par la courbe du temps, donc il sature avec lui.
        public const double SECONDES_DE_SEJOUR_PAR_TOUCHER = 0.25;

        /// [P] graine — part ajoutée au séjour d'un toucher par rang de l'amélioration du
        /// toucher : `1 + part × rang`.
        public const double PART_DE_SEJOUR_PAR_RANG_DU_TOUCHER = 0.1;

        /// [P] graine — dernier rang de l'amélioration du toucher (2026-11-14). Sans borne, elle
        /// montait au rang 225 en quinze vies sans rien acheter (`RESULTATS.md`, Finding 10).
        public const int RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER = 10;

        /// [P] graine — part ajoutée à la valeur d'un toucher par rang de l'amélioration du
        /// toucher : `(1 + part) ^ rang`. Sans borne, comme la globale.
        public const double PART_PAR_RANG_DU_TOUCHER = 0.5;

        /// [P] graine — coût du premier rang de l'amélioration du toucher, en Souffle.
        public const double SOUFFLE_COUT_D_AMELIORATION_DU_TOUCHER = 1;

        /// [P] graine — chaque rang coûte ce facteur de plus que le précédent.
        public const double RATIO_COUT_D_AMELIORATION_DU_TOUCHER = 4;

        /// [P] graine — dernier rang de l'amélioration des reliques (2026-11-27) : au rang 1 à 3,
        /// on garde autant de reliques ; au dernier rang, on les garde toutes.
        public const int RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES = 4;

        /// [P] graine — coût du premier rang de l'amélioration des reliques, en Souffle. Cher :
        /// la garde n'arrive pas avant plusieurs vies.
        public const double SOUFFLE_COUT_D_AMELIORATION_DES_RELIQUES = 50;

        /// [P] graine — chaque rang coûte ce facteur de plus que le précédent.
        public const double RATIO_COUT_D_AMELIORATION_DES_RELIQUES = 6;

        /// <summary>
        /// [P] — échelle globale de production, neutre à 1. Elle ne règle que la DURÉE
        /// absolue d'une partie, rien dans sa forme.
        ///
        /// À lire comme du code mort tant qu'elle vaut 1 : c'est voulu. C'est le cadran
        /// qu'un calibrage ultérieur actionnera pour accélérer ou ralentir le jeu dans
        /// son ensemble sans toucher un seul ratio. L'introduire maintenant, même
        /// inerte, évite de retraverser tous les appelants de `productionTotaleParSeconde`
        /// le jour où elle bougera.
        /// </summary>
        public const double ECHELLE_DE_PRODUCTION = 1;

        /* ─── Contenance et acquis de séjour — amendement v1.1 §2.B ─────────────────
         *
         * La loi de croissance n'était pas fixée parce que son RÉSULTAT l'était :
         * 62 paliers, ~4,4 par cycle. Elle est donc dérivée, jamais saisie.
         *
         * Le blocage doux tombe quand `coût_base × g^P > contenance`. Pour que `P`
         * avance de 4,4 par cycle, la contenance doit être multipliée par `g^4.4`,
         * soit ×47,1 par renaissance.
         *
         * ÉCRIRE CE FACTEUR DIRECTEMENT EST INTERDIT. Tier 0 §8 : le plafond ne monte
         * QUE par séjour prolongé en mana dense. Une contenance indexée sur le
         * compteur de renaissances violerait l'invariant. Elle monte donc par une
         * accumulation saturante de l'acquis de séjour, de temps caractéristique `τ₀`
         * CONSTANT.
         *
         * La densité n'entre pas dans ce temps (amendement v1.1, §2.B, 2026-09-11).
         * Elle vaut `pointe^α` et croît sans borne : un `τ` divisé par elle mettait le
         * `t₉₀` à 0,12 h au deuxième cycle et à 0,05 s au troisième, l'acquis
         * saturait toujours avant la renaissance, et la contenance ne lisait plus qu'un
         * forfait. « Séjour en mana
         * DENSE » passe désormais par la production, via `multiplicateurDensite`.
         *
         * Effet secondaire recherché, à ne pas casser : passé la saturation, rester ne
         * rapporte plus de profondeur, seulement du Souffle. C'est ce qui rend réelle
         * la seule vraie décision du joueur — et il ne tient QUE parce que `τ₀` est
         * calibré sur la durée de cycle : un acquis qui sature en quelques secondes
         * rend la décision vide.
         */

        /// <summary>
        /// DÉRIVÉE, depuis le 2026-09-09 — elle valait 1200, saisis à la main.
        ///
        /// Le blocage doux tombe quand `coût_base × g^P > contenance`. La contenance de
        /// départ est donc exactement ce qui décide du nombre de paliers du premier
        /// cycle, et le canon en fixe la valeur : `PALIERS_PAR_CYCLE_VISE`. L'écrire
        /// plutôt que la choisir est ce que demande le §13.2, et c'est la dérivation du
        /// harnais de `RESULTATS.md` (`COUT_CREUSER_BASE × g^paliers_gagnés`).
        ///
        /// À 1200, le premier cycle s'arrêtait à cinq paliers sur les six de la Noue et
        /// la première demi-heure se terminait sur six minutes de silence, faute d'avoir
        /// encore quelque chose à acheter.
        /// </summary>
        public static readonly double CONTENANCE_INITIALE = COUT_CREUSER_AU_PALIER_1 * Math.Pow(G_COUT_PALIER, PALIERS_PAR_CYCLE_VISE);

        /* ─── Sans capacité (2026-12-21/22) ─────────────────────────────────────────────
         * L'auteur l'a retirée (« la mécanique est nulle ») ; son code reste derrière
         * l'interrupteur, pour un retour. Le rythme qu'elle tenait, le prix des creux et
         * l'héritage de profondeur le tiennent : spec `2026-12-21-sans-contenance-et-souffle`
         * §3.6, mesures dans `docs/etudes/2026-12-21-sans-contenance/`. L'attente vient
         * toujours d'un prix en mana qui la demande.
         */

        /// La capacité de mana. Éteinte, `Economie.Contenance` est sans limite.
        public const bool CONTENANCE_ACTIVE = false;

        /// <summary>
        /// La pente du prix des creux sans capacité : `60 × 4,5^(p−1)`, la production gardant `D`.
        /// La première vie fait alors une douzaine de paliers en une heure, puis ralentit. Les
        /// `CREUX_AU_PRIX_DE_G` creux de la Noue, qui enseigne, gardent `60 × g^(p−1)` : le
        /// plancher de cadence de la première demi-heure en dépend. Le Gour reprend la courbe à
        /// 4,5 entière (un saut à son entrée) : la Noue moins chère ne décale pas tout le jeu. La pente vaut aussi pour ce qui
        /// suit le prix du palier : déblocage, croissance du héros, offrande.
        /// </summary>
        public const int CREUX_AU_PRIX_DE_G = 5;
        public const double CROISSANCE_DU_COUT_DE_CREUSER_SANS_CONTENANCE = 4.5;
        public const double CROISSANCE_DU_COUT_DE_CREUSER = CONTENANCE_ACTIVE ? G_COUT_PALIER : CROISSANCE_DU_COUT_DE_CREUSER_SANS_CONTENANCE;

        /// <summary>
        /// L'héritage sans capacité : une vie laisse en densité le nombre de paliers qu'elle a
        /// ouverts, et la vie suivante produit `HERITAGE_PAR_PALIER^(densité − MARGE_D_HERITAGE)`.
        /// Ancré sur la profondeur, il avance de 4 à 6 paliers par vie quelle que soit la façon de
        /// jouer ; indexé sur le pic, il s'emballait ou s'éteignait (mesure du 2026-12-22).
        /// </summary>
        public const double HERITAGE_PAR_PALIER = 1.4;

        /// Le prix d'une offrande à la pierre monte de ×1,5 à chacune (2026-12-22, `Pierre.Prix`).
        public const double PROGRESSION_DE_L_OFFRANDE = 1.5;

        /// <summary>
        /// Prêt à renaître, sans capacité (spec §3.2 et §3.5) : la règle d'un joueur attentif.
        /// Avec du Souffle à gagner, après `VIE_MINIMALE…` de vie, on piétine sur le palier courant
        /// depuis plus de `PIETINEMENT…` ET plus de `PART_DE_LA_VIE…` du temps mis à l'atteindre.
        /// Le jeu le signale (objectif, scène) ; le joueur simulé renaît là.
        /// </summary>
        public const double VIE_MINIMALE_AVANT_DE_RENAITRE_SECONDES = 2700;
        public const double PIETINEMENT_AVANT_DE_RENAITRE_SECONDES = 1200;
        public const double PART_DE_LA_VIE_AVANT_DE_RENAITRE = 0.3;
        public const int MARGE_D_HERITAGE = 11;

        /// <summary>
        /// `A∞` — plafond de l'acquis de séjour.
        ///
        /// [P] graine — RÉSOLU À L'ENVERS par le calibreur pour que le cycle nominal
        /// rende `g^4.4` = ×47,1. Avec `τ₀` ci-dessous, trois heures de séjour portent
        /// l'acquis à 46,1, donc la contenance à ×47,1 : c'est là que les deux graines
        /// se tiennent l'une l'autre, et changer l'une sans l'autre casse la cible.
        /// </summary>
        public const double ACQUIS_MAX = 47.6;

        /// <summary>
        /// [P] graine — la part de `A∞` au-delà de laquelle l'œuf dit que rester n'élargit
        /// presque plus la mare (#115, 2026-12-14). Rendement décroissant : de 90 à 95 %, ~44 min
        /// de séjour pour +5 % de contenance fixée (étude équilibrage 02, §3) ; au-delà de 75 %,
        /// rester n'avance plus le fond (Finding 22). Un constat, jamais un compte à rebours ni
        /// une renaissance conseillée.
        /// </summary>
        public const double PART_DE_SEJOUR_PRESQUE_PLEIN = 0.9;

        /// <summary>
        /// `τ₀` — temps caractéristique du séjour AU DÉPART, en heures.
        ///
        /// [P] graine — réglé pour un `t₉₀` ≈ 2 h sur un cycle de 3 h.
        ///
        /// Il ne dépend ni de la densité ni d'aucune grandeur sans borne : c'est la loi
        /// que R39 a révoquée le 2026-09-11, parce que `τ` divisé par la densité
        /// s'effondrait de 2 h à 0,05 s en trois cycles. Depuis le 2026-09-16 il n'est
        /// plus constant pour autant — voir `CROISSANCE_DU_SEJOUR_PAR_PALIER`.
        /// </summary>
        public const double TAU_SEJOUR_HEURES = 0.87;

        /// <summary>
        /// De combien `τ` est multiplié par PALIER de profondeur atteinte — amendement
        /// v1.2, le 2026-09-16.
        ///
        /// POURQUOI CE BOUTON EXISTE, et ce qu'il répare. Avec `τ` constant, la durée
        /// d'un cycle vaut `τ₀ ln 20` et RIEN d'autre : mesuré par la tâche 12, les 45
        /// cycles durent 2,617 h chacun, sans exception, et le joueur passe 98 à 99 % de
        /// chacun bloqué à attendre l'acquis. Le rapport entre le dernier cycle et le
        /// premier vaut donc 1,000 quel que soit `θ`, l'échelle, ou tout autre réglage
        /// d'économie — la durée est plafonnée par le SÉJOUR, pas par l'économie. Le
        /// calibreur n'avait aucune prise sur la forme de la courbe, et le spec (l. 37)
        /// l'avait prédit.
        ///
        /// CE QUE CE N'EST PAS. La loi révoquée par R39 divisait `τ` par la densité,
        /// `pointe^α`, qui croît sans borne : `t₉₀` tombait à 0,05 s au troisième cycle
        /// et la contenance dégénérait en forfait. Ici `τ` CROÎT, et il croît par
        /// palier — une quantité entière, bornée par les 62 paliers du monde, et qui ne
        /// peut pas s'emballer. Le risque est l'autre : des cycles tardifs
        /// interminables. C'est pourquoi la valeur est un réglage résolu contre une
        /// cible de durée totale, et non une graine posée à la main.
        ///
        /// FIXÉ le 2026-09-16, par décision, contre cette table mesurée sur
        /// `simuler(45)` — joueur optimal, donc temps actif égal au temps écoulé :
        ///
        /// | `c`   | cycle 1 | cycles 15 à 45 | dernier/premier | partie complète |
        /// |-------|---------|----------------|-----------------|-----------------|
        /// | 1,000 |  2,62 h |         2,62 h |            ×1,0 |           118 h |
        /// | 1,020 |  2,92 h |         8,90 h |            ×3,1 |           353 h |
        /// | 1,030 |  3,08 h |        16,30 h |            ×5,3 |           621 h |
        /// | 1,050 |  3,43 h |        53,68 h |           ×15,6 |         1 941 h |
        ///
        /// 1,02 retenu : la courbe triple, le cycle 1 tombe à 2,92 h — la cible des 3 h
        /// du §12, atteinte sans toucher à l'échelle —, et la partie complète fait 353 h
        /// au lieu de 118. Au-delà de 1,03 un cycle de fin dépasse 16 h, ce qui n'est
        /// plus un cycle.
        ///
        /// La croissance s'arrête d'elle-même au cycle 14, quand les 62 paliers sont
        /// ouverts : `profondeurMaxAtteinte` plafonne, et les cycles suivants sont plats
        /// à `τ₀ × c^62`. Le jeu s'allonge tant qu'il reste du monde à ouvrir.
        /// </summary>
        public const double CROISSANCE_DU_SEJOUR_PAR_PALIER = 1.02;

        /// Le réglage du canon — celui qu'une partie reçoit, et qu'une save reprend.
        public static readonly Reglage REGLAGE_CANONIQUE = new Reglage(CROISSANCE_DU_SEJOUR_PAR_PALIER);

        /* ─── Graines de renaissance ─────────────────────────────────────────────────*/

        /// [P] graine — référence de production servant à indexer densité et Souffle.
        public const double PRODUCTION_DE_REFERENCE = 1;

        /// [P] graine — barème de Souffle. Souffle = base × (pic / référence) ^ exposant.
        public const double SOUFFLE_BASE = 1;
        public const double SOUFFLE_EXPOSANT = 0.5;

        /* ─── Saturation de la jauge — noyau v1.0 §2.2 ──────────────────────────────
         *
         * « Le blocage est doux : il peut continuer à jouer indéfiniment. » Une
         * alerte, une captation qui cesse — et rien d'autre. La jauge pleine ne
         * déclenche plus aucune renaissance : rester au plafond n'est plus une décision
         * qui se prend toute seule à sa place.
         */

        /// Alerte : « l'eau se trouble, la faune s'écarte. Un effet, pas un texte. »
        public const double SEUIL_D_ALERTE_DE_CONTENANCE = 0.85;

        /* ─── Paliers de voix — GDD §13.1 ───────────────────────────────────────────*/

        /// <summary>
        /// Franchissements survécus ouvrant chaque palier de voix.
        ///
        /// Le GDD §13.1 les donne en pontes : les signes à la première, les directives
        /// à la troisième. `dialogue` n'a pas de seuil chiffré — il est déclenché par le
        /// relais (§12.2), contenu de la v1.0, et reste donc inatteignable.
        /// </summary>
        public const int FRANCHISSEMENTS_POUR_LES_SIGNES = 1;
        public const int FRANCHISSEMENTS_POUR_LES_DIRECTIVES = 3;

        /// <summary>
        /// Le relais (2026-12-02, BACKEND lot 5) : à ce nombre d'offrandes faites à la pierre,
        /// l'esprit relaie la voix, et elle passe au `Dialogue`. Acte VIII.
        /// </summary>
        public const int OFFRANDES_POUR_LE_RELAIS = 5; // [P] graine

        /// <summary>
        /// §8.4 — plancher garanti sur l'assise I. Ce ne sont pas des réglages : ce sont
        /// les garanties que le contenu doit tenir, et que le test de cadence vérifie.
        /// </summary>
        public const double PREMIER_SUCCES_AVANT_SECONDES = 120;
        public const double CADENCE_MAX_ENTRE_SUCCES_SECONDES = 5 * 60;
        public const double FENETRE_DU_PLANCHER_DE_CADENCE_SECONDES = 30 * 60;

        /* ─── Bonus de lieu — spec du 2026-10-10 ─────────────────────*/

        /// <summary>
        /// [P] graine — prix du premier rang d'un bonus, en fraction du coût de creuser son
        /// palier de prix (`Bonus.PalierDePrix`). Un bonus coûte donc ce que coûte la
        /// profondeur où il s'ouvre : il reste un choix contre le creusement, jamais un
        /// achat négligeable ni un mur. À mesurer en vraie partie.
        /// </summary>
        public const double COUT_DE_BONUS_RELATIF = 1;

        /// <summary>
        /// [P] graine — croissance du prix d'un rang au suivant. Un rang de plus coûte à peu
        /// près deux paliers de plus (`6 ≈ g²`) : les rangs s'ouvrent à mesure qu'on descend,
        /// au lieu de tomber tous dès que le bonus s'ouvre.
        ///
        /// MESURÉ le 2026-11-13 (`MesureDesBonusTests`, RESULTATS.md Finding 7), sur les 18
        /// paliers livrés, rangs tenus à la fin des vies 1 / 2 / 3, sur 70 :
        ///
        /// | ratio | acheteur prudent (10 % du mana) | acheteur avide (dès que payable) |
        /// |-------|---------------------------------|----------------------------------|
        /// | 2     | 41 / 60 / 69                    | 54 / 67 / 70                     |
        /// | 6     | 23 / 43 / 58                    | 32 / 54 / 65                     |
        ///
        /// À 2, le bonus n'était pas un choix. À 6, la première vie en tient moins de la
        /// moitié. Dès la quatrième vie tout est tenu quand même : les prix sont ancrés sur
        /// des paliers livrés, et la production les dépasse. Ce ratio ne peut pas l'empêcher ;
        /// c'est la profondeur à venir (assises III+) qui redonnera des rangs chers.
        /// </summary>
        public const double RATIO_COUT_DE_BONUS = 6;

        /// <summary>
        /// [P] graine — la technique « La main sûre » ne monte un cran que s'il coûte moins
        /// que cette part du mana courant : elle laisse le reste s'épargner. À mesurer.
        /// </summary>
        public const double PART_DU_MANA_POUR_UN_ACHAT_AUTO = 0.1;

        /* ─── Budget de verbes (§7.5 règle 2) ───────────────────────────────────────*/

        /// L'arbre en porte 10 ; il en reste ~5 pour les succès. Plafond partagé.
        public const int BUDGET_DE_VERBES_TOTAL = 15;
        // 11 depuis le 2026-11-13 : l'énumération des capacités en porte onze, « Le peuple
        // continue » compris, que le noyau v1.0 §6.2 listait sans le compter comme verbe. Le
        // total reste 15 : il en reste 4 aux succès.
        public const int BUDGET_DE_VERBES_ARBRE = 11;

        /// <summary>
        /// En deçà, l'absence est créditée mais pas annoncée : recharger la page n'est
        /// pas revenir de quelque part, et « la mare a tourné sans toi pendant 0 s »
        /// n'apprend rien à personne.
        /// </summary>
        public const double SECONDES_MINIMALES_POUR_ANNONCER_LE_RETOUR = 60;

        /* ─── Expéditions (spec du 2026-11-27) ──────────────────────────────────────*/

        /// [P] graine — le nombre de paliers ouverts qu'il faut avoir atteint pour débloquer les
        /// expéditions : le milieu du Gour (spec du 2026-11-28). Une profondeur, pas une percée.
        public const int PROFONDEUR_DES_EXPEDITIONS = 12;

        /// [P] graine — la durée d'une expédition, en secondes, indexée par rang d'assise
        /// (40 min à la Noue, 2 h au Gour, 6 h à l'Aven — le triple, comme du Gour à la Noue — puis
        /// 12, 18 et 24 h : continuer à tripler ferait une semaine au fond, plus long qu'une vie).
        /// À régler au simulateur.
        public static readonly IReadOnlyList<double> DUREES_D_EXPEDITION_SECONDES = new[] { 2400.0, 7200.0, 21600.0, 43200.0, 64800.0, 86400.0 };

        /// [P] graine — la chance qu'une expédition rapporte une relique, indexée par rang
        /// d'assise. À régler au simulateur.
        public static readonly IReadOnlyList<double> CHANCES_DE_RELIQUE = new[] { 0.30, 0.30, 0.30, 0.30, 0.30, 0.30 };

        /// L'ancien `K` fixe : la part du mana qu'une expédition rapportait, en multiple de ce que
        /// la tribu aurait produit sur place. Remplacé le 2026-12-09 par le rendement variable
        /// ci-dessous ; plus lu par le départ. Gardé comme mémoire de ce que promettent les voyages
        /// partis avant (leur `ManaPromis` est figé, honoré tel quel) et comme point de comparaison
        /// des mesures (`etudes/RENDEMENT-EXPEDITIONS.md`).
        public const double PART_DU_MANA_D_EXPEDITION = 1.2;

        /// Le rendement d'une expédition (décidé par l'auteur le 2026-12-09, #65 ; spec
        /// `2026-11-27-expeditions-et-reliques-design.md`, amendement) : un entier R de 95 à 125
        /// inclus, équiprobable (moyenne 110), le retour valant B × R / 100. Ce ne sont pas des
        /// graines : c'est la plage choisie. Le retour brut moyen baisse de 8,33 % contre l'ancien
        /// K = 1,20, sciemment : les reliques restent l'autre intérêt du voyage.
        public const int RENDEMENT_MIN_POURCENT = 95;
        public const int RENDEMENT_MAX_POURCENT = 125;

        /// Le sel du rendement : R se lit sur la graine courante XOR ce sel, sans faire avancer le
        /// flux du noyau. Les tirages des reliques, à l'arrivée, restent exactement les mêmes.
        public const uint SEL_DU_RENDEMENT = 0x52454E44;

        /* ─── La boucle des reliques (étape 2, 2026-12-27) ──────────────────────────
         * [P] partout : réglé au simulateur (`docs/etudes/2026-12-27-simulation-de-la-boucle-des-reliques.md`,
         * huitième simulation), jamais encore joué. */

        /// Ce que demande la première cavité de la Noue : à un rang de travaux, une heure.
        public const double TRAVAIL_DE_LA_PREMIERE_CAVITE = 360000;
        /// Ce que demandent la deuxième et la troisième cavité d'un lieu, puis chaque lieu plus bas.
        public static readonly IReadOnlyList<double> TRAVAIL_PAR_RANG_DE_CAVITE = new[] { 1.0, 2.0, 4.0 };
        public const double TRAVAIL_PAR_LIEU = 1.2;
        /// Ce qu'un rang de travaux fait avancer par seconde.
        public const double FOUILLE_PAR_RANG = 100;
        public const int RANGS_DE_TRAVAUX = 5;
        /// Le premier rang, en part du prix du creux où en était la vie à la découverte ; puis ce ratio.
        public const double PART_DU_CREUX_POUR_LES_TRAVAUX = 0.25;
        public const double RATIO_DES_TRAVAUX = 4.5;
        /// Une cavité connue se refouille tant de fois plus vite.
        public const double VITESSE_DE_REPRISE = 2;
        /// La cavité 2 d'un lieu se découvre quand tout son peuple atteint ce niveau.
        public const int NIVEAU_DE_LA_DEUXIEME_CAVITE = 50;
        /// Une seule tribu fouille : tant de fois la vitesse du lieu entier.
        public const double VITESSE_D_UNE_SEULE_TRIBU = 0.5;
        /// Une reprise ne part seule que si son lieu ne donne pas plus que cette part du mana.
        public const double PART_POUR_REPRENDRE_SEUL = 0.15;
        /// Un toucher, la plume de héron tenue : tant de secondes de fouille.
        public const double FOUILLE_PAR_TOUCHER_SECONDES = 0.1;
        /// Le verre de foudre : la part de la fouille suivante déjà faite.
        public const double ELAN_DE_FOUILLE = 0.10;
        /// L'écaille de quartz : la part d'une reprise que la renaissance garde.
        public const double REPRISE_GARDEE = 0.5;
        public const int FRAGMENTS_EN_RECREUSANT = 2;

        public const double FORCE_DE_LA_PREMIERE_RELIQUE = 1.5;
        public const double FORCE_DE_LA_TROISIEME_RELIQUE = 1.6;
        public const double FORCE_D_UNE_RELIQUE_DE_VOYAGE = 1.3;
        public const int FRAGMENTS_D_UNE_RELIQUE_DE_VOYAGE = 2;
        /// Une relique qui se brise pour la première fois donne tant de fois ses fragments.
        public const int PRIME_DE_PREMIERE_BRISURE = 3;
        /// Ce qu'une vie gardée ajoute à une relique, et combien de fois au plus.
        public const double EVEIL_PAR_VIE = 0.5;
        public const int EVEILS_AU_PLUS = 2;
        /// Combien de reliques se fondent au plus dans une même relique ; chacune vaut un éveil.
        public const int FONTES_AU_PLUS = 2;
        /// Deux reliques tenues d'un même lieu, corail nourri.
        public const double FORCE_D_UNE_PAIRE = 1.5;
        public const int FRAGMENTS_D_UN_EXPLOIT = 4;

        /* Le corail refait (2026-12-30). [P] : réglé au simulateur, jamais encore joué. Les nœuds portent leurs valeurs. */

        /// Chaque niveau d'un noyau coûte tant de fois le précédent.
        public const double RATIO_D_UN_NOYAU = 1.3;
        /// Une relique vaut tant de fois plus de fragments par lieu plus bas.
        public const double FRAGMENTS_PAR_LIEU = 1.6;
        /// Trois reliques tenues d'un même lieu, en plus de la paire.
        public const double FORCE_D_UN_TRIO = 1.5;

        /* Dépenser le savoir (2026-12-29). [P] : prix et forces réglés au simulateur, jamais encore joués. */

        /// Évoluer au stade III : ce que gagne la tribu. Au stade IV : ce que gagne toute la mare.
        public const double FORCE_DU_STADE_III = 3;
        public const double FORCE_DU_STADE_IV = 1.6;
        public const int NIVEAU_DU_STADE_III = 50;
        public const int NIVEAU_DU_STADE_IV = 100;

        /// Combien de cavités connues du lieu d'avant demande une percée, à partir de l'Aven.
        public const int CAVITES_POUR_PERCER = 2;

        /// Un voyage vers la Noue, puis un quart de plus par lieu plus bas.
        public const double DUREE_DU_PREMIER_VOYAGE_SECONDES = 600;
        public const double DUREE_DE_VOYAGE_PAR_LIEU = 0.25;
        /// Traverser deux lieux ; et l'écaille de cœlacanthe.
        public const double DUREE_D_UNE_TRAVERSEE = 1.6;
        public const double DUREE_AVEC_L_ECAILLE = 0.75;

        /* ─── Le royaume (phase 4, 2026-12-28) ──────────────────────────────────────
         * [P] partout : réglé au simulateur (RESULTATS.md, finding 31), jamais encore joué. */

        /// Les huit paliers de la réserve ; le dernier est l'eau pure.
        public const int PALIERS_DU_ROYAUME = 8;
        /// Le premier palier, en secondes de ce que la mare produisait en arrivant à la pierre ; puis ce ratio.
        public const double PREMIER_PALIER_DU_ROYAUME_SECONDES = 9000;
        public const double PROGRESSION_DU_ROYAUME = 4;
        /// Chaque seuil franchi multiplie toute la mare, tant qu'elle touche la pierre : la phase avance aussi pour
        /// qui arrive avec des tribus déjà trop chères à monter.
        public const double FORCE_D_UN_SEUIL = 3;
        /// Ce que demande un ouvrage, en part du palier qui l'a ouvert.
        public const double PART_DU_PALIER_POUR_UN_OUVRAGE = 0.1;
        /// Un peuple à la tâche qui est la sienne ; et une fois la maison commune bâtie.
        public const double FORCE_D_UN_DON = 1.5;
        public const double FORCE_D_UN_DON_CULTIVE = 2;
        /// Le mana purifié compte tant de fois celui qu'on dédie à la main.
        public const double FORCE_DE_LA_PURIFICATION = 1.2;
        /// Un peuple qui veille suffit à tant d'ouvrages ; chaque ouvrage de trop pèse sur tous.
        public const double OUVRAGES_PAR_VEILLEUR = 2;
        public const double PEINE_PAR_OUVRAGE_SANS_VEILLEUR = 0.25;
        /// Autour de la pierre, chaque niveau d'une tribu au-delà de celui-ci augmente ce qu'elle produit d'autant :
        /// sans cela un niveau mettait des heures à se rembourser, plus que la phase entière.
        public const int NIVEAU_DU_ROYAUME = 500;
        public const double FORCE_PAR_NIVEAU_AU_ROYAUME = 0.02;

        /* ─── Le représentant de l'eau basse (2026-12-28) ───────────────────────────
         * [P] partout : jamais encore joué. */

        /// Ce qui le fait venir, au retour d'une expédition. Caché : le jeu ne le dit nulle part (l'auteur, 2026-12-29).
        public const int NIVEAU_DES_LOCHES_POUR_L_EAU_BASSE = 100;
        public const int RELIQUES_DE_LA_NOUE_POUR_L_EAU_BASSE = 3;

        /// Ce qu'il demande : une heure de tout le mana de la mare. À moitié cédé, deux heures.
        public const double DON_A_L_EAU_BASSE_SECONDES = 3600;
        /// Accueilli, il double la mare pendant la première heure de chaque vie.
        public const double DUREE_DU_REVEIL_SECONDES = 3600;
        public const double FORCE_DU_REVEIL = 2;

        /* ─── Les quatre autres eaux (2026-12-29) ───────────────────────────────────
         * [P] partout : jamais encore joué. Ce qui les fait venir est caché, sans indice. */

        public const int RELIQUES_DE_L_AVEN_POUR_L_EAU_D_ORAGE = 3;
        public const int RELIQUES_DE_LA_FOSSE_POUR_L_EAU_PRISE = 2;
        public const int BRISEES_POUR_L_EAU_ROUGE = 8;

        /// L'eau d'orage : l'orage revient, dure un peu, et compte les expéditions parties pendant qu'il gronde.
        public const double ENTRE_DEUX_ORAGES_SECONDES = 1800;
        public const double DUREE_D_UN_ORAGE_SECONDES = 600;
        public const int DEPARTS_SOUS_L_ORAGE = 5;
        public const int SAVOIR_DE_L_EAU_D_ORAGE = 1;
        /// L'eau prise : une relique gardée tant de vies de suite ; puis une tribu par vie produit autant de fois plus.
        public const int VIES_D_UNE_PROMESSE = 3;
        public const double FORCE_DE_L_EAU_PRISE = 3;
        /// L'eau rouge : des reliques données, sans rien recevoir ; puis une relique brisée rend davantage.
        public const int RELIQUES_SACRIFIEES = 5;
        public const double FRAGMENTS_DE_L_EAU_ROUGE = 1.5;
        /// L'eau close : tant de reliques de chacun des cinq premiers lieux, tenues en même temps.
        public const int RELIQUES_A_MONTRER_PAR_LIEU = 2;
        /// Ce que chaque peuple accueilli, l'eau basse comprise, ajoute au Souffle d'une renaissance.
        public const double SOUFFLE_PAR_PEUPLE_ACCUEILLI = 0.25;

        /* ─── Le refuge (2026-12-09, spec du premier refuge permanent, D3) ──────────*/

        /// <summary>
        /// [M] Mesuré le 2026-12-09 (`MesureDuRefugeTests`, RESULTATS.md finding 15) — le prix du refuge, payé une
        /// seule fois en mana : `FACTEUR_DE_PRIX_DU_REFUGE × CoutBaseDuPalier(CREUX_D_ANCRAGE_DU_REFUGE)`.
        /// L'ancrage est le creux qui ouvre le chapitre « Un endroit » : « autant que le dernier
        /// creux creusé pour arriver là ». La valeur définitive est fixée après la mesure et
        /// consignée dans `docs/RESULTATS.md`, jamais avant.
        /// </summary>
        public const int CREUX_D_ANCRAGE_DU_REFUGE = 37;
        public const double FACTEUR_DE_PRIX_DU_REFUGE = 0.3;

        /* ─── Le passage des loches (2026-12-16, #190, fiche N-4) ──────────────────*/

        /// <summary>
        /// [P] Provisoire (Q4 non tranchée) — le prix de l'ouverture du passage des loches, payé
        /// une fois par vie en mana : `FACTEUR_DE_PRIX_DU_PASSAGE_DES_LOCHES ×
        /// CoutBaseDuPalier(CREUX_D_ANCRAGE_DU_PASSAGE_DES_LOCHES)` ≈ 1 990,7 mana, « le prix
        /// d'une descente d'avance », sans aucun levier. Mesuré en 4d (fiche N-4, §7 ;
        /// `MesureDuPassageDesLochesTests`) : 4 min de retard au Gour en vie 1, rien ensuite.
        /// </summary>
        public const int CREUX_D_ANCRAGE_DU_PASSAGE_DES_LOCHES = 5;
        public const double FACTEUR_DE_PRIX_DU_PASSAGE_DES_LOCHES = 1.0;

        /* ─── Boucle ────────────────────────────────────────────────────────────────*/

        /// Le jeu appelle tick à 100 ms. Le simulateur l'appelle avec 60 s ou 8 h.
        public const int PERIODE_DE_TICK_MS = 100;

        /// La sauvegarde Unity est repartie à 1 (spec 2026-09-27) : les saves du navigateur ne
        /// sont pas reprises. 2 depuis le 2026-10-08 : les insufflations deviennent les
        /// améliorations de renaissance (`Persistance.MIGRATIONS[1]`). 3 depuis le 2026-12-14 :
        /// « Galeries connues » et « La file » échangent leurs rangs (`Persistance.MIGRATIONS[2]`).
        public const int VERSION_SAVE = 4;
    }
}
