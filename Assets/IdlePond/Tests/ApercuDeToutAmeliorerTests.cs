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
            foreach (var entree in lecture.Entrees)
                Assert.That(entree.Apres, Is.EqualTo(Economie.RangDAmelioration(apres, entree.Amelioration.Id)), entree.Amelioration.Id);
            var achetees = IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance.Toutes
                .Count(a => Economie.RangDAmelioration(apres, a.Id) > Economie.RangDAmelioration(etat, a.Id));
            Assert.That(lecture.Entrees.Count, Is.EqualTo(achetees), "ni oubli ni doublon");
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
        public void Une_tribu_jamais_approchee_n_est_pas_nommee()
        {
            var etat = AvecSouffle(1e12);
            var lecture = ApercuDeToutAmeliorer.Lire(etat);
            var lointaines = lecture.Entrees.Where(e => e.Amelioration.Portee == PorteeDAmelioration.Ciblee
                && Especes.Toutes.First(s => s.Id == e.Amelioration.Espece).Palier >= etat.Cycle.PaliersOuverts).ToList();
            Assert.That(lointaines, Is.Not.Empty, "assez de Souffle pour toucher une tribu lointaine");
            Assert.That(lointaines.All(e => e.Nom == E.APERCU_TOUT_TRIBU_A_VENIR), Is.True);
            foreach (var entree in lointaines)
                Assert.That(entree.Nom, Does.Not.Contain(Format.NomDeLEspece(entree.Amelioration.Espece)));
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
