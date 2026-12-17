using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    public class CoupeDuRoyaumeTests
    {
        static EtatJeu Avec(int bandes)
        {
            var e = Reducteur.EtatInitial(1);
            return e with { Cycle = e.Cycle with { PaliersOuverts = bandes } };
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(6)]
        [TestCase(10)]
        [TestCase(62)]
        public void Uniquement_les_territoires_et_creux_ouverts(int bandes)
        {
            var l = CoupeDuRoyaume.Lire(Avec(bandes), null);
            Assert.That(l.Territoires.SelectMany(t => t.Miniature.Creux).Select(c => c.Bande), Is.EqualTo(Enumerable.Range(0, bandes)));
            Assert.That(l.Territoires.All(t => t.Miniature.Creux.All(c => c.Ouvert)), Is.True);
            Assert.That(l.Territoires.Select(t => t.Id), Is.EqualTo(Assises.Toutes.Where(t => t.IndexPremierPalier < bandes).Select(t => t.Id)));
            Assert.That(l.Inconnu, Is.EqualTo(bandes < Constantes.NOMBRE_DE_PALIERS));
            Assert.That(CoupeDuRoyaume.Dessiner(l).Length, Is.EqualTo(CoupeDuRoyaume.LARGEUR * CoupeDuRoyaume.Hauteur(l)));
        }

        [Test]
        public void Le_dessin_conserve_les_parois_reelles_sur_un_axe_commun()
        {
            var l = CoupeDuRoyaume.Lire(Avec(10), 1);
            var pixels = CoupeDuRoyaume.Dessiner(l);
            foreach (var t in l.Territoires)
            {
                var petit = MiniatureDuLieu.Dessiner(t.Miniature);
                var largeur = MiniatureDuLieu.Largeur(t.Id);
                var x0 = (MiniatureDuLieu.Fenetre(t.Id).Gauche - CoupeDuRoyaume.GAUCHE) / MiniatureDuLieu.ECHELLE_X;
                var y0 = CoupeDuRoyaume.MARGE + t.PremiereBande * CoupeDuRoyaume.H;
                for (var y = 0; y < t.Miniature.Creux.Count * CoupeDuRoyaume.H; y++)
                    for (var x = 0; x < largeur; x++)
                        Assert.That(pixels[(y0 + y) * CoupeDuRoyaume.LARGEUR + x0 + x], Is.EqualTo(petit[(CoupeDuRoyaume.MARGE + y) * largeur + x]));
            }
        }

        [Test]
        public void Bouger_les_reperes_ne_repeint_pas_le_decor()
        {
            var etat = Avec(10);
            var avant = CoupeDuRoyaume.Lire(etat, 0, new PointDeNage(225, -798));
            var apres = CoupeDuRoyaume.Lire(etat, 3, new PointDeNage(160, -42));
            Assert.That(avant.CleDuDecor, Is.EqualTo(apres.CleDuDecor));
            Assert.That(avant.Heros, Is.EqualTo(9));
            Assert.That(apres.Heros, Is.EqualTo(0));
            Assert.That(apres.Observee, Is.EqualTo(3));
            Assert.That(apres.Bandes - 1, Is.EqualTo(9));
        }

        [Test]
        public void La_roche_et_les_marges_ne_sont_pas_des_destinations()
        {
            var l = CoupeDuRoyaume.Lire(Avec(4), null);
            Assert.That(CoupeDuRoyaume.Sous(l, CoupeDuRoyaume.X(225), CoupeDuRoyaume.Milieu(2)).Bande, Is.EqualTo(2));
            foreach (var p in new[] { (0.0, 0.0), (0.0, CoupeDuRoyaume.Milieu(1)), (80.0, CoupeDuRoyaume.Milieu(4)), (double.NaN, 10.0), (20.0, double.PositiveInfinity) })
                Assert.That(CoupeDuRoyaume.Sous(l, p.Item1, p.Item2), Is.Null);
        }

        [Test]
        public void Une_cavite_inconnue_ne_se_selectionne_pas_et_une_fermee_ne_se_visite_pas()
        {
            var c = RegistreDesCavites.ParId(RegistreDesCavites.PASSAGE_DES_LOCHES);
            var etat = Avec(c.Creux + 1);
            var centre = PassageDesLoches.Centre;
            CibleDeLaCoupe Sous(EtatJeu e) => CoupeDuRoyaume.Sous(CoupeDuRoyaume.Lire(e, 0), CoupeDuRoyaume.X(centre.X), CoupeDuRoyaume.Y(centre.Y));
            Assert.That(Sous(etat), Is.Null);
            etat = etat with { Permanent = etat.Permanent with { TribusAccueillies = new[] { c.Tribu } } };
            Assert.That(Sous(etat).Cavite, Is.EqualTo(c.Id));
            Assert.That(Sous(etat).Accessible, Is.False);
            etat = etat with { Cycle = etat.Cycle with { CavitesOuvertes = new[] { c.Id } } };
            Assert.That(Sous(etat).Accessible, Is.True);
        }

        [Test]
        public void Une_renaissance_retire_les_acces_et_reborne_les_reperes()
        {
            var l = CoupeDuRoyaume.Lire(Avec(1), 50, new PointDeNage(225, -4200));
            Assert.That(l.Bandes, Is.EqualTo(1));
            Assert.That(l.Heros, Is.EqualTo(0));
            Assert.That(l.Observee, Is.EqualTo(0));
            Assert.That(l.PositionDuHeros.Y, Is.EqualTo(-42));
            Assert.That(l.Territoires.Single().Miniature.Cavites, Is.Empty);
            Assert.That(CoupeDuRoyaume.Sous(l, CoupeDuRoyaume.X(225), CoupeDuRoyaume.Milieu(3)), Is.Null);
        }

        [Test]
        public void Le_bras_lateral_n_est_accessible_qu_apres_elargissement_reel()
        {
            var etat = Avec(6);
            var x = CoupeDuRoyaume.X(-40);
            var y = CoupeDuRoyaume.Milieu(1);
            Assert.That(CoupeDuRoyaume.Sous(CoupeDuRoyaume.Lire(etat, 1), x, y), Is.Null);
            etat = etat with { Cycle = etat.Cycle with { Bonus = new Dictionary<string, int> { [NoueElargie.VASE] = 3 } } };
            Assert.That(CoupeDuRoyaume.Sous(CoupeDuRoyaume.Lire(etat, 1), x, y)?.Bande, Is.EqualTo(1));
        }
    }
}
