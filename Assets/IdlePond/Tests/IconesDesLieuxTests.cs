using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le panneau Mare refait (2026-12-21) : une icône pixel et une couleur par lieu, sur chaque
    /// tribu et chaque amélioration, pour reconnaître le lieu sans le lire.
    public class IconesDesLieuxTests
    {
        static readonly string[] LIEUX = { "noue", "gour", "aven", "fosse", "faille", "saumure" };

        [Test]
        public void Chaque_lieu_a_son_icone_de_douze_sur_douze()
        {
            foreach (var lieu in LIEUX)
            {
                var grille = Icones.DuLieu(lieu);
                Assert.That(grille, Has.Length.EqualTo(12), lieu);
                Assert.That(grille.All(l => l.Length == 12 && l.All(c => c == '.' || c == '#')), Is.True, lieu);
                Assert.That(grille, Is.Not.SameAs(Icones.ESPECES), lieu);
            }
            Assert.That(LIEUX.Select(l => string.Join("", Icones.DuLieu(l))).Distinct().Count(), Is.EqualTo(LIEUX.Length), "toutes différentes");
        }

        [Test]
        public void Les_lieux_du_jeu_sont_tous_couverts()
        {
            foreach (var assise in Assises.Toutes.Where(a => a.IndexPremierPalier < Assises.PALIERS_LIVRES))
                Assert.That(LIEUX, Does.Contain(assise.Id));
        }

        [Test]
        public void Un_lieu_inconnu_garde_l_icone_des_especes() =>
            Assert.That(Icones.DuLieu("nulle-part"), Is.SameAs(Icones.ESPECES));

        [Test]
        public void Couleurs_distinctes() =>
            Assert.That(LIEUX.Select(Icones.CouleurDuLieu).Distinct().Count(), Is.EqualTo(LIEUX.Length));
    }
}
