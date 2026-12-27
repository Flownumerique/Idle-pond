using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — le registre des reliques.
    ///
    /// Contenu pur, sans logique : dix-huit reliques, trois par lieu jouable (deux d'expédition,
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
            var fosse = Assises.Toutes[3].Id;
            var faille = Assises.Toutes[4].Id;
            var saumure = Assises.Toutes[5].Id;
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
                // La Fosse, la Faille, la Saumure (2026-12-01), au même gabarit.
                new Relique("relique-fosse-1", fosse, SourceDeRelique.Expedition,
                    new[] { "givrin", "silure" }, PorteeDeRelique.Lieu, fosse, 1.15),
                new Relique("relique-fosse-2", fosse, SourceDeRelique.Expedition,
                    new[] { "aveugle", "esturgeon" }, PorteeDeRelique.Tribu, "esturgeon", 1.20),
                new Relique("relique-fosse-exploit", fosse, SourceDeRelique.Exploit,
                    new string[0], PorteeDeRelique.Lieu, fosse, 1.25),
                new Relique("relique-faille-1", faille, SourceDeRelique.Expedition,
                    new[] { "cyprin", "dormeur" }, PorteeDeRelique.Lieu, faille, 1.15),
                new Relique("relique-faille-2", faille, SourceDeRelique.Expedition,
                    new[] { "salamandre", "bichir" }, PorteeDeRelique.Tribu, "bichir", 1.20),
                new Relique("relique-faille-exploit", faille, SourceDeRelique.Exploit,
                    new string[0], PorteeDeRelique.Lieu, faille, 1.25),
                new Relique("relique-saumure-1", saumure, SourceDeRelique.Expedition,
                    new[] { "myxine", "coelacanthe" }, PorteeDeRelique.Lieu, saumure, 1.15),
                new Relique("relique-saumure-2", saumure, SourceDeRelique.Expedition,
                    new[] { "chimere", "coelacanthe" }, PorteeDeRelique.Tribu, "coelacanthe", 1.20),
                new Relique("relique-saumure-exploit", saumure, SourceDeRelique.Exploit,
                    new string[0], PorteeDeRelique.Lieu, saumure, 1.25),
            };
        }

        public static readonly IReadOnlyList<Relique> Toutes = Construire();

        /// Les six reliques que rapportent les voyages de la boucle des reliques (2026-12-27), une par lieu.
        /// À part de `Toutes` : hors de la boucle, elles n'existent pas.
        public static readonly IReadOnlyList<Relique> DeVoyage = Assises.Toutes.Select(a => new Relique(
            "relique-" + a.Id + "-voyage", a.Id, SourceDeRelique.Voyage, new string[0], PorteeDeRelique.Tout, null,
            Constantes.FORCE_D_UNE_RELIQUE_DE_VOYAGE)).ToList();

        static readonly IReadOnlyDictionary<string, Relique> PAR_ID = Toutes.Concat(DeVoyage).ToDictionary(r => r.Id);

        public static Relique ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var r) ? r : null;

        /// Celle que rapporte le premier voyage dans ce lieu.
        public static Relique DuVoyage(string assiseId) => DeVoyage.FirstOrDefault(r => r.Assise == assiseId);

        public static IReadOnlyList<Relique> DuLieu(string assiseId) => Toutes.Where(r => r.Assise == assiseId).ToList();

        /// La relique qu'offre l'exploit d'un lieu, ou null s'il n'en a pas.
        public static Relique DExploit(string assiseId) =>
            Toutes.FirstOrDefault(r => r.Assise == assiseId && r.Source == SourceDeRelique.Exploit);
    }
}
