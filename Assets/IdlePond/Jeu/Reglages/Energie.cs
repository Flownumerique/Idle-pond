using System;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — combien d'images par seconde demander (2026-12-01). PUR : la `Boucle` lui
    /// dit le temps qui passe et si le joueur a touché quelque chose ; il rend la cadence.
    ///
    /// Un idle passe le plus clair de son temps à être regardé, pas joué. L'économie
    /// d'énergie tient donc en deux crans : 30 images au plus tant qu'on joue, et
    /// `IMAGES_AU_REPOS` dès que personne n'a touché l'écran ni le clavier depuis
    /// `REPOS_APRES_S`. Le premier toucher rend la cadence pleine à l'image suivante : la
    /// mare reste vivante, juste plus lente à se redessiner. Rien de la partie ne ralentit —
    /// le pas du noyau est fixe et ne dépend pas des images.
    /// </summary>
    public sealed class Energie
    {
        /// Le temps sans geste au bout duquel la mare passe au repos.
        public const double REPOS_APRES_S = 20.0;

        /// La cadence au repos, en économie d'énergie : les nageurs bougent encore.
        public const int IMAGES_AU_REPOS = 15;

        /// La cadence la plus haute en économie d'énergie, même si le joueur en a demandé plus.
        public const int IMAGES_EN_ECONOMIE = 30;

        double depuisLeDernierGeste;

        /// Vrai quand personne n'a joué depuis `REPOS_APRES_S`.
        public bool AuRepos => depuisLeDernierGeste >= REPOS_APRES_S;

        public void Avancer(double dt, bool geste)
        {
            if (geste) depuisLeDernierGeste = 0;
            else if (dt > 0 && !double.IsNaN(dt)) depuisLeDernierGeste += dt;
        }

        /// <summary>
        /// La cadence voulue, pour `Application.targetFrameRate` : -1 rend la main à l'écran
        /// (une image par rafraîchissement). Sans économie, c'est le réglage « Images par
        /// seconde », comme avant ; avec, il est plafonné à 30, puis 15 au repos.
        /// </summary>
        public static int ImagesVisees(Reglages r, bool mobile, bool auRepos)
        {
            var limite = Limite(r, mobile);
            var voulues = limite == LimiteDImages.Trente ? 30 : limite == LimiteDImages.Soixante ? 60 : -1;
            if (!r.EconomieDEnergie) return voulues;
            var plafond = auRepos ? IMAGES_AU_REPOS : IMAGES_EN_ECONOMIE;
            return voulues < 0 ? plafond : Math.Min(voulues, plafond);
        }

        /// La limite choisie, ou celle du support tant que le joueur n'a pas choisi.
        public static LimiteDImages Limite(Reglages r, bool mobile) =>
            r.Images ?? (mobile ? LimiteDImages.Trente : LimiteDImages.Soixante);
    }
}
