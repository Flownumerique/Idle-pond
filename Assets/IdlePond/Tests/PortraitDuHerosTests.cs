using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le portrait de la fiche (ticket #20) : une seule toile, chaque calque à la place de la scène.
    public class PortraitDuHerosTests
    {
        [Test]
        public void Sans_voile_la_toile_est_le_corps()
        {
            for (var stade = 0; stade < 4; stade++)
            {
                var (toile, decalage) = PortraitDuHeros.Disposition(stade, 1);
                Assert.That(toile, Is.EqualTo(Gabarits.CadreDuCorps(stade)), $"stade {stade}");
                Assert.That(decalage, Is.EqualTo(0));
            }
        }

        [Test]
        public void Avec_le_voile_la_toile_deborde_de_la_marge_d_eveil_comme_dans_la_scene()
        {
            for (var stade = 0; stade < 4; stade++)
            {
                var (toile, decalage) = PortraitDuHeros.Disposition(stade, 2);
                Assert.That(toile, Is.EqualTo(Gabarits.CadreDEveil(stade)), $"stade {stade}");
                Assert.That(decalage, Is.EqualTo(Gabarits.MARGES_D_EVEIL[stade]));
            }
        }

        [Test]
        public void L_echelle_fait_tenir_sans_deformer()
        {
            var toile = new Cadre(100, 50);
            Assert.That(PortraitDuHeros.Echelle(200, 200, toile), Is.EqualTo(2f), "la largeur borne");
            Assert.That(PortraitDuHeros.Echelle(400, 50, toile), Is.EqualTo(1f), "la hauteur borne");
            Assert.That(PortraitDuHeros.Echelle(0, 50, toile), Is.EqualTo(0f), "pas encore de place : rien");
        }

        [Test]
        public void Les_etoiles_tournent_dans_la_toile_sans_la_deborder()
        {
            for (var stade = 0; stade < 4; stade++)
            {
                var toile = Gabarits.CadreDEveil(stade);
                for (var n = 3; n <= 8; n++)
                    for (var t = 0f; t < 11f; t += 0.37f)
                        for (var i = 0; i < n; i++)
                        {
                            var (x, y) = PortraitDuHeros.PositionDEtoile(stade, i, n, t);
                            Assert.That(x, Is.InRange(0, toile.Largeur - Gabarits.COTE_D_ETOILE), $"stade {stade}");
                            Assert.That(y, Is.InRange(0, toile.Hauteur - Gabarits.COTE_D_ETOILE), $"stade {stade}");
                        }
            }
        }

        [Test]
        public void Au_depart_les_etoiles_sont_reparties_sur_l_anneau()
        {
            var a = PortraitDuHeros.PositionDEtoile(2, 0, 4, 0f);
            var b = PortraitDuHeros.PositionDEtoile(2, 2, 4, 0f);
            Assert.That(a, Is.Not.EqualTo(b), "deux étoiles opposées ne se confondent pas");
        }
    }
}
