using System.Collections.Generic;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Ce qu'une touche fait (2026-12-01). Les tiroirs suivent l'ordre du dock.
    public enum Geste { Continuer, Pause, Creuser, Toi, Especes, Debloquer, Oeuf, Bibliotheque }

    /// Ce que fait Échap — ou le bouton Retour d'Android, qu'Unity lit comme Échap.
    public enum Recul { Rien, FermerLeTiroir, RevenirALaPause, FermerLaPause, OuvrirLaPause, QuitterLaVue, RemonterDansLeTiroir }

    /// <summary>
    /// IdlePond — le clavier et le bouton Retour (2026-12-01). PUR : la racine lit les
    /// touches et demande ici ce qu'elles valent ; tout ce qui se décide se teste sans Unity.
    ///
    /// Échap recule d'un cran, toujours dans le même ordre : un tiroir ouvert se ferme (les
    /// réglages ouverts depuis la pause rendent la pause), la pause se ferme, et sinon la
    /// pause s'ouvre. Sous l'écran d'accueil, il ne fait rien : l'accueil n'a pas d'« avant ».
    /// Dans un tiroir à pages (une catégorie des réglages, un rayon ou un chapitre de la
    /// Bibliothèque), il remonte d'abord d'une page, comme le lien de retour (revue #66).
    /// Échap répond même raccourcis coupés — sur Android, c'est le bouton Retour.
    ///
    /// Les autres touches ne jouent que dans la mare : ni sous l'accueil, ni sous la pause,
    /// où une touche tapée par mégarde creuserait en aveugle.
    /// </summary>
    public static class Raccourcis
    {
        /// La touche, telle que l'écran l'écrit, et ce qu'elle fait. L'ordre est celui de la
        /// liste dans les réglages.
        public static readonly IReadOnlyList<(Geste Geste, string Touche, string Libelle)> Tous = new[]
        {
            (Geste.Continuer, E.TOUCHE_ENTREE, E.RACCOURCI_CONTINUER),
            (Geste.Pause, E.TOUCHE_ECHAP, E.RACCOURCI_PAUSE),
            (Geste.Creuser, E.TOUCHE_ESPACE, E.RACCOURCI_CREUSER),
            (Geste.Toi, "1", E.DOCK_TOI),
            (Geste.Especes, "2", E.DOCK_ESPECES),
            (Geste.Debloquer, "3", E.DOCK_EXPLORER),
            (Geste.Bibliotheque, "4", E.DOCK_JOURNAL),
            (Geste.Oeuf, "5", E.DOCK_OEUF),
        };

        /// `vueReduite` : la mare est en contemplation ou minimaliste (ticket #46) ; Échap y revient.
        public static Recul Echap(bool accueilOuvert, bool pauseOuverte, bool tiroirOuvert, bool reglagesDepuisLaPause,
            bool vueReduite = false, bool sousPage = false)
        {
            if (vueReduite && !accueilOuvert && !pauseOuverte && !tiroirOuvert) return Recul.QuitterLaVue;
            if (tiroirOuvert && sousPage) return Recul.RemonterDansLeTiroir;
            if (tiroirOuvert) return reglagesDepuisLaPause ? Recul.RevenirALaPause : Recul.FermerLeTiroir;
            if (accueilOuvert) return Recul.Rien;
            return pauseOuverte ? Recul.FermerLaPause : Recul.OuvrirLaPause;
        }

        /// Entrée continue depuis l'écran d'accueil — sauf si un tiroir (les réglages) le recouvre.
        public static bool ContinuerPermis(Reglages r, bool accueilOuvert, bool tiroirOuvert) =>
            r.Raccourcis && accueilOuvert && !tiroirOuvert;

        /// Une touche autre qu'Échap et Entrée compte-t-elle maintenant ?
        /// Pas en contemplation ni en vue minimaliste (ticket #46) : Espace y creuserait sans
        /// bouton visible, un achat invisible.
        public static bool Permis(Reglages r, bool accueilOuvert, bool pauseOuverte, bool vueReduite = false) =>
            r.Raccourcis && !accueilOuvert && !pauseOuverte && !vueReduite;
    }
}
