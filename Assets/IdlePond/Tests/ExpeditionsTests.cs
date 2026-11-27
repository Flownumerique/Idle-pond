using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>Partir en expédition — spec 2026-11-27 « les expéditions et les reliques ».</summary>
    public class ExpeditionsTests
    {
        static string Noue => Assises.Toutes[0].Id;
        static string Gour => Assises.Toutes[1].Id;
        static Espece Epinoche => Especes.ParId("epinoche");
        static Espece Chabot => Especes.ParId("chabot");
        static Espece Vairon => Especes.ParId("vairon");

        [Test]
        public void Avant_la_percee_on_ne_part_pas()
        {
            var etat = Reducteur.EtatInitial(1);
            Assert.IsFalse(Expeditions.Debloquees(etat));
            Assert.AreSame(etat, Reducteur.PartirEnExpedition(etat, "vairon", Noue));
        }

        [Test]
        public void Une_tribu_du_Gour_va_au_Gour_et_a_la_Noue()
        {
            var etat = EtatDeTravail.Creer();
            Assert.IsTrue(Expeditions.Debloquees(etat));
            CollectionAssert.AreEqual(new[] { Noue, Gour }, Expeditions.LieuxCompatibles(etat, Chabot).Select(a => a.Id).ToArray());
            CollectionAssert.AreEqual(new[] { Noue }, Expeditions.LieuxCompatibles(etat, Vairon).Select(a => a.Id).ToArray());
        }

        [Test]
        public void Partir_fige_le_mana_promis_et_la_duree()
        {
            var avant = EtatDeTravail.Creer();
            var apres = Reducteur.PartirEnExpedition(avant, "epinoche", Gour);
            var attendu = Economie.ProductionDeLEspece(avant, Epinoche).Mul(7200).Mul(1.2);
            Assert.AreEqual(attendu.ToString(), apres.Cycle.Expedition.ManaPromis.ToString());
            Assert.AreEqual(7200, apres.Cycle.Expedition.SecondesRestantes);
            Assert.IsTrue(Expeditions.EnVoyage(apres, "epinoche"));
        }

        [Test]
        public void En_voyage_la_tribu_ne_produit_plus()
        {
            var avant = EtatDeTravail.Creer();
            var apres = Reducteur.PartirEnExpedition(avant, "epinoche", Gour);
            Assert.AreEqual("0", Economie.ProductionDeLEspece(apres, Epinoche).ToString());
            foreach (var e in Especes.Toutes.Where(e => e.Id != "epinoche"))
                Assert.AreEqual(Economie.ProductionDeLEspece(avant, e).ToString(), Economie.ProductionDeLEspece(apres, e).ToString(), e.Id);
        }

        [Test]
        public void Une_seule_expedition_a_la_fois()
        {
            var en = Reducteur.PartirEnExpedition(EtatDeTravail.Creer(), "epinoche", Gour);
            Assert.AreSame(en, Reducteur.PartirEnExpedition(en, "vairon", Noue));
        }

        [Test]
        public void Les_departs_refuses_rendent_le_meme_etat()
        {
            var etat = EtatDeTravail.Creer();
            Assert.AreSame(etat, Reducteur.PartirEnExpedition(etat, "vairon", Gour));
            var sans = etat with { Cycle = etat.Cycle with { Especes = etat.Cycle.Especes.Where(p => p.Key != "epinoche").ToDictionary(p => p.Key, p => p.Value) } };
            Assert.AreSame(sans, Reducteur.PartirEnExpedition(sans, "epinoche", Gour));
            var ferme = etat with { Cycle = etat.Cycle with { PaliersOuverts = Assises.Toutes[1].IndexPremierPalier } };
            Assert.AreSame(ferme, Reducteur.PartirEnExpedition(ferme, "vairon", Gour));
        }

        [Test]
        public void Le_mana_promis_ne_bouge_plus()
        {
            var en = Reducteur.PartirEnExpedition(EtatDeTravail.Creer(), "epinoche", Gour);
            var mieux = Reducteur.Ameliorer(en, "epinoche");
            Assert.AreEqual(en.Cycle.Expedition.ManaPromis.ToString(), mieux.Cycle.Expedition.ManaPromis.ToString());
        }
    }
}
