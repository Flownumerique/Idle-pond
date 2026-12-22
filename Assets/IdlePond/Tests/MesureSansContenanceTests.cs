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
        const int VIES = 14;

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
            var departs = new StringBuilder();
            var vueALaVie = -1;
            var record = 0; var debutDeVie = 0.0; double? auRecord = null; var dernierCreux = 0.0; var paliersVus = 0;
            var rythme = new StringBuilder(); var compteurs = new StringBuilder(); var profondeurVue = 0; var heures = new StringBuilder();
            void Clore(EtatJeu fin)
            {
                if (vueALaVie < 0) return;
                rythme.AppendLine($"| {vueALaVie + 1} | {record} | {(auRecord is double r ? ((r - debutDeVie) / 60).ToString("0", CultureInfo.InvariantCulture) + " min" : "—")} | {paliersVus} | {((fin.TempsJeuSecondes - dernierCreux) / 60).ToString("0", CultureInfo.InvariantCulture)} min |");
                record = System.Math.Max(record, paliersVus);
            }
            EtatJeu derniere = null;
            var resultat = Simuler(VIES, politique, 1, etat =>
            {
                derniere = etat;
                if (etat.Permanent.NombreDeRenaissances != vueALaVie)
                {
                    Clore(etat);
                    if (vueALaVie >= 0) heures.AppendLine();
                    heures.Append($"- vie {etat.Permanent.NombreDeRenaissances + 1} (palier:minute) :");
                    debutDeVie = etat.TempsJeuSecondes; auRecord = null; dernierCreux = etat.TempsJeuSecondes; paliersVus = etat.Cycle.PaliersOuverts;
                    vueALaVie = etat.Permanent.NombreDeRenaissances;
                    var densite = Densite.Multiplicateur(etat);
                    var globaux = Economie.MultiplicateursGlobaux(etat).ToNumber();
                    departs.AppendLine($"| {vueALaVie + 1} | {Economie.ProductionTotaleParSeconde(etat).ToNumber():G3} | {densite:G3} | {Economie.MultiplicateurDeProfondeur(etat).ToNumber():G3} | {Economie.MultiplicateurDuHeros(etat):G3} | {Economie.MultiplicateurDesDrapeaux(etat):G3} | {globaux:G3} | {etat.Permanent.Souffle.ToNumber():G3} |");
                }
                var t = etat.TempsJeuSecondes;
                if (etat.Permanent.ProfondeurMaxAtteinte > profondeurVue)
                {
                    profondeurVue = etat.Permanent.ProfondeurMaxAtteinte;
                    etat.Permanent.CompteursTechnique.TryGetValue(BrancheTechnique.Amelioration, out var c);
                    compteurs.Append($" {profondeurVue}:{c:G2}");
                }
                if (etat.Cycle.PaliersOuverts > paliersVus) { paliersVus = etat.Cycle.PaliersOuverts; dernierCreux = t; heures.Append($" {paliersVus}:{(t - debutDeVie) / 60:0}"); }
                if (auRecord == null && paliersVus >= record) auRecord = t;
                if (gour == null && etat.Cycle.PaliersOuverts > premierGour) gour = t;
                if (aven == null && etat.Cycle.PaliersOuverts > premierAven) aven = t;
                if (fond == null && Economie.ToutEstCreuse(etat)) fond = t;
            });
            Clore(derniere);
            // Les offrandes (revue finale I3) : le joueur simulé ne dédie pas ; temps de chacune au pic
            // de la dernière vie, sans compter ce que les vies suivantes ajouteraient.
            var pic = resultat.Cycles[resultat.Cycles.Count - 1].ProductionPicParSeconde.ToNumber();
            var offrandes = new StringBuilder("Offrandes, minutes au pic de la dernière vie :");
            var total = 0.0;
            for (var k = 0; k < 8; k++)
            {
                var aLaPierre = derniere with { Permanent = derniere.Permanent with { Offrandes = k } };
                var minutes = Pierre.Prix(aLaPierre).ToNumber() / pic / 60;
                total += minutes;
                offrandes.Append($" {k + 1}:{minutes:0}");
            }
            offrandes.Append($" ; les huit : {total / 60:0.0} h");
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
            texte.AppendLine();
            texte.AppendLine("Au premier relevé de chaque vie : production, multiplicateurs, Souffle en banque.");
            texte.AppendLine();
            texte.AppendLine("| Vie | Production | Densité | Profondeur | Héros | Drapeaux | Globaux | Souffle |");
            texte.AppendLine("|---|---|---|---|---|---|---|---|");
            texte.Append(departs);
            texte.AppendLine();
            texte.AppendLine("Rythme de chaque vie : record des vies passées, temps pour le rejoindre, paliers atteints, temps passé sur le dernier palier.");
            texte.AppendLine();
            texte.AppendLine("| Vie | Record avant | Record rejoint en | Paliers | Sur le dernier |");
            texte.AppendLine("|---|---|---|---|---|");
            texte.Append(rythme);
            texte.AppendLine();
            texte.AppendLine(heures.ToString());
            texte.AppendLine();
            texte.AppendLine(offrandes.ToString());
            texte.AppendLine();
            texte.AppendLine("Mana dépensé en niveaux (compteur Amélioration), à chaque nouvelle profondeur :" + compteurs);
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "sans-contenance.md"),
                $"Réglage : creux ×{Constantes.CROISSANCE_DU_COUT_DE_CREUSER}, héritage ×{Constantes.HERITAGE_PAR_PALIER} par palier au-delà de {Constantes.MARGE_D_HERITAGE}\n\n" + texte);
        }
    }
}
