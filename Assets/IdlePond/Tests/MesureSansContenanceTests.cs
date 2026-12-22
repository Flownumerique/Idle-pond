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
    /// MESURE, pas une garde (2026-12-21) : la progression d'un joueur de référence, avant et après
    /// la capacité éteinte et le Souffle de la vie. Écrit `Logs/mesures/sans-contenance.md`.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureSansContenanceTests
    {
        const int VIES = 8;

        static string H(double s) => (s / 3600).ToString("0.0", CultureInfo.InvariantCulture) + " h";

        [Test]
        public void Mesurer_la_progression()
        {
            var politique = POLITIQUE_PAR_DEFAUT with
            {
                AcheterLesAmeliorations = AcheterAuMieux,
                PartDuManaPourUnBonus = 0.5,
                PartirEnExpedition = true,
                DureeMaxParCycleSecondes = 200 * 3600,
            };
            double? gour = null, aven = null, fond = null;
            var premierGour = Assises.ParId("gour").IndexPremierPalier;
            var premierAven = Assises.ParId("aven").IndexPremierPalier;
            var resultat = Simuler(VIES, politique, 1, etat =>
            {
                var t = etat.TempsJeuSecondes;
                if (gour == null && etat.Cycle.PaliersOuverts > premierGour) gour = t;
                if (aven == null && etat.Cycle.PaliersOuverts > premierAven) aven = t;
                if (fond == null && Economie.ToutEstCreuse(etat)) fond = t;
            });
            var texte = new StringBuilder();
            texte.AppendLine($"# Progression du joueur de référence ({VIES} vies, graine 1)");
            texte.AppendLine();
            texte.AppendLine("Politique : par défaut, améliorations de Souffle au mieux, bonus de lieu à 50 % du mana, expéditions.");
            texte.AppendLine();
            texte.AppendLine("| Vie | Durée | Paliers | Pic /s | Souffle gagné |");
            texte.AppendLine("|---|---|---|---|---|");
            foreach (var c in resultat.Cycles)
                texte.AppendLine($"| {c.Index + 1} | {H(c.DureeEcouleeSecondes)} | {c.PaliersOuverts} | {c.ProductionPicParSeconde.ToNumber():G3} | {c.SouffleGagne.ToNumber():G4} |");
            texte.AppendLine();
            texte.AppendLine($"- Vies achevées : {resultat.CyclesAcheves} / {VIES}" + (resultat.CycleNonConvergent is int n ? $" (vie {n + 1} sans fin en 200 h)" : ""));
            texte.AppendLine($"- Gour atteint : {(gour is double g ? H(g) : "jamais")} · Aven : {(aven is double a ? H(a) : "jamais")} · fond : {(fond is double f ? H(f) : "jamais")}");
            texte.AppendLine($"- Temps total : {H(resultat.SecondesEcoulees)} ; Souffle en banque à la fin : {resultat.Etat.Permanent.Souffle.ToNumber():G4}");
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "sans-contenance.md"), texte.ToString());
        }
    }
}
