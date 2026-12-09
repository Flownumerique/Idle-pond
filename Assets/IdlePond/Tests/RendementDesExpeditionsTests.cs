using System;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le rendement variable des expéditions (#65, décidé le 2026-12-09) : R entier de 95 à 125,
    /// équiprobable, tiré au départ sans avancer le PRNG, enregistré, dit au retour ; reliques
    /// inchangées ; anciens voyages honorés. Spec `2026-11-27-expeditions-et-reliques-design.md`,
    /// amendement ; étude `docs/etudes/RENDEMENT-EXPEDITIONS.md`.
    /// </summary>
    public class RendementDesExpeditionsTests
    {
        static string Gour => Assises.Toutes[1].Id;
        static Espece Epinoche => Especes.ParId("epinoche");

        static EtatJeu Pret(uint graine) =>
            EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()) with { Prng = new EtatPrng(graine) };

        [Test]
        public void La_plage_est_celle_decidee()
        {
            Assert.AreEqual(95, Constantes.RENDEMENT_MIN_POURCENT);
            Assert.AreEqual(125, Constantes.RENDEMENT_MAX_POURCENT);
        }

        [Test]
        public void Le_rendement_reste_dans_la_plage_et_couvre_chaque_entier()
        {
            var vus = new int[31];
            var etat = Pret(1);
            for (uint g = 0; g < 31_000; g++)
            {
                var r = Expeditions.RendementAuDepart(etat with { Prng = new EtatPrng(g * 2654435761u) });
                Assert.That(r, Is.InRange(95, 125));
                vus[r - 95] += 1;
            }
            Assert.That(vus.All(n => n > 0), "chaque entier de 95 à 125 sort");
        }

        [Test, Description("équiprobable : moyenne ≈ 110, χ² raisonnable sur 31 classes")]
        public void Le_rendement_est_equiprobable()
        {
            const int n = 62_000;
            var vus = new int[31];
            var etat = Pret(1);
            var prng = new EtatPrng(7);
            double somme = 0;
            for (var i = 0; i < n; i++)
            {
                var r = Expeditions.RendementAuDepart(etat with { Prng = prng });
                vus[r - 95] += 1;
                somme += r;
                prng = Prng.Tirer(prng).Suivant; // une arrivée fait avancer le flux d'un cran au moins
            }
            Assert.AreEqual(110, somme / n, 0.2);
            var attendu = n / 31.0;
            var khi2 = vus.Sum(o => (o - attendu) * (o - attendu) / attendu);
            Assert.Less(khi2, 70, "30 degrés de liberté : au-delà de 70, la loi n'est plus uniforme");
        }

        [Test]
        public void Partir_n_avance_pas_le_prng_et_fige_r_et_b()
        {
            var avant = Pret(424242);
            var apres = Reducteur.PartirEnExpedition(avant, "epinoche", Gour);
            Assert.AreEqual(avant.Prng, apres.Prng, "le départ ne tire rien dans le flux du noyau");
            var e = apres.Cycle.Expedition;
            Assert.AreEqual(Expeditions.RendementAuDepart(avant), e.RendementPourcent);
            Assert.AreEqual(Expeditions.Base(avant, Epinoche, Assises.ParId(Gour)).ToString(), e.Base.Value.ToString());
            Assert.AreEqual(e.Base.Value.Mul(e.RendementPourcent.Value / 100.0).ToString(), e.ManaPromis.ToString());
        }

        [Test, Description("pas de reroll : renaître ou recharger puis repartir redonne le même R")]
        public void Repartir_sans_arrivee_redonne_le_meme_rendement()
        {
            var avant = Pret(99);
            var premier = Reducteur.PartirEnExpedition(avant, "epinoche", Gour).Cycle.Expedition.RendementPourcent;
            var annule = avant with { Cycle = avant.Cycle with { Expedition = null } };
            var second = Reducteur.PartirEnExpedition(annule, "chabot", Gour);
            if (second.Cycle.Expedition != null)
                Assert.AreEqual(premier, second.Cycle.Expedition.RendementPourcent);
            var recharge = Persistance.Deserialiser(Persistance.Serialiser(avant), Reducteur.EtatInitial(0));
            Assert.AreEqual(premier, Reducteur.PartirEnExpedition(recharge, "epinoche", Gour).Cycle.Expedition.RendementPourcent);
        }

        [Test]
        public void La_fourchette_va_de_95_a_125_pour_cent_de_b_et_contient_la_promesse()
        {
            var etat = Pret(5);
            var lieu = Assises.ParId(Gour);
            var b = Expeditions.Base(etat, Epinoche, lieu);
            var (bas, haut) = Expeditions.Fourchette(etat, Epinoche, lieu);
            Assert.AreEqual(b.Mul(0.95).ToString(), bas.ToString());
            Assert.AreEqual(b.Mul(1.25).ToString(), haut.ToString());
            var promis = Expeditions.ManaPromis(etat, Epinoche, lieu);
            Assert.IsFalse(promis.Lt(bas.Mul(0.999999)) || promis.Gt(haut.Mul(1.000001)));
        }

        [Test, Description("les tirages des reliques ne dépendent pas du rendement")]
        public void Les_reliques_ne_dependent_pas_du_rendement()
        {
            var partie = Reducteur.PartirEnExpedition(Pret(31337), "epinoche", Gour);
            var e = partie.Cycle.Expedition;
            var autre = partie with { Cycle = partie.Cycle with { Expedition = e with { RendementPourcent = e.RendementPourcent == 95 ? 125 : 95 } } };
            var (a, ra) = Expeditions.Arriver(partie);
            var (b, rb) = Expeditions.Arriver(autre);
            Assert.AreEqual(ra.Relique, rb.Relique);
            Assert.AreEqual(a.Prng, b.Prng);
        }

        [Test]
        public void Le_retour_dit_le_rendement()
        {
            var partie = Reducteur.PartirEnExpedition(Pret(2024), "epinoche", Gour);
            var (_, retour) = Expeditions.Arriver(partie);
            Assert.AreEqual(partie.Cycle.Expedition.RendementPourcent, retour.RendementPourcent);
            Assert.AreEqual(partie.Cycle.Expedition.ManaPromis.ToString(), retour.Mana.ToString());
        }

        [Test, Description("migration : un voyage parti avant garde sa promesse et ne s'invente pas de rendement")]
        public void Un_ancien_voyage_est_honore_tel_quel()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with { Cycle = etat.Cycle with { Expedition = new EtatExpedition("chabot", "gour", 600, Decimal.Parse("4.2e6")) } };
            var save = Persistance.Serialiser(etat);
            StringAssert.DoesNotContain("rendementPourcent", save.Contenu.ToString());
            var relu = Persistance.Deserialiser(save, Reducteur.EtatInitial(0));
            Assert.IsNull(relu.Cycle.Expedition.RendementPourcent);
            Assert.IsNull(relu.Cycle.Expedition.Base);
            Assert.AreEqual(Decimal.Parse("4.2e6").ToString(), relu.Cycle.Expedition.ManaPromis.ToString());
            var (_, retour) = Expeditions.Arriver(relu);
            Assert.IsNull(retour.RendementPourcent);
        }

        [Test]
        public void Un_nouveau_voyage_fait_l_aller_retour_de_la_save()
        {
            var partie = Reducteur.PartirEnExpedition(Pret(77), "epinoche", Gour);
            var relu = Persistance.Deserialiser(Persistance.Serialiser(partie), Reducteur.EtatInitial(0));
            var e = partie.Cycle.Expedition;
            Assert.AreEqual(e.RendementPourcent, relu.Cycle.Expedition.RendementPourcent);
            Assert.AreEqual(e.Base.Value.ToString(), relu.Cycle.Expedition.Base.Value.ToString());
            Assert.AreEqual(e.ManaPromis.ToString(), relu.Cycle.Expedition.ManaPromis.ToString());
        }

        [Test, Description("un rendement hors plage lu dans une save est ignoré, pas inventé")]
        public void Un_rendement_hors_plage_est_ignore()
        {
            var partie = Reducteur.PartirEnExpedition(Pret(77), "epinoche", Gour);
            var save = Persistance.Serialiser(partie);
            var contenu = (Newtonsoft.Json.Linq.JObject)save.Contenu.DeepClone();
            contenu["cycle"]["expedition"]["rendementPourcent"] = 400;
            var relu = Persistance.Deserialiser(save with { Contenu = contenu }, Reducteur.EtatInitial(0));
            Assert.IsNull(relu.Cycle.Expedition.RendementPourcent);
            Assert.AreEqual(partie.Cycle.Expedition.ManaPromis.ToString(), relu.Cycle.Expedition.ManaPromis.ToString());
        }
    }
}
