using IdlePond.Noyau;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// N-4, le passage des loches (#190, tranche 4b) : la poche de la paroi droite du creux 3.
    public class PassageDesLochesDeSceneTests
    {
        const int H = Gabarits.HAUTEUR_DE_BANDE;

        [Test]
        public void Inconnue_ne_dessine_rien()
        {
            Assert.That(PassageDesLoches.Pixels(EtatDeCavite.Inconnue, 6), Is.Empty);
        }

        [TestCase(0)] [TestCase(3)]
        public void Rien_tant_que_le_creux_n_est_pas_ouvert(int bandes)
        {
            Assert.That(PassageDesLoches.Pixels(EtatDeCavite.Ouverte, bandes), Is.Empty);
            Assert.That(PassageDesLoches.Pixels(EtatDeCavite.Decouverte, bandes), Is.Empty);
        }

        [TestCase(EtatDeCavite.Decouverte)] [TestCase(EtatDeCavite.Ouverte)]
        public void Les_pixels_sont_deterministes_et_distincts(EtatDeCavite etat)
        {
            var a = PassageDesLoches.Pixels(etat, 6);
            Assert.That(a, Is.Not.Empty);
            Assert.That(PassageDesLoches.Pixels(etat, 6), Is.EqualTo(a));
            Assert.That(a.Select(p => (p.X, p.Y)).Distinct().Count(), Is.EqualTo(a.Count), "un pixel par place");
        }

        [Test]
        public void Les_deux_etats_se_distinguent()
        {
            Assert.That(PassageDesLoches.Pixels(EtatDeCavite.Decouverte, 6),
                Is.Not.EqualTo(PassageDesLoches.Pixels(EtatDeCavite.Ouverte, 6)));
        }

        [TestCase(EtatDeCavite.Decouverte)] [TestCase(EtatDeCavite.Ouverte)]
        public void Tout_est_dans_le_creux_3_et_dans_le_decor(EtatDeCavite etat)
        {
            var bas = -(PassageDesLoches.CREUX + 1) * H;
            var haut = bas + H;
            foreach (var p in PassageDesLoches.Pixels(etat, 6))
            {
                Assert.That(p.Y, Is.InRange(bas, haut - 1), "dans le creux d'index 3");
                Assert.That(p.X, Is.LessThan(NoueElargie.DROITE_DU_DECOR));
                Assert.That(p.X, Is.GreaterThan(Puits.BordDroit(p.Y) - 60));
            }
        }

        [Test, Description("la poche ouverte creuse la roche seulement : jamais un pixel à gauche du bord de l'eau")]
        public void La_poche_ouverte_est_dans_la_paroi_droite()
        {
            Assert.That(PassageDesLoches.Pixels(EtatDeCavite.Ouverte, 6).All(p => p.X > Puits.BordDroit(p.Y)), Is.True);
        }

        [Test, Description("le goulet est large : de 24 à 32 pixels de haut, de la paroi jusqu'à la poche")]
        public void Le_goulet_est_assez_haut()
        {
            var (cx, _) = PassageDesLoches.Centre;
            var ouverts = 0;
            for (var x = cx - PassageDesLoches.RAYON_X - 24; x <= cx - PassageDesLoches.RAYON_X + 14; x++)
            {
                var g = PassageDesLoches.Goulet(x);
                Assert.That(g, Is.Not.Null);
                var hauteur = g.Value.Haut - g.Value.Bas + 1;
                Assert.That(hauteur, Is.InRange(24, 33), "x = " + x);
                ouverts += 1;
            }
            Assert.That(ouverts, Is.GreaterThan(30));
            Assert.That(PassageDesLoches.Goulet(cx - PassageDesLoches.RAYON_X - 25), Is.Null);
            // Une colonne de la paroi, au bord de l'eau : l'ouverture est peinte (en eau) sur toute sa hauteur utile.
            var pixels = PassageDesLoches.Pixels(EtatDeCavite.Ouverte, 6);
            var colonne = PassageDesLoches.Centre.X - PassageDesLoches.RAYON_X - 4;
            var gc = PassageDesLoches.Goulet(colonne).Value;
            var places = new HashSet<(int, int)>(pixels.Select(p => (p.X, p.Y)));
            for (var y = gc.Bas + 1; y < gc.Haut; y++)
                if (colonne > Puits.BordDroit(y)) Assert.That(places, Does.Contain((colonne, y)), "goulet ouvert à y = " + y);
        }

        [TestCase(EtatDeCavite.Decouverte)] [TestCase(EtatDeCavite.Ouverte)]
        public void Ne_touche_pas_la_cavite_du_refuge(EtatDeCavite etat)
        {
            var places = new HashSet<(int, int)>(NoueElargie.Cavite(6).Select(p => (p.X, p.Y)));
            Assert.That(PassageDesLoches.Pixels(etat, 6).Any(p => places.Contains((p.X, p.Y))), Is.False);
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var basDuRefuge = -(c.Bande + 1) * H;
            Assert.That(PassageDesLoches.Pixels(etat, 6).All(p => p.Y > basDuRefuge + H), Is.True, "deux creux d'écart");
        }

        [Test]
        public void La_vue_ne_dit_rien_par_defaut_et_la_clef_change()
        {
            var vue = new VueDeScene(new VueDePalier[0], new VueDuHeros(1, 0, new string[0]), false, false);
            Assert.That(vue.PassageDesLoches, Is.EqualTo(EtatDeCavite.Inconnue));
            Assert.That(vue.AvecLePassageDesLoches(EtatDeCavite.Ouverte).PassageDesLoches, Is.EqualTo(EtatDeCavite.Ouverte));
            Assert.That(vue.AvecLePassageDesLoches(EtatDeCavite.Ouverte).Clef, Is.Not.EqualTo(vue.Clef));
            Assert.That(vue.AvecLePassageDesLoches(EtatDeCavite.Inconnue).Clef, Is.EqualTo(vue.Clef));
        }

        [Test, Description("la vue lit l'état de N-4 dans le noyau : inconnue, découverte, ouverte")]
        public void La_vue_projette_l_etat_du_noyau()
        {
            var e = Reducteur.EtatInitial(1);
            Assert.That(VueDeScene.Depuis(e).PassageDesLoches, Is.EqualTo(EtatDeCavite.Inconnue));
            var connue = e with { Permanent = e.Permanent with { TribusAccueillies = new[] { "loche" } },
                Cycle = e.Cycle with { PaliersOuverts = 6 } };
            Assert.That(VueDeScene.Depuis(connue).PassageDesLoches, Is.EqualTo(EtatDeCavite.Decouverte));
            var ouverte = connue with { Cycle = connue.Cycle with { CavitesOuvertes = new[] { RegistreDesCavites.PASSAGE_DES_LOCHES } } };
            Assert.That(VueDeScene.Depuis(ouverte).PassageDesLoches, Is.EqualTo(EtatDeCavite.Ouverte));
        }
    }
}
