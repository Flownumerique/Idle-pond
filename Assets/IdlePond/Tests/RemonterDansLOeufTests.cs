using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine.UIElements;
using Ecran = IdlePond.Jeu.UI.AmeliorationsDeRenaissance;

namespace IdlePond.Tests
{
    /// NAVIGATION §5 : Échap ou Retour remonte d'un cran dans l'œuf — l'aperçu de « Tout
    /// améliorer » s'annule d'abord, puis le sous-écran des tribus rend les quatre cartes ;
    /// un recul ne dépense ni ne confirme jamais rien.
    public class RemonterDansLOeufTests
    {
        [Test]
        public void L_apercu_puis_les_tribus_puis_plus_rien()
        {
            var etat = VueDesTribusTests.Partie(1e6);
            var depense = 0;
            var ecran = new Ecran(new VisualElement(), _ => depense++, () => depense++);
            ecran.Rafraichir(etat);
            ecran.OuvrirLesTribus(true);
            ecran.OuvrirLApercu(etat);
            Assert.That(ecran.PeutRemonter);

            Assert.That(ecran.Remonter(), "l'aperçu se ferme");
            Assert.That(ecran.ApercuOuvert, Is.False);
            Assert.That(ecran.TribusOuvertes, "le sous-écran reste");
            Assert.That(ecran.Remonter(), "le sous-écran rend les quatre cartes");
            Assert.That(ecran.TribusOuvertes, Is.False);
            Assert.That(ecran.PeutRemonter, Is.False);
            Assert.That(ecran.Remonter(), Is.False, "plus rien : Échap fermera le volet");
            Assert.That(depense, Is.EqualTo(0), "reculer n'achète rien");
        }

        [Test]
        public void Sans_confirmation_la_preparation_n_a_rien_a_annuler()
        {
            var renaissance = new IdlePond.Jeu.UI.Renaissance(new VisualElement(), _ => Assert.Fail("rien ne renaît"), () => true);
            Assert.That(renaissance.ConfirmationDemandee, Is.False);
            Assert.That(renaissance.Remonter(), Is.False);
        }
    }
}
