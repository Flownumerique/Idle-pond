using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — les sept ouvrages du royaume (phase 4, 2026-12-28), un par palier franchi, bâtis dans
    /// l'ordre et pour toujours. Le huitième palier n'en ouvre pas : c'est l'eau pure. Identifiants figés.
    /// </summary>
    public static class RegistreDesOuvrages
    {
        public static readonly IReadOnlyList<Ouvrage> Tous = new[]
        {
            new Ouvrage("ouvrage-canaux", EffetDOuvrage.Capter, 1.5),
            new Ouvrage("ouvrage-carriere", EffetDOuvrage.Batir, 2),
            new Ouvrage("ouvrage-bassins", EffetDOuvrage.Purifier, 1.5),
            new Ouvrage("ouvrage-phare", EffetDOuvrage.Veiller, 1.5),
            new Ouvrage("ouvrage-ecluses", EffetDOuvrage.Capter, 1.5),
            new Ouvrage("ouvrage-maison", EffetDOuvrage.Dons, 2),
            new Ouvrage("ouvrage-vasque", EffetDOuvrage.Purifier, 1.5),
        };

        public static Ouvrage ParId(string id) => Tous.FirstOrDefault(o => o.Id == id);

        /// Tous les peuples qui peuvent tenir une tâche : les six lieux, puis les cinq eaux.
        public static readonly IReadOnlyList<string> PEUPLES = Assises.Toutes.Select(a => a.Id).Concat(Eaux.Toutes).ToList();

        /// La tâche que le peuple de ce lieu porte le mieux (design des segments, §6 bis).
        public static Tache DonDuPeuple(string lieu)
        {
            switch (lieu)
            {
                case "noue": case "gour": return Tache.Capter;
                case "fosse": case "faille": case Eaux.PRISE: case Eaux.ROUGE: return Tache.Batir;
                case "aven": case Eaux.BASSE: case Eaux.ORAGE: return Tache.Veiller;
                default: return Tache.Purifier;
            }
        }
    }
}
