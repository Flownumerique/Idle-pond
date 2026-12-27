using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — les cavités du monde continu dans l'état (2026-12-16, #190, fiche N-4).
    ///
    /// Le modèle est celui du refuge (`Refuges`), sans second moteur :
    ///   - la DÉCOUVERTE ne se stocke pas : elle se relit sur l'état (la tribu de la cavité
    ///     accueillie au moins une fois, son creux ouvert dans la vie). Elle survit donc à la
    ///     renaissance sans rien garder : la fente se revoit dès que le creux est rouvert, et tout
    ///     de suite si le refuge tient la Noue ;
    ///   - l'OUVERTURE est une transition unique du réducteur, payée en mana, refusée en rendant
    ///     la MÊME référence. Aucun compteur de technique, aucun effet de production ni de coût.
    ///     Elle vit dans `EtatCycle.CavitesOuvertes` : la renaissance la vide (la vase revient).
    ///
    /// Le simulateur n'ouvre aucune cavité : sans ouverture, rien ne change (parité).
    /// </summary>
    public static class Cavites
    {
        /// <summary>
        /// Le prix d'ouverture : `Facteur × CoutBaseDuPalier(CreuxDAncrage)`. Fixe, sans aucun
        /// levier — ni technique, ni succès, ni bonus ne le baissent. [P] pour le passage des loches.
        /// </summary>
        public static Decimal Prix(Cavite cavite) =>
            Economie.CoutBaseDuPalier(cavite.Prix.CreuxDAncrage).Mul(cavite.Prix.Facteur);

        /// La tribu de la cavité a été accueillie au moins une fois, toutes vies confondues.
        static bool TribuConnue(EtatJeu etat, Cavite cavite) =>
            etat.Permanent.TribusAccueillies.Contains(cavite.Tribu);

        /// <summary>
        /// Découverte DANS CETTE VIE : la tribu connue et le creux de la cavité ouvert. C'est ce que
        /// la scène montre (la fente obstruée) et ce qui rend l'ouverture achetable.
        /// </summary>
        public static bool EstDecouverte(EtatJeu etat, Cavite cavite) =>
            cavite != null && TribuConnue(etat, cavite) && etat.Cycle.PaliersOuverts > cavite.Creux;

        /// Ouverte dans cette vie.
        public static bool EstOuverte(EtatJeu etat, Cavite cavite) =>
            cavite != null && (etat.Cycle.CavitesOuvertes.Contains(cavite.Id) || OuverteParLaFouille(etat, cavite));

        /// La boucle des reliques (2026-12-27) : le passage des loches est la première cavité de la Noue.
        /// Fouillé une fois, il reste ouvert pour toujours.
        static bool OuverteParLaFouille(EtatJeu etat, Cavite cavite) =>
            BoucleDesReliques.Active(etat) && Fouilles.Connue(etat, RegistreDesFouilles.DuLieu(cavite.Lieu)[0]);

        /// <summary>
        /// L'état d'une cavité, pour la scène et l'écran : inconnue, découverte ou ouverte. Un
        /// identifiant inconnu du registre se lit inconnu.
        /// </summary>
        public static EtatDeCavite Lire(EtatJeu etat, string id)
        {
            var cavite = RegistreDesCavites.ParId(id);
            if (EstOuverte(etat, cavite)) return EtatDeCavite.Ouverte;
            return EstDecouverte(etat, cavite) ? EtatDeCavite.Decouverte : EtatDeCavite.Inconnue;
        }

        /// <summary>
        /// Découverte dans une vie quelconque, passée ou présente : la tribu connue et le creux
        /// atteint au moins une fois (`ProfondeurMaxAtteinte` compte les creux ouverts, comme
        /// `PaliersOuverts`). Un seuil qui ne redescend jamais, lu sans champ nouveau.
        /// </summary>
        public static bool AEteDecouverte(EtatJeu etat, Cavite cavite) =>
            cavite != null && TribuConnue(etat, cavite) && etat.Permanent.ProfondeurMaxAtteinte > cavite.Creux;

        /// <summary>
        /// Le prédicat d'Explorer (Q1, décidée le 16 décembre 2026) : Explorer se révèle à la
        /// découverte d'une cavité (le passage des loches) OU quand la profondeur la plus basse
        /// jamais atteinte vaut au moins `ProfondeurQuiReveleExplorer` (6 : toute la Noue
        /// ouverte). Lu sur l'état existant, sans champ ni migration ; les deux termes ne
        /// redescendent jamais, pas même à la renaissance. Une sauvegarde passée par le Gour a
        /// une profondeur maximale d'au moins 7 : elle garde Explorer.
        /// </summary>
        public static bool ExplorerEstRevele(EtatJeu etat) =>
            etat.Permanent.ProfondeurMaxAtteinte >= ProfondeurQuiReveleExplorer
            || RegistreDesCavites.Toutes.Any(c => AEteDecouverte(etat, c));

        /// La profondeur maximale qui révèle Explorer : tous les creux de la Noue (6).
        public static int ProfondeurQuiReveleExplorer
        {
            get
            {
                var noue = Assises.ParId("noue");
                return noue.IndexPremierPalier + noue.NombreDePaliers;
            }
        }

        /// <summary>
        /// Ouvrir une cavité : refusé — la MÊME référence — si elle est inconnue du registre, non
        /// découverte dans cette vie, déjà ouverte, ou si le prix n'est pas payable. Sinon, dans une
        /// seule transition : le mana est débité et la cavité s'inscrit, dans l'ordre du registre.
        /// Aucun compteur de technique, aucun effet, le Souffle intact. Un second appel rend la même
        /// référence : rien n'est payé deux fois.
        ///
        /// `cavite` est l'entrée du registre ; une mesure peut y passer une copie au prix changé.
        /// </summary>
        public static EtatJeu Ouvrir(EtatJeu etat, Cavite cavite)
        {
            if (cavite == null || RegistreDesCavites.ParId(cavite.Id) == null) return etat;
            // Dans la boucle, une cavité ne s'achète plus : elle se fouille.
            if (BoucleDesReliques.Active(etat)) return etat;
            if (!EstDecouverte(etat, cavite) || EstOuverte(etat, cavite)) return etat;
            var prix = Prix(cavite);
            if (etat.Cycle.ManaCourant.Lt(prix)) return etat;
            var ouvertes = RegistreDesCavites.Toutes
                .Where(c => c.Id == cavite.Id || etat.Cycle.CavitesOuvertes.Contains(c.Id))
                .Select(c => c.Id).ToArray();
            return etat with
            {
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Sub(prix),
                    CavitesOuvertes = ouvertes,
                },
            };
        }
    }
}
