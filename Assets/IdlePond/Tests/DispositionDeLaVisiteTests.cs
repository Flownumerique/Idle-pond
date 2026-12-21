using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    public class DispositionDeLaVisiteTests
    {
        [TestCase(1920, 900, 420, 160)]
        [TestCase(390, 600, 170, 140)]
        [TestCase(844, 220, 210, 110)]
        [TestCase(1024, 600, 260, 160)]
        [TestCase(320, 400, 180, 160)]
        public void Les_commandes_tiennent_dans_le_cadre_sans_passer_sur_les_informations(
            double largeur, double hauteur, double commandes, double info)
        {
            var scene = new RectangleDeLaVisite(160, 80, largeur, hauteur);
            var informations = new RectangleDeLaVisite(172, 92, info, 120);
            var bloc = DispositionDeLaVisite.Placer(scene, informations, commandes, commandes / 2, 12, scene.Bas - 60);
            Assert.That(bloc.X, Is.GreaterThanOrEqualTo(scene.X));
            Assert.That(bloc.Droite, Is.LessThanOrEqualTo(scene.Droite));
            Assert.That(bloc.Y, Is.GreaterThanOrEqualTo(scene.Y));
            Assert.That(bloc.Bas, Is.LessThanOrEqualTo(scene.Bas - 60));
            Assert.That(bloc.Largeur, Is.GreaterThan(0));
            Assert.That(bloc.Hauteur, Is.GreaterThan(0));
            Assert.That(bloc.X >= informations.Droite || bloc.Y >= informations.Bas, Is.True);
        }

        [Test]
        public void Un_volet_qui_retrecit_le_cadre_ne_modifie_pas_le_souhait_de_largeur()
        {
            var petit = new RectangleDeLaVisite(0, 0, 320, 500);
            var info = new RectangleDeLaVisite(10, 10, 210, 100);
            var etroit = DispositionDeLaVisite.Placer(petit, info, 420, 210, 10, 450);
            Assert.That(etroit.Y, Is.GreaterThanOrEqualTo(info.Bas));
            var grand = DispositionDeLaVisite.Placer(petit with { Largeur = 1000 }, info, 420, 210, 10, 450);
            Assert.That(grand.Largeur, Is.EqualTo(420));
            Assert.That(grand.Y, Is.EqualTo(10));
        }

        [Test]
        public void Une_information_masquee_et_une_scene_vide_n_inventent_pas_de_place()
        {
            var vide = DispositionDeLaVisite.Placer(new RectangleDeLaVisite(0, 0, 0, 0), null, 420, 210, 12, 0);
            Assert.That(vide.Largeur, Is.Zero);
            Assert.That(vide.Hauteur, Is.Zero);
            var scene = new RectangleDeLaVisite(0, 0, 600, 300);
            var bloc = DispositionDeLaVisite.Placer(scene, null, 420, 210, 12, 200);
            Assert.That(bloc.Y, Is.EqualTo(12));
            Assert.That(bloc.Bas, Is.EqualTo(188));
        }
    }
}
