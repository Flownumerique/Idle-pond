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

namespace IdlePond.Tests
{
    /// <summary>
    /// #164 — l'arbre des connaissances permanentes, mesuré (2026-12-12). Une MESURE : `Explicit`,
    /// elle écrit `Logs/mesures/connaissances.md`.
    ///
    /// Trois questions :
    /// - à quelle vie chaque nœud tombe, pour un joueur passif et pour un joueur qui touche
    ///   (Finding 9 le disait en novembre, avant le refuge, l'Aven et le séjour) ;
    /// - combien de gestes chaque vie demande, et combien sont des gestes de REDESCENTE (un creux
    ///   déjà ouvert dans une vie passée, une tribu déjà accueillie) : c'est ce que les verbes de
    ///   l'arbre peuvent retirer, et ce que la découverte doit garder ;
    /// - « connu » : `Automatismes.EstConnue` lisait la densité du creux (avant le 2026-12-14, #164 Q2), et une renaissance en laisse
    ///   sur TOUS les creux ouverts. Combien de tribus sont « connues » sans avoir jamais été
    ///   accueillies — que « Les habitudes tiennent » accueillerait donc sans premier geste ?
    ///
    /// Quinze vies, graine 7, refuge aménagé, Souffle dépensé le séjour d'abord.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDesConnaissancesTests
    {
        const int CYCLES = 15;
        const long GRAINE = 7;

        static string F(double x, int d = 2) => x.ToString("F" + d, CultureInfo.InvariantCulture);

        sealed class Gestes
        {
            public int CreuxNeufs, CreuxConnus, AccueilsNeufs, AccueilsConnus, Crans, Croissance;
            public int ConnuesJamaisAccueillies;
        }

        sealed class Course
        {
            public readonly Dictionary<string, int> VieDuNoeud = new Dictionary<string, int>();
            public readonly List<Gestes> ParVie = new List<Gestes>();
        }

        static Course Jouer(bool enTouchant)
        {
            var course = new Course();
            var dejaAccueillies = new HashSet<string>();
            EtatJeu avant = null;
            Gestes vie = null;

            void Observer(EtatJeu e)
            {
                var index = e.Permanent.NombreDeRenaissances;
                foreach (var n in e.Permanent.NoeudsTechnique)
                    if (!course.VieDuNoeud.ContainsKey(n)) course.VieDuNoeud[n] = index + 1;

                if (avant == null || avant.Permanent.NombreDeRenaissances != index)
                {
                    // Fin de la vie précédente : les tribus « connues » (creux chargé) qu'aucune vie
                    // n'a encore accueillies.
                    if (avant != null)
                        vie.ConnuesJamaisAccueillies = Especes.Toutes.Count(s =>
                            Automatismes.EstConnue(e, s) && !dejaAccueillies.Contains(s.Id));
                    vie = new Gestes();
                    course.ParVie.Add(vie);
                    // La première observation arrive après le premier relevé : ce qu'il a déjà
                    // accueilli (le vairon) l'a été pour de vrai.
                    if (avant == null)
                        foreach (var kv in e.Cycle.Especes)
                            if (kv.Value.Debloquee) dejaAccueillies.Add(kv.Key);
                    avant = e;
                    return;
                }

                for (var k = avant.Cycle.PaliersOuverts; k < e.Cycle.PaliersOuverts; k += 1)
                    if (Automatismes.PalierConnu(e, k)) vie.CreuxConnus += 1; else vie.CreuxNeufs += 1;
                vie.Croissance += Math.Max(0, e.Cycle.NiveauDuHeros - avant.Cycle.NiveauDuHeros);
                foreach (var kv in e.Cycle.Especes)
                {
                    avant.Cycle.Especes.TryGetValue(kv.Key, out var t0);
                    var t1 = kv.Value;
                    var neuve = t1.Debloquee && !(t0?.Debloquee ?? false);
                    if (neuve)
                    {
                        if (dejaAccueillies.Contains(kv.Key)) vie.AccueilsConnus += 1; else vie.AccueilsNeufs += 1;
                        dejaAccueillies.Add(kv.Key);
                    }
                    var depart = neuve ? Economie.NiveauDeDepart(e) : t0?.Niveau ?? 0;
                    vie.Crans += Math.Max(0, t1.Niveau - depart);
                }
                avant = e;
            }

            Func<EtatJeu, EtatJeu> souffle = enTouchant
                ? e => AcheterAuMieuxEnTouchant(AcheterLeSejourDAbord(e))
                : AcheterLeSejourDAbord;
            var politique = POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
                AcheterLesAmeliorations = souffle,
                ToucherParSeconde = enTouchant ? 1 : 0,
            };
            var resultat = Simuler(CYCLES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null);
            return course;
        }

        [Test]
        public void Mesurer_l_arbre_et_les_gestes()
        {
            var passif = Jouer(false);
            var actif = Jouer(true);
            var t = new StringBuilder();
            t.AppendLine("# L'arbre des connaissances, mesuré (#164)");
            t.AppendLine();
            t.AppendLine($"{CYCLES} vies, graine {GRAINE}, contenu complet, refuge aménagé, Souffle : le séjour d'abord. Actif : un toucher par seconde de présence.");
            t.AppendLine();
            t.AppendLine("## À quelle vie chaque nœud est appris");
            t.AppendLine();
            t.AppendLine("| Branche | Rang | Nœud | Passif | Actif |");
            t.AppendLine("|---|---|---|---|---|");
            foreach (var n in NoeudsTechnique.Tous.OrderBy(n => n.Branche).ThenBy(n => n.Rang))
                t.AppendLine($"| {n.Branche} | {n.Rang} | {n.Id} | {(passif.VieDuNoeud.TryGetValue(n.Id, out var p) ? p.ToString() : "jamais")} | " +
                             $"{(actif.VieDuNoeud.TryGetValue(n.Id, out var a) ? a.ToString() : "jamais")} |");
            t.AppendLine();
            foreach (var (nom, course) in new[] { ("passif", passif), ("actif", actif) })
            {
                t.AppendLine($"## Les gestes de chaque vie — {nom}");
                t.AppendLine();
                t.AppendLine("Creux et accueils : neufs (jamais faits) / de redescente (déjà faits dans une vie passée). « Connues jamais accueillies » : en fin de vie, tribus dont le creux est chargé mais qu'aucune vie n'a accueillies.");
                t.AppendLine();
                t.AppendLine("| Vie | Creux neufs | Creux de redescente | Accueils neufs | Accueils de redescente | Crans | Croissance | Connues jamais accueillies |");
                t.AppendLine("|---|---|---|---|---|---|---|---|");
                for (var i = 0; i < Math.Min(CYCLES, course.ParVie.Count); i += 1)
                {
                    var g = course.ParVie[i];
                    t.AppendLine($"| {i + 1} | {g.CreuxNeufs} | {g.CreuxConnus} | {g.AccueilsNeufs} | {g.AccueilsConnus} | {g.Crans} | {g.Croissance} | {g.ConnuesJamaisAccueillies} |");
                }
                t.AppendLine();
            }
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "connaissances.md"), t.ToString());
            TestContext.Out.WriteLine(t.ToString());
            Assert.Pass("Logs/mesures/connaissances.md");
        }
    }
}
