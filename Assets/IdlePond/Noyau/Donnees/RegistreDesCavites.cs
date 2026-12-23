using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — le registre des cavités du monde continu (2026-12-16, #190, fiches 4c de la
    /// Noue). Contenu pur, sur le modèle d'`Amenagements` : les identifiants entrent dans les
    /// saves, figés, nouvelles entrées en queue, jamais de réordonnancement ; les textes sont
    /// dans `Textes.cs`.
    ///
    /// Une seule entrée dans cette tranche : le passage des loches (fiche N-4, Q2 retenue le
    /// 16 décembre), un vestige d'ancien passage, paroi droite, au creux 3 sous leurs terriers,
    /// fermé par la vase. Les trois autres fiches de la Noue (la percée, le bras de gauche, le
    /// refuge) ont déjà leur mécanique et n'entrent pas ici.
    /// </summary>
    public static class RegistreDesCavites
    {
        /// Le passage des loches : l'identifiant écrit dans les saves.
        public const string PASSAGE_DES_LOCHES = "noue-passage-des-loches";

        /// La tribu qui le fait connaître : les loches, fouisseuses.
        const string LOCHE = "loche";

        public static readonly IReadOnlyList<Cavite> Toutes = new[]
        {
            // Creux 3 : celui des loches. Prix : 1 × CoutBaseDuPalier(5), Q4 rendue le 23 décembre 2026.
            new Cavite(PASSAGE_DES_LOCHES, "noue", Especes.ParId(LOCHE).Palier, CoteDeCavite.Droite, LOCHE,
                new PrixDAmenagement(MonnaieDAmenagement.Mana, Constantes.CREUX_D_ANCRAGE_DU_PASSAGE_DES_LOCHES,
                    Constantes.FACTEUR_DE_PRIX_DU_PASSAGE_DES_LOCHES)),
        };

        static readonly IReadOnlyDictionary<string, Cavite> PAR_ID = Toutes.ToDictionary(c => c.Id);

        public static Cavite ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var c) ? c : null;

        /// Les cavités d'un lieu, dans l'ordre du registre.
        public static IReadOnlyList<Cavite> DuLieu(string lieu) => Toutes.Where(c => c.Lieu == lieu).ToList();
    }
}
