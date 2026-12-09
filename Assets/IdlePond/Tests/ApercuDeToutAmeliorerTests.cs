using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// <summary>
    /// Revue Renaissance et Souffle : l'aperçu de « Tout améliorer » dit ce que le réducteur
    /// ferait — mêmes rangs, même dépense — sans rien dépenser ni nommer une tribu inconnue.
    /// </summary>
    public class ApercuDeToutAmeliorerTests
    {
        static EtatJeu AvecSouffle(double souffle)
        {
            var e = Reducteur.EtatInitial(1);
            return e with { Permanent = e.Permanent with { Souffle = new Decimal(souffle) } };
        }

        static string S(Decimal d) => d.ToString();

        [Test]
        public void L_apercu_est_l_achat_du_reducteur()
        {
            var etat = AvecSouffle(500);
            var lecture = ApercuDeToutAmeliorer.Lire(etat);
            var apres = Reducteur.AcheterToutesLesAmeliorations(etat);
            Assert.That(lecture.Vide, Is.False);
            Assert.That(S(lecture.Restant), Is.EqualTo(S(apres.Permanent.Souffle)));
            Assert.That(S(lecture.Depense), Is.EqualTo(S(etat.Permanent.Souffle.Sub(apres.Permanent.Souffle))));
            foreach (var entree in lecture.Entrees.Where(e => !e.Anonyme))
                Assert.That(entree.Apres, Is.EqualTo(Economie.RangDAmelioration(apres, entree.Amelioration.Id)), entree.Amelioration.Id);
            var achetees = IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance.Toutes
                .Count(a => Economie.RangDAmelioration(apres, a.Id) > Economie.RangDAmelioration(etat, a.Id));
            Assert.That(lecture.Signature.Split('|')[0].Split(';').Length, Is.EqualTo(achetees), "ni oubli ni doublon");
        }

        [Test]
        public void Les_couts_des_lignes_font_la_depense()
        {
            var etat = AvecSouffle(1e12);
            var lecture = ApercuDeToutAmeliorer.Lire(etat);
            var somme = Decimal.Zero;
            foreach (var entree in lecture.Entrees) somme = somme.Add(entree.Cout);
            Assert.That(Format.Cout(somme), Is.EqualTo(Format.Cout(lecture.Depense)));
            foreach (var entree in lecture.Entrees.Where(e => !e.Anonyme))
                Assert.That(entree.Cout.Gt(0), entree.Nom);
        }

        [Test]
        public void Regarder_ne_depense_rien()
        {
            var etat = AvecSouffle(500);
            var souffle = S(etat.Permanent.Souffle);
            var rangs = etat.Permanent.AmeliorationsDeRenaissance;
            ApercuDeToutAmeliorer.Lire(etat);
            Assert.That(S(etat.Permanent.Souffle), Is.EqualTo(souffle));
            Assert.That(etat.Permanent.AmeliorationsDeRenaissance, Is.SameAs(rangs));
        }

        [Test]
        public void Rien_de_payable_donne_un_apercu_vide()
        {
            var lecture = ApercuDeToutAmeliorer.Lire(AvecSouffle(0));
            Assert.That(lecture.Vide, Is.True);
            Assert.That(S(lecture.Depense), Is.EqualTo(S(Decimal.Zero)));
        }

        [Test]
        public void Une_tribu_inconnue_n_est_ni_nommee_ni_comptee()
        {
            var etat = AvecSouffle(1e12);
            var lecture = ApercuDeToutAmeliorer.Lire(etat);
            var anonymes = lecture.Entrees.Where(e => e.Anonyme).ToList();
            Assert.That(anonymes, Has.Count.EqualTo(1), "une seule ligne, quel que soit leur nombre");
            Assert.That(anonymes[0].Nom, Is.EqualTo(E.APERCU_TOUT_TRIBUS_INCONNUES));
            Assert.That(anonymes[0].Effet, Is.Null);
            foreach (var entree in lecture.Entrees)
                foreach (var espece in Especes.Toutes.Where(s => VueDesTribus.De(etat, s) == VueDeTribu.Inconnue))
                {
                    Assert.That(entree.Nom, Does.Not.Contain(Format.NomDeLEspece(espece.Id)));
                    if (entree.Effet != null) Assert.That(entree.Effet, Does.Not.Contain(Format.NomDeLEspece(espece.Id)));
                }
        }

        [Test]
        public void L_effet_sur_la_mare_vient_du_noyau()
        {
            var e = AvecSouffle(1e6);
            var especes = new System.Collections.Generic.Dictionary<string, EtatEspece>(e.Cycle.Especes) { [Especes.Toutes[0].Id] = new EtatEspece(true, 5) };
            var etat = e with { Cycle = e.Cycle with { Especes = especes } };
            var lecture = ApercuDeToutAmeliorer.Lire(etat);
            var apres = Reducteur.AcheterToutesLesAmeliorations(etat);
            Assert.That(lecture.EffetSurLaMare, Is.EqualTo(Format.Remplir(E.APERCU_TOUT_EFFET_MARE,
                Format.Production(Economie.ProductionTotaleParSeconde(etat)), Format.Production(Economie.ProductionTotaleParSeconde(apres)))));
        }

        [Test]
        public void Une_reserve_qui_bouge_change_la_signature()
        {
            Assert.That(ApercuDeToutAmeliorer.Lire(AvecSouffle(500)).Signature,
                Is.Not.EqualTo(ApercuDeToutAmeliorer.Lire(AvecSouffle(900)).Signature));
            Assert.That(ApercuDeToutAmeliorer.Lire(AvecSouffle(500)).Signature,
                Is.EqualTo(ApercuDeToutAmeliorer.Lire(AvecSouffle(500)).Signature));
        }
    }
}
