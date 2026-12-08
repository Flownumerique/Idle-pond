using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// Ticket #56 (revue Alevin) : Grandir dit le niveau visé et ce qu'il ajoute à toute la mare,
    /// par les calculs du noyau, sans rien dépenser.
    public class GrandirApercuTests
    {
        [Test]
        public void Grandir_dit_le_niveau_vise_et_l_effet_sur_toute_la_mare()
        {
            var etat = EtatDeTravail.Creer();
            var racine = new VisualElement();
            var heros = new Heros(racine, () => { });
            heros.Rafraichir(etat);

            var n = etat.Cycle.NiveauDuHeros;
            Assert.That(racine.Q<Label>("heros-cible").text, Is.EqualTo(Format.Remplir(E.GRANDIR_VERS, n, n + 1)));
            var grandi = etat with { Cycle = etat.Cycle with { NiveauDuHeros = n + 1 } };
            var enPlus = Economie.ProductionTotaleParSeconde(grandi).Sub(Economie.ProductionTotaleParSeconde(etat));
            var global = racine.Q<Label>("heros-global");
            if (enPlus.Gt(0))
                Assert.That(global.text, Is.EqualTo(Format.Remplir(E.GRANDIR_EFFET_GLOBAL, Format.Montant(enPlus))));
            else
                Assert.That(global.style.display.value, Is.EqualTo(DisplayStyle.None));
        }
    }
}
