using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    public class SelectionSurUneCarteTests
    {
        [Test]
        public void Un_toucher_ne_choisit_qu_une_fois_au_relachement()
        {
            var selection = new SelectionSurUneCarte(8);
            Assert.That(selection.Relacher(1, 100, 100), Is.False, "aucun appui");
            selection.Appuyer(1, 100, 100);
            Assert.That(selection.Relacher(1, 100, 100), Is.True);
            Assert.That(selection.Relacher(1, 100, 100), Is.False, "aucun double choix");
        }

        [TestCase(0, 0, true)]
        [TestCase(7.9, 0, true)]
        [TestCase(8, 0, false)]
        [TestCase(9, 0, false)]
        [TestCase(6, 6, false)]
        public void Le_relachement_verifie_aussi_le_deplacement_sans_dernier_Move(double x, double y, bool choisi)
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 0, 0);
            Assert.That(selection.Relacher(1, x, y), Is.EqualTo(choisi));
        }

        [Test]
        public void Revenir_au_point_de_depart_n_efface_pas_un_glissement()
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 100, 100);
            selection.Deplacer(1, 130, 100);
            selection.Deplacer(1, 100, 100);
            Assert.That(selection.Relacher(1, 100, 100), Is.False);
        }

        [TestCase(1, 2)]
        [TestCase(2, 1)]
        public void Deux_doigts_ne_choisissent_pas_quel_que_soit_l_ordre_de_relachement(int premier, int dernier)
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 100, 100);
            selection.Appuyer(2, 100, 100);
            Assert.That(selection.Relacher(premier, 100, 100), Is.False);
            Assert.That(selection.Relacher(dernier, 100, 100), Is.False);
            selection.Appuyer(1, 100, 100);
            Assert.That(selection.Relacher(1, 100, 100), Is.True, "le geste suivant reste disponible");
        }

        [Test]
        public void Un_relachement_etranger_ne_consomme_pas_l_appui()
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 100, 100);
            selection.Deplacer(9, 500, 500);
            Assert.That(selection.Relacher(9, 500, 500), Is.False);
            Assert.That(selection.Relacher(1, 100, 100), Is.True);
        }

        [Test]
        public void Une_annulation_ignore_le_relachement_et_permet_un_nouvel_appui()
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 100, 100);
            selection.Annuler();
            Assert.That(selection.Relacher(1, 100, 100), Is.False);
            selection.Appuyer(1, 100, 100);
            Assert.That(selection.Relacher(1, 100, 100), Is.True);
        }

        [Test]
        public void Un_nouvel_appui_remplace_un_relachement_absorbe_par_le_defilement()
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 100, 100);
            selection.Deplacer(1, 100, 200);
            selection.Appuyer(1, 100, 100);
            Assert.That(selection.Relacher(1, 100, 100), Is.True);
        }

        [Test]
        public void Renouveler_un_appui_pendant_un_pincement_ne_reactive_pas_la_selection()
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, 100, 100);
            selection.Appuyer(2, 100, 100);
            selection.Appuyer(1, 100, 100);
            Assert.That(selection.Relacher(2, 100, 100), Is.False);
            Assert.That(selection.Relacher(1, 100, 100), Is.False);
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Une_position_illisible_ne_choisit_rien(double invalide)
        {
            var selection = new SelectionSurUneCarte(8);
            selection.Appuyer(1, invalide, 100);
            Assert.That(selection.Relacher(1, 100, 100), Is.False);
            selection.Appuyer(1, 100, 100);
            Assert.That(selection.Relacher(1, 100, invalide), Is.False);
        }
    }
}
