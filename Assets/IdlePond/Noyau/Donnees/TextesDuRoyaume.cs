using System.Collections.Generic;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// Les textes des quatre phases et du royaume (2026-12-28). L'effet d'abord, avec un vrai chiffre lu dans
    /// `Constantes`. Noms des ouvrages et phrases d'ouverture : [appel], l'auteur les relit.
    /// </summary>
    public static class TextesDuRoyaume
    {
        /// Ce que dit une phase quand elle s'ouvre ; null pour la première, qui n'est pas annoncée.
        public static string Ouverture(PhaseDeJeu phase)
        {
            switch (phase)
            {
                case PhaseDeJeu.Explorer: return "Le mana seul n’ouvre plus la roche. Des cavités se devinent dans tes anciens lieux, et chacune garde une relique : va voir dans Explorer.";
                case PhaseDeJeu.Voyager: return "Au fond d’une cavité de la Noue, un passage continue. Envoie une première expédition : elle rapportera du savoir, et il en faut pour descendre plus bas.";
                case PhaseDeJeu.Fonder: return "Tu as rejoint la pierre, et tout ton peuple avec toi. Confie une tâche à chacun : ouvre Mare, puis Royaume.";
                default: return null;
            }
        }

        public static string NomDeLaTache(Tache tache)
        {
            switch (tache)
            {
                case Tache.Batir: return "Bâtir";
                case Tache.Veiller: return "Veiller";
                case Tache.Purifier: return "Purifier";
                default: return "Capter";
            }
        }

        static readonly IReadOnlyDictionary<string, string> OUVRAGES = new Dictionary<string, string>
        {
            ["ouvrage-canaux"] = "Les canaux", ["ouvrage-carriere"] = "La carrière", ["ouvrage-bassins"] = "Les bassins de sel",
            ["ouvrage-phare"] = "Le phare", ["ouvrage-ecluses"] = "Les écluses", ["ouvrage-maison"] = "La maison commune",
            ["ouvrage-vasque"] = "La grande vasque",
        };

        public static string NomDeLOuvrage(string id) => OUVRAGES.TryGetValue(id, out var nom) ? nom : id;

        public static string EffetDeLOuvrage(Ouvrage ouvrage)
        {
            var fois = "×" + TextesDeLaBoucle.N(ouvrage.Facteur);
            switch (ouvrage.Effet)
            {
                case EffetDOuvrage.Capter: return $"Les peuples qui captent donnent {fois} mana. Pour toujours.";
                case EffetDOuvrage.Batir: return $"Les peuples qui bâtissent vont {fois} plus vite. Pour toujours.";
                case EffetDOuvrage.Veiller: return $"Les peuples qui veillent suffisent à {fois} ouvrages. Pour toujours.";
                case EffetDOuvrage.Purifier: return $"Le mana purifié compte {fois}. Pour toujours.";
                default: return $"Un peuple à la tâche qu’il porte le mieux travaille ×{TextesDeLaBoucle.N(Constantes.FORCE_D_UN_DON_CULTIVE)} au lieu de ×{TextesDeLaBoucle.N(Constantes.FORCE_D_UN_DON)}. Pour toujours.";
            }
        }

        /// Ce que fait une tâche, sous les boutons.
        public static string EffetDeLaTache(Tache tache)
        {
            switch (tache)
            {
                case Tache.Batir: return "Bâtir : élève l’ouvrage en chantier.";
                case Tache.Veiller: return $"Veiller : un peuple suffit à {TextesDeLaBoucle.N(Constantes.OUVRAGES_PAR_VEILLEUR)} ouvrages. Un ouvrage sans veilleur ralentit tout le monde.";
                case Tache.Purifier: return $"Purifier : verse droit dans la réserve, et compte ×{TextesDeLaBoucle.N(Constantes.FORCE_DE_LA_PURIFICATION)}.";
                default: return "Capter : donne du mana, à dépenser ou à dédier.";
            }
        }

        public const string DE_L_EAU_BASSE = "de l’eau basse";

        public static class Ecran
        {
            public const string PAGE = "Royaume";
            public const string INTRO = "Chaque peuple porte une part égale du royaume. Change sa tâche quand tu veux : rien ne se perd.";
            public const string SEUILS = "Seuil {0} sur {1}";
            public const string RESERVE = "Réserve : {0} sur {1}";
            public const string RESERVE_TEMPS = "Tes peuples la rempliront seuls dans {0}.";
            public const string RESERVE_A_LA_MAIN = "Dédie ton mana à la pierre, ou confie à un peuple de purifier.";
            public const string RESTE_EN_TOUT = "Au dernier seuil, l’eau pure. Il reste {0} de mana à dédier en tout.";
            public const string ACHEVE = "L’eau est pure. Ton royaume continue de vivre.";
            public const string ENTENTE_ENTIERE = "Chaque ouvrage est veillé : tout le monde travaille à plein.";
            public const string ENTENTE_BASSE = "Il manque des veilleurs : tout le monde travaille à {0} %.";
            public const string CHANTIER = "En chantier : {0}";
            public const string CHANTIER_AVANCE = "Bâti à {0} %.";
            public const string CHANTIER_TEMPS = "Bâti à {0} %. Debout dans {1}.";
            public const string CHANTIER_VIDE = "Rien à bâtir avant le prochain seuil : tes bâtisseurs captent en attendant.";
            public const string CHANTIERS_FINIS = "Tous les ouvrages sont debout.";
            public const string OUVRAGE_DEBOUT = "Debout";
            public const string PEUPLE = "Le peuple {0}";
            public const string DON = "Son don : {0}";
            public const string LOIN_DE_LA_PIERRE = "Dans cette vie, tu n’as pas encore rejoint la pierre. Tes peuples captent en attendant, et rien de ce qu’ils ont bâti n’est perdu.";
            public const string ANNONCE_D_OUVRAGE = "{0} : c’est debout. {1}";
            public const string SOURCE_NIVEAU = "ses niveaux au-delà de {0}";
            public const string SOURCE_SEUILS = "{0} seuils franchis à la pierre";
            public const string SOURCE_UN_SEUIL = "1 seuil franchi à la pierre";
            public const string FORCE_DES_SEUILS = "Chaque seuil franchi multiplie le mana de toute la mare par {0}.";
            public const string NIVEAUX = "Autour de la pierre, chaque niveau d’une tribu au-delà de {0} lui donne {1} % de mana en plus, cumulés : la monter vaut le coup.";
            public const string OBJECTIF = "Remplis la réserve de la pierre";
        }

        public static IEnumerable<(string Ou, string Texte)> Tous()
        {
            for (var phase = PhaseDeJeu.Explorer; phase <= PhaseDeJeu.Fonder; phase++) yield return ($"phase {phase}", Ouverture(phase));
            for (var tache = Tache.Capter; tache <= Tache.Purifier; tache++)
            {
                yield return ($"tâche {tache}", NomDeLaTache(tache));
                yield return ($"tâche {tache}.effet", EffetDeLaTache(tache));
            }
            foreach (var o in RegistreDesOuvrages.Tous)
            {
                yield return ($"ouvrage {o.Id}", OUVRAGES[o.Id]);
                yield return ($"ouvrage {o.Id}.effet", EffetDeLOuvrage(o));
            }
            foreach (var champ in typeof(Ecran).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (champ.IsLiteral && champ.GetRawConstantValue() is string chaine) yield return ($"royaume {champ.Name}", chaine);
        }
    }
}
