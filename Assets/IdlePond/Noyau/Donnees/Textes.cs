using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>Ce que l'écran dit d'une amélioration — un verbe, ce que ça fait.</summary>
    public sealed record TexteDAmelioration(string Nom, string Effet);

    public sealed record TexteDeSucces(string Nom, string Condition, string Rapport);

    /// Une tribu dans la bibliothèque (Codex v1.4, « Les six tribus à l'écran ») : son nom, son
    /// représentant, ses mœurs telles qu'on les voit dans la mare, et son texte.
    public sealed record TexteDeTribu(string Tribu, string Representant, string Moeurs, string Citation);

    /// Une bête de la faune d'ambiance dans la bibliothèque (Codex v1.3, §2) : son nom, et ce
    /// qu'on en sait.
    public sealed record TexteDeFaune(string Nom, string Description);

    /// <summary>
    /// Ce que l'écran dit d'un bonus de lieu ou d'une technique : un nom, et ce que fait un
    /// rang. `{0}` reçoit la part d'un rang, en pour cent, que `Format` écrit.
    /// </summary>
    public sealed record TexteDeBonus(string Nom, string Effet);

    /// <summary>
    /// IdlePond — TOUS les textes affichés, et ils sont PROVISOIRES.
    ///
    /// ╔════════════════════════════════════════════════════════════════════════╗
    /// ║  Les NOMS nommés au canon le restent (amendement v1.1 §2.E) : le lieu, ║
    /// ║  le vairon, la loche, l'épinoche et l'espèce réservée. L'épinoche a    ║
    /// ║  suivi la répartition 2/4/4/4/4/3 en tête de l'assise II ; son nom ne  ║
    /// ║  bouge pas pour autant, il est justifié au canon.                      ║
    /// ║                                                                        ║
    /// ║  Les PHRASES, elles, restent provisoires : le jalon v0.2 demande       ║
    /// ║  « aucun texte définitif ». Elles vivent ici, à un seul endroit, et    ║
    /// ║  aucune n'est reprise dans un identifiant, une clef de save ou une     ║
    /// ║  donnée — les réécrire ne touche aucune autre ligne du dépôt et        ║
    /// ║  n'invalide aucune sauvegarde.                                         ║
    /// ║                                                                        ║
    /// ║  [P] P3 reste ouvert pour les assises II à VI.                         ║
    /// ╚════════════════════════════════════════════════════════════════════════╝
    ///
    /// La charte phonétique du §2.E est une jauge de profondeur : le joueur entend
    /// qu'il descend avant de le lire. L'assise I n'invente rien — voyelles claires,
    /// lexique réel du français d'eau douce. Le monde n'est pas exotique, il est
    /// VIEUX.
    ///
    /// Règle d'écriture, elle non provisoire (§8.3) : le narrateur rapporte ce qui
    /// est arrivé et ce que ça a changé. Il n'explique JAMAIS pourquoi le monde
    /// fonctionne ainsi. Une seule phrase qui livre la vraie physique annule le
    /// principe « nommé sans être compris » et grille le retournement d'échelle de
    /// fin de partie.
    /// </summary>
    public static class Textes
    {
        /// Le nom propre du lieu. L'UI n'affiche jamais « Assise I » (§3).
        public static readonly IReadOnlyDictionary<string, string> NOM_DES_ASSISES = new Dictionary<string, string>
        {
            ["noue"] = "la Noue",
            ["gour"] = "le Gour",
            ["aven"] = "l’Aven",
            ["fosse"] = "la Fosse",
            ["faille"] = "la Faille",
            ["saumure"] = "la Saumure",
        };

        /// <summary>
        /// Les marques du héros nommées dans sa fiche (ticket #20, arbitrage du 2026-12-09).
        /// Clef : l'identifiant interne de la marque, qui est celui du lieu d'origine et ne change
        /// pas (il est écrit dans les sauvegardes). La Saumure n'a pas d'entrée : elle n'ajoute
        /// aucune marque corporelle, la pierre garde son rôle propre.
        /// `Apparence` dit ce qu'on voit sur le corps, `Magie` d'où vient la transformation. Aucune
        /// n'a d'effet sur la mare (le noyau ne les lit pas : seule la scène les dessine).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (string Libelle, string Corps, string Apparence, string Magie)> MARQUES_DU_HEROS =
            new Dictionary<string, (string Libelle, string Corps, string Apparence, string Magie)>
            {
                ["noue"] = ("Branchies de la Sève", "les branchies", "De fines branchies vertes, de chaque côté de la tête.", "la Sève"),
                ["gour"] = ("Membranes du Courant", "les nageoires du dos", "Des membranes bleues, tendues entre les rayons.", "le Courant"),
                ["aven"] = ("Lueur de l’Éclat", "le flanc", "Des points violets qui luisent le long du flanc.", "l’Éclat"),
                ["fosse"] = ("Écailles du Gel", "le haut du dos", "Des cristaux de givre argentés, alignés sur le dos.", "le Gel"),
                ["faille"] = ("Cuirasse de la Braise", "le bas du flanc", "Des plaques de croûte fendues de feu ; le corps entier un peu plus chaud.", "la Braise"),
            };

        /// <summary>
        /// La magie de chaque lieu (Codex §2), telle que l'annonce d'arrivée la nomme
        /// (`ARRIVEE_DANS_LE_LIEU`) : la fiche d'un lieu atteint la redit (#41).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> MAGIE_DU_LIEU = new Dictionary<string, string>
        {
            ["noue"] = "la Sève",
            ["gour"] = "le Courant",
            ["aven"] = "l’Éclat",
            ["fosse"] = "le Gel",
            ["faille"] = "la Braise",
            ["saumure"] = "le Sel",
        };

        /// Le même nom après « de » : la préposition se contracte avec l'article, et c'est au
        /// français de le dire, pas à `Format` (« rentre du Gour », « de la Noue »).
        public static readonly IReadOnlyDictionary<string, string> DU_LIEU = new Dictionary<string, string>
        {
            ["noue"] = "de la Noue",
            ["gour"] = "du Gour",
            ["aven"] = "de l’Aven",
            ["fosse"] = "de la Fosse",
            ["faille"] = "de la Faille",
            ["saumure"] = "de la Saumure",
        };

        public static readonly IReadOnlyDictionary<string, string> NOM_DES_ESPECES = new Dictionary<string, string>
        {
            ["vairon"] = "le vairon",
            ["loche"] = "la loche",
            ["epinoche"] = "l’épinoche",
            ["chabot"] = "le chabot",
            ["lamproie"] = "la lamproie",
            ["ombre"] = "l’ombre",
            ["neonelle"] = "la néonelle",
            ["archer"] = "l’archer",
            ["hachette"] = "la hachette-miroir",
            ["torpillon"] = "le torpillon",
            // Les lieux IV à VI (2026-12-01), noms du Codex v1.3, provisoires.
            ["givrin"] = "le givrin",
            ["aveugle"] = "l’aveugle-qui-chante",
            ["silure"] = "le silure dormeur",
            ["esturgeon"] = "l’esturgeon de quartz",
            ["cyprin"] = "le cyprin de braise",
            ["salamandre"] = "la salamandre de faille",
            ["dormeur"] = "le dormeur de boue",
            ["bichir"] = "le bichir-dragon",
            ["myxine"] = "la myxine",
            ["chimere"] = "la chimère",
            ["coelacanthe"] = "le cœlacanthe",
        };

        /// Les six tribus livrées, d'après le Codex v1.4 (§2) — mot pour mot pour leur texte.
        public static readonly IReadOnlyDictionary<string, TexteDeTribu> TEXTES_DES_TRIBUS = new Dictionary<string, TexteDeTribu>
        {
            ["vairon"] = new("le Chœur des vairons", "le Coryphée",
                "Ils nagent à l’unisson ; à chaque seuil, une vague de rouge les parcourt.",
                "Cent corps, une seule voix. Quand ils chantent, ils changent de couleur."),
            ["loche"] = new("les Loches devineresses", "la Doyenne",
                "Elles s’agitent avant que l’eau se trouble, et avant que la descente se rouvre.",
                "Elles savent avant l’eau. On vient les voir quand on a peur."),
            ["epinoche"] = new("la Garde des épinoches", "le Capitaine de la Garde",
                "À chaque seuil, un nid-forteresse d’herbes pousse au fond de leur eau.",
                "Elles bâtissent avant de se battre, et se battent pour ce qu’elles ont bâti."),
            ["chabot"] = new("les Chabots-gardiens", "le Vieux Gardien",
                "Tant que l’eau est trouble, ils deviennent pierre.",
                "Chaque pierre a le sien. Menacé, il devient la pierre."),
            ["lamproie"] = new("les Lamproies pèlerines", "la Mère pèlerine",
                "Accrochées aux parois, elles reçoivent un fil de mana de chaque tribu qui monte.",
                "Elles remontent tout ce qui descend, et boivent un peu de chacun. On les craint, on les écoute."),
            ["ombre"] = new("les Ombres-hérauts", "le Grand Héraut",
                "Quand une tribu est convaincue, une ombre laisse son mirage.",
                "On les voit passer, jamais arriver. Leur voile dit ce qui vient d’avoir lieu."),

            // L'Aven (2026-12-01) : noms validés par l'auteur le 2026-12-10 (#131 ; Codex §2, « Les
            // quatre tribus de l'Aven »). Une tribu brille en éclair, jamais en continu.
            ["neonelle"] = new("la Constellation des néonelles", "l’Étoile-mère",
                "À chaque seuil, elles s’assemblent en une figure de lumière, puis se défont.",
                "Mille éclats qui n’en font qu’un. Elles écrivent avec leur lumière, et ce qu’elles écrivent s’efface."),
            ["archer"] = new("les Archers du récif", "la Sentinelle",
                "Quand une tribu est ralliée, un trait d’eau chargé de lumière traverse leur eau.",
                "Ils veillent sur le récif mort. Leur trait d’eau ne manque jamais rien de ce qui bouge."),
            ["hachette"] = new("les Hachettes-miroirs", "le Miroir ancien",
                "Elles bondissent en éclairs quand la descente se rouvre.",
                "Leur ventre renvoie la lumière d’en haut. On dit qu’elles voient l’autre côté de la surface."),
            ["torpillon"] = new("les Torpillons", "le Grand Foudroyé",
                "À chaque seuil, ils se déchargent en un arc de foudre.",
                "Ils gardent la foudre dans leurs flancs. Personne ne les approche deux fois."),

            // Les lieux IV à VI (2026-12-01) : PROVISOIRES, proposés à l'auteur (Codex §2).
            ["givrin"] = new("les Tailleurs de givre", "le Maître tailleur",
                "À chaque seuil, un éclat de givre s’échappe de leur troupe.",
                "Des poissons de verre qui laissent du givre derrière eux. Leur tribu taille des cités dans la glace."),
            ["aveugle"] = new("le Chant des aveugles", "le Premier Chanteur",
                "Quand la descente se rouvre, leur chant s’élargit en cercles dans l’eau.",
                "Ils n’ont pas d’yeux. Ils voient par le son, et leurs chants sont des cartes."),
            ["silure"] = new("les Dormeurs de la Fosse", "l’Ancêtre",
                "Ils ne bougent presque pas ; à chaque seuil, une onde lente part de l’Ancêtre.",
                "Des ancêtres colossaux et presque immobiles. Ils répondent aux questions, dans cent ans."),
            ["esturgeon"] = new("les Esturgeons de quartz", "le Gardien des eaux",
                "Quand une tribu est ralliée, leur cuirasse renvoie un éclair de cristal.",
                "Des vieillards cuirassés de cristal. Ils gardent la mémoire des eaux, et ne la donnent pas."),
            ["cyprin"] = new("les Braises vives", "l’Étincelle",
                "À chaque seuil, des étincelles montent de leur troupe.",
                "De petits poissons incandescents, à l’aise dans l’eau qui bout."),
            ["salamandre"] = new("les Salamandres", "la Mère des braises",
                "Quand une tribu est ralliée, leurs branchies s’embrasent.",
                "Des branchies de flamme. Elles repoussent tout ce qu’on leur prend."),
            ["dormeur"] = new("les Dormeurs de boue", "le Scellé",
                "Quand l’eau se trouble, un nuage de boue cuite monte d’eux.",
                "Ils se scellent dans un œuf de boue cuite, et se réveillent changés. Comme toi."),
            ["bichir"] = new("les Dragonnets", "le Vieux Dragon",
                "À chaque seuil, ils soufflent un jet de vapeur.",
                "Des dragonnets à crête, qui crachent de la vapeur. On les croyait des légendes."),
            ["myxine"] = new("les Myxines scelleuses", "la Plus-Ancienne",
                "Quand une tribu est ralliée, des grains de sel montent là où elles sont.",
                "Pâles et sans mâchoire, les plus anciennes de toutes. Elles scellent ce qu’elles touchent."),
            ["chimere"] = new("les Chimères", "l’Œil d’argent",
                "À chaque seuil, un éclat d’argent les entoure, comme venu d’ailleurs.",
                "À demi transparentes, aux yeux d’argent. Elles semblent appartenir à deux mondes."),
            ["coelacanthe"] = new("les Gardiens de la mer close", "le Premier Gardien",
                "Ils marchent sur le fond ; à chaque seuil, la vase se soulève sous leurs pas.",
                "Les gardiens de la mer close. Ils marchent sur le fond, et rien n’est plus vieux qu’eux."),
        };

        /// <summary>
        /// Le nom et le texte de chaque relique. PROVISOIRES : à faire valider par l'auteur.
        /// Le narrateur rapporte ce qui est là, il n'explique pas pourquoi.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (string Nom, string Texte)> NOM_DES_RELIQUES = new Dictionary<string, (string Nom, string Texte)>
        {
            ["relique-noue-1"] = ("le galet chantant", "Un galet lisse, rapporté du fil de l’eau. Il garde le chant des vairons."),
            ["relique-noue-2"] = ("la plume de héron", "Tombée sur la berge, elle sent encore la vase de la Noue."),
            ["relique-noue-exploit"] = ("la graine de nénuphar", "Offerte à la Noue le jour où elle a tout rendu."),
            ["relique-gour-1"] = ("l’écaille de cristal", "Prise dans la roche du Gour. Elle renvoie l’eau qui file."),
            ["relique-gour-2"] = ("la dent de lamproie", "Elle a remonté tout ce qui descend, et s’en souvient."),
            ["relique-gour-exploit"] = ("la vasque de pierre", "Creusée par l’eau, offerte à toutes les eaux."),
            ["relique-aven-1"] = ("l’ammonite qui luit", "Prise dans le calcaire de l’Aven. Sa spirale garde un peu d’Éclat."),
            ["relique-aven-2"] = ("le verre de foudre", "Du sable fondu là où un torpillon a frappé. Il crépite encore."),
            ["relique-aven-exploit"] = ("la constellation figée", "Les néonelles l’ont écrite pour toi, et elle ne s’est pas effacée."),
            ["relique-fosse-1"] = ("le cristal de givre", "Pris dans la glace de la Fosse. Il ne fond pas, même tenu longtemps."),
            ["relique-fosse-2"] = ("l’écaille de quartz", "Tombée d’un esturgeon. Elle garde un peu de la mémoire des eaux."),
            ["relique-fosse-exploit"] = ("la cité taillée", "Une cité de glace en petit, offerte par les tailleurs."),
            ["relique-faille-1"] = ("la pierre de lave", "Encore tiède. Elle ne refroidit jamais tout à fait."),
            ["relique-faille-2"] = ("la coque de boue cuite", "Celle d’un dormeur réveillé. Elle est vide, et chaude."),
            ["relique-faille-exploit"] = ("la braise éternelle", "Offerte par la Faille le jour où tout son peuple l’a suivi."),
            ["relique-saumure-1"] = ("le cube de sel", "Taillé par personne. Il était déjà là."),
            ["relique-saumure-2"] = ("l’écaille de cœlacanthe", "Elle est plus vieille que tout ce qui nage."),
            // Les six que rapportent les voyages de la boucle des reliques (2026-12-27) [appel].
            ["relique-noue-voyage"] = ("la barque de roseau", "Une main qui n’est pas d’ici l’a tressée. Elle flotte encore."),
            ["relique-gour-voyage"] = ("la corde de mousse", "Elle pendait dans le courant, et rien ne l’avait cassée."),
            ["relique-aven-voyage"] = ("la lampe de nacre", "Elle éclaire à peine. C’est assez pour voir l’Aven."),
            ["relique-fosse-voyage"] = ("la cloche de glace", "Elle ne sonne que sous l’eau."),
            ["relique-faille-voyage"] = ("le masque de cendre", "Il a gardé un visage. Personne ne sait lequel."),
            ["relique-saumure-voyage"] = ("la carte de sel", "Des lignes, des bords, et une eau que tu n’as jamais vue."),
            ["relique-saumure-exploit"] = ("la statue de sel", "Une silhouette que personne ne reconnaît, rongée par la mer."),
        };

        /// La faune d'ambiance, dans l'ordre où on la rencontre (Codex v1.3, §2).
        public static readonly IReadOnlyList<(string Id, TexteDeFaune Texte)> TEXTES_DE_LA_FAUNE = new (string, TexteDeFaune)[]
        {
            ("libellules", new("les libellules-lanternes", "Leurs ailes s’allument au crépuscule, au-dessus de la Noue.")),
            ("gerris", new("les gerris-scribes", "Ils tracent des runes à la surface. Qui regarde bien peut les lire.")),
            ("grenouilles", new("les grenouilles-chantres", "Un chœur de berge, qui chante plus fort à chaque renaissance.")),
            ("hydre", new("l’hydre", "Elle ne vieillit pas. Coupée en deux, elle repousse.")),
            ("jardins", new("les jardins de la Sève", "Ils fleurissent et grandissent à chaque renaissance.")),
            ("ecrevisses", new("les écrevisses porte-bannière", "Quand une tribu est ralliée, elles défilent au fond, en procession.")),
            ("meduses", new("les méduses d’eau douce", "Des cloches de lumière, qui dérivent dans le Gour.")),
            // PROVISOIRE (2026-12-01), à valider : la racine réelle est l'ostracode qui luit au toucher.
            ("lucioles", new("les lucioles d’eau", "Des grains de vie qui s’allument quand on les frôle. L’Aven en est plein.")),
        };

        /// <summary>
        /// #88 (pilote du 2026-12-14) : ce que l'observation ajoute à la fiche d'une bête, une fois
        /// qu'on l'a observée. Texte candidat de l'étude `2026-12-12-mare-vivante-faune-et-variantes`.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> OBSERVATIONS_DE_LA_FAUNE = new Dictionary<string, string>
        {
            ["gerris"] = "De petits pas écrivent dans l’eau, puis le courant les efface.",
        };

        /// <summary>
        /// Les titres des actes (Codex §4). Le journal les écrit au-dessus de leurs chapitres.
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> TITRES_DES_ACTES = new Dictionary<int, string>
        {
            [1] = "La dette",
            [2] = "Creuser",
            [3] = "La renaissance",
            [4] = "Le refuge",
            [5] = "La voix",
            [6] = "La mer",
            [7] = "La pierre",
            [8] = "L’esprit",
            [9] = "Franchir",
        };

        /// <summary>
        /// Les chapitres du récit (2026-12-01, BACKEND lot 3). PROVISOIRES : écrits d'après les
        /// actes I à III du Codex (§4), à valider par l'auteur. Le narrateur rapporte, il
        /// n'explique pas ; ce que le Codex garde secret (la marraine, la pierre, l'extérieur)
        /// n'y paraît pas.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (string Titre, string Texte)> TEXTES_DES_CHAPITRES =
            new Dictionary<string, (string, string)>
            {
                ["chapitre-la-premiere-heure"] = ("La première heure",
                    "Des œufs ordinaires, d’une espèce ordinaire. Rien ne devait en sortir de particulier. Tu en es " +
                    "sorti quand même, et tu as pris ce que les autres œufs n’avaient pas gardé. Tu es vivant parce " +
                    "que d’autres ne le sont pas. Tu le sais, c’est tout."),
                ["chapitre-ceux-qu-on-chasse"] = ("Ceux qu’on chasse",
                    "Les poissons ordinaires errent sans but, portés par l’instinct, et cela leur suffit. Ceux qui " +
                    "ont acquis quelque chose de plus, le banc les chasse et les laisse seuls. Tu l’as vu dès le " +
                    "premier jour. Ceux-là viennent, quand tu les appelles."),
                ["chapitre-la-pente"] = ("La pente",
                    "En bas, l’eau est plus lourde. Ce n’est pas une voix. " +
                    "C’est une pente, et tu la sens."),
                ["chapitre-elargir"] = ("Élargir",
                    "Il n’y a qu’une façon de descendre : élargir. Ouvrir la roche, faire de la place, et convaincre " +
                    "le vivant d’y venir. Plus tu creuses, plus tu peux peupler ; plus tu peuples, plus tu peux " +
                    "creuser. Rien ne se détruit."),
                ["chapitre-l-eau-s-alourdit"] = ("L’eau s’alourdit",
                    "L’eau s’alourdit à chaque heure, et ce qui y vit change. Un poisson avec une nageoire de trop, " +
                    "puis des choses moins drôles. Tu fabriques un monde, et tu ne le tiens pas."),
                ["chapitre-une-intention"] = ("Une intention",
                    "Un banc qui se détourne juste au bon endroit. Une paroi plus tendre qu’elle ne devrait. " +
                    "Une lumière dans une direction. Rien qui se prouve."),
                ["chapitre-rentrer"] = ("Rentrer",
                    (Constantes.CONTENANCE_ACTIVE
                        ? "Tu contenais plus que tu ne pouvais porter. "
                        : "Tu étais allé aussi loin que cette vie le pouvait. ") +
                    "Tu es rentré dans ton œuf, et tu as rendu à l’eau " +
                    "tout ce que tu avais pris. Rien de neuf n’est né : c’est toi qui en es ressorti, plus petit, " +
                    "mais changé. Pendant que tu étais scellé, quelque chose s’est déposé."),
                ["chapitre-la-roche-oublie"] = ("La roche oublie",
                    "Les parois se sont refermées, les galeries effondrées. Ton peuple ne se souvient pas, ou pas de " +
                    "la même façon : il faudra reconvaincre. Le monde se souvient de la densité. La roche ne se " +
                    "souvient pas des galeries."),
                ["chapitre-des-signes"] = ("Des signes",
                    "La pente est plus nette, maintenant. Ce ne sont plus des coïncidences : ce sont des signes, et " +
                    "tu apprends à les lire."),

                // Actes IV à IX (2026-12-02) : PROVISOIRES, d'après le Codex §4. Passés au « tu » le
                // 2026-12-10 (décision de l'auteur), sans autre changement de structure ni de révélation. Avant l'acte VII, la
                // pierre n'est pas nommée ; avant l'acte VIII, ni la marraine ni l'extérieur.
                ["chapitre-la-fissure"] = ("La fissure",
                    "Par une fissure, au fond, quelque chose remonte d’un en-dessous dont personne ne sait rien. " +
                    "Des égarés : mal faits pour cette eau, seuls, sans congénères. Ils ne menacent personne. " +
                    "Ils sont pathétiques, et c’est ce qui les rend justes."),
                ["chapitre-un-endroit"] = ("Un endroit",
                    "Les poissons ordinaires n’ont besoin de rien. Pour ceux qui deviennent différents, tu bâtiras " +
                    "un endroit où l’être ne coûte pas la vie. Tu ne veux pas régner : tu veux représenter. " +
                    "Personne n’occupait cette place."),
                // Le refuge réalisé (2026-12-09, D8, D14) : PROVISOIRE. Ni les Carapaces ni aucun
                // peuple de l'eau ne sont nommés avant l'acte VIII.
                ["chapitre-l-arche-tient"] = ("L’arche tient",
                    "Sous les racines, l’arche affaissée tient de nouveau : des racines entrelacées portent l’ouverture, " +
                    "et les égarés y sont entrés les premiers. Ce n’est pas grand. C’est le premier endroit que tu bâtis " +
                    "pour durer : quand tu rentreras dans l’œuf, c’est ici que tu te réveilleras."),
                // Les cinq eaux (2026-12-29) : PROVISOIRES. Une eau malade, puis le geste qu'elle t'apprend. Personne n'y
                // parle, et personne ne sait d'où vient le mal : la pierre reste cachée jusqu'à l'acte VII.
                ["chapitre-une-eau-qui-baisse"] = ("Une eau qui baisse",
                    "Quelqu’un a suivi les tiens jusqu’ici. Sous la même roche, il y a une autre eau, et elle baisse. Il ne demande pas la tienne : il te montre, sur la paroi, jusqu’où montait la sienne. Tu croyais être seul sous cette forêt."),
                ["chapitre-ceder"] = ("Céder",
                    "L’eau basse est remontée jusqu’à la marque, et il n’est pas reparti. Tu n’avais jamais rien donné : tu prenais aux morts et tu dépensais pour descendre. Tu as cédé une part de ce qui venait, et tu n’en es pas plus petit."),
                ["chapitre-une-eau-qui-gronde"] = ("Une eau qui gronde",
                    "Celui-ci arrive en travers, comme quelqu’un qu’on a poussé. Chez lui, la foudre passe d’un corps à l’autre, et les siens restent collés au fond. Ils ne savent plus quand sortir. Cela n’a pas toujours été ainsi : il te le montre, et ne sait pas dire depuis quand."),
                ["chapitre-attendre"] = ("Attendre",
                    "Les siens t’ont regardé envoyer tes tribus au plus fort de l’orage, et les revoir rentrer. Ils sortent, maintenant. Tu as toujours suivi la pente dès que tu la sentais. Pour eux, tu as attendu le bon moment, et tu l’as reconnu."),
                ["chapitre-une-eau-immobile"] = ("Une eau immobile",
                    "Il a mis si longtemps à venir que tu l’as cru mort. Dans son eau, tout s’est arrêté : on y promet, et personne ne vit assez vite pour voir la suite. Il te regarde rentrer dans l’œuf et en ressortir. Il veut savoir ce qui, chez toi, reste."),
                ["chapitre-tenir-parole"] = ("Tenir parole",
                    "La roche oublie, ton peuple oublie. Toi, vie après vie, tu es ressorti avec la même chose entre les nageoires. Il a posé la sienne à côté, et il est resté. C’est la première fois que quelqu’un te croit sans qu’il faille le convaincre de nouveau."),
                ["chapitre-des-mots"] = ("Des mots",
                    "Ce que tu prenais pour la pente de l’eau a des bords, maintenant. " +
                    "Des impératifs isolés d’abord, sans syntaxe. Puis une voix."),
                ["chapitre-quelqu-un"] = ("Quelqu’un",
                    "Il y a quelqu’un. Elle n’explique rien, elle ne sait pas expliquer : elle pousse. " +
                    "C’est sa seule façon de vouloir quelque chose. Tu sais que tu es guidé ; tu ne sais pas vers quoi."),
                ["chapitre-une-eau-qui-consume"] = ("Une eau qui consume",
                    "L’eau rougit là où il passe. Rien n’a tenu chez lui, ni les parois, ni les œufs, ni les noms. Il n’a rien apporté : il n’a plus rien. Il regarde ce que tu gardes, et tu comprends ce qu’il lui faudrait."),
                ["chapitre-renoncer"] = ("Renoncer",
                    "Tu lui as donné ce que tu avais mis des vies à trouver, et tu l’as regardé fondre. Rien ne t’est revenu. Son eau s’est apaisée, une relique après l’autre. Ce que tu gardes t’a mené loin ; cette fois, c’est ce que tu as lâché qui tient quelqu’un en vie."),
                ["chapitre-la-frontiere"] = ("La frontière",
                    "Plus bas, l’eau change de nature : salée, plus lourde, plus vieille. Il y a une frontière " +
                    "que rien de la surface ne franchit sans y laisser quelque chose."),
                ["chapitre-une-mer-scellee"] = ("Une mer scellée",
                    "De l’autre côté, une mer entière, scellée sous la roche depuis une époque dont plus rien " +
                    "ne témoigne. Ce qui y vit ne descend pas de ce que tu connais. Pour la première fois, " +
                    "ce n’est pas une version plus profonde de ce que tu as traversé."),
                ["chapitre-une-eau-qui-a-oublie"] = ("Une eau qui a oublié",
                    "Celui-là ne sait plus pourquoi il est venu. Son eau est fermée depuis si longtemps qu’elle a perdu jusqu’à son nom. Il tourne chez toi comme dans une maison qu’il aurait connue, et s’arrête devant chaque relique."),
                ["chapitre-se-rappeler"] = ("Se rappeler",
                    "Tu as posé devant lui ce que tu avais rapporté de chaque lieu, du plus clair au plus noir. Il les a touchées dans l’ordre, du bas vers le haut : à l’envers de ton chemin. Il n’a pas retrouvé son nom. Il s’est rappelé que cette eau, un jour, était venue de quelque part."),
                ["chapitre-la-source"] = ("La source",
                    "Sous la mer, les cavités continuent, noyées. Et tu la trouves : la pierre. La source, " +
                    "celle dont la pente te tirait depuis ta naissance. Elle fait de l’eau depuis des ères, " +
                    "et autour d’elle l’eau est pure — la chose la plus rare de ce monde."),
                ["chapitre-cinq-eaux"] = ("Cinq eaux",
                    "Ils sont venus avec toi, tous les cinq, et ils se taisent. L’eau qui baissait, celle qui grondait, celle qui s’était prise, celle qui brûlait, celle qui avait oublié : elles viennent toutes d’ici. Elles partent pures, et se chargent en chemin. Tu soignais cinq maux. Il n’y en avait qu’un."),
                ["chapitre-donner"] = ("Donner",
                    "Plus tu dédies de mana à la pierre, plus l’eau qu’elle rend est pure. Pendant des vies, " +
                    "tu as amassé pour creuser ; ici, tu donnes. Tu n’amassais pas une fortune : tu te préparais à en dédier une."),
                ["chapitre-cinq-gestes"] = ("Cinq gestes",
                    "Personne ne t’avait dit comment on fait une offrande. Tu cèdes ce qui vient. Tu attends le bon moment. Tu tiens parole. Tu renonces à ce que tu gardais. Et tu te rappelles pour qui. Cinq peuples te l’ont appris, un geste chacun, en croyant te demander de l’aide."),
                ["chapitre-quelque-chose-repond"] = ("Quelque chose répond",
                    "Ce n’est pas un simple minéral : c’est un reste d’œuf, et un œuf a eu un occupant. " +
                    "Tu dédies tout ce mana à celui qui en est sorti. Une offrande, pas une prière : " +
                    "tu n’as pas de mot, tu as juste énormément de mana et une adresse. Et quelque chose répond."),
                ["chapitre-l-esprit-vient"] = ("L’esprit vient",
                    "Tu ne montes pas le chercher : c’est l’esprit qui vient, intrigué, par ce même canal. " +
                    "L’esprit du Sel. Ni bienveillant ni hostile : curieux, ancien, et avec un but, comme tout le reste."),
                ["chapitre-le-relais"] = ("Le relais",
                    "Tu mets en relation l’esprit et celle qui te guide depuis toujours. L’une n’a jamais su parler ; " +
                    "l’autre sait parler, et ne savait pas à qui. Alors tout t’est dit : ce qu’elle est, " +
                    "pourquoi elle t’a choisi, ce qu’elle attend, et ceux qui sont venus avant toi."),
                ["chapitre-plus-petit"] = ("Plus petit",
                    "Ce n’est pas le monde : c’est ce continent. Tu n’as pas été remarqué par la puissance du monde ; " +
                    "tu as été recruté par une puissance qui décline, sur un continent parmi d’autres, et qui " +
                    "franchise des bassins parce qu’elle ne peut plus grandir autrement. Rien n’était faux. Tout était plus petit."),
                ["chapitre-franchir"] = ("Franchir",
                    "Trois choses te manquaient, et tu les as réunies : l’eau pure, à la pierre, et en quantité ; " +
                    "la bénédiction de l’esprit ; et l’indication de ta marraine, la manière de franchir sans se défaire, " +
                    "qu’il fallait une bouche pour transmettre. Tu franchis. Et tu gardes ton corps."),
            };

        public static (string Titre, string Texte) DuChapitre(string id) =>
            id != null && TEXTES_DES_CHAPITRES.TryGetValue(id, out var t) ? t : ("—", "—");

        public static string TitreDeLActe(int acte) =>
            TITRES_DES_ACTES.TryGetValue(acte, out var titre) ? titre : "—";

        /// L'arrivée dans un lieu, annoncée à la percée (2026-11-25) : son nom, et sa magie
        /// (Codex v1.3, §2 « Les six magies »). La Noue n'en a pas : on y naît.
        public static readonly IReadOnlyDictionary<string, string> ARRIVEE_DANS_LE_LIEU = new Dictionary<string, string>
        {
            ["gour"] = "Le Gour. L’eau file, ici : le Courant porte, pousse, et se souvient du chemin.",
            ["aven"] = "L’Aven. Un récif mort, et l’eau qui crépite : l’Éclat luit, frappe, et se décharge.",
            ["fosse"] = "La Fosse. Tout se tait, ici : le Gel fige, cristallise, et fait taire.",
            ["faille"] = "La Faille. L’eau brûle : la Braise change, fond, et forge.",
            ["saumure"] = "La Saumure. Une mer close, et le Sel qui conserve, scelle, et se rappelle.",
        };

        public const string ARRIVEE_AILLEURS = "Plus bas, une autre eau.";

        public static string ArriveeDans(string lieu) =>
            lieu != null && ARRIVEE_DANS_LE_LIEU.TryGetValue(lieu, out var texte) ? texte : ARRIVEE_AILLEURS;

        /// <summary>
        /// Les textes longs du Carnet (#131, décision de l'auteur du 2026-12-10) : ils suggèrent
        /// une histoire sans expliquer la nature du monde. Ceux de l'Aven sont de l'auteur ; ceux
        /// de la Fosse, de la Faille et de la Saumure, proposés, ont été validés tels quels le
        /// 2026-12-11. La bibliothèque les ouvre quand la tribu atteint son seuil de 25
        /// (`Bibliotheque`). Les tribus de la Noue et du Gour n'ont pas de texte long.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> TEXTES_LONGS_DES_TRIBUS = new Dictionary<string, string>
        {
            ["neonelle"] = "Leurs figures semblent retenir quelque chose de ce qui a eu lieu. Puis les étoiles s’éteignent, " +
                           "une à une, et l’eau retrouve son silence.",
            ["archer"] = "Leurs traits de lumière ne blessent personne. Ils signalent les présences nouvelles et accompagnent " +
                         "ceux qui traversent le récif. Dans l’Aven, être remarqué semble déjà être une protection.",
            ["hachette"] = "Le Miroir ancien ne regarde plus seulement la lumière d’en haut. Parfois, il s’immobilise et " +
                           "tourne son flanc vers les profondeurs. Nul ne sait ce qu’il y distingue.",
            ["torpillon"] = "Une ancienne cicatrice traverse le flanc du Grand Foudroyé. À chaque décharge, elle retrouve son " +
                            "éclat. Nul ne sait s’il porte la foudre ou si c’est elle qui le porte.",
            // La Fosse, la Faille, la Saumure : proposés le 2026-12-10, intégrés tels quels sur décision de l'auteur du 2026-12-11.
            ["givrin"] = "Leurs cités ne sont jamais finies. Le Maître tailleur reprend chaque nuit une arche que personne n’a vue s’effondrer.",
            ["aveugle"] = "Leur chant revient parfois changé, comme s’il avait touché une paroi qui n’est sur aucune de leurs cartes. Le Premier Chanteur se tait alors longtemps.",
            ["silure"] = "Le givre sur l’Ancêtre a l’épaisseur de plusieurs vies. Quand il ouvre les yeux, les plus jeunes s’écartent, et attendent une réponse qui ne vient pas encore.",
            ["esturgeon"] = "La plaque fendue du Gardien des eaux n’a jamais repoussé. Il suit le même chemin depuis si longtemps que le fond en garde la forme.",
            ["cyprin"] = "L’Étincelle ne s’arrête jamais au même endroit. Là où elle a tourné, l’eau reste chaude un moment, puis l’oublie.",
            ["salamandre"] = "On a vu la Mère des braises perdre ses branchies dans une coulée, et les retrouver le lendemain, plus sombres. Elle ne semble pas avoir souffert.",
            ["dormeur"] = "Les coques ouvertes sont plus nombreuses que les dormeurs. Le Scellé garde au flanc un éclat de la sienne, et ne s’en défait pas.",
            ["bichir"] = "La crête du Vieux Dragon est ébréchée en trois endroits. Les jeunes soufflent leur vapeur vers lui, comme pour lui rendre quelque chose.",
            ["myxine"] = "Ce que la Plus-Ancienne a scellé ne s’ouvre plus. Le sel sur sa peau est plus vieux que la mer qui l’entoure.",
            ["chimere"] = "L’Œil d’argent regarde parfois un point où il n’y a rien. Les autres attendent, puis reprennent leur dérive.",
            ["coelacanthe"] = "Leurs traces ne s’effacent pas. Certaines vont vers des endroits où plus aucun d’eux ne va.",
        };

        public static string HistoireDeLaTribu(string espece) =>
            espece != null && TEXTES_LONGS_DES_TRIBUS.TryGetValue(espece, out var texte) ? texte : null;

        public static TexteDeTribu DeLaTribu(string espece) =>
            TEXTES_DES_TRIBUS.TryGetValue(espece, out var texte) ? texte : null;

        /// <summary>
        /// Ce que l'écran dit d'une amélioration — un verbe, ce que ça fait. La globale
        /// a un nom à elle ; une ciblée prend le nom de son espèce.
        /// </summary>
        public static readonly TexteDAmelioration AMELIORATION_GLOBALE = new("Améliorer l’eau", "Chaque rang ajoute 5\u00A0% à la production de base de toutes les tribus. Pour toujours.");

        public static readonly TexteDAmelioration AMELIORATION_CIBLEE = new(null, "Cette tribu produit ×1,5 à chaque rang. Pour toujours.");

        /// Les nœuds de l'arbre de technique : ce que le héros sait, pour toujours.
        static readonly IReadOnlyDictionary<string, TexteDAmelioration> NOEUDS = new Dictionary<string, TexteDAmelioration>
        {
            ["creusement-etaiement"] = new("L’étaiement", "Creuser coûte 10\u00A0% de moins. Pour toujours."),
            ["creusement-drainage"] = new("Le drainage", "Creuser coûte encore 11,1\u00A0% de moins. Pour toujours."),
            ["creusement-file"] = new("La file", "Tu peux demander plusieurs creux d’avance."),
            ["creusement-percement"] = new("Le percement guidé", "Creuser coûte encore 12,5\u00A0% de moins. Pour toujours."),
            ["creusement-galeries"] = new("Galeries connues", "La roche que tu as déjà ouverte dans une autre vie se rouvre seule."),
            ["amelioration-repetition"] = new("La répétition", "Améliorer une tribu coûte 8\u00A0% de moins. Pour toujours."),
            ["amelioration-main-sure"] = new("La main sûre", "L’amélioration la moins chère se fait seule, sans vider ta réserve."),
            ["amelioration-geste"] = new("Le geste appris", "Améliorer une tribu coûte encore 7,6\u00A0% de moins. Pour toujours."),
            ["amelioration-elan"] = new("L’élan", "Une tribu accueillie arrive au niveau 5. Pour toujours."),
            ["amelioration-suite"] = new("Tout le monde suit", "Les niveaux montent seuls jusqu’au prochain bonus de production."),
            ["recrutement-approche"] = new("L’approche", "Accueillir une tribu coûte 15\u00A0% de moins. Pour toujours."),
            ["recrutement-habitudes"] = new("Les habitudes tiennent", "Les tribus que tu as déjà accueillies reviennent seules, dès que tu peux payer."),
            ["recrutement-memoire"] = new("La mémoire des gestes", "Accueillir une tribu coûte encore 17,6\u00A0% de moins. Pour toujours."),
            ["recrutement-reputation"] = new("La réputation", "Améliorer une tribu coûte 5\u00A0% de moins. Pour toujours."),
            ["recrutement-refuge"] = new("La renommée grandit", "Accueillir une tribu coûte encore 28,6\u00A0% de moins. Pour toujours."),
            ["entretien-releve"] = new("La relève", "Ton absence compte deux fois plus longtemps. Pour toujours."),
            ["entretien-veille"] = new("La veille", "Ton absence compte encore deux fois plus longtemps. Pour toujours."),
            ["entretien-compte"] = new("Compter les siens", "Tu vois ce que chaque tribu te donne."),
            ["entretien-peuple"] = new("Le peuple continue", "Ce qui se fait seul se fait aussi quand tu n’es pas là."),
            ["entretien-rapport"] = new("Ce qui s’est passé pendant", "À ton retour, tu sais tout ce qui a bougé."),
            ["construction-fondations"] = new("Les fondations", "bâtir te coûte moins"),
            ["construction-tunnels"] = new("Les tunnels", "relier deux eaux te coûte moins"),
            ["construction-signaletique"] = new("La signalétique", "tu vas droit où tu veux"),
            ["construction-reouverture"] = new("La réouverture", "rouvrir un passage te coûte moitié prix"),
            ["construction-collecteurs"] = new("Les collecteurs", "ce qu’on te répond charge mieux l’eau"),
            ["renaissance-heure"] = new("Rentrer à l’heure", "Toute la mare produit ×1,4. Pour toujours."),
            ["renaissance-lire-l-eau"] = new("Lire l’eau", "Tu vois toujours ce que rentrer te vaudrait."),
            ["renaissance-ce-qui-reste"] = new("Ce qui reste", "Toute la mare produit ×1,4. Pour toujours."),
            ["renaissance-coquille"] = new("Coquille épaisse", Constantes.CONTENANCE_ACTIVE ? "capacité de mana ×2" : "Toute la mare produit ×1,4. Pour toujours."),
            ["renaissance-chemin-connu"] = new("Le chemin connu", "Au réveil, tes creux, tes tribus et tes améliorations de lieu reviennent seuls."),
        };

        /// Lance si le nœud n'a pas de texte : un nœud sans nom ne doit pas arriver à l'écran.
        public static TexteDAmelioration DuNoeud(string id) =>
            NOEUDS.TryGetValue(id, out var texte) ? texte : throw new System.InvalidOperationException($"Aucun texte pour le nœud {id}");

        /// L'amélioration de séjour (2026-11-13) : la seule qui raccourcit une vie.
        public static readonly TexteDAmelioration AMELIORATION_DE_SEJOUR = new("Apprendre à porter", "tu te fais à l’eau plus vite : ta capacité de mana monte plus tôt");

        /// L'amélioration du toucher (spec du 2026-10-11) : actif, le héros est un courant
        /// dans l'eau — il prend (Codex).
        public static readonly TexteDAmelioration AMELIORATION_DU_TOUCHER = new("Prendre plus fort", "Toucher l’eau rapporte plus à chaque rang. Pour toujours.");

        /// L'amélioration des reliques (spec du 2026-11-27) : ce qu'on rapporte d'un lieu
        /// survit à la renaissance.
        public static readonly TexteDAmelioration AMELIORATION_DES_RELIQUES = new("Garder ce qu’on rapporte", "tu gardes des reliques en renaissant : une de plus à chaque rang, toutes au dernier");

        /// Les bonus de l'onglet « Débloquer » (spec du 2026-10-10), par identifiant de registre.
        static readonly IReadOnlyDictionary<string, TexteDeBonus> TEXTES_DE_BONUS = new Dictionary<string, TexteDeBonus>
        {
            ["noue-vase"] = new("Vase nourricière", "la vase s'ameublit : ce qui vit dans la Noue te donne {0} % de plus, par rang"),
            ["noue-herbier"] = new("Herbier dense", "ce qui vit dans la Noue te donne {0} % de plus, par rang"),
            ["noue-racines"] = new("Racines-abris", "les racines abritent : ce qui vit dans la Noue te donne {0} % de plus, par rang"),
            ["noue-eau-calme"] = new("Eau dormante", "l'eau se pose : ce qui vit dans la Noue te donne {0} % de plus, par rang"),
            // #190 : ne se propose qu'une fois le passage des loches ouvert. PROVISOIRE, comme son prix.
            ["noue-galeries"] = new("Galeries des loches", "les loches creusent plus loin : ce qui vit dans la Noue te donne {0} % de plus, par rang"),
            ["gour-courant"] = new("Courant nourricier", "ce qui vit dans le Gour te donne {0} % de plus, par rang"),
            ["aven-eclat"] = new("Lueur nourricière", "ce qui vit dans l’Aven te donne {0} % de plus, par rang"),
            ["fosse-gel"] = new("Gel nourricier", "ce qui vit dans la Fosse te donne {0} % de plus, par rang"),
            ["faille-braise"] = new("Braise nourricière", "ce qui vit dans la Faille te donne {0} % de plus, par rang"),
            ["saumure-sel"] = new("Saumure nourricière", "ce qui vit dans la Saumure te donne {0} % de plus, par rang"),
        };

        public static readonly TexteDeBonus BONUS_INCONNU = new("—", "—");

        public static TexteDeBonus DuBonus(string id) =>
            id != null && TEXTES_DE_BONUS.TryGetValue(id, out var texte) ? texte : BONUS_INCONNU;

        static readonly IReadOnlyDictionary<string, TexteDeSucces> TEXTES_DE_SUCCES = new Dictionary<string, TexteDeSucces>
        {
            /* — Actes ——————————————————————————————————————————————————————————————— */
            ["acte-premiere-conviction"] = new(
                "Un banc te suit",
                "Accueillir une première tribu",
                "Ils sont venus sans qu’on les appelle deux fois."),
            ["acte-deuxieme-niveau"] = new(
                "Ils reviennent",
                "Mener les vairons au niveau 2",
                "Un de plus s’est joint sans qu’on insiste."),
            ["acte-cinquieme-niveau"] = new(
                "Le geste prend",
                "Mener les vairons au niveau 5",
                "Tes nageoires ont trouvé le mouvement."),
            ["acte-premier-banc-de-cinq"] = new(
                "Trois à demeure",
                "Réunir trois niveaux de tribus dans la même vie",
                "Ils t’attendent d’un passage à l’autre."),
            ["acte-premier-creusement"] = new(
                "La roche cède",
                "Creuser une fois plus bas",
                "Le fond s’est ouvert. Il y avait de la place dessous."),
            ["acte-deux-bancs"] = new(
                "Ils sont deux",
                "Accueillir deux tribus dans la même vie",
                "Le second n’a pas fui en voyant le premier."),
            ["acte-trois-bancs"] = new(
                "La Noue répond",
                "Mener les loches au niveau 10",
                "On ne peut plus les compter d’un seul regard."),
            ["acte-premier-palier-sature"] = new(
                "Plein à ras",
                "Mener les vairons au niveau 100",
                "On ne voit plus la roche derrière eux."),
            ["acte-septieme-niveau"] = new(
                "Ils se serrent",
                "Mener les vairons au niveau 7",
                "Il reste encore de l’eau autour."),
            ["acte-dixieme-niveau"] = new(
                "La main est faite",
                "Mener les vairons au niveau 10",
                "Tu n’as plus besoin d’y penser."),

            /* — Seuils, engendrés par gabarit ——————————————————————————————————————— */
            ["seuil-vairon-10"] = new("Dix vairons", "Dixième niveau", "Ils tiennent le banc ensemble."),
            ["seuil-vairon-25"] = new("Vingt-cinq vairons", "Vingt-cinquième niveau", "Le banc vire d’un seul tenant."),
            ["seuil-vairon-50"] = new("Cinquante vairons", "Cinquantième niveau", "On entend le courant qu’ils font."),
            ["seuil-vairon-100"] = new("Cent vairons", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-loche-10"] = new("Dix loches", "Dixième niveau", "Le fond est remué par en dessous."),
            ["seuil-loche-25"] = new("Vingt-cinq loches", "Vingt-cinquième niveau", "Elles ouvrent des passages qu’on n’a pas creusés."),
            ["seuil-loche-50"] = new("Cinquante loches", "Cinquantième niveau", "La vase ne tient plus en place."),
            ["seuil-loche-100"] = new("Cent loches", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-epinoche-10"] = new("Dix épinoches", "Dixième niveau", "Elles tiennent là où l’eau se charge."),
            ["seuil-epinoche-25"] = new("Vingt-cinq épinoches", "Vingt-cinquième niveau", "Rien ne les déloge du bord."),
            ["seuil-epinoche-50"] = new("Cinquante épinoches", "Cinquantième niveau", "L’eau lourde ne leur fait plus rien."),
            ["seuil-epinoche-100"] = new("Cent épinoches", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-chabot-10"] = new("Dix chabots", "Dixième niveau", "Chaque pierre a le sien."),
            ["seuil-chabot-25"] = new("Vingt-cinq chabots", "Vingt-cinquième niveau", "Le courant passe au-dessus d’eux sans les prendre."),
            ["seuil-chabot-50"] = new("Cinquante chabots", "Cinquantième niveau", "Le fond des galeries est tenu, pierre à pierre."),
            ["seuil-chabot-100"] = new("Cent chabots", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-lamproie-10"] = new("Dix lamproies", "Dixième niveau", "Elles s’accrochent à la roche, et elles attendent."),
            ["seuil-lamproie-25"] = new("Vingt-cinq lamproies", "Vingt-cinquième niveau", "Le courant tire. Elles ne lâchent rien."),
            ["seuil-lamproie-50"] = new("Cinquante lamproies", "Cinquantième niveau", "Les parois portent leurs marques."),
            ["seuil-lamproie-100"] = new("Cent lamproies", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-ombre-10"] = new("Dix ombres", "Dixième niveau", "On les voit passer, jamais arriver."),
            ["seuil-ombre-25"] = new("Vingt-cinq ombres", "Vingt-cinquième niveau", "Elles remontent le courant sans effort."),
            ["seuil-ombre-50"] = new("Cinquante ombres", "Cinquantième niveau", "Le noir des galeries a pris leur couleur."),
            ["seuil-ombre-100"] = new("Cent ombres", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-neonelle-10"] = new("Dix néonelles", "Dixième niveau", "Une première figure s’allume dans le noir."),
            ["seuil-neonelle-25"] = new("Vingt-cinq néonelles", "Vingt-cinquième niveau", "Elles écrivent plus vite qu’on ne lit."),
            ["seuil-neonelle-50"] = new("Cinquante néonelles", "Cinquantième niveau", "L’Aven a son ciel, maintenant."),
            ["seuil-neonelle-100"] = new("Cent néonelles", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-archer-10"] = new("Dix archers", "Dixième niveau", "Rien ne bouge sur le récif sans qu’ils le voient."),
            ["seuil-archer-25"] = new("Vingt-cinq archers", "Vingt-cinquième niveau", "Leurs traits se croisent sans se toucher."),
            ["seuil-archer-50"] = new("Cinquante archers", "Cinquantième niveau", "Le récif est tenu, de bout en bout."),
            ["seuil-archer-100"] = new("Cent archers", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-hachette-10"] = new("Dix hachettes", "Dixième niveau", "Un éclair, et elles sont ailleurs."),
            ["seuil-hachette-25"] = new("Vingt-cinq hachettes", "Vingt-cinquième niveau", "Leurs ventres renvoient une lumière qui n’est pas d’ici."),
            ["seuil-hachette-50"] = new("Cinquante hachettes", "Cinquantième niveau", "Elles regardent vers le haut, et elles attendent."),
            ["seuil-hachette-100"] = new("Cent hachettes", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-torpillon-10"] = new("Dix torpillons", "Dixième niveau", "L’eau grésille autour d’eux."),
            ["seuil-torpillon-25"] = new("Vingt-cinq torpillons", "Vingt-cinquième niveau", "Un arc a frappé la roche. Elle en garde la trace."),
            ["seuil-torpillon-50"] = new("Cinquante torpillons", "Cinquantième niveau", "On sent leur foudre avant de les voir."),
            ["seuil-torpillon-100"] = new("Cent torpillons", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-givrin-10"] = new("Dix givrins", "Dixième niveau", "Le sillage gèle derrière eux."),
            ["seuil-givrin-25"] = new("Vingt-cinq givrins", "Vingt-cinquième niveau", "Une première tour de glace s’élève."),
            ["seuil-givrin-50"] = new("Cinquante givrins", "Cinquantième niveau", "La Fosse a ses rues, maintenant."),
            ["seuil-givrin-100"] = new("Cent givrins", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-aveugle-10"] = new("Dix aveugles-qui-chantent", "Dixième niveau", "On entend la Fosse avant de la voir."),
            ["seuil-aveugle-25"] = new("Vingt-cinq aveugles-qui-chantent", "Vingt-cinquième niveau", "Leurs chants dessinent les galeries."),
            ["seuil-aveugle-50"] = new("Cinquante aveugles-qui-chantent", "Cinquantième niveau", "Plus rien ici n’est sans nom."),
            ["seuil-aveugle-100"] = new("Cent aveugles-qui-chantent", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-silure-10"] = new("Dix silures dormeurs", "Dixième niveau", "Un œil s’est ouvert, puis refermé."),
            ["seuil-silure-25"] = new("Vingt-cinq silures dormeurs", "Vingt-cinquième niveau", "Ils ont répondu à une question qu’on n’a pas posée."),
            ["seuil-silure-50"] = new("Cinquante silures dormeurs", "Cinquantième niveau", "Le fond de la Fosse respire, lentement."),
            ["seuil-silure-100"] = new("Cent silures dormeurs", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-esturgeon-10"] = new("Dix esturgeons de quartz", "Dixième niveau", "La cuirasse brille sous le givre."),
            ["seuil-esturgeon-25"] = new("Vingt-cinq esturgeons de quartz", "Vingt-cinquième niveau", "Ils se souviennent de la Noue."),
            ["seuil-esturgeon-50"] = new("Cinquante esturgeons de quartz", "Cinquantième niveau", "La mémoire des eaux est gardée."),
            ["seuil-esturgeon-100"] = new("Cent esturgeons de quartz", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-cyprin-10"] = new("Dix cyprins de braise", "Dixième niveau", "L’eau chauffe autour d’eux."),
            ["seuil-cyprin-25"] = new("Vingt-cinq cyprins de braise", "Vingt-cinquième niveau", "Ils nagent là où rien d’autre ne tient."),
            ["seuil-cyprin-50"] = new("Cinquante cyprins de braise", "Cinquantième niveau", "La Faille rougeoie de leur nombre."),
            ["seuil-cyprin-100"] = new("Cent cyprins de braise", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-salamandre-10"] = new("Dix salamandres de faille", "Dixième niveau", "Une branchie perdue a repoussé."),
            ["seuil-salamandre-25"] = new("Vingt-cinq salamandres de faille", "Vingt-cinquième niveau", "Le feu ne leur coûte rien."),
            ["seuil-salamandre-50"] = new("Cinquante salamandres de faille", "Cinquantième niveau", "Elles ont tout repris, et plus."),
            ["seuil-salamandre-100"] = new("Cent salamandres de faille", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-dormeur-10"] = new("Dix dormeurs de boue", "Dixième niveau", "Des coques de boue cuite tapissent le fond."),
            ["seuil-dormeur-25"] = new("Vingt-cinq dormeurs de boue", "Vingt-cinquième niveau", "Un dormeur s’est réveillé changé."),
            ["seuil-dormeur-50"] = new("Cinquante dormeurs de boue", "Cinquantième niveau", "Ils savent ce que c’est, de rentrer."),
            ["seuil-dormeur-100"] = new("Cent dormeurs de boue", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-bichir-10"] = new("Dix bichirs-dragons", "Dixième niveau", "La vapeur monte des crêtes."),
            ["seuil-bichir-25"] = new("Vingt-cinq bichirs-dragons", "Vingt-cinquième niveau", "La Faille siffle de leurs souffles."),
            ["seuil-bichir-50"] = new("Cinquante bichirs-dragons", "Cinquantième niveau", "Les légendes nagent, ici."),
            ["seuil-bichir-100"] = new("Cent bichirs-dragons", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-myxine-10"] = new("Dix myxines", "Dixième niveau", "Le sel prend là où elles passent."),
            ["seuil-myxine-25"] = new("Vingt-cinq myxines", "Vingt-cinquième niveau", "Plus rien ne s’ouvre sans elles."),
            ["seuil-myxine-50"] = new("Cinquante myxines", "Cinquantième niveau", "Elles gardent le passage, et elles attendent."),
            ["seuil-myxine-100"] = new("Cent myxines", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-chimere-10"] = new("Dix chimères", "Dixième niveau", "On ne sait jamais si elles sont là."),
            ["seuil-chimere-25"] = new("Vingt-cinq chimères", "Vingt-cinquième niveau", "Leurs yeux d’argent regardent ailleurs."),
            ["seuil-chimere-50"] = new("Cinquante chimères", "Cinquantième niveau", "Deux mondes, et elles nagent entre."),
            ["seuil-chimere-100"] = new("Cent chimères", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),
            ["seuil-coelacanthe-10"] = new("Dix cœlacanthes", "Dixième niveau", "Des traces de pas au fond de la mer."),
            ["seuil-coelacanthe-25"] = new("Vingt-cinq cœlacanthes", "Vingt-cinquième niveau", "La mer close a ses gardiens."),
            ["seuil-coelacanthe-50"] = new("Cinquante cœlacanthes", "Cinquantième niveau", "Rien n’est plus vieux qu’eux, ici."),
            ["seuil-coelacanthe-100"] = new("Cent cœlacanthes", "Centième niveau", "Toute la mare produit 3\u00A0% de plus, pour toujours."),

            /* — Franchissements ————————————————————————————————————————————————————— */
            ["franchissement-premiere-eclosion"] = new(
                "Rentrer",
                "Renaître une première fois",
                "Tout est resté en bas. Presque tout."),
            ["franchissement-deuxieme-eclosion"] = new(
                "Rentrer encore",
                "Renaître deux fois",
                "La descente a été plus courte que la première."),
            ["franchissement-troisieme-eclosion"] = new(
                "Le chemin se sait",
                "Renaître trois fois",
                "Les mêmes fonds, et plus vite."),
            ["franchissement-densite"] = new(
                "La Noue est chargée",
                "Renaître après avoir creusé la Noue",
                "Ce qui a été porté là y est resté."),
            ["franchissement-fond-de-la-mare"] = new(
                "Le fond de la Noue",
                "Ouvrir la Noue jusqu’au fond",
                // Réécrit le 2026-10-07 : sous la Noue, il y a le Gour.
                "La Noue s’arrête là. En dessous, l’eau court."),
            ["franchissement-fond-du-gour"] = new(
                "Le fond du Gour",
                "Ouvrir le Gour jusqu’au fond",
                // Réécrit le 2026-12-01 : sous le Gour, il y a l'Aven.
                "Le courant s’arrête là. En dessous, l’eau crépite."),
            ["franchissement-fond-de-l-aven"] = new(
                "Le fond de l’Aven",
                "Ouvrir l’Aven jusqu’au fond",
                "Le récif s’arrête ici. Plus bas, l’eau se tait."),
            ["franchissement-fond-de-la-fosse"] = new(
                "Le fond de la Fosse",
                "Ouvrir la Fosse jusqu’au fond",
                "La glace s’arrête là. En dessous, l’eau brûle."),
            ["franchissement-fond-de-la-faille"] = new(
                "Le fond de la Faille",
                "Ouvrir la Faille jusqu’au fond",
                "Le feu s’arrête là. En dessous, une mer close."),
            ["franchissement-fond-de-la-saumure"] = new(
                "Le fond de la Saumure",
                "Ouvrir la Saumure jusqu’au fond",
                "Il n’y a plus de roche à ouvrir. Il n’y a plus que le fond."),
        };

        /// <summary>
        /// Les familles engendrées par gabarit ont leur texte engendré aussi.
        ///
        /// Écrire à la main quarante entrées qui ne diffèrent que par un nombre serait
        /// une invitation à la faute de copie, et le §8.1 range explicitement ces
        /// familles dans le « généré par gabarit ». Les actes et les franchissements,
        /// eux, restent écrits un par un : ils sont « à la main » dans le même §8.1.
        /// </summary>
        /// <summary>Le rapport change avec le rang : deux entrées voisines ne se lisent jamais pareil.</summary>
        static T Tour<T>(IReadOnlyList<T> liste, int n) => liste[n % liste.Count];

        static readonly IReadOnlyList<string> RAPPORTS_DE_MARE = new[]
        {
            "On ne les compte plus d’un seul regard.",
            "Il y a du monde jusque dans les recoins.",
            "L’eau bouge toute seule, maintenant.",
            "Le fond ne se voit plus à travers eux.",
            "Ça tient sans qu’on s’en occupe.",
        };

        static readonly IReadOnlyList<string> RAPPORTS_DE_PROFONDEUR = new[]
        {
            "Le fond est plus loin qu’à la dernière descente.",
            "La lumière ne descend plus jusqu’ici.",
            "L’eau est froide, et plus lourde.",
        };

        static readonly IReadOnlyList<(Regex Motif, System.Func<int, TexteDeSucces> Texte)> GABARITS = new (Regex, System.Func<int, TexteDeSucces>)[]
        {
            (new Regex(@"^seuil-mare-(\d+)$", RegexOptions.CultureInvariant), n => new TexteDeSucces(
                $"{n} niveaux en tout",
                $"Réunir {n} niveaux de tribus dans la même vie",
                Tour(RAPPORTS_DE_MARE, n / 20))),

            (new Regex(@"^seuil-profondeur-(\d+)$", RegexOptions.CultureInvariant), n => new TexteDeSucces(
                $"{n} creusements",
                $"Ouvrir {n} fois plus bas dans la même vie",
                Tour(RAPPORTS_DE_PROFONDEUR, n))),

            (new Regex(@"^seuil-palier-sature-(\d+)$", RegexOptions.CultureInvariant), _ => new TexteDeSucces(
                "Un creux de plus est plein",
                "Mener au niveau 100 la tribu d’un creux",
                "L’eau y est noire de monde.")),
        };

        /// <summary>
        /// Les chaînes de l'interface : tout ce que les panneaux écrivent hors des noms, des
        /// améliorations et des succès ci-dessus. Elles vivent ici, au même endroit que les
        /// autres, parce que la règle est la même — provisoires, jamais dans un identifiant
        /// ni dans une sauvegarde, et balayées par `LexiqueTests` contre les mots morts et
        /// les mots interdits à l'écran (Codex §5).
        ///
        /// `{0}`, `{1}` : les trous que `Format` remplit. Une phrase à trous reste une
        /// phrase entière, qu'on relit d'un bloc ; la couper en morceaux collés par le code
        /// l'écrirait en dur dans la grammaire.
        /// </summary>
        public static class Ecran
        {
            /* — En-tête et retour ————————————————————————————————————————————————— */
            public const string TITRE = "IdlePond";
            public const string SOUFFLE = "Souffle";
            public const string RETOURS_DANS_L_OEUF = "retours dans l’œuf";
            public const string RETOUR_ABSENCE = "{0} a tourné sans toi pendant {1}.";
            /// Le détail du retour (2026-11-13) : une ligne par chose qui a bougé.
            public const string RETOUR_PLAFONNE = "Tu es resté loin {0} ; au-delà de {1}, l’eau ne compte plus.";
            /// Le séjour que l'absence a rapporté, et la jauge de ses tranches (2026-11-27) :
            /// la première compte pour moitié, puis un quart, puis un dixième.
            public const string RETOUR_SEJOUR = "De loin, tu t’es fait à l’eau comme en {0} auprès d’elle.";
            public const string RETOUR_PART = "1/{0}";
            public const string RETOUR_TRANCHES = "Les premières heures loin d’elle comptent le plus.";
            public const string RETOUR_MANA = "+{0} de mana";
            public const string RETOUR_CONTENANCE = "Capacité de mana : +{0}.";
            public const string RETOUR_STOCK_PLEIN = "Tu es plein : le reste s’est perdu dans l’eau. Reste auprès d’elle pour porter plus.";
            public const string RETOUR_SUCCES = "{0} choses consignées au journal.";
            /// Le retour d'une tribu partie en expédition. « rentre » plutôt que « est revenu » :
            /// les noms d'espèce n'ont pas de genre dans les données, et « la loche est revenu »
            /// sonnerait faux. {1} est « de la Noue » ou « du Gour » (`Format.DuLieu`).
            public const string RETOUR_D_EXPEDITION = "{0} rentre {1}.";
            public const string RETOUR_D_EXPEDITION_AVEC = "{0} rentre {1} avec {2}.";
            /// Revue Expéditions : ce que le retour a vraiment donné.
            public const string RETOUR_RELIQUE_PREMIERE = "Une première.";
            public const string RETOUR_RELIQUE_RETROUVEE = "Retrouvée.";
            public const string RETOUR_MANA_CREDITE = "+{0} mana.";
            /// #65 : le rendement exact, dit au retour seulement (95 à 125 ; jamais avant le départ).
            public const string RETOUR_RENDEMENT = "Le voyage a rendu {0} % de ce qu’elle aurait capté sur place.";
            public const string RETOUR_MANA_DEBORDE = "{0} n’ont pas tenu dans ta contenance et retournent à l’eau.";
            public const string RELIQUE_D_EXPLOIT = "{0} te revient.";
            public const string RETOUR_UN_SUCCES = "Une chose consignée au journal.";
            /// Le bilan d'absence (ticket #24, 2026-12-07) : un bouton pour reprendre, et le
            /// détail (séjour, tranches, contenance, plafond) replié sous un lien.
            public const string RETOUR_REPRENDRE = "Reprendre";
            public const string RETOUR_VOIR_DETAIL = "Voir le détail";
            public const string RETOUR_MASQUER_DETAIL = "Masquer le détail";
            /// Revue #66, §5 : ce qui a été consigné pendant l'absence se lit dans la Bibliothèque.
            public const string RETOUR_VOIR_LA_BIBLIOTHEQUE = "Lire dans le Carnet";
            /* « Ce qui s'est passé pendant » (2026-12-01) : ce que le peuple a fait seul. */
            public const string RETOUR_BOUGE = "Ce qui a bougé";
            /* Le journal qui raconte (2026-12-01). */
            public const string JOURNAL_RECIT = "Ce qui s’est passé";
            public const string ACTE = "Acte {0} · {1}";
            public const string CHAPITRE_OUVERT = "Un chapitre s’écrit : {0}.";
            /// Un chapitre pas encore lu, dans la Bibliothèque (ticket #25, 2026-12-07).
            public const string JOURNAL_NOUVEAU = "nouveau";
            public const string JOURNAL_VIDE = "Rien encore.";
            /// Revue Carnet : le sommaire chronologique et le lecteur.
            public const string JOURNAL_DERNIER = "Le dernier chapitre";
            public const string JOURNAL_TOUS_LES_CHAPITRES = "‹ Tous les chapitres";
            public const string JOURNAL_PRECEDENT = "‹ Précédent";
            public const string JOURNAL_SUIVANT = "Suivant ›";
            public const string RETOUR_UN_CREUX = "Le peuple a creusé un creux de plus.";
            public const string RETOUR_CREUX = "Le peuple a creusé {0} creux de plus.";
            public const string RETOUR_RALLIES = "Accueillies sans toi : {0}.";
            public const string RETOUR_UN_CRAN = "{0} : +1 niveau";
            public const string RETOUR_CRANS = "{0} : +{1} niveaux";
            public const string RETOUR_GRANDI_UNE_FOIS = "Tu as grandi une fois.";
            public const string RETOUR_GRANDI = "Tu as grandi {0} fois.";
            public const string RETOUR_UN_RANG = "{0} : +1 rang";
            public const string RETOUR_RANGS = "{0} : +{1} rangs";
            public const string RETOUR_APPRIS = "Appris : {0}.";
            public const string RETOUR_RIEN_D_AUTRE = "Rien d’autre n’a bougé.";
            public const string ET = " et ";

            /* — Contenance ———————————————————————————————————————————————————————— */
            public const string DEBIT = "+{0} mana/s";
            /// Le gain d’un toucher, dans la barre du haut (guide UI/UX V2 §3, ticket #55).
            public const string PAR_TOUCHER = "+{0} par toucher";
            public const string DONT_DEBIT = "dont +{0} / s";
            public const string SUR_LA_CONTENANCE = "sur {0}";
            public const string CAPTATION_ARRETEE = "tu ne captes plus rien";
            public const string PLUS_DE_QUOI_PORTER = "Il n’y a plus de quoi porter le prochain creusement. Rien n’empêche de continuer à faire venir du monde.";

            /* — Le héros ———————————————————————————————————————————————————————— */
            public const string HEROS = "toi";
            public const string ALEVIN = "alevin";
            public const string GRANDI = "grandi {0} fois";
            public const string BONUS_DU_HEROS = "et chaque espèce accueillie produit +{0} %";
            public const string GRANDIR = "Grandir";
            public const string PAR_TOUCHER_AU_PROCHAIN = "+{0} par toucher en grandissant";
            /// Ticket #56 (revue Alevin) : le niveau visé, et l'effet de grandir sur toute la mare.
            public const string GRANDIR_VERS = "Niveau {0} → {1}";
            /// Revue auteur 2026-12-09 : chaque effet sur sa ligne, avant → après.
            public const string GRANDIR_TOUCHER = "Par toucher : {0} → {1}";
            public const string GRANDIR_TRIBUS = "Tes tribus captent : {0} → {1} par seconde";
            public const string GRANDIR_NE_PRODUIT_PAS = "Toi, tu ne produis rien : ta taille multiplie ce que captent tes tribus.";
            public const string GRANDIR_CHANGE_DE_FORME = "À ce niveau, ton corps change.";
            /// Le chiffre qui s'envole quand on touche la mare.
            public const string GAIN_DU_TOUCHER = "+{0}";
            /// Mare pleine : ce que le toucher a ajouté à ce qu'on peut porter (2026-11-14).
            public const string GAIN_A_PORTER = "+{0} à porter";
            /// Sous « Par toucher », dans la fiche : les secondes d'eau qu'un toucher fait gagner.
            public const string SEJOUR_PAR_TOUCHER = "+{0} s à te faire à l’eau";
            /// « Lire l'eau » : à côté du Souffle, ce que rentrer rapporterait.
            public const string SOUFFLE_EN_RENTRANT = "+{0} de Souffle en rentrant";

            /* — La captation ———————————————————————————————————————————————————— */
            public const string FERMER = "fermer";
            public const string CE_QU_ILS_TE_DONNENT = "ce qu’ils te donnent";
            public const string PAR_SECONDE = "par seconde";

            /* — La mare ————————————————————————————————————————————————————————— */
            public const string ESPECE_QUI_S_ATTARDE = "un banc s’attarde";
            public const string VERBE_DEBLOQUER = "Accueillir";
            public const string MONTER = "Améliorer";
            /// Ticket #31 : depuis la fiche d'une tribu, aller voir son banc dans la mare, ou lire
            /// son entrée du Carnet. Consulter ne dépense rien.
            public const string OBSERVER_LA_TRIBU = "Observer la tribu";
            public const string DECOUVRIR_SON_HISTOIRE = "Découvrir son histoire";
            /// Le bouton d'un lot de niveaux : « Améliorer · +7 niveaux ».
            public const string MONTER_PLUSIEURS = "Améliorer · +{0} niveaux";
            /// Les deux façons de monter, choisies en tête du tiroir « Espèces ».
            public const string MONTER_UN_CRAN = "1 niveau";
            public const string MONTER_JUSQU_AU_SEUIL = "jusqu’au prochain bonus";
            /// Ticket #57 : ×10 et Max, avec le niveau atteint avant de payer.
            /// Le panneau Mare refait (2026-12-21) : le titre du sélecteur de quantité.
            public const string QUANTITE_ACHETER = "Acheter";
            public const string MONTER_X10 = "×10 · niveau {0} → {1}";
            public const string MONTER_MAX = "Max · niveau {0} → {1}";
            public const string FACON_DE_MONTER = "Améliorer de";
            /// Ce que la liste montre (ticket #35), gardé le temps de la séance.
            public const string FILTRE_TOUTES = "Toutes";
            public const string FILTRE_LIEU_ACTUEL = "Lieu actuel";
            public const string FILTRE_DISPONIBLES = "Disponibles";
            public const string AUCUNE_DISPONIBLE = "Rien n’est à ta portée pour l’instant.";
            public const string CREUSER = "Creuser plus bas";
            /// « La file » : des creux demandés d'avance attendent leur mana.
            public const string CREUSER_EN_ATTENTE = "Creuser plus bas · {0} en attente";
            // La pierre (2026-12-02) : PROVISOIRES.
            // Le refuge (2026-12-09, spec du premier refuge permanent, D9, D14) : PROVISOIRES.
            // « Aménager », « le refuge » ; le nœud de technique `recrutement-refuge` s'affiche
            // « La renommée grandit » depuis le 2026-12-09 (décision de l'auteur) : identifiant figé.
            public const string REFUGE_NOM = "Le refuge sous les racines";
            /// L'annonce de la découverte : la proposition devient connue.
            public const string REFUGE_PROPOSE = "Sous les racines, une arche a cédé.";
            /// Ce que les égarés montrent, écrit par le narrateur (D13) : leur geste est la proposition.
            public const string REFUGE_GESTE =
                "Au fond de la Noue, les égarés tournent autour de l’arche affaissée, s’en vont, y reviennent. " +
                "L’un d’eux y a déposé une brindille.";
            public const string REFUGE_EFFET =
                "À chaque renaissance, tu te réveilleras ici, et la Noue restera ouverte au-dessus de toi. " +
                "Plus bas, tout se refermera. Les tribus, elles, seront à accueillir de nouveau.";
            public const string REFUGE_UNE_FOIS = "Se paie une fois, en mana. Ne se perd jamais.";
            public const string AMENAGER = "Aménager";
            /// Le site n'est pas rouvert dans cette vie : le bouton attend.
            public const string REFUGE_CONDITION = "Rouvre toute la Noue jusqu’à l’arche";
            /// L'annonce de la réalisation, et ce que la fiche rappelle ensuite (aucun bouton).
            public const string REFUGE_AMENAGE = "Le refuge tient, sous les racines.";
            public const string REFUGE_TIENT = "Le refuge tient : tu te réveilleras sous les racines.";
            /// #77 : le premier retour à la berge après un réveil au refuge, annoncé une fois.
            public const string PREMIER_RETOUR_A_LA_NOUE = "Les vairons s’engagent sous les racines et descendent vers le refuge.";
            // Le passage des loches (2026-12-16, #190, fiche N-4) : PROVISOIRES, comme son prix [P].
            // Il s'ouvre dans Explorer, jamais au toucher du décor.
            public const string PASSAGE_DES_LOCHES_NOM = "Passage des loches";
            /// L'état de la cavité, sur sa fiche.
            public const string CAVITE_DECOUVERTE = "Découvert";
            public const string CAVITE_OUVERTE = "Ouvert";
            /// Ce que les loches montrent, écrit par le narrateur : leur manège est l'indice.
            public const string PASSAGE_DES_LOCHES_INDICE =
                "Sous leurs terriers, les loches fouillent une fente que la vase a refermée. Derrière, l’eau continue.";
            public const string PASSAGE_DES_LOCHES_EFFET =
                "Dégage la vase : la poche s’ouvre sur le puits, les loches y entrent et en sortent, et tu peux les y rejoindre. " +
                "Dans la Noue, une amélioration de plus se propose : les galeries des loches.";
            public const string PASSAGE_DES_LOCHES_UNE_FOIS = "Se paie une fois, en mana. À la renaissance, la vase revient.";
            public const string OUVRIR = "Ouvrir";
            /// Le creux des loches n'est pas rouvert dans cette vie : le bouton attend.
            public const string PASSAGE_DES_LOCHES_CONDITION = "Rouvre la Noue jusqu’aux terriers des loches";
            /// L'annonce de l'ouverture, et ce que la fiche rappelle ensuite (aucun bouton).
            public const string PASSAGE_DES_LOCHES_OUVERT = "La vase s’écarte : le passage des loches est ouvert.";
            public const string PASSAGE_DES_LOCHES_TIENT = "La vase est dégagée : les loches vont et viennent dans leur passage.";
            public const string DEDIER = "Dédier à la pierre";
            public const string OFFRANDES_UNE = "1 offrande";
            public const string OFFRANDES_PLUSIEURS = "{0} offrandes";
            // Le générique (2026-12-02) : PROVISOIRE, d'après le Codex §4, acte IX et « Ce qui reste devant lui ».
            public const string GENERIQUE_TITRE = "Il a franchi";
            public const string GENERIQUE_TEXTE_1 =
                "C’est ici qu’il est demi-dieu. Pas la divinité : mieux, pour l’instant. Il reste localisé, " +
                "donc il peut passer et revenir. Il est le seul pont entre son monde et ce qui est au-dessus.";
            public const string GENERIQUE_TEXTE_2 =
                "Un royaume au fond d’une mare, une marraine qui lui parle enfin, un créancier de plus, " +
                "et le droit de sortir de l’eau du monde. Ce qui tient son corps ensemble, c’est son but.";
            public const string GENERIQUE_TEXTE_3 = "Il n’a pas gagné un trône. Il a obtenu un aller-retour.";
            public const string GENERIQUE_MERCI = "Merci d’avoir joué.";
            public const string GENERIQUE_CONTINUER = "La mare continue";
            /// Le préambule (2026-12-08) : son seul texte propre ; le reste est le premier chapitre.
            public const string PREAMBULE_ENTRER = "Entrer dans la mare";
            public const string PLUS_DE_ROCHE = "Il n’y a plus de roche à ouvrir ici";
            /// La percée (2026-11-25) : le creux qui ouvre un nouveau lieu.
            public const string PERCER_VERS = "Percer vers {0}";
            /// Elle se ferme tant que tout le peuple du lieu ne suit pas le héros.
            public const string RALLIER_POUR_PERCER = "Accueille d’abord {0}";

            /* — La renaissance ———————————————————————————————————————————————————— */
            public const string RENTRER_DANS_L_OEUF = "Rentrer dans l’œuf";
            public const string TOUT_RESTERA_ICI = "Tout ce qui vit ici restera ici. Ce que tu as appris te suivra.";
            public const string SOUFFLE_LAISSE = "Souffle que le vivant a laissé";
            public const string CHARGE_GARDEE = "Ce que la mare gardera de ta charge";
            public const string PLUS_DENSE = "plus dense";
            /// Revue Renaissance : le Souffle suit le plus fort débit de la vie (`GainDeSoufflePrevu`),
            /// pas le temps ; attendre seul ne le fait pas monter.
            public const string RESTER_OU_PARTIR = "Le Souffle suit le plus fort débit de cette vie : rester pour faire grandir la mare peut le faire monter, attendre seul ne le change pas. Partir maintenant fait descendre plus bas.";
            public const string SOUFFLE_APRES_LE_RETOUR = "Réserve {0} → {1} après le retour";
            public const string GAIN_NUL = "Rien encore : le débit de cette vie est resté trop faible pour laisser du Souffle. Tu peux rentrer quand même.";
            public const string RENTRER = "Rentrer";
            /// Bilan immédiat du retour (revue Renaissance) : ce que le noyau a réellement compté.
            public const string BILAN_TITRE = "Tu es revenu de l’œuf";
            public const string BILAN_SOUFFLE = "Souffle gagné : {0} (réserve {1})";
            public const string BILAN_RELIQUES = "Reliques gardées : {0}";
            public const string BILAN_FERMER = "Fermer";
            public const string RESTER = "Rester";

            /* — Les succès ———————————————————————————————————————————————————————— */
            public const string SUCCES_TITRE = "Ce qui est arrivé — {0}";
            public const string SUCCES_RIEN_ENCORE = "Rien encore. Ça vient vite.";
            public const string SUCCES_EN_CHEMIN = "En chemin";
            public const string SUCCES_PLUS_LOIN = "Plus loin";
            public const string SUCCES_EMPLACEMENTS_VIDES = "Emplacements vides";
            public const string SUCCES_MARQUE_DES_VIDES = "·";

            /* — La bibliothèque (GDD §14.8) : qui il a rencontré, ce qu'il sait ———————— */
            public const string BIBLIOTHEQUE_TRIBUS = "Ceux qu’il a rencontrés";
            public const string BIBLIOTHEQUE_SAVOIR = "Ce qu’il sait";
            public const string BIBLIOTHEQUE_FAUNE = "Ce qui vit autour";
            /// Le sommaire de la Bibliothèque (ticket #39) : un rayon par accès, et le retour.
            public const string BIBLIOTHEQUE_RETOUR = "‹ Carnet";
            public const string RAYON_CHAPITRES_UN = "1 chapitre";
            public const string RAYON_CHAPITRES = "{0} chapitres";
            public const string RAYON_NOUVEAUX = "{0} · {1} à lire";
            /// Une bête d'un lieu atteint qu'on n'a pas encore vue.
            public const string FAUNE_APERCUE = "Quelque chose bouge, qu’on n’a pas encore vu.";
            /// #88 : une bête qu'on observe en la touchant, pas encore observée.
            public const string FAUNE_A_OBSERVER = "Touche-les à la surface pour les observer de près.";
            /// #88 : la première observation, annoncée une fois.
            public const string FAUNE_OBSERVEE = "Au Carnet : {0}, observés de près."; 
            /// Une tribu d'un lieu atteint, pas encore convaincue : sa silhouette, rien d'autre.
            public const string TRIBU_APERCUE = "Une silhouette, au loin. Accueille-la pour la connaître.";
            /// Le détail d'un succès, à la demande : la condition, l'effet chiffré, la vie.
            public const string DETAIL_QUAND = "Quand : {0}";
            public const string DETAIL_EFFET = "Ce que ça change : {0}";
            public const string DETAIL_NOTE = "Noté dans ta vie n° {0}";
            public const string DETAIL_TOUCHER = "Touche pour lire le détail";
            public const string BIBLIOTHEQUE_RELIQUES = "Ce qu’il a rapporté";
            /// L'effet d'une relique trouvée, selon ce qu'elle vise. {0} : « ×1.20 ».
            public const string RELIQUE_EFFET_TRIBU = "{0} sur ce que capte {1}";
            public const string RELIQUE_EFFET_LIEU = "{0} sur les tribus {1}";
            public const string RELIQUE_EFFET_TOUT = "{0} sur toutes les tribus";
            public const string RELIQUE_MULTIPLICATEUR = "×{0}";
            /// D'où vient une relique pas encore trouvée : un indice, pas son nom.
            public const string RELIQUE_A_RAPPORTER = "Une expédition vers {0} peut la rapporter.";
            /// La vitrine : le compte des reliques trouvées, et ce que dit la fiche d'une relique manquante.
            public const string VITRINE_COMPTE = "{0} / {1}";
            /// Revue Carnet : la vitrine compte ce qui est trouvé, sans total qui trahirait le reste.
            public const string VITRINE_TROUVEES_AUCUNE = "aucune trouvée";
            public const string VITRINE_TROUVEES_UNE = "1 trouvée";
            public const string VITRINE_TROUVEES = "{0} trouvées";
            public const string RELIQUE_TENUE = "Tenue dans cette vie : son effet agit.";
            public const string RELIQUE_PAS_TENUE = "Trouvée, mais pas tenue dans cette vie : son effet n’agit pas.";
            public const string RELIQUE_TRIBU_INCONNUE = "une tribu pas encore rencontrée";
            public const string RELIQUE_TRIBUS = "Peut la rapporter : {0}.";
            /// Avant les expéditions : la relique d'un lieu atteint dort quelque part, sans plus.
            public const string RELIQUE_ENCORE_CACHEE = "Elle dort quelque part au fond {0}.";
            public const string RELIQUE_LIEU_INCONNU = "Un lieu plus profond la garde.";
            public const string RELIQUE_D_EXPLOIT_CONDITION = "Offerte quand toutes les tribus {0} atteignent le niveau {1}.";

            /* — Les expéditions (spec du 2026-11-27) : sur la fiche d'une tribu convaincue — */
            public const string EXPEDITION = "Expédition";
            /// L'annonce du déblocage des expéditions.
            public const string EXPEDITIONS_OUVERTES = "Les tribus accueillies peuvent maintenant partir en expédition.";
            /// {0} : « la Noue », {1} : « 40 min ».
            public const string PARTIR_VERS = "Partir vers {0} · {1}";
            /// Sous chaque départ (revue Expéditions §3, aperçu avant départ) : ce que la tribu
            /// rapportera, à côté de ce qu'elle aurait produit en restant — sa production est
            /// suspendue pendant le voyage. {0} : le mana promis, {1} : la production sur la durée.
            /// #65 : la fourchette (0,95 B à 1,25 B), jamais le rendement tiré.
            public const string APERCU_DU_DEPART = "De {0} à {1} au retour, au lieu de {2} en restant";
            public const string EN_EXPEDITION = "En expédition vers {0} — revient dans {1}";
            /// #41 : sur la carte des profondeurs, le lieu où une tribu voyage.
            public const string CARTE_EN_VOYAGE = "{0} y voyage — revient dans {1}";
            public const string UNE_TRIBU_EN_VOYAGE = "{0} est en voyage : une seule tribu part à la fois.";
            /// Le voyage en cours, sur la mare (ticket #43) : « Vairon › le Gour · 3 min ».
            public const string VOYAGE_SUR_LA_MARE = "{0} › {1}";
            public const string VOYAGE_RESTE = "revient dans {0}";
            public const string PEUT_RAPPORTER = "peut rapporter :";
            /// Une relique pas encore tenue dans cette vie : sa silhouette.
            public const string RELIQUE_EN_SILHOUETTE = "?";

            /* — Garder des reliques à la renaissance ———————————————————————————————— */
            public const string RELIQUES_A_GARDER = "Les reliques que tu emportes";
            public const string RELIQUES_GARDEES_SUR = "{0} / {1} choisies";
            public const string RELIQUES_GARDEES_TOUTES = "{0} choisies — tu peux toutes les emporter";
            /// Revue Renaissance (#58) : avertir sans bloquer qu'on peut encore en choisir.
            public const string RELIQUES_ENCORE_A_CHOISIR = "Encore {0} à choisir. Celles que tu ne choisis pas restent ici.";
            /// Le centième niveau d'une tribu : le seul succès dont le moment rapporte (§2.C).
            public const string EFFET_CENTIEME = "toute la mare produit {0} de plus, pour toujours";
            public const string EFFET_CREUSER = "creuser coûte {0} de moins";
            public const string EFFET_MONTER = "améliorer coûte {0} de moins";
            public const string EFFET_DEBLOQUER = "accueillir une espèce coûte {0} de moins";
            public const string EFFET_COUT = "un prix baisse de {0}";
            public const string EFFET_PORTER = "capacité de mana +{0}";
            public const string EFFET_ABSENCE = "ton absence compte {0} de plus";
            public const string EFFET_PLAFOND = "une limite monte de {0}";
            public const string EFFET_VERBE = "ton peuple fait désormais un geste seul";

            /* — Les améliorations ——————————————————————————————————————————————————— */
            public const string AMELIORATIONS_TITRE = "Améliorations de renaissance";
            public const string SOUFFLE_EN_RESERVE = "{0} de Souffle";
            public const string AMELIORER = "Améliorer";
            public const string TOUT_AMELIORER = "Tout améliorer";
            /// Revue Renaissance : l'aperçu de « Tout améliorer », lu avant de dépenser.
            public const string APERCU_TOUT_TITRE = "Ce que « Tout améliorer » ferait";
            public const string APERCU_TOUT_RANGS = "{0} → {1}";
            public const string APERCU_TOUT_BILAN = "{0} de Souffle dépensé · {1} restant";
            public const string APERCU_TOUT_RIEN = "Rien n’est payable pour l’instant.";
            public const string APERCU_TOUT_A_CHANGE = "La réserve ou les prix ont changé : voici l’aperçu à jour.";
            public const string APERCU_TOUT_CONFIRMER = "Tout améliorer";
            public const string APERCU_TOUT_ANNULER = "Annuler";
            public const string APERCU_TOUT_TRIBU_A_VENIR = "Une tribu pas encore rencontrée";
            /// Décision auteur du 2026-12-09 : les tribus inconnues en une ligne, sans nombre.
            public const string APERCU_TOUT_TRIBUS_INCONNUES = "Des tribus pas encore rencontrées";
            public const string APERCU_TOUT_RANGS_ET_COUT = "{0} → {1} · {2} de Souffle";
            public const string APERCU_TOUT_EFFET_MARE = "Toute la mare : {0} » {1} / s";
            /// #58, quatre cartes et un sous-écran des tribus rangé par lieu.
            public const string AMELIORATIONS_DES_TRIBUS = "Les tribus, une à une";
            public const string AMELIORATIONS_DES_TRIBUS_DETAIL = "Une amélioration par tribu, rangée par lieu.";
            public const string VERS_LA_SUITE = "›";
            public const string RETOUR_AUX_QUATRE = "‹ Les quatre améliorations";
            public const string PORTEE = "Portée : {0}";
            public const string PORTEE_UNE_TRIBU = "une tribu";
            public const string RANG_SEUL = "rang {0}";
            public const string TRIBU_RALLIEE = "Accueillie dans cette vie : son rang agit.";
            public const string TRIBU_CONNUE_PAS_RALLIEE = "Connue, pas encore accueillie dans cette vie : son rang l’attend.";
            public const string TRIBU_APERCUE_PAS_RALLIEE = "Aperçue, pas encore accueillie : son nom viendra avec elle.";
            public const string TRIBU_APERCUE_NOM = "Une tribu aperçue {0}";
            public const string APERCU_MULTIPLICATEUR = "×{0} » ×{1} sur ce qu’elle capte";
            public const string EFFET_DE_FOND_DE_L_EAU = "Rien ne capte encore : l’effet agira dès qu’une tribu sera accueillie.";
            /* — L'œuf en deux pages (ticket #58) ———————————————————————————————————— */
            public const string PAGE_DE_L_OEUF_RENTRER = "Préparer la renaissance";
            public const string PAGE_DE_L_OEUF_SOUFFLE = "Dépenser le Souffle";
            /// Les améliorations, rangées selon ce qu'elles touchent vraiment (leur portée au noyau).
            public const string GROUPE_TOUTE_LA_MARE = "Toute la mare";
            public const string GROUPE_UNE_ESPECE = "Une espèce à la fois";
            public const string GROUPE_TON_TOUCHER = "Ton toucher";
            public const string GROUPE_TON_SEJOUR = "Ton séjour";
            public const string GROUPE_TES_RELIQUES = "Tes reliques";
            /// L'effet réel d'un rang de plus, lu sur une copie de la partie.
            public const string APERCU_TOUCHER = "+{0} » +{1} par toucher";
            public const string APERCU_SEJOUR = "te faire à l’eau : {0} % » {1} % du temps";
            public const string APERCU_RELIQUES = "reliques gardées : {0} » {1}";
            public const string TOUTES = "toutes";
            /// Les marques du héros (ticket #20) : le portrait à points, la liste, la fiche d'une marque.
            public const string MARQUES_TITRE = "Ce que ton corps garde des lieux";
            public const string MARQUES_AUCUNE = "Aucune marque pour l’instant : ton corps n’a encore rien gardé d’un lieu.";
            public const string MARQUES_AIDE = "Touche un point du portrait, ou un nom de la liste.";
            public const string MARQUES_CORPS = "Partie du corps : {0}";
            public const string MARQUES_APPARENCE = "Apparence : {0}";
            public const string MARQUES_ORIGINE = "Origine : {0}";
            public const string MARQUES_MAGIE = "Magie : {0}";
            public const string MARQUES_EFFET = "Effet : {0}";
            public const string MARQUES_SANS_EFFET = "Sans effet sur la mare : une trace du voyage.";
            public const string MARQUES_POINT = "Marque : {0}";
            /// Ce qui n'est pas une marque : la croissance et l'éveil se lisent ailleurs.
            public const string MARQUES_NOTE_CROISSANCE = "Grandir est autre chose : c’est la forme de ton corps, pas une marque d’un lieu.";
            public const string MARQUES_NOTE_EVEIL = "L’éveil aussi : il vient de tes renaissances (runes, voile, anneau, étoiles), pas des lieux.";
            /// Le tiroir « Toi » : ce que le héros a appris, et ce qui vient ensuite.
            public const string SAVOIR_TITRE = "Tes habitudes";
            /// D (#164) : la pause générale des automatismes.
            public const string AUTOMATISMES_PAUSE = "Tout faire à la main";
            public const string AUTOMATISMES_REPRISE = "Laisser faire tes habitudes";
            public const string AUTOMATISMES_EN_PAUSE = "Rien ne se fait seul : tes demandes attendent.";
            public const string SAVOIR_RIEN_ENCORE = "Rien encore. Ça vient en faisant.";
            public const string SAVOIR_PROCHAIN = "Encore {0} espèces à accueillir, et tu prendras une habitude de plus.";
            public const string SAVOIR_PROCHAIN_UN = "Encore une espèce à accueillir, et tu prendras une habitude de plus.";
            public const string AMELIORER_UNE_ESPECE = "Améliorer {0}";
            public const string JAMAIS = "jamais";
            public const string FOIS = "{0} fois";

            /* — L’onglet Débloquer : lieux, bonus de lieu, techniques (spec du 2026-10-10) */
            public const string DEBLOQUER = "Débloquer";
            /* Arbitrage du 2026-12-09 (ticket #32) : Explorer ne garde que les destinations. */
            public const string SOUS_TITRE_DEBLOQUER = "La carte, les lieux atteints, et ce qu’il faut pour aller plus loin";
            /* Ticket #32, arbitrage du 2026-12-09 : la gestion locale dans Mare, deux onglets. */
            public const string MARE_TERRITOIRE_GERE = "Territoire géré : {0}";
            public const string MARE_CONTEXTE = "Observé : {0} · Héros : {1}";
            public const string MARE_OBSERVER_LE_TERRITOIRE = "Observer ce territoire";
            public const string PAGE_DE_LA_MARE_TRIBUS = "Tribus";
            public const string PAGE_DE_LA_MARE_AMELIORATIONS = "Améliorations";
            public const string PORTEE_PARTOUT = "Tous les lieux";
            public const string REDUCTION_NIVEAU = "Niveau {0} / {1}";
            /// L'en-tête d'une amélioration de lieu (2026-12-23) : le gain réel du prochain rang, puis ce qu'elle touche.
            public const string GAIN_DE_PRODUCTION = "+{0}\u00A0mana/s (+{1}\u00A0%)";
            public const string MOINS_D_UN_DIXIEME = "< 0,1";
            public const string GAIN_CREUSER = "creuser : {0} » {1}";
            public const string GAIN_AMELIORER = "améliorer {0} : {1} » {2}";
            public const string GAIN_ACCUEILLIR = "accueillir {0} : {1} » {2}";
            public const string GAIN_GRANDIR = "grandir : {0} » {1}";
            public const string PORTEE_TRIBUS_DU_LIEU = "tribus {0} +{1}\u00A0%/\u2060rang";
            public const string PORTEE_TRIBUS_PARTOUT = "toutes les tribus +{0}\u00A0%/\u2060rang";
            public const string PORTEE_GESTE_DANS = "{0} dans {1} −{2}\u00A0%/\u2060rang";
            public const string PORTEE_GESTE_PARTOUT = "{0} partout −{1}\u00A0%/\u2060rang";
            public const string GESTE_CREUSER = "creuser";
            public const string GESTE_ACCUEILLIR = "accueillir";
            public const string GESTE_AMELIORER = "améliorer";
            public const string GESTE_GRANDIR = "grandir";
            /// L'effet réel d'un rang de plus (`Reductions.De`) : le geste touché, avant » après.
            public const string REDUCTION_CREUSER = "Prochaine descente : {0} » {1}";
            public const string REDUCTION_CREUSER_ACTUEL = "Prochaine descente : {0}";
            public const string REDUCTION_AMELIORER = "Améliorer {0} : {1} » {2}";
            public const string REDUCTION_AMELIORER_ACTUEL = "Améliorer {0} : {1}";
            public const string REDUCTION_ACCUEILLIR = "Accueillir {0} : {1} » {2}";
            public const string REDUCTION_ACCUEILLIR_ACTUEL = "Accueillir {0} : {1}";
            public const string REDUCTION_GRANDIR = "Grandir : {0} » {1}";
            public const string REDUCTION_GRANDIR_ACTUEL = "Grandir : {0}";
            public const string REDUCTION_CAPTER = "Tes tribus captent : {0} » {1} par seconde";
            public const string REDUCTION_CAPTER_ACTUEL = "Tes tribus captent : {0} par seconde";
            public const string LIEUX_ATTEINTS = "{0} sur {1} atteints";
            public const string LIEU_OUVERT = "ouvert";
            /// #41 (revue Exploration) : la fiche d'un lieu atteint — ses tribus, et où aller.
            public const string TRIBUS_ACCUEILLIES = "Tribus accueillies : {0} / {1}";
            public const string LIEU_VISITER = "Visiter";
            /// #41 : replier ou montrer la miniature du lieu, dans sa fiche (volet intermédiaire).
            public const string LIEU_REPLIER_LA_CARTE = "Replier la carte";
            public const string LIEU_VOIR_LA_CARTE = "Voir la carte du lieu";
            /// #99 : ce que « Le chemin connu » a refait seul, une fois par vie.
            public const string CHEMIN_REFAIT = "Ton chemin se refait seul : {0}, {1}.";
            public const string CHEMIN_UN_CREUX = "1 creux";
            public const string CHEMIN_CREUX = "{0} creux";
            public const string CHEMIN_UNE_TRIBU = "1 tribu";
            public const string CHEMIN_TRIBUS = "{0} tribus";
            public const string LIEU_SA_MARQUE = "Sa marque, sur toi : {0}";
            public const string LIEU_SES_AMELIORATIONS = "Ses améliorations";
            public const string LIEU_AU_CARNET = "Au Carnet";
            public const string MAITRISE = "Maîtrise";
            public const string MAITRISE_SUR = "{0} / {1}";
            public const string BONUS_S_OUVRE_A = "s’ouvre à la maîtrise {0}";
            /// #190 : un bonus qui attend sa cavité, nommée seulement quand elle est découverte.
            public const string BONUS_S_OUVRE_AVEC_LE_PASSAGE = "s’ouvre avec le passage des loches (Explorer)";
            /// #30 : ce que le prochain achat d'une amélioration de la Noue change dans le lieu
            /// (`docs/etudes/2026-12-09-noue-elargie.md`, §3 et §4). Une description, pas un bonus.
            public const string DANS_LA_NOUE_VASE = "Dans la Noue : un terrier de loches de plus.";
            public const string DANS_LA_NOUE_HERBIER = "Dans la Noue : des herbes de plus sur les corniches.";
            public const string DANS_LA_NOUE_RACINES = "Dans la Noue : une racine de plus pend de la berge.";
            public const string DANS_LA_NOUE_EAU_CALME = "Dans la Noue : plus d’étincelles de Sève dans l’eau.";
            public static readonly string[] LA_NOUE_S_ELARGIT =
            {
                "Et la Noue s’élargit : sa paroi gauche s’ouvre en fente.",
                "Et la Noue s’élargit : la fente devient un bras d’eau.",
                "Et la Noue s’élargit : le bras devient un bassin habité.",
            };
            public const string AVANT_D_ELARGIR_UN = "Encore une amélioration de la Noue avant qu’elle s’élargisse.";
            public const string AVANT_D_ELARGIR = "Encore {0} améliorations de la Noue avant qu’elle s’élargisse.";
            public const string LIEU_FERME_CONDITION = "s’ouvre au fond de {0}, quand tout son peuple te suit";
            public const string BONUS_DU_LIEU_EXPLIQUE = "Elles ne valent que pour leur lieu, et pour cette vie.";
            public const string RANG_SUR = "rang {0} / {1}";
            public const string ACHETER = "Acheter";
            public const string AU_MAXIMUM = "max";
            public const string VERROUILLE = "fermé";
            public const string AUCUN_BONUS_DE_LIEU = "aucun bonus de lieu";
            public const string BONUS_DE_LIEU_RANGS = "{0} rangs de bonus de lieu";
            public const string AUCUNE_RELIQUE_VISEE = "aucune relique ne la vise";
            public const string UNE_RELIQUE_VISEE = "1 relique la vise";
            public const string RELIQUES_VISEES = "{0} reliques la visent";
            public const string EN_VOYAGE_NE_CAPTE_RIEN = "en voyage, elle ne capte rien";
            /// L'échelle de production, quand elle n'est plus neutre : le rythme de toute la partie.
            public const string RYTHME_DE_TOUTE_LA_MARE = "le rythme de toute la mare";

            /* — Le dock : un mot sous chaque icône, qui tient sous le pouce ————————— */
            /* Codex v1.6 (2026-12-08) : les libellés de navigation validés. Les identifiants
               internes (Tiroir.Toi, Especes, Journal, Debloquer, Pause) ne changent pas. */
            public const string DOCK_TOI = "Héros";
            /* Arbitrage du 2026-12-09 (ticket #32) : « Mare » remplace « Tribus » ; les tribus
               en sont le premier onglet. Le tiroir garde son identifiant `Especes`. */
            public const string DOCK_MARE = "Mare";
            public const string DOCK_EXPLORER = "Explorer";
            public const string EXPLORER_LA_CARTE = "Voir la carte des profondeurs";
            public const string DOCK_JOURNAL = "Carnet";
            public const string DOCK_OEUF = "L’œuf";

            /* — Ce qu'un tiroir dit sous son titre ————————————————————————————————— */
            public static readonly string SOUS_TITRE_TOI = Constantes.CONTENANCE_ACTIVE ? "Ton mana par seconde, et ce que rester t’a déjà gagné" : "Ton mana par seconde, tes habitudes, d’où viennent tes chiffres";
            public const string SOUS_TITRE_ESPECES = "Ceux qui vivent ici, et ce qui améliore le lieu";
            public const string SOUS_TITRE_OEUF = "Ce que tu emportes, ce que tu laisses";
            public const string SOUS_TITRE_JOURNAL = "Ceux qu’il a rencontrés, ce qu’il sait";

            /* — L’écran d’accueil (spec du 2026-10-08) ————————————————————————————— */
            public const string ACCUEIL_SOUS_TITRE = "Une mare, un poisson, et tout le temps du monde";
            public const string COMMENCER = "Commencer";
            public const string CONTINUER = "Continuer";
            public const string QUITTER = "Quitter";
            public const string ACCUEIL_MANA = "{0} de mana";
            /// Refonte UI, phase 5 : la ligne de la partie sur l'accueil (« ta partie · il y a 2 h »).
            public const string ACCUEIL_ABSENT = "il y a {0}";
            public const string ACCUEIL_TA_PARTIE = "ta partie";
            /// Le bouton de l'accueil, à côté de Réglages (maquette) ; le tiroir garde son titre long.
            public const string ACCUEIL_SAUVEGARDE = "Sauvegarde";
            /* Ticket #48 : quel build tourne. */
            public const string VERSION_DU_BUILD = "version {0} · {1} · {2} UTC";
            public const string VERSION_LOCALE = "version {0} · build local, sans identité";
            public const string VERSION_NON_COMMITEE = "{0} · non commité";
            public const string A_PROPOS = "À propos";
            /* Ticket #56 : pourquoi un achat attend, sans survol ni bouton gris muet. */
            public const string RAISON_MANQUE_ATTENTE = "Manque {0} · environ {1}";
            public const string RAISON_MANQUE_TRES_LONG = "Manque {0} · plus d’un mois d’attente";
            public const string RAISON_PRODUCTION_NULLE = "Manque {0} · rien ne produit encore : touche l’eau ou accueille un banc";
            public const string RAISON_CONTENANCE = "Plus que la mare ne peut contenir dans cette vie : la renaissance l’agrandit";
            public const string RAISON_SOUFFLE = "Manque {0} · le Souffle se gagne en rentrant dans l’œuf";
            public const string RAISON_MAXIMUM = "Au maximum";
            /// 2026-12-23, sans capacité : la partie piétine au mur et l'attente est longue.
            public const string RAISON_OU_RENAITRE = " · l’œuf peut aussi t’accueillir";
            public const string RAISON_RENAITRE_SEULE = "Long à réunir · l’œuf peut t’accueillir";
            /* Ticket #50 : ce qu’on sait de la dernière sauvegarde, et rien de plus. */
            public const string SAUVEGARDE = "Sauvegarde";
            public const string SAUVEGARDE_DETAIL = "La partie s’enregistre d’elle-même, souvent, et quand tu quittes l’écran.";
            public const string SAUVEGARDE_AUCUNE = "Pas encore enregistrée pendant cette séance.";
            public const string SAUVEGARDE_EN_COURS = "Écrite à {0}, enregistrement dans le navigateur en cours…";
            public const string SAUVEGARDE_ENREGISTREE = "Enregistrée à {0}.";
            public const string SAUVEGARDE_ECHEC_ECRITURE = "L’écriture a échoué à {0} : la sauvegarde précédente est intacte, nouvel essai sous peu.";
            public const string SAUVEGARDE_ECHEC_NAVIGATEUR = "Écrite à {0}, mais le navigateur ne l’a pas confirmée (stockage plein, navigation privée ou bloquée ?).";
            public const string SAUVEGARDE_DERNIERE_SURE = "{0} Dernière confirmée à {1}.";
            /* Ticket #40 : l'objectif de la mare, un seul, tiré de l'état. */
            public const string OBJECTIF = "Objectif";
            public const string OBJECTIF_PREMIERE_TRIBU = "Accueillir un premier banc";
            public const string OBJECTIF_RALLIER = "Accueillir {0} pour percer vers {1}";
            public const string OBJECTIF_PERCER = "Percer vers {0}";
            public const string OBJECTIF_EXPLORER = "Explorer {0} jusqu’au bout";
            public const string OBJECTIF_EXPLORER_DERNIER = "Creuser {0} jusqu’au bout";
            public const string OBJECTIF_RENAISSANCE = "La roche résiste : rentrer dans l’œuf";
            public static readonly string OBJECTIF_PIERRE = Constantes.CONTENANCE_ACTIVE
                ? "Remplir la mare pour la dédier à la pierre"
                : "Réunir l’offrande pour la pierre";
            public const string OBJECTIF_COMPTE = "{0} / {1}";
            /// Le prix du prochain pas (complément UI/UX V2 de #40), arrondi vers le haut.
            public const string OBJECTIF_PRIX = "{0} mana";
            public const string OBJECTIF_OUVRIR = "Ouvrir";
            public const string OBJECTIF_REPLIER = "Replier l’objectif";

            /* — Le tiroir des réglages (spec du 2026-10-08) ———————————————————————— */
            public const string REGLAGES = "Réglages";
            public const string SOUS_TITRE_REGLAGES = "Le son, l’écran, et ce qui t’aide à jouer";
            public const string OUI = "Oui";
            public const string NON = "Non";
            public const string POURCENT_DU_REGLAGE = "{0} %";
            public const string VOLUME_GENERAL = "Volume général";
            public const string VOLUME_MUSIQUE = "Musique";
            public const string VOLUME_EFFETS = "Effets";
            public const string COUPER_LE_SON = "Couper le son";
            public const string SE_TAIRE_DERRIERE = "Se taire quand le jeu passe derrière";
            public const string FORMAT_D_AFFICHAGE = "Format de l’écran";
            public const string FORMAT_DETECTE = "Reconnu : {0}";
            public const string FORMAT_AUTO = "Auto";
            public const string FORMAT_TELEPHONE = "Téléphone";
            public const string FORMAT_TABLETTE = "Tablette";
            public const string FORMAT_PC = "PC";
            public const string TAILLE_DE_L_INTERFACE = "Taille de l’interface";
            public const string PLEIN_ECRAN = "Plein écran";
            public const string IMAGES_PAR_SECONDE = "Images par seconde";
            public const string IMAGES_SANS_LIMITE = "Sans limite";
            public const string IMAGES_DETAIL = "Moins d’images, c’est moins de batterie.";
            public const string NOTATION = "Les grands nombres";
            public const string ANNONCES_DE_SUCCES = "Annoncer les succès";
            public const string ANNONCES_DETAIL = "Ils arrivent toujours dans le Journal.";
            /// Ticket #21 : le guidage des premiers gestes, visuel, qu'on peut couper et rallumer.
            public const string INDICATIONS = "Indications des premiers gestes";
            public const string INDICATIONS_DETAIL = "Des lueurs montrent ce qui se passe et où aller, jusqu’à la première descente.";
            /// Ticket #40 : l'objectif de la mare est facultatif, éteint tant qu'on ne l'allume pas.
            public const string OBJECTIF_AFFICHE = "Objectif sur la mare";
            public const string OBJECTIF_AFFICHE_DETAIL = "Une ligne discrète sous le nom du lieu pour te rappeler où aller. Éteint par défaut.";
            public const string EFFACER_LA_PARTIE = "Effacer la partie";
            public const string EFFACER_DETAIL = "Tout recommence. Une copie de ta partie est gardée à côté de la sauvegarde.";
            public const string EMPORTER_LA_PARTIE = "Emporter ta partie";
            public const string EMPORTER_DETAIL = "Un code qui contient toute ta partie. Garde-le, ou colle-le sur un autre appareil.";
            public const string COPIER_LE_CODE = "Copier le code";
            public const string CODE_COPIE = "Copié.";
            /// #50 : le presse-papiers n'a pas confirmé — le code est là, à sélectionner.
            public const string CODE_A_SELECTIONNER = "Le code est ci-dessous : sélectionne-le pour le copier.";
            /// #48 : le commit complet, sélectionnable, pour un signalement.
            /// Revue #66 : le format reconnu de l'écran, et celui qui est choisi.
            public const string A_PROPOS_FORMAT = "Écran reconnu : {0} · choisi : {1}";
            public const string A_PROPOS_COMMIT = "Commit complet";
            public const string REPRENDRE_UN_CODE = "Reprendre une partie";
            public const string REPRENDRE_DETAIL = "Colle un code ici. Il remplace ta partie ; une copie de celle-ci est gardée à côté de la sauvegarde.";
            public const string REPRENDRE_CE_CODE = "Remplacer ma partie";
            /// #50, revue #66 : le code se lit d'abord, sans rien écrire.
            public const string LIRE_CE_CODE = "Lire ce code";
            public const string CODE_CONTIENT = "Ce code contient";
            public const string CODE_AVANT_DE_REMPLACER = "Ta partie actuelle sera remplacée. Pour pouvoir y revenir ailleurs, copie d’abord son code (Emporter ta partie, juste au-dessus).";
            public const string ANNULER = "Annuler";
            /// #138 (Q29) : les rappels hors du jeu, facultatifs, désactivés par défaut. Sans reproche.
            public const string RAPPEL_EXPEDITION = "Une expédition est rentrée à la mare.";
            public const string RAPPEL_CREUX_PAYABLE = "Le prochain creux devrait être payable (estimation).";
            /// #52 : la mesure des performances, à la demande.
            public const string MESURER_LES_PERFORMANCES = "Mesurer les performances";
            public const string MESURER_DETAIL = "Affiche la fluidité et la mémoire en haut de l’écran. Le relevé envoyé ensuite emporte la mesure.";
            public const string LANCER_LA_MESURE = "Lancer la mesure";
            public const string ARRETER_LA_MESURE = "Arrêter la mesure";
            public const string ENVOYER_LE_RELEVE = "Envoyer le relevé";
            public const string ENVOYER_DETAIL = "Pour mesurer la partie : envoie au PC ce que le jeu a noté.";
            public const string ENVOI_EN_COURS = "Envoi…";
            public const string RELEVE_ENVOYE = "Envoyé au PC.";
            public const string RELEVE_TELECHARGE = "Pas de PC : téléchargé sur l'appareil.";
            public const string RELEVE_ECRIT = "Écrit dans {0}";
            public const string RELEVE_ECHEC = "L'envoi a échoué.";
            public const string CODE_VIDE = "Colle d’abord un code.";
            public const string CODE_INCONNU = "Ce texte n’est pas un code de partie.";
            public const string CODE_ABIME = "Ce code est incomplet ou abîmé : rien n’a changé.";
            /// #137 (Q24) : le fichier, à côté du code.
            public const string ENREGISTRER_UN_FICHIER = "Enregistrer dans un fichier";
            public const string FICHIER_ENREGISTRE = "Fichier enregistré : {0}";
            public const string FICHIER_TELECHARGE = "Fichier téléchargé.";
            public const string FICHIER_ECHEC = "Le fichier n’a pas pu être écrit.";
            public const string OUVRIR_UN_FICHIER = "Ouvrir un fichier";
            public const string FICHIERS_DU_DOSSIER = "Fichiers trouvés dans {0}";
            public const string AUCUN_FICHIER = "Aucun fichier de partie dans {0}. Places-y un fichier exporté, puis réessaie.";
            public const string FICHIER_CONTIENT = "Ce fichier contient";
            public const string FICHIER_VIDE = "Ce fichier est vide.";
            public const string FICHIER_INCONNU = "Ce fichier n’est pas une partie d’IdlePond.";
            public const string FICHIER_ABIME = "Ce fichier est incomplet ou abîmé : rien n’a changé.";
            public const string PARTIE_REPRISE_DU_FICHIER = "La partie reprend du fichier choisi.";
            public const string PARTIE_REPRISE_DU_CODE = "La partie reprend du code collé.";
            public const string PARTIE_REPRISE_DU_SECOURS = "Ta sauvegarde ne se lisait plus : la partie reprend de sa dernière copie.";
            public const string RETABLIR_LES_REGLAGES = "Rétablir les réglages";
            /// Revue #66, §4 et §7 : une aide courte, consultable sans rien rejouer. Les premiers
            /// gestes seulement, rien de ce que la mare n'a pas encore montré.
            public const string AIDE_COURTE = "Aide courte";
            public const string AIDE_TOUCHER = "Touche l’eau : chaque toucher donne du mana.";
            public const string AIDE_COMPAGNONS = "Les espèces que tu accueilles produisent du mana seules, même quand tu es loin.";
            public const string AIDE_CREUSER = "Quand le mana suffit, creuser ouvre le fond de la mare.";
            public const string AIDE_MENU = "La roue ouvre le menu : les réglages, et d’autres façons de regarder la mare.";
            public const string RETABLIR_DETAIL = "Le son, l’écran et l’aide reviennent à leurs valeurs d’origine. Ta partie n’est pas touchée.";

            /* — Les six catégories des réglages (revue Accueil et réglages, #66) ———————— */
            public const string CATEGORIE_SON = "Son et vibrations";
            public const string CATEGORIE_SON_DETAIL = "Volumes, silence, vibrations";
            public const string CATEGORIE_AFFICHAGE = "Affichage et performances";
            public const string CATEGORIE_AFFICHAGE_DETAIL = "Format de l’écran, images par seconde, énergie";
            public const string CATEGORIE_EXPERIENCE = "Expérience de jeu";
            public const string CATEGORIE_EXPERIENCE_DETAIL = "Grands nombres, annonces, indications, confirmations";
            public const string CATEGORIE_ACCESSIBILITE = "Accessibilité";
            public const string CATEGORIE_ACCESSIBILITE_DETAIL = "Taille de l’interface, contraste, mouvement";
            public const string CATEGORIE_SAUVEGARDE = "Sauvegarde et données";
            public const string CATEGORIE_SAUVEGARDE_DETAIL = "État de la sauvegarde, code de partie, nouvelle partie";
            public const string CATEGORIE_A_PROPOS = "À propos";
            public const string CATEGORIE_A_PROPOS_DETAIL = "Version du jeu, relevé pour le diagnostic";
            public const string REGLAGES_RETOUR = "‹ Tous les réglages";
            /// L'aperçu de l'accessibilité : des valeurs d'exemple, dites comme telles.
            public const string APERCU_ACCESSIBILITE = "Aperçu, avec des valeurs d’exemple";
            public const string APERCU_TEXTE = "Un texte de l’interface, à cette taille et à ce contraste.";
            /// Ticket #50 : sauvegarder sur demande, et ce que « sur cet appareil » veut dire.
            public const string SAUVEGARDER_MAINTENANT = "Sauvegarder maintenant";
            public const string SAUVEGARDE_EN_COURS_BOUTON = "Sauvegarde…";
            public const string SAUVEGARDE_STOCKAGE = "Ta partie est gardée sur cet appareil, dans ce jeu ou ce navigateur. Effacer les données du site ou de l’application l’efface aussi : emporte son code pour la garder ailleurs.";
            public const string RECOMMENCER = "Recommencer";
            /// Les améliorations au Souffle en chiffres (2026-12-23) : par rang, puis en tout.
            public const string CHIFFRES_DE_L_EAU = "Toutes les tribus +{0}\u00A0% par rang, additionné · en tout +{1}\u00A0%";
            public const string CHIFFRES_DE_L_EAU_RANG_ZERO = "Toutes les tribus +{0}\u00A0% par rang, additionné";
            public const string CHIFFRES_D_UNE_TRIBU = "Cette tribu ×{0} par rang, multiplié · en tout ×{1}";
            public const string CHIFFRES_D_UNE_TRIBU_RANG_ZERO = "Cette tribu ×{0} par rang, multiplié";
            public const string CHIFFRES_DU_TOUCHER = "Un toucher rapporte ×{0} par rang, multiplié · en tout ×{1}";
            public const string CHIFFRES_DU_TOUCHER_RANG_ZERO = "Un toucher rapporte ×{0} par rang, multiplié";
            public const string TOUT_EFFACER = "Tout effacer";
            public const string TOUT_EFFACER_DETAIL = "La partie, ses copies de secours, tes réglages et le dernier regard sur la mare : l’appareil revient comme au premier lancement. Rien n’est gardé ; seuls les fichiers que tu as exportés restent.";
            public const string EFFACER_AVANT = "Avant d’effacer, copie le code de ta partie si tu veux pouvoir la reprendre : la copie gardée à côté reste sur cet appareil.";
            public const string ENVOYER_CONTENU = "Le relevé contient ta partie et ce que le jeu a noté pendant tes séances. Il ne part que quand tu touches ce bouton.";
            /// L'accueil (#66) : la gestion de la partie, à l'écart du bouton principal.
            public const string ACCUEIL_GERER_LA_PARTIE = "Sauvegarde et données";
            public const string ACCUEIL_ILLISIBLE = "Ta sauvegarde n’a pas pu être lue. Elle est mise de côté, intacte : rien n’a été effacé. Tu peux reprendre une partie par son code dans Sauvegarde et données.";
            /// Le menu (#66) : l'état d'un réglage rapide se lit, pas seulement sa couleur.
            public const string BASCULE_ETAT = "{0} : {1}";

            /* — Le menu pause et ses réglages (2026-12-01) ——————————————————————————— */
            public const string PAUSE = "Menu";
            public const string PAUSE_SOUS_TITRE = "La mare continue de vivre pendant ce temps.";
            public const string REPRENDRE = "Reprendre";
            /// Les vues de la mare (ticket #46), depuis la pause.
            public const string CONTEMPLER_LA_MARE = "Contempler la mare";
            public const string AFFICHAGE_MINIMAL = "Affichage minimal";
            public const string REVENIR_A_LA_MARE = "Revenir";
            /// Revue #66 : les gestes de cadrage, à la demande, dans les vues réduites.
            public const string CADRER_LA_VUE = "Cadrer";
            public const string CADRER_FINI = "Masquer le cadrage";
            public const string ECRAN_D_ACCUEIL = "Écran d’accueil";
            public const string REGLAGES_RAPIDES = "En un geste";
            public const string SON_COUPE = "Son coupé";
            public const string VIBRATIONS = "Vibrations";
            public const string VIBRATIONS_DETAIL = "Au toucher de la mare, et quand il se passe quelque chose de grand.";
            public const string ECONOMIE_D_ENERGIE = "Économie d’énergie";
            public const string ECONOMIE_DETAIL = "30 images par seconde au plus, et 15 quand personne ne joue depuis vingt secondes. La partie avance pareil.";
            public const string ECRAN_ALLUME = "Écran toujours allumé";
            public const string ECRAN_ALLUME_DETAIL = "Le téléphone ne se met pas en veille tant que la mare est devant toi.";
            public const string CONFIRMER_LA_RENAISSANCE = "Confirmer avant de rentrer dans l’œuf";
            public const string CONFIRMER_LA_RENAISSANCE_DETAIL = "Sans, un seul toucher suffit pour renaître.";
            public const string RACCOURCIS_CLAVIER = "Raccourcis clavier";
            public const string RACCOURCIS_DETAIL = "Échap répond toujours : il ouvre la pause et referme ce qui est ouvert.";
            public const string RACCOURCI_PAUSE = "Menu, ou fermer";
            public const string RACCOURCI_CREUSER = "Creuser plus bas";
            public const string TOUCHE_ECHAP = "Échap";
            public const string TOUCHE_ESPACE = "Espace";
            public const string TOUCHE_ENTREE = "Entrée";
            public const string RACCOURCI_CONTINUER = "Continuer, sur l’écran d’accueil";
            public const string TOUCHER_POUR_CONFIRMER = "Toucher encore pour confirmer";
            public const string MOUVEMENT_REDUIT = "Réduire les animations";
            public const string CONTRASTE_RENFORCE = "Contraste renforcé";

            /* — Le tiroir « Toi » ——————————————————————————————————————————————————— */
            public const string GAIN_DU_SEJOUR = "Rester t’a gagné";
            public const string POURCENT_DE_CONTENANCE = "+{0} % de capacité de mana";
            public const string FICHE_CAPTATION = "Mana par seconde";
            public const string FICHE_CONTENANCE = "Capacité de mana";
            /// Ticket #23 (2026-12-07) : la jauge de la barre a un nom, et la fiche dit ce qu'elle mesure.
            public const string JAUGE_DE_CONTENANCE = "capacité de mana : {0}";
            public const string FICHE_CONTENANCE_DETAIL = "C’est le plus de mana que tu peux garder à la fois : au-delà, il se perd dans l’eau. Rester auprès d’elle l’agrandit.";
            public const string FICHE_PAR_TOUCHER = "Par toucher";
            public const string FICHE_RETOURS = "Retours dans l’œuf";
            /// D'où viennent les chiffres de la fiche (ticket #47) : les termes du noyau.
            public const string EXPLICATIONS_TITRE = "D’où viennent tes chiffres";
            /// L'historique des vies (ticket #45), lu sur les relevés de la renaissance.
            public const string VIES_TITRE = "Tes vies";
            public const string VIE_ACTUELLE = "Cette vie";
            public const string VIE_NUMERO = "Vie n° {0}";
            public const string VIE_DETAIL = "{0} · {1} · au plus fort {2} / s";
            public const string VIE_SOUFFLE = "+{0} de Souffle";
            public const string VIES_NOTE = "Temps de jeu de chaque vie, absences créditées comprises.";
            public const string VIES_SANS_RELEVE_UNE = "Une vie plus ancienne n’a pas laissé de relevé.";
            public const string VIES_SANS_RELEVE = "{0} vies plus anciennes n’ont pas laissé de relevé.";
            public const string VIES_NON_MONTREES = "Et {0} vies plus anciennes, gardées mais non montrées ici.";
            public const string EXPLICATIONS_TOTAL = "= {0}";
            /// Ticket #47 (revue Alevin) : le multiplicateur global du héros et la production effective.
            public const string EXPLICATIONS_TOTAL_PAR_SECONDE = "= {0} par seconde, tribus et eau comprises";
            public const string EXPLICATIONS_HEROS_MULTIPLIE = "Le héros ne produit rien lui-même : son niveau multiplie tout ce que captent les tribus et l’eau.";
            public const string EXPLICATIONS_SATUREE = "Capacité pleine : ce qui arrive en plus se perd dans l’eau, jusqu’à ce que tu dépenses.";
            public const string TERME_CONTENANCE_GARDEE = "contenance_gardee";
            public const string TERME_ACQUIS_DE_SEJOUR = "acquis_de_sejour";
            public const string SOURCE_RENAISSANCES = "fixée à ta dernière renaissance";
            public const string SOURCE_SEJOUR = "ce que rester a ajouté, perdu en rentrant sauf ce qui se fixe";
            public const string SOURCE_SAVOIR = "une habitude prise";
            /// Ticket #47 : sur quoi une ligne agit, et combien de temps elle tient.
            public const string PORTEE_TOUTE_LA_MARE = "toute la mare";
            public const string PORTEE_UNE_TRIBU_OU_UN_LIEU = "une tribu ou un lieu";
            public const string PORTEE_LE_TOUCHER = "le toucher";
            public const string DUREE_PERMANENT = "permanent";
            public const string DUREE_CETTE_VIE = "cette vie seulement";
            public const string NATURE_DE_LIGNE = "{0} · {1}";
            public const string EXPLICATIONS_LEGENDE = "Chaque ligne dit d’où elle vient, sur quoi elle agit et si elle survit à une renaissance. Le produit des lignes est le total.";

            /* — Le tiroir « Espèces » ———————————————————————————————————————————————— */
            public const string CRAN_ET_DEBIT = "Niveau {0} · ";
            public const string CRANS_ET_DEBIT = "Niveau {0} · ";
            /// Sans « Compter les siens » : ce qu'une espèce donne, en pente (part du tout).
            public const string PENTE_L_ESSENTIEL = "l’essentiel";
            public const string PENTE_BONNE_PART = "une bonne part";
            public const string PENTE_UN_PEU = "un peu";
            public const string PENTE_PRESQUE_RIEN = "presque rien";
            public const string PENTE_RIEN_ENCORE = "rien encore";
            public const string PROCHAIN_SEUIL = "Production ×{0} au niveau {1}";
            /// Les stades des tribus (option D, 2026-12-17) : le seuil qui change aussi le dessin
            /// de la troupe le dit, sur la même ligne.
            public const string SEUIL_ET_STADE = "{0}, et la tribu {1}";
            public const string TRIBU_S_EVEILLE = "s’éveille";
            public const string TRIBU_S_ORGANISE = "s’organise";
            public const string TRIBU_SE_CIVILISE = "se civilise";
            /// Ticket #57 : le lot payable s'arrête avant le seuil.
            public const string LOT_EN_DECA = "{0} · ce lot s’arrête au niveau {1}";
            /// Ticket #57 : la comparaison, optionnelle, sous les filtres des espèces.
            public const string COMPARER = "Comparer les tribus";
            public const string COMPARER_FERMER = "Fermer la comparaison";
            public const string COMPARER_TRIER = "Trier par";
            public const string TRI_PROFONDEUR = "Profondeur";
            public const string TRI_PRODUCTION = "Production";
            public const string TRI_NIVEAU = "Niveau";
            public const string TRI_PRIX = "Prix";
            public const string TRI_SEUIL = "Proche du seuil";
            public const string TRI_AMORTISSEMENT = "Amortissement";
            public const string COMPARER_NIVEAU = "niveau {0}";
            public const string COMPARER_PRIX = "+1 niveau : {0}";
            public const string COMPARER_GAIN = "+{0} mana/s";
            public const string COMPARER_GAIN_NUL = "aucun gain";
            public const string COMPARER_PART = "{0} % de ta production";
            public const string COMPARER_AMORTI = "remboursé en ~{0}";
            public const string COMPARER_SEUIL = "seuil dans {0} niveaux";
            public const string COMPARER_SEUIL_UN = "seuil au prochain niveau";
            public const string COMPARER_HORS_DE_PORTEE = "pas encore payable";
            public static readonly string COMPARER_HYPOTHESES =
                "Un niveau à la fois, mesuré sur la mare d’à présent. L’amortissement est brut : prix divisé par le gain, " +
                (Constantes.CONTENANCE_ACTIVE ? "sans la contenance qui déborde, " : "") +
                "sans le toucher, ni les creux et les bonus qui changeront la donne. " +
                "Aucune réponse n’est la bonne pour tous : c’est un regard, pas un conseil.";
            /// Les aperçus d'achat (ticket #19, 2026-12-07) : ce qu'un achat ferait, avant de payer.
            /// Le débit est le total, celui de la barre.
            public const string APERCU_DEBIT = "+{0} » +{1} / s";
            public const string APERCU_CRAN = "niveau {0}";
            /// Ticket #31 : la production de l'espèce seule, distincte du débit de la mare.
            public const string PRODUCTION_DE_L_ESPECE = "Production : {0} mana/s";
            public const string APERCU_PRODUCTION = "production {0} » {1} mana/s";
            public const string APERCU = "{0} · {1}";
            public const string APERCU_MANQUE = "il manque {0}";
            /// Sous « Creuser plus bas » : l'autre achat qu'on pourrait faire, qui ouvre Espèces.
            /// « ou » seulement quand la descente est proposée au-dessus.
            public const string APERCU_OU = "ou {0}";
            public const string APERCU_A_RALLIER = "accueillir le banc · {0}";
            public const string APERCU_MONTER = "améliorer {0} · {2} · niveau {1}";
            /// L'achat fait, dans la carte de l'espèce (ticket #25) : le cran atteint, le débit.
            public const string ACHAT_CONFIRME = "Niveau {0} · production {1} » {2} mana/s";
            public const string TOUS_LES_SEUILS = "tous les seuils franchis";
            public const string CONVAINCUS_SUR = "{0} / {1}";
            public const string JUSQU_A = "jusqu’à {0}";
            public const string A_PROFONDEUR = "à {0}";
            /* — Revisiter ce qu’on a creusé (tickets #28, #29) ———————————————————— */
            public const string VISITE_PLUS_HAUT = "Remonter voir";
            public const string VISITE_PLUS_BAS = "Redescendre";
            public const string NAVIGATION_CATEGORIES = "Catégories";
            public const string RECENTRER_HEROS = "Recentrer";
            public const string FAIRE_VENIR_HEROS = "Faire venir le héros";
            public const string LOCALISATION_HEROS = "Héros : {0} · {1}";
            public const string DIRECTION_HEROS = "{0} Héros · {1}";
            public const string ZOOM_PLUS = "+";
            public const string ZOOM_MOINS = "−";
            public const string AIDE_NAVIGATION_LIBRE = "Glisser pour parcourir · Ctrl + molette ou pincement pour zoomer";
            public const string VISITE_AU_FOND = "Revenir au fond";
            public const string VISITE_ICI = "On regarde à {0}";
            public const string VUE_D_ENSEMBLE = "Ensemble";
            /// Navigation du 2026-12-08 : les trois cadrages.
            public const string CADRAGE_HEROS = "De près";

            // Le volet de gestion (navigation du 2026-12-08, #26) : trois hauteurs au téléphone,
            // trois largeurs en paysage ; épinglé et replié au PC. Ces libellés s'affichent en
            // bulle et se lisent aux lecteurs d'écran ; les boutons portent un pictogramme.
            public const string VOLET_AGRANDIR = "Agrandir le panneau";
            public const string VOLET_REDUIRE = "Réduire le panneau";
            public const string VOLET_EPINGLER = "Épingler le panneau";
            public const string VOLET_DESEPINGLER = "Ne plus épingler";
            public const string VOLET_REPLIER = "Replier le panneau";
            public const string VOLET_DEPLIER = "Déplier le panneau";
            public const string VOLET_MENU = "Disposition du panneau";
            public const string VOLET_FERMER = "Fermer le panneau";
            public const string CADRAGE_LIEU = "Le lieu";
            /// #30 : explorer la Noue élargie en largeur, dans le cadrage « le lieu ».
            public const string EXPLORER_A_GAUCHE = "À gauche";
            public const string EXPLORER_A_DROITE = "À droite";
            public const string VUE_D_ENSEMBLE_AIDE = "Touchez une profondeur pour y aller.";
            /* Ticket #41 : la carte des profondeurs découvertes. */
            public const string CARTE_DES_PROFONDEURS = "Carte des profondeurs";
            public const string OUVRIR_LA_CARTE = "Carte";
            public const string TRIBU_INCONNUE = "un banc pas encore accueilli";
            public const string CARTE_FOND = "le fond";
            public const string CARTE_HEROS = "le héros";
            public const string CARTE_MODE_COUPE = "Coupe du royaume";
            public const string CARTE_MODE_LISTE = "Liste des profondeurs";
            public const string CARTE_LEGENDE = "Cadre turquoise : caméra · Anneau doré : héros · Trait clair : fond atteint";
            public const string CARTE_RESUME = "Regard : {0} · Héros : {1} · Fond : {2}";
            public const string CARTE_ICI = "on regarde ici";
            /// La maîtrise et les bonus de chaque lieu, sur la carte (tickets #41, #32).
            public const string CARTE_MAITRISE = "Maîtrise {0} / {1}";
            public const string CARTE_UN_BONUS_A_PRENDRE = "1 bonus à prendre";
            public const string CARTE_BONUS_A_PRENDRE = "{0} bonus à prendre";
            public const string CARTE_BONUS_S_OUVRE = "un bonus s’ouvre à la maîtrise {0}";
            public const string CARTE_UNE_TRIBU_ACCUEILLIE = "1 tribu accueillie";
            public const string CARTE_TRIBUS_ACCUEILLIES = "{0} tribus accueillies";
            public const string CARTE_BONUS_DU_LIEU = "Améliorations du lieu";
            public const string INCONNU = "???";
            public const string PLUS_BAS_QUE = "plus bas que {0}";

            /* — Le tiroir « L'œuf » ——————————————————————————————————————————————————— */
            public const string CONTENANCE_GARDEE = "Capacité de mana à venir";
            public const string POURCENT = "+{0} %";
            /// Revue Renaissance : la capacité d'avant et celle que la renaissance fixe.
            public const string CAPACITE_AVANT_APRES = "Capacité de mana : {0} → {1}";
            /// #115 : un constat, sans délai ni conseil de partir.
            public const string SEJOUR_PRESQUE_PLEIN = "Rester n'élargit presque plus ta mare.";
            public const string TU_EMPORTES = "Tu emportes";
            public const string TU_LAISSES = "Tu laisses";
            public const string EMPORTE_SOUFFLE = "le Souffle, et tes améliorations";
            public const string EMPORTE_JOURNAL = "ce qui est arrivé";
            public const string EMPORTE_MARQUES = "les marques sur ton corps";
            public const string LAISSE_MANA = "le mana";
            public const string LAISSE_ESPECES = "les espèces accueillies";
            public const string LAISSE_PROFONDEUR = "la profondeur creusée";
            public const string LAISSE_TAILLE = "ta taille";
            /// Revue Renaissance (#58) : une expédition en cours est annulée, sans rien rapporter.
            public const string LAISSE_EXPEDITION = "l’expédition en cours, qui ne rapportera rien";

            /* — Le tiroir « Journal » ————————————————————————————————————————————————— */
            public const string JOURNAL_COMPTE = "{0} sur {1}";
            public const string JOURNAL_ARRIVES = "arrivés jusqu’ici";
            public const string FAMILLE_TOUS = "Tous";
            public const string FAMILLE_FRANCHISSEMENT = "Profondeur";
            public const string FAMILLE_SEUIL = "Seuils";
            public const string FAMILLE_ACTE = "Gestes";
            public const string ARRIVE = "arrivé";

            /* — Ce que `Format` met en mots ——————————————————————————————————————————— */
            public const string PLUS_BAS = "plus bas";
            public const string ESPECE_SANS_NOM = "un banc sans nom";
            public const string A_FLEUR_D_EAU = "à fleur d’eau";
            public const string BRASSE = "{0} brasse";
            public const string BRASSES = "{0} brasses";
            public const string PERSONNE_ENCORE = "personne encore";
            public const string CRAN_TENU = "{0} niveau tenu";
            public const string CRANS_TENUS = "{0} niveaux tenus";
            public const string AUCUNE_ESPECE_AU_COMPLET = "aucune espèce au complet";
            public const string ESPECE_AU_COMPLET = "{0} espèce déjà au complet";
            public const string ESPECES_AU_COMPLET = "{0} espèces déjà au complet";
            public const string EAU_NEUTRE = "eau neutre";
            public const string EAU_A_DENSITE = "eau à {0} de densité";
            public const string TOI_QUI_CAPTES_SEUL = "toi, qui captes seul";
            public const string TOI_GRANDI = "toi, grandi {0} fois";
            public const string AUCUNE_AMELIORATION = "aucune amélioration";
            public const string AMELIORE_FOIS = "amélioré {0} fois";
            public const string DUREE_INCONNUE = "—";
        }

        /// Repli sobre : un succès sans texte reste listable, il ne casse pas l'écran.
        public static readonly TexteDeSucces SUCCES_INCONNU = new("—", "—", "—");

        public static TexteDeSucces DuSucces(string id)
        {
            if (TEXTES_DE_SUCCES.TryGetValue(id, out var ecrit)) return ecrit;
            foreach (var (motif, texte) in GABARITS)
            {
                var trouve = motif.Match(id);
                if (trouve.Success) return texte(int.Parse(trouve.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
            }
            return SUCCES_INCONNU;
        }

        public static IEnumerable<(string Ou, string Texte)> TousLesTextesAffiches()
        {
            foreach (var assise in Assises.Toutes)
                if (NOM_DES_ASSISES.TryGetValue(assise.Id, out var nom))
                    yield return ($"assise {assise.Id}.nom", nom);
            foreach (var (id, marque) in MARQUES_DU_HEROS)
            {
                yield return ($"marque {id}.libelle", marque.Libelle);
                yield return ($"marque {id}.corps", marque.Corps);
                yield return ($"marque {id}.apparence", marque.Apparence);
                yield return ($"marque {id}.magie", marque.Magie);
            }
            foreach (var assise in Assises.Toutes)
                if (DU_LIEU.TryGetValue(assise.Id, out var du))
                    yield return ($"assise {assise.Id}.du", du);

            foreach (var espece in Especes.Toutes)
                if (NOM_DES_ESPECES.TryGetValue(espece.Id, out var nom))
                    yield return ($"espece {espece.Id}.nom", nom);

            if (AMELIORATION_GLOBALE.Nom != null) yield return ("amélioration amelioration-globale.nom", AMELIORATION_GLOBALE.Nom);
            yield return ("amélioration amelioration-globale.effet", AMELIORATION_GLOBALE.Effet);
            if (AMELIORATION_CIBLEE.Nom != null) yield return ("amélioration amelioration-ciblee.nom", AMELIORATION_CIBLEE.Nom);
            yield return ("amélioration amelioration-ciblee.effet", AMELIORATION_CIBLEE.Effet);
            yield return ("amélioration amelioration-sejour.nom", AMELIORATION_DE_SEJOUR.Nom);
            yield return ("amélioration amelioration-sejour.effet", AMELIORATION_DE_SEJOUR.Effet);
            yield return ("amélioration amelioration-toucher.nom", AMELIORATION_DU_TOUCHER.Nom);
            yield return ("amélioration amelioration-toucher.effet", AMELIORATION_DU_TOUCHER.Effet);
            yield return ("amélioration amelioration-reliques.nom", AMELIORATION_DES_RELIQUES.Nom);
            yield return ("amélioration amelioration-reliques.effet", AMELIORATION_DES_RELIQUES.Effet);

            foreach (var noeud in NoeudsTechnique.Tous)
            {
                var texte = DuNoeud(noeud.Id);
                yield return ($"nœud {noeud.Id}.nom", texte.Nom);
                yield return ($"nœud {noeud.Id}.effet", texte.Effet);
            }

            // Les chaînes de l'interface : les constantes de `Ecran`, lues une à une.
            foreach (var champ in typeof(Ecran).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (champ.IsLiteral && champ.GetRawConstantValue() is string chaine)
                    yield return ($"ecran {champ.Name}", chaine);

            foreach (var bonus in RegistreDesBonus.Tous)
            {
                var texte = DuBonus(bonus.Id);
                yield return ($"bonus {bonus.Id}.nom", texte.Nom);
                yield return ($"bonus {bonus.Id}.effet", texte.Effet);
            }

            // Le récit (2026-12-01) : chaque chapitre, et le titre de chaque acte.
            foreach (var chapitre in Chapitres.Tous)
            {
                var (titre, texte) = DuChapitre(chapitre.Id);
                yield return ($"chapitre {chapitre.Id}.titre", titre);
                yield return ($"chapitre {chapitre.Id}.texte", texte);
            }
            foreach (var acte in TITRES_DES_ACTES) yield return ($"acte {acte.Key}", acte.Value);
            foreach (var arrivee in ARRIVEE_DANS_LE_LIEU) yield return ($"arrivée {arrivee.Key}", arrivee.Value);
            yield return ("arrivée ailleurs", ARRIVEE_AILLEURS);

            foreach (var (id, texte) in TEXTES_DE_LA_FAUNE)
            {
                yield return ($"faune {id}.nom", texte.Nom);
                yield return ($"faune {id}.description", texte.Description);
            }
            foreach (var paire in OBSERVATIONS_DE_LA_FAUNE) yield return ($"faune {paire.Key}.observation", paire.Value);

            foreach (var texte in TextesDeLaBoucle.Tous()) yield return texte;
            foreach (var texte in TextesDuRoyaume.Tous()) yield return texte;
            foreach (var texte in TextesDesRepresentants.Tous()) yield return texte;

            foreach (var tribu in TEXTES_DES_TRIBUS)
            {
                yield return ($"tribu {tribu.Key}.tribu", tribu.Value.Tribu);
                yield return ($"tribu {tribu.Key}.representant", tribu.Value.Representant);
                yield return ($"tribu {tribu.Key}.moeurs", tribu.Value.Moeurs);
                yield return ($"tribu {tribu.Key}.citation", tribu.Value.Citation);
            }
            foreach (var histoire in TEXTES_LONGS_DES_TRIBUS)
                yield return ($"tribu {histoire.Key}.histoire", histoire.Value);

            foreach (var succes in RegistreDesSucces.Tous)
            {
                var texte = DuSucces(succes.Id);
                yield return ($"succes {succes.Id}.nom", texte.Nom);
                yield return ($"succes {succes.Id}.condition", texte.Condition);
                yield return ($"succes {succes.Id}.rapport", texte.Rapport);
            }
        }
    }
}
