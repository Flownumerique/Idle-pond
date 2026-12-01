using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Les reliques — spec 2026-11-27 « les expéditions et les reliques ». Un registre
    /// figé : six reliques, trois par lieu jouable, dont une venue d'un exploit.
    /// </summary>
    public class ReliquesTests
    {
        [Test]
        public void Trois_reliques_par_lieu_jouable()
        {
            Assert.AreEqual(3 * Assises.ASSISES_LIVREES, Reliques.Toutes.Count);
            for (var rang = 0; rang < Assises.ASSISES_LIVREES; rang++)
            {
                var lieu = Assises.Toutes[rang].Id;
                var duLieu = Reliques.DuLieu(lieu);
                Assert.AreEqual(2, duLieu.Count(r => r.Source == SourceDeRelique.Expedition), lieu);
                Assert.AreEqual(1, duLieu.Count(r => r.Source == SourceDeRelique.Exploit), lieu);
                Assert.AreEqual(Reliques.DExploit(lieu), duLieu.Single(r => r.Source == SourceDeRelique.Exploit));
            }
        }

        [Test]
        public void Les_ids_sont_uniques_et_ont_un_texte()
        {
            Assert.AreEqual(Reliques.Toutes.Count, Reliques.Toutes.Select(r => r.Id).Distinct().Count());
            foreach (var relique in Reliques.Toutes)
            {
                Assert.IsTrue(Textes.NOM_DES_RELIQUES.TryGetValue(relique.Id, out var texte), relique.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(texte.Nom), relique.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(texte.Texte), relique.Id);
                Assert.AreSame(relique, Reliques.ParId(relique.Id));
            }
        }

        [Test]
        public void Une_relique_d_expedition_nomme_des_tribus_compatibles()
        {
            foreach (var relique in Reliques.Toutes.Where(r => r.Source == SourceDeRelique.Expedition))
            {
                var lieu = Assises.ParId(relique.Assise);
                Assert.IsNotEmpty(relique.Tribus, relique.Id);
                foreach (var tribu in relique.Tribus)
                {
                    var rang = Especes.ParId(tribu).Rang;
                    var rangDuLieu = Assises.ParId(Especes.ParId(tribu).Assise).Rang;
                    Assert.That(rangDuLieu == lieu.Rang || rangDuLieu == lieu.Rang + 1, $"{relique.Id} / {tribu} ({rang})");
                }
            }
        }

        [Test]
        public void Une_relique_d_exploit_ne_nomme_aucune_tribu()
        {
            foreach (var relique in Reliques.Toutes.Where(r => r.Source == SourceDeRelique.Exploit))
                Assert.IsEmpty(relique.Tribus, relique.Id);
        }

        [Test]
        public void Les_effets_restent_modestes()
        {
            foreach (var relique in Reliques.Toutes)
                Assert.That(relique.Multiplicateur, Is.InRange(1.10, 1.25), relique.Id);
        }

        [Test]
        public void Les_graines_d_expedition()
        {
            CollectionAssert.AreEqual(new[] { 2400.0, 7200.0, 21600.0, 43200.0, 64800.0, 86400.0 }, Constantes.DUREES_D_EXPEDITION_SECONDES);
            CollectionAssert.AreEqual(new[] { 0.3, 0.3, 0.3, 0.3, 0.3, 0.3 }, Constantes.CHANCES_DE_RELIQUE);
            Assert.AreEqual(1.2, Constantes.PART_DU_MANA_D_EXPEDITION);
        }

        [Test]
        public void La_cible_de_chaque_relique_est_coherente_avec_sa_portee()
        {
            foreach (var relique in Reliques.Toutes)
            {
                switch (relique.Portee)
                {
                    case PorteeDeRelique.Tribu:
                        Assert.IsNotNull(Especes.ParId(relique.Cible), relique.Id);
                        break;
                    case PorteeDeRelique.Lieu:
                        Assert.IsTrue(Assises.Toutes.Any(a => a.Id == relique.Cible), relique.Id);
                        break;
                    default:
                        Assert.IsNull(relique.Cible, relique.Id);
                        break;
                }
            }
        }
    }
}
