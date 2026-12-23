using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// MESURE, pas une garde (#190, Q3 de l'auteur, 2026-12-23) : le passage des loches ouvert
    /// propose « Galeries des loches », une amélioration de production de la Noue. Le joueur de
    /// référence de `MesureSansContenanceTests` joue deux fois : sans jamais ouvrir le passage
    /// (témoin), puis en l'ouvrant dès qu'il est payable ; la politique par défaut achète ensuite
    /// les galeries comme les autres bonus (au plus la moitié du mana). Écrit
    /// `Logs/mesures/galeries-des-loches.md`.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDesGaleriesTests
    {
        const int VIES = 14;
        const long GRAINE = 1;
        const string GALERIES = "noue-galeries";

        static string F(double x, string format = "0.0") => x.ToString(format, CultureInfo.InvariantCulture);

        sealed class Releve
        {
            public readonly List<(int Vie, double Duree, int Paliers)> Vies = new List<(int, double, int)>();
            public readonly List<string> Achats = new List<string>();
            public double? Gour, Aven, Fond;
            public double Total;
        }

        static Releve Jouer(bool ouvrir)
        {
            var releve = new Releve();
            var premierGour = Assises.ParId("gour").IndexPremierPalier;
            var premierAven = Assises.ParId("aven").IndexPremierPalier;
            var rangsVus = new Dictionary<int, int>();

            EtatJeu Ouvrir(EtatJeu etat)
            {
                var apres = Reducteur.OuvrirUneCavite(etat, RegistreDesCavites.PASSAGE_DES_LOCHES);
                if (!ReferenceEquals(apres, etat))
                    releve.Achats.Add($"vie {etat.Permanent.NombreDeRenaissances + 1} : passage à {F(etat.Cycle.DureeSecondes / 60, "0")} min");
                return apres;
            }

            void Observer(EtatJeu e)
            {
                var vie = e.Permanent.NombreDeRenaissances;
                var rang = Economie.RangDeBonus(e, GALERIES);
                rangsVus.TryGetValue(vie, out var vu);
                if (rang > vu)
                {
                    rangsVus[vie] = rang;
                    releve.Achats.Add($"vie {vie + 1} : galeries rang {rang} à {F(e.Cycle.DureeSecondes / 60, "0")} min");
                }
                var t = e.TempsJeuSecondes;
                if (releve.Gour == null && e.Cycle.PaliersOuverts > premierGour) releve.Gour = t;
                if (releve.Aven == null && e.Cycle.PaliersOuverts > premierAven) releve.Aven = t;
                if (releve.Fond == null && Economie.ToutEstCreuse(e)) releve.Fond = t;
            }

            var politique = POLITIQUE_PAR_DEFAUT with
            {
                AcheterLesAmeliorations = AcheterAuMieux,
                PartDuManaPourUnBonus = 0.5,
                PartirEnExpedition = true,
                DureeMaxParCycleSecondes = 200 * 3600,
                AcheterUnBonusSelon = ouvrir ? Ouvrir : null,
            };
            var resultat = Simuler(VIES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null, (ouvrir ? "avec" : "sans") + " le passage : une vie ne converge pas");
            foreach (var c in resultat.Cycles) releve.Vies.Add((c.Index + 1, c.DureeEcouleeSecondes, c.PaliersOuverts));
            releve.Total = resultat.SecondesEcoulees;
            return releve;
        }

        [Test]
        public void Mesurer()
        {
            var galeries = RegistreDesBonus.ParId(GALERIES);
            var temoin = Jouer(ouvrir: false);
            var avec = Jouer(ouvrir: true);
            string H(double? s) => s is double x ? F(x / 3600) + " h" : "jamais";

            var texte = new StringBuilder();
            texte.AppendLine("# Galeries des loches, mesurées (#190, Q3)").AppendLine();
            texte.AppendLine($"Joueur de référence ({VIES} vies, graine {GRAINE}) : Souffle au mieux, bonus de lieu à 50 % du mana, expéditions. " +
                             $"Galeries : Noue +{F(galeries.Part * 100, "0")} % par rang (additif), {galeries.RangMax} rangs, " +
                             $"{F(galeries.PrixDuPremierRang ?? 0, "0")} mana puis ×{F(galeries.RatioDePrix ?? 0, "0")} ; " +
                             $"passage {F(Cavites.Prix(RegistreDesCavites.ParId(RegistreDesCavites.PASSAGE_DES_LOCHES)).ToNumber(), "0")} mana.").AppendLine();
            texte.AppendLine("| Vie | Durée sans | Durée avec | Paliers sans | Paliers avec |");
            texte.AppendLine("|---|---|---|---|---|");
            for (var i = 0; i < System.Math.Max(temoin.Vies.Count, avec.Vies.Count); i++)
            {
                string D(Releve r) => i < r.Vies.Count ? F(r.Vies[i].Duree / 3600, "0.00") + " h" : "—";
                string P(Releve r) => i < r.Vies.Count ? r.Vies[i].Paliers.ToString(CultureInfo.InvariantCulture) : "—";
                texte.AppendLine($"| {i + 1} | {D(temoin)} | {D(avec)} | {P(temoin)} | {P(avec)} |");
            }
            texte.AppendLine();
            texte.AppendLine($"- Sans le passage : Gour {H(temoin.Gour)} · Aven {H(temoin.Aven)} · fond {H(temoin.Fond)} · total {H(temoin.Total)}");
            texte.AppendLine($"- Avec : Gour {H(avec.Gour)} · Aven {H(avec.Aven)} · fond {H(avec.Fond)} · total {H(avec.Total)}");
            texte.AppendLine();
            texte.AppendLine("Achats (cinq premières vies) :");
            foreach (var a in avec.Achats.Where(a => int.Parse(a.Split(' ')[1], CultureInfo.InvariantCulture) <= 5)) texte.AppendLine("- " + a);

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "galeries-des-loches.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
        }
    }
}
