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
    /// #116 — les améliorations des six territoires, mesurées (2026-12-12). Une MESURE, pas une
    /// garde : `Explicit`, elle ne tourne qu'à la demande et écrit `Logs/mesures/territoires.md`.
    ///
    /// Les fiches de territoire (Gour, Aven, Fosse, Faille, Saumure) demandent toutes la même
    /// chose avant les ajouts : « mesurer les quatre conversions production seule, ratios
    /// 2/3/4/6, contenance, durée des vies, pic et Souffle ». La mesure de la Noue (#162,
    /// Finding 17) ne comptait pas le pic ; celle-ci le compte, et c'est là que la production
    /// agit : le pic fait le Souffle et la densité laissée.
    ///
    /// Le catalogue candidat est émulé hors de l'état (comme pour la Noue) : chaque rang ajoute
    /// `part` au facteur du lieu, `L = 1 + Σ part × rang`, parts 0,10 / 0,15 / 0,20 / 0,10 selon
    /// l'ancien rôle (creuser, production, accueil, niveaux), rangs remis à zéro à chaque vie. Le
    /// surplus `Σ (L − 1) × production du lieu` est crédité à chaque pas, borné à la contenance,
    /// et relève le pic. Une variante le crédite sans relever le pic, pour séparer les deux effets.
    ///
    /// Aucune constante, aucun registre, aucun noyau n'est modifié.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDesTerritoiresTests
    {
        const int CYCLES = 15;
        const long GRAINE = 7;

        static readonly IReadOnlyList<Bonus> BONUS_DE_LIEU =
            RegistreDesBonus.Tous.Where(b => b.Assise != null && b.Genre != GenreDeBonus.Verbe).ToList();

        static double PartCandidate(Bonus b) => b.Terme switch
        {
            TermeDeFormule.CoutCreuser => 0.10,
            TermeDeFormule.MultiplicateurDeLieu => 0.15,
            TermeDeFormule.CoutDeblocage => 0.20,
            _ => 0.10,
        };

        static string F(double x, int d = 2) => x.ToString("F" + d, CultureInfo.InvariantCulture);
        static string H(double secondes) => F(secondes / 3600);
        static string E(double x) => x == 0 ? "0" : x.ToString("0.0e0", CultureInfo.InvariantCulture);

        enum Catalogue { Aucun, Registre, ProductionSeule }

        sealed record Variante(string Nom, Catalogue Catalogue, double Ratio, double Part, bool RelevePic = true);

        static readonly Variante[] VARIANTES =
        {
            new Variante("aucune amélioration de lieu", Catalogue.Aucun, 0, 0),
            new Variante("registre ×6, opportuniste", Catalogue.Registre, 6, 0.1),
            new Variante("registre ×6, toutes", Catalogue.Registre, 6, 1),
            new Variante("production seule ×2, opportuniste", Catalogue.ProductionSeule, 2, 0.1),
            new Variante("production seule ×2, toutes", Catalogue.ProductionSeule, 2, 1),
            new Variante("production seule ×3, opportuniste", Catalogue.ProductionSeule, 3, 0.1),
            new Variante("production seule ×3, toutes", Catalogue.ProductionSeule, 3, 1),
            new Variante("production seule ×4, toutes", Catalogue.ProductionSeule, 4, 1),
            new Variante("production seule ×6, opportuniste", Catalogue.ProductionSeule, 6, 0.1),
            new Variante("production seule ×6, toutes", Catalogue.ProductionSeule, 6, 1),
            new Variante("production seule ×3, toutes, SANS le pic", Catalogue.ProductionSeule, 3, 1, RelevePic: false),
        };

        sealed class Vie
        {
            public int Index;
            public double Duree;
            public int Creux;
            public double AuPlafond;
            public double Pic;
            public double Souffle;
            public int Rangs;
            public double Depense;
            public double Credite;
            public readonly Dictionary<string, double> AuPlafondSurLeFront = new Dictionary<string, double>();
            public readonly Dictionary<string, double> SurLeFront = new Dictionary<string, double>();
            public readonly Dictionary<string, int> RangsParLieu = new Dictionary<string, int>();
            public readonly Dictionary<string, double> DernierAchatParLieu = new Dictionary<string, double>();
        }

        sealed class Partie
        {
            public readonly List<Vie> Vies = new List<Vie>();
            public readonly Dictionary<string, (int Vie, double Heure, double Cumul)> Arrivee = new Dictionary<string, (int, double, double)>();
            public (int Vie, double Cumul)? Fond;
            public double Total => Vies.Sum(v => v.Duree);
            public double SouffleTotal => Vies.Sum(v => v.Souffle);
        }

        /// Le catalogue candidat, tenu hors de l'état.
        sealed class Course
        {
            public readonly Dictionary<string, int> Rangs = new Dictionary<string, int>();
            public int Vie = -1;
            public double DernierCredit;
            public int Rang(string id) => Rangs.TryGetValue(id, out var r) ? r : 0;

            public double Surplus(EtatJeu etat)
            {
                double total = 0;
                foreach (var lieu in BONUS_DE_LIEU.GroupBy(b => b.Assise))
                {
                    var l = lieu.Sum(b => PartCandidate(b) * Rang(b.Id));
                    if (l <= 0) continue;
                    total += l * Especes.DeLAssise(lieu.Key).Sum(t => Economie.ProductionDeLEspece(etat, t).ToNumber());
                }
                return total;
            }
        }

        static Decimal PrixCandidat(Bonus b, int rang, double ratio) =>
            Economie.CoutBaseDuPalier(b.PalierDePrix).Mul(Constantes.COUT_DE_BONUS_RELATIF).Mul(Decimal.Pow(ratio, rang));

        static Func<EtatJeu, EtatJeu> Acheteur(Variante v, Course course, Partie partie)
        {
            void Noter(EtatJeu etat, Bonus b, double prix)
            {
                var vie = partie.Vies.LastOrDefault(x => x.Index == etat.Permanent.NombreDeRenaissances);
                if (vie == null) return;
                vie.Rangs += 1;
                vie.Depense += prix;
                vie.RangsParLieu[b.Assise] = (vie.RangsParLieu.TryGetValue(b.Assise, out var r) ? r : 0) + 1;
                vie.DernierAchatParLieu[b.Assise] = etat.Cycle.DureeSecondes;
            }

            return etat =>
            {
                if (v.Catalogue == Catalogue.Registre)
                {
                    var plafond = etat.Cycle.ManaCourant.Mul(v.Part);
                    Bonus choisi = null;
                    var meilleur = Decimal.Zero;
                    foreach (var b in BONUS_DE_LIEU)
                    {
                        if (!Economie.BonusOuvert(etat, b) || Economie.BonusAuMaximum(etat, b)) continue;
                        var cout = Economie.CoutDeBonus(etat, b);
                        if (cout.Gt(plafond) || cout.Gt(etat.Cycle.ManaCourant)) continue;
                        if (choisi == null || cout.Lt(meilleur)) { choisi = b; meilleur = cout; }
                    }
                    if (choisi == null) return etat;
                    var apres = Reducteur.AcheterUnBonus(etat, choisi.Id);
                    if (!ReferenceEquals(apres, etat)) Noter(etat, choisi, meilleur.ToNumber());
                    return apres;
                }

                // Production seule : remise à zéro, crédit du surplus, puis un achat au plus.
                var index = etat.Permanent.NombreDeRenaissances;
                if (index != course.Vie)
                {
                    course.Vie = index;
                    course.Rangs.Clear();
                    course.DernierCredit = etat.Cycle.DureeSecondes;
                }
                var dt = etat.Cycle.DureeSecondes - course.DernierCredit;
                if (dt > 0)
                {
                    course.DernierCredit = etat.Cycle.DureeSecondes;
                    var debit = course.Surplus(etat);
                    if (debit > 0)
                    {
                        var cycle = etat.Cycle;
                        if (v.RelevePic)
                        {
                            var pic = Economie.ProductionTotaleParSeconde(etat).Add(new Decimal(debit));
                            if (pic.Gt(cycle.ProductionPicParSeconde)) cycle = cycle with { ProductionPicParSeconde = pic };
                        }
                        var plafondMana = Economie.Contenance(etat);
                        var mana = cycle.ManaCourant.Add(new Decimal(debit * dt));
                        if (mana.Gt(plafondMana)) mana = Decimal.Max(plafondMana, cycle.ManaCourant);
                        var gagne = mana.Sub(cycle.ManaCourant).ToNumber();
                        var vie = partie.Vies.LastOrDefault(x => x.Index == index);
                        if (vie != null && gagne > 0) vie.Credite += gagne;
                        cycle = cycle with { ManaCourant = mana };
                        if (!ReferenceEquals(cycle, etat.Cycle)) return etat with { Cycle = cycle };
                    }
                }

                var borne = etat.Cycle.ManaCourant.Mul(v.Part);
                Bonus achat = null;
                var prix = Decimal.Zero;
                foreach (var b in BONUS_DE_LIEU)
                {
                    if (!Economie.BonusOuvert(etat, b) || course.Rang(b.Id) >= b.RangMax) continue;
                    var cout = PrixCandidat(b, course.Rang(b.Id), v.Ratio);
                    if (cout.Gt(borne)) continue;
                    if (achat == null || cout.Lt(prix)) { achat = b; prix = cout; }
                }
                if (achat == null) return etat;
                course.Rangs[achat.Id] = course.Rang(achat.Id) + 1;
                Noter(etat, achat, prix.ToNumber());
                return etat with { Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(prix) } };
            };
        }

        static Partie Jouer(Variante v)
        {
            var partie = new Partie();
            var course = new Course();
            Vie vie = null;
            EtatJeu avant = null;
            double cumul = 0;

            void Observer(EtatJeu e)
            {
                var index = e.Permanent.NombreDeRenaissances;
                if (vie == null || vie.Index != index)
                {
                    if (vie != null) cumul += vie.Duree;
                    vie = new Vie { Index = index };
                    partie.Vies.Add(vie);
                    avant = e;
                    return;
                }
                var dt = e.Cycle.DureeSecondes - avant.Cycle.DureeSecondes;
                vie.Duree = e.Cycle.DureeSecondes;
                vie.Creux = e.Cycle.PaliersOuverts;
                if (dt > 0)
                {
                    var front = Assises.DuPalier(Math.Max(0, e.Cycle.PaliersOuverts - 1)).Id;
                    vie.SurLeFront[front] = (vie.SurLeFront.TryGetValue(front, out var s) ? s : 0) + dt;
                    if (e.Cycle.ManaCourant.Gte(Economie.Contenance(e).Mul(0.999)))
                    {
                        vie.AuPlafond += dt;
                        vie.AuPlafondSurLeFront[front] = (vie.AuPlafondSurLeFront.TryGetValue(front, out var p) ? p : 0) + dt;
                    }
                }
                foreach (var a in Assises.Toutes)
                    if (!partie.Arrivee.ContainsKey(a.Id) && e.Cycle.PaliersOuverts > a.IndexPremierPalier)
                        partie.Arrivee[a.Id] = (index, e.Cycle.DureeSecondes, cumul + e.Cycle.DureeSecondes);
                if (partie.Fond == null && e.Cycle.PaliersOuverts >= Constantes.NOMBRE_DE_PALIERS)
                    partie.Fond = (index, cumul + e.Cycle.DureeSecondes);
                avant = e;
            }

            var politique = POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
                AcheterLesAmeliorations = AcheterLeSejourDAbord,
                AcheterUnBonusSelon = v.Catalogue == Catalogue.Aucun ? null : Acheteur(v, course, partie),
            };
            var resultat = Simuler(CYCLES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null, $"{v.Nom} : une vie ne converge pas");
            foreach (var m in resultat.Cycles)
            {
                var x = partie.Vies.FirstOrDefault(w => w.Index == m.Index);
                if (x == null) continue;
                x.Pic = m.ProductionPicParSeconde.ToNumber();
                x.Souffle = m.SouffleGagne.ToNumber();
            }
            partie.Vies.RemoveAll(w => w.Index >= CYCLES);
            return partie;
        }

        [Test]
        public void Mesurer_les_ameliorations_des_six_territoires()
        {
            var parties = VARIANTES.Select(v => (v, Jouer(v))).ToList();
            var reference = parties[0].Item2;
            var t = new StringBuilder();
            t.AppendLine("# Les six territoires — leurs améliorations, mesurées (#116)");
            t.AppendLine();
            t.AppendLine($"{CYCLES} vies, graine {GRAINE}, contenu complet, joueur continu sans toucher, refuge aménagé dès sa proposition, " +
                         "Souffle dépensé le séjour d'abord. Production seule : catalogue candidat émulé (parts 0,10 / 0,15 / 0,20 / 0,10), " +
                         "prix = coût de base du palier d'ancrage × ratio^rang. « Toutes » : tout rang payable ; « opportuniste » : ≤ 10 % du mana.");
            t.AppendLine();

            t.AppendLine("## La partie entière");
            t.AppendLine();
            t.AppendLine("| Variante | Durée des 15 vies (h) | Fond : vie / h | Souffle gagné (total) | Souffle / référence | " +
                         string.Join(" | ", Assises.Toutes.Skip(1).Select(a => $"{a.Id} : vie / h cumulées")) + " |");
            t.AppendLine("|---|---|---|---|---|" + string.Concat(Assises.Toutes.Skip(1).Select(_ => "---|")));
            foreach (var (v, p) in parties)
                t.AppendLine($"| {v.Nom} | {H(p.Total)} | {(p.Fond is var (fv, fc) ? $"{fv + 1} / {H(fc)}" : "—")} | {E(p.SouffleTotal)} | " +
                             $"{F(reference.SouffleTotal > 0 ? p.SouffleTotal / reference.SouffleTotal : 0)} | " +
                             string.Join(" | ", Assises.Toutes.Skip(1).Select(a => p.Arrivee.TryGetValue(a.Id, out var x) ? $"{x.Vie + 1} / {H(x.Cumul)}" : "—")) + " |");
            t.AppendLine();

            t.AppendLine("## Vie par vie");
            t.AppendLine();
            t.AppendLine("| Variante | Vie | Durée (h) | Creux | Au plafond | Pic (/s) | Pic / réf. | Souffle | Souffle / réf. | Rangs | Dépensé | Crédité (surplus) |");
            t.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var (v, p) in parties)
            foreach (var x in p.Vies)
            {
                var r = reference.Vies.FirstOrDefault(w => w.Index == x.Index);
                t.AppendLine($"| {v.Nom} | {x.Index + 1} | {H(x.Duree)} | {x.Creux} | {F(x.Duree > 0 ? x.AuPlafond / x.Duree * 100 : 0, 0)} % | {E(x.Pic)} | " +
                             $"{(r != null && r.Pic > 0 ? F(x.Pic / r.Pic) : "—")} | {E(x.Souffle)} | {(r != null && r.Souffle > 0 ? F(x.Souffle / r.Souffle) : "—")} | " +
                             $"{x.Rangs} | {E(x.Depense)} | {E(x.Credite)} |");
            }
            t.AppendLine();

            t.AppendLine("## Le front : temps passé avec chaque lieu pour dernier creux, et part au plafond");
            t.AppendLine();
            t.AppendLine("Vies où le lieu est atteint pour la première fois, et la suivante. « Tous les rangs à » : heure du dernier achat du lieu dans la vie.");
            t.AppendLine();
            t.AppendLine("| Variante | Lieu | Vie | Sur le front (h) | Au plafond sur le front | Rangs du lieu | Dernier achat du lieu (h) |");
            t.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var (v, p) in parties)
            foreach (var a in Assises.Toutes)
            {
                if (!p.Arrivee.TryGetValue(a.Id, out var arrivee)) continue;
                foreach (var x in p.Vies.Where(w => w.Index == arrivee.Vie || w.Index == arrivee.Vie + 1))
                {
                    var front = x.SurLeFront.TryGetValue(a.Id, out var s) ? s : 0;
                    var plafond = x.AuPlafondSurLeFront.TryGetValue(a.Id, out var q) ? q : 0;
                    t.AppendLine($"| {v.Nom} | {a.Id} | {x.Index + 1} | {H(front)} | {(front > 0 ? F(plafond / front * 100, 0) + " %" : "—")} | " +
                                 $"{(x.RangsParLieu.TryGetValue(a.Id, out var n) ? n : 0)} | {(x.DernierAchatParLieu.TryGetValue(a.Id, out var d) ? H(d) : "—")} |");
                }
            }

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "territoires.md"), t.ToString());
            TestContext.Out.WriteLine(t.ToString());
            Assert.Pass("Logs/mesures/territoires.md");
        }
    }
}
