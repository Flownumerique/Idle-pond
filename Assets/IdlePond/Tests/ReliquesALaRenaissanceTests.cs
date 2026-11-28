using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// Garder des reliques à la renaissance — spec 2026-11-27. Sans l'amélioration on perd
    /// tout ; chaque rang en laisse garder une de plus, et le dernier les garde toutes.
    /// </summary>
    public class ReliquesALaRenaissanceTests
    {
        static readonly string[] TROIS = { "relique-noue-1", "relique-noue-2", "relique-gour-1" };

        static EtatJeu AuRang(int rang, params string[] tenues)
        {
            var etat = EtatDeTravail.Creer();
            return etat with
            {
                Cycle = etat.Cycle with { Reliques = tenues },
                Permanent = etat.Permanent with
                {
                    AmeliorationsDeRenaissance = new Dictionary<string, int> { [AmeliorationsDeRenaissance.RELIQUES_ID] = rang },
                },
            };
        }

        [Test]
        public void Sans_amelioration_on_perd_tout()
        {
            var apres = Renaissance.Renaitre(AuRang(0, TROIS), TROIS);
            Assert.That(apres.Cycle.Reliques, Is.Empty);
            Assert.AreEqual(0, Renaissance.ReliquesGardables(AuRang(0)));
        }

        [Test]
        public void Au_rang_2_on_garde_les_deux_premieres_choisies()
        {
            var apres = Renaissance.Renaitre(AuRang(2, TROIS), new[] { "relique-gour-1", "relique-noue-1", "relique-noue-2" });
            Assert.That(apres.Cycle.Reliques, Is.EqualTo(new[] { "relique-gour-1", "relique-noue-1" }));
        }

        [Test]
        public void On_ne_garde_ni_une_relique_non_tenue_ni_un_id_inconnu()
        {
            var apres = Renaissance.Renaitre(AuRang(3, "relique-noue-1"),
                new[] { "relique-gour-2", "relique-inconnue", "relique-noue-1", "relique-noue-1" });
            Assert.That(apres.Cycle.Reliques, Is.EqualTo(new[] { "relique-noue-1" }));
        }

        [Test]
        public void Au_dernier_rang_on_garde_tout()
        {
            var etat = AuRang(Constantes.RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES, TROIS);
            Assert.AreEqual(int.MaxValue, Renaissance.ReliquesGardables(etat));
            Assert.That(Renaissance.Renaitre(etat, TROIS).Cycle.Reliques, Is.EqualTo(TROIS));
        }

        [Test]
        public void Une_renaissance_en_voyage_efface_l_expedition()
        {
            var etat = AuRang(1, TROIS);
            etat = etat with
            {
                Cycle = etat.Cycle with { Expedition = new EtatExpedition("epinoche", Assises.Toutes[1].Id, 5, new Decimal(1e9)) },
            };
            var apres = Renaissance.Renaitre(etat, TROIS);
            Assert.IsNull(apres.Cycle.Expedition);
            Assert.That(apres.Cycle.ManaCourant.ToString(), Is.EqualTo(Renaissance.CycleInitial().ManaCourant.ToString()));
            Assert.That(apres.Cycle.Reliques, Is.EqualTo(new[] { "relique-noue-1" }));
        }

        [Test]
        public void Les_politiques_du_simulateur_n_achetent_pas_la_garde()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with { Permanent = etat.Permanent with { Souffle = Decimal.Parse("1e30") } };
            Assert.AreEqual(0, Economie.RangDAmelioration(AcheterAuMieux(etat), AmeliorationsDeRenaissance.RELIQUES_ID));
            Assert.AreEqual(0, Economie.RangDAmelioration(AcheterAuMieuxEnTouchant(etat), AmeliorationsDeRenaissance.RELIQUES_ID));
            Assert.AreEqual(0, Economie.RangDAmelioration(AcheterLeSejourDAbord(etat), AmeliorationsDeRenaissance.RELIQUES_ID));
        }
    }
}
