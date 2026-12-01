using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — le registre des reliques.
    ///
    /// Contenu pur, sans logique : neuf reliques, trois par lieu jouable (deux d'expédition,
    /// une d'exploit). Les identifiants entrent dans les saves : figés, nouvelles entrées en
    /// queue. Les ids d'assise viennent de `Assises`, jamais en littéral.
    /// </summary>
    public static class Reliques
    {
        static IReadOnlyList<Relique> Construire()
        {
            var noue = Assises.Toutes[0].Id;
            var gour = Assises.Toutes[1].Id;
            var aven = Assises.Toutes[2].Id;
            return new[]
            {
                new Relique("relique-noue-1", noue, SourceDeRelique.Expedition,
                    new[] { "vairon", "loche", "epinoche", "chabot", "lamproie", "ombre" },
                    PorteeDeRelique.Tribu, "vairon", 1.20),
                new Relique("relique-noue-2", noue, SourceDeRelique.Expedition,
                    new[] { "loche", "chabot" },
                    PorteeDeRelique.Lieu, noue, 1.15),
                new Relique("relique-noue-exploit", noue, SourceDeRelique.Exploit,
                    new string[0],
                    PorteeDeRelique.Lieu, noue, 1.25),
                new Relique("relique-gour-1", gour, SourceDeRelique.Expedition,
                    new[] { "epinoche", "ombre" },
                    PorteeDeRelique.Lieu, gour, 1.15),
                new Relique("relique-gour-2", gour, SourceDeRelique.Expedition,
                    new[] { "chabot", "lamproie" },
                    PorteeDeRelique.Tribu, "lamproie", 1.20),
                new Relique("relique-gour-exploit", gour, SourceDeRelique.Exploit,
                    new string[0],
                    PorteeDeRelique.Tout, null, 1.10),
                // L'Aven (2026-12-01), au même gabarit : deux d'expédition, une d'exploit.
                new Relique("relique-aven-1", aven, SourceDeRelique.Expedition,
                    new[] { "neonelle", "hachette" },
                    PorteeDeRelique.Lieu, aven, 1.15),
                new Relique("relique-aven-2", aven, SourceDeRelique.Expedition,
                    new[] { "archer", "torpillon" },
                    PorteeDeRelique.Tribu, "torpillon", 1.20),
                new Relique("relique-aven-exploit", aven, SourceDeRelique.Exploit,
                    new string[0],
                    PorteeDeRelique.Lieu, aven, 1.25),
            };
        }

        public static readonly IReadOnlyList<Relique> Toutes = Construire();

        public static Relique ParId(string id) => Toutes.FirstOrDefault(r => r.Id == id);

        public static IReadOnlyList<Relique> DuLieu(string assiseId) => Toutes.Where(r => r.Assise == assiseId).ToList();

        /// La relique qu'offre l'exploit d'un lieu, ou null s'il n'en a pas.
        public static Relique DExploit(string assiseId) =>
            Toutes.FirstOrDefault(r => r.Assise == assiseId && r.Source == SourceDeRelique.Exploit);
    }
}
