using System.Collections.Generic;
using System.Linq;

namespace IdlePond.Noyau.Donnees
{
    /// <summary>
    /// IdlePond — le registre des aménagements (2026-12-09, spec du premier refuge permanent).
    /// Contenu pur, sur le modèle de `Chapitres` : les identifiants entrent dans les saves, figés,
    /// nouvelles entrées en queue ; les textes sont dans `Textes.cs`.
    ///
    /// Une seule entrée dans cette tranche : le refuge sous les racines (D1), au dernier creux de
    /// la Noue. Sa proposition devient connue à l'ouverture du chapitre « Un endroit » (D2) ; il se
    /// paie une fois, en mana (D3), et tient les six creux de la Noue à chaque renaissance (D4, D5).
    /// Les futurs sites (#75, #76, #78) font chacun l'objet d'un arbitrage séparé.
    /// </summary>
    public static class Amenagements
    {
        /// Le refuge sous les racines : l'identifiant écrit dans les saves.
        public const string REFUGE = "refuge-sous-les-racines";

        /// Le chapitre dont l'ouverture rend la proposition du refuge connue (D2).
        public const string CHAPITRE_DE_LA_DECOUVERTE = "chapitre-un-endroit";

        /// Le dernier creux de la Noue, où se trouve le refuge (D1).
        static readonly int CREUX_DU_REFUGE = Assises.ParId("noue").IndexPremierPalier + Assises.ParId("noue").NombreDePaliers - 1;

        public static readonly IReadOnlyList<Amenagement> Tous = new[]
        {
            new Amenagement(REFUGE, 4, "noue", CREUX_DU_REFUGE,
                new DeclencheurDeSucces(QuoiDeclencheur.Chapitre, Espece: CHAPITRE_DE_LA_DECOUVERTE),
                CREUX_DU_REFUGE + 1,
                new PrixDAmenagement(MonnaieDAmenagement.Mana, Constantes.CREUX_D_ANCRAGE_DU_REFUGE, Constantes.FACTEUR_DE_PRIX_DU_REFUGE)),
        };

        static readonly IReadOnlyDictionary<string, Amenagement> PAR_ID = Tous.ToDictionary(a => a.Id);

        public static Amenagement ParId(string id) => id != null && PAR_ID.TryGetValue(id, out var a) ? a : null;
    }

    /// <summary>
    /// Les mises en scène qui ne se jouent qu'une fois (D7), consignées dans
    /// `EtatPermanent.ScenesJouees` dans l'ordre de ce registre. Identifiants figés, nouvelles
    /// entrées en queue. Aucun effet économique.
    /// </summary>
    public static class MisesEnScene
    {
        /// #77 : le premier retour volontaire à la berge après un réveil au refuge.
        public const string PREMIER_RETOUR_A_LA_NOUE = "premier-retour-a-la-noue";

        /// L'indice du glissement vers l'arche (2026-12-16, arbitrage de l'auteur, point 5) : le
        /// léger mouvement de caméra de la première découverte du refuge, joué une fois.
        public const string DECOUVERTE_DU_REFUGE_MONTREE = "decouverte-du-refuge-montree";

        /// … et la première visite voulue : le joueur a lui-même glissé jusqu'à l'arche, l'indice
        /// (lueur et Sève au bord droit) s'éteint pour de bon.
        public const string PREMIERE_VISITE_DU_REFUGE = "premiere-visite-du-refuge";

        public static readonly IReadOnlyList<string> Toutes = new[]
        {
            PREMIER_RETOUR_A_LA_NOUE, DECOUVERTE_DU_REFUGE_MONTREE, PREMIERE_VISITE_DU_REFUGE,
        };

        /// Celles qui se disent par une annonce ; les autres sont silencieuses (un geste de la caméra).
        public static bool EstAnnoncee(string id) => id == PREMIER_RETOUR_A_LA_NOUE;

        public static bool Existe(string id) => id != null && Toutes.Contains(id);
    }
}
