using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le volet de gestion (navigation du 2026-12-08, ticket #26) : trois hauteurs, une
    /// mémoire de session, l'épingle au PC.
    public class VoletTests
    {
        [SetUp, TearDown]
        public void Oublier() => Volet.Oublier();

        [Test]
        public void Trois_hauteurs_dans_l_ordre_et_la_mare_garde_toujours_de_l_eau()
        {
            Assert.That(Volet.Part(HauteurDuVolet.Compact), Is.LessThan(Volet.Part(HauteurDuVolet.Intermediaire)));
            Assert.That(Volet.Part(HauteurDuVolet.Intermediaire), Is.LessThan(Volet.Part(HauteurDuVolet.Etendu)));
            Assert.That(Volet.Part(HauteurDuVolet.Etendu), Is.LessThanOrEqualTo(0.8f), "un cinquième d'eau au moins");
            Assert.That(Volet.Part(HauteurDuVolet.Intermediaire), Is.EqualTo(0.58f), "l'intermédiaire est le volet d'avant");
            Assert.That(Volet.CLASSES_DE_HAUTEUR, Is.Unique);
        }

        [Test]
        public void Agrandir_et_reduire_s_arretent_aux_bords()
        {
            Assert.That(Volet.Plus(HauteurDuVolet.Etendu), Is.EqualTo(HauteurDuVolet.Etendu));
            Assert.That(Volet.Moins(HauteurDuVolet.Compact), Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(Volet.Plus(HauteurDuVolet.Compact), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.Moins(HauteurDuVolet.Etendu), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.Suivante(HauteurDuVolet.Etendu), Is.EqualTo(HauteurDuVolet.Compact), "la poignée fait le tour");
        }

        [Test]
        public void Lacher_la_poignee_choisit_la_hauteur_la_plus_proche()
        {
            Assert.That(Volet.LaPlusProche(0.1f), Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(Volet.LaPlusProche(0.5f), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.LaPlusProche(0.75f), Is.EqualTo(HauteurDuVolet.Etendu));
            Assert.That(Volet.LaPlusProche(1.4f), Is.EqualTo(HauteurDuVolet.Etendu), "tirer trop loin ne couvre pas la mare");
            Assert.That(Volet.LaPlusProche(-1f), Is.EqualTo(HauteurDuVolet.Compact));
        }

        [Test]
        public void Epingle_le_volet_ne_se_referme_plus_en_retouchant_son_onglet()
        {
            Assert.That(Volet.SeFermeAuRetoucher(false), Is.True);
            Assert.That(Volet.SeFermeAuRetoucher(true), Is.False);
        }

        [Test]
        public void La_session_repart_de_l_intermediaire()
        {
            Volet.Hauteur = HauteurDuVolet.Etendu;
            Volet.Epingle = true;
            Volet.Replie = true;
            Volet.Oublier();
            Assert.That(Volet.Hauteur, Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.Epingle, Is.False);
            Assert.That(Volet.Replie, Is.False);
        }
    }
}
