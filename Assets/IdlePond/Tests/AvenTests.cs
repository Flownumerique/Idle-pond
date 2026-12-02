using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// L'assise III, l'Aven (spec du 2026-12-01) : nommée, peuplée, livrée — le noyau et les textes.
    public class AvenTests
    {
        [Test]
        public void La_troisieme_assise_est_l_Aven_et_le_jeu_la_livre()
        {
            var aven = Assises.Toutes[2];
            Assert.That(aven.Id, Is.EqualTo("aven"));
            Assert.That(aven.TypeMana, Is.EqualTo("eclat"));
            Assert.That(aven.NombreDePaliers, Is.EqualTo(12));
            Assert.That(aven.IndexPremierPalier, Is.EqualTo(18));
            Assert.That(Assises.ASSISES_LIVREES, Is.GreaterThanOrEqualTo(3));
            Assert.That(Assises.PALIERS_LIVRES, Is.GreaterThanOrEqualTo(30), "au moins la Noue, le Gour et l'Aven");
            Assert.That(Textes.NOM_DES_ASSISES["aven"], Is.EqualTo("l’Aven"));
            Assert.That(Textes.DU_LIEU["aven"], Is.EqualTo("de l’Aven"));
            Assert.That(Textes.ArriveeDans("aven"), Does.StartWith("L’Aven"));
        }

        [Test]
        public void L_Aven_porte_la_neonelle_l_archer_la_hachette_et_le_torpillon()
        {
            var especes = Especes.DeLAssise("aven");
            Assert.That(especes.Select(e => e.Id), Is.EqualTo(new[] { "neonelle", "archer", "hachette", "torpillon" }),
                "de la plus petite à la plus puissante");
            Assert.That(especes.Select(e => e.Palier), Is.EqualTo(new[] { 18, 21, 24, 27 }));
            foreach (var espece in especes)
            {
                Assert.That(Textes.NOM_DES_ESPECES.ContainsKey(espece.Id), Is.True, espece.Id);
                Assert.That(Textes.TEXTES_DES_TRIBUS.ContainsKey(espece.Id), Is.True, espece.Id);
            }
        }

        [Test]
        public void Les_lieux_au_dela_restent_anonymes()
        {
            foreach (var lieu in Assises.Toutes.Skip(Assises.ASSISES_LIVREES))
            {
                Assert.That(lieu.Id, Does.StartWith("assise-"), "pas de nom avant d'être livré");
                Assert.That(Especes.DeLAssise(lieu.Id).All(e => e.Id.StartsWith("espece-")), Is.True, lieu.Id);
            }
        }

        [Test]
        public void Une_sauvegarde_d_avant_l_Aven_se_charge_avec_l_Aven()
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-aven-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dossier);
            try
            {
                var horloge = new HorlogeFigee(1_700_000_000_000L);
                var ancienne = Partie.NouvelEtat(horloge) with { LimiteDeContenu = 18 };
                Persistance.Sauvegarder(dossier, ancienne, horloge.MaintenantMs());
                var chargee = Persistance.Charger(dossier, horloge);
                Assert.That(chargee.Etat.LimiteDeContenu, Is.EqualTo(Assises.PALIERS_LIVRES), "une partie existante ne reste pas au fond du Gour");
            }
            finally
            {
                Directory.Delete(dossier, true);
            }
        }

        [Test]
        public void On_perce_vers_l_Aven_depuis_le_fond_du_Gour()
        {
            Assert.That(Economie.EstUnePercee(18), Is.True);
            var etat = Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);
            var aRallier = Economie.TribusARallierPourPercer(etat with { Cycle = etat.Cycle with { PaliersOuverts = 18 } });
            Assert.That(aRallier.Select(e => e.Assise).Distinct(), Is.EqualTo(new[] { "gour" }), "les tribus du Gour d'abord");
        }

        [Test]
        public void Chaque_espece_de_l_Aven_a_ses_seuils_et_le_fond_de_l_Aven_existe()
        {
            var ids = RegistreDesSucces.Tous.Select(s => s.Id).ToList();
            foreach (var espece in new[] { "neonelle", "archer", "hachette", "torpillon" })
                foreach (var seuil in new[] { 10, 25, 50, 100 })
                    Assert.That(ids, Does.Contain($"seuil-{espece}-{seuil}"));
            var fond = RegistreDesSucces.Tous.Single(s => s.Id == "franchissement-fond-de-l-aven");
            Assert.That(fond.Assise, Is.EqualTo("aven"));
            Assert.That(fond.Declencheur.Seuil, Is.EqualTo(30), "les trois lieux ouverts");
        }

        [Test]
        public void Chaque_succes_bonus_et_relique_de_l_Aven_a_ses_textes()
        {
            foreach (var succes in RegistreDesSucces.Tous.Where(s => s.Assise == "aven"))
            {
                var texte = Textes.DuSucces(succes.Id);
                Assert.That(texte, Is.Not.Null, succes.Id);
                Assert.That(texte.Nom, Is.Not.Empty, succes.Id);
                Assert.That(texte.Condition, Is.Not.Empty, succes.Id);
                Assert.That(texte.Rapport, Is.Not.Empty, succes.Id);
            }
            Assert.That(RegistreDesBonus.DuLieu("aven").Count, Is.EqualTo(4));
            foreach (var bonus in RegistreDesBonus.DuLieu("aven"))
                Assert.That(Textes.DuBonus(bonus.Id), Is.Not.SameAs(Textes.BONUS_INCONNU), bonus.Id);
            foreach (var relique in Reliques.DuLieu("aven"))
                Assert.That(Textes.NOM_DES_RELIQUES.ContainsKey(relique.Id), Is.True, relique.Id);
            Assert.That(Expeditions.DureeSecondes(Assises.Toutes[2]), Is.EqualTo(6 * 3600));
        }
    }
}
