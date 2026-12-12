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
    /// #163 — les techniques du héros, mesurées (2026-12-12). Une MESURE, pas une garde :
    /// `Explicit`, elle écrit `Logs/mesures/techniques.md`.
    ///
    /// Deux questions. Que rapportent les techniques au mana (pelle, geste, approche, mue) dans une
    /// vie réelle, rang par rang ? Et changent-elles la profondeur ou la durée d'une vie — une
    /// remise de creusement peut, en principe, ouvrir un creux de plus sous la même contenance, ce
    /// qu'aucune production ne peut (Finding 17) ?
    ///
    /// Quatre façons : aucune technique ; opportuniste (la moins chère, si elle coûte ≤ 10 % du
    /// mana) ; toutes dès que payables ; et une BORNE, toutes au maximum dès le début de chaque vie,
    /// gratuites — ce qu'aucun catalogue de techniques au mana ne peut dépasser. Patience n'est pas
    /// achetée : le simulateur ne s'absente pas, elle se calcule (tableau des plafonds).
    /// Refuge aménagé dès sa proposition, comme au Finding 15.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDesTechniquesTests
    {
        const int CYCLES = 12;
        const long GRAINE = 7;

        static readonly IReadOnlyList<Bonus> TECHNIQUES = RegistreDesBonus.Tous
            .Where(b => b.Assise == null && b.Genre == GenreDeBonus.ReductionDeCout).ToList();

        enum Facon { Aucune, Opportuniste, Toutes, BorneGratuite }

        static readonly (Facon Facon, string Nom)[] FACONS =
        {
            (Facon.Aucune, "aucune"),
            (Facon.Opportuniste, "opportuniste (≤ 10 % du mana)"),
            (Facon.Toutes, "toutes dès que payables"),
            (Facon.BorneGratuite, "borne : toutes au maximum, gratuites"),
        };

        static string F(double x, int d = 2) => x.ToString("F" + d, CultureInfo.InvariantCulture);
        static string H(double secondes) => F(secondes / 3600);
        static string E(double x) => x == 0 ? "0" : x.ToString("0.0e0", CultureInfo.InvariantCulture);

        static Func<EtatJeu, EtatJeu> Acheteur(Facon facon) => etat =>
        {
            if (facon == Facon.BorneGratuite)
            {
                if (TECHNIQUES.All(t => Economie.RangDeBonus(etat, t.Id) == t.RangMax)) return etat;
                var rangs = new Dictionary<string, int>(etat.Cycle.Bonus ?? new Dictionary<string, int>());
                foreach (var t in TECHNIQUES) rangs[t.Id] = t.RangMax;
                return etat with { Cycle = etat.Cycle with { Bonus = rangs } };
            }
            var part = facon == Facon.Opportuniste ? 0.1 : 1;
            var plafond = etat.Cycle.ManaCourant.Mul(part);
            Bonus choisi = null;
            var meilleur = Decimal.Zero;
            foreach (var t in TECHNIQUES)
            {
                if (!Economie.BonusOuvert(etat, t) || Economie.BonusAuMaximum(etat, t)) continue;
                var cout = Economie.CoutDeBonus(etat, t);
                if (cout.Gt(plafond)) continue;
                if (choisi == null || cout.Lt(meilleur)) { choisi = t; meilleur = cout; }
            }
            return choisi == null ? etat : Reducteur.AcheterUnBonus(etat, choisi.Id);
        };

        sealed class Vie
        {
            public int Index;
            public bool RefugeAuDepart;
            public double Duree;
            public int Paliers;
            public double DernierCreux;
            public double AuPlafond;
            public double Souffle;
            public double Pic;
            public readonly Dictionary<string, double> Depense = new Dictionary<string, double>();
            public readonly Dictionary<string, double> Epargne = new Dictionary<string, double>();
            public readonly Dictionary<string, double> EpargneHorsPlafond = new Dictionary<string, double>();
            public readonly Dictionary<string, int> Rangs = new Dictionary<string, int>();
            public readonly Dictionary<string, double> PremierAchat = new Dictionary<string, double>();
        }

        static void Ajouter<T>(Dictionary<T, double> d, T clef, double valeur) =>
            d[clef] = (d.TryGetValue(clef, out var deja) ? deja : 0) + valeur;

        static double Gain(EtatJeu e, TermeDeFormule terme) => 1 / Economie.FacteurDeBonus(e, terme, null) - 1;

        static string TechniqueDuTerme(TermeDeFormule terme) =>
            TECHNIQUES.First(t => t.Terme == terme).Id;

        static List<Vie> Jouer(Facon facon)
        {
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
                        vie.Paliers = avant.Cycle.PaliersOuverts;
                        foreach (var t in TECHNIQUES) vie.Rangs[t.Id] = Economie.RangDeBonus(avant, t.Id);
                    }
                    vie = new Vie { Index = index, RefugeAuDepart = Refuges.EstRealise(e, refuge.Id) };
                    vies.Add(vie);
                    avant = e;
                    return;
                }
                var dt = e.Cycle.DureeSecondes - avant.Cycle.DureeSecondes;
                var auPlafond = e.Cycle.ManaCourant.Gte(Economie.Contenance(e).Mul(0.999));
                if (dt > 0 && auPlafond) vie.AuPlafond += dt;

                foreach (var t in TECHNIQUES)
                {
                    var de = Economie.RangDeBonus(avant, t.Id);
                    var a = Economie.RangDeBonus(e, t.Id);
                    if (a > de && !vie.PremierAchat.ContainsKey(t.Id)) vie.PremierAchat[t.Id] = e.Cycle.DureeSecondes;
                    if (facon == Facon.BorneGratuite) continue;
                    for (var r = de; r < a; r += 1)
                    {
                        var prix = Economie.CoutBaseDuPalier(t.PalierDePrix).Mul(Constantes.COUT_DE_BONUS_RELATIF)
                            .Mul(Decimal.Pow(Constantes.RATIO_COUT_DE_BONUS, r)).ToNumber();
                        Ajouter(vie.Depense, t.Id, prix);
                    }
                }

                void Epargner(TermeDeFormule terme, double paye)
                {
                    var gagne = paye * Gain(e, terme);
                    if (gagne <= 0) return;
                    var id = TechniqueDuTerme(terme);
                    Ajouter(vie.Epargne, id, gagne);
                    // Ce qui a été épargné pendant que le mana n'était pas au plafond : seul ce
                    // mana-là pouvait servir à autre chose.
                    if (!avant.Cycle.ManaCourant.Gte(Economie.Contenance(avant).Mul(0.999))) Ajouter(vie.EpargneHorsPlafond, id, gagne);
                }

                for (var k = avant.Cycle.PaliersOuverts; k < e.Cycle.PaliersOuverts; k += 1)
                {
                    Epargner(TermeDeFormule.CoutCreuser, Economie.CoutDeDescente(e, k).ToNumber());
                    vie.DernierCreux = e.Cycle.DureeSecondes;
                }
                for (var n = avant.Cycle.NiveauDuHeros; n < e.Cycle.NiveauDuHeros; n += 1)
                    Epargner(TermeDeFormule.CoutCroissance, Economie.CoutDeCroissance(e, n).ToNumber());
                foreach (var kv in e.Cycle.Especes)
                {
                    var espece = Especes.ParId(kv.Key);
                    avant.Cycle.Especes.TryGetValue(kv.Key, out var t0);
                    var t1 = kv.Value;
                    if (t1.Debloquee && !(t0?.Debloquee ?? false))
                        Epargner(TermeDeFormule.CoutDeblocage, Economie.CoutDeDeblocage(e, espece).ToNumber());
                    for (var n = Math.Max(t0?.Niveau ?? 0, t0?.Debloquee ?? false ? 0 : t1.Niveau); n < t1.Niveau; n += 1)
                        Epargner(TermeDeFormule.CoutNiveau, Economie.CoutDeNiveau(e, espece, n).ToNumber());
                }
                avant = e;
            }

            var politique = POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
                AcheterUnBonusSelon = facon == Facon.Aucune ? null : Acheteur(facon),
            };
            var resultat = Simuler(CYCLES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null, $"{facon} : une vie ne converge pas");
            foreach (var v in vies.Where(v => v.Index < resultat.Cycles.Count))
            {
                v.Souffle = resultat.Cycles[v.Index].SouffleGagne.ToNumber();
                v.Pic = resultat.Cycles[v.Index].ProductionPicParSeconde.ToNumber();
            }
            return vies.Where(v => v.Index < CYCLES).ToList();
        }

        /// Ce que chaque source peut retirer d'un terme, au plus.
        static string Recouvrements()
        {
            var termes = new[] { TermeDeFormule.CoutCreuser, TermeDeFormule.CoutNiveau, TermeDeFormule.CoutDeblocage, TermeDeFormule.CoutCroissance };
            var candidats = new Dictionary<TermeDeFormule, double>
            {
                [TermeDeFormule.CoutCreuser] = Math.Pow(0.92, 5),
                [TermeDeFormule.CoutNiveau] = Math.Pow(0.92, 5),
                [TermeDeFormule.CoutDeblocage] = Math.Pow(0.85, 3),
                [TermeDeFormule.CoutCroissance] = Math.Pow(0.95, 5),
            };
            var t = new StringBuilder();
            t.AppendLine("## Recouvrements — facteur minimal de chaque source sur chaque coût");
            t.AppendLine();
            t.AppendLine("| Coût | Arbre (permanent) | Succès (permanents) | Techniques, registre | Techniques, candidat #163 | Amélioration d'un lieu (sur ses coûts) | Tout ensemble (registre) |");
            t.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var terme in termes)
            {
                var arbre = NoeudsTechnique.Tous.Where(n => n.Effet.Nature == NatureDEffet.Chiffre && n.Effet.Terme == terme)
                    .Aggregate(1.0, (f, n) => f * n.Effet.Facteur);
                var succes = RegistreDesSucces.Tous.Where(s => s.Effet != null && s.Effet.Genre == GenreDEffetDeSucces.ReductionCout && s.Effet.Terme == terme)
                    .Aggregate(1.0, (f, s) => f * (1 - s.Effet.Part));
                var techniques = TECHNIQUES.Where(b => b.Terme == terme).Aggregate(1.0, (f, b) => f * Math.Pow(1 - b.Part, b.RangMax));
                var lieu = RegistreDesBonus.Tous.Where(b => b.Assise == "noue" && b.Terme == terme && b.Genre == GenreDeBonus.ReductionDeCout)
                    .Aggregate(1.0, (f, b) => f * Math.Pow(1 - b.Part, b.RangMax));
                t.AppendLine($"| {terme} | ×{F(arbre, 3)} | ×{F(succes, 3)} | ×{F(techniques, 3)} | ×{F(candidats[terme], 3)} | ×{F(lieu, 3)} | ×{F(arbre * succes * techniques * lieu, 3)} |");
            }
            t.AppendLine();
            t.AppendLine("## Patience et le plafond d'absence (calcul, le simulateur ne s'absente pas)");
            t.AppendLine();
            t.AppendLine($"Plafond = {F(Constantes.CAP_HORS_LIGNE_HEURES_INITIAL, 0)} h × arbre (relève ×2, veille ×2) × (1 + 0,5 × rang de Patience), borné à {F(Constantes.CAP_HORS_LIGNE_HEURES_MAXIMUM, 0)} h.");
            t.AppendLine();
            t.AppendLine("| Arbre | Patience 0 | 1 | 2 | 3 | 4 |");
            t.AppendLine("|---|---|---|---|---|---|");
            foreach (var (nom, arbre) in new[] { ("rien", 1.0), ("la relève", 2.0), ("relève et veille", 4.0) })
                t.AppendLine($"| {nom} | " + string.Join(" | ", Enumerable.Range(0, 5).Select(r =>
                    F(Math.Min(Constantes.CAP_HORS_LIGNE_HEURES_MAXIMUM, Constantes.CAP_HORS_LIGNE_HEURES_INITIAL * arbre * (1 + 0.5 * r)), 0) + " h")) + " |");
            return t.ToString();
        }

        [Test]
        public void Mesurer_les_techniques()
        {
            var texte = new StringBuilder();
            texte.AppendLine("# Les techniques du héros, mesurées (#163)");
            texte.AppendLine();
            texte.AppendLine($"{CYCLES} vies, graine {GRAINE}, contenu complet, simulateur de référence (continu, sans toucher), refuge aménagé dès sa proposition. " +
                             "« Épargné » = ce que la technique a retiré des prix payés dans la vie ; « hors plafond » = la part épargnée quand le mana n'était pas à la contenance.");
            texte.AppendLine();
            texte.AppendLine("Prix au registre : " + string.Join(", ", TECHNIQUES.Select(t =>
                $"{t.Id} {E(Economie.CoutBaseDuPalier(t.PalierDePrix).ToNumber())} → {E(Economie.CoutBaseDuPalier(t.PalierDePrix).ToNumber() * Math.Pow(Constantes.RATIO_COUT_DE_BONUS, t.RangMax - 1))} ({t.RangMax} rangs, ouverte à {t.MaitriseRequise} creux)")) + ".");
            texte.AppendLine();
            texte.Append(Recouvrements()).AppendLine();

            var vies = new StringBuilder();
            vies.AppendLine("## Vie par vie");
            vies.AppendLine();
            vies.AppendLine("| Façon | Vie | Refuge | Durée (h) | Creux ouverts | Dernier creux à (h) | Au plafond | Pic (/s) | Souffle gagné | Rangs tenus (sur 30) |");
            vies.AppendLine("|---|---|---|---|---|---|---|---|---|---|");

            var parTechnique = new StringBuilder();
            parTechnique.AppendLine("## Par technique — dépensé, épargné, épargné hors plafond");
            parTechnique.AppendLine();
            parTechnique.AppendLine("| Façon | Vie | Technique | Rangs | 1er achat à (h) | Dépensé | Épargné | Épargné / dépensé | Hors plafond / dépensé |");
            parTechnique.AppendLine("|---|---|---|---|---|---|---|---|---|");

            foreach (var (facon, nom) in FACONS)
            {
                var resultat = Jouer(facon);
                var premierAuRefuge = resultat.FirstOrDefault(v => v.RefugeAuDepart)?.Index;
                foreach (var v in resultat.Where(v => v.Index < 3 || v.Index == premierAuRefuge || v.Index == CYCLES - 1))
                {
                    vies.AppendLine($"| {nom} | {v.Index + 1} | {(v.RefugeAuDepart ? "oui" : "non")} | {H(v.Duree)} | {v.Paliers} | {H(v.DernierCreux)} | " +
                                    $"{F(v.Duree > 0 ? v.AuPlafond / v.Duree * 100 : 0, 0)} % | {E(v.Pic)} | {E(v.Souffle)} | {v.Rangs.Values.Sum()} |");
                    if (facon == Facon.Aucune) continue;
                    foreach (var t in TECHNIQUES)
                    {
                        var d = v.Depense.TryGetValue(t.Id, out var x) ? x : 0;
                        var ep = v.Epargne.TryGetValue(t.Id, out var y) ? y : 0;
                        var hp = v.EpargneHorsPlafond.TryGetValue(t.Id, out var z) ? z : 0;
                        parTechnique.AppendLine($"| {nom} | {v.Index + 1} | {t.Id} | {(v.Rangs.TryGetValue(t.Id, out var r) ? r : 0)} | " +
                                                $"{(v.PremierAchat.TryGetValue(t.Id, out var p) ? H(p) : "—")} | {E(d)} | {E(ep)} | " +
                                                $"{(d > 0 ? E(ep / d) : "—")} | {(d > 0 ? E(hp / d) : "—")} |");
                    }
                }
            }

            texte.Append(vies).AppendLine().Append(parTechnique);
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "techniques.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass("Logs/mesures/techniques.md");
        }
    }
}
