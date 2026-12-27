using System;
using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — les dix-huit cavités à fouiller (étape 2, 2026-12-27), trois par lieu. Contenu pur :
    /// les identifiants entrent dans les saves, figés ; les noms sont dans `Textes.cs`.
    ///
    /// Chacune rend une des dix-huit reliques d'avant la boucle : l'identifiant ne change pas, une ancienne
    /// partie garde ce qu'elle a trouvé. La première cavité de la Noue est le passage des loches, que
    /// `RegistreDesCavites` dessine dans la scène.
    /// </summary>
    public static class RegistreDesFouilles
    {
        static readonly RegleDeRelique[] REGLES =
        {
            RegleDeRelique.ToucherFaitFouiller, RegleDeRelique.TravauxDuGourPourLaNoue, RegleDeRelique.ElanDeLaFouilleSuivante,
            RegleDeRelique.RepriseAMoitieGardee, RegleDeRelique.TribuEnVoyagePresente, RegleDeRelique.VoyagesPlusCourts,
        };

        public static readonly IReadOnlyList<CaviteAFouiller> Toutes = Assises.Toutes.SelectMany((lieu, l) => new[] { 1, 2, 3 }.Select(rang =>
            new CaviteAFouiller(
                $"cavite-{lieu.Id}-{rang}", lieu.Id, rang,
                rang == 3 ? $"relique-{lieu.Id}-exploit" : $"relique-{lieu.Id}-{rang}",
                rang == 1 ? Constantes.FORCE_DE_LA_PREMIERE_RELIQUE : rang == 3 ? Constantes.FORCE_DE_LA_TROISIEME_RELIQUE : 1,
                rang == 2 ? REGLES[l] : RegleDeRelique.Aucune,
                Constantes.TRAVAIL_DE_LA_PREMIERE_CAVITE * Math.Pow(Constantes.TRAVAIL_PAR_LIEU, l) * Constantes.TRAVAIL_PAR_RANG_DE_CAVITE[rang - 1],
                1 << (rang - 1)))).ToList();

        static readonly IReadOnlyDictionary<string, CaviteAFouiller> PAR_ID = Toutes.ToDictionary(c => c.Id);
        static readonly IReadOnlyDictionary<string, CaviteAFouiller> PAR_RELIQUE = Toutes.ToDictionary(c => c.Relique);

        public static CaviteAFouiller ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var c) ? c : null;

        /// La cavité qui rend cette relique ; null pour une relique de voyage.
        public static CaviteAFouiller DeLaRelique(string relique) => relique != null && PAR_RELIQUE.TryGetValue(relique, out var c) ? c : null;

        public static IReadOnlyList<CaviteAFouiller> DuLieu(string lieu) => Toutes.Where(c => c.Lieu == lieu).ToList();

        /// La relique qui porte cette règle.
        public static string ReliqueDe(RegleDeRelique regle) => Toutes.First(c => c.Regle == regle).Relique;
    }
}
