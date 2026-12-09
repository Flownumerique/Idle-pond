using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #57 : la comparaison des tribus lit ce que le réducteur ferait, sans rien toucher,
    /// et ne désigne aucun meilleur achat ; le lot que le mana arrête avant le seuil le dit.
    /// </summary>
    public class ComparaisonDesEspecesTests
    {
        // Les deux premières tribus de la Noue (une tous les trois creux : paliers 0 et 3).
        static readonly Espece PREMIERE = Especes.Toutes[0];
        static readonly Espece SECONDE = Especes.Toutes[1];

        static EtatJeu Avec(double mana, int niveauPremiere, int niveauSeconde)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes)
            {
                [PREMIERE.Id] = new EtatEspece(true, niveauPremiere),
                [SECONDE.Id] = new EtatEspece(true, niveauSeconde),
            };
            return e with
            {
                // Creusé jusqu'à la seconde tribu : les deux sont atteintes, et produisent.
                Cycle = e.Cycle with { Especes = especes, ManaCourant = new Decimal(mana), PaliersOuverts = SECONDE.Palier + 1 },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e30) },
            };
        }

        static string S(Decimal d) => d.ToString();

        [Test]
        public void Deux_tribus_se_lisent_comme_le_reducteur_les_ferait_monter()
        {
            var etat = Avec(1e9, 3, 9);
            var lignes = LectureDeLaComparaison.Lire(etat, TriDeLaComparaison.Profondeur);
            Assert.That(lignes.Select(l => l.Espece.Id), Is.EquivalentTo(new[] { PREMIERE.Id, SECONDE.Id }),
                "seules les tribus accueillies");
            foreach (var ligne in lignes)
            {
                Assert.That(S(ligne.Prix), Is.EqualTo(S(Economie.CoutDeNiveau(etat, ligne.Espece, ligne.Niveau))));
                var monte = Reducteur.Ameliorer(etat, ligne.Espece.Id);
                var gain = Economie.ProductionTotaleParSeconde(monte).Sub(Economie.ProductionTotaleParSeconde(etat));
                Assert.That(S(ligne.Gain), Is.EqualTo(S(gain)), "le gain marginal du vrai achat");
                Assert.That(ligne.Payable, Is.True);
                Assert.That(ligne.AmortissementSecondes, Is.EqualTo(ligne.Prix.Div(ligne.Gain).ToNumber()).Within(1e-9));
            }
            Assert.That(lignes.Single(l => l.Espece.Id == SECONDE.Id).NiveauxAvantLeSeuil, Is.EqualTo(1), "le seuil 10 est au prochain niveau");
            Assert.That(lignes.Single(l => l.Espece.Id == PREMIERE.Id).NiveauxAvantLeSeuil, Is.EqualTo(7));
        }

        [Test]
        public void Comparer_ne_touche_pas_l_etat()
        {
            var etat = Avec(1e9, 3, 9);
            var mana = S(etat.Cycle.ManaCourant);
            var especes = etat.Cycle.Especes;
            var niveaux = especes.ToDictionary(p => p.Key, p => p.Value.Niveau);
            foreach (TriDeLaComparaison tri in System.Enum.GetValues(typeof(TriDeLaComparaison)))
                LectureDeLaComparaison.Lire(etat, tri);
            Assert.That(S(etat.Cycle.ManaCourant), Is.EqualTo(mana));
            Assert.That(etat.Cycle.Especes, Is.SameAs(especes));
            Assert.That(especes.ToDictionary(p => p.Key, p => p.Value.Niveau), Is.EqualTo(niveaux));
        }

        [Test]
        public void Un_prix_hors_de_portee_reste_compare()
        {
            var lignes = LectureDeLaComparaison.Lire(Avec(0, 3, 9), TriDeLaComparaison.Prix);
            Assert.That(lignes.All(l => !l.Payable), Is.True);
            Assert.That(lignes.All(l => l.Gain.Gt(0)), Is.True, "le gain se lit même sans le mana");
            Assert.That(lignes[0].Prix.Lte(lignes[1].Prix), Is.True, "le moins cher d'abord");
        }

        [Test]
        public void Les_grands_nombres_ne_cassent_rien()
        {
            var lignes = LectureDeLaComparaison.Lire(Avec(1e200, 900, 950), TriDeLaComparaison.Amortissement);
            Assert.That(lignes.Count, Is.EqualTo(2));
            foreach (var ligne in lignes)
                if (ligne.AmortissementSecondes.HasValue)
                    Assert.That(double.IsNaN(ligne.AmortissementSecondes.Value) || double.IsInfinity(ligne.AmortissementSecondes.Value), Is.False);
        }

        [Test]
        public void Un_gain_nul_n_a_pas_d_amortissement_et_vient_en_dernier()
        {
            var nul = new LectureDeLaComparaison.Ligne(PREMIERE, 3, new Decimal(10), true, Decimal.Zero, 0, Decimal.Zero, null, 7);
            var lent = new LectureDeLaComparaison.Ligne(SECONDE, 3, new Decimal(10), true, new Decimal(1), 0, new Decimal(1), 10, 7);
            var vif = new LectureDeLaComparaison.Ligne(SECONDE, 4, new Decimal(10), true, new Decimal(1), 0, new Decimal(5), 2, 6);
            var triees = LectureDeLaComparaison.Trier(new List<LectureDeLaComparaison.Ligne> { nul, lent, vif }, TriDeLaComparaison.Amortissement);
            Assert.That(triees, Is.EqualTo(new[] { vif, lent, nul }));
            var parDefaut = LectureDeLaComparaison.Trier(new List<LectureDeLaComparaison.Ligne> { nul, lent, vif }, TriDeLaComparaison.Profondeur);
            Assert.That(parDefaut, Is.EqualTo(new[] { nul, lent, vif }), "la profondeur garde l'ordre du registre");
        }

        [Test]
        public void Un_lot_arrete_avant_le_seuil_le_dit()
        {
            Assert.That(Mare.LotEnDeca(3, 2), Is.True, "3 + 2 < 10");
            Assert.That(Mare.LotEnDeca(3, 7), Is.False, "le lot atteint le seuil 10");
            Assert.That(Mare.LotEnDeca(3, 0), Is.False, "rien de payable : c'est un cran qu'on attend");
            Assert.That(Mare.LotEnDeca(0, 2), Is.False, "pas encore accueillie");
        }
    }
}
