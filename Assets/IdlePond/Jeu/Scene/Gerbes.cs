using System;
using System.Collections.Generic;

namespace IdlePond.Jeu.Scene
{
    /// Ce qu'un événement de jeu fait jaillir dans la scène (ROADMAP, chantier 6 : « les
    /// retours visuels »).
    public enum GenreDeGerbe
    {
        /// Un creux de plus : des éclats de roche tombent du haut de la bande ouverte.
        RocheQuiCede,
        /// Un seuil franchi : une couronne d'or s'écarte de la tribu.
        Seuil,
        /// Une tribu ralliée : un éclair d'eau claire et d'or au milieu de sa bande.
        Ralliement,
        /// L'eau se trouble : de la vase monte du fond.
        Trouble,
        /// La percée vers un nouveau lieu (2026-11-25) : la roche cède contre la membrane de mana
        /// du lieu (2026-11-26), qui tient ; l'écume en jaillit, avec des éclats de roche.
        Percee,
        /// Un toucher (ticket #21) : l'eau ondule autour de l'alevin, un anneau qui s'écarte.
        Onde,
        /// Le premier compagnon apporte (ticket #21) : des grains de mana montent de lui.
        Apport,
        /// Creuser est possible (ticket #21) : des particules glissent vers le fond.
        Pente,
        /// Le refuge est construit (#74, spec §6.1) : la Sève court le long de l'arche tenue,
        /// de ses deux pieds à son sommet, et s'éteint — la satisfaction de l'instant, en éclair.
        Refuge,
        /// Observer une tribu (#31, revue Espèces §2) : un anneau d'eau claire s'ouvre lentement
        /// autour de son banc, une fois. Un regard, pas une récompense : ni or, ni étoiles.
        Regard,
        /// Ce qui se fait seul (#99, validé le 2026-12-11) : un achat de la main sûre ou de
        /// « Tout le monde suit » — un petit anneau pâle et bref sur le banc, plus discret que
        /// tout ce que fait le joueur. Sans or : ce n'est pas une récompense.
        Echo,
        /// Le même écho en mouvement réduit : un seul point, immobile, une demi-seconde.
        EchoFixe,
        /// Un creux rouvert seul par « Galeries connues » (#99) : la roche cède en poussière
        /// douce — moins d'éclats, plus courts, couleur de roche seulement.
        Poussiere,
        /// Une tribu revient d'expédition (#141, validé le 2026-12-14) : quand le banc a repris sa
        /// place, quelques étincelles d'or pâle montent de lui. Discret : pas d'éclair, pas de
        /// chiffre — le montant reste dans l'annonce.
        RetourDExpedition,
        /// Le même retour en mouvement réduit : une étincelle, immobile.
        RetourFixe,
        /// Elle rapporte une relique (#141) : une petite breloque, avec un éclat en croix, qui
        /// monte vers le haut de l'écran. Seulement si une relique a vraiment été trouvée.
        Relique,
        /// La relique en mouvement réduit : la breloque, immobile, sans éclat.
        ReliqueFixe,
        /// L'indice du refuge hors champ (2026-12-16, arbitrage de l'auteur) : une lueur tramée au
        /// bord droit du champ et quelques grains de Sève qui s'en détachent vers l'intérieur.
        IndiceDuRefuge,
        /// La même lueur en mouvement réduit : la trame seule, sans grains qui bougent.
        IndiceFixe,
    }

    /// `Origine` : d'où elle jaillit, en pixels de la scène ; `Debut` : l'instant de la scène.
    /// `Heros` : pour l'onde du toucher seulement, ce qu'elle montre de lui (#59) ; null : l'onde nue.
    public sealed record Gerbe(GenreDeGerbe Genre, Pixel Origine, double Debut, OndeDuHeros Heros = null);

    /// <summary>
    /// #59, cinquième passe (« le plaisir de jouer ») : l'onde du toucher dit ce que le héros a
    /// réellement acquis, sans rien rapporter de plus. Plus grand, son anneau part plus large ;
    /// marqué, il prend la couleur de sa dernière marque ; éveillé, quelques points de lumière
    /// montent de l'anneau, un par degré d'éveil. Rien de cela en mouvement réduit, sauf la taille
    /// et la couleur.
    /// </summary>
    /// `Force` : le palier de Prendre plus fort (0 à 4, #63) : l'anneau s'élargit de trois pixels
    /// par palier, un second cercle intérieur dès le deuxième, deux étincelles par palier.
    public sealed record OndeDuHeros(int Stade, int? Marque, int Eveil, int Force = 0)
    {
        public static readonly OndeDuHeros NUE = new OndeDuHeros(0, null, 0);

        public static OndeDuHeros De(VueDuHeros heros, bool mouvementReduit = false)
        {
            if (heros == null) return NUE;
            int? marque = null;
            foreach (var assise in heros.Couches ?? Array.Empty<string>())
            {
                var art = RegistreDArt.MarqueDe(assise);
                if (art != null && art.Couleurs.Count > 0) marque = art.Couleurs[0];
            }
            return new OndeDuHeros(Math.Max(0, heros.Stade), marque, mouvementReduit ? 0 : Gabarits.EveilDe(heros.Renaissances),
                heros.Corps?.Force ?? 0);
        }
    }

    /// Un point d'une gerbe : où, et le rang de sa couleur dans `Gerbes.CouleursDe`.
    public sealed record PointDeGerbe(int X, int Y, int Couleur);

    /// <summary>
    /// IdlePond — les retours visuels des événements de jeu : des gerbes de points (l'éclat de
    /// deux pixels), qui jaillissent, s'écartent et s'éteignent. Pur et déterministe : une gerbe
    /// est entièrement dite par son genre, son origine et le temps écoulé. Une lumière en
    /// éclair, jamais en continu (Codex v1.4) ; rien ne touche l'économie.
    /// </summary>
    public static class Gerbes
    {
        /// Les points de trame de la lueur de l'indice du refuge (douze : six rangées, deux colonnes).
        public const int LUEUR_DE_L_INDICE = 26;

        /// Un tirage fixe dans [0 ; 1[ pour le pixel `i` (aucun hasard au dessin : la lueur est
        /// toujours la même).
        static double Hasard(int i, int graine)
        {
            var x = Math.Sin(i * 12.9898 + graine * 78.233) * 43758.5453;
            return x - Math.Floor(x);
        }

        public static double DureeDe(GenreDeGerbe genre) => genre switch
        {
            GenreDeGerbe.RocheQuiCede => 0.9,
            GenreDeGerbe.Seuil => 0.8,
            GenreDeGerbe.Ralliement => 1.0,
            GenreDeGerbe.Percee => 2.2,
            GenreDeGerbe.Onde => 0.6,
            GenreDeGerbe.Apport => 1.4,
            GenreDeGerbe.Pente => 2.0,
            GenreDeGerbe.Refuge => 2.4,
            GenreDeGerbe.Regard => 1.4,
            GenreDeGerbe.Echo => 0.5,
            GenreDeGerbe.EchoFixe => 0.5,
            GenreDeGerbe.Poussiere => 0.9,
            GenreDeGerbe.RetourDExpedition => 1.0,
            GenreDeGerbe.RetourFixe => 0.8,
            GenreDeGerbe.Relique => 1.8,
            GenreDeGerbe.ReliqueFixe => 1.8,
            GenreDeGerbe.IndiceDuRefuge => 2.4,
            GenreDeGerbe.IndiceFixe => 3.0,
            _ => 1.6,
        };

        public static int NombreDe(GenreDeGerbe genre) => genre switch
        {
            GenreDeGerbe.RocheQuiCede => 16,
            GenreDeGerbe.Seuil => 12,
            GenreDeGerbe.Ralliement => 14,
            GenreDeGerbe.Percee => 40,
            GenreDeGerbe.Onde => 10,
            GenreDeGerbe.Apport => 5,
            GenreDeGerbe.Pente => 9,
            GenreDeGerbe.Refuge => 30,
            GenreDeGerbe.Regard => 16,
            GenreDeGerbe.Echo => 6,
            GenreDeGerbe.EchoFixe => 1,
            GenreDeGerbe.Poussiere => 7,
            GenreDeGerbe.RetourDExpedition => 6,
            GenreDeGerbe.RetourFixe => 1,
            GenreDeGerbe.Relique => 12,
            GenreDeGerbe.ReliqueFixe => 8,
            GenreDeGerbe.IndiceDuRefuge => LUEUR_DE_L_INDICE + 6,
            GenreDeGerbe.IndiceFixe => LUEUR_DE_L_INDICE,
            _ => 18,
        };

        /// Les couleurs de chaque gerbe : la pierre de la roche (`RegistreDArt`), l'or des
        /// étoiles de l'éveil, l'eau claire de la Noue, la vase.
        public static IReadOnlyList<int> CouleursDe(GenreDeGerbe genre) => genre switch
        {
            GenreDeGerbe.RocheQuiCede => RegistreDArt.DecorDe("noue").Roche,
            GenreDeGerbe.Seuil => new[] { 0xFFE070, 0xFFFBEA },
            GenreDeGerbe.Ralliement => new[] { 0xD8FFF0, 0xFFE070, 0x7FE6E8 },
            GenreDeGerbe.Percee => new[] { 0xE6F8FF, 0xBFEAFF, 0xD8FFF0, RegistreDArt.DecorDe("noue").Roche[1] },
            GenreDeGerbe.Onde => new[] { 0xD8FFF0, 0xBFEAFF },
            GenreDeGerbe.Apport => new[] { 0xFFE070, 0xFFFBEA },
            GenreDeGerbe.Pente => new[] { 0xFFE070, 0xD8FFF0 },
            GenreDeGerbe.Refuge => new[] { 0x8FE070, 0xFFE070, 0xDFFFA0 },
            GenreDeGerbe.Regard => new[] { 0xD8FFF0, 0xBFEAFF },
            GenreDeGerbe.Echo or GenreDeGerbe.EchoFixe => new[] { 0xBFEAFF, 0xD8FFF0 },
            GenreDeGerbe.Poussiere => RegistreDArt.DecorDe("noue").Roche,
            GenreDeGerbe.RetourDExpedition or GenreDeGerbe.RetourFixe => new[] { 0xFFECAA, 0xFFFBEA },
            // La breloque : le crème de l'éveil, l'or, l'or sombre de son anneau.
            GenreDeGerbe.Relique or GenreDeGerbe.ReliqueFixe => new[] { 0xFFFBEA, 0xFFE070, 0xC8963C },
            // La Sève : l'or sombre de la lueur, l'or du seuil, le crème de l'éveil pour les grains.
            GenreDeGerbe.IndiceDuRefuge or GenreDeGerbe.IndiceFixe => new[] { 0xC8963C, 0xFFE070, 0xFFFBEA },
            _ => new[] { 0x4A3424, 0x6A4C30 },
        };

        /// <summary>
        /// Ce point brille-t-il par lui-même ? L'écume de la percée, l'or d'un seuil, l'éclair
        /// d'un ralliement sont de la lumière : rendus sans éclairage, ils restent vifs même
        /// là où la scène est sombre. La roche qui cède, la vase, et l'éclat de roche de la
        /// percée (sa dernière couleur) restent dans la lumière de la scène.
        /// </summary>
        public static bool Brille(GenreDeGerbe genre, int couleur) => genre switch
        {
            GenreDeGerbe.Percee => couleur < 3,
            // Le regard aussi : un banc observé au fond, dans l'ombre, doit rester trouvable.
            GenreDeGerbe.Seuil or GenreDeGerbe.Ralliement or GenreDeGerbe.Apport or GenreDeGerbe.Pente or GenreDeGerbe.Refuge or GenreDeGerbe.Regard
                or GenreDeGerbe.Echo or GenreDeGerbe.EchoFixe
                or GenreDeGerbe.RetourDExpedition or GenreDeGerbe.RetourFixe or GenreDeGerbe.Relique or GenreDeGerbe.ReliqueFixe
                or GenreDeGerbe.IndiceDuRefuge or GenreDeGerbe.IndiceFixe => true,
            _ => false,
        };

        /// Un millionième de seconde de tolérance : `début + durée − début` n'est pas toujours la
        /// durée en virgule flottante.
        const double TOLERANCE = 1e-6;

        /// Les couleurs d'une gerbe donnée : celles de son genre, plus, pour l'onde du toucher, la
        /// couleur de la marque du héros et la lumière de son éveil.
        public static IReadOnlyList<int> CouleursDe(Gerbe gerbe)
        {
            var base_ = CouleursDe(gerbe.Genre);
            if (gerbe.Genre != GenreDeGerbe.Onde || gerbe.Heros == null) return base_;
            var couleurs = new List<int>(base_);
            if (gerbe.Heros.Marque.HasValue) couleurs.Add(gerbe.Heros.Marque.Value);
            if (gerbe.Heros.Force > 0) couleurs.Add(ETINCELLE_DE_FORCE);
            if (gerbe.Heros.Eveil > 0) couleurs.Add(LUMIERE_D_EVEIL);
            return couleurs;
        }

        /// Les étincelles de Prendre plus fort (#63) : l'éclat du prototype `planche_corps.py`.
        public const int ETINCELLE_DE_FORCE = 0xFFF6C8;

        /// Les points de lumière de l'éveil : le crème de l'éveil (`RegistreDArt.EVEIL`).
        public const int LUMIERE_D_EVEIL = 0xFFFBEA;

        public static bool EstFinie(Gerbe gerbe, double instant) => instant - gerbe.Debut >= DureeDe(gerbe.Genre) - TOLERANCE;

        static uint Melanger(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352dU; x ^= x >> 15; x *= 0x846ca68bU; x ^= x >> 16;
            return x;
        }

        /// Les points de la gerbe à cet instant. Vide avant son début et après sa fin. Chaque
        /// point clignote en fin de course (jamais de demi-transparence) avant de s'éteindre.
        public static IReadOnlyList<PointDeGerbe> Points(Gerbe gerbe, double instant)
        {
            var points = new List<PointDeGerbe>();
            var age = instant - gerbe.Debut;
            var duree = DureeDe(gerbe.Genre);
            if (age < 0 || age >= duree - TOLERANCE) return points;
            var a = age / duree;
            var palette = CouleursDe(gerbe);
            var couleurs = palette.Count;
            var heros = gerbe.Genre == GenreDeGerbe.Onde ? gerbe.Heros : null;
            // L'anneau tire ses couleurs sans la lumière d'éveil, réservée aux points qui montent.
            // L'anneau tire ses couleurs de l'eau et de la marque ; l'étincelle et la lumière d'éveil
            // sont réservées à leurs points.
            var couleursDeLAnneau = CouleursDe(gerbe.Genre).Count + (heros?.Marque != null ? 1 : 0);
            var indiceDeForce = heros != null && heros.Force > 0 ? couleursDeLAnneau : -1;
            var force = heros?.Force ?? 0;
            var graine = (uint)(gerbe.Origine.X * 73856093) ^ (uint)(gerbe.Origine.Y * 19349663) ^ (uint)gerbe.Genre;
            for (var i = 0; i < NombreDe(gerbe.Genre); i++)
            {
                var h = Melanger(graine + (uint)i * 2654435761u);
                // En fin de course, un point sur deux s'éteint une image sur deux.
                if (a > 0.7 && (i + (int)(age * 20)) % 2 == 0) continue;
                var u = (h % 1000u) / 1000.0;
                var v = ((h >> 10) % 1000u) / 1000.0;
                double dx, dy;
                int? couleur = null;
                switch (gerbe.Genre)
                {
                    case GenreDeGerbe.RocheQuiCede:
                        // Des éclats qui partent de côté puis tombent.
                        dx = (u - 0.5) * 80 * a;
                        dy = -(v * 10 * a + 50 * a * a);
                        break;
                    case GenreDeGerbe.Seuil:
                    case GenreDeGerbe.Ralliement:
                        // Une couronne qui s'écarte.
                        var angle = 2 * Math.PI * (i + u * 0.3) / NombreDe(gerbe.Genre);
                        var rayon = (gerbe.Genre == GenreDeGerbe.Seuil ? 26 : 40) * Math.Sqrt(a) + 4;
                        dx = Math.Cos(angle) * rayon;
                        dy = Math.Sin(angle) * rayon * 0.6;
                        break;
                    case GenreDeGerbe.Onde:
                        // Un anneau d'eau qui s'écarte, aplati comme une surface ; plus large s'il
                        // est plus grand (#59).
                        var stade = heros?.Stade ?? 0;
                        var angleDOnde = 2 * Math.PI * i / NombreDe(gerbe.Genre);
                        var rayonDOnde = 6 + 3 * stade + 3 * force + (22 + 4 * stade) * a;
                        dx = Math.Cos(angleDOnde) * rayonDOnde;
                        dy = Math.Sin(angleDOnde) * rayonDOnde * 0.35;
                        if (couleursDeLAnneau < couleurs || heros?.Marque != null)
                            couleur = (int)(h >> 20) % couleursDeLAnneau;
                        break;
                    case GenreDeGerbe.Regard:
                        // Un anneau plus large et plus lent que l'onde, aplati comme une surface.
                        var angleDuRegard = 2 * Math.PI * i / NombreDe(gerbe.Genre);
                        var rayonDuRegard = 12 + 26 * Math.Sqrt(a);
                        dx = Math.Cos(angleDuRegard) * rayonDuRegard;
                        dy = Math.Sin(angleDuRegard) * rayonDuRegard * 0.5;
                        break;
                    case GenreDeGerbe.Echo:
                        // Un anneau plus petit et plus bref que l'onde du toucher.
                        var angleDEcho = 2 * Math.PI * i / NombreDe(gerbe.Genre);
                        var rayonDEcho = 4 + 8 * a;
                        dx = Math.Cos(angleDEcho) * rayonDEcho;
                        dy = Math.Sin(angleDEcho) * rayonDEcho * 0.5;
                        break;
                    case GenreDeGerbe.EchoFixe:
                        // Mouvement réduit : un point, qui ne bouge pas.
                        dx = 0;
                        dy = 0;
                        break;
                    case GenreDeGerbe.Poussiere:
                        // La roche qui cède, en plus doux : moins loin, moins vite.
                        dx = (u - 0.5) * 30 * a;
                        dy = -(v * 4 * a + 18 * a * a);
                        break;
                    case GenreDeGerbe.RetourDExpedition:
                        // Quelques étincelles qui montent du banc, chacune de son côté.
                        dx = (u - 0.5) * 24 + Math.Sin(age * 4 + i) * 1.5;
                        dy = 2 + v * 4 + 16 * a;
                        break;
                    case GenreDeGerbe.RetourFixe:
                        dx = 0;
                        dy = 4;
                        break;
                    case GenreDeGerbe.Relique:
                    case GenreDeGerbe.ReliqueFixe:
                        // Huit pixels de breloque (anneau, goutte, reflet), puis l'éclat en croix.
                        var montee = gerbe.Genre == GenreDeGerbe.Relique ? (int)Math.Round(4 + 22 * a * a) : 4;
                        if (i < FORME_DE_LA_BRELOQUE.Length)
                        {
                            var (bx, by, bc) = FORME_DE_LA_BRELOQUE[i];
                            dx = bx;
                            dy = by + montee;
                            couleur = bc;
                        }
                        else
                        {
                            // L'éclat ne dure que le premier tiers : quatre pixels autour de la breloque.
                            if (a > 0.35) continue;
                            var branche = i - FORME_DE_LA_BRELOQUE.Length;
                            var portee = a < 0.15 ? 3 : 4;
                            dx = branche switch { 0 => -portee, 1 => portee, _ => 0 };
                            dy = montee + 1 + branche switch { 2 => portee, 3 => -portee, _ => 0 };
                            couleur = 0;
                        }
                        break;
                    case GenreDeGerbe.IndiceDuRefuge:
                    case GenreDeGerbe.IndiceFixe:
                        if (i < LUEUR_DE_L_INDICE)
                        {
                            // La lueur : des pixels épars, fixes, semés de façon irrégulière (mais
                            // toujours les mêmes) contre le bord droit (l'origine). Denses contre le
                            // bord, de plus en plus rares vers l'intérieur, plus hauts au milieu :
                            // un halo tramé qui s'effiloche, pas une colonne régulière. Les plus
                            // proches du bord sont les plus clairs.
                            var r = Hasard(i, 1);
                            var hauteur = (Hasard(i, 2) - 0.5) * 2;
                            dx = -Math.Round(r * r * 14 * (1 - 0.5 * hauteur * hauteur));
                            dy = Math.Round(hauteur * 16 * (1 - 0.4 * r));
                            couleur = r < 0.25 && Hasard(i, 3) < 0.5 ? 1 : 0;
                        }
                        else
                        {
                            // Les grains de Sève : ils se détachent du bord et dérivent vers l'intérieur
                            // du champ, en montant à peine, chacun de son côté.
                            dx = -(4 + (4 + u * 26) * a);
                            dy = (v - 0.5) * 30 + Math.Sin(age * 3 + i) * 2 + 6 * a;
                            couleur = 1 + i % 2;
                        }
                        break;
                    case GenreDeGerbe.Apport:
                        // Des grains qui montent en ondulant, de la tribu vers la surface.
                        dx = (u - 0.5) * 10 + Math.Sin(age * 5 + i) * 2;
                        dy = 8 + v * 6 + 34 * a;
                        break;
                    case GenreDeGerbe.Pente:
                        // Des particules qui glissent vers le fond, en un filet.
                        dx = (u - 0.5) * 18;
                        dy = -(4 + v * 6 + 34 * a);
                        break;
                    case GenreDeGerbe.Refuge:
                        // La Sève monte le long de l'arche : chaque point part d'un pied (un sur
                        // deux de chaque côté) et grimpe vers le sommet ; arrivée, elle pétille
                        // et s'élève d'un rien. L'origine est le milieu du seuil.
                        var arche = NoueElargie.MesureDeLArcheTenue;
                        var cote = i % 2 == 0 ? -1 : 1;
                        var monte = Math.Min(1, a * 1.6 + u * 0.15);
                        var angleDArche = Math.PI / 2 * monte;
                        dx = cote * Math.Cos(angleDArche) * arche.DemiLargeur + (v - 0.5) * 3;
                        dy = Math.Sin(angleDArche) * arche.Hauteur + (monte >= 1 ? (a - 0.6) * 14 * v : 0);
                        break;
                    case GenreDeGerbe.Percee:
                        // Une gerbe d'eau qui jaillit par la brèche et retombe en éventail.
                        dx = (u - 0.5) * 110 * Math.Sqrt(a);
                        dy = 14 * a * (1 - v) - 70 * a * a;
                        break;
                    default:
                        // La vase qui monte en volutes.
                        dx = (u - 0.5) * 120 + Math.Sin(age * 3 + i) * 4;
                        dy = v * 6 + 30 * a;
                        break;
                }
                points.Add(new PointDeGerbe(gerbe.Origine.X + (int)Math.Round(dx), gerbe.Origine.Y + (int)Math.Round(dy), couleur ?? (int)(h >> 20) % couleurs));
            }
            // #63 : Prendre plus fort — un second cercle intérieur dès le deuxième palier, et deux
            // étincelles par palier juste hors de l'anneau.
            if (force > 0)
            {
                var stadeF = heros.Stade;
                var rayon = 6 + 3 * stadeF + 3 * force + (22 + 4 * stadeF) * a;
                var n = NombreDe(GenreDeGerbe.Onde);
                for (var j = 0; force >= 2 && j < n; j++)
                {
                    if (a > 0.7 && (j + (int)(age * 20)) % 2 == 1) continue;
                    var angle = 2 * Math.PI * (j + 0.5) / n;
                    points.Add(new PointDeGerbe(gerbe.Origine.X + (int)Math.Round(Math.Cos(angle) * (rayon - 3)),
                        gerbe.Origine.Y + (int)Math.Round(Math.Sin(angle) * (rayon - 3) * 0.35), 1));
                }
                for (var j = 0; j < 2 * force; j++)
                {
                    if (a > 0.7 && (j + (int)(age * 20)) % 2 == 0) continue;
                    var h = Melanger(graine + 499u + (uint)j * 2654435761u);
                    var angle = 2 * Math.PI * j / (2 * force) + ((h % 1000u) / 1000.0 - 0.5) * 0.4;
                    var r = rayon + 2 + (j % 2) * 2;
                    points.Add(new PointDeGerbe(gerbe.Origine.X + (int)Math.Round(Math.Cos(angle) * r),
                        gerbe.Origine.Y + (int)Math.Round(Math.Sin(angle) * r * 0.35), indiceDeForce));
                }
            }
            // #59 : l'éveil — un point de lumière par degré, qui monte de l'anneau et s'éteint.
            if (heros != null && heros.Eveil > 0)
                for (var j = 0; j < heros.Eveil; j++)
                {
                    if (a > 0.7 && (j + (int)(age * 20)) % 2 == 0) continue;
                    var h = Melanger(graine + 977u + (uint)j * 2654435761u);
                    var u = (h % 1000u) / 1000.0;
                    var angle = Math.PI * (0.15 + 0.7 * (j + u * 0.5) / heros.Eveil);
                    var rayon = 6 + 3 * heros.Stade + (14 + 3 * heros.Stade) * a;
                    points.Add(new PointDeGerbe(gerbe.Origine.X + (int)Math.Round(Math.Cos(angle) * rayon),
                        gerbe.Origine.Y + (int)Math.Round(Math.Sin(angle) * rayon * 0.35 + 3 + 12 * a), couleurs - 1));
                }
            return points;
        }

        /// D'où jaillit la gerbe d'un événement, quand il en a une ; null sinon. `bandesOuvertes`
        /// situe la vase au fond ; `centreDe` donne le milieu d'une tribu qui nage (son
        /// représentant), ou null.
        /// <summary>
        /// #99 : au plus un écho par banc et par seconde — une rafale d'achats automatiques ne
        /// fait pas scintiller la mare. Vrai si `gerbe` est un écho et qu'un autre, sur le même
        /// banc, a commencé il y a moins d'une seconde.
        /// </summary>
        public static bool EchoDeTrop(IEnumerable<Gerbe> enCours, Gerbe gerbe)
        {
            if (gerbe == null || (gerbe.Genre != GenreDeGerbe.Echo && gerbe.Genre != GenreDeGerbe.EchoFixe)) return false;
            foreach (var g in enCours)
                if ((g.Genre == GenreDeGerbe.Echo || g.Genre == GenreDeGerbe.EchoFixe) && g.Origine == gerbe.Origine
                    && gerbe.Debut - g.Debut < ECART_ENTRE_ECHOS_S)
                    return true;
            return false;
        }

        public const double ECART_ENTRE_ECHOS_S = 1.0;

        /// La breloque d'une relique (#141) : (x, y, couleur), y vers le haut. Un anneau d'or sombre,
        /// une goutte d'or, un reflet crème — la même forme que les pendeloques du héros, en petit.
        public static readonly (int X, int Y, int Couleur)[] FORME_DE_LA_BRELOQUE =
        {
            (0, 3, 2),
            (-1, 2, 2), (1, 2, 2),
            (-1, 1, 1), (0, 1, 0), (1, 1, 1),
            (0, 0, 1), (0, -1, 1),
        };

        /// #141 : le retour se montre quand le banc a presque repris sa place, pas pendant qu'il nage.
        public const double PART_DU_RETOUR_AVANT_LES_ETINCELLES = 0.75;

        /// Le milieu de la bande d'une tribu, en pixels de la scène ; null si elle n'a pas de creux.
        static Pixel MilieuDeLaBande(string espece)
        {
            var e = IdlePond.Noyau.Donnees.Especes.ParId(espece);
            return e == null ? null : new Pixel(Gabarits.LARGEUR_VISEE / 2, -e.Palier * Gabarits.HAUTEUR_DE_BANDE - Gabarits.HAUTEUR_DE_BANDE / 2);
        }

        /// #141 : la breloque d'un retour qui rapporte une relique, ou null.
        public static Gerbe DeLaRelique(EvenementDeJeu evenement, double instant, bool mouvementReduit = false)
        {
            if (evenement.Genre != GenreDEvenement.ExpeditionRevenue || evenement.Valeur <= 0) return null;
            var milieu = MilieuDeLaBande(evenement.Sujet);
            if (milieu == null) return null;
            return mouvementReduit
                ? new Gerbe(GenreDeGerbe.ReliqueFixe, milieu, instant)
                : new Gerbe(GenreDeGerbe.Relique, milieu, instant + Tribus.DUREE_DU_RETOUR * PART_DU_RETOUR_AVANT_LES_ETINCELLES);
        }

        public static Gerbe De(EvenementDeJeu evenement, double instant, int bandesOuvertes, Func<string, Pixel> centreDe,
            bool mouvementReduit = false)
        {
            var milieu = Gabarits.LARGEUR_VISEE / 2;
            var h = Gabarits.HAUTEUR_DE_BANDE;
            switch (evenement.Genre)
            {
                case GenreDEvenement.CreuxOuvert:
                    var creux = (int)evenement.Valeur;
                    // La percée vers un nouveau lieu jaillit par la brèche de son seuil.
                    if (Lieux.OuvreUnLieu(creux))
                        return new Gerbe(GenreDeGerbe.Percee, new Pixel(Lieux.ACassure(creux) ? Lieux.XDeLaBreche : milieu, -creux * h - 4), instant);
                    // #99 : rouvert seul (Galeries connues, le chemin connu), la roche cède en poussière.
                    return new Gerbe(evenement.Automatique ? GenreDeGerbe.Poussiere : GenreDeGerbe.RocheQuiCede, new Pixel(milieu, -creux * h - 4), instant);
                case GenreDEvenement.CransMontes when evenement.Automatique:
                    // #99 : la main sûre, « Tout le monde suit » — l'écho, sur le banc.
                    var surLaTribu = centreDe?.Invoke(evenement.Sujet);
                    return surLaTribu != null ? new Gerbe(mouvementReduit ? GenreDeGerbe.EchoFixe : GenreDeGerbe.Echo, surLaTribu, instant) : null;
                case GenreDEvenement.SeuilFranchi:
                    var centre = centreDe?.Invoke(evenement.Sujet);
                    return centre != null ? new Gerbe(GenreDeGerbe.Seuil, centre, instant) : null;
                case GenreDEvenement.EspeceConvaincue:
                    var espece = IdlePond.Noyau.Donnees.Especes.ParId(evenement.Sujet);
                    return espece != null ? new Gerbe(GenreDeGerbe.Ralliement, new Pixel(milieu, -espece.Palier * h - h / 2), instant) : null;
                case GenreDEvenement.AmenagementRealise:
                    return evenement.Sujet == IdlePond.Noyau.Donnees.Amenagements.REFUGE && bandesOuvertes > RegistreDArt.CAVITE_DU_REFUGE.Bande
                        ? new Gerbe(GenreDeGerbe.Refuge, NoueElargie.MesureDeLArcheTenue.Seuil, instant)
                        : null;
                case GenreDEvenement.ExpeditionRevenue:
                    var bande = MilieuDeLaBande(evenement.Sujet);
                    if (bande == null) return null;
                    return mouvementReduit
                        ? new Gerbe(GenreDeGerbe.RetourFixe, bande, instant)
                        : new Gerbe(GenreDeGerbe.RetourDExpedition, bande, instant + Tribus.DUREE_DU_RETOUR * PART_DU_RETOUR_AVANT_LES_ETINCELLES);
                case GenreDEvenement.EauTroublee:
                    return new Gerbe(GenreDeGerbe.Trouble, new Pixel(milieu, -Math.Max(1, bandesOuvertes) * h + 4), instant);
                default:
                    return null;
            }
        }
    }
}
