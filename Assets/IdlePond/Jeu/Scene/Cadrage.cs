using System;

namespace IdlePond.Jeu.Scene
{
    /// `Rapproche` (ticket #34) : en portrait, la scène est vue de plus près, centrée sur l'alevin.
    /// `SurLeHeros` (navigation du 2026-12-08) : la vue rapprochée du héros, choisie par le joueur.
    public sealed record DimensionsDuRendu(int Facteur, int Largeur, int Hauteur, bool Rapproche = false, bool SurLeHeros = false);

    /// <summary>
    /// Les trois cadrages (UI-UX-V2-NAVIGATION §5, #46) : la vue rapprochée du héros, la vue du
    /// lieu — la vue principale, celle du lancement — et la vue d'ensemble de la mare et de ses
    /// profondeurs. Rien que la caméra ; aucun n'est gardé dans la sauvegarde.
    /// </summary>
    public enum ModeDeCadrage { Lieu, Heros, Ensemble }

    /// <summary>
    /// Les limites réelles du décor d'un lieu, en x (#30) : le cadrage « le lieu » s'y déplace
    /// sans jamais montrer au-delà. Les ordinaires sont celles du décor de 576 px.
    /// </summary>
    public sealed record BordsDuDecor(int Gauche, int Droite)
    {
        public int Largeur => Droite - Gauche;
        public static readonly BordsDuDecor ORDINAIRES =
            new BordsDuDecor(Gabarits.GAUCHE_DU_DECOR, Gabarits.GAUCHE_DU_DECOR + Gabarits.LARGEUR_DU_DECOR);
    }

    /// Ce que voit la caméra, en pixels du monde (y monte). La bande i occupe
    /// [−(i+1)·56 ; −i·56].
    public sealed record ChampDeCamera(int Gauche, int Haut, int Largeur, int Hauteur)
    {
        public int Bas => Haut - Hauteur;
    }

    /// <summary>
    /// IdlePond — le cadrage du rendu pixel (spec DA §2). Pur : k, la taille de la texture et
    /// le champ de la caméra se calculent sans Unity, et se testent.
    /// </summary>
    public static class Cadrage
    {
        /// Le cadrage voisin quand la molette tourne (alternative à la souris, #29) : vers le haut,
        /// on se rapproche (ensemble, lieu, héros) ; vers le bas, on recule (héros, lieu, ensemble,
        /// ce dernier dès deux profondeurs). Sans mouvement, rien ne change.
        public static ModeDeCadrage ApresLaMolette(ModeDeCadrage mode, float deltaY, bool ensemblePossible)
        {
            if (deltaY < 0f) return mode == ModeDeCadrage.Ensemble ? ModeDeCadrage.Lieu : ModeDeCadrage.Heros;
            if (deltaY > 0f)
            {
                if (mode == ModeDeCadrage.Heros) return ModeDeCadrage.Lieu;
                return ensemblePossible ? ModeDeCadrage.Ensemble : ModeDeCadrage.Lieu;
            }
            return mode;
        }

        /// k est ENTIER : tous les pixels du dessin ont la même taille à l'écran. La texture
        /// tient dans le cadre ; le reste (moins de k pixels) prend le fond de #scene.
        public static DimensionsDuRendu Dimensions(int largeurPx, int hauteurPx)
        {
            if (largeurPx < 1 || hauteurPx < 1) return null;
            var k = Math.Max(1, (int)Math.Round(largeurPx / (double)Gabarits.LARGEUR_VISEE, MidpointRounding.AwayFromZero));
            // Ticket #34 : en portrait, à la largeur visée, une bande de 84 px se perdait dans
            // des centaines de pixels de roche. On se rapproche (k entier plus grand) jusqu'à
            // ce que la hauteur vue tienne dans `HAUTEUR_DE_LA_BANDE_ACTIVE`, sans descendre sous
            // `LARGEUR_RAPPROCHEE` : l'alevin adulte (97 px) y tient encore avec du champ.
            if (hauteurPx > largeurPx)
            {
                var parLaLargeur = largeurPx / LARGEUR_RAPPROCHEE;
                var parLaHauteur = (int)Math.Ceiling(hauteurPx / (double)HAUTEUR_DE_LA_BANDE_ACTIVE);
                var rapproche = Math.Min(parLaLargeur, parLaHauteur);
                if (rapproche > k) return new DimensionsDuRendu(rapproche, Math.Max(1, largeurPx / rapproche), Math.Max(1, hauteurPx / rapproche), true);
            }
            return new DimensionsDuRendu(k, Math.Max(1, largeurPx / k), Math.Max(1, hauteurPx / k));
        }

        /// Le zoom libre garde le corps et sa bande dans le cadre disponible, y compris
        /// lorsqu'un volet réduit sa hauteur. Facteur entier, sans agrandir les sprites.
        public static DimensionsDuRendu DimensionsLibres(int largeurPx, int hauteurPx, double zoom, bool surLeHeros = false)
        {
            var lieu = Dimensions(largeurPx, hauteurPx);
            if (lieu == null) return null;
            if (double.IsNaN(zoom) || double.IsInfinity(zoom) || zoom <= 0) zoom = 1;
            var k = Math.Max(1, (int)Math.Round(lieu.Facteur * Math.Min(4, zoom)));
            var tient = Math.Max(1, Math.Min(largeurPx / LARGEUR_DU_HEROS_DE_PRES,
                hauteurPx / HAUTEUR_DU_HEROS_DE_PRES));
            k = Math.Min(k, tient);
            return new DimensionsDuRendu(k, Math.Max(1, largeurPx / k), Math.Max(1, hauteurPx / k), lieu.Rapproche, surLeHeros);
        }

        /// En portrait (ticket #34) : la largeur vue ne descend pas sous ceci…
        public const int LARGEUR_RAPPROCHEE = 144;
        /// … et la hauteur vue vise ceci : deux bandes, l'eau et le bord à creuser.
        public const int HAUTEUR_DE_LA_BANDE_ACTIVE = 2 * Gabarits.HAUTEUR_DE_BANDE;

        /// Tout tient : le haut de la coupe en haut du cadre. Sinon, le bas de la coupe en bas
        /// du cadre — c'est là que vit le héros. Le champ est centré sur la largeur visée.
        public static ChampDeCamera Cadrer(DimensionsDuRendu d, int nombreDeBandes) =>
            Cadrer(d, nombreDeBandes, nombreDeBandes);

        /// <summary>
        /// La rive : ce qu'on garde de roche sous l'eau creusée quand celle-ci dépasse le cadre.
        /// Une demi-bande. Sans elle, le bas de l'eau collait au bas du cadre, et ce que la roche
        /// annonce — la roche du lieu suivant et les lueurs de sa magie (« voir venir »,
        /// 2026-11-25) — n'était jamais à l'écran dès que l'eau dépassait le cadre : la Noue en
        /// paysage, le Gour partout.
        /// </summary>
        public const int RIVE_DE_ROCHE = Gabarits.HAUTEUR_DE_BANDE / 2;

        /// <summary>
        /// Avec la roche à creuser dessinée sous l'eau : la coupe part de la surface tant que
        /// l'eau CREUSÉE tient dans le cadre — la roche remplit alors le dessous au lieu du
        /// vide. Sinon, le bas de l'eau creusée remonte d'une rive au-dessus du bas du cadre,
        /// pour qu'on voie ce qui vient. La rive cède avant la bande du héros : la roche ne la
        /// pousse jamais hors de l'écran.
        /// </summary>
        public static ChampDeCamera Cadrer(DimensionsDuRendu d, int bandesOuvertes, int bandesDessinees) =>
            Cadrer(d, bandesOuvertes, bandesDessinees, null);

        /// <summary>
        /// Le même cadrage, déplacé en largeur (#30) : `decalage` pixels à droite (négatif : à
        /// gauche) du cadrage ordinaire, ou centré sur `centre` au lieu de la largeur visée, sans
        /// sortir de `bords`. Sans bords, ni décalage, ni centre : le cadrage ordinaire, au pixel.
        /// </summary>
        public static ChampDeCamera Cadrer(DimensionsDuRendu d, int bandesOuvertes, int bandesDessinees,
            BordsDuDecor bords, int decalage = 0, int? centre = null)
        {
            if (d.SurLeHeros) return CadrerSurLeHeros(d, bandesOuvertes, bandesDessinees);
            if (d.Rapproche) return CadrerDePres(d, bandesOuvertes, bandesDessinees, bords, decalage);
            var voulue = (centre ?? Gabarits.LARGEUR_VISEE / 2) - d.Largeur / 2 + decalage;
            var gauche = bords == null ? voulue : GaucheBornee(voulue, d.Largeur, bords);
            var eau = Math.Max(0, bandesOuvertes) * Gabarits.HAUTEUR_DE_BANDE;
            var tout = Math.Max(eau, Math.Max(0, bandesDessinees) * Gabarits.HAUTEUR_DE_BANDE);
            if (tout <= d.Hauteur || eau <= d.Hauteur) return new ChampDeCamera(gauche, 0, d.Largeur, d.Hauteur);
            var rive = Math.Max(0, Math.Min(tout - eau, Math.Min(RIVE_DE_ROCHE, d.Hauteur - Gabarits.HAUTEUR_DE_BANDE)));
            return new ChampDeCamera(gauche, d.Hauteur - eau - rive, d.Largeur, d.Hauteur);
        }

        /// <summary>
        /// Vu de près (ticket #34) : centré sur l'alevin en largeur, sans sortir du décor ; en
        /// hauteur, le bas de l'eau et le bord à creuser (la rive) toujours à l'écran, la bande
        /// de l'alevin au-dessus, jamais plus haut que la surface. La roche plus bas reste à
        /// découvrir ; le recul volontaire est la vue d'ensemble.
        /// </summary>
        static ChampDeCamera CadrerDePres(DimensionsDuRendu d, int bandesOuvertes, int bandesDessinees,
            BordsDuDecor bords = null, int decalage = 0)
        {
            var b = bords ?? BordsDuDecor.ORDINAIRES;
            var gauche = Math.Max(b.Gauche, Math.Min(Gabarits.X_DU_HEROS - d.Largeur / 2 + decalage, b.Droite - d.Largeur));
            var eau = Math.Max(0, bandesOuvertes) * Gabarits.HAUTEUR_DE_BANDE;
            var tout = Math.Max(eau, Math.Max(0, bandesDessinees) * Gabarits.HAUTEUR_DE_BANDE);
            var rive = Math.Max(0, Math.Min(tout - eau, Math.Min(RIVE_DE_ROCHE, d.Hauteur - Gabarits.HAUTEUR_DE_BANDE)));
            var haut = Math.Min(0, d.Hauteur - eau - rive);
            return new ChampDeCamera(gauche, haut, d.Largeur, d.Hauteur);
        }

        /// <summary>
        /// Revisiter une bande découverte (ticket #28) : la caméra la centre, sans monter plus
        /// haut que la surface ni descendre plus bas que le champ du fond. Null : le fond, le
        /// cadrage ordinaire. La visite ne change que la caméra : l'alevin reste au fond.
        /// </summary>
        public static ChampDeCamera CadrerSur(DimensionsDuRendu d, int? bande, int bandesOuvertes, int bandesDessinees) =>
            CadrerSur(d, bande, bandesOuvertes, bandesDessinees, null);

        /// La visite, déplacée en largeur comme `Cadrer` (#30).
        public static ChampDeCamera CadrerSur(DimensionsDuRendu d, int? bande, int bandesOuvertes, int bandesDessinees,
            BordsDuDecor bords, int decalage = 0, int? centre = null)
        {
            var fond = Cadrer(d, bandesOuvertes, bandesDessinees, bords, decalage, centre);
            if (!bande.HasValue || bandesOuvertes <= 0 || d.SurLeHeros) return fond;
            var b = Math.Max(0, Math.Min(bande.Value, bandesOuvertes - 1));
            var haut = -b * Gabarits.HAUTEUR_DE_BANDE + (d.Hauteur - Gabarits.HAUTEUR_DE_BANDE) / 2;
            return fond with { Haut = Math.Min(0, Math.Max(fond.Haut, haut)) };
        }

        /// <summary>
        /// La vue d'ensemble (ticket #29) : toute la largeur visée, et toutes les bandes ouvertes
        /// avec leur rive si elles tiennent, au plus grand k entier qui le permet ; au moins 1.
        /// Au-delà (beaucoup de bandes), elle reste à k = 1 et se parcourt comme une visite.
        /// </summary>
        public static DimensionsDuRendu DimensionsDEnsemble(int largeurPx, int hauteurPx, int bandesOuvertes) =>
            DimensionsDEnsemble(largeurPx, hauteurPx, bandesOuvertes, Gabarits.LARGEUR_VISEE);

        /// `largeurDuLieu` : la largeur à faire tenir — celle d'un lieu élargi (#30).
        public static DimensionsDuRendu DimensionsDEnsemble(int largeurPx, int hauteurPx, int bandesOuvertes, int largeurDuLieu)
        {
            if (largeurPx < 1 || hauteurPx < 1) return null;
            var haut = Math.Max(1, bandesOuvertes) * Gabarits.HAUTEUR_DE_BANDE + RIVE_DE_ROCHE;
            var k = Math.Max(1, Math.Min(largeurPx / Math.Max(1, largeurDuLieu), hauteurPx / haut));
            return new DimensionsDuRendu(k, Math.Max(1, largeurPx / k), Math.Max(1, hauteurPx / k));
        }

        /* ─── Explorer le lieu en largeur (#30) ──────────────────────────────────── */

        /// <summary>
        /// Le bord gauche d'un champ de `largeur` voulu en `voulue`, sans sortir de `bords` ; un
        /// champ plus large que le décor est centré sur lui. Pour le décor ordinaire et le
        /// cadrage ordinaire, c'est le bord d'avant, au pixel.
        /// </summary>
        public static int GaucheBornee(int voulue, int largeur, BordsDuDecor bords)
        {
            if (bords == null) return voulue;
            if (largeur >= bords.Largeur) return bords.Gauche + (bords.Largeur - largeur) / 2;
            return Math.Max(bords.Gauche, Math.Min(voulue, bords.Droite - largeur));
        }

        /// <summary>
        /// Le décalage qu'on peut vraiment prendre : celui qui amène le champ à son bord gauche
        /// borné. `centre` : le milieu du cadrage ordinaire (la largeur visée ; l'alevin en
        /// portrait, `rapproche`).
        /// </summary>
        public static int DecalageBorne(int centre, int largeur, BordsDuDecor bords, int decalage, bool rapproche = false)
        {
            if (bords == null) return 0;
            var ordinaire = centre - largeur / 2;
            var gauche = rapproche
                ? Math.Max(bords.Gauche, Math.Min(ordinaire + decalage, bords.Droite - largeur))
                : GaucheBornee(ordinaire + decalage, largeur, bords);
            return gauche - ordinaire;
        }

        /// Un pas d'exploration : un tiers du champ, 48 pixels au moins.
        public static int PasLateral(int largeur) => Math.Max(48, largeur / 3);

        /// La vue d'ensemble d'un lieu élargi : la largeur visée et l'extension, centrées sur le décor.
        public static int LargeurDEnsemble(int extension) => Gabarits.LARGEUR_VISEE + Math.Max(0, extension);
        public static int CentreDEnsemble(int extension) => Gabarits.LARGEUR_VISEE / 2 - Math.Max(0, extension) / 2;

        /// La vue rapprochée vise au moins ceci de large : l'alevin adulte (97 px) et un peu d'eau.
        public const int LARGEUR_DU_HEROS_DE_PRES = 120;
        /// … et assez de hauteur pour la bande de l'alevin entière.
        public const int HAUTEUR_DU_HEROS_DE_PRES = Gabarits.HAUTEUR_DE_BANDE + 8;

        /// <summary>
        /// La vue rapprochée du héros : un k entier plus grand que celui du lieu (toujours plus
        /// près), au plus celui où l'alevin et sa bande tiennent encore. Disponible dès la
        /// première profondeur.
        /// </summary>
        public static DimensionsDuRendu DimensionsDuHeros(int largeurPx, int hauteurPx)
        {
            var lieu = Dimensions(largeurPx, hauteurPx);
            if (lieu == null) return null;
            var tient = Math.Max(1, Math.Min(largeurPx / LARGEUR_DU_HEROS_DE_PRES, hauteurPx / HAUTEUR_DU_HEROS_DE_PRES));
            var k = Math.Max(lieu.Facteur + 1, tient);
            return new DimensionsDuRendu(k, Math.Max(1, largeurPx / k), Math.Max(1, hauteurPx / k), true, true);
        }

        /// <summary>
        /// Le champ de la vue rapprochée : centré sur l'alevin en largeur (sans sortir du décor),
        /// sa bande — le fond — au milieu en hauteur, sans monter au-dessus de la surface ni
        /// descendre sous ce qui est dessiné. La visite d'une autre bande n'y joue pas.
        /// </summary>
        static ChampDeCamera CadrerSurLeHeros(DimensionsDuRendu d, int bandesOuvertes, int bandesDessinees)
        {
            var gauche = Math.Max(Gabarits.GAUCHE_DU_DECOR,
                Math.Min(Gabarits.X_DU_HEROS - d.Largeur / 2, Gabarits.GAUCHE_DU_DECOR + Gabarits.LARGEUR_DU_DECOR - d.Largeur));
            var fond = Math.Max(0, bandesOuvertes - 1);
            var tout = Math.Max(Math.Max(1, bandesOuvertes), bandesDessinees) * Gabarits.HAUTEUR_DE_BANDE;
            var haut = -fond * Gabarits.HAUTEUR_DE_BANDE + (d.Hauteur - Gabarits.HAUTEUR_DE_BANDE) / 2;
            haut = Math.Min(0, Math.Max(haut, d.Hauteur - tout));
            return new ChampDeCamera(gauche, haut, d.Largeur, d.Hauteur);
        }

        /// La bande ouverte sous un point du champ, `y` compté en pixels du dessin depuis le haut
        /// du champ ; null hors de l'eau ouverte (ticket #29 : toucher une bande pour y aller).
        public static int? BandeAuPoint(ChampDeCamera champ, int y, int bandesOuvertes)
        {
            if (champ == null || y < 0 || y >= champ.Hauteur) return null;
            var monde = champ.Haut - y;
            if (monde > 0) return null;
            var bande = (-monde) / Gabarits.HAUTEUR_DE_BANDE;
            return bande < bandesOuvertes ? bande : (int?)null;
        }

        /// Le pixel de la scène sous un point du champ, `x` et `y` comptés en pixels du dessin
        /// depuis le coin haut gauche du champ ; null hors du champ (#74 : toucher l'arche).
        public static Pixel PixelAuPoint(ChampDeCamera champ, int x, int y)
        {
            if (champ == null || x < 0 || y < 0 || x >= champ.Largeur || y >= champ.Hauteur) return null;
            return new Pixel(champ.Gauche + x, champ.Haut - y);
        }

        public static (int Premiere, int Derniere) BandesVisibles(ChampDeCamera champ, int nombreDeBandes)
        {
            if (nombreDeBandes <= 0) return (0, -1);
            var h = (double)Gabarits.HAUTEUR_DE_BANDE;
            var premiere = Math.Max(0, (int)Math.Floor(-champ.Haut / h));
            var derniere = Math.Min(nombreDeBandes - 1, (int)Math.Ceiling(-champ.Bas / h) - 1);
            return (premiere, derniere);
        }
    }
}
