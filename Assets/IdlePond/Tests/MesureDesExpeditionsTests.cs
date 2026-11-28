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

        /// (jours de calendrier, heures de présence, vies finies, reliques d'expédition, reliques au total)
        static (double Jours, double Presence, int Vies, int Expedition, int Total) Jouer(
            (string Nom, double MinutesPresent, double HeuresAbsent) profil, bool expeditions)
        {
            var politique = POLITIQUE_PAR_DEFAUT with { PartirEnExpedition = expeditions };
            EtatJeu etat;
            double calendrier, presence;
            if (profil.MinutesPresent == 0)
            {
                var r = Simuler(VIES, politique, GRAINE);
                etat = r.Etat;
                calendrier = r.SecondesEcoulees / 3600;
                presence = r.SecondesActives / 3600;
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
            return (calendrier / 24, presence, etat.Permanent.NombreDeRenaissances,
                trouvees.Count(id => Reliques.ParId(id).Source == SourceDeRelique.Expedition), trouvees.Count);
        }

        [Test]
        public void Ce_que_les_expeditions_changent()
        {
            var texte = new StringBuilder();
            texte.AppendLine($"# Expéditions — quinze vies, avec et sans (graine {GRAINE}, {F(JOURS_AU_PLUS, "F0")} jours au plus)");
            texte.AppendLine();
            texte.AppendLine("« Sans » inclut les reliques d'exploit, qui tombent d'elles-mêmes en jeu simulé. Reliques : trouvées au total / dont d'expédition (sur " +
                             $"{Reliques.Toutes.Count} / {Reliques.Toutes.Count(r => r.Source == SourceDeRelique.Expedition)}).");
            texte.AppendLine();
            texte.AppendLine("| Profil | Jours sans | Jours avec | Écart | Présence sans (h) | Présence avec (h) | Vies finies (sans / avec) | Reliques sans | Reliques avec |");
            texte.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var profil in PROFILS)
            {
                var sans = Jouer(profil, false);
                var avec = Jouer(profil, true);
                var ecart = sans.Jours > 0 ? (avec.Jours - sans.Jours) / sans.Jours * 100 : 0;
                texte.AppendLine($"| {profil.Nom} | {F(sans.Jours, "F2")} | {F(avec.Jours, "F2")} | {(ecart >= 0 ? "+" : "")}{F(ecart, "F2")} % | {F(sans.Presence)} | {F(avec.Presence)} | " +
                                 $"{sans.Vies} / {avec.Vies} | {sans.Total} / {sans.Expedition} | {avec.Total} / {avec.Expedition} |");
            }

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "expeditions.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass(texte.ToString());
        }
    }
}
