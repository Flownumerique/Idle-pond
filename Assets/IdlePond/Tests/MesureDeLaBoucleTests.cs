using System;
using System.Globalization;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Simulateur;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>La partie simulée de la boucle des reliques (étape 2, 2026-12-27), sur le vrai noyau.</summary>
    [Parallelizable(ParallelScope.Children)]
    public class MesureDeLaBoucleTests
    {
        /// Ce que dure le jeu d'avant la boucle, jusqu'au dernier creux (`docs/etudes`, scénario actuel).
        const double HEURES_DU_JEU_D_AVANT = 12.5;

        static PartieDeLaBoucle Jouer(string nom, JoueurDeLaBoucle joueur)
        {
            var p = PartieSimulee.Jouer(joueur);
            FormattableString ligne = $"{nom} | {(p.AuFond ? "au fond" : "creux " + p.Etat.Permanent.ProfondeurMaxAtteinte)} à {p.Heures:0.0} h | {p.Vies.Count} vies, max {p.Vies.Max(v => v.Secondes) / 60:0} min | vides {p.ViesVides} | reliques {p.Etat.Permanent.ReliquesTrouvees.Count}/24 | savoirs {BoucleDesReliques.Acquis(p.Etat).Savoirs.Count}/{RegistreDesSavoirs.Tous.Count}, reste {BoucleDesReliques.Acquis(p.Etat).Savoir} | eaux {string.Join(" ", p.Eaux.Select(x => FormattableString.Invariant($"{x.Key} {x.Value.Rencontre:0.0}>{x.Value.Accueil:0.0}")))} | corail {BoucleDesReliques.Acquis(p.Etat).Corail.Count}/{RegistreDuCorail.Finis.Count} + {CorailNourri.NiveauxDeNoyaux(p.Etat)} niveaux, reste {BoucleDesReliques.Acquis(p.Etat).Fragments} | {string.Join(" · ", p.LieuxAtteints.Select(l => l.Key + " " + l.Value.ToString("0.0", CultureInfo.InvariantCulture)))}";
            TestContext.WriteLine(ligne.ToString(CultureInfo.InvariantCulture));
            return p;
        }

        [Test]
        public void Un_joueur_attentif_finit_sans_vie_vide_et_pas_plus_vite_qu_avant()
        {
            var p = Jouer("attentif", new JoueurDeLaBoucle());
            Assert.That(p.AuFond);
            Assert.That(p.Heures, Is.InRange(HEURES_DU_JEU_D_AVANT, 28));
            // Quelques vies sans rien de neuf ne gênent pas (l'auteur, 2026-12-30).
            Assert.That(p.ViesVides, Is.LessThanOrEqualTo(3));
        }

        /// Aucune façon de dépenser son savoir n'est un piège, et l'eau basse arrive dans toutes.
        [TestCase(VoieDuSavoir.CeQuiRapporte), TestCase(VoieDuSavoir.Hasard), TestCase(VoieDuSavoir.Ameliorations)]
        public void Toute_facon_de_depenser_son_savoir_mene_au_fond(VoieDuSavoir voie)
        {
            var p = Jouer("savoir " + voie, new JoueurDeLaBoucle(Voie: voie));
            Assert.That(p.AuFond);
            Assert.That(p.Heures, Is.LessThan(35));
            Assert.That(p.Eaux.Keys, Does.Contain(Eaux.BASSE));
        }

        /// Le corail se choisit : aucune branche n'est un piège, et aucune n'en vient à bout avant le fond.
        [TestCase(VoieDuCorail.Noeuds, null), TestCase(VoieDuCorail.Noyaux, null)]
        [TestCase(VoieDuCorail.MoinsCher, BrancheDeCorail.Reliques), TestCase(VoieDuCorail.MoinsCher, BrancheDeCorail.Fouille), TestCase(VoieDuCorail.MoinsCher, BrancheDeCorail.Mare)]
        [TestCase(VoieDuCorail.MoinsCher, BrancheDeCorail.Voyages), TestCase(VoieDuCorail.MoinsCher, BrancheDeCorail.Oeuf)]
        public void Toute_facon_de_nourrir_le_corail_mene_au_fond(VoieDuCorail voie, BrancheDeCorail? branche)
        {
            var p = Jouer($"corail {voie} {branche}", new JoueurDeLaBoucle(Corail: voie, BrancheDAbord: branche));
            Assert.That(p.AuFond);
            Assert.That(p.Heures, Is.LessThan(35));
            Assert.That(p.HeureDuCorail, Is.Null);
        }

        [Test]
        public void Sans_voyage_la_partie_s_arrete_avant_la_Fosse()
        {
            var p = Jouer("sans voyage", new JoueurDeLaBoucle(Voyage: false, HeuresMax: 20));
            Assert.That(p.Etat.Permanent.ProfondeurMaxAtteinte, Is.LessThanOrEqualTo(Noyau.Donnees.Assises.ParId("fosse").IndexPremierPalier));
        }

        [Test]
        public void Qui_brise_tout_pendant_huit_vies_finit_quand_meme()
        {
            var p = Jouer("brise d'abord", new JoueurDeLaBoucle(ViesOuIlBrise: 8));
            Assert.That(p.AuFond);
        }

        [Test]
        public void Qui_ne_sacrifie_jamais_un_lieu_important_finit_quand_meme()
        {
            var p = Jouer("prudent", new JoueurDeLaBoucle(PartPerdueAuMur: 0.6));
            Assert.That(p.AuFond);
        }

        /// Une partie d'avant la boucle y entre, renaît, et retrouve son record. Les voyages, les reliques
        /// et les savoirs qu'elle n'avait pas doivent l'y ramener, pas la punir.
        [TestCase("saumure"), TestCase("fond")]
        public void Une_partie_avancee_retrouve_son_record_en_trois_vies(string nom)
        {
            var fichier = JObject.Parse(File.ReadAllText(Path.GetFullPath($"outils/recette/parties/{nom}.json")));
            var depart = Persistance.Deserialiser(new SaveSerialisee((int)fichier["versionSave"], (JObject)fichier["contenu"]),
                Reducteur.EtatInitial(1, Noyau.Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true }));
            var record = depart.Permanent.ProfondeurMaxAtteinte;
            var p = PartieSimulee.Jouer(new JoueurDeLaBoucle(ViesMax: 3), Renaissance.Renaitre(depart));
            TestContext.WriteLine($"{nom} : record {record} ; {BoucleDesReliques.Acquis(depart).Savoirs.Count} savoirs en entrant ; vies : "
                + string.Join(" · ", p.Vies.Select(v => FormattableString.Invariant($"creux {v.Creux} en {v.Secondes / 60:0} min"))));
            Assert.That(p.Vies.Take(3).Max(v => v.Creux), Is.GreaterThanOrEqualTo(record));
        }
    }
}
