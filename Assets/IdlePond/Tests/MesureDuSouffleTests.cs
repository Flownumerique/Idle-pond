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
    /// #165 — les améliorations de renaissance (le Souffle), mesurées (2026-12-12). Une MESURE :
    /// `Explicit`, elle écrit `Logs/mesures/souffle.md`.
    ///
    /// Ce qu'elle compare, sans toucher aux constantes :
    /// - la courbe de prix d'« Apprendre à porter » (le séjour) : ratio ×10, ×30, ×100, ×1 000 et
    ///   ×100 000 (le registre), payée par la politique de mesure, rang par rang ;
    /// - deux profils : passif (ne touche jamais) et actif (un toucher par seconde de présence, et
    ///   « Prendre plus fort » acheté avec le reste) ;
    /// - la politique historique (qui n'achète pas le séjour), en contrepoint.
    ///
    /// Et, par le calcul, ce que vaut « Améliorer l'eau » (+0,05 au débit de base) tribu par tribu.
    /// Quinze vies, graine 7, contenu complet, refuge aménagé dès sa proposition.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDuSouffleTests
    {
        const int CYCLES = 15;
        const long GRAINE = 7;
        const double TOUCHERS_ACTIFS = 1;

        static string F(double x, int d = 2) => x.ToString("F" + d, CultureInfo.InvariantCulture);
        static string H(double secondes) => F(secondes / 3600);
        static string E(double x) => x == 0 ? "0" : x.ToString("0.0e0", CultureInfo.InvariantCulture);

        static readonly AmeliorationDeRenaissance SEJOUR = AmeliorationsDeRenaissance.ParId(AmeliorationsDeRenaissance.SEJOUR_ID);

        static Decimal PrixDuSejour(EtatJeu etat, double ratio) =>
            new Decimal(Constantes.SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR)
                .Mul(Decimal.Pow(ratio, Economie.RangDAmelioration(etat, SEJOUR.Id)))
                .Mul(Economie.CoutDAmelioration(etat, SEJOUR).Div(
                    new Decimal(Constantes.SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR)
                        .Mul(Decimal.Pow(Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR, Economie.RangDAmelioration(etat, SEJOUR.Id)))));

        /// Le séjour d'abord, au prix de la mesure ; puis le reste comme le simulateur.
        static Func<EtatJeu, EtatJeu> SejourDAbord(double ratio, bool enTouchant) => etat =>
        {
            var courant = etat;
            while (!Economie.AmeliorationAuMaximum(courant, SEJOUR))
            {
                var prix = PrixDuSejour(courant, ratio);
                if (prix.Gt(courant.Permanent.Souffle)) break;
                var rangs = new Dictionary<string, int>(courant.Permanent.AmeliorationsDeRenaissance)
                {
                    [SEJOUR.Id] = Economie.RangDAmelioration(courant, SEJOUR.Id) + 1,
                };
                courant = courant with
                {
                    Permanent = courant.Permanent with { Souffle = courant.Permanent.Souffle.Sub(prix), AmeliorationsDeRenaissance = rangs },
                };
            }
            return enTouchant ? AcheterAuMieuxEnTouchant(courant) : AcheterAuMieux(courant);
        };

        sealed class Course
        {
            public string Nom;
            public readonly List<double> Durees = new List<double>();
            public readonly List<int> Paliers = new List<int>();
            public readonly List<double> Souffle = new List<double>();
            public readonly List<int> RangDuSejour = new List<int>();
            public readonly List<int> RangDuToucher = new List<int>();
            public double Actif;
            public int? Fond;
        }

        static Course Jouer(string nom, Func<EtatJeu, EtatJeu> ameliorations, bool enTouchant)
        {
            var course = new Course { Nom = nom };
            var vue = -1;
            void Observer(EtatJeu e)
            {
                var vie = e.Permanent.NombreDeRenaissances;
                if (vie == vue) return;
                vue = vie;
                // Juste après la renaissance et les achats de Souffle : les rangs de la vie qui commence.
                course.RangDuSejour.Add(Economie.RangDAmelioration(e, SEJOUR.Id));
                course.RangDuToucher.Add(Economie.RangDAmelioration(e, AmeliorationsDeRenaissance.TOUCHER_ID));
            }
            var politique = POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
                AcheterLesAmeliorations = ameliorations,
                ToucherParSeconde = enTouchant ? TOUCHERS_ACTIFS : 0,
            };
            var resultat = Simuler(CYCLES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null, $"{nom} : une vie ne converge pas");
            foreach (var c in resultat.Cycles)
            {
                course.Durees.Add(c.DureeEcouleeSecondes);
                course.Paliers.Add(c.PaliersOuverts);
                course.Souffle.Add(c.SouffleGagne.ToNumber());
                if (course.Fond == null && c.PaliersOuverts >= Constantes.NOMBRE_DE_PALIERS) course.Fond = c.Index + 1;
            }
            course.Actif = resultat.SecondesActives;
            return course;
        }

        [Test]
        public void Le_prix_au_ratio_du_registre_est_celui_du_noyau()
        {
            var etat = Reducteur.EtatInitial(GRAINE, Constantes.NOMBRE_DE_PALIERS);
            Assert.That(PrixDuSejour(etat, Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR).ToNumber(),
                Is.EqualTo(Economie.CoutDAmelioration(etat, SEJOUR).ToNumber()).Within(1e-9).Percent);
        }

        [Test]
        public void Mesurer_le_Souffle()
        {
            var courses = new List<Course>
            {
                Jouer("passif — historique (pas de séjour)", null, false),
            };
            foreach (var ratio in new[] { 10.0, 30, 100, 1000, Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR })
                courses.Add(Jouer($"passif — séjour d'abord ×{F(ratio, 0)}", SejourDAbord(ratio, false), false));
            courses.Add(Jouer("actif — historique en touchant (pas de séjour)", AcheterAuMieuxEnTouchant, true));
            foreach (var ratio in new[] { 100.0, Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR })
                courses.Add(Jouer($"actif — séjour d'abord ×{F(ratio, 0)}", SejourDAbord(ratio, true), true));

            var vies = new[] { 1, 2, 3, 5, 8, 10, 12, 15 };
            var t = new StringBuilder();
            t.AppendLine("# Le Souffle — les améliorations de renaissance, mesurées (#165)");
            t.AppendLine();
            t.AppendLine($"{CYCLES} vies, graine {GRAINE}, contenu complet ({Constantes.NOMBRE_DE_PALIERS} creux), simulateur de référence, refuge aménagé dès sa proposition. " +
                         $"Actif = {F(TOUCHERS_ACTIFS, 0)} toucher par seconde de présence, « Prendre plus fort » acheté.");
            t.AppendLine();
            t.AppendLine("## Durées des vies (h) et jeu total");
            t.AppendLine();
            t.AppendLine("| Politique | " + string.Join(" | ", vies.Select(v => $"Vie {v}")) + " | Total (h) | Fond atteint à la vie |");
            t.AppendLine("|---|" + string.Concat(vies.Select(_ => "---|")) + "---|---|");
            foreach (var c in courses)
                t.AppendLine($"| {c.Nom} | " + string.Join(" | ", vies.Select(v => v <= c.Durees.Count ? H(c.Durees[v - 1]) : "—")) +
                             $" | {H(c.Durees.Sum())} | {(c.Fond?.ToString() ?? "jamais")} |");
            t.AppendLine();
            t.AppendLine("## Rang du séjour au début de chaque vie (sur 10)");
            t.AppendLine();
            t.AppendLine("| Politique | " + string.Join(" | ", Enumerable.Range(1, CYCLES).Select(v => $"{v}")) + " |");
            t.AppendLine("|---|" + string.Concat(Enumerable.Range(1, CYCLES).Select(_ => "---|")));
            foreach (var c in courses)
                t.AppendLine($"| {c.Nom} | " + string.Join(" | ", Enumerable.Range(0, CYCLES).Select(i => i < c.RangDuSejour.Count ? c.RangDuSejour[i].ToString() : "—")) + " |");
            t.AppendLine();
            t.AppendLine("## Creux ouverts en fin de vie, Souffle gagné, rang du toucher");
            t.AppendLine();
            t.AppendLine("| Politique | " + string.Join(" | ", vies.Select(v => $"Vie {v}")) + " |");
            t.AppendLine("|---|" + string.Concat(vies.Select(_ => "---|")));
            foreach (var c in courses)
                t.AppendLine($"| {c.Nom} | " + string.Join(" | ", vies.Select(v => v <= c.Paliers.Count
                    ? $"{c.Paliers[v - 1]} · {E(c.Souffle[v - 1])} · t{(v - 1 < c.RangDuToucher.Count ? c.RangDuToucher[v - 1] : 0)}" : "—")) + " |");
            t.AppendLine();

            // La garde des reliques : quand le Souffle gagné cumulé de la référence passe chacun de ses prix.
            t.AppendLine("## La garde des reliques — à quelle vie chaque rang devient payable (Souffle cumulé, référence passive)");
            t.AppendLine();
            var reference = courses[0];
            var garde = AmeliorationsDeRenaissance.Toutes.First(a => a.Portee == PorteeDAmelioration.Reliques);
            var etat0 = Reducteur.EtatInitial(GRAINE, Constantes.NOMBRE_DE_PALIERS);
            t.AppendLine("| Rang | Prix (Souffle) | Payable après la vie |");
            t.AppendLine("|---|---|---|");
            for (var r = 0; r < 4; r += 1)
            {
                var avec = etat0 with
                {
                    Permanent = etat0.Permanent with
                    {
                        AmeliorationsDeRenaissance = new Dictionary<string, int>(etat0.Permanent.AmeliorationsDeRenaissance) { [garde.Id] = r },
                    },
                };
                var prix = Economie.CoutDAmelioration(avec, garde).ToNumber();
                double cumul = 0;
                int? vie = null;
                for (var i = 0; i < reference.Souffle.Count; i += 1)
                {
                    cumul += reference.Souffle[i];
                    if (cumul >= prix) { vie = i + 1; break; }
                }
                t.AppendLine($"| {r + 1} | {E(prix)} | {(vie?.ToString() ?? "jamais")} |");
            }
            t.AppendLine();

            // « Améliorer l'eau » : +0,05 au débit de base, ce que ça fait tribu par tribu.
            t.AppendLine("## « Améliorer l'eau » — un rang (+0,05 au débit de base) en part du débit de base de chaque tribu");
            t.AppendLine();
            t.AppendLine("| Tribu | Lieu | Débit de base | +0,05 vaut | 10 rangs valent | Une ciblée (×1,5) vaut |");
            t.AppendLine("|---|---|---|---|---|---|");
            foreach (var espece in Especes.Toutes)
            {
                var debit = Economie.DebitBaseDeLEspece(espece).ToNumber();
                t.AppendLine($"| {espece.Id} | {espece.Assise} | {E(debit)} | +{E(0.05 / debit * 100)} % | +{E(0.5 / debit * 100)} % | +50 % |");
            }

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "souffle.md"), t.ToString());
            TestContext.Out.WriteLine(t.ToString());
            Assert.Pass("Logs/mesures/souffle.md");
        }
    }
}
