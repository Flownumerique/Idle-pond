using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// Les textes des cinq représentants (2026-12-28, 2026-12-29). [appel] : l'auteur les relit. Ils viennent d'eaux
    /// sous la même roche et n'en savent pas plus : ni pierre, ni extérieur (design des segments, §6, « Limite du récit »).
    /// Ils ne parlent pas : le premier à parler est l'esprit, à l'acte VIII.
    /// </summary>
    public static class TextesDesRepresentants
    {
        static string N(double x) => TextesDeLaBoucle.N(x);

        /// L'eau, son mal en une phrase, ce qu'elle demande.
        static readonly IReadOnlyDictionary<string, (string DeLEau, string Mal, string Demande)> EAUX = new Dictionary<string, (string, string, string)>
        {
            [Eaux.BASSE] = ("de l’eau basse", "Son eau se vide.",
                "Cède-lui une part du mana qui arrive : ce que tu donnes n’est jamais perdu, même si tu rentres dans l’œuf."),
            [Eaux.ORAGE] = ("de l’eau d’orage", "Son eau gronde, et les siens n’osent plus sortir.",
                $"Montre-leur qu’on peut partir : fais partir {N(Constantes.DEPARTS_SOUS_L_ORAGE)} expéditions pendant ses orages."),
            [Eaux.PRISE] = ("de l’eau prise", "Son eau s’est figée, et personne n’y tient plus parole.",
                $"Promets-lui de garder une relique, et tiens parole pendant {N(Constantes.VIES_D_UNE_PROMESSE)} renaissances de suite."),
            [Eaux.ROUGE] = ("de l’eau rouge", "Son eau brûle tout ce qu’elle touche.",
                $"Donne-lui {N(Constantes.RELIQUES_SACRIFIEES)} reliques : elles fondent, et ne te rendent aucun fragment."),
            [Eaux.CLOSE] = ("de l’eau close", "Son eau a tout oublié, jusqu’à son nom.",
                $"Montre-lui ce que tu n’as pas oublié : tiens en même temps {N(Constantes.RELIQUES_A_MONTRER_PAR_LIEU)} reliques de chacun des {N(Eaux.LieuxDemandes)} premiers lieux. Tu les gardes."),
        };

        public static string DeLEau(string eau) => EAUX[eau].DeLEau;
        public static string Titre(string eau) => "Le représentant " + DeLEau(eau);
        public static string Demande(string eau) => EAUX[eau].Mal + " " + EAUX[eau].Demande;

        public static string Rencontre(string eau) =>
            $"Ton expédition ne revient pas seule : le représentant {DeLEau(eau)} la suit. {EAUX[eau].Mal} Va le voir dans Explorer.";

        public static string Service(string eau)
        {
            switch (eau)
            {
                case Eaux.ORAGE: return $"Une expédition qui rapporte du savoir en rapporte {N(Constantes.SAVOIR_DE_L_EAU_D_ORAGE)} de plus. Pour toujours.";
                case Eaux.PRISE: return $"À chaque vie, une tribu que tu choisis donne ×{N(Constantes.FORCE_DE_L_EAU_PRISE)} mana.";
                case Eaux.ROUGE: return $"Une relique brisée donne ×{N(Constantes.FRAGMENTS_DE_L_EAU_ROUGE)} fragments, arrondi au-dessus. Pour toujours.";
                case Eaux.CLOSE: return "Tu gardes une relique de plus à chaque renaissance. Pour toujours.";
                default: return $"Pendant les {N(Constantes.DUREE_DU_REVEIL_SECONDES / 60)} premières minutes de chaque vie, toute la mare donne ×{N(Constantes.FORCE_DU_REVEIL)} mana. Pour toujours.";
            }
        }

        public static string Accueil(string eau) => $"Le représentant {DeLEau(eau)} reste chez toi. {Service(eau)}";

        /// Ce que tout représentant accueilli apporte, en plus de son service.
        public static string Commun() =>
            $"Son peuple exhale vers toi : +{N(Constantes.SOUFFLE_PAR_PEUPLE_ACCUEILLI * 100)} % de Souffle à chaque renaissance.";

        public static class Ecran
        {
            public const string PROMESSE = "Si tu l’aides, il reste avec toi.";
            public const string RIEN = "Rien";
            public const string PART = "{0} %";
            public const string AVANCEE = "Son eau est remontée à {0} %.";
            public const string AVANCEE_TEMPS = "Son eau est remontée à {0} %. Pleine dans {1}.";
            public const string ACCUEILLI = "Il vit chez toi.";
            public const string AU_ROYAUME = "À la pierre, son peuple prend une tâche lui aussi.";
            public const string SOURCE_REVEIL = "le début de la vie";
            public const string SOURCE_EAU_PRISE = "l’eau prise la porte";

            public const string ORAGE_AVANCEE = "Expéditions parties sous l’orage : {0} sur {1}.";
            public const string ORAGE_EN_COURS = "L’orage gronde encore {0}.";
            public const string ORAGE_A_VENIR = "Prochain orage dans {0}.";

            public const string PRISE_SANS_PROMESSE = "Choisis la relique que tu promets de garder.";
            public const string PRISE_AVANCEE = "Tu as promis de garder : {0}. Parole tenue {1} fois sur {2}.";
            public const string PRISE_CHANGER = "Promettre : {0} ? Les fois déjà tenues s’effacent.";
            public const string PRISE_A_CHOISIR = "Choisis la tribu de cette vie.";
            public const string PRISE_CONFIRMER = "Choisir {0} pour toute cette vie ?";
            public const string PRISE_PORTEE = "Dans cette vie : {0}.";

            public const string ROUGE_AVANCEE = "Reliques données : {0} sur {1}.";
            public const string ROUGE_SANS_RELIQUE = "Tu ne tiens aucune relique.";
            public const string ROUGE_CONFIRMER = "Donner {0} ? Elle fond, avec son éveil.";

            public const string CLOSE_AVANCEE = "Lieux dont tu tiens assez de reliques : {0} sur {1}.";
            public const string CLOSE_MONTRER = "Les lui montrer";

            public const string OUI = "Oui";
            public const string NON = "Non";
        }

        public static IEnumerable<(string Ou, string Texte)> Tous()
        {
            foreach (var eau in Eaux.Toutes)
                foreach (var texte in new[] { Titre(eau), Demande(eau), Rencontre(eau), Service(eau), Accueil(eau) }) yield return ("représentant " + eau, texte);
            yield return ("représentant.commun", Commun());
            foreach (var champ in typeof(Ecran).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (champ.IsLiteral && champ.GetRawConstantValue() is string chaine) yield return ($"représentant {champ.Name}", chaine);
        }
    }
}
