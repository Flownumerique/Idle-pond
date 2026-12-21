using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// #162 — les quatre améliorations de la Noue, mesurées (2026-12-12). Une MESURE, pas une
    /// garde : `Explicit`, elle ne tourne qu'à la demande et écrit `Logs/mesures/noue.md`.
    ///
    /// Ce qu'elle compare, sans toucher ni aux constantes ni au noyau :
    /// - cinq façons d'acheter les quatre améliorations de la Noue (aucune, opportuniste,
    ///   production d'abord, creusement d'abord, toutes dès que payables) ;
    /// - quatre ratios de prix d'un rang au suivant (×2, ×3, ×4, et ×6 du registre). Le prix est
    ///   payé par la politique (`Politique.AcheterUnBonusSelon`), le registre n'est pas modifié ;
    /// - deux fonds : la Noue seule (rien d'autre au mana), ou les techniques et les
    ///   améliorations des autres lieux prises aussi, au registre, dès qu'elles coûtent 10 % du mana.
    ///
    /// Le refuge est aménagé dès qu'il est proposé (comme au Finding 15), pour mesurer aussi la
    /// première vie qui recommence au refuge.
    ///
    /// Ce qui est compté, vie par vie : le temps jusqu'au Gour, la durée de la vie, les rangs de
    /// la Noue tenus, le mana qu'ils ont coûté, et ce qu'ils ont rapporté — le mana économisé sur
    /// les creux, les conviction et les niveaux de la Noue, et le mana produit en plus par
    /// l'herbier. Et, rang par rang, ce que chaque achat pouvait encore rapporter au moment où il
    /// a été fait.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDeLaNoueTests
    {
        const int CYCLES = 8;
        const long GRAINE = 7;
        const double PART_OPPORTUNISTE = 0.1;

        static readonly double[] RATIOS = { 2, 3, 4, 6 };

        static readonly Assise NOUE = Assises.ParId("noue");
        static readonly IReadOnlyList<Espece> TRIBUS_DE_LA_NOUE = Especes.DeLAssise("noue");
        static readonly IReadOnlyList<Bonus> BONUS_DE_LA_NOUE = RegistreDesBonus.Tous.Where(b => b.Assise == "noue").ToList();
        static readonly IReadOnlyList<Bonus> AUTRES_BONUS =
            RegistreDesBonus.Tous.Where(b => b.Assise != "noue" && b.Genre != GenreDeBonus.Verbe).ToList();

        enum Facon { Aucune, Opportuniste, ProductionDAbord, CreusementDAbord, Toutes }

        /// Le catalogue : celui du registre (deux remises de coût, une production composée, une
        /// remise de niveau), ou le candidat « production seule » de la revue du 2026-12-12 (§1) :
        /// chaque rang ajoute `part` au facteur de production des tribus de la Noue,
        /// `L = 1 + Σ part × rang`, sans remise d'aucune sorte.
        enum Catalogue { Registre, ProductionSeule }

        static readonly IReadOnlyDictionary<string, double> PARTS_CANDIDATES = new Dictionary<string, double>
        {
            ["noue-vase"] = 0.10, ["noue-herbier"] = 0.15, ["noue-racines"] = 0.20, ["noue-eau-calme"] = 0.10,
        };

        static readonly (Facon Facon, string Nom)[] FACONS =
        {
            (Facon.Aucune, "aucune"),
            (Facon.Opportuniste, "opportuniste (≤ 10 % du mana)"),
            (Facon.ProductionDAbord, "production d'abord"),
            (Facon.CreusementDAbord, "creusement d'abord"),
            (Facon.Toutes, "toutes dès que payables"),
        };

        static string F(double x, int d = 2) => x.ToString("F" + d, CultureInfo.InvariantCulture);
        static string H(double secondes) => F(secondes / 3600);
        static string E(double x) => x == 0 ? "0" : x.ToString("0.0e0", CultureInfo.InvariantCulture);

        /* ─── Les prix, au ratio de la mesure ─────────────────────────────────────── */

        /// Le prix du premier rang, comme `Economie.CoutDeBonus` : le sien s'il en a un (pilote de
        /// la Noue, #162), sinon le coût de base de son palier d'ancrage.
        static Decimal PremierRang(Bonus bonus) =>
            bonus.PrixDuPremierRang.HasValue
                ? new Decimal(bonus.PrixDuPremierRang.Value)
                : Economie.CoutBaseDuPalier(bonus.PalierDePrix).Mul(Constantes.COUT_DE_BONUS_RELATIF);

        static Decimal Prix(EtatJeu etat, Bonus bonus, double ratio) =>
            PremierRang(bonus).Mul(Decimal.Pow(ratio, Economie.RangDeBonus(etat, bonus.Id)));

        static bool Achetable(EtatJeu etat, Bonus bonus) =>
            Economie.BonusOuvert(etat, bonus) && !Economie.BonusAuMaximum(etat, bonus);

        /// Un rang de plus, payé au prix de la mesure. Le même geste que `Reducteur.AcheterUnBonus`,
        /// sauf le prix : la mesure ne touche pas au registre.
        static EtatJeu Acheter(EtatJeu etat, Bonus bonus, Decimal prix)
        {
            var rangs = new Dictionary<string, int>();
            foreach (var autre in RegistreDesBonus.Tous)
            {
                var rang = Economie.RangDeBonus(etat, autre.Id) + (autre.Id == bonus.Id ? 1 : 0);
                if (rang > 0) rangs[autre.Id] = rang;
            }
            return etat with { Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(prix), Bonus = rangs } };
        }

        /// Le moins cher des `candidats` qui coûte au plus `part` du mana, ou null.
        static (Bonus Bonus, Decimal Prix)? LeMoinsCher(EtatJeu etat, IEnumerable<Bonus> candidats, double part, Func<Bonus, Decimal> prix)
        {
            var plafond = etat.Cycle.ManaCourant.Mul(part);
            (Bonus, Decimal)? choisi = null;
            foreach (var bonus in candidats)
            {
                if (!Achetable(etat, bonus)) continue;
                var cout = prix(bonus);
                if (cout.Gt(plafond)) continue;
                if (choisi == null || cout.Lt(choisi.Value.Item2)) choisi = (bonus, cout);
            }
            return choisi;
        }

        /// <summary>
        /// L'état propre à une partie de la mesure. Pour le catalogue candidat, ses rangs ne vivent
        /// pas dans `EtatCycle.Bonus` (les identifiants y porteraient leurs remises du registre) mais
        /// ici, remis à zéro à chaque renaissance ; et sa production se crédite au relevé : le
        /// surplus `(L − 1) × production de la Noue × durée écoulée`, borné à la contenance.
        ///
        /// Limites, dites : ce surplus n'entre pas dans le pic de production (donc pas dans le
        /// Souffle), et le simulateur ne le voit pas quand il estime le gain d'un niveau de la Noue.
        /// À la minute près (le pas du simulateur), c'est la même production.
        /// </summary>
        sealed class Course
        {
            public Catalogue Catalogue;
            public readonly Dictionary<string, int> Rangs = new Dictionary<string, int>();
            public int Vie = -1;
            public double DernierCredit;
            public readonly Dictionary<int, double> Credite = new Dictionary<int, double>();
            public readonly Dictionary<int, List<(string Bonus, int Rang, double Instant, double Prix, double Remboursement)>> Achats =
                new Dictionary<int, List<(string, int, double, double, double)>>();

            public int Rang(EtatJeu etat, string id) =>
                Catalogue == Catalogue.Registre ? Economie.RangDeBonus(etat, id) : Rangs.TryGetValue(id, out var r) ? r : 0;

            public double FacteurCandidat() => 1 + Rangs.Sum(kv => PARTS_CANDIDATES[kv.Key] * kv.Value);
        }

        static bool Achetable(EtatJeu etat, Bonus bonus, Course course) =>
            Economie.BonusOuvert(etat, bonus) && course.Rang(etat, bonus.Id) < bonus.RangMax;

        static Decimal Prix(Course course, EtatJeu etat, Bonus bonus, double ratio) =>
            PremierRang(bonus).Mul(Decimal.Pow(ratio, course.Rang(etat, bonus.Id)));

        static Func<EtatJeu, EtatJeu> Acheteur(Course course, Facon facon, double ratio, bool avecLeReste)
        {
            return etat =>
            {
                if (course.Catalogue == Catalogue.ProductionSeule)
                {
                    var vie = etat.Permanent.NombreDeRenaissances;
                    if (vie != course.Vie)
                    {
                        course.Vie = vie;
                        course.Rangs.Clear();
                        course.DernierCredit = etat.Cycle.DureeSecondes;
                    }
                    var dt = etat.Cycle.DureeSecondes - course.DernierCredit;
                    course.DernierCredit = etat.Cycle.DureeSecondes;
                    var facteur = course.FacteurCandidat();
                    if (dt > 0 && facteur > 1)
                    {
                        var plafond = Economie.Contenance(etat);
                        var mana = etat.Cycle.ManaCourant.Add(new Decimal(ProductionDeLaNoue(etat) * (facteur - 1) * dt));
                        if (mana.Gt(plafond)) mana = plafond;
                        var gagne = mana.Sub(etat.Cycle.ManaCourant).ToNumber();
                        if (gagne > 0)
                        {
                            Ajouter(course.Credite, vie, gagne);
                            return etat with { Cycle = etat.Cycle with { ManaCourant = mana } };
                        }
                    }
                }

                (Bonus Bonus, Decimal Prix)? choix = null;
                Func<Bonus, Decimal> prixNoue = b => Prix(course, etat, b, ratio);
                (Bonus, Decimal)? Prioritaire(string id)
                {
                    var bonus = RegistreDesBonus.ParId(id);
                    if (!Achetable(etat, bonus, course)) return null;
                    var prix = prixNoue(bonus);
                    return prix.Lte(etat.Cycle.ManaCourant) ? (bonus, prix) : ((Bonus, Decimal)?)null;
                }
                (Bonus, Decimal)? LeMoinsCherDeLaNoue(double part) =>
                    LeMoinsCher(etat, BONUS_DE_LA_NOUE.Where(b => Achetable(etat, b, course)), part, prixNoue);
                switch (facon)
                {
                    case Facon.Opportuniste:
                        choix = LeMoinsCherDeLaNoue(PART_OPPORTUNISTE);
                        break;
                    case Facon.ProductionDAbord:
                        choix = Prioritaire("noue-herbier") ?? LeMoinsCherDeLaNoue(PART_OPPORTUNISTE);
                        break;
                    case Facon.CreusementDAbord:
                        choix = Prioritaire("noue-vase") ?? LeMoinsCherDeLaNoue(PART_OPPORTUNISTE);
                        break;
                    case Facon.Toutes:
                        choix = LeMoinsCherDeLaNoue(1);
                        break;
                }
                if (choix != null && course.Catalogue == Catalogue.ProductionSeule)
                {
                    var (bonus, prix) = choix.Value;
                    var vie = etat.Permanent.NombreDeRenaissances;
                    var plus = ProductionDeLaNoue(etat) * PARTS_CANDIDATES[bonus.Id];
                    if (!course.Achats.TryGetValue(vie, out var liste)) course.Achats[vie] = liste = new List<(string, int, double, double, double)>();
                    liste.Add((bonus.Id, course.Rang(etat, bonus.Id) + 1, etat.Cycle.DureeSecondes, prix.ToNumber(),
                        plus > 0 ? prix.ToNumber() / plus : double.PositiveInfinity));
                    course.Rangs[bonus.Id] = course.Rang(etat, bonus.Id) + 1;
                    return etat with { Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(prix) } };
                }
                if (choix == null && avecLeReste)
                    choix = LeMoinsCher(etat, AUTRES_BONUS, PART_OPPORTUNISTE, b => Economie.CoutDeBonus(etat, b));
                return choix == null ? etat : Acheter(etat, choix.Value.Bonus, choix.Value.Prix);
            };
        }

        /* ─── Ce que la Noue rend ─────────────────────────────────────────────────── */

        static double Gain(double facteurDeReduction) => 1 / facteurDeReduction - 1;

        static double ProductionDeLaNoue(EtatJeu etat) =>
            TRIBUS_DE_LA_NOUE.Sum(t => Economie.ProductionDeLEspece(etat, t).ToNumber());

        /// Ce que le rang suivant de `bonus` peut encore rapporter dans cette vie, au moment de
        /// l'achat : la remise sur ce qui reste à payer dans la Noue (creux, conviction), ou, pour
        /// l'herbier, le temps de remboursement (en secondes) au débit du moment. Null pour l'eau
        /// calme, dont l'usage futur (les niveaux) ne se connaît qu'après coup.
        static (double? Potentiel, double? Remboursement) Perspective(EtatJeu etat, Bonus bonus, double prix)
        {
            switch (bonus.Id)
            {
                case "noue-vase":
                {
                    double reste = 0;
                    for (var k = etat.Cycle.PaliersOuverts; k < NOUE.IndexPremierPalier + NOUE.NombreDePaliers; k += 1)
                        reste += Economie.CoutDeDescente(etat, k).ToNumber();
                    return (reste * bonus.Part, null);
                }
                case "noue-racines":
                {
                    double reste = 0;
                    foreach (var tribu in TRIBUS_DE_LA_NOUE)
                        if (!(etat.Cycle.Especes.TryGetValue(tribu.Id, out var e) && e.Debloquee))
                            reste += Economie.CoutDeDeblocage(etat, tribu).ToNumber();
                    return (reste * bonus.Part, null);
                }
                case "noue-herbier":
                {
                    var plus = ProductionDeLaNoue(etat) * bonus.Part;
                    return (null, plus > 0 ? prix / plus : double.PositiveInfinity);
                }
                default:
                    return (null, null);
            }
        }

        sealed class Rang
        {
            public string Bonus;
            public int Numero;
            public double Instant;
            public double Prix;
            public bool ApresLeGour;
            public double? Potentiel;
            public double? Remboursement;
        }

        sealed class Vie
        {
            public int Index;
            public bool RefugeAuDepart;
            public double? Gour;
            public double? NoueCreusee;
            public double Duree;
            public int RangsAuGour;
            public int RangsALaFin;
            public double Depense;
            public readonly Dictionary<string, double> DepenseParBonus = new Dictionary<string, double>();
            public readonly Dictionary<string, double> RapportParBonus = new Dictionary<string, double>();
            public double PartDeLaNoueAuGour;
            public double PartDeLaNoueALaFin;
            public double Pic;
            public double AuPlafond;
            public readonly List<Rang> Rangs = new List<Rang>();
            public double Rapport => RapportParBonus.Values.Sum();
        }


        static double PartDeLaNoue(EtatJeu etat)
        {
            var total = Economie.ProductionTotaleParSeconde(etat).ToNumber();
            return total > 0 ? ProductionDeLaNoue(etat) / total : 0;
        }

        static void Ajouter<T>(Dictionary<T, double> d, T clef, double valeur) =>
            d[clef] = (d.TryGetValue(clef, out var deja) ? deja : 0) + valeur;

        /// Une partie, observée pas à pas. Entre deux observations, ce qui a été acheté se lit en
        /// différence ; son prix se calcule sur l'état d'avant (`avant`), qui est celui où le
        /// joueur l'a payé, aux facteurs près d'un bonus pris dans le même relevé.
        static List<Vie> Jouer(Catalogue catalogue, Facon facon, double ratio, bool avecLeReste)
        {
            var course = new Course { Catalogue = catalogue };
            int RangsDeLaNoue(EtatJeu etat) => BONUS_DE_LA_NOUE.Sum(b => course.Rang(etat, b.Id));
            var vies = new List<Vie>();
            Vie vie = null;
            EtatJeu avant = null;
            var refuge = Amenagements.ParId(Amenagements.REFUGE);

            void Observer(EtatJeu e)
            {
                var index = e.Permanent.NombreDeRenaissances;
                if (vie == null || vie.Index != index)
                {
                    if (vie != null && avant != null)
                    {
                        vie.Duree = avant.Cycle.DureeSecondes;
                        vie.RangsALaFin = RangsDeLaNoue(avant);
                        vie.PartDeLaNoueALaFin = PartDeLaNoue(avant);
                        vie.Pic = avant.Cycle.ProductionPicParSeconde.ToNumber();
                    }
                    vie = new Vie { Index = index, RefugeAuDepart = Refuges.EstRealise(e, refuge.Id) };
                    vies.Add(vie);
                    avant = e;
                    return;
                }

                var dt = e.Cycle.DureeSecondes - avant.Cycle.DureeSecondes;

                // Les rangs pris depuis l'observation précédente.
                foreach (var bonus in BONUS_DE_LA_NOUE)
                {
                    var de = Economie.RangDeBonus(avant, bonus.Id);
                    var a = Economie.RangDeBonus(e, bonus.Id);
                    for (var r = de; r < a; r += 1)
                    {
                        var prix = PremierRang(bonus)
                            .Mul(Decimal.Pow(ratio, r)).ToNumber();
                        var (potentiel, remboursement) = Perspective(avant, bonus, prix);
                        vie.Rangs.Add(new Rang
                        {
                            Bonus = bonus.Id, Numero = r + 1, Instant = e.Cycle.DureeSecondes, Prix = prix,
                            ApresLeGour = vie.Gour != null, Potentiel = potentiel, Remboursement = remboursement,
                        });
                        vie.Depense += prix;
                        Ajouter(vie.DepenseParBonus, bonus.Id, prix);
                    }
                }

                // Ce que les remises de la Noue ont épargné sur ce qui vient d'être payé.
                var gainCreuser = Gain(Economie.FacteurDeBonus(e, TermeDeFormule.CoutCreuser, "noue"));
                for (var k = avant.Cycle.PaliersOuverts; k < e.Cycle.PaliersOuverts; k += 1)
                    if (k < NOUE.IndexPremierPalier + NOUE.NombreDePaliers)
                        Ajouter(vie.RapportParBonus, "noue-vase", Economie.CoutDeDescente(e, k).ToNumber() * gainCreuser);
                var gainConviction = Gain(Economie.FacteurDeBonus(e, TermeDeFormule.CoutDeblocage, "noue"));
                var gainNiveau = Gain(Economie.FacteurDeBonus(e, TermeDeFormule.CoutNiveau, "noue"));
                foreach (var tribu in TRIBUS_DE_LA_NOUE)
                {
                    avant.Cycle.Especes.TryGetValue(tribu.Id, out var t0);
                    e.Cycle.Especes.TryGetValue(tribu.Id, out var t1);
                    if (t1 == null) continue;
                    if (t1.Debloquee && !(t0?.Debloquee ?? false))
                        Ajouter(vie.RapportParBonus, "noue-racines", Economie.CoutDeDeblocage(e, tribu).ToNumber() * gainConviction);
                    if (gainNiveau > 0)
                        for (var n = Math.Max(1, t0?.Niveau ?? 0); n < t1.Niveau; n += 1)
                            Ajouter(vie.RapportParBonus, "noue-eau-calme", Economie.CoutDeNiveau(e, tribu, n).ToNumber() * gainNiveau);
                }

                // Ce que l'herbier a fait produire de plus pendant le pas — compté seulement si le
                // mana n'a pas touché la contenance : au plafond, le surplus est perdu.
                var auPlafond = e.Cycle.ManaCourant.Gte(Economie.Contenance(e).Mul(0.999));
                if (dt > 0 && auPlafond) vie.AuPlafond += dt;
                if (dt > 0 && !auPlafond)
                {
                    var facteur = Economie.FacteurDeBonus(avant, TermeDeFormule.MultiplicateurDeLieu, "noue");
                    if (facteur > 1)
                        Ajouter(vie.RapportParBonus, "noue-herbier", ProductionDeLaNoue(avant) * (1 - 1 / facteur) * dt);
                }

                if (vie.NoueCreusee == null && e.Cycle.PaliersOuverts >= NOUE.IndexPremierPalier + NOUE.NombreDePaliers)
                    vie.NoueCreusee = e.Cycle.DureeSecondes;
                if (vie.Gour == null && e.Cycle.PaliersOuverts > NOUE.IndexPremierPalier + NOUE.NombreDePaliers)
                {
                    vie.Gour = e.Cycle.DureeSecondes;
                    vie.RangsAuGour = RangsDeLaNoue(e);
                    vie.PartDeLaNoueAuGour = PartDeLaNoue(e);
                }
                avant = e;
            }

            var politique = POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
                AcheterUnBonusSelon = facon == Facon.Aucune && !avecLeReste ? null : Acheteur(course, facon, ratio, avecLeReste),
            };
            var resultat = Simuler(CYCLES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null, $"{facon} ×{ratio} : une vie ne converge pas");
            // Le catalogue candidat : ses achats et son surplus, tenus par la course.
            foreach (var v in vies)
            {
                if (course.Credite.TryGetValue(v.Index, out var credite)) v.RapportParBonus["production"] = credite;
                if (!course.Achats.TryGetValue(v.Index, out var achats)) continue;
                foreach (var (bonus, rang, instant, prix, remboursement) in achats)
                {
                    v.Rangs.Add(new Rang { Bonus = bonus, Numero = rang, Instant = instant, Prix = prix, Remboursement = remboursement,
                        ApresLeGour = v.Gour is double g && instant >= g });
                    v.Depense += prix;
                    Ajouter(v.DepenseParBonus, bonus, prix);
                }
            }
            return vies.Where(v => v.Index < CYCLES).ToList();
        }

        /// <summary>
        /// Le prix qu'un rang devrait coûter pour se rembourser en `T` (revue du 2026-12-12, §3 de
        /// la fiche : « coût candidat = delta de débit × durée d'amortissement cible »), lu sur la
        /// partie de référence sans aucun achat, au moment où chaque amélioration s'ouvre, à
        /// l'arrivée au Gour et en fin de vie. Le delta est celui du catalogue candidat : un rang
        /// ajoute `part` × la production des tribus de la Noue.
        /// </summary>
        static string Amortissements()
        {
            var moments = new List<(int Vie, string Quand, double Instant, double ProductionNoue, double Totale, double CreuxSuivant)>();
            var ouverts = new HashSet<(int, string)>();
            var gour = new HashSet<int>();
            EtatJeu dernier = null;
            void Observer(EtatJeu e)
            {
                var vie = e.Permanent.NombreDeRenaissances;
                if (dernier != null && dernier.Permanent.NombreDeRenaissances != vie)
                    Noter(dernier, dernier.Permanent.NombreDeRenaissances, "fin de vie");
                dernier = e;
                foreach (var b in BONUS_DE_LA_NOUE)
                    if (Economie.BonusOuvert(e, b) && ouverts.Add((vie, b.Id)))
                        Noter(e, vie, $"ouverture de {b.Id}");
                if (e.Cycle.PaliersOuverts > NOUE.IndexPremierPalier + NOUE.NombreDePaliers && gour.Add(vie))
                    Noter(e, vie, "arrivée au Gour");
            }
            void Noter(EtatJeu e, int vie, string quand) =>
                moments.Add((vie, quand, e.Cycle.DureeSecondes, ProductionDeLaNoue(e),
                    Economie.ProductionTotaleParSeconde(e).ToNumber(),
                    Economie.CoutDeDescente(e, e.Cycle.PaliersOuverts).ToNumber()));

            var politique = POLITIQUE_PAR_DEFAUT with { PartDuManaPourAmenager = 1, EpargnerPourAmenager = true };
            Simuler(CYCLES, politique, GRAINE, Observer);

            var t = new StringBuilder();
            t.AppendLine("## Prix par amortissement (catalogue candidat, partie de référence sans achat)");
            t.AppendLine();
            t.AppendLine("Pour un rang de +10 % (vase, eau calme) : prix qui se rembourse en 60 s / 5 min = production de la Noue × 0,10 × 60 / 300. " +
                         "Pour l'herbier (+15 %) et les racines (+20 %), ×1,5 et ×2. À comparer au prix du rang 1 du registre : " +
                         string.Join(", ", BONUS_DE_LA_NOUE.Select(b => $"{b.Id} {E(PremierRang(b).ToNumber())}")) + ".");
            t.AppendLine();
            t.AppendLine("| Vie | Moment | À (h) | Production de la Noue (/s) | Production totale (/s) | Part de la Noue | Rang +10 % en 60 s | Rang +10 % en 5 min | Creux suivant |");
            t.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var m in moments.Where(m => m.Vie < 3 || m.Vie == 7))
                t.AppendLine($"| {m.Vie + 1} | {m.Quand} | {H(m.Instant)} | {E(m.ProductionNoue)} | {E(m.Totale)} | " +
                             $"{F(m.Totale > 0 ? m.ProductionNoue / m.Totale * 100 : 0, 1)} % | {E(m.ProductionNoue * 0.1 * 60)} | {E(m.ProductionNoue * 0.1 * 300)} | {E(m.CreuxSuivant)} |");
            return t.ToString();
        }

        [Test]
        public void Le_prix_au_ratio_six_est_celui_du_registre()
        {
            var etat = Reducteur.EtatInitial(GRAINE, Constantes.NOMBRE_DE_PALIERS);
            foreach (var bonus in BONUS_DE_LA_NOUE)
                Assert.That(Prix(etat, bonus, bonus.RatioDePrix ?? Constantes.RATIO_COUT_DE_BONUS).ToNumber(),
                    Is.EqualTo(Economie.CoutDeBonus(etat, bonus).ToNumber()).Within(1e-9).Percent, bonus.Id);
        }

        [Test]
        public void Mesurer_les_ameliorations_de_la_Noue()
        {
            var texte = new StringBuilder();
            texte.AppendLine($"# La Noue — ses quatre améliorations, mesurées (#162)");
            texte.AppendLine();
            texte.AppendLine($"{CYCLES} vies, graine {GRAINE}, contenu complet, joueur continu sans toucher (simulateur de référence), " +
                             "refuge aménagé dès sa proposition. Prix d'un rang = coût de base du palier d'ancrage × ratio^rang. " +
                             "« Rapporté » = mana épargné par les remises de la Noue + mana produit en plus (herbier, ou surplus du catalogue candidat), " +
                             "compté seulement quand le mana n'est pas à la contenance (au plafond, un surplus est perdu). « Au plafond » : part de la vie où le mana est à la contenance.");
            texte.AppendLine();
            texte.AppendLine("Prix des rangs, par ratio :");
            texte.AppendLine();
            texte.AppendLine("| Amélioration | Rangs | Ancre | " + string.Join(" | ", RATIOS.Select(r => $"×{F(r, 0)} : rang 1 → dernier"))+ " | Somme au ×6 |");
            texte.AppendLine("|---|---|---|" + string.Concat(RATIOS.Select(_ => "---|")) + "---|");
            foreach (var b in BONUS_DE_LA_NOUE)
            {
                var base0 = PremierRang(b).ToNumber();
                var somme6 = Enumerable.Range(0, b.RangMax).Sum(r => base0 * Math.Pow(6, r));
                texte.AppendLine($"| {b.Id} | {b.RangMax} | creux {b.PalierDePrix} | " +
                                 string.Join(" | ", RATIOS.Select(r => $"{E(base0)} → {E(base0 * Math.Pow(r, b.RangMax - 1))}")) +
                                 $" | {E(somme6)} |");
            }
            texte.AppendLine();

            var resume = new StringBuilder();
            resume.AppendLine("## Vie par vie");
            resume.AppendLine();
            resume.AppendLine("| Catalogue | Fond | Ratio | Façon | Vie | Refuge au départ | Noue creusée (h) | Gour (h) | Durée (h) | Au plafond | Rangs au Gour / fin (sur 18) | Dépensé | Rapporté | Rapport / dépense | Part de la Noue dans la production : au Gour / fin |");
            resume.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");

            var detail = new StringBuilder();
            detail.AppendLine("## Rang par rang — « toutes dès que payables », Noue seule, vie 1 et première vie au refuge");
            detail.AppendLine();
            detail.AppendLine("Potentiel : ce que le rang pouvait encore épargner dans la Noue au moment de l'achat (creux et conviction restants). " +
                              "Remboursement : pour l'herbier, prix / production ajoutée au débit du moment.");
            detail.AppendLine();
            detail.AppendLine("| Catalogue | Ratio | Vie | Amélioration | Rang | Acheté à (h) | Après le Gour | Prix | Potentiel / prix | Remboursement (h) |");
            detail.AppendLine("|---|---|---|---|---|---|---|---|---|---|");

            var parBonus = new StringBuilder();
            parBonus.AppendLine("## Par amélioration — dépensé et rapporté dans la vie, « toutes dès que payables », catalogue du registre");
            parBonus.AppendLine();
            parBonus.AppendLine("| Fond | Ratio | Vie | Amélioration | Rangs | Dépensé | Rapporté | Rapport / dépense |");
            parBonus.AppendLine("|---|---|---|---|---|---|---|---|");

            foreach (var catalogue in new[] { Catalogue.Registre, Catalogue.ProductionSeule })
            foreach (var avecLeReste in new[] { false, true })
            {
                var nomDuCatalogue = catalogue == Catalogue.Registre ? "registre" : "production seule";
                var fond = avecLeReste ? "avec le reste à 10 %" : "Noue seule";
                foreach (var ratio in RATIOS)
                foreach (var (facon, nom) in FACONS)
                {
                    if (facon == Facon.Aucune && (ratio != RATIOS[0] || catalogue != Catalogue.Registre)) continue;
                    if (catalogue == Catalogue.ProductionSeule && facon == Facon.CreusementDAbord) continue;
                    var vies = Jouer(catalogue, facon, ratio, avecLeReste);
                    foreach (var v in vies.Where(v => v.Index < 3 || v.RefugeAuDepart && !vies.Any(w => w.RefugeAuDepart && w.Index < v.Index)))
                    {
                        resume.AppendLine(
                            $"| {(facon == Facon.Aucune ? "—" : nomDuCatalogue)} | {fond} | {(facon == Facon.Aucune ? "—" : "×" + F(ratio, 0))} | {nom} | {v.Index + 1} | {(v.RefugeAuDepart ? "oui" : "non")} | " +
                            $"{(v.NoueCreusee is double n ? H(n) : "—")} | {(v.Gour is double g ? H(g) : "—")} | {H(v.Duree)} | {F(v.Duree > 0 ? v.AuPlafond / v.Duree * 100 : 0, 0)} % | " +
                            $"{v.RangsAuGour} / {v.RangsALaFin} | {E(v.Depense)} | {E(v.Rapport)} | " +
                            $"{(v.Depense > 0 ? E(v.Rapport / v.Depense) : "—")} | {F(v.PartDeLaNoueAuGour * 100, 1)} % / {E(v.PartDeLaNoueALaFin * 100)} % |");

                        if (facon != Facon.Toutes) continue;
                        if (catalogue == Catalogue.Registre)
                        foreach (var b in BONUS_DE_LA_NOUE)
                        {
                            var depense = v.DepenseParBonus.TryGetValue(b.Id, out var d) ? d : 0;
                            var rapport = v.RapportParBonus.TryGetValue(b.Id, out var r) ? r : 0;
                            parBonus.AppendLine($"| {fond} | ×{F(ratio, 0)} | {v.Index + 1} | {b.Id} | {v.Rangs.Count(x => x.Bonus == b.Id)} | " +
                                                $"{E(depense)} | {E(rapport)} | {(depense > 0 ? E(rapport / depense) : "—")} |");
                        }
                        if (avecLeReste || !(v.Index == 0 || v.RefugeAuDepart)) continue;
                        foreach (var x in v.Rangs)
                            detail.AppendLine($"| {nomDuCatalogue} | ×{F(ratio, 0)} | {v.Index + 1} | {x.Bonus} | {x.Numero} | {H(x.Instant)} | {(x.ApresLeGour ? "oui" : "")} | {E(x.Prix)} | " +
                                              $"{(x.Potentiel is double p ? F(p / x.Prix) : "")} | {(x.Remboursement is double s ? (double.IsInfinity(s) ? "∞" : H(s)) : "")} |");
                    }
                }
            }

            texte.Append(Amortissements()).AppendLine();
            texte.Append(resume).AppendLine().Append(parBonus).AppendLine().Append(detail);
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "noue.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass("Logs/mesures/noue.md");
        }
    }
}
