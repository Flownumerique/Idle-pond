using System.Collections.Generic;
using IdlePond.Noyau;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — ce qui fait vibrer le téléphone, et combien de temps (2026-12-01). PUR : la
    /// scène reçoit les événements de jeu et demande ici la durée ; le `Vibreur` la joue.
    ///
    /// Peu de choses vibrent, et brièvement : un toucher de la mare (un effleurement), un
    /// seuil d'espèce, une tribu ralliée, la percée vers un lieu, la renaissance. Creuser un
    /// palier ordinaire ne vibre pas — la file et les verbes de l'arbre creusent seuls, et
    /// un téléphone qui bourdonne sans qu'on l'ait touché se pose à l'envers sur la table.
    /// Un lot d'événements ne vibre qu'une fois, de sa durée la plus longue : un achat ×10 ou
    /// Max ne produit qu'un retour.
    ///
    /// La hiérarchie (décision de l'auteur, 2026-12-10) : un achat ordinaire ne vibre pas ; le
    /// héros qui grandit, court (25 ms) ; une transformation de son corps (un nouveau stade), un
    /// peu plus ; la percée et la renaissance, un retour distinct, sans excès. Le réglage du
    /// joueur et l'appareil décident en dernier (`Vibreur`).
    /// </summary>
    public static class Vibrations
    {
        public const int TOUCHER_MS = 12;
        public const int SEUIL_MS = 25;
        public const int HEROS_GRANDI_MS = 25;
        public const int TRANSFORMATION_MS = 40;
        public const int RALLIEMENT_MS = 40;
        public const int PERCEE_MS = 60;
        public const int RENAISSANCE_MS = 90;

        /// La durée d'un événement, ou 0 s'il ne vibre pas.
        public static int DureeMs(EvenementDeJeu e)
        {
            switch (e.Genre)
            {
                case GenreDEvenement.CreuxOuvert: return Economie.EstUnePercee((int)e.Valeur) ? PERCEE_MS : 0;
                case GenreDEvenement.SeuilFranchi:
                case GenreDEvenement.TribuEvoluee: return SEUIL_MS;
                case GenreDEvenement.HerosGrandi:
                    return e.Sujet == Evenements.SUJET_TRANSFORMATION ? TRANSFORMATION_MS : HEROS_GRANDI_MS;
                case GenreDEvenement.EspeceConvaincue: return RALLIEMENT_MS;
                case GenreDEvenement.Renaissance: return RENAISSANCE_MS;
                default: return 0;
            }
        }

        /// La vibration d'un lot : la plus longue de ses événements, 0 si aucun ne vibre.
        public static int DuLot(IEnumerable<EvenementDeJeu> evenements)
        {
            var plusLongue = 0;
            foreach (var e in evenements)
            {
                var duree = DureeMs(e);
                if (duree > plusLongue) plusLongue = duree;
            }
            return plusLongue;
        }
    }
}
