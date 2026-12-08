using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le temps jusqu'à la première descente sur une partie neuve (ticket #21) : en jeu actif
    /// et avec peu de touchers. Les trois minutes sont une hypothèse à vérifier ; c'est une
    /// MESURE, pas une garde : `Explicit`, elle écrit `Logs/mesures/premiere-descente.md` et ne
    /// touche à aucune constante. Un réglage qui en découlerait est une décision à part.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDeLaPremiereDescenteTests
    {
        const long GRAINE = 7;
        /// Touchers par seconde : sans toucher, peu sollicité, ordinaire, actif.
        static readonly double[] CADENCES = { 0, 0.2, 1, 3, 6 };

        static string F(double x) => x.ToString("F0", CultureInfo.InvariantCulture);

        [Test]
        public void Mesurer_la_premiere_descente()
        {
            var texte = new StringBuilder();
            texte.AppendLine($"# La première descente — graine {GRAINE}");
            texte.AppendLine();
            texte.AppendLine("| Touchers / s | Première descente (s) | Hypothèse ≤ 180 s |");
            texte.AppendLine("|---|---|---|");
            foreach (var cadence in CADENCES)
            {
                double? descente = null;
                Simuler(1, POLITIQUE_PAR_DEFAUT with { ToucherParSeconde = cadence, DureeMaxParCycleSecondes = 3600 }, GRAINE, etat =>
                {
                    if (descente == null && etat.Cycle.PaliersOuverts >= 2) descente = etat.Cycle.DureeSecondes;
                });
                texte.AppendLine($"| {cadence.ToString(CultureInfo.InvariantCulture)} | {(descente.HasValue ? F(descente.Value) : "> 3600")} | " +
                                 $"{(descente.HasValue && descente.Value <= 180 ? "oui" : "non")} |");
            }
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "premiere-descente.md"), texte.ToString());
            TestContext.WriteLine(texte.ToString());
        }
    }
}
