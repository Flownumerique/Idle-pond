using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// #85 (prototypes du lot A, à arbitrer) : la floraison, le remous, le frôlement. Purs,
    /// déterministes, sans effet de jeu ; rien dans l'eau troublée ; une pose fixe en mouvement
    /// réduit ; jamais plus de points que le plafond.
    public class PhenomenesTests
    {
        static IEnumerable<double> Instants(double jusqua, double pas)
        {
            for (var t = 0.0; t < jusqua; t += pas) yield return t;
        }

        [Test]
        public void Les_identifiants_sont_uniques_et_les_plafonds_dans_le_budget()
        {
            Assert.That(Phenomenes.TOUS.Select(p => p.Id).Distinct().Count(), Is.EqualTo(Phenomenes.TOUS.Count));
            foreach (var p in Phenomenes.TOUS)
                Assert.That(p.Plafond, Is.InRange(1, Phenomenes.POINTS_AU_PLUS_PAR_BANDE), p.Id);
        }

        /* ─── La floraison ─── */

        [Test]
        public void Aucune_floraison_avant_la_premiere_renaissance()
        {
            Assert.That(Phenomenes.EtincellesDeLaFloraison(0), Is.Zero);
            Assert.That(Phenomenes.FloraisonEnCours(0, 1, false), Is.False);
            foreach (var t in Instants(12, 0.25))
                for (var n = 0; n < 30; n++)
                    Assert.That(Phenomenes.EtincelleDeFloraison(0, n, 0, t), Is.Null);
        }

        [Test]
        public void La_floraison_grandit_avec_le_jardin_et_reste_sous_le_plafond()
        {
            var avant = 0;
            for (var r = 1; r <= 10; r++)
            {
                var n = Phenomenes.EtincellesDeLaFloraison(r);
                Assert.That(n, Is.GreaterThanOrEqualTo(avant));
                Assert.That(n, Is.LessThanOrEqualTo(Phenomenes.FLORAISON.Plafond));
                avant = n;
            }
            Assert.That(Phenomenes.EtincellesDeLaFloraison(1), Is.LessThan(Phenomenes.EtincellesDeLaFloraison(6)));
        }

        [Test]
        public void La_floraison_se_voit_puis_s_eteint()
        {
            const int r = 4;
            var vues = Instants(Phenomenes.FLORAISON.Duree, 0.1)
                .Sum(t => Enumerable.Range(0, 30).Count(n => Phenomenes.EtincelleDeFloraison(2, n, r, t) != null));
            Assert.That(vues, Is.GreaterThan(0));
            foreach (var t in new[] { -1.0, Phenomenes.FLORAISON.Duree, Phenomenes.FLORAISON.Duree + 5 })
                for (var n = 0; n < 30; n++)
                    Assert.That(Phenomenes.EtincelleDeFloraison(2, n, r, t), Is.Null, $"t = {t}");
        }

        [Test]
        public void Les_etincelles_de_la_floraison_restent_dans_leur_bande()
        {
            const int bande = 3;
            var haut = -bande * IdlePond.Jeu.Scene.Gabarits.HAUTEUR_DE_BANDE;
            var bas = -(bande + 1) * IdlePond.Jeu.Scene.Gabarits.HAUTEUR_DE_BANDE;
            foreach (var t in Instants(Phenomenes.FLORAISON.Duree, 0.1))
                for (var n = 0; n < Phenomenes.EtincellesDeLaFloraison(6); n++)
                {
                    var p = Phenomenes.EtincelleDeFloraison(bande, n, 6, t);
                    if (p == null) continue;
                    Assert.That(p.Y, Is.InRange(bas, haut));
                    Assert.That(p.X, Is.InRange(0, IdlePond.Jeu.Scene.Gabarits.LARGEUR_VISEE));
                }
        }

        [Test]
        public void La_floraison_ne_passe_ni_l_eau_troublee_ni_le_mouvement_reduit()
        {
            Assert.That(Phenomenes.FloraisonEnCours(3, 2, eauTroublee: true), Is.False);
            for (var n = 0; n < 30; n++)
            {
                Assert.That(Phenomenes.EtincelleDeFloraison(0, n, 3, 2, eauTroublee: true), Is.Null);
                Assert.That(Phenomenes.EtincelleDeFloraison(0, n, 3, 2, mouvementReduit: true), Is.Null);
            }
            // La pose fixe du mouvement réduit : les fleurs ouvertes d'un stade, la grande au plus.
            Assert.That(Phenomenes.StadeEnFloraison(0), Is.EqualTo(1));
            Assert.That(Phenomenes.StadeEnFloraison(2), Is.EqualTo(2));
        }

        /* ─── Le remous ─── */

        [Test]
        public void Le_remous_revient_vingt_secondes_toutes_les_quatre_minutes()
        {
            var dedans = Instants(Phenomenes.REMOUS.Periode * 3, 0.5).Count(t => Phenomenes.InstantDuRemous(8, t) != null);
            var attendu = 3 * Phenomenes.REMOUS.Duree / 0.5;
            Assert.That(dedans, Is.InRange(attendu - 2, attendu + 2));
        }

        [Test]
        public void Deux_bandes_du_Gour_ne_tournent_pas_ensemble()
        {
            var communs = Instants(Phenomenes.REMOUS.Periode, 0.5)
                .Count(t => Phenomenes.InstantDuRemous(7, t) != null && Phenomenes.InstantDuRemous(8, t) != null);
            Assert.That(communs, Is.LessThan(Phenomenes.REMOUS.Duree / 0.5));
        }

        [Test]
        public void Le_remous_grossit_avec_les_rangs_et_la_crue_sous_le_plafond()
        {
            Assert.That(Phenomenes.PointsDuRemous(0, false), Is.EqualTo(8));
            Assert.That(Phenomenes.PointsDuRemous(3, false), Is.GreaterThan(Phenomenes.PointsDuRemous(0, false)));
            Assert.That(Phenomenes.PointsDuRemous(2, true), Is.GreaterThan(Phenomenes.PointsDuRemous(2, false)));
            for (var r = 0; r <= 9; r++)
            {
                Assert.That(Phenomenes.PointsDuRemous(r, true), Is.LessThanOrEqualTo(Phenomenes.REMOUS.Plafond));
                Assert.That(Phenomenes.PointsDuRemous(r, false), Is.LessThanOrEqualTo(Phenomenes.REMOUS.Plafond));
            }
        }

        static (double Debut, int Bande) UneFenetre()
        {
            const int bande = 9;
            var t = Instants(Phenomenes.REMOUS.Periode, 0.5).First(x => Phenomenes.InstantDuRemous(bande, x) is double i && i < 0.5);
            return (t, bande);
        }

        [Test]
        public void Le_remous_entre_et_sort_en_fondu_et_reste_dans_sa_bande()
        {
            var (debut, bande) = UneFenetre();
            var total = Phenomenes.PointsDuRemous(5, false);
            int Visibles(double t) => Enumerable.Range(0, total).Count(n => Phenomenes.PointDuRemous(bande, n, t, 5, false) != null);
            Assert.That(Visibles(debut + Phenomenes.REMOUS.Duree / 2), Is.EqualTo(total));
            Assert.That(Visibles(debut + 0.2), Is.LessThan(total));
            Assert.That(Visibles(debut + Phenomenes.REMOUS.Duree + 1), Is.Zero);
            var haut = -bande * IdlePond.Jeu.Scene.Gabarits.HAUTEUR_DE_BANDE;
            var bas = -(bande + 1) * IdlePond.Jeu.Scene.Gabarits.HAUTEUR_DE_BANDE;
            foreach (var t in Instants(Phenomenes.REMOUS.Duree, 0.25))
                for (var n = 0; n < total; n++)
                    if (Phenomenes.PointDuRemous(bande, n, debut + t, 5, false) is Pixel p)
                        Assert.That(p.Y, Is.InRange(bas, haut));
        }

        [Test]
        public void Le_remous_se_fige_en_mouvement_reduit_et_se_tait_dans_l_eau_troublee()
        {
            var (debut, bande) = UneFenetre();
            for (var n = 0; n < 8; n++)
            {
                var a = Phenomenes.PointDuRemous(bande, n, debut + 1, 0, false, mouvementReduit: true);
                var b = Phenomenes.PointDuRemous(bande, n, debut + 15, 0, false, mouvementReduit: true);
                Assert.That(a, Is.Not.Null);
                Assert.That(b, Is.EqualTo(a), "la spirale ne bouge pas");
                Assert.That(Phenomenes.PointDuRemous(bande, n, debut + 10, 0, false, eauTroublee: true), Is.Null);
            }
        }

        [Test]
        public void Le_remous_est_deterministe()
        {
            var (debut, bande) = UneFenetre();
            for (var n = 0; n < 12; n++)
                Assert.That(Phenomenes.PointDuRemous(bande, n, debut + 7.3, 1, false),
                    Is.EqualTo(Phenomenes.PointDuRemous(bande, n, debut + 7.3, 1, false)));
        }

        /* ─── Le frôlement ─── */

        static readonly (int, Pixel)[] GRAINS =
            Enumerable.Range(0, 20).Select(i => (i, new Pixel(i * 6, -300))).ToArray();

        [Test]
        public void Le_frolement_allume_les_grains_proches_en_eclair()
        {
            var f = new Phenomenes.Frolement();
            var allumes = f.Animer(GRAINS, new Pixel(30, -300), 10.0);
            Assert.That(allumes, Is.Not.Empty);
            Assert.That(allumes.All(i => System.Math.Abs(i * 6 - 30) <= Phenomenes.RAYON_DU_FROLEMENT));
            // Le héros s'en va : ils s'éteignent après l'éclair, jamais en continu.
            Assert.That(f.Animer(GRAINS, new Pixel(1000, 0), 10.3), Is.EquivalentTo(allumes));
            Assert.That(f.Animer(GRAINS, new Pixel(1000, 0), 10.0 + Phenomenes.FROLEMENT.Duree + 0.01), Is.Empty);
        }

        [Test]
        public void Le_frolement_n_allume_pas_plus_de_huit_grains()
        {
            var serres = Enumerable.Range(0, 30).Select(i => (i, new Pixel(100 + i % 5, -200 + i / 5))).ToArray();
            var allumes = new Phenomenes.Frolement().Animer(serres, new Pixel(102, -198), 1.0);
            Assert.That(allumes.Count, Is.EqualTo(Phenomenes.FROLEMENT.Plafond));
        }

        [Test]
        public void Le_frolement_ne_fait_rien_en_mouvement_reduit_ni_dans_l_eau_troublee()
        {
            var f = new Phenomenes.Frolement();
            Assert.That(f.Animer(GRAINS, new Pixel(30, -300), 1.0, mouvementReduit: true), Is.Empty);
            Assert.That(f.Animer(GRAINS, new Pixel(30, -300), 1.1, eauTroublee: true), Is.Empty);
            Assert.That(f.Animer(GRAINS, null, 1.2), Is.Empty);
        }
    }
}
