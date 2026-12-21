using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    /// Ce que la miniature montre d'une tribu (arbitrage du 2026-12-16, point 4) : rien sur un
    /// creux fermé ; une silhouette sombre si la tribu n'a jamais été accueillie ; désaturée si elle
    /// l'a été dans une vie passée mais pas encore dans celle-ci ; en couleur si elle est accueillie,
    /// sa troupe grandissant avec son niveau, comme dans la scène.
    public enum TribuDeLaMiniature { Aucune, Inconnue, Decouverte, Accueillie }

    /// Un creux du lieu : `Numero` à partir de 1 dans le lieu, `Effectif` la troupe dessinée.
    public sealed record CreuxDeLaMiniature(int Bande, int Numero, bool Ouvert, string Espece, TribuDeLaMiniature Tribu, int Effectif);

    /// Une cavité du lieu, découverte ou ouverte dans cette vie (une cavité inconnue n'est pas lue).
    public sealed record CaviteDeLaMiniature(string Id, int Bande, bool Ouverte);

    /// Tout ce que la miniature d'un lieu montre, lu de l'état et de la caméra. Rien d'autre.
    public sealed record LectureDeLaMiniature(
        string Lieu,
        IReadOnlyList<CreuxDeLaMiniature> Creux,
        int? BandeDuHeros,
        int? BandeObservee,
        int Extension,
        EtatDeLArche Arche,
        IReadOnlyList<CaviteDeLaMiniature> Cavites,
        int StadeDuHeros)
    {
        /// Les lignes dessinées : les creux ouverts du lieu, puis une seule ligne de roche s'il en
        /// reste. Un creux fermé ne dit rien, pas même combien d'autres suivent (point 4).
        public int Lignes => Math.Min(Creux.Count, Creux.Count(c => c.Ouvert) + 1);

        /// Le fond peint : les creux et leurs bandes, le lieu, le bras, les cavités et l'arche.
        /// Les sprites, le héros et le regard sont des calques de l'interface, pas des pixels du fond.
        public string CleDuDecor => Lieu + "/"
            + string.Join("|", Creux.Select(c => $"{c.Bande}:{(c.Ouvert ? 1 : 0)}"))
            + $"/{Extension}/{Arche}/"
            + string.Join(",", Cavites.Select(c => $"{c.Id}:{c.Bande}:{(c.Ouverte ? 1 : 0)}"));

        /// Les calques de la miniature : leur place, leur état et leur troupe peuvent changer
        /// sans repeindre le fond. Cette clé complète reste celle des consommateurs existants.
        public string Cle => CleDuDecor + "/"
            + string.Join("|", Creux.Select(c => $"{c.Numero}:{c.Espece}:{(int)c.Tribu}:{c.Effectif}"))
            + $"/{BandeDuHeros}/{BandeObservee}/{StadeDuHeros}";
    }

    /// <summary>
    /// IdlePond — la miniature d'un lieu (#41 ; arbitrage de l'auteur du 2026-12-16 sur la planche
    /// `docs/da/travail/2026-12-16-apercu-des-lieux/`, variante B en pixel art). Une petite carte
    /// vivante du territoire, composant commun de la fiche du lieu et, plus tard, de la carte
    /// d'Explorer. Elle évolue avec les creux ouverts, l'élargissement, les cavités, le refuge et
    /// les tribus.
    ///
    /// Le dessin suit la vraie géométrie de la scène : les parois de `Puits`, irrégulières, le bras
    /// de la Noue élargie (`NoueElargie`), les corniches qui alternent, la poche du passage des
    /// loches, l'arche du refuge. Les couleurs et quelques détails du décor sont propres à chaque
    /// territoire. Un pixel de la miniature vaut 4 pixels du monde en largeur ; un creux fait
    /// 12 pixels de haut.
    ///
    /// Les sprites (tribus, héros) ne sont pas peints ici : l'interface les pose par-dessus, aux
    /// places que ce fichier calcule. Pur : des pixels 0xRRGGBB, ligne 0 en haut, sans Unity.
    /// </summary>
    public static class MiniatureDuLieu
    {
        public const int HAUTEUR_D_UN_CREUX = 12;
        public const int MARGE_HAUTE = 4;
        public const int MARGE_BASSE = 4;
        /// Pixels du monde par pixel de la miniature, en largeur.
        public const int ECHELLE_X = 4;
        /// Une troupe ne montre pas plus de trois poissons : au-delà, la miniature se brouille.
        public const int TROUPE_MAX = 3;

        const int H = Gabarits.HAUTEUR_DE_BANDE;

        /// Les couleurs d'un territoire dans la miniature : paroi, paroi sombre, bord éclairé de la
        /// paroi, eau, eau claire (le haut des creux et le bras acquis), et l'accent de son décor.
        public sealed record Teintes(int Paroi, int ParoiSombre, int Bord, int Eau, int EauClaire, int Accent);

        static readonly IReadOnlyDictionary<string, Teintes> TEINTES = new Dictionary<string, Teintes>
        {
            // La Noue : la terre, l'eau verte, les herbes et les racines.
            ["noue"] = new Teintes(0x4E3A26, 0x33261A, 0x6B5134, 0x2E7F6C, 0x4A9C84, 0x63A848),
            // Le Gour : la pierre et ses galets, l'eau du courant.
            ["gour"] = new Teintes(0x575850, 0x3A3B35, 0x77786C, 0x2A6474, 0x417F8F, 0x9C9C8E),
            // L'Aven : la roche bleue, ses veines claires.
            ["aven"] = new Teintes(0x41475A, 0x2A2E3C, 0x5C6378, 0x22506F, 0x376A8C, 0x9EDCEC),
            // La Fosse : la glace.
            ["fosse"] = new Teintes(0x38455A, 0x252E3D, 0x5A6E88, 0x1B3C5A, 0x2C5476, 0xCFE6F4),
            // La Faille : la roche rouge, ses fissures qui luisent.
            ["faille"] = new Teintes(0x46302D, 0x2C1D1B, 0x664640, 0x37232E, 0x4E3242, 0xE0704C),
            // La Saumure : l'eau lourde et noire, le sel.
            ["saumure"] = new Teintes(0x2C2E37, 0x1B1D24, 0x464A58, 0x172038, 0x232E52, 0xE6E2D4),
        };

        const int CIEL = 0xBFE3EE;
        const int VASE = 0x6E5A3A;
        const int VASE_SOMBRE = 0x51422A;
        const int EAU_DE_POCHE = 0x1F5248;
        const int ARCHE_AFFAISSEE = 0x7A6040;
        const int ARCHE_TENUE = 0xE2B248;
        const int LUMIERE_DE_L_ARCHE = 0xF4DEA0;

        public static Teintes TeintesDe(string lieu) =>
            TEINTES.TryGetValue(lieu ?? "", out var t) ? t : TEINTES["saumure"];

        /* ─── La lecture ───────────────────────────────────────────────────────── */

        /// La miniature d'un lieu, ou null s'il n'existe pas. `observee` : la bande que montre la
        /// caméra (null : le fond).
        public static LectureDeLaMiniature Lire(EtatJeu etat, string lieu, int? observee, int? bandeDuHeros = null)
        {
            var assise = Assises.ParId(lieu);
            if (assise == null) return null;
            var ouvertes = Math.Min(etat.Cycle.PaliersOuverts, Constantes.NOMBRE_DE_PALIERS);
            var premier = assise.IndexPremierPalier;
            var creux = new List<CreuxDeLaMiniature>();
            for (var i = 0; i < assise.NombreDePaliers; i++)
            {
                var b = premier + i;
                var ouvert = b < ouvertes;
                var espece = Paliers.EspeceDuPalier(b);
                var tribu = TribuDeLaMiniature.Aucune;
                var effectif = 0;
                if (ouvert && espece != null)
                {
                    if (etat.Cycle.Especes.TryGetValue(espece.Id, out var v) && v.Debloquee && v.Niveau > 0)
                    {
                        tribu = TribuDeLaMiniature.Accueillie;
                        effectif = Math.Min(TROUPE_MAX, VueDeScene.EffectifDesPoissons(v.Niveau));
                    }
                    else
                    {
                        tribu = etat.Permanent.TribusAccueillies.Contains(espece.Id) ? TribuDeLaMiniature.Decouverte : TribuDeLaMiniature.Inconnue;
                        effectif = 1;
                    }
                }
                creux.Add(new CreuxDeLaMiniature(b, i + 1, ouvert, ouvert ? espece?.Id : null, tribu, effectif));
            }

            bool DansLeLieu(int b) => b >= premier && b < premier + assise.NombreDePaliers && b < ouvertes;
            var fond = ouvertes - 1;
            var regardee = Math.Max(0, Math.Min(fond, observee ?? fond));
            var nageur = Math.Max(0, Math.Min(fond, bandeDuHeros ?? fond));
            var noue = NoueElargie.EstDeLaNoue(lieu);
            var cavites = RegistreDesCavites.DuLieu(lieu)
                .Select(c => (c, etatDeCavite: Cavites.Lire(etat, c.Id)))
                .Where(x => x.etatDeCavite != EtatDeCavite.Inconnue)
                .Select(x => new CaviteDeLaMiniature(x.c.Id, x.c.Creux, x.etatDeCavite == EtatDeCavite.Ouverte))
                .ToList();
            return new LectureDeLaMiniature(
                lieu, creux,
                DansLeLieu(nageur) ? nageur : (int?)null,
                DansLeLieu(regardee) ? regardee : (int?)null,
                noue ? NoueElargie.Lire(etat.Cycle.Bonus).Extension : 0,
                noue ? HabitantsDuRefuge.Arche(HabitantsDuRefuge.Presence(etat)) : EtatDeLArche.Cachee,
                cavites,
                Gabarits.StadeDuNiveau(etat.Cycle.NiveauDuHeros));
        }

        /* ─── Les dimensions et les places ─────────────────────────────────────── */

        /// La part du monde que montre la miniature, en x. La Noue garde la place de son bras le plus
        /// large et de son refuge : son élargissement se voit gagner sur la roche.
        public static (int Gauche, int Droite) Fenetre(string lieu) =>
            NoueElargie.EstDeLaNoue(lieu) ? (-200, 424) : (-20, 380);

        public static int Largeur(string lieu)
        {
            var (g, d) = Fenetre(lieu);
            return (d - g) / ECHELLE_X;
        }

        public static int Hauteur(int creux) => MARGE_HAUTE + creux * HAUTEUR_D_UN_CREUX + MARGE_BASSE;

        public static int Hauteur(LectureDeLaMiniature l) => Hauteur(l.Lignes);

        static int XDuMonde(string lieu, int x) => Fenetre(lieu).Gauche + x * ECHELLE_X + ECHELLE_X / 2;
        static int XDeLaMiniature(string lieu, int xMonde) => (xMonde - Fenetre(lieu).Gauche) / ECHELLE_X;

        /// Le y du monde au pixel `fy` (0 à 11) de la `rang`-ième ligne de creux du lieu.
        static int YDuMonde(int bande, int fy) => -bande * H - (int)Math.Round((fy + 0.5) * H / HAUTEUR_D_UN_CREUX);

        /// Le milieu, en pixels de la miniature, de la ligne d'un creux du lieu (`rang` depuis 0).
        public static int MilieuDuCreux(int rang) => MARGE_HAUTE + rang * HAUTEUR_D_UN_CREUX + HAUTEUR_D_UN_CREUX / 2;

        /// L'eau d'un creux à mi-hauteur : son premier et son dernier pixel, en miniature.
        public static (int Gauche, int Droite) EauDuCreux(LectureDeLaMiniature l, int rang)
        {
            var bande = l.Creux[rang].Bande;
            var y = YDuMonde(bande, HAUTEUR_D_UN_CREUX / 2);
            var gauche = l.Extension > 0 ? NoueElargie.BordExterieur(y, l.Extension) : Puits.BordGauche(y);
            return (XDeLaMiniature(l.Lieu, gauche), XDeLaMiniature(l.Lieu, Puits.BordDroit(y)));
        }

        /// La place d'une tribu (le centre de sa troupe) : au premier tiers de l'eau du puits
        /// d'origine, loin du héros qui nage aux trois quarts (arbitrage : le héros ne cache pas
        /// une silhouette).
        public static (int X, int Y) PositionDeLaTribu(LectureDeLaMiniature l, int rang)
        {
            var y = YDuMonde(l.Creux[rang].Bande, HAUTEUR_D_UN_CREUX / 2);
            var gauche = XDeLaMiniature(l.Lieu, Puits.BordGauche(y));
            var droite = XDeLaMiniature(l.Lieu, Puits.BordDroit(y));
            return (gauche + (droite - gauche) * 30 / 100, MilieuDuCreux(rang));
        }

        /// La place du héros, s'il est dans ce lieu.
        public static (int X, int Y)? PositionDuHeros(LectureDeLaMiniature l)
        {
            if (!l.BandeDuHeros.HasValue) return null;
            var rang = l.BandeDuHeros.Value - l.Creux[0].Bande;
            var y = YDuMonde(l.BandeDuHeros.Value, HAUTEUR_D_UN_CREUX / 2);
            var gauche = XDeLaMiniature(l.Lieu, Puits.BordGauche(y));
            var droite = XDeLaMiniature(l.Lieu, Puits.BordDroit(y));
            return (gauche + (droite - gauche) * 70 / 100, MilieuDuCreux(rang));
        }

        /// Le creux ouvert sous le pixel `y` de la miniature, ou null (marge, ou creux fermé :
        /// inaccessible depuis la miniature).
        public static CreuxDeLaMiniature CreuxSous(LectureDeLaMiniature l, double y)
        {
            if (l == null || double.IsNaN(y) || y < MARGE_HAUTE) return null;
            var rang = (int)Math.Floor((y - MARGE_HAUTE) / HAUTEUR_D_UN_CREUX);
            if (rang < 0 || rang >= l.Lignes) return null;
            var c = l.Creux[rang];
            return c.Ouvert ? c : null;
        }

        /* ─── Le dessin ────────────────────────────────────────────────────────── */

        static uint Hacher(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        static int Melanger(int a, int b, double t)
        {
            int C(int decalage) => (int)Math.Round(((a >> decalage) & 0xFF) * (1 - t) + ((b >> decalage) & 0xFF) * t);
            return (C(16) << 16) | (C(8) << 8) | C(0);
        }

        enum Matiere : byte { Roche, Eau, Bras, Corniche, Pilier, Ciel }

        /// Les pixels de la miniature, ligne 0 en haut.
        public static int[] Dessiner(LectureDeLaMiniature l)
        {
            var w = Largeur(l.Lieu);
            var h = Hauteur(l);
            var t = TeintesDe(l.Lieu);
            var noue = NoueElargie.EstDeLaNoue(l.Lieu);
            var surface = l.Creux[0].Bande == 0;
            var matieres = new Matiere[w * h];

            // 1. Les matières : l'eau des creux ouverts, entre les parois ; la roche partout ailleurs.
            for (var y = 0; y < h; y++)
            {
                var rang = (y - MARGE_HAUTE) / HAUTEUR_D_UN_CREUX;
                var dansLesCreux = y >= MARGE_HAUTE && rang < l.Lignes;
                for (var x = 0; x < w; x++)
                {
                    var m = Matiere.Roche;
                    if (y < MARGE_HAUTE)
                    {
                        // Au-dessus du premier creux : le ciel à la surface, sinon la roche du lieu d'au-dessus.
                        if (surface && y < MARGE_HAUTE - 1) m = Matiere.Ciel;
                        else if (surface && l.Creux[0].Ouvert)
                        {
                            var xm = XDuMonde(l.Lieu, x);
                            if (xm >= Puits.BordGauche(0) - (l.Extension > 0 ? l.Extension : 0) && xm <= Puits.BordDroit(0)) m = Matiere.Eau;
                        }
                    }
                    else if (dansLesCreux && l.Creux[rang].Ouvert)
                    {
                        var c = l.Creux[rang];
                        var fy = (y - MARGE_HAUTE) % HAUTEUR_D_UN_CREUX;
                        var ym = YDuMonde(c.Bande, fy);
                        var xm = XDuMonde(l.Lieu, x);
                        var gauche = Puits.BordGauche(ym);
                        var droite = Puits.BordDroit(ym);
                        if (xm >= gauche && xm <= droite) m = Matiere.Eau;
                        else if (noue && l.Extension > 0 && xm < gauche && xm >= NoueElargie.BordExterieur(ym, l.Extension))
                            // L'ancienne paroi gauche reste, en pilier, sous le premier creux.
                            m = xm >= gauche - 12 && (rang > 0 || fy > HAUTEUR_D_UN_CREUX / 2) ? Matiere.Pilier : Matiere.Bras;
                    }
                    matieres[y * w + x] = m;
                }
            }

            // 2. Les corniches, d'un côté puis de l'autre, comme dans la scène.
            for (var rang = 0; rang < l.Lignes; rang++)
            {
                var c = l.Creux[rang];
                if (!c.Ouvert) continue;
                var corniche = Puits.CornicheDe(c.Bande);
                var y0 = MARGE_HAUTE + rang * HAUTEUR_D_UN_CREUX + HAUTEUR_D_UN_CREUX - 1;
                for (var x = XDeLaMiniature(l.Lieu, corniche.Debut); x <= XDeLaMiniature(l.Lieu, corniche.Fin); x++)
                    if (x >= 0 && x < w && matieres[y0 * w + x] == Matiere.Eau) matieres[y0 * w + x] = Matiere.Corniche;
            }

            // 3. Les couleurs : la roche texturée, son bord éclairé contre l'eau ; l'eau plus claire
            //    en haut de chaque creux et plus sombre en descendant dans le lieu.
            var pixels = new int[w * h];
            for (var y = 0; y < h; y++)
            {
                var profondeur = Math.Min(1.0, Math.Max(0, (y - MARGE_HAUTE) / (double)(h - MARGE_HAUTE)));
                for (var x = 0; x < w; x++)
                {
                    var m = matieres[y * w + x];
                    int couleur;
                    switch (m)
                    {
                        case Matiere.Ciel:
                            couleur = CIEL;
                            break;
                        case Matiere.Eau:
                        case Matiere.Bras:
                        {
                            var eau = m == Matiere.Bras ? Melanger(t.Eau, t.EauClaire, 0.45) : t.Eau;
                            couleur = Melanger(eau, t.ParoiSombre, 0.35 * profondeur);
                            // Un tramage léger, pour que l'eau ne soit pas un aplat.
                            if (Hacher(x, y) % 17 == 0) couleur = Melanger(couleur, t.EauClaire, 0.4);
                            break;
                        }
                        case Matiere.Corniche:
                        case Matiere.Pilier:
                            couleur = (x + y) % 3 == 0 ? t.ParoiSombre : t.Bord;
                            break;
                        default:
                        {
                            // La roche : des strates, des grains.
                            var rayure = ((y + (int)(Hacher(x / 6, 7) % 2)) / 3) % 2 == 0;
                            couleur = rayure ? t.Paroi : Melanger(t.Paroi, t.ParoiSombre, 0.5);
                            if (Hacher(x, y * 3 + 1) % 11 == 0) couleur = t.ParoiSombre;
                            if (ToucheLEau(matieres, w, h, x, y)) couleur = t.Bord;
                            break;
                        }
                    }
                    pixels[y * w + x] = couleur;
                }
            }

            // 4. Le décor propre au territoire, puis les cavités et le refuge.
            DecorDuTerritoire(l, pixels, matieres, w, h, t);
            foreach (var cavite in l.Cavites) PeindreLaCavite(l, cavite, pixels, matieres, w, h);
            if (l.Arche != EtatDeLArche.Cachee) PeindreLArche(l, pixels, w, h);
            return pixels;
        }

        static bool EstDeLEau(Matiere m) => m == Matiere.Eau || m == Matiere.Bras;

        static bool ToucheLEau(Matiere[] m, int w, int h, int x, int y)
        {
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && EstDeLEau(m[ny * w + nx])) return true;
                }
            return false;
        }

        static void DecorDuTerritoire(LectureDeLaMiniature l, int[] p, Matiere[] m, int w, int h, Teintes t)
        {
            for (var y = 1; y < h - 1; y++)
                for (var x = 1; x < w - 1; x++)
                {
                    var i = y * w + x;
                    var hache = Hacher(x * 31 + 5, y * 17 + 3);
                    switch (l.Lieu)
                    {
                        case "noue":
                            // Les herbes sur les corniches et au fond ; les racines qui pendent de la surface.
                            if (EstDeLEau(m[i]) && (m[i + w] == Matiere.Corniche || m[i + w] == Matiere.Roche && y >= MARGE_HAUTE) && hache % 3 == 0)
                                p[i] = t.Accent;
                            if (EstDeLEau(m[i]) && y < MARGE_HAUTE + 6 && x % 9 == 4 && hache % 5 != 0)
                                p[i] = 0x6B4A2A;
                            break;
                        case "gour":
                            // Les galets posés sur les corniches et au fond.
                            if (EstDeLEau(m[i]) && (m[i + w] == Matiere.Corniche || m[i + w] == Matiere.Roche && y >= MARGE_HAUTE) && hache % 4 == 0)
                            { p[i] = t.Accent; p[i + 1] = Melanger(t.Accent, t.ParoiSombre, 0.3); }
                            break;
                        case "aven":
                            // Les veines claires dans la roche.
                            if (m[i] == Matiere.Roche && hache % 29 == 0) p[i] = t.Accent;
                            break;
                        case "fosse":
                            // La glace contre l'eau.
                            if (m[i] == Matiere.Roche && ToucheLEau(m, w, h, x, y) && hache % 2 == 0) p[i] = t.Accent;
                            break;
                        case "faille":
                            // Les fissures qui luisent, en diagonale dans la roche.
                            if (m[i] == Matiere.Roche && (x + 2 * y) % 23 == 0 && hache % 3 != 0) p[i] = t.Accent;
                            break;
                        case "saumure":
                            // Le sel qui croûte les bords et les corniches.
                            if ((m[i] == Matiere.Corniche || m[i] == Matiere.Roche && ToucheLEau(m, w, h, x, y)) && hache % 3 == 0) p[i] = t.Accent;
                            break;
                    }
                }
        }

        /// Une cavité : la poche dans la paroi, bouchée de vase (découverte) ou pleine d'eau (ouverte).
        static void PeindreLaCavite(LectureDeLaMiniature l, CaviteDeLaMiniature cavite, int[] p, Matiere[] m, int w, int h)
        {
            if (cavite.Id != RegistreDesCavites.PASSAGE_DES_LOCHES) return;
            var rang = cavite.Bande - l.Creux[0].Bande;
            if (rang < 0 || rang >= l.Creux.Count || !l.Creux[rang].Ouvert) return;
            var (cxm, _) = PassageDesLoches.Centre;
            var cx = XDeLaMiniature(l.Lieu, cxm);
            var cy = MARGE_HAUTE + rang * HAUTEUR_D_UN_CREUX + HAUTEUR_D_UN_CREUX - 1
                - (int)Math.Round(PassageDesLoches.HAUTEUR_DU_CENTRE * HAUTEUR_D_UN_CREUX / (double)H);
            var rx = PassageDesLoches.RAYON_X / (double)ECHELLE_X;
            var ry = Math.Max(2.5, PassageDesLoches.RAYON_Y * HAUTEUR_D_UN_CREUX / (double)H);
            for (var y = (int)(cy - ry); y <= cy + ry; y++)
                for (var x = (int)(cx - rx); x <= cx + rx; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    var d = Math.Pow((x - cx) / rx, 2) + Math.Pow((y - cy) / ry, 2);
                    if (d > 1) continue;
                    if (cavite.Ouverte) p[y * w + x] = d > 0.7 ? Melanger(EAU_DE_POCHE, 0x000000, 0.3) : EAU_DE_POCHE;
                    else p[y * w + x] = (y + x / 3) % 2 == 0 ? VASE : VASE_SOMBRE;
                }
            if (cavite.Ouverte)
            {
                // Le goulet : la poche s'ouvre sur le puits.
                for (var x = (int)(cx - rx) - 2; x < cx; x++)
                    if (x >= 0 && x < w && !EstDeLEau(m[cy * w + x])) p[cy * w + x] = EAU_DE_POCHE;
            }
            else
            {
                // La fente, côté puits.
                var fx = (int)(cx - rx);
                if (fx >= 0 && fx < w) p[cy * w + fx] = 0x1A140C;
            }
        }

        /// L'arche du refuge dans sa poche, au dernier creux de la Noue : affaissée (un pilier, la
        /// cassure, une racine qui pend) ou tenue (les deux piliers, la voûte d'or Sève, sa lumière).
        static void PeindreLArche(LectureDeLaMiniature l, int[] p, int w, int h)
        {
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var rang = c.Bande - l.Creux[0].Bande;
            if (rang < 0 || rang >= l.Creux.Count || !l.Creux[rang].Ouvert) return;
            var cx = XDeLaMiniature(l.Lieu, c.X);
            var bas = MARGE_HAUTE + rang * HAUTEUR_D_UN_CREUX + HAUTEUR_D_UN_CREUX - 1;
            var demi = Math.Max(5, c.DemiLargeur / ECHELLE_X);
            var hauteur = HAUTEUR_D_UN_CREUX - 3;
            void Poser(int x, int y, int couleur) { if (x >= 0 && y >= 0 && x < w && y < h) p[y * w + x] = couleur; }

            // La poche : l'eau sombre sous la voûte.
            for (var y = bas - hauteur + 1; y <= bas; y++)
                for (var x = cx - demi; x <= cx + demi; x++) Poser(x, y, EAU_DE_POCHE);

            var tenue = l.Arche == EtatDeLArche.Tenue;
            var couleur = tenue ? ARCHE_TENUE : ARCHE_AFFAISSEE;
            // Les piliers : les deux si elle tient, le gauche seul et le droit brisé sinon.
            for (var y = bas - hauteur + 3; y <= bas; y++)
            {
                Poser(cx - demi, y, couleur);
                if (tenue || y > bas - 3) Poser(cx + demi, y, couleur);
            }
            // La voûte : un arc ; affaissée, elle s'arrête à la cassure.
            for (var x = cx - demi; x <= cx + demi; x++)
            {
                var u = (x - cx) / (double)demi;
                var y = bas - hauteur + 1 + (int)Math.Round(2 * u * u);
                if (!tenue && x > cx + 1) break;
                Poser(x, y, couleur);
            }
            if (tenue)
            {
                // Sa lumière, douce, sous la voûte ; deux reflets de Sève.
                Poser(cx, bas - 3, LUMIERE_DE_L_ARCHE);
                Poser(cx - 1, bas - 2, Melanger(LUMIERE_DE_L_ARCHE, EAU_DE_POCHE, 0.5));
                Poser(cx + 1, bas - 2, Melanger(LUMIERE_DE_L_ARCHE, EAU_DE_POCHE, 0.5));
                Poser(cx - demi + 1, bas - hauteur + 3, LUMIERE_DE_L_ARCHE);
            }
            else
            {
                // La racine qui pend de la cassure, les débris au sol.
                Poser(cx + 2, bas - hauteur + 3, 0x6B4A2A);
                Poser(cx + 2, bas - hauteur + 4, 0x6B4A2A);
                Poser(cx + demi - 2, bas, ARCHE_AFFAISSEE);
                Poser(cx + demi - 4, bas, ARCHE_AFFAISSEE);
            }
        }
    }
}
