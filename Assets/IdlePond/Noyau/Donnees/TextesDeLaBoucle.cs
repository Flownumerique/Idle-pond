using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// Les textes de la boucle des reliques (étape 2, 2026-12-27). Un verbe, un vrai chiffre lu dans
    /// `Constantes`, et « pour cette vie » ou « pour toujours ». Noms des douze dernières cavités, des
    /// savoirs, des reliques de voyage et des nœuds du corail : [appel], l'auteur les relit.
    /// </summary>
    public static class TextesDeLaBoucle
    {
        /// Un nombre tel que le jeu l'écrit dans une phrase : 1,5.
        public static string N(double valeur) => valeur.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
        static string Pct(double part) => N(part * 100) + "\u00A0%";

        public static readonly IReadOnlyDictionary<string, (string Nom, string Indice)> CAVITES = new Dictionary<string, (string, string)>
        {
            ["cavite-noue-1"] = ("Le passage des loches", "La vase remue sous la berge. Les loches savent où elle cède."),
            ["cavite-noue-2"] = ("Les racines noyées", "Un vieux saule a laissé ses racines dans l’eau. Quelque chose s’y est pris."),
            ["cavite-noue-3"] = ("Le berceau des nénuphars", "Les tiges descendent plus bas que le fond."),
            ["cavite-gour-1"] = ("La veine de cristal", "Une ligne claire court dans la roche et renvoie l’eau."),
            ["cavite-gour-2"] = ("Le trou des lamproies", "Elles y remontent toutes, une fois dans leur vie."),
            ["cavite-gour-3"] = ("La marmite de géant", "L’eau tourne là depuis si longtemps qu’elle a creusé un bol."),
            ["cavite-aven-1"] = ("La spirale de calcaire", "Une coquille prise dans la paroi, plus grande que toi."),
            ["cavite-aven-2"] = ("La salle des foudres", "Le sable y est devenu du verre."),
            ["cavite-aven-3"] = ("Le plafond d’étoiles", "Des points de lumière, tout en haut. Ils ne bougent pas."),
            ["cavite-fosse-1"] = ("La crevasse bleue", "La glace s’est ouverte, et ne s’est pas refermée."),
            ["cavite-fosse-2"] = ("Le lit de l’esturgeon", "Le fond a gardé la forme de son passage."),
            ["cavite-fosse-3"] = ("La ville sous la glace", "Des arches, des toits. Personne ne les a finis."),
            ["cavite-faille-1"] = ("La coulée figée", "La roche a coulé jusqu’ici, puis s’est arrêtée."),
            ["cavite-faille-2"] = ("Le nid des dormeurs", "Des coques vides, encore chaudes."),
            ["cavite-faille-3"] = ("Le foyer", "Tout ce qui est chaud, dans la Faille, vient de là."),
            ["cavite-saumure-1"] = ("La salle des cubes", "Le sel y a poussé droit."),
            ["cavite-saumure-2"] = ("La grotte du cœlacanthe", "Des traces y entrent. Aucune n’en sort."),
            ["cavite-saumure-3"] = ("La galerie blanche", "Des silhouettes de sel, le long des murs."),
        };

        /// Le nom d'une zone, d'un chemin ou d'une amélioration. Une évolution porte le nom de sa tribu.
        static readonly IReadOnlyDictionary<string, string> SAVOIRS = new Dictionary<string, string>
        {
            ["savoir-noue-froid"] = "Tenir au froid",
            ["savoir-aven-chaleur"] = "Tenir à la chaleur",
            ["savoir-fosse-sel"] = "Tenir au sel",
            ["savoir-chemin-aven"] = "Le chemin de l’Aven",
            ["savoir-chemin-fosse"] = "Le chemin de la Fosse",
            ["savoir-chemin-faille"] = "Le chemin de la Faille",
            ["savoir-chemin-saumure"] = "Le chemin de la Saumure",
            ["savoir-noue-fouilleurs"] = "L’art des fouilleurs",
            ["savoir-gour-fil"] = "Le fil de l’eau",
            ["savoir-aven-voute"] = "La voûte écoutée",
            ["savoir-fosse-glace"] = "La glace comprise",
            ["savoir-faille-roche"] = "La roche ouverte",
            ["savoir-saumure-nuit"] = "La nuit traversée",
        };

        public static string NomDuSavoir(string id)
        {
            var savoir = RegistreDesSavoirs.ParId(id);
            if (savoir?.Tribu == null) return SAVOIRS.TryGetValue(id, out var nom) ? nom : id;
            var tribu = Textes.NOM_DES_ESPECES[savoir.Tribu];
            return $"{char.ToUpperInvariant(tribu[0])}{tribu.Substring(1)} · stade {(savoir.Stade == 3 ? "III" : "IV")}";
        }

        public static string EffetDuSavoir(Savoir savoir, double stadeIII = Constantes.FORCE_DU_STADE_III, int fontes = Constantes.FONTES_AU_PLUS)
        {
            if (savoir.Stade == 3) return $"Cette tribu produit ×{N(stadeIII)}, pour toujours.";
            if (savoir.Stade == 4) return $"Toute la mare produit ×{N(Constantes.FORCE_DU_STADE_IV)}, pour toujours.";
            if (savoir.OuvreVers != null) return $"Tu peux creuser plus bas, vers {Textes.NOM_DES_ASSISES[savoir.OuvreVers]}.";
            if (savoir.MeneVers != null)
                return $"Tes tribus peuvent voyager vers {Textes.NOM_DES_ASSISES[savoir.MeneVers]} : {Assises.ParId(savoir.MeneVers).Rang} de savoir par voyage.";
            return RegleDuSavoir(savoir.Regle, fontes);
        }

        public static string RegleDuSavoir(RegleDeSavoir regle, int fontes = Constantes.FONTES_AU_PLUS)
        {
            switch (regle)
            {
                case RegleDeSavoir.UneSeuleTribuFouille:
                    return $"Tu peux confier une fouille à une seule tribu : les autres continuent de donner leur mana, et la fouille va {N(1 / Constantes.VITESSE_D_UNE_SEULE_TRIBU)} fois moins vite.";
                case RegleDeSavoir.TraverserDeuxLieux:
                    return $"Un voyage peut traverser aussi le lieu juste au-dessus : il rapporte le savoir des deux, et dure {Pct(Constantes.DUREE_D_UNE_TRAVERSEE - 1)} de plus.";
                case RegleDeSavoir.Recreuser:
                    return $"Tu peux recreuser une cavité dont tu tiens la relique : {Constantes.FRAGMENTS_EN_RECREUSANT} fragments, une fois par vie.";
                case RegleDeSavoir.MettreDansLaGlace:
                    return "En renaissant, tu peux mettre une relique dans la glace : elle dort une vie, puis revient en plus de celles que tu gardes.";
                case RegleDeSavoir.Fondre:
                    return $"En renaissant, tu peux fondre une relique dans une autre que tu gardes : elle l’éveille d’un cran, {fontes} fois au plus.";
                case RegleDeSavoir.DeuxVoyages:
                    return "Deux tribus peuvent voyager à la fois, si elles viennent de deux lieux.";
                default: return null;
            }
        }

        /// Ce que fait une relique de règle ; null pour une relique de force.
        public static string RegleDeLaRelique(RegleDeRelique regle)
        {
            switch (regle)
            {
                case RegleDeRelique.ToucherFaitFouiller: return "Toucher la mare fait avancer tes fouilles.";
                case RegleDeRelique.TravauxDuGourPourLaNoue: return "Tes travaux dans le Gour comptent aussi pour la cavité que tu fouilles dans la Noue.";
                case RegleDeRelique.ElanDeLaFouilleSuivante: return $"Une fouille finie avance la suivante de {Pct(Constantes.ELAN_DE_FOUILLE)}.";
                case RegleDeRelique.RepriseAMoitieGardee: return $"À la renaissance, une cavité à moitié refouillée garde {Pct(Constantes.REPRISE_GARDEE)} de son avancée.";
                case RegleDeRelique.TribuEnVoyagePresente: return "Une tribu en voyage continue de donner son mana.";
                case RegleDeRelique.VoyagesPlusCourts: return $"Les voyages durent {Pct(1 - Constantes.DUREE_AVEC_L_ECAILLE)} de moins.";
                default: return null;
            }
        }

        static readonly IReadOnlyDictionary<string, string> CORAIL = new Dictionary<string, string>
        {
            ["corail-garder-deux"] = "Une branche de plus",
            ["corail-garder-trois"] = "Une autre branche",
            ["corail-paires"] = "Les paires",
            ["corail-noyau-reliques"] = "Le noyau des reliques",
            ["corail-garder-quatre"] = "La plus haute branche",
            ["corail-eveil-de-plus"] = "Le troisième éveil",
            ["corail-garder-cinq"] = "La main pleine",
            ["corail-trios"] = "Les trios",
            ["corail-fonte-de-plus"] = "Une fonte de plus",
            ["corail-eveils-forts"] = "Le grand éveil",
            ["corail-deux-fouilles"] = "Deux chantiers",
            ["corail-reprises-seules"] = "Les cavités connues",
            ["corail-noyau-fouille"] = "Le noyau de la fouille",
            ["corail-moitie-de-l-eau"] = "La moitié de l’eau",
            ["corail-trois-fouilles"] = "Trois chantiers",
            ["corail-eau-entiere"] = "Toute l’eau",
            ["corail-travaux-legers"] = "Les bons outils",
            ["corail-rang-offert"] = "Le chantier prêt",
            ["corail-reprises-courtes"] = "Le chemin des mains",
            ["corail-arrivee-10"] = "Des tribus déjà grandes",
            ["corail-noyau-mare"] = "Le noyau de la mare",
            ["corail-arrivee-25"] = "Des tribus en nombre",
            ["corail-arrivee-50"] = "Des peuples entiers",
            ["corail-accueil-leger"] = "La porte ouverte",
            ["corail-niveaux-legers"] = "L’eau nourricière",
            ["corail-evolution-forte"] = "Les corps changés",
            ["corail-voyages-courts"] = "Le courant porteur",
            ["corail-noyau-voyages"] = "Le noyau des voyages",
            ["corail-savoir-rapporte"] = "Bien regarder",
            ["corail-voyages-plus-courts"] = "Le courant d’en bas",
            ["corail-savoir-double"] = "Tout retenir",
            ["corail-fragments-rapportes"] = "Les poches pleines",
            ["corail-fragments-doubles"] = "Les poches lourdes",
            ["corail-brisure"] = "Bien briser",
            ["corail-noyau-souffle"] = "Le noyau du Souffle",
            ["corail-premieres-brisures"] = "La première fois",
            ["corail-noyau-fragments"] = "Le noyau des fragments",
            ["corail-brisure-forte"] = "Ne rien perdre",
            ["corail-souffle"] = "Le grand Souffle",
            ["corail-ouvrages-legers"] = "La pierre taillée",
            ["corail-noyau-royaume"] = "Le noyau du royaume",
            ["corail-veilleurs"] = "Les veilleurs",
            ["corail-batisseurs"] = "Les bâtisseurs",
            ["corail-capteurs"] = "Les capteurs",
            ["corail-purificateurs"] = "Les purificateurs",
        };

        public static string NomDuNoeudDeCorail(string id) => CORAIL.TryGetValue(id, out var nom) ? nom : id;

        public static string NomDeLaBranche(BrancheDeCorail branche)
        {
            switch (branche)
            {
                case BrancheDeCorail.Reliques: return "Les reliques";
                case BrancheDeCorail.Fouille: return "La fouille";
                case BrancheDeCorail.Mare: return "La mare";
                case BrancheDeCorail.Voyages: return "Les voyages";
                case BrancheDeCorail.Oeuf: return "L’œuf";
                case BrancheDeCorail.Royaume: return "Le royaume";
                default: return "Le pied";
            }
        }

        /// Ce que ce nœud aura donné, avec ceux d'avant qui portent le même effet.
        static double Jusqua(NoeudDeCorail noeud)
        {
            var total = 0.0;
            for (var n = noeud; n != null; n = RegistreDuCorail.ParId(n.Apres)) if (n.Effet == noeud.Effet && !n.SansFin) total += n.Valeur;
            return total;
        }

        /// Un nœud dit ce qu'il donne ; un noyau, ce que donne un niveau. Tout reste pour toujours : la page le dit une fois.
        public static string EffetDuNoeudDeCorail(NoeudDeCorail noeud)
        {
            var v = noeud.Valeur;
            var un = noeud.SansFin ? "Chaque niveau : " : "";
            switch (noeud.Effet)
            {
                case EffetDeCorail.UneGardeDePlus: return $"Tu gardes {N(1 + Jusqua(noeud))} reliques en renaissant.";
                case EffetDeCorail.Paires: return $"Deux reliques d’un même lieu, tenues ensemble, font produire toute la mare ×{N(Constantes.FORCE_D_UNE_PAIRE)}.";
                case EffetDeCorail.Trios: return $"Trois reliques d’un même lieu, tenues ensemble, font encore produire toute la mare ×{N(Constantes.FORCE_D_UN_TRIO)}.";
                case EffetDeCorail.EveilDePlus: return $"Une relique gardée peut s’éveiller {N(Constantes.EVEILS_AU_PLUS + v)} fois au lieu de {N(Constantes.EVEILS_AU_PLUS)}.";
                case EffetDeCorail.FonteDePlus: return $"Tu peux fondre {N(Constantes.FONTES_AU_PLUS + v)} reliques dans une même relique au lieu de {N(Constantes.FONTES_AU_PLUS)}, si tu sais fondre.";
                case EffetDeCorail.EveilPlusFort: return $"Chaque éveil ajoute {Pct(Constantes.EVEIL_PAR_VIE + v)} de sa force à une relique, au lieu de {Pct(Constantes.EVEIL_PAR_VIE)}.";
                case EffetDeCorail.ManaParRelique: return $"{un}+{Pct(v)} de mana par relique tenue.";
                case EffetDeCorail.FouilleDePlus: return $"Tu mènes {N(1 + Jusqua(noeud))} fouilles à la fois, chacune dans son lieu.";
                case EffetDeCorail.ReprisesSeules:
                    return $"Une cavité déjà fouillée se reprend seule dès que tu paies ses travaux, dans un lieu qui donne au plus {Pct(Constantes.PART_POUR_REPRENDRE_SEUL)} de ton mana.";
                case EffetDeCorail.ManaPendantLaFouille:
                    return Jusqua(noeud) >= 1 ? "Un lieu fouillé donne encore tout son mana." : $"Un lieu fouillé donne encore {Pct(Jusqua(noeud))} de son mana.";
                case EffetDeCorail.TravauxMoinsChers: return $"Les travaux des cavités coûtent {Pct(v)} de moins.";
                case EffetDeCorail.RangOffert: return "Chaque cavité déjà fouillée commence la vie avec un rang de travaux de plus.";
                case EffetDeCorail.ReprisesPlusCourtes: return $"Refouiller une cavité connue demande {Pct(v)} de travail en moins.";
                case EffetDeCorail.VitesseDeFouille: return $"{un}fouilles {Pct(v)} plus rapides.";
                case EffetDeCorail.NiveauALArrivee: return $"Une tribu accueillie arrive au niveau {N(Jusqua(noeud))}.";
                case EffetDeCorail.AccueilMoinsCher: return $"Accueillir une tribu coûte {Pct(v)} de moins.";
                case EffetDeCorail.NiveauxMoinsChers: return $"Faire grandir une tribu coûte {Pct(v)} de moins.";
                case EffetDeCorail.StadeTroisPlusFort: return $"Une tribu au stade III produit ×{N(Constantes.FORCE_DU_STADE_III + v)} au lieu de ×{N(Constantes.FORCE_DU_STADE_III)}.";
                case EffetDeCorail.ManaDeLaMare: return $"{un}toute la mare donne ×{N(1 + v)} mana.";
                case EffetDeCorail.VoyagesPlusCourts: return $"Les expéditions durent {Pct(Jusqua(noeud))} de moins.";
                case EffetDeCorail.VitesseDeVoyage: return $"{un}expéditions {Pct(v)} plus rapides.";
                case EffetDeCorail.SavoirDePlus: return $"Une expédition qui rapporte du savoir en rapporte {N(Jusqua(noeud))} de plus.";
                case EffetDeCorail.FragmentsDeVoyage: return $"Une expédition rapporte aussi des fragments : {N(Jusqua(noeud))} depuis la Noue, {N(Jusqua(noeud) * Assises.Toutes.Count)} depuis la Saumure.";
                case EffetDeCorail.FragmentsDePlus: return noeud.SansFin ? $"{un}+{Pct(v)} de fragments par relique brisée." : $"Une relique brisée donne {Pct(Jusqua(noeud))} de fragments en plus.";
                case EffetDeCorail.PremiereBrisure:
                    return $"La première fois que tu brises une relique, elle donne ×{N(Constantes.PRIME_DE_PREMIERE_BRISURE + v)} fragments au lieu de ×{N(Constantes.PRIME_DE_PREMIERE_BRISURE)}.";
                case EffetDeCorail.SouffleDePlus: return $"{un}+{Pct(v)} de Souffle à chaque renaissance.";
                case EffetDeCorail.OuvragesMoinsChers: return $"Les ouvrages du royaume demandent {Pct(v)} de moins.";
                case EffetDeCorail.ForceDesVeilleurs: return $"Les peuples qui veillent comptent {Pct(v)} de plus.";
                case EffetDeCorail.ForceDesBatisseurs: return $"Les peuples qui bâtissent travaillent {Pct(v)} de plus.";
                case EffetDeCorail.ForceDesCapteurs: return $"Les peuples qui captent donnent {Pct(v)} de plus.";
                case EffetDeCorail.ForceDesPurificateurs: return $"Les peuples qui purifient donnent {Pct(v)} de plus.";
                default: return $"{un}tous les peuples travaillent {Pct(v)} de plus.";
            }
        }

        /// Ce que font dans la boucle les trois nœuds qui relevaient le bonus de profondeur ; null pour les autres.
        public static string EffetDeLHabitude(string noeud)
        {
            switch (noeud)
            {
                case BoucleDesReliques.RENTRER_A_L_HEURE: return "Quand une fouille finit, celle que tu as choisie ensuite commence seule. Pour toujours.";
                case BoucleDesReliques.CE_QUI_RESTE: return "Chaque cavité déjà fouillée commence la vie avec un rang de travaux. Pour toujours.";
                case BoucleDesReliques.COQUILLE_EPAISSE: return "Les tribus de la Noue te rejoignent sans rien demander, dès que leur creux s’ouvre. Pour toujours.";
                default: return null;
            }
        }

        /// Les phrases de l'écran. {0}, {1}… : voir `PhrasesDeLaBoucle`.
        public static class Ecran
        {
            // La cavité.
            public const string CAVITE_PRIX = "Travaux : {0} sur {1}";
            public const string CAVITE_TRAVAILLER = "Payer les travaux";
            public const string CAVITE_COMMENCER = "Fouiller";
            public const string CAVITE_REPRENDRE = "Refouiller";
            public const string CAVITE_RECREUSER = "Recreuser";
            public const string CAVITE_ARRETER = "Arrêter la fouille";
            public const string CAVITE_ENSUITE = "Fouiller ensuite";
            public const string CAVITE_ENSUITE_CHOISIE = "Commencera seule ensuite";
            public const string CAVITE_SEULE = "Confier la fouille à {0}";
            public const string CAVITE_COUTE = "Pendant la fouille, {0} ne donne plus de mana : {1} % de ce que tu captes.";
            public const string CAVITE_NE_COUTE_RIEN = "Pendant la fouille, {0} donne encore tout son mana.";
            public const string CAVITE_COUTE_LA_MOITIE = "Pendant la fouille, {0} ne donne que la moitié de son mana : tu perds {1} % de ce que tu captes.";
            public const string CAVITE_RESTE = "Finie dans {0}.";
            public const string CAVITE_DURERA = "Durera {0}.";
            public const string CAVITE_EN_COURS = "En fouille";
            public const string CAVITE_A_FOUILLER = "À fouiller";
            public const string CAVITE_CONNUE = "Déjà fouillée";
            public const string CAVITE_VIDE = "Relique tenue";
            public const string CAVITE_SANS_TRAVAUX = "Sans travaux, la fouille n’avance pas.";
            public const string CAVITE_LIEU_VIDE = "Accueille d’abord une tribu ici.";
            public const string CAVITE_LIEU_DEJA_FOUILLE = "Une autre cavité est déjà en fouille ici.";
            public const string CAVITE_TRIBU_EN_VOYAGE = "Une tribu d’ici est en voyage : attends son retour.";
            public const string CAVITE_TROP_DE_FOUILLES = "Tu fouilles déjà ailleurs. Arrête l’autre fouille, rien n’en sera perdu.";
            public const string CAVITE_CACHE = "Elle garde une relique.";
            public const string CAVITE_RENDRA = "Elle garde {0} : {1}";
            public const string CAVITE_DONNERA = "Elle donnera {0} fragments.";
            public const string CAVITE_TROUVEE = "Tu as fouillé la cavité jusqu’au bout : {0} est à toi.";
            public const string CAVITE_RECREUSEE = "La cavité est recreusée : {0} fragments.";
            public const string CAVITE_APERCUE = "Une cavité se devine : {0}. Va la voir dans Explorer.";

            // Les murs d'une percée.
            public const string MUR_UNE_CAVITE = "La roche ne cède pas encore. Fouille encore une cavité {0}.";
            public const string MUR_DES_CAVITES = "La roche ne cède pas encore. Fouille encore {1} cavités {0}.";
            public const string MUR_DU_FROID = "Plus bas, l’eau gèle. Il faut savoir tenir au froid.";
            public const string MUR_DE_LA_CHALEUR = "Plus bas, la roche brûle. Il faut savoir tenir à la chaleur.";
            public const string MUR_DU_SEL = "Plus bas, le sel ronge tout. Il faut savoir tenir au sel.";

            // Le voyage.
            public const string VOYAGE_APPRENDRE = "Apprendre : {0} · {1}";
            public const string VOYAGE_TRAVERSER = "Traverser aussi {0} · {1}";
            public const string VOYAGE_REPRENDRE = "Reprendre {0} · {1}";
            public const string VOYAGE_SAVOIR = "Elle rapportera {0} de savoir.";
            public const string VOYAGE_SAVOIR_ET_RELIQUE = "Elle rapportera {0} de savoir et une relique jamais vue.";
            public const string VOYAGE_RELIQUE = "Elle rapportera {0} : {1}";
            public const string VOYAGE_SURVIT = "Si tu renais, elle rentre quand même, sans mana.";
            public const string VOYAGE_DEJA = "{0} est déjà en voyage.";
            public const string VOYAGE_SANS_CHEMIN = "Il faut d’abord en apprendre le chemin, dans Savoirs.";
            public const string VOYAGE_LIEU_FOUILLE = "On fouille ici, ou là-bas : personne ne part.";
            public const string VOYAGE_MEME_LIEU = "Deux tribus en voyage viennent de deux lieux, et vont dans deux lieux.";
            public const string VOYAGE_RETOUR = "{0} rentre {1}.";
            public const string VOYAGE_RETOUR_SAVOIR = "Savoir rapporté : {0}.";
            public const string VOYAGE_RETOUR_RELIQUE = "Rapporté aussi : {0}.";

            // Les savoirs.
            public const string PAGE_SAVOIRS = "Savoirs";
            public const string SAVOIRS_INTRO = "Tes tribus rapportent du savoir de leurs voyages. Dépense-le où tu veux : ce que tu prends reste pour toujours.";
            public const string SAVOIR_RESERVE = "Savoir : {0}";
            public const string SAVOIR_APPRENDRE = "Apprendre";
            public const string SAVOIR_PRIX = "{0} de savoir";
            public const string SAVOIR_MANQUE = "Encore {0} de savoir : envoie une tribu en voyage.";
            public const string SAVOIR_SU = "Appris";
            public const string SAVOIR_EVOLUER = "Faire évoluer";
            public const string SAVOIR_NIVEAU = "Monte cette tribu au niveau {0}.";
            public const string SAVOIRS_LIEUX = "Nouveaux lieux";
            public const string SAVOIRS_CHEMINS = "Nouvelles expéditions";
            public const string SAVOIRS_TRIBUS = "Évolution des tribus";
            public const string SAVOIRS_AMELIORATIONS = "Améliorations";
            public const string SAVOIRS_ACQUIS = "Déjà appris";
            public const string SAVOIR_PLUS_LOIN = "D’autres choses s’apprennent en envoyant une tribu vers {0}, ou plus bas.";
            public const string SAVOIRS_TOUS = "Tu sais tout ce que ces eaux pouvaient t’apprendre.";

            // Garder ou briser.
            public const string OEUF_INTRO = "Celles que tu gardes s’éveillent et te suivent. Les autres se brisent en fragments, qui nourrissent le corail.";
            public const string OEUF_GARDEE = "Gardée : ×{0} à la prochaine vie.";
            public const string OEUF_GARDEE_REGLE = "Gardée : elle agit encore à la prochaine vie.";
            public const string OEUF_BRISEE = "Brisée : {0} fragments.";
            public const string OEUF_BRISEE_UN = "Brisée : 1 fragment.";
            public const string OEUF_COMPTE = "{0} sur {1} gardées";
            public const string OEUF_TOTAL = "Les autres te donneront {0} fragments.";
            public const string OEUF_VIDE = "Tu peux encore en garder {0}.";
            public const string OEUF_GLACE = "Dans la glace";
            public const string OEUF_FONDRE = "Fondre dans {0}";
            public const string OEUF_DORT = "{0} dort dans la glace. Elle revient à ta prochaine naissance.";
            public const string OEUF_FOUILLES = "tes travaux, et l’avancée des cavités que tu refouillais";

            // Le corail.
            public const string PAGE_CORAIL = "Corail";
            public const string CORAIL_INTRO = "Le corail se nourrit des fragments de tes reliques brisées, et ce qu’il donne reste pour toujours. Choisis la branche qui pousse. Un noyau se nourrit sans fin.";
            public const string CORAIL_RESERVE = "Fragments : {0}";
            public const string CORAIL_NOURRIR = "Nourrir";
            public const string CORAIL_PRIX = "{0} fragments";
            public const string CORAIL_MANQUE = "Encore {0} fragments : brise des reliques en renaissant.";
            public const string CORAIL_NOURRI = "Nourri";
            public const string CORAIL_TOUT = "Toutes les branches ont poussé. Les noyaux, eux, grandissent encore.";
            public const string CORAIL_APRES = "Pousse après « {0} ».";
            public const string CORAIL_NIVEAU = "{0}, niveau {1}";
            public const string CORAIL_ACQUIS = "Déjà poussé";
            public const string SOURCE_CORAIL = "{0} niveaux de noyaux du corail";
            public const string SOURCE_UN_CORAIL = "un niveau de noyau du corail";
            public const string VOYAGE_FRAGMENTS = "Fragments : {0}.";

            // Une relique.
            public const string RELIQUE_FORCE = "Toute la mare produit ×{0} tant que tu la tiens.";
            public const string RELIQUE_EVEIL = "Éveil : {0} sur {1}.";
            public const string RELIQUE_DORT = "Elle dort dans la glace.";
            public const string RELIQUE_VIENT_D_UNE_CAVITE = "Elle attend dans une cavité {0}.";
            public const string RELIQUE_VIENT_D_UN_VOYAGE = "Une tribu en voyage {0} la rapportera.";

            // Le détail de ce que capte une tribu, et l'absence.
            public const string SOURCE_RELIQUES = "{0} reliques tenues";
            public const string SOURCE_UNE_RELIQUE = "1 relique tenue";
            public const string SOURCE_SANS_RELIQUE = "aucune relique tenue";
            public const string SOURCE_SAVOIRS = "{0} tribus au stade IV";
            public const string SOURCE_UN_SAVOIR = "1 tribu au stade IV";
            public const string SOURCE_SANS_SAVOIR = "aucune tribu au stade IV";
            public const string SOURCE_STADE = "elle a évolué au stade III";
            public const string SOURCE_FOUILLE = "on fouille chez elle";
            public const string EXPLOIT_PAYE = "Tout le peuple {0} est au niveau {1} : {2} fragments.";
        }

        public static IEnumerable<(string Ou, string Texte)> Tous()
        {
            foreach (var c in RegistreDesFouilles.Toutes)
            {
                yield return ($"cavité {c.Id}.nom", CAVITES[c.Id].Nom);
                yield return ($"cavité {c.Id}.indice", CAVITES[c.Id].Indice);
                if (c.Regle != RegleDeRelique.Aucune) yield return ($"relique {c.Relique}.règle", RegleDeLaRelique(c.Regle));
            }
            foreach (var s in RegistreDesSavoirs.Tous)
            {
                yield return ($"savoir {s.Id}.nom", NomDuSavoir(s.Id));
                yield return ($"savoir {s.Id}.effet", EffetDuSavoir(s));
            }
            foreach (var n in RegistreDuCorail.Tous)
            {
                yield return ($"corail {n.Id}.nom", CORAIL[n.Id]);
                yield return ($"corail {n.Id}.effet", EffetDuNoeudDeCorail(n));
            }
            foreach (BrancheDeCorail b in System.Enum.GetValues(typeof(BrancheDeCorail))) yield return ($"corail {b}", NomDeLaBranche(b));
            foreach (var id in new[] { BoucleDesReliques.RENTRER_A_L_HEURE, BoucleDesReliques.CE_QUI_RESTE, BoucleDesReliques.COQUILLE_EPAISSE })
                yield return ($"habitude {id}.effet", EffetDeLHabitude(id));
            foreach (var champ in typeof(Ecran).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (champ.IsLiteral && champ.GetRawConstantValue() is string chaine) yield return ($"ecran {champ.Name}", chaine);
        }
    }
}
