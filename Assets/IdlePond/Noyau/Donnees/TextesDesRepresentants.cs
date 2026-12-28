using System.Collections.Generic;
using System.Reflection;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// Les textes du premier représentant, celui de l'eau basse (2026-12-28). [appel] : l'auteur les relit. Le
    /// récit ne dit rien de plus qu'une eau sous la même roche (design des segments, §6, « Limite du récit »).
    /// </summary>
    public static class TextesDesRepresentants
    {
        static readonly string PART = TextesDeLaBoucle.N(Constantes.FORCE_DU_REVEIL);
        static readonly string HEURE = TextesDeLaBoucle.N(Constantes.DUREE_DU_REVEIL_SECONDES / 60);

        public static string Service() => $"Pendant les {HEURE} premières minutes de chaque vie, toute la mare donne ×{PART} mana. Pour toujours.";
        public static string Accueil() => $"L’eau basse est remontée, et son représentant reste chez toi. {Service()}";

        public static class Ecran
        {
            public const string TITRE = "Le représentant de l’eau basse";
            public const string RENCONTRE = "Ton expédition ne revient pas seule : le représentant de l’eau basse la suit. Son eau se vide. Va le voir dans Explorer.";
            public const string DEMANDE = "Son eau se vide. Cède-lui une part du mana qui arrive : ce que tu donnes n’est jamais perdu, même si tu rentres dans l’œuf.";
            public const string PROMESSE = "Une fois son eau remontée, il reste avec toi.";
            public const string RIEN = "Rien";
            public const string PART = "{0} %";
            public const string AVANCEE = "Son eau est remontée à {0} %.";
            public const string AVANCEE_TEMPS = "Son eau est remontée à {0} %. Pleine dans {1}.";
            public const string ACCUEILLI = "Il vit chez toi.";
            public const string AU_ROYAUME = "À la pierre, son peuple prend une tâche lui aussi.";
            public const string SOURCE_REVEIL = "le début de la vie";
        }

        public static IEnumerable<(string Ou, string Texte)> Tous()
        {
            yield return ("eau basse.service", Service());
            yield return ("eau basse.accueil", Accueil());
            foreach (var champ in typeof(Ecran).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (champ.IsLiteral && champ.GetRawConstantValue() is string chaine) yield return ($"représentant {champ.Name}", chaine);
        }
    }
}
