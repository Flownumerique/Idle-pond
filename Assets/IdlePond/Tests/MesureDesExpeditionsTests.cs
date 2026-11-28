using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ce que les expéditions changent à une partie : quinze vies, avec et sans, pour les quatre
    /// rythmes de `MesureDeLEntretienTests` et la présence continue. Les reliques d'exploit
    /// tombent d'elles-mêmes en jeu simulé : la base « sans expéditions » les contient, et seul
    /// l'écart tient aux expéditions. Les valeurs [P] sont des graines non réglées.
    ///
    /// Une MESURE, pas une garde : `Explicit`, elle écrit `Logs/mesures/expeditions.md`.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDesExpeditionsTests
    {
        const long GRAINE = 7;
        const int VIES = 15;
        const double JOURS_AU_PLUS = 365;

        static readonly (string Nom, double MinutesPresent, double HeuresAbsent)[] PROFILS =
        {
            ("Présence continue", 0, 0),
            ("Toutes les heures (5 min, puis 1 h)", 5, 1),
            ("Quatre fois par jour (10 min, puis 6 h)", 10, 6),
            ("Deux fois par jour (10 min, puis 12 h)", 10, 12),
            ("Une fois par jour (15 min, puis 24 h)", 15, 24),
        };

        static string F(double x, string format = "F1") => x.ToString(format, CultureInfo.InvariantCulture);

        /// Ce qu'une vie jouée laisse : le calendrier, la présence, et ce que la télémétrie des cycles
        /// sait de la production. La durée d'un cycle ne dépend pas de la production (elle suit τ,
        /// donc la profondeur et l'amélioration de séjour, achetée au Souffle) : les colonnes de
        /// production sont celles qui voient les reliques.
        record Vies(double Jours, double Presence, int Finies, int Expedition, int Total,
            double PaliersMoyens, int Profondeur, double ProductionPicMoyenneLog10, double SouffleTotalLog10,
            double? BloqueMoyenHeures);

        static Vies Jouer((string Nom, double MinutesPresent, double HeuresAbsent) profil, bool expeditions)
        {
            var politique = POLITIQUE_PAR_DEFAUT with { PartirEnExpedition = expeditions };
            EtatJeu etat;
            double calendrier, presence;
            double? bloque = null;
            if (profil.MinutesPresent == 0)
            {
                // Seule la présence continue voit à quel instant `EstBloque` tient pour la première
                // fois dans chaque cycle : le relevé d'un pas, sans trou.
                var premiers = new System.Collections.Generic.List<double>();
                var dernierCycle = -1;
                var r = Simuler(VIES, politique, GRAINE, e =>
                {
                    var cycle = e.Permanent.NombreDeRenaissances;
                    if (cycle != dernierCycle) { dernierCycle = cycle; premiers.Add(double.NaN); }
                    if (double.IsNaN(premiers[premiers.Count - 1]) && Economie.EstBloque(e))
                        premiers[premiers.Count - 1] = e.Cycle.DureeSecondes / 3600;
                });
                etat = r.Etat;
                calendrier = r.SecondesEcoulees / 3600;
                presence = r.SecondesActives / 3600;
                var valides = premiers.Where(x => !double.IsNaN(x)).ToList();
                if (valides.Count > 0) bloque = valides.Average();
            }
            else
            {
                etat = Reducteur.EtatInitial(GRAINE);
                calendrier = presence = 0;
                while (etat.Permanent.NombreDeRenaissances < VIES && calendrier < JOURS_AU_PLUS * 24)
                {
                    etat = JouerUnePresence(etat, politique, profil.MinutesPresent * 60);
                    presence += profil.MinutesPresent / 60;
                    calendrier += profil.MinutesPresent / 60;
                    etat = HorsLigne.Crediter(etat, 0, (long)(profil.HeuresAbsent * 3600 * 1000)).Etat;
                    calendrier += profil.HeuresAbsent;
                }
            }
            var trouvees = etat.Permanent.ReliquesTrouvees;
            var cycles = etat.Telemetrie.Cycles;
            var souffle = cycles.Aggregate(Decimal.Zero, (somme, c) => somme.Add(c.SouffleGagne));
            return new Vies(calendrier / 24, presence, etat.Permanent.NombreDeRenaissances,
                trouvees.Count(id => Reliques.ParId(id).Source == SourceDeRelique.Expedition), trouvees.Count,
                cycles.Count == 0 ? 0 : cycles.Average(c => (double)c.PaliersOuverts),
                etat.Permanent.ProfondeurMaxAtteinte,
                cycles.Count == 0 ? 0 : cycles.Average(c => c.ProductionPicParSeconde.Log10()),
                souffle.Log10(), bloque);
        }

        [Test]
        public void Ce_que_les_expeditions_changent()
        {
            var texte = new StringBuilder();
            texte.AppendLine($"# Expéditions — quinze vies, avec et sans (graine {GRAINE}, {F(JOURS_AU_PLUS, "F0")} jours au plus)");
            texte.AppendLine();
            texte.AppendLine("« Sans » inclut les reliques d'exploit, qui tombent d'elles-mêmes en jeu simulé. Reliques : trouvées au total / dont d'expédition (sur " +
                             $"{Reliques.Toutes.Count} / {Reliques.Toutes.Count(r => r.Source == SourceDeRelique.Expedition)}).");
            texte.AppendLine("La durée d'un cycle ne dépend pas de la production : les jours ne peuvent bouger que par la profondeur (τ). Les colonnes de production (log10) sont celles qui voient les reliques.");
            texte.AppendLine();
            texte.AppendLine("| Profil | Jours sans / avec | Présence (h) sans / avec | Reliques sans / avec | Paliers ouverts moyens sans / avec | Profondeur max sans / avec | Pic de production moyen (log10) sans / avec | Souffle gagné total (log10) sans / avec | Premier « bloqué » moyen (h) sans / avec |");
            texte.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var profil in PROFILS)
            {
                var s = Jouer(profil, false);
                var a = Jouer(profil, true);
                string B(double? x) => x == null ? "—" : F(x.Value, "F2");
                texte.AppendLine($"| {profil.Nom} | {F(s.Jours, "F2")} / {F(a.Jours, "F2")} | {F(s.Presence)} / {F(a.Presence)} | " +
                                 $"{s.Total} ({s.Expedition}) / {a.Total} ({a.Expedition}) | {F(s.PaliersMoyens)} / {F(a.PaliersMoyens)} | {s.Profondeur} / {a.Profondeur} | " +
                                 $"{F(s.ProductionPicMoyenneLog10, "F2")} / {F(a.ProductionPicMoyenneLog10, "F2")} | {F(s.SouffleTotalLog10, "F2")} / {F(a.SouffleTotalLog10, "F2")} | {B(s.BloqueMoyenHeures)} / {B(a.BloqueMoyenHeures)} |");
            }

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "expeditions.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass(texte.ToString());
        }
    }
}
