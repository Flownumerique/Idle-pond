using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>#88 : le gerris se vise au doigt ; sa première observation se dit au Carnet.</summary>
    public class ObservationDeLaFauneTests
    {
        [Test]
        public void Un_gerris_se_vise_au_doigt_pas_l_eau_a_cote()
        {
            const double t = 12.3;
            for (var n = 0; n < Faune.GERRIS_A_LA_SURFACE; n++)
            {
                var centre = Faune.CentreDuGerris(n, t);
                Assert.That(Faune.GerrisSous(centre, t), Is.Not.Null, "son milieu");
                Assert.That(Faune.GerrisSous(new Pixel(centre.X + Faune.MARGE_DU_TOUCHER_DE_FAUNE, centre.Y), t), Is.Not.Null, "à un doigt");
            }
            Assert.That(Faune.GerrisSous(new Pixel(Faune.CentreDuGerris(0, t).X, -60), t), Is.Null, "plus bas dans l'eau");
            Assert.That(Faune.GerrisSous(null, t), Is.Null);
        }

        [Test]
        public void L_annonce_nomme_la_bete()
        {
            var texte = Annonces.TexteDe(Partie.ANNONCE_D_OBSERVATION + Observations.GERRIS);
            Assert.That(texte, Does.Contain("gerris-scribes"));
            Assert.That(Annonces.EstNarrative(Partie.ANNONCE_D_OBSERVATION + Observations.GERRIS), Is.False);
        }
    }
}
