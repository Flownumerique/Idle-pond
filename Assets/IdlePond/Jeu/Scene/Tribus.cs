using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;

namespace IdlePond.Jeu.Scene
{
    /// Ce qu'une tribu montre sur un événement : une lumière en éclair, jamais en continu.
    public enum GenreDeReaction
    {
        /// Le Chœur des vairons : une vague de rouge parcourt la troupe. `Espece` : vairon.
        VagueRouge,
        /// Les Lamproies pèlerines : un fil de mana va d'une tribu qui a monté jusqu'à elles.
        /// `Source` : la tribu qui a monté.
        FilDeMana,
        /// Les Ombres-hérauts : une ombre laisse un mirage du nouveau venu. `Source` : la
        /// tribu tout juste convaincue.
        Mirage,
        /// Toute tribu : à la conviction, son représentant entre dans la bande et rallie sa
        /// troupe. `Source` : la tribu convaincue.
        Entree,
        /// La faune d'ambiance (Codex v1.3) : quand une tribu est ralliée, les écrevisses
        /// porte-bannière défilent en procession au fond de sa bande. `Source` : la tribu.
        Procession,
        /// La Constellation des néonelles (l'Aven, 2026-12-01) : à chaque seuil, elles
        /// s'assemblent en une figure de lumière, puis se défont. `Source` : néonelle.
        Constellation,
        /// Les Archers du récif : quand une autre tribu est ralliée, un trait d'eau chargé de
        /// lumière part de l'archer vers elle. `Source` : la tribu ralliée.
        Trait,
        /// Les Hachettes-miroirs : quand la descente se rouvre, elles bondissent en éclairs.
        /// `Source` : hachette.
        Bond,
        /// Les Torpillons : à chaque seuil, ils se déchargent en un arc de foudre. `Source` :
        /// torpillon.
        Arc,
        /// Les tribus des lieux IV à VI (2026-12-01, provisoire) : un éclat à leur couleur, qui
        /// s'élargit autour d'elles sur leur moment (`Tribus.ECLATS`). `Source` : la tribu.
        Eclat,
        /// #141 : la tribu part en expédition — sa troupe quitte la bande par la gauche, puis le
        /// creux reste vide le temps du voyage. `Source` : la tribu.
        Depart,
        /// #141 : elle revient — toute la troupe rentre par la gauche, en ralentissant, et
        /// reprend sa place. `Source` : la tribu.
        Retour,
        /// Les stades (option D, 2026-12-17) : au seuil qui change son stade, la troupe mue — une
        /// lueur d'or pâle la parcourt du représentant au dernier, une gerbe part du premier.
        /// `Source` : la tribu.
        Mue,
    }

    /// `Debut` : l'instant de la scène (en secondes) où la réaction commence.
    public sealed record Reaction(GenreDeReaction Genre, string Source, double Debut)
    {
        public double Duree => Tribus.DureeDe(Genre);
        public bool EstFinie(double instant) => instant >= Debut + Duree;
        /// De 0 au début à 1 à la fin.
        public double Avancement(double instant) => Math.Max(0, Math.Min(1, (instant - Debut) / Duree));
    }

    /// <summary>
    /// Ce qui se lit dans l'état, sans événement : les chabots pétrifiés tant que l'eau est
    /// trouble, les loches qui s'agitent quand l'eau va se troubler ou quand la descente va se
    /// rouvrir, et les nids que l'épinoche a bâtis dans cette vie.
    /// </summary>
    public sealed record EtatDesTribus(bool ChabotsPetrifies, bool LochesAgitees, int NidsDEpinoche)
    {
        public static readonly EtatDesTribus CALME = new EtatDesTribus(false, false, 0);
    }

    /// <summary>
    /// IdlePond — les tribus à l'écran (Codex v1.4, §2, « Les six tribus à l'écran » ; les quatre
    /// de l'Aven, provisoires, le 2026-12-01).
    ///
    /// Pur, comme `VueDeScene` : aucune référence à UnityEngine. Ce fichier dit QUAND une
    /// tribu réagit et COMMENT se calcule ce qu'elle montre ; `ComportementsDesTribus` le
    /// dessine. Rien de ce qui est ici ne touche l'économie : ce sont des événements et des
    /// lectures d'état, pour l'écran seul.
    ///
    /// Deux familles :
    /// - les **états** (`Lire`) : chabots pétrifiés, loches agitées, nids de l'épinoche ;
    /// - les **réactions** (`Reactions`) : la vague des vairons, le fil des lamproies, le
    ///   mirage des ombres — une lumière en éclair, sur un événement, puis plus rien.
    /// </summary>
    public static class Tribus
    {
        public const string VAIRON = "vairon";
        public const string LOCHE = "loche";
        public const string EPINOCHE = "epinoche";
        public const string CHABOT = "chabot";
        public const string LAMPROIE = "lamproie";
        public const string OMBRE = "ombre";
        // L'Aven (2026-12-01).
        public const string NEONELLE = "neonelle";
        public const string ARCHER = "archer";
        public const string HACHETTE = "hachette";
        public const string TORPILLON = "torpillon";

        /// Les loches sentent l'eau se troubler quand la mare en est à cette distance du seuil
        /// d'alerte (85 %) : de 70 % à 85 %.
        public const double AVANCE_DES_LOCHES_SUR_LE_TROUBLE = 0.15;

        /// Et la descente se rouvrir quand la contenance atteint cette part du prix du creux
        /// suivant, sans l'avoir encore rattrapé.
        public const double AVANCE_DES_LOCHES_SUR_LA_DESCENTE = 0.9;

        /// Un nid par seuil de jalon franchi (10, 25, 50, 100) : quatre au plus.
        public static int NidsDEpinoche(int niveau) => Constantes.SEUILS_DE_JALON.Count(s => niveau >= s.Seuil);

        public static EtatDesTribus Lire(EtatJeu etat)
        {
            if (etat == null) return EtatDesTribus.CALME;
            var part = Economie.PartDeContenance(etat);
            var trouble = part >= Constantes.SEUIL_D_ALERTE_DE_CONTENANCE;
            var niveauEpinoche = etat.Cycle.Especes.TryGetValue(EPINOCHE, out var e) && e.Debloquee ? e.Niveau : 0;
            return new EtatDesTribus(trouble, LochesAgitees(etat, part, trouble), NidsDEpinoche(niveauEpinoche));
        }

        static bool LochesAgitees(EtatJeu etat, double part, bool trouble)
        {
            if (!trouble && part >= Constantes.SEUIL_D_ALERTE_DE_CONTENANCE - AVANCE_DES_LOCHES_SUR_LE_TROUBLE) return true;
            // Sans capacité (2026-12-22) : la troupe attend quand on piétine au mur.
            if (!Constantes.CONTENANCE_ACTIVE) return IdlePond.Noyau.Renaissance.PreteARenaitre(etat);
            if (Economie.ToutEstCreuse(etat) || !Economie.EstBloque(etat)) return false;
            var cout = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
            if (cout.Lte(0)) return false;
            return Economie.Contenance(etat).Div(cout).ToNumber() >= AVANCE_DES_LOCHES_SUR_LA_DESCENTE;
        }

        /* ─── Les réactions ─────────────────────────────────────────────────────────── */

        public const double DUREE_DE_LA_VAGUE = 1.2;
        public const double DUREE_DU_FIL = 0.8;
        public const double DUREE_DU_MIRAGE = 2.4;
        public const double DUREE_DE_L_ENTREE = 2.0;
        public const double DUREE_DE_LA_CONSTELLATION = 1.6;
        public const double DUREE_DU_TRAIT = 0.6;
        public const double DUREE_DU_BOND = 0.5;
        public const double DUREE_DE_L_ARC = 0.4;
        public const double DUREE_DE_L_ECLAT = 0.9;
        public const double DUREE_DU_DEPART = 1.2;
        public const double DUREE_DU_RETOUR = 1.6;
        public const double DUREE_DE_LA_MUE = 1.4;
        /// Au retour, chaque poisson de la troupe part un peu après le précédent : un banc, pas un bloc.
        public const double ECART_DANS_LA_TROUPE = 0.05;

        /// Un fil au plus par tribu source et par seconde : « monter jusqu'au seuil » fait des
        /// dizaines de crans d'un coup, l'écran n'en montre qu'un.
        public const double ECART_ENTRE_DEUX_FILS = 1.0;

        public static double DureeDe(GenreDeReaction genre) => genre switch
        {
            GenreDeReaction.VagueRouge => DUREE_DE_LA_VAGUE,
            GenreDeReaction.FilDeMana => DUREE_DU_FIL,
            GenreDeReaction.Entree => DUREE_DE_L_ENTREE,
            GenreDeReaction.Procession => Faune.DUREE_DE_LA_PROCESSION,
            GenreDeReaction.Constellation => DUREE_DE_LA_CONSTELLATION,
            GenreDeReaction.Trait => DUREE_DU_TRAIT,
            GenreDeReaction.Bond => DUREE_DU_BOND,
            GenreDeReaction.Arc => DUREE_DE_L_ARC,
            GenreDeReaction.Eclat => DUREE_DE_L_ECLAT,
            GenreDeReaction.Depart => DUREE_DU_DEPART,
            GenreDeReaction.Retour => DUREE_DU_RETOUR,
            GenreDeReaction.Mue => DUREE_DE_LA_MUE,
            _ => DUREE_DU_MIRAGE,
        };

        /* ─── La vague du Chœur ─────────────────────────────────────────────────────── */

        /// La part de la vague que chaque vairon porte en rouge : elle passe d'un bout à
        /// l'autre de la troupe, chacun rougit à son tour.
        public const double PART_DE_ROUGE = 0.3;

        /// Le `numero`-ième vairon d'une troupe de `effectif` est-il rouge, à cet avancement
        /// de la vague ? Le premier rougit au début, le dernier à la fin ; seul, il rougit tout du long.
        public static bool EstRouge(int numero, int effectif, double avancement)
        {
            if (effectif <= 0 || avancement <= 0 || avancement >= 1) return false;
            if (effectif == 1) return true;
            var depart = (1 - PART_DE_ROUGE) * numero / (effectif - 1);
            return avancement >= depart && avancement < depart + PART_DE_ROUGE;
        }

        /* ─── Les loches agitées ────────────────────────────────────────────────────── */

        /// Un frisson d'un pixel, à gauche ou à droite, huit fois par seconde. Chaque loche a
        /// sa phase : la troupe ne tremble pas d'un bloc.
        public static int Frisson(double secondes, double phase)
        {
            var pas = (long)Math.Floor((secondes + phase) * 8);
            return (int)(((pas % 3) + 3) % 3) - 1;
        }

        /* ─── Le fil des lamproies ──────────────────────────────────────────────────── */

        /// L'écart entre deux points du fil, en pixels.
        public const int PAS_DU_FIL = 4;

        /// Les points du fil, de la source vers la lamproie, à cet avancement : le fil
        /// s'allonge pendant la première moitié, puis se retire de la source vers la lamproie
        /// pendant la seconde — le mana arrive chez elle. Au pixel entier.
        public static IReadOnlyList<Pixel> PointsDuFil(Pixel source, Pixel cible, double avancement)
        {
            var dx = cible.X - source.X;
            var dy = cible.Y - source.Y;
            var longueur = Math.Sqrt(dx * (double)dx + dy * (double)dy);
            var nombre = Math.Max(1, (int)Math.Ceiling(longueur / PAS_DU_FIL));
            double debut, fin;
            if (avancement < 0.5) { debut = 0; fin = avancement * 2; }
            else { debut = (avancement - 0.5) * 2; fin = 1; }
            var points = new List<Pixel>();
            for (var i = 0; i <= nombre; i++)
            {
                var t = (double)i / nombre;
                if (t < debut || t > fin) continue;
                points.Add(new Pixel(source.X + (int)Math.Round(dx * t), source.Y + (int)Math.Round(dy * t)));
            }
            return points;
        }

        /* ─── Le mirage des ombres ──────────────────────────────────────────────────── */

        /// Le mirage clignote — jamais de demi-transparence : six fois par seconde au début,
        /// et il s'éteint plus souvent à mesure qu'il se défait.
        public static bool MirageVisible(double avancement)
        {
            if (avancement <= 0 || avancement >= 1) return false;
            var pas = (int)Math.Floor(avancement * DUREE_DU_MIRAGE * 6);
            if (avancement < 0.5) return true;
            if (avancement < 0.8) return pas % 2 == 0;
            return pas % 3 == 0;
        }

        /* ─── Les tribus de l'Aven (2026-12-01) ──────────────────────────────────── */

        /// <summary>
        /// La figure des néonelles : sept étoiles autour du `centre`, qui s'assemblent pendant le
        /// premier tiers (chacune vient de deux fois plus loin), tiennent, puis s'éteignent une à
        /// une. Jamais de demi-teinte : une étoile est là ou pas. Au pixel entier.
        /// </summary>
        public static IReadOnlyList<Pixel> EtoilesDeLaConstellation(Pixel centre, double avancement)
        {
            var etoiles = new List<Pixel>();
            if (avancement <= 0 || avancement >= 1) return etoiles;
            // Une figure fixe, la même à chaque fois : on la reconnaît.
            var figure = new (int X, int Y)[] { (-12, 4), (-6, 8), (0, 5), (5, 10), (11, 6), (8, -2), (-3, -3) };
            var rapprochement = avancement < 1.0 / 3 ? 2 - 3 * avancement : 1.0;
            var allumees = avancement < 2.0 / 3 ? figure.Length : (int)Math.Ceiling(figure.Length * (1 - avancement) * 3);
            for (var i = 0; i < Math.Min(allumees, figure.Length); i++)
                etoiles.Add(new Pixel(centre.X + (int)Math.Round(figure[i].X * rapprochement), centre.Y + (int)Math.Round(figure[i].Y * rapprochement)));
            return etoiles;
        }

        /// <summary>
        /// L'arc du torpillon : un zigzag de foudre de `longueur` pixels vers l'avant, au-dessus
        /// du poisson ; il change de forme quatre fois pendant sa vie — la foudre ne se tient pas
        /// immobile. Un point sur deux pixels.
        /// </summary>
        public static IReadOnlyList<Pixel> PointsDeLArc(Pixel source, int longueur, double avancement)
        {
            var points = new List<Pixel>();
            if (avancement <= 0 || avancement >= 1 || longueur <= 0) return points;
            var tirage = (int)Math.Floor(avancement * 4);
            for (var x = 0; x <= longueur; x += 2)
            {
                var dent = ((x / 4 + tirage) % 3) - 1;
                points.Add(new Pixel(source.X + x, source.Y + 6 + 2 * dent + x / 6));
            }
            return points;
        }

        /// Le bond d'une hachette : un trait vertical qui monte d'elle, de plus en plus haut, puis
        /// s'éteint d'un coup. Trois points, de 3 px en 3 px.
        public static IReadOnlyList<Pixel> PointsDuBond(Pixel source, double avancement)
        {
            var points = new List<Pixel>();
            if (avancement <= 0 || avancement >= 1) return points;
            var hauteur = (int)Math.Round(4 + 12 * avancement);
            for (var i = 0; i < 3; i++) points.Add(new Pixel(source.X, source.Y + hauteur + 3 * i));
            return points;
        }

        /// <summary>
        /// Les tribus des lieux IV à VI (2026-12-01, provisoire) : quand chacune réagit, et la
        /// couleur de son éclat. `SeuilFranchi` : un de ses seuils ; `EspeceConvaincue` : une AUTRE
        /// tribu ralliée ; `DescenteRouverte`, `EauTroublee` : l'état de la mare.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (GenreDEvenement Quand, int Couleur)> ECLATS =
            new Dictionary<string, (GenreDEvenement, int)>
            {
                ["givrin"] = (GenreDEvenement.SeuilFranchi, 0xE8F4FF),
                ["aveugle"] = (GenreDEvenement.DescenteRouverte, 0xBFF0FF),
                ["silure"] = (GenreDEvenement.SeuilFranchi, 0x8FA8C0),
                ["esturgeon"] = (GenreDEvenement.EspeceConvaincue, 0xE8F4FF),
                ["cyprin"] = (GenreDEvenement.SeuilFranchi, 0xFFE070),
                ["salamandre"] = (GenreDEvenement.EspeceConvaincue, 0xFF6A20),
                ["dormeur"] = (GenreDEvenement.EauTroublee, 0xC8A880),
                ["bichir"] = (GenreDEvenement.SeuilFranchi, 0xF0F0E0),
                ["myxine"] = (GenreDEvenement.EspeceConvaincue, 0xF4ECE8),
                ["chimere"] = (GenreDEvenement.SeuilFranchi, 0xE8E0D0),
                ["coelacanthe"] = (GenreDEvenement.SeuilFranchi, 0x7F9C90),
            };

        /// L'éclat : huit points qui s'éloignent du centre, de 3 à 13 px, puis s'éteignent. Au pixel
        /// entier, jamais de demi-teinte.
        public static IReadOnlyList<Pixel> PointsDeLEclat(Pixel centre, double avancement)
        {
            var points = new List<Pixel>();
            if (avancement <= 0 || avancement >= 1) return points;
            var rayon = 3 + 10 * avancement;
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Math.PI / 4;
                points.Add(new Pixel(centre.X + (int)Math.Round(rayon * Math.Cos(angle)), centre.Y + (int)Math.Round(rayon * Math.Sin(angle))));
            }
            return points;
        }

        /* ─── L'entrée du représentant ───────────────────────────────────────────── */

        /// Le numéro de trajet du représentant dans sa bande : hors de ceux de la troupe (au plus
        /// `VueDeScene.POISSONS_MAX_PAR_GROUPE`), il nage son propre chemin.
        public const int NUMERO_DU_REPRESENTANT = 100;

        /// De combien le représentant est encore à gauche de sa place, à cet avancement de son
        /// entrée : de toute la `distance` au début à rien à la fin, en ralentissant à
        /// l'arrivée. Au pixel entier.
        public static int DecalageDEntree(double avancement, int distance)
        {
            if (avancement >= 1 || distance <= 0) return 0;
            var reste = 1 - Math.Max(0, avancement);
            return -(int)Math.Round(distance * reste * reste);
        }

        /// #141 : de combien un poisson qui part est déjà à gauche de sa place : rien au début,
        /// toute la `distance` à la fin, en accélérant. Au pixel entier.
        public static int DecalageDeDepart(double avancement, int distance)
        {
            if (avancement <= 0 || distance <= 0) return 0;
            var a = Math.Min(1, avancement);
            return -(int)Math.Round(distance * a * a);
        }

        /// #141 : l'avancement du retour pour le poisson de ce rang dans la troupe : chacun part
        /// `ECART_DANS_LA_TROUPE` après le précédent et arrive à la fin.
        public static double AvancementDansLaTroupe(double avancement, int rang)
        {
            var retard = Math.Max(0, rang) * ECART_DANS_LA_TROUPE;
            if (retard >= 0.5) retard = 0.5;
            return Math.Max(0, Math.Min(1, (avancement - retard) / (1 - retard)));
        }

        /* ─── Les nids de l'épinoche ────────────────────────────────────────────────── */

        /// Un nid-forteresse d'herbes tressées : un monticule de 2 px de grain, posé sur le
        /// fond de la bande. `numero` le fait un peu différent des autres. Les points ont leur
        /// coin bas-gauche relatif au pied du nid ; la couleur est un rang dans `HERBES_DU_NID`.
        public sealed record PointDeNid(int X, int Y, int Couleur);

        public static readonly IReadOnlyList<int> HERBES_DU_NID = new[] { 0x2F5A35, 0x3FA060, 0x6FA05A, 0x8FE070 };

        public const int LARGEUR_DE_NID = 18;

        public static IReadOnlyList<PointDeNid> PointsDUnNid(int numero)
        {
            // Un dôme : 9 colonnes de 2 px, plus hautes au milieu ; une porte sombre au pied.
            var bases = new[] { 1, 2, 3, 4, 5, 4, 3, 2, 1 };
            var points = new List<PointDeNid>();
            var hauteurs = new int[bases.Length];
            for (var c = 0; c < bases.Length; c++)
            {
                hauteurs[c] = bases[c] + ((numero + c) % 4 == 0 ? 1 : 0);
                for (var r = 0; r < hauteurs[c]; r++)
                {
                    var porte = r <= 1 && c >= 3 && c <= 5 && !(r == 1 && c != 4);
                    var couleur = porte ? 0 : 1 + ((c + r + numero) % 3);
                    points.Add(new PointDeNid(2 * c, 2 * r, couleur));
                }
            }
            // Une épine de verre rouge plantée au sommet : la Garde. Couleur −1 : l'accent de
            // l'épinoche, pas une herbe.
            var sommet = 3 + numero % 3;
            points.Add(new PointDeNid(2 * sommet, 2 * hauteurs[sommet], -1));
            return points;
        }

        /// Le pied du `numero`-ième nid dans la bande : répartis sur le fond, sans se toucher.
        /// Sur la corniche de la bande de l'épinoche (le puits, 2026-11-25) : une case par seuil.
        public static int XDuNid(int numero, Corniche corniche) =>
            Puits.XSurLaCorniche(corniche, numero, IdlePond.Noyau.Constantes.SEUILS_DE_JALON.Count, LARGEUR_DE_NID, 17);

        /* ─── Les lamproies aux parois ─────────────────────────────────────────────── */

        /// Une lamproie accrochée à la paroi : contre le bord gauche ou droit de la bande, la
        /// bouche vers la paroi, qui ne fait que monter et descendre d'un pixel.
        public static bool AccrocheeAGauche(int numero) => numero % 2 == 0;

        /// L'oscillation verticale d'une lamproie accrochée : un pixel, lentement.
        public static int Respiration(double secondes, double phase) =>
            Math.Sin((secondes + phase) * Math.PI * 0.8) >= 0 ? 0 : -1;
    }

    /// <summary>
    /// Les réactions en cours : reçoit les événements de jeu, rend celles qui sont encore
    /// actives à un instant donné. L'instant est celui de la scène (pas l'horloge de la
    /// partie) : une réaction n'existe que pour l'œil.
    /// </summary>
    public sealed class ReactionsDesTribus
    {
        readonly List<Reaction> enCours = new List<Reaction>();
        readonly Dictionary<string, double> dernierFil = new Dictionary<string, double>();

        public IReadOnlyList<Reaction> EnCours => enCours;

        /// #141 : en mouvement réduit, la tribu disparaît et reparaît sans traverser la bande.
        public Func<bool> MouvementReduit { get; set; }

        /// Ce seuil de niveau change-t-il le dessin de la tribu ? Dans la boucle, cela dépend de la partie.
        public Func<string, int, bool> ChangeDeStade { get; set; } = StadesDesTribus.EstUnSeuilDeStade;

        /// `presentes` : les tribus convaincues dans cette vie (celles qu'on voit nager).
        public void Recevoir(IEnumerable<EvenementDeJeu> evenements, double instant, ICollection<string> presentes)
        {
            foreach (var e in evenements)
            {
                switch (e.Genre)
                {
                    case GenreDEvenement.Renaissance:
                        enCours.Clear();
                        dernierFil.Clear();
                        break;
                    case GenreDEvenement.SeuilFranchi when e.Sujet == Tribus.VAIRON:
                        enCours.RemoveAll(r => r.Genre == GenreDeReaction.VagueRouge);
                        enCours.Add(new Reaction(GenreDeReaction.VagueRouge, Tribus.VAIRON, instant));
                        break;
                    case GenreDEvenement.SeuilFranchi when e.Sujet == Tribus.NEONELLE:
                        Remplacer(GenreDeReaction.Constellation, Tribus.NEONELLE, instant);
                        break;
                    case GenreDEvenement.SeuilFranchi when e.Sujet == Tribus.TORPILLON:
                        Remplacer(GenreDeReaction.Arc, Tribus.TORPILLON, instant);
                        break;
                    case GenreDEvenement.DescenteRouverte when presentes.Contains(Tribus.HACHETTE):
                        Remplacer(GenreDeReaction.Bond, Tribus.HACHETTE, instant);
                        break;
                    case GenreDEvenement.ExpeditionPartie when e.Sujet != null && !(MouvementReduit?.Invoke() ?? false):
                        enCours.RemoveAll(r => (r.Genre == GenreDeReaction.Depart || r.Genre == GenreDeReaction.Retour) && r.Source == e.Sujet);
                        enCours.Add(new Reaction(GenreDeReaction.Depart, e.Sujet, instant));
                        break;
                    case GenreDEvenement.ExpeditionRevenue when e.Sujet != null && !(MouvementReduit?.Invoke() ?? false):
                        enCours.RemoveAll(r => (r.Genre == GenreDeReaction.Depart || r.Genre == GenreDeReaction.Retour) && r.Source == e.Sujet);
                        enCours.Add(new Reaction(GenreDeReaction.Retour, e.Sujet, instant));
                        break;
                    case GenreDEvenement.EspeceConvaincue:
                        enCours.Add(new Reaction(GenreDeReaction.Entree, e.Sujet, instant));
                        enCours.Add(new Reaction(GenreDeReaction.Procession, e.Sujet, instant));
                        if (e.Sujet != Tribus.OMBRE && presentes.Contains(Tribus.OMBRE))
                            enCours.Add(new Reaction(GenreDeReaction.Mirage, e.Sujet, instant));
                        if (e.Sujet != Tribus.ARCHER && presentes.Contains(Tribus.ARCHER))
                            enCours.Add(new Reaction(GenreDeReaction.Trait, e.Sujet, instant));
                        break;
                }
                // La mue : une seule par tribu, même si un achat groupé franchit deux stades d'un
                // coup. En mouvement réduit, le dessin change sans elle.
                if (e.Sujet != null && presentes.Contains(e.Sujet)
                    && (e.Genre == GenreDEvenement.SeuilFranchi && ChangeDeStade(e.Sujet, (int)e.Valeur)
                        || e.Genre == GenreDEvenement.TribuEvoluee && StadesDesTribus.TRIBUS_DESSINEES.Contains(e.Sujet)) && !(MouvementReduit?.Invoke() ?? false))
                {
                    enCours.RemoveAll(r => r.Genre == GenreDeReaction.Mue && r.Source == e.Sujet);
                    enCours.Add(new Reaction(GenreDeReaction.Mue, e.Sujet, instant));
                }
                foreach (var eclat in Tribus.ECLATS)
                {
                    if (!presentes.Contains(eclat.Key) || e.Genre != eclat.Value.Quand) continue;
                    if (e.Genre == GenreDEvenement.SeuilFranchi && e.Sujet != eclat.Key) continue;
                    if (e.Genre == GenreDEvenement.EspeceConvaincue && e.Sujet == eclat.Key) continue;
                    enCours.RemoveAll(r => r.Genre == GenreDeReaction.Eclat && r.Source == eclat.Key);
                    enCours.Add(new Reaction(GenreDeReaction.Eclat, eclat.Key, instant));
                }
                if ((e.Genre == GenreDEvenement.CransMontes || e.Genre == GenreDEvenement.SeuilFranchi)
                    && e.Sujet != null && e.Sujet != Tribus.LAMPROIE && presentes.Contains(Tribus.LAMPROIE)
                    && (!dernierFil.TryGetValue(e.Sujet, out var avant) || instant - avant >= Tribus.ECART_ENTRE_DEUX_FILS))
                {
                    dernierFil[e.Sujet] = instant;
                    enCours.Add(new Reaction(GenreDeReaction.FilDeMana, e.Sujet, instant));
                }
            }
        }

        /// Une seule réaction de ce genre à la fois : la nouvelle reprend du début.
        void Remplacer(GenreDeReaction genre, string source, double instant)
        {
            enCours.RemoveAll(r => r.Genre == genre);
            enCours.Add(new Reaction(genre, source, instant));
        }

        /// Oublie les réactions finies ; rend vrai s'il en reste.
        public bool Avancer(double instant)
        {
            enCours.RemoveAll(r => r.EstFinie(instant));
            return enCours.Count > 0;
        }

        /// L'entrée en cours du représentant de cette tribu, ou null.
        public Reaction EntreeDe(string espece, double instant) =>
            enCours.FirstOrDefault(r => r.Genre == GenreDeReaction.Entree && r.Source == espece && !r.EstFinie(instant));

        /// #141 : le départ ou le retour en cours de cette tribu, ou null.
        public Reaction DepartDe(string espece, double instant) =>
            enCours.FirstOrDefault(r => r.Genre == GenreDeReaction.Depart && r.Source == espece && !r.EstFinie(instant));

        public Reaction RetourDe(string espece, double instant) =>
            enCours.FirstOrDefault(r => r.Genre == GenreDeReaction.Retour && r.Source == espece && !r.EstFinie(instant));

        /// La mue en cours de cette tribu, ou null.
        public Reaction MueDe(string espece, double instant) =>
            enCours.FirstOrDefault(r => r.Genre == GenreDeReaction.Mue && r.Source == espece && !r.EstFinie(instant));

        public Reaction VagueEnCours(double instant) =>
            enCours.FirstOrDefault(r => r.Genre == GenreDeReaction.VagueRouge && !r.EstFinie(instant));
    }
}
