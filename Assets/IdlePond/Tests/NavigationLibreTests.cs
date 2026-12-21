using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    public class NavigationLibreTests
    {
        [TestCase(150, 168, 6)]
        [TestCase(390, 260, 6)]
        [TestCase(360, 170, 20)]
        public void Le_fond_garde_la_roche_a_creuser_et_la_derniere_bande(int largeur, int hauteur, int bandes)
        {
            var camera = new NavigationLibre();
            camera.Poser(225, -100000);
            var champ = camera.Avancer(1, largeur, hauteur, bandes, BordsDuDecor.ORDINAIRES, true, bandes + 1);
            var fond = -bandes * Gabarits.HAUTEUR_DE_BANDE;
            Assert.That(champ.Bas, Is.EqualTo(fond - Cadrage.RIVE_DE_ROCHE));
            Assert.That(champ.Haut, Is.GreaterThanOrEqualTo(fond + Gabarits.HAUTEUR_DE_BANDE));
            Assert.That(camera.CibleY, Is.EqualTo(fond + Gabarits.HAUTEUR_DE_BANDE / 2.0), "le souhait reste dans l'eau");
        }

        [TestCase(1)]
        [TestCase(6)]
        public void Un_grand_champ_part_de_la_surface_sans_ciel_vide(int bandes)
        {
            var camera = new NavigationLibre();
            camera.Poser(225, -1000);
            var champ = camera.Avancer(1, 756, 900, bandes, BordsDuDecor.ORDINAIRES, true, bandes + 1);
            Assert.That(champ.Haut, Is.EqualTo(0));
        }

        [Test]
        public void La_rive_cede_a_la_bande_et_n_invente_pas_de_roche()
        {
            var camera = new NavigationLibre();
            camera.Poser(225, -1000);
            var petit = camera.Avancer(1, 150, 84, 6, BordsDuDecor.ORDINAIRES, true, 7);
            Assert.That(petit.Bas, Is.EqualTo(-504));
            Assert.That(petit.Haut, Is.EqualTo(-420));
            var toutOuvert = camera.Avancer(1, 150, 168, 6, BordsDuDecor.ORDINAIRES, true, 6);
            Assert.That(toutOuvert.Bas, Is.EqualTo(-504), "pas de rive supplémentaire quand tout est ouvert");
        }

        [Test]
        public void Defiler_ne_deplace_pas_le_heros_et_reste_dans_le_monde_ouvert()
        {
            var camera = new NavigationLibre();
            var heros = new PromenadeDuHeros();
            heros.Replacer(new PointDeNage(225, -798));
            camera.Poser(225, -798, true, true);
            camera.Deplacer(-100000, 100000);
            var champ = camera.Avancer(1, 150, 168, 10, BordsDuDecor.ORDINAIRES, true);
            Assert.That(champ.Gauche, Is.EqualTo(BordsDuDecor.ORDINAIRES.Gauche));
            Assert.That(champ.Haut, Is.EqualTo(0));
            Assert.That(heros.Position.Y, Is.EqualTo(-798));
            Assert.That(camera.SuitLeHeros, Is.False);
            camera.Deplacer(100000, -100000);
            champ = camera.Avancer(1, 150, 168, 10, BordsDuDecor.ORDINAIRES, true);
            Assert.That(champ.Bas, Is.EqualTo(-840));
            Assert.That(champ.Gauche + champ.Largeur, Is.EqualTo(BordsDuDecor.ORDINAIRES.Droite));
        }

        [Test]
        public void Redimensionner_un_volet_conserve_le_regard_voulu_et_le_zoom()
        {
            var camera = new NavigationLibre();
            camera.Poser(100, -500);
            camera.Zoomer(1.5);
            camera.Avancer(1, 1400, 900, 12, BordsDuDecor.ORDINAIRES, true);
            camera.Avancer(1, 150, 168, 12, BordsDuDecor.ORDINAIRES, true);
            Assert.That(camera.CibleX, Is.EqualTo(100));
            Assert.That(camera.CibleY, Is.EqualTo(-500));
            Assert.That(camera.X, Is.EqualTo(100));
            Assert.That(camera.Y, Is.EqualTo(-500));
            Assert.That(camera.Zoom, Is.EqualTo(1.5));
        }

        [Test]
        public void Recentrage_progressif_et_mouvement_reduit_sans_transition()
        {
            var camera = new NavigationLibre();
            camera.Poser(225, -42);
            camera.Poser(225, -700, true);
            camera.Avancer(0.016, 150, 84, 10, BordsDuDecor.ORDINAIRES, false);
            Assert.That(camera.Y, Is.InRange(-699.0, -43.0));
            camera.Avancer(0.016, 150, 84, 10, BordsDuDecor.ORDINAIRES, true);
            Assert.That(camera.Y, Is.EqualTo(-700));
            Assert.That(camera.SuitLeHeros, Is.True);
        }

        [Test]
        public void Renaissance_reborne_les_profondeurs_et_extensions()
        {
            var camera = new NavigationLibre();
            camera.Poser(-200, -1800);
            camera.Avancer(1, 150, 84, 1, BordsDuDecor.ORDINAIRES, true);
            Assert.That(camera.Y, Is.EqualTo(-42));
            Assert.That(camera.CibleX, Is.GreaterThanOrEqualTo(BordsDuDecor.ORDINAIRES.Gauche));
        }

        [Test]
        public void Le_heros_sort_d_une_cavite_par_le_puits_sans_teleportation()
        {
            var heros = new PromenadeDuHeros();
            heros.Replacer(new PointDeNage(400, -294));
            heros.Rejoindre(new PointDeNage(160, -42), 225);
            for (var i = 0; i < 1000 && heros.EnRoute; i++)
            {
                var avant = heros.Position;
                heros.Avancer(0.1);
                var p = heros.Position;
                if (p.X > 225) Assert.That(p.Y, Is.EqualTo(-294), "sortir du passage avant de remonter");
                if (p.Y > -294 && p.Y < -42) Assert.That(p.X, Is.EqualTo(225), "emprunter le puits");
                var distance = System.Math.Sqrt(System.Math.Pow(p.X - avant.X, 2) + System.Math.Pow(p.Y - avant.Y, 2));
                Assert.That(distance, Is.LessThanOrEqualTo(PromenadeDuHeros.VITESSE * 0.1 + 1e-8));
            }
            Assert.That(heros.EnRoute, Is.False);
            Assert.That(heros.Position.X, Is.EqualTo(160));
            Assert.That(heros.Position.Y, Is.EqualTo(-42));
        }

        [Test]
        public void Une_absence_ne_teleporte_pas_le_heros_et_un_nouvel_appel_remplace_le_trajet()
        {
            var heros = new PromenadeDuHeros();
            heros.Replacer(new PointDeNage(225, -42));
            heros.Rejoindre(new PointDeNage(225, -840), 225);
            heros.Avancer(28800);
            Assert.That(heros.Position.Y, Is.EqualTo(-45.6).Within(1e-6));
            heros.Rejoindre(new PointDeNage(225, -42), 225);
            heros.Avancer(0.1);
            Assert.That(heros.Position.Y, Is.EqualTo(-42));
            Assert.That(heros.EnRoute, Is.False);
        }
    }
}
