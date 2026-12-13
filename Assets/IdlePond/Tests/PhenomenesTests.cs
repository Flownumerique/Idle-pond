using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// #85 (prototypes, fiche `2026-12-12-mare-vivante-phenomenes.md`, à arbitrer) : la pluie
    /// sur la Noue, la floraison de la Sève, la danse du Courant, les échos du récif, et le
    /// frôlement des lucioles. Purs, déterministes, sans effet de jeu ; rien dans l'eau troublée ;
    /// une pose fixe en mouvement réduit ; jamais plus de points que le plafond.
    public class PhenomenesTests
    {
        const int H = Gabarits.HAUTEUR_DE_BANDE;

        static IEnumerable<double> Instants(double jusqua, double pas)
        {
            for (var t = 0.0; t < jusqua; t += pas) yield return t;
        }

        static void DansLaBande(Pixel p, int bande)
        {
            Assert.That(p.Y, Is.InRange(-(bande + 1) * H, -bande * H), $"{p} hors de la bande {bande}");
            Assert.That(p.X, Is.InRange(0, Gabarits.LARGEUR_VISEE), $"{p} hors du puits");
        }

        [Test]
        public void Les_fiches_sont_uniques_et_dans_le_budget()
        {
            Assert.That(Phenomenes.TOUS.Select(p => p.Id).Distinct().Count(), Is.EqualTo(Phenomenes.TOUS.Count));
            foreach (var p in Phenomenes.TOUS)
            {
                Assert.That(p.Plafond, Is.InRange(1, Phenomenes.POINTS_AU_PLUS_PAR_BANDE), p.Id);
                // La fiche : une manifestation courte, au plus une par minute dans un même lieu.
                Assert.That(p.Duree, Is.InRange(1.0, 30.0), p.Id);
                if (p.Periode > 0) Assert.That(p.Periode, Is.GreaterThanOrEqualTo(60.0), p.Id);
            }
        }

        /* ─── La pluie ─── */

        [Test]
        public void La_pluie_annonce_tombe_puis_s_apaise()
        {
            var debut = Instants(Phenomenes.PLUIE.Periode, 0.5).First(t => Phenomenes.InstantDeLaPluie(t) is double i && i < 0.5);
            int Points(double t) => Phenomenes.Pluie(debut + t, gel: false, floraison: false).Count;
            Assert.That(Points(1.0), Is.InRange(1, 6), "l'annonce : quelques remous");
            var auPlein = Instants(16, 0.1).Max(t => Points(Phenomenes.ANNONCE_DE_LA_PLUIE + t));
            Assert.That(auPlein, Is.GreaterThan(6));
            Assert.That(Points(Phenomenes.PLUIE.Duree + 1), Is.Zero, "le retour au calme");
        }

        [Test]
        public void La_pluie_reste_a_la_surface_et_sous_le_plafond()
        {
            foreach (var t in Instants(Phenomenes.PLUIE.Periode, 0.25))
            {
                var points = Phenomenes.Pluie(t, false, false);
                Assert.That(points.Count, Is.LessThanOrEqualTo(Phenomenes.PLUIE.Plafond));
                foreach (var p in points)
                {
                    Assert.That(p.Y, Is.EqualTo(Phenomenes.Y_DES_RONDS));
                    Assert.That(p.X, Is.InRange(0, Gabarits.LARGEUR_VISEE));
                }
            }
        }

        [Test]
        public void La_pluie_cede_au_gel_a_la_floraison_et_a_l_eau_troublee()
        {
            var pendant = Instants(Phenomenes.PLUIE.Periode, 0.5).First(t => Phenomenes.InstantDeLaPluie(t) is double i && i > 5 && i < 10);
            Assert.That(Phenomenes.Pluie(pendant, false, false), Is.Not.Empty);
            Assert.That(Phenomenes.Pluie(pendant, gel: true, floraison: false), Is.Empty);
            Assert.That(Phenomenes.Pluie(pendant, false, floraison: true), Is.Empty);
            Assert.That(Phenomenes.Pluie(pendant, false, false, eauTroublee: true), Is.Empty);
        }

        [Test]
        public void La_pluie_se_fige_en_mouvement_reduit()
        {
            var debut = Instants(Phenomenes.PLUIE.Periode, 0.5).First(t => Phenomenes.InstantDeLaPluie(t) is double i && i < 0.5);
            var a = Phenomenes.Pluie(debut + 3, false, false, mouvementReduit: true);
            var b = Phenomenes.Pluie(debut + 12, false, false, mouvementReduit: true);
            Assert.That(a, Is.Not.Empty);
            Assert.That(b, Is.EqualTo(a));
        }

        /* ─── La floraison ─── */

        [Test]
        public void Aucune_floraison_avant_la_premiere_renaissance()
        {
            Assert.That(Phenomenes.EtincellesDeLaFloraison(0), Is.Zero);
            Assert.That(Phenomenes.FloraisonEnCours(0, 1, false), Is.False);
            foreach (var t in Instants(8, 0.25))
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
        public void La_floraison_se_voit_dans_sa_bande_puis_s_eteint()
        {
            const int bande = 3;
            var vues = 0;
            foreach (var t in Instants(Phenomenes.FLORAISON.Duree, 0.1))
                for (var n = 0; n < Phenomenes.EtincellesDeLaFloraison(6); n++)
                    if (Phenomenes.EtincelleDeFloraison(bande, n, 6, t) is Pixel p)
                    {
                        vues++;
                        DansLaBande(p, bande);
                    }
            Assert.That(vues, Is.GreaterThan(0));
            foreach (var t in new[] { -1.0, Phenomenes.FLORAISON.Duree, Phenomenes.FLORAISON.Duree + 5 })
                for (var n = 0; n < 30; n++)
                    Assert.That(Phenomenes.EtincelleDeFloraison(bande, n, 6, t), Is.Null, $"t = {t}");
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
            Assert.That(Phenomenes.StadeEnFloraison(0), Is.EqualTo(1));
            Assert.That(Phenomenes.StadeEnFloraison(2), Is.EqualTo(2));
        }

        /* ─── La danse du Courant ─── */

        static double DebutDuCourant(int bande) =>
            Instants(Phenomenes.COURANT.Periode, 0.25).First(t => Phenomenes.InstantDuCourant(bande, t) is double i && i < 0.25);

        [Test]
        public void La_danse_revient_huit_secondes_toutes_les_deux_minutes()
        {
            var dedans = Instants(Phenomenes.COURANT.Periode * 3, 0.5).Count(t => Phenomenes.InstantDuCourant(8, t) != null);
            var attendu = 3 * Phenomenes.COURANT.Duree / 0.5;
            Assert.That(dedans, Is.InRange(attendu - 2, attendu + 2));
        }

        [Test]
        public void Deux_bandes_du_Gour_ne_dansent_pas_ensemble()
        {
            var communs = Instants(Phenomenes.COURANT.Periode, 0.5)
                .Count(t => Phenomenes.InstantDuCourant(7, t) != null && Phenomenes.InstantDuCourant(8, t) != null);
            Assert.That(communs, Is.LessThan(Phenomenes.COURANT.Duree / 0.5));
        }

        [Test]
        public void La_danse_attend_trois_creux_et_ne_demande_aucun_achat()
        {
            const int bande = 9;
            var milieu = DebutDuCourant(bande) + Phenomenes.COURANT.Duree / 2;
            Assert.That(Phenomenes.PointDuCourant(bande, 0, milieu, 0, creuxDuGour: 2), Is.Null);
            Assert.That(Phenomenes.PointDuCourant(bande, 0, milieu, 0, creuxDuGour: 3), Is.Not.Null, "sans aucun rang");
            Assert.That(Phenomenes.PointsDuCourant(3), Is.GreaterThan(Phenomenes.PointsDuCourant(0)));
            for (var r = 0; r <= 9; r++) Assert.That(Phenomenes.PointsDuCourant(r), Is.LessThanOrEqualTo(Phenomenes.COURANT.Plafond));
        }

        [Test]
        public void La_danse_entre_et_sort_en_fondu_dans_sa_bande()
        {
            const int bande = 9;
            var debut = DebutDuCourant(bande);
            var total = Phenomenes.PointsDuCourant(5);
            int Visibles(double t) => Enumerable.Range(0, total).Count(n => Phenomenes.PointDuCourant(bande, n, t, 5, 12) != null);
            Assert.That(Visibles(debut + Phenomenes.COURANT.Duree / 2), Is.EqualTo(total));
            Assert.That(Visibles(debut + 0.1), Is.LessThan(total));
            Assert.That(Visibles(debut + Phenomenes.COURANT.Duree + 1), Is.Zero);
            foreach (var t in Instants(Phenomenes.COURANT.Duree, 0.25))
                for (var n = 0; n < total; n++)
                    if (Phenomenes.PointDuCourant(bande, n, debut + t, 5, 12) is Pixel p) DansLaBande(p, bande);
        }

        [Test]
        public void La_danse_se_fige_en_mouvement_reduit_et_se_tait_dans_l_eau_troublee()
        {
            const int bande = 9;
            var debut = DebutDuCourant(bande);
            for (var n = 0; n < 8; n++)
            {
                var a = Phenomenes.PointDuCourant(bande, n, debut + 1, 0, 12, mouvementReduit: true);
                var b = Phenomenes.PointDuCourant(bande, n, debut + 6, 0, 12, mouvementReduit: true);
                Assert.That(a, Is.Not.Null);
                Assert.That(b, Is.EqualTo(a));
                Assert.That(Phenomenes.PointDuCourant(bande, n, debut + 4, 0, 12, eauTroublee: true), Is.Null);
            }
        }

        /* ─── Les échos du récif ─── */

        [Test]
        public void Les_echos_suivent_la_premiere_vue_par_trois_impulsions_successives()
        {
            const int bande = 20;
            // Un instant hors de leur cycle : seule la première vue les déclenche.
            var hors = Instants(Phenomenes.ECHOS.Periode, 0.5).First(t => Phenomenes.InstantDesEchos(bande, t, null) == null
                && Phenomenes.InstantDesEchos(bande, t + Phenomenes.ECHOS.Duree, null) == null);
            Assert.That(Phenomenes.Echos(bande, hors, null, 6), Is.Empty);
            var arcs = new List<int>();
            foreach (var t in Instants(Phenomenes.ECHOS.Duree, 0.1))
            {
                var points = Phenomenes.Echos(bande, hors + t, t, 6);
                Assert.That(points.Count, Is.LessThanOrEqualTo(Phenomenes.ECHOS.Plafond));
                Assert.That(points.Count % Phenomenes.POINTS_PAR_IMPULSION, Is.Zero);
                arcs.Add(points.Count / Phenomenes.POINTS_PAR_IMPULSION);
                foreach (var p in points) DansLaBande(p, bande);
            }
            Assert.That(arcs.Max(), Is.LessThanOrEqualTo(Phenomenes.IMPULSIONS));
            Assert.That(arcs.Count(a => a > 0), Is.GreaterThan(arcs.Count / 2), "les impulsions se suivent");
            Assert.That(Phenomenes.Echos(bande, hors + Phenomenes.ECHOS.Duree, Phenomenes.ECHOS.Duree, 6), Is.Empty);
        }

        [Test]
        public void Les_echos_attendent_quatre_creux_et_cedent_a_l_eau_troublee()
        {
            Assert.That(Phenomenes.Echos(20, 0, 1.0, creuxDeLAven: 3), Is.Empty);
            Assert.That(Phenomenes.Echos(20, 0, 1.0, creuxDeLAven: 4), Is.Not.Empty);
            Assert.That(Phenomenes.Echos(20, 0, 1.0, 4, eauTroublee: true), Is.Empty);
        }

        [Test]
        public void Les_echos_se_figent_en_un_arc_en_mouvement_reduit()
        {
            var a = Phenomenes.Echos(20, 0, 0.2, 4, mouvementReduit: true);
            var b = Phenomenes.Echos(20, 0, 4.0, 4, mouvementReduit: true);
            Assert.That(a.Count, Is.EqualTo(Phenomenes.POINTS_PAR_IMPULSION));
            Assert.That(b, Is.EqualTo(a));
        }

        /* ─── Le frôlement des lucioles ─── */

        static readonly (int, Pixel)[] GRAINS =
            Enumerable.Range(0, 20).Select(i => (i, new Pixel(i * 6, -300))).ToArray();

        [Test]
        public void Le_frolement_allume_les_grains_proches_en_eclair()
        {
            var f = new Phenomenes.Frolement();
            var allumes = f.Animer(GRAINS, new Pixel(30, -300), 10.0);
            Assert.That(allumes, Is.Not.Empty);
            Assert.That(allumes.All(i => System.Math.Abs(i * 6 - 30) <= Phenomenes.RAYON_DU_FROLEMENT));
            Assert.That(f.Animer(GRAINS, new Pixel(1000, 0), 10.3), Is.EquivalentTo(allumes));
            Assert.That(f.Animer(GRAINS, new Pixel(1000, 0), 10.0 + Phenomenes.ECLAT_DU_FROLEMENT + 0.01), Is.Empty);
        }

        [Test]
        public void Le_frolement_n_allume_pas_plus_de_huit_grains()
        {
            var serres = Enumerable.Range(0, 30).Select(i => (i, new Pixel(100 + i % 5, -200 + i / 5))).ToArray();
            Assert.That(new Phenomenes.Frolement().Animer(serres, new Pixel(102, -198), 1.0).Count, Is.EqualTo(Phenomenes.FROLES_AU_PLUS));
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
