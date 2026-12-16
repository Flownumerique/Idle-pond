using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    /// Les trois états d'un lieu (décisions de l'auteur du 2026-12-09, §2) : des descriptions
    /// visuelles, pas des seuils économiques.
    public enum AspectDuLieu { Naturel, Developpe, Epanoui }

    /// Un pixel du relief peint par la scène, en pixels du monde, sa couleur en 0xRRGGBB.
    public sealed record PixelColore(int X, int Y, int Couleur);

    /// <summary>
    /// Ce que la vue retient de la Noue (#30) : les rangs de ses quatre améliorations locales,
    /// rien d'autre. Ils retombent à zéro à la renaissance : la Noue redevient naturelle.
    /// </summary>
    public sealed record VueDeLaNoue(int Vase = 0, int Herbier = 0, int Racines = 0, int EauCalme = 0)
    {
        public static readonly VueDeLaNoue NATURELLE = new VueDeLaNoue();

        /// La somme des rangs, de 0 à 18 : c'est elle qui élargit, quelle que soit la voie.
        public int Rangs => Vase + Herbier + Racines + EauCalme;
        public int Extension => NoueElargie.ExtensionDe(Rangs);
        public AspectDuLieu Aspect => NoueElargie.AspectDe(Rangs);
    }

    /// <summary>
    /// IdlePond — la Noue élargie (#30 ; décisions de l'auteur du 2026-12-09, §2 ; mapping dans
    /// `docs/etudes/2026-12-09-noue-elargie.md`). Le décor de la Noue passe de 576 à 756 px en
    /// trois pas, vers la gauche, selon la somme des rangs de ses améliorations locales ; chaque
    /// rang de chaque amélioration ajoute en plus sa propre transformation (terriers, herbier,
    /// racines, Sève). Tout ce qui existait garde son x : seule la paroi extérieure recule ;
    /// l'ancienne paroi gauche reste, en pilier, et porte les corniches et leurs jardins.
    ///
    /// Pur et déterministe : la scène découpe les dessins existants et peint ce relief ; elle
    /// ne lit pas l'état. Rien ici ne touche l'économie ni la sauvegarde.
    /// </summary>
    public static class NoueElargie
    {
        public const string LIEU = "noue";

        /// Les améliorations locales de la Noue (`RegistreDesBonus`) : leurs ids sont figés.
        public const string VASE = "noue-vase";
        public const string HERBIER = "noue-herbier";
        public const string RACINES = "noue-racines";
        public const string EAU_CALME = "noue-eau-calme";

        /// La somme des rangs qui ouvre chaque pas d'élargissement : pas un par achat.
        public static readonly IReadOnlyList<int> SEUILS_D_EXTENSION = new[] { 3, 8, 13 };
        public const int PAS_D_EXTENSION = 60;
        public const int EXTENSION_MAX = 180;
        public const int GAUCHE_LA_PLUS_LOIN = Gabarits.GAUCHE_DU_DECOR - EXTENSION_MAX;
        public const int LARGEUR_LA_PLUS_GRANDE = Gabarits.LARGEUR_DU_DECOR + EXTENSION_MAX;
        public const int DROITE_DU_DECOR = Gabarits.GAUCHE_DU_DECOR + Gabarits.LARGEUR_DU_DECOR;

        public static int ExtensionDe(int rangs)
        {
            var pas = 0;
            foreach (var seuil in SEUILS_D_EXTENSION) if (rangs >= seuil) pas += 1;
            return pas * PAS_D_EXTENSION;
        }

        /// Naturel avant le premier pas, épanoui au dernier, développé entre les deux.
        public static AspectDuLieu AspectDe(int rangs) =>
            rangs >= SEUILS_D_EXTENSION[SEUILS_D_EXTENSION.Count - 1] ? AspectDuLieu.Epanoui
            : rangs >= SEUILS_D_EXTENSION[0] ? AspectDuLieu.Developpe
            : AspectDuLieu.Naturel;

        /// Les rangs achetés dans cette vie (`EtatCycle.Bonus`), comme les lit `Economie.RangDeBonus`.
        public static VueDeLaNoue Lire(IReadOnlyDictionary<string, int> bonus)
        {
            int Rang(string id) => bonus != null && bonus.TryGetValue(id, out var rang) ? Math.Max(0, rang) : 0;
            return new VueDeLaNoue(Rang(VASE), Rang(HERBIER), Rang(RACINES), Rang(EAU_CALME));
        }

        public static bool EstDeLaNoue(string lieu) => lieu == LIEU;

        /// Le nombre de creux de la Noue, et l'index du dernier.
        public static int Creux => Assises.ParId(LIEU).NombreDePaliers;

        /// Les limites réelles du décor de la Noue : il ne s'agrandit qu'à gauche.
        public static BordsDuDecor Bords(int extension) =>
            new BordsDuDecor(Gabarits.GAUCHE_DU_DECOR - Math.Max(0, extension), DROITE_DU_DECOR);

        /* ─── La géométrie : l'ancien bord, le bras, la paroi extérieure ─────────────── */

        /// Où se joignent les deux découpes du pilier — dans la roche, jamais sur l'eau.
        public const int JOINT_DU_PILIER = -6;
        /// Jusqu'où la découpe de la paroi gauche emporte ce qui en sort (touffes, racines).
        public const int FIN_DE_LA_PAROI_GAUCHE = 48;
        /// La face gauche du pilier : la face de la paroi droite à la même hauteur, entre ces x…
        public const int DEBUT_DE_LA_FACE = 312;
        public const int FIN_DE_LA_FACE = 366;
        /// … décalée jusqu'au joint.
        public const int DECALAGE_DE_LA_FACE = JOINT_DU_PILIER - FIN_DE_LA_FACE;

        /// Le premier x d'eau du bras à la hauteur `y` : la paroi extérieure est en deçà.
        public static int BordExterieur(int y, int extension) => Puits.BordGauche(y) - extension;

        /// Le dernier x d'eau du bras : le pilier, l'ancien bord, est au-delà.
        public static int FaceDuPilier(int y) => Puits.BordDroit(y) + DECALAGE_DE_LA_FACE;

        /// Le bas de l'eau de la Noue : le fond du bras.
        public static int FondDuBras(int bandesOuvertes) =>
            -Math.Max(1, Math.Min(Creux, bandesOuvertes)) * Gabarits.HAUTEUR_DE_BANDE;

        /// La vase du sol (`lit.png`) monte de quelques pixels au-dessus du bas de la bande.
        public const int DESSUS_DE_LA_VASE = 6;

        /* ─── Les déplacements ────────────────────────────────────────────────────── */

        /// En pixels par seconde, en moyenne, l'aller-retour d'un poisson vers le bras.
        public const int VITESSE_D_EXCURSION = 16;

        /// Développé : un poisson sur quatre de chaque tribu de la Noue ; épanoui, un sur deux.
        public static bool FaitUneExcursion(int numero, AspectDuLieu aspect) =>
            aspect == AspectDuLieu.Epanoui ? numero % 2 == 1
            : aspect == AspectDuLieu.Developpe && numero % 4 == 1;

        /// <summary>
        /// Le trajet d'un poisson qui va au bras : il garde le bout droit de son trajet, près des
        /// siens, et pousse jusque près de la paroi extérieure en traversant l'ancien bord, puis
        /// revient. Son allure reste celle d'une nage.
        /// </summary>
        public static Trajet Excursion(Trajet t, int extension)
        {
            if (t == null || extension <= 0) return t;
            var depart = 30 - extension;
            var bout = t.X0 + t.Amplitude;
            if (bout <= depart) return t;
            var amplitude = bout - depart;
            return t with { X0 = depart, Amplitude = amplitude, Periode = Math.Max(t.Periode, amplitude / (double)VITESSE_D_EXCURSION) };
        }

        /* ─── La faune du bras ────────────────────────────────────────────────────── */

        /// L'eau calme : une étincelle de Sève de plus par bande et par rang, et deux par rang dans le bras.
        public static int EtincellesDeLEauCalme(int eauCalme) => Math.Max(0, eauCalme);
        public static int EtincellesDuBras(int eauCalme) => 2 * Math.Max(0, eauCalme);

        /// Une étincelle de Sève dans le bras : elle monte du bas au haut de sa bande, comme
        /// `Faune.Etincelle`. Null quand elle est éteinte ou que le bras est trop étroit.
        public static Pixel EtincelleDuBras(int bande, int numero, double secondes, int extension)
        {
            if (extension <= 0) return null;
            var h = Hacher(bande * 131 + numero, 17);
            var phase = (h % 1000u) / 1000.0 * Faune.MONTEE_D_UNE_ETINCELLE;
            var t = Modulo(secondes + phase, Faune.MONTEE_D_UNE_ETINCELLE) / Faune.MONTEE_D_UNE_ETINCELLE;
            if (t > 0.8) return null;
            var bas = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + 6;
            var y = bas + (int)Math.Round(t * (Gabarits.HAUTEUR_DE_BANDE - 12));
            var gauche = BordExterieur(y, extension) + 3;
            var droite = FaceDuPilier(y) - 3;
            if (droite - gauche < 2) return null;
            var x = gauche + (int)((h >> 10) % (uint)(droite - gauche));
            return new Pixel(x, y);
        }

        /// Les fleurs de la Sève de l'herbier du bras : dès le rang 2, rang − 1 fleurs ; bourgeon,
        /// fleur au rang 3, grande fleur au rang 5. Chacune dans sa case.
        public static IReadOnlyList<PoseDeFaune> FleursDuBras(VueDeLaNoue noue, int bandesOuvertes)
        {
            var fleurs = new List<PoseDeFaune>();
            if (noue == null || noue.Extension <= 0 || noue.Herbier < 2) return fleurs;
            var stade = noue.Herbier >= 5 ? 2 : noue.Herbier >= 3 ? 1 : 0;
            var y = FondDuBras(bandesOuvertes) + DESSUS_DE_LA_VASE;
            var largeur = Faune.DESSINS[Faune.FLEUR].Cadre.Largeur;
            var gauche = BordExterieur(y + 4, noue.Extension) + 2;
            var droite = FaceDuPilier(y + 4) - 1 - largeur;
            if (droite - gauche < largeur) return fleurs;
            const int CASES = 4;
            for (var i = 0; i < noue.Herbier - 1 && i < CASES; i++)
                fleurs.Add(new PoseDeFaune(Faune.FLEUR, stade, gauche + (droite - gauche) * (2 * i + 1) / (2 * CASES), y));
            return fleurs;
        }

        /// Épanoui : une libellule-lanterne de plus, au-dessus du bras.
        public static PoseDeFaune LibelluleDuBras(double secondes, int extension)
        {
            var pose = Faune.Libellule(0, secondes + 3.7);
            var largeur = Faune.DESSINS[Faune.LIBELLULE].Cadre.Largeur;
            var x = Math.Max(BordExterieur(pose.Y, extension) + 2, Math.Min(FaceDuPilier(pose.Y) - largeur, pose.X - extension));
            return pose with { X = x };
        }

        /* ─── Le relief peint ─────────────────────────────────────────────────────── */

        /// <summary>
        /// Ce que les rangs ajoutent au relief de la Noue, peint par la scène devant les parois
        /// (`OrdreDeRendu.RELIEF`). Chaque élément a sa case : un rang de plus ajoute, ne déplace
        /// rien. `bandesOuvertes` : les creux ouverts de la Noue (1 à 6).
        /// </summary>
        public static IReadOnlyList<PixelColore> Relief(VueDeLaNoue noue, int bandesOuvertes)
        {
            var pixels = new List<PixelColore>();
            noue ??= VueDeLaNoue.NATURELLE;
            var n = Math.Max(0, Math.Min(Creux, bandesOuvertes));
            if (n == 0) return pixels;
            var d = RegistreDArt.DecorDe(LIEU);
            var e = noue.Extension;
            // Dans la Noue d'origine, dès le premier rang.
            HerbesDesCorniches(pixels, d, noue, n);
            RacinesDuPuits(pixels, d, noue.Racines);
            Terriers(pixels, d, noue.Vase, n, e);
            if (e <= 0) return pixels;
            // Dans le bras.
            RacinesDuBras(pixels, d, noue.Racines, e);
            var fond = FondDuBras(n) + DESSUS_DE_LA_VASE;
            HerbierDuBras(pixels, d, noue, fond, e);
            MottesDeVase(pixels, d, noue.Vase, fond, e);
            AbrisDeRacines(pixels, d, noue.Racines, fond, e);
            MoussesDuPilier(pixels, d, noue.EauCalme, n);
            return pixels;
        }

        /// L'herbier : deux herbes par corniche ouverte et par rang, dans dix cases.
        static void HerbesDesCorniches(List<PixelColore> pixels, DecorDArt d, VueDeLaNoue noue, int n)
        {
            if (noue.Herbier <= 0 || d.Herbes.Count == 0) return;
            for (var bande = 0; bande < n; bande++)
            {
                var corniche = Puits.CornicheDe(bande);
                for (var i = 0; i < 2 * noue.Herbier && i < 10; i++)
                {
                    var x = Puits.XSurLaCorniche(corniche, i, 10, 1, 41);
                    var hauteur = 3 + noue.Herbier + (int)(Hacher(bande * 31 + i, 43) % 4u);
                    Herbe(pixels, x, corniche.Sol, hauteur, d.Herbes[i % d.Herbes.Count], Pointe(d, noue));
                }
            }
        }

        /// Les racines : une de plus par rang, qui pend de la berge près de la paroi gauche.
        static void RacinesDuPuits(List<PixelColore> pixels, DecorDArt d, int racines)
        {
            if (racines <= 0 || d.Racines.Count == 0) return;
            for (var k = 0; k < racines; k++)
            {
                var x = Puits.BordGauche(-3) + 5 + 8 * k;
                Racine(pixels, d, x, -3, 14 + 6 * k + (int)(Hacher(k, 53) % 10u), k);
            }
        }

        /// La vase : les terriers des loches devineresses, un par rang, dans la paroi gauche autour
        /// de leur creux (le quatrième) ; un sur deux dans la paroi extérieure quand le bras existe.
        static void Terriers(List<PixelColore> pixels, DecorDArt d, int vase, int n, int extension)
        {
            for (var k = 0; k < vase; k++)
            {
                var bande = 2 + k % 3;
                if (bande >= n) continue;
                var y = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + 20 + (int)(Hacher(k, 51) % 44u);
                var bord = extension > 0 && k % 2 == 0 ? BordExterieur(y, extension) : Puits.BordGauche(y);
                for (var dy = -2; dy <= 2; dy++)
                    for (var dx = 1; dx <= 6; dx++)
                    {
                        var u = (dx - 3.5) / 3.5;
                        var v = dy / 2.5;
                        if (u * u + v * v <= 1.0) pixels.Add(new PixelColore(bord - dx, y + dy, d.Roche[3]));
                    }
                for (var dx = 2; dx <= 5; dx++) pixels.Add(new PixelColore(bord - dx, y + 3, d.Roche[2]));
            }
        }

        /// Les racines du bras : 2 + 3 × rang, qui pendent de la berge, dans onze cases.
        static void RacinesDuBras(List<PixelColore> pixels, DecorDArt d, int racines, int extension)
        {
            if (d.Racines.Count == 0) return;
            const int CASES = 11;
            var gauche = BordExterieur(-3, extension) + 3;
            var droite = FaceDuPilier(-3) - 2;
            if (droite - gauche < 4) return;
            for (var k = 0; k < 2 + 3 * racines && k < CASES; k++)
            {
                var x = gauche + (droite - gauche) * (2 * k + 1) / (2 * CASES) + (int)(Hacher(k, 59) % 3u) - 1;
                Racine(pixels, d, x, -3, 16 + 10 * racines + (int)(Hacher(k, 61) % 16u), k + 7);
            }
        }

        /// L'herbier du bras : 4 + 5 × rang herbes sur la vase du fond, plus hautes à chaque rang.
        static void HerbierDuBras(List<PixelColore> pixels, DecorDArt d, VueDeLaNoue noue, int fond, int extension)
        {
            if (d.Herbes.Count == 0) return;
            const int CASES = 29;
            var gauche = BordExterieur(fond, extension) + 2;
            var droite = FaceDuPilier(fond) - 1;
            if (droite - gauche < 4) return;
            for (var k = 0; k < 4 + 5 * noue.Herbier && k < CASES; k++)
            {
                var x = gauche + (droite - gauche) * (2 * k + 1) / (2 * CASES);
                var hauteur = 6 + 4 * noue.Herbier + (int)(Hacher(k, 67) % 7u);
                Herbe(pixels, x, fond, hauteur, d.Herbes[k % d.Herbes.Count], Pointe(d, noue));
            }
        }

        /// La vase du bras : une motte par rang, dans cinq cases.
        static void MottesDeVase(List<PixelColore> pixels, DecorDArt d, int vase, int fond, int extension)
        {
            const int CASES = 5;
            var gauche = BordExterieur(fond, extension) + 4;
            var droite = FaceDuPilier(fond) - 4;
            if (droite - gauche < 8) return;
            for (var k = 0; k < vase && k < CASES; k++)
            {
                var centre = gauche + (droite - gauche) * (2 * k + 1) / (2 * CASES) + 3;
                for (var rang = 0; rang < 3; rang++)
                    for (var dx = -(3 - rang); dx <= 3 - rang; dx++)
                        pixels.Add(new PixelColore(centre + dx, fond + rang, rang == 2 ? d.Roche[2] : d.Vase));
            }
        }

        /// Les abris de racines au fond du bras : un au rang 2, deux au rang 3. Une arche de
        /// racines contre l'ancien bord, où les poissons se mettent à l'abri.
        static void AbrisDeRacines(List<PixelColore> pixels, DecorDArt d, int racines, int fond, int extension)
        {
            if (d.Racines.Count == 0) return;
            const int RAYON = 11;
            for (var k = 0; k < racines - 1; k++)
            {
                var centre = FaceDuPilier(fond + RAYON) - RAYON - 3 - 30 * k;
                if (centre - RAYON - 2 < BordExterieur(fond + RAYON, extension)) continue;
                for (var a = 0; a <= 36; a++)
                {
                    var angle = Math.PI * a / 36.0;
                    var x = centre + (int)Math.Round(RAYON * Math.Cos(angle));
                    var y = fond + (int)Math.Round(RAYON * 0.9 * Math.Sin(angle));
                    pixels.Add(new PixelColore(x, y, d.Racines[0]));
                    if (a % 3 == 0) pixels.Add(new PixelColore(centre + (int)Math.Round((RAYON - 2) * Math.Cos(angle)), y - 1, d.Racines[0]));
                }
                // Des radicelles qui pendent de l'arche.
                for (var i = -1; i <= 1; i++)
                    for (var dy = 1; dy <= 3 + (i + 1); dy++)
                        pixels.Add(new PixelColore(centre + 4 * i, fond + (int)Math.Round(RAYON * 0.9) - dy, d.Racines[0]));
            }
        }

        /// L'eau calme : des mousses lumineuses de la Sève sur la face gauche de l'ancien bord,
        /// trois par rang.
        static void MoussesDuPilier(List<PixelColore> pixels, DecorDArt d, int eauCalme, int n)
        {
            for (var k = 0; k < 3 * eauCalme; k++)
            {
                var bande = k % n;
                var y = -(bande + 1) * Gabarits.HAUTEUR_DE_BANDE + 10 + (int)(Hacher(k, 71) % 64u);
                var x = FaceDuPilier(y) + 1;
                var couleur = k % 2 == 0 ? (d.Bourgeon ?? d.Herbes[0]) : d.Grains[d.Grains.Count - 1];
                pixels.Add(new PixelColore(x, y, couleur));
                pixels.Add(new PixelColore(x, y + 1, couleur));
            }
        }

        /// La pointe des herbes brille de Sève à partir du troisième rang d'eau calme.
        static int? Pointe(DecorDArt d, VueDeLaNoue noue) =>
            noue.EauCalme >= 3 && d.Grains.Count > 0 ? d.Grains[d.Grains.Count - 1] : (int?)null;

        static void Herbe(List<PixelColore> pixels, int x, int pied, int hauteur, int couleur, int? pointe)
        {
            for (var i = 0; i < hauteur; i++)
            {
                var xi = x + (int)Math.Round(Math.Sin(i * 0.5 + x) * 0.8);
                pixels.Add(new PixelColore(xi, pied + i, pointe.HasValue && i == hauteur - 1 ? pointe.Value : couleur));
            }
        }

        /// Une racine qui pend de `haut` sur `longueur` pixels, en dérivant d'un pixel de temps en
        /// temps ; son bout bourgeonne (la Sève).
        static void Racine(List<PixelColore> pixels, DecorDArt d, int x, int haut, int longueur, int graine)
        {
            var h = Hacher(graine, 97);
            var sens = h % 2u == 0 ? 1 : -1;
            for (var i = 0; i < longueur; i++)
            {
                if (i % 5 == 4 && (Hacher(graine * 37 + i, 89) % 3u) == 0) x += sens;
                var bourgeon = d.Bourgeon.HasValue && i >= longueur - 2;
                pixels.Add(new PixelColore(x, haut - i, bourgeon ? d.Bourgeon.Value : d.Racines[0]));
            }
        }

        /* ─── La cavité du refuge (spec du refuge §4.3, §6.6) ──────────────────────── */

        /// <summary>
        /// La cavité sous les racines du dernier creux, dans la paroi droite : réservée dans le
        /// relief dès ce lot, vide et sans indice — de l'eau dans l'ombre, des racines au linteau.
        /// Elle ne dépend ni de la largeur ni des rangs ; rien tant que son creux n'est pas ouvert.
        /// L'arche et ceux qui l'habitent sont à #74.
        /// </summary>
        public static IReadOnlyList<PixelColore> Cavite(int bandesOuvertes)
        {
            var pixels = new List<PixelColore>();
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            if (bandesOuvertes <= c.Bande) return pixels;
            var d = RegistreDArt.DecorDe(LIEU);
            var eau = d.Eau[d.Eau.Count - 1];
            var ombre = RegistreDArt.Melanger(eau, d.Roche[3], 0.6);
            var centreY = -(c.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE + c.Hauteur;
            for (var y = centreY - c.DemiHauteur; y <= centreY + c.DemiHauteur; y++)
            {
                var v = (y - centreY) / (double)c.DemiHauteur;
                var demi = c.DemiLargeur * Math.Sqrt(Math.Max(0.0, 1 - v * v));
                // Creusée depuis l'eau : la bouche s'ouvre là où l'ellipse atteint le bord, plus
                // haut et plus bas la poche reste fermée dans la terre.
                var debut = Math.Max(Puits.BordDroit(y) + 1, c.X - (int)Math.Round(demi));
                var fin = c.X + (int)Math.Round(demi);
                for (var x = debut; x <= fin; x++)
                {
                    var t = fin > debut ? (x - debut) / (double)(fin - debut) : 0;
                    var couleur = t > 0.8 || (t > 0.55 && (x + y) % 2 == 0) ? ombre : eau;
                    pixels.Add(new PixelColore(x, y, couleur));
                }
                // Le bord du fond de la cavité, dans l'humus sombre.
                pixels.Add(new PixelColore(fin + 1, y, d.Roche[3]));
            }
            // Le linteau, et les racines qui en pendent.
            var linteau = centreY + c.DemiHauteur + 1;
            for (var x = Puits.BordDroit(linteau) + 1; x <= c.X + c.DemiLargeur / 2; x++)
                pixels.Add(new PixelColore(x, linteau, d.Roche[3]));
            for (var i = 0; i < 3; i++)
            {
                var x = Puits.BordDroit(linteau) + 12 + 9 * i;
                Racine(pixels, d, x, linteau - 1, 5 + (i * 3) % 7, 211 + i);
            }
            return pixels;
        }

        /// <summary>
        /// La troisième couche (décisions complémentaires du 2026-12-09) : le refuge réalisé, qui
        /// RESTE d'une vie à l'autre. Ni la largeur ni les rangs n'y jouent ; une Noue revenue à
        /// l'état naturel le montre intact. Ce lot pose ses abords, tous prédéfinis — rien n'est
        /// bâti librement : un seuil de vase tassée sous la bouche, des lueurs de Sève dans la
        /// cavité habitée, des racines tenues au linteau, et le chemin de Sève qui descend de la
        /// berge le long de la paroi droite jusqu'à elle. L'arche et les égarés sont à #74.
        /// </summary>
        public static IReadOnlyList<PixelColore> Abords(int bandesOuvertes, bool refugeRealise)
        {
            var pixels = new List<PixelColore>();
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            if (!refugeRealise || bandesOuvertes <= c.Bande) return pixels;
            var d = RegistreDArt.DecorDe(LIEU);
            var seve = d.Bourgeon ?? d.Herbes[0];
            var pollen = d.Grains.Count > 0 ? d.Grains[0] : seve;
            var centreY = -(c.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE + c.Hauteur;
            // Le chemin de Sève : de la berge à la cavité, une mousse lumineuse tous les 9 pixels
            // sur la face de la paroi droite.
            for (var y = -8; y > centreY + c.DemiHauteur + 2; y -= 9)
            {
                var x = Puits.BordDroit(y) + 1;
                var couleur = (y / 9) % 2 == 0 ? seve : pollen;
                pixels.Add(new PixelColore(x, y, couleur));
                pixels.Add(new PixelColore(x, y - 1, couleur));
            }
            // Le seuil de vase tassée sous la bouche : trois rangs, de plus en plus courts.
            var bouche = centreY - c.DemiHauteur * 2 / 3;
            for (var rang = 0; rang < 3; rang++)
            {
                var y = bouche - 1 - rang;
                var bord = Puits.BordDroit(y);
                for (var x = bord - 14 + 3 * rang; x <= bord + 2; x++)
                    pixels.Add(new PixelColore(x, y, rang == 0 ? d.Roche[2] : d.Vase));
            }
            // La cavité habitée : des lueurs de pollen à des places fixes.
            foreach (var (dx, dy) in new[] { (-10, -4), (0, 5), (8, -2), (14, 6), (20, 0), (-4, 9) })
            {
                pixels.Add(new PixelColore(c.X + dx, centreY + dy, pollen));
                pixels.Add(new PixelColore(c.X + dx + 1, centreY + dy, seve));
            }
            // Des racines tenues au linteau, plus longues, qui encadrent la bouche.
            var linteau = centreY + c.DemiHauteur + 1;
            for (var i = 0; i < 2; i++)
                Racine(pixels, d, Puits.BordDroit(linteau) + 2 + 30 * i, linteau - 1, 16, 307 + i);
            return pixels;
        }

        /* ─── L'arche du refuge (spec du refuge §6.1, #74 ; reprise demandée par l'auteur le 2026-12-10) ── */

        /// <summary>
        /// L'arche de racines à la bouche de la cavité. Les trois états doivent se distinguer d'un
        /// coup d'œil, sur un petit téléphone, sans connaître les autres (auteur, 2026-12-10) :
        /// <list type="bullet">
        /// <item>cachée : la cavité naturelle seule — aucun signe de construction (#71) ;</item>
        /// <item>affaissée (découverte) : le haut de la bouche s'est effondré, l'ouverture est
        /// basse ; des racines cassées pendent de l'éboulis, l'une est tombée en travers du
        /// seuil ; un début de tressage reste en plan à côté des brindilles déposées par les
        /// égarés — une structure inachevée ;</item>
        /// <item>tenue (réalisée) : une arche plus haute que la cavité, de deux racines épaisses
        /// tressées, aux pieds enracinés ; l'ouverture est dégagée jusque sous l'arche ; des
        /// lueurs de Sève y pendent, une natte de racines tient le seuil, la mousse a pris au
        /// sommet. Organique, jamais un bâtiment.</item>
        /// </list>
        /// Les égarés y vivent (`HabitantsDuRefuge`) ; la toucher ouvre sa fiche (`SurLArche`).
        /// </summary>
        public static IReadOnlyList<PixelColore> Arche(int bandesOuvertes, EtatDeLArche etat)
        {
            var pixels = new List<PixelColore>();
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            if (etat == EtatDeLArche.Cachee || bandesOuvertes <= c.Bande) return pixels;
            // Tenue, l'arche s'élargit vers le fond : une voûte ronde, pas une porte.
            var g = new GeometrieDeLArche(c, etat == EtatDeLArche.Tenue ? ELARGISSEMENT_DE_L_ARCHE_TENUE : 0);
            if (etat == EtatDeLArche.Affaissee) ArcheAffaissee(pixels, g);
            else ArcheTenue(pixels, g);
            return pixels;
        }

        /// L'arche tenue, pour ce qui s'y accroche (l'éclair de Sève de la réalisation, `Gerbes`) :
        /// le milieu de son seuil, sa demi-largeur et sa hauteur, en pixels de la scène.
        public sealed record MesureDeLArche(Pixel Seuil, int DemiLargeur, int Hauteur);

        public static MesureDeLArche MesureDeLArcheTenue
        {
            get
            {
                var g = new GeometrieDeLArche(RegistreDArt.CAVITE_DU_REFUGE, ELARGISSEMENT_DE_L_ARCHE_TENUE);
                return new MesureDeLArche(new Pixel((int)Math.Round(g.Milieu), g.Bas), (int)Math.Round(g.DemiLargeur), g.Haut + HAUSSE_DE_L_ARCHE_TENUE - g.Bas);
            }
        }

        /// <summary>
        /// Le toucher tombe-t-il sur l'arche (#74) ? Une boîte généreuse autour de ce qui est
        /// dessiné — un doigt sur un petit téléphone, pas un pointeur au pixel. Cachée, il n'y a
        /// rien à toucher : la cavité naturelle reste une cavité (#71).
        /// </summary>
        public static bool SurLArche(Pixel point, EtatDeLArche etat, int bandesOuvertes)
        {
            if (point == null || etat == EtatDeLArche.Cachee || bandesOuvertes <= RegistreDArt.CAVITE_DU_REFUGE.Bande) return false;
            var (gauche, bas, droite, haut) = EtenduesDeLArche[(int)etat] ??= Etendue(Arche(bandesOuvertes, etat));
            return point.X >= gauche - MARGE_DU_TOUCHER && point.X <= droite + MARGE_DU_TOUCHER
                && point.Y >= bas - MARGE_DU_TOUCHER && point.Y <= haut + MARGE_DU_TOUCHER;
        }

        /// L'étendue de ce qui est dessiné, par état : le dessin ne dépend que de l'état.
        static readonly (int, int, int, int)?[] EtenduesDeLArche = new (int, int, int, int)?[3];

        static (int, int, int, int) Etendue(IReadOnlyList<PixelColore> pixels) =>
            (pixels.Min(p => p.X), pixels.Min(p => p.Y), pixels.Max(p => p.X), pixels.Max(p => p.Y));

        const int MARGE_DU_TOUCHER = 6;

        /// Tenue, l'arche s'élargit vers le fond et monte au-dessus de la cavité.
        const int ELARGISSEMENT_DE_L_ARCHE_TENUE = 10;
        const int HAUSSE_DE_L_ARCHE_TENUE = 6;

        /// La bouche de la cavité et l'arc qui l'encadre, mesurés sur `CAVITE_DU_REFUGE`.
        readonly struct GeometrieDeLArche
        {
            public readonly int CentreY, Bas, Haut, Gauche, Droite;
            public GeometrieDeLArche(CaviteDArt c, int elargir)
            {
                CentreY = -(c.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE + c.Hauteur;
                Bas = CentreY - c.DemiHauteur * 2 / 3;
                Haut = CentreY + c.DemiHauteur - 1;
                Gauche = Puits.BordDroit(Bas) - 2;
                Droite = c.X - 2 + elargir;
            }
            public double Milieu => (Gauche + Droite) / 2.0;
            public double DemiLargeur => (Droite - Gauche) / 2.0;

            /// Le point de l'arc au paramètre t (0 : pied côté courant, 1 : pied au fond), d'un
            /// arc de sommet `sommet`.
            public (double X, double Y) Point(double t, int sommet)
            {
                var angle = Math.PI * (1 - t);
                return (Milieu + DemiLargeur * Math.Cos(angle), Bas + (sommet - Bas) * Math.Sin(angle));
            }

            /// Dans la cavité creusée (la même ellipse que `Cavite`) ?
            public bool DansLaCavite(int x, int y)
            {
                var c = RegistreDArt.CAVITE_DU_REFUGE;
                var v = (y - CentreY) / (double)c.DemiHauteur;
                if (Math.Abs(v) > 1) return false;
                var demi = c.DemiLargeur * Math.Sqrt(1 - v * v);
                return x > Puits.BordDroit(y) && x >= c.X - (int)Math.Round(demi) && x <= c.X + (int)Math.Round(demi);
            }
        }

        static void Disque(List<PixelColore> pixels, double x, double y, int couleur, bool large)
        {
            var xi = (int)Math.Round(x); var yi = (int)Math.Round(y);
            pixels.Add(new PixelColore(xi, yi, couleur));
            pixels.Add(new PixelColore(xi + 1, yi, couleur));
            if (!large) return;
            pixels.Add(new PixelColore(xi, yi + 1, couleur));
            pixels.Add(new PixelColore(xi + 1, yi + 1, couleur));
        }

        /// Où la voûte rompue se casse (paramètre de l'arc : 1 est le pied du fond).
        const double COUPE_DE_L_ARCHE_AFFAISSEE = 0.68;

        static void ArcheAffaissee(List<PixelColore> pixels, GeometrieDeLArche g)
        {
            var d = RegistreDArt.DecorDe(LIEU);
            var racine = d.Racines[0];
            var clair = d.Roche[2];
            var sombre = d.Roche[3];
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            // La voûte qui tient encore est celle de l'arche tenue : la même arche, rompue.
            var h = new GeometrieDeLArche(c, ELARGISSEMENT_DE_L_ARCHE_TENUE);
            var sommetDeLaVoute = h.Haut + HAUSSE_DE_L_ARCHE_TENUE;
            // Le plafond effondré : de la paroi jusqu'au milieu de la cavité, la terre a coulé et
            // ne laisse qu'une ouverture basse — plus basse côté courant.
            // Sous la voûte qui tient encore, la terre n'est pas tombée : l'ouverture y reste haute.
            var xCassure = (int)Math.Round(h.Point(COUPE_DE_L_ARCHE_AFFAISSEE, sommetDeLaVoute).X);
            int Plafond(int x)
            {
                if (x >= xCassure) return g.Haut - 3;
                var u = Math.Max(0, Math.Min(1, (x - g.Gauche) / (double)(c.X + 6 - g.Gauche)));
                return g.Bas + (int)Math.Round((g.Haut - g.Bas) * (0.38 + 0.5 * u * u));
            }
            for (var y = g.Bas; y <= g.Haut + 2; y++)
                for (var x = g.Gauche - 1; x <= c.X + 6; x++)
                {
                    if (!g.DansLaCavite(x, y) || y <= Plafond(x)) continue;
                    var bord = y == Plafond(x) + 1;
                    var couleur = bord ? sombre : (Hacher(x * 131 + y, 17) % 5u == 0 ? clair : ((x + y) % 3 == 0 ? d.Roche[0] : d.Roche[1]));
                    pixels.Add(new PixelColore(x, y, couleur));
                }
            // Ce qui tient encore debout (arbitrage de l'auteur, 2026-12-16) : le pied du fond et un
            // départ de voûte, à la hauteur de l'arche d'origine, par-dessus la terre éboulée. Le
            // joueur y reconnaît une arche, pas une poche.
            var coupe = COUPE_DE_L_ARCHE_AFFAISSEE;
            for (var t = 1.0; t >= coupe; t -= 0.012)
            {
                var (x, y) = h.Point(t, sommetDeLaVoute);
                var (x2, y2) = h.Point(Math.Max(0, t - 0.01), sommetDeLaVoute);
                var nx = -(y2 - y); var ny = x2 - x;
                var n = Math.Sqrt(nx * nx + ny * ny); if (n > 0) { nx /= n; ny /= n; }
                var dessus = Math.Cos(t * Math.PI * 14) > 0;
                Disque(pixels, x + nx * 2.8, y + ny * 2.8, sombre, false);
                Disque(pixels, x - nx * 2.8, y - ny * 2.8, sombre, false);
                Disque(pixels, x, y, dessus ? clair : racine, true);
            }
            // Le pied enraciné, au fond : trois radicelles étalées.
            for (var k = -1; k <= 1; k++)
                for (var i = 0; i < 5; i++)
                    pixels.Add(new PixelColore(h.Droite + k * (i + 1), g.Bas - 1 - (k == 0 ? i / 2 : i / 3), racine));
            // La cassure franche : le bout de la voûte, éclaté, clair, avec des échardes.
            var (cx, cy) = h.Point(coupe, sommetDeLaVoute);
            var ex = (int)Math.Round(cx); var ey = (int)Math.Round(cy);
            for (var i = -2; i <= 3; i++)
                pixels.Add(new PixelColore(ex - 1, ey + i, i % 2 == 0 ? clair : racine));
            pixels.Add(new PixelColore(ex - 2, ey + 3, clair));
            pixels.Add(new PixelColore(ex - 2, ey - 2, clair));
            pixels.Add(new PixelColore(ex - 3, ey + 1, sombre));
            pixels.Add(new PixelColore(ex, ey + 4, clair));
            // La racine pendante : elle se détache de la cassure et balance au-dessus du seuil,
            // le bout clair, sans toucher le sol.
            var longueurPendante = Math.Min(15, ey - g.Bas - 6);
            for (var i = 0; i < longueurPendante; i++)
            {
                var o = (int)Math.Round(1.5 * Math.Sin(i * 0.5));
                var px = ex + 3 + o;
                var py = ey - 4 - i;
                pixels.Add(new PixelColore(px - 1, py, sombre));
                pixels.Add(new PixelColore(px + 2, py, sombre));
                pixels.Add(new PixelColore(px, py, i == longueurPendante - 1 ? clair : racine));
                pixels.Add(new PixelColore(px + 1, py, i % 3 == 0 ? clair : racine));
            }
            // Les débris au fond, au pied de la cassure : éclats de racine et mottes tombées.
            foreach (var (dx, dy, couleurDebris) in new[] { (-6, 0, clair), (-5, 0, racine), (-3, 1, racine), (-2, 0, sombre), (0, 0, clair), (1, 1, racine), (4, 0, sombre), (5, 0, clair), (8, 1, racine) })
                pixels.Add(new PixelColore(ex + dx, g.Bas + dy, couleurDebris));
            // La racine tombée en travers du seuil, plus bas : un morceau de l'arche rompue.
            var (tx, ty) = g.Point(0.55, Plafond((int)g.Milieu) - 2);
            for (var i = 0; i <= 14; i++)
            {
                var x = tx - 2 - i * 1.2; var y = ty - 1 - i * (ty - g.Bas) / 14.0;
                Disque(pixels, x, y, i % 4 == 3 ? sombre : racine, true);
            }
            Disque(pixels, tx - 2 - 14 * 1.2 - 1, g.Bas, clair, false);
            // Les racines cassées qui pendent de l'éboulis, le bout clair.
            foreach (var (dx, longueur) in new[] { (4, 6), (11, 4), (17, 7), (24, 3) })
            {
                var x = g.Gauche + dx;
                var plafond = Plafond(x);
                for (var i = 0; i < longueur; i++)
                    pixels.Add(new PixelColore(x + (i > 3 ? 1 : 0), plafond - i, i == longueur - 1 ? clair : racine));
            }
            // L'éboulis au pied, dans le courant : un tas de terre qui déborde de la bouche.
            for (var rang = 0; rang < 4; rang++)
                for (var x = g.Gauche - 9 + 2 * rang; x <= g.Gauche + 3 - rang; x++)
                    pixels.Add(new PixelColore(x, g.Bas - 1 + rang, rang == 3 ? clair : (x % 2 == 0 ? d.Roche[1] : d.Roche[0])));
            // Les brindilles déposées par les égarés, à côté.
            var pied = g.Droite - 3;
            for (var k = 0; k < 3; k++)
                for (var i = 0; i < 4; i++)
                    pixels.Add(new PixelColore(pied - 9 + 3 * k + i / 2, g.Bas + i, k == 1 ? clair : racine));
        }

        static void ArcheTenue(List<PixelColore> pixels, GeometrieDeLArche g)
        {
            var d = RegistreDArt.DecorDe(LIEU);
            var racine = d.Racines[0];
            var clair = d.Roche[2];
            var sombre = d.Roche[3];
            var eau = d.Eau[d.Eau.Count - 1];
            var seve = d.Bourgeon ?? d.Herbes[0];
            var pollen = d.Grains.Count > 0 ? d.Grains[0] : seve;
            var mousse = d.Herbes.Count > 1 ? d.Herbes[1] : seve;
            var sommet = g.Haut + HAUSSE_DE_L_ARCHE_TENUE;
            // L'ouverture dégagée : sous l'arche, la terre a été ôtée jusqu'à son sommet.
            var ry = sommet - g.Bas - 2;
            for (var y = g.Bas; y <= sommet - 2; y++)
                for (var x = g.Gauche; x <= g.Droite; x++)
                {
                    var u = (x - g.Milieu) / (g.DemiLargeur - 2);
                    var v = (y - g.Bas) / (double)ry;
                    if (u * u + v * v > 1 || x <= Puits.BordDroit(y) || g.DansLaCavite(x, y)) continue;
                    pixels.Add(new PixelColore(x, y, LumiereDeLaPoche(d, eau, x, y, g, sommet)));
                }
            // Deux racines épaisses, tressées : elles passent l'une sur l'autre, sept fois.
            for (var t = 0.0; t <= 1.0; t += 0.008)
            {
                var (x, y) = g.Point(t, sommet);
                var (x2, y2) = g.Point(Math.Min(1, t + 0.01), sommet);
                var nx = -(y2 - y); var ny = x2 - x;
                var n = Math.Sqrt(nx * nx + ny * ny); if (n > 0) { nx /= n; ny /= n; }
                var phase = Math.Sin(t * Math.PI * 14);
                var dessus = Math.Cos(t * Math.PI * 14) > 0;
                // Le contour sombre, de part et d'autre de la tresse.
                Disque(pixels, x + nx * 3.2, y + ny * 3.2, sombre, false);
                Disque(pixels, x - nx * 3.2, y - ny * 3.2, sombre, false);
                var a = (x + nx * 1.6 * phase, y + ny * 1.6 * phase);
                var b = (x - nx * 1.6 * phase, y - ny * 1.6 * phase);
                var (premier, second) = dessus ? (b, a) : (a, b);
                Disque(pixels, premier.Item1, premier.Item2, racine, true);
                Disque(pixels, second.Item1, second.Item2, dessus ? clair : racine, true);
            }
            // Les pieds enracinés : trois radicelles étalées au sol de chaque côté.
            foreach (var pied in new[] { g.Gauche, g.Droite })
                for (var k = -1; k <= 1; k++)
                    for (var i = 0; i < 5; i++)
                        pixels.Add(new PixelColore(pied + k * (i + 1), g.Bas - 1 - (k == 0 ? i / 2 : i / 3), racine));
            // La natte du seuil : une rangée tressée, claire et sombre en alternance.
            for (var x = g.Gauche + 3; x <= g.Droite - 3; x++)
            {
                pixels.Add(new PixelColore(x, g.Bas - 1, x % 2 == 0 ? clair : racine));
                pixels.Add(new PixelColore(x, g.Bas - 2, x % 2 == 0 ? racine : sombre));
            }
            // Les lueurs de Sève qui pendent sous l'arche.
            foreach (var t in new[] { 0.3, 0.5, 0.7 })
            {
                var (x, y) = g.Point(t, sommet);
                var xi = (int)Math.Round(x);
                var longueur = t == 0.5 ? 5 : 3;
                for (var i = 4; i < 4 + longueur; i++) pixels.Add(new PixelColore(xi, (int)Math.Round(y) - i, racine));
                var bas = (int)Math.Round(y) - 4 - longueur;
                Disque(pixels, xi - 0.5, bas - 1, pollen, true);
                pixels.Add(new PixelColore(xi, bas - 1, seve));
            }
            // La mousse qui a pris au sommet de l'arche.
            for (var t = 0.38; t <= 0.62; t += 0.03)
            {
                var (x, y) = g.Point(t, sommet);
                pixels.Add(new PixelColore((int)Math.Round(x), (int)Math.Round(y) + 3 + ((int)(t * 100) % 2), mousse));
            }
            // Le tressage plus fin : un nœud sombre à chaque croisement, un fil clair le long du
            // dessus de la voûte.
            for (var k = 0; k < 7; k++)
            {
                var t = (k + 0.5) / 7.0;
                var (x, y) = g.Point(t, sommet);
                pixels.Add(new PixelColore((int)Math.Round(x), (int)Math.Round(y), sombre));
                pixels.Add(new PixelColore((int)Math.Round(x) + 1, (int)Math.Round(y) + 1, clair));
            }
            // Quelques pousses : de petites tiges à deux feuilles, sur le dos de la voûte et à
            // son pied du fond.
            foreach (var (t, hauteur) in new[] { (0.2, 4), (0.44, 3), (0.8, 5) })
            {
                var (x, y) = g.Point(t, sommet);
                var xi = (int)Math.Round(x); var yi = (int)Math.Round(y) + 4;
                for (var i = 0; i < hauteur; i++) pixels.Add(new PixelColore(xi, yi + i, mousse));
                pixels.Add(new PixelColore(xi - 1, yi + hauteur - 1, mousse));
                pixels.Add(new PixelColore(xi + 1, yi + hauteur, mousse));
                pixels.Add(new PixelColore(xi, yi + hauteur, seve));
            }
            // Les reflets de Sève : quelques pixels rares sur le dessus des racines, là où la
            // lumière de la poche les touche.
            foreach (var t in new[] { 0.14, 0.36, 0.58, 0.9 })
            {
                var (x, y) = g.Point(t, sommet);
                pixels.Add(new PixelColore((int)Math.Round(x) + 1, (int)Math.Round(y) + 2, t < 0.5 ? seve : pollen));
            }
        }

        /// La poche de l'arche tenue : l'eau la plus sombre, éclaircie par une lumière douce qui
        /// vient de l'intérieur — d'autant plus qu'on est près du centre et du sol —, quantifiée
        /// par le tramage de Bayer 4×4 du décor : jamais un halo lisse.
        static int LumiereDeLaPoche(DecorDArt d, int eau, int x, int y, GeometrieDeLArche g, int sommet)
        {
            if (d.Eau.Count < 3) return eau;
            var u = (x - g.Milieu) / g.DemiLargeur;
            var v = (y - g.Bas) / (double)Math.Max(1, sommet - g.Bas);
            var r = Math.Sqrt(u * u + (v - 0.3) * (v - 0.3) * 1.4);
            var force = Math.Max(0, 1 - r / 0.95) * 2.2;
            var rang = (int)Math.Floor(force + TRAME_DE_LA_POCHE[((y % 4) + 4) % 4, ((x % 4) + 4) % 4] / 16.0 + 0.03);
            return d.Eau[Math.Max(0, d.Eau.Count - 1 - Math.Min(2, rang))];
        }

        static readonly int[,] TRAME_DE_LA_POCHE = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

        static uint Hacher(int a, uint sel)
        {
            var h = (uint)(a * 7919) + sel * 104729u;
            h ^= h >> 15; h *= 0x2c1b3c6dU; h ^= h >> 12; h *= 0x297a2d39U; h ^= h >> 15;
            return h;
        }

        static double Modulo(double a, double b)
        {
            var r = a % b;
            return r < 0 ? r + b : r;
        }
    }
}
