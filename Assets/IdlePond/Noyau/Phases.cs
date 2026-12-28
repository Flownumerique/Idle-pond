using System;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// Les quatre phases du jeu, dans l'ordre (décision de l'auteur, 2026-12-28).
    public enum PhaseDeJeu { Creuser = 1, Explorer, Voyager, Fonder }

    /// <summary>
    /// IdlePond — les quatre phases (2026-12-28) : creuser, explorer, voyager, fonder.
    ///
    /// Une phase s'ouvre devant le mur que la précédente ne franchit plus : le fond du Gour (l'Aven
    /// demande des cavités), le fond de l'Aven (la Fosse demande un savoir), la pierre. Elle se lit sur
    /// la profondeur atteinte, dans cette vie ou une autre : rien à sauvegarder, et elle ne recule jamais.
    /// Hors de la boucle des reliques, tout reste à la première phase.
    /// </summary>
    public static class Phases
    {
        /// Combien de creux ouvrent cette phase.
        public static int CreuxQuiOuvre(PhaseDeJeu phase)
        {
            switch (phase)
            {
                case PhaseDeJeu.Explorer: return Assises.ParId("aven").IndexPremierPalier;
                case PhaseDeJeu.Voyager: return Assises.ParId("fosse").IndexPremierPalier;
                case PhaseDeJeu.Fonder: return Constantes.NOMBRE_DE_PALIERS;
                default: return 0;
            }
        }

        public static PhaseDeJeu De(EtatJeu etat)
        {
            if (!BoucleDesReliques.Active(etat)) return PhaseDeJeu.Creuser;
            var creux = Math.Max(etat.Permanent.ProfondeurMaxAtteinte, etat.Cycle.PaliersOuverts);
            for (var phase = PhaseDeJeu.Fonder; phase > PhaseDeJeu.Creuser; phase--)
                if (creux >= CreuxQuiOuvre(phase)) return phase;
            return PhaseDeJeu.Creuser;
        }

        public static bool Ouverte(EtatJeu etat, PhaseDeJeu phase) => De(etat) >= phase;
    }
}
