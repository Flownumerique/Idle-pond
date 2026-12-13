using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Simulateur;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// #115 — rester ou renaître, mesuré (2026-12-13). Une MESURE : `Explicit`, elle écrit
    /// `Logs/mesures/rester-ou-renaitre.md`.
    ///
    /// La décision du joueur, dans le simulateur, est `FractionDeSaturationPourRenaitre` : la
    /// part de l'acquis de séjour (`A∞`) qu'il attend, une fois bloqué, avant de rentrer dans
    /// l'œuf. 0, il rentre dès qu'il n'a plus rien à acheter ; 0,95, la politique de référence ;
    /// 0,999, il reste presque jusqu'à la saturation. La mesure balaie ce seuil pour trois
    /// profils, sans toucher à aucune constante :
    /// - passif : présent en continu, ne touche jamais ;
    /// - actif : présent en continu, un toucher par seconde ;
    /// - relâché : un relevé toutes les quatre heures, ne touche jamais.
    /// Tous prennent le séjour d'abord (le seul achat de Souffle qui change le rythme,
    /// Finding 19), les bonus de lieu jusqu'à la moitié du mana, et envoient les expéditions.
    ///
    /// Ce qu'elle relève, jusqu'au fond (toutes les assises ouvertes) : le nombre de vies, le
    /// jeu actif, le temps écoulé, la contenance gagnée par vie, et le Souffle.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureResterOuRenaitreTests
    {
        const int CYCLES_AU_PLUS = 40;
        const long GRAINE = 7;

        static readonly double[] SEUILS = { 0.0, 0.5, 0.75, 0.9, 0.95, 0.99, 0.999 };

        static string F(double x, int d = 1) => x.ToString("F" + d, CultureInfo.InvariantCulture);

        static readonly (string Nom, Politique Politique)[] PROFILS =
        {
            ("passif", POLITIQUE_PAR_DEFAUT with
            {
                AcheterLesAmeliorations = AcheterLeSejourDAbord,
                PartDuManaPourUnBonus = 0.5,
                PartirEnExpedition = true,
            }),
            ("actif (1 toucher/s)", POLITIQUE_PAR_DEFAUT with
            {
                AcheterLesAmeliorations = AcheterLeSejourDAbord,
                PartDuManaPourUnBonus = 0.5,
                PartirEnExpedition = true,
                ToucherParSeconde = 1,
            }),
            ("relâché (relevé / 4 h)", POLITIQUE_PAR_DEFAUT with
            {
                AcheterLesAmeliorations = AcheterLeSejourDAbord,
                PartDuManaPourUnBonus = 0.5,
                PartirEnExpedition = true,
                SecondesEntreReleves = 4 * 3600,
            }),
        };

        sealed class Ligne
        {
            public double Seuil;
            public int Vies;
            public int? Fond;
            public double ActifAuFond, EcouleAuFond, PremiereVie, VieMoyenne, ContenanceParVie, Souffle;
            public int? NonConvergent;
        }

        static Ligne Mesurer(Politique profil, double seuil)
        {
            var politique = profil with { FractionDeSaturationPourRenaitre = seuil };
            var resultat = Simuler(CYCLES_AU_PLUS, politique, GRAINE);
            var cycles = resultat.Cycles;
            var fond = cycles.Select((c, i) => (c, i)).FirstOrDefault(x => x.c.PaliersOuverts >= Constantes.NOMBRE_DE_PALIERS);
            var vies = fond.c != null ? fond.i + 1 : cycles.Count;
            var ecoule = cycles.Take(vies).Sum(c => c.DureeEcouleeSecondes);
            // En présence continue, l'actif égale l'écoulé ; relâché, un pas actif par relevé.
            var partActive = resultat.SecondesEcoulees > 0 ? resultat.SecondesActives / resultat.SecondesEcoulees : 1;
            // La contenance fixée par vie, `1 + A` : moyenne géométrique du gain des vies jouées.
            var c = resultat.Etat.Permanent.ContenanceMana;
            var log = c.Exposant + Math.Log10(c.Mantisse) - Math.Log10(Constantes.CONTENANCE_INITIALE);
            return new Ligne
            {
                Seuil = seuil,
                Vies = cycles.Count,
                Fond = fond.c != null ? fond.i + 1 : (int?)null,
                EcouleAuFond = ecoule,
                ActifAuFond = ecoule * partActive,
                PremiereVie = cycles.Count > 0 ? cycles[0].DureeEcouleeSecondes : 0,
                VieMoyenne = vies > 0 ? ecoule / vies : 0,
                ContenanceParVie = cycles.Count > 0 ? Math.Pow(10, log / cycles.Count) : 0,
                Souffle = cycles.Take(vies).Sum(c => c.SouffleGagne.ToNumber()),
                NonConvergent = resultat.CycleNonConvergent,
            };
        }

        [Test]
        public void Balayer_le_seuil_de_renaissance()
        {
            var texte = new StringBuilder();
            texte.AppendLine($"# Rester ou renaître (#115) — seuil de renaissance balayé, graine {GRAINE}, jusqu'au fond ({CYCLES_AU_PLUS} vies au plus)");
            foreach (var (nom, profil) in PROFILS)
            {
                texte.AppendLine();
                texte.AppendLine($"## Profil {nom}");
                texte.AppendLine();
                texte.AppendLine("| Seuil (part de A∞) | Fond à la vie | Écoulé jusqu'au fond (h) | Actif jusqu'au fond (h) | Vie 1 (h) | Vie moyenne (h) | Contenance ×/vie | Souffle jusqu'au fond |");
                texte.AppendLine("|---|---|---|---|---|---|---|---|");
                foreach (var seuil in SEUILS)
                {
                    var l = Mesurer(profil, seuil);
                    var fond = l.Fond?.ToString(CultureInfo.InvariantCulture) ?? $"jamais ({l.Vies} vies)";
                    if (l.NonConvergent != null) fond += $", vie {l.NonConvergent + 1} non convergente";
                    texte.AppendLine($"| {F(seuil, 3)} | {fond} | {F(l.EcouleAuFond / 3600)} | {F(l.ActifAuFond / 3600)} | " +
                                     $"{F(l.PremiereVie / 3600, 2)} | {F(l.VieMoyenne / 3600, 2)} | {F(l.ContenanceParVie, 2)} | {l.Souffle.ToString("0.###e0", CultureInfo.InvariantCulture)} |");
                }
            }

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "rester-ou-renaitre.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass(texte.ToString());
        }
    }
}
