using System.Collections.Generic;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #46 : contemplation et affichage minimal. Échap en revient ; aucun raccourci n'y
    /// achète ; la racine porte la classe de la vue, et une seule à la fois.
    /// </summary>
    public class VuesDeLaMareTests
    {
        [Test]
        public void Echap_quitte_la_vue_reduite_avant_d_ouvrir_la_pause()
        {
            Assert.That(Raccourcis.Echap(false, false, false, false, vueReduite: true), Is.EqualTo(Recul.QuitterLaVue));
            Assert.That(Raccourcis.Echap(false, false, false, false, vueReduite: false), Is.EqualTo(Recul.OuvrirLaPause));
        }

        [Test]
        public void Aucun_raccourci_ne_joue_en_vue_reduite()
        {
            var r = Reglages.ParDefaut;
            Assume.That(Raccourcis.Permis(r, false, false), Is.True);
            Assert.That(Raccourcis.Permis(r, false, false, vueReduite: true), Is.False, "Espace creuserait sans bouton visible");
        }

        [Test]
        public void La_racine_porte_la_classe_de_la_vue_et_le_retour_se_montre()
        {
            var racine = new VisualElement();
            var vues = new List<VueDeLaMare>();
            var controle = new VuesDeLaMare(racine, vues.Add);
            var retour = racine.Q<VisualElement>("retour-de-vue");
            Assert.That(retour, Is.Not.Null);
            Assert.That(retour.style.display.value, Is.EqualTo(DisplayStyle.None), "pas de retour en vue normale");

            controle.Choisir(VueDeLaMare.Contemplation);
            Assert.That(racine.ClassListContains(VuesDeLaMare.CLASSE_CONTEMPLATION), Is.True);
            Assert.That(retour.style.display.value, Is.EqualTo(DisplayStyle.Flex));

            controle.Choisir(VueDeLaMare.Minimaliste);
            Assert.That(racine.ClassListContains(VuesDeLaMare.CLASSE_CONTEMPLATION), Is.False, "une vue à la fois");
            Assert.That(racine.ClassListContains(VuesDeLaMare.CLASSE_MINIMALISTE), Is.True);

            controle.Choisir(VueDeLaMare.Normale);
            Assert.That(racine.ClassListContains(VuesDeLaMare.CLASSE_MINIMALISTE), Is.False);
            Assert.That(retour.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(vues, Is.EqualTo(new[] { VueDeLaMare.Contemplation, VueDeLaMare.Minimaliste, VueDeLaMare.Normale }));
        }

        static IdlePond.Noyau.EtatJeu AvecProfondeurs(int ouvertes)
        {
            var e = IdlePond.Noyau.Reducteur.EtatInitial(1);
            return e with { Cycle = e.Cycle with { PaliersOuverts = ouvertes } };
        }

        [Test, Description("revue #66 : les gestes de cadrage se demandent dans une vue réduite, dès deux profondeurs")]
        public void Le_cadrage_se_demande_dans_une_vue_reduite()
        {
            var racine = new VisualElement();
            var controle = new VuesDeLaMare(racine);
            var cadrer = racine.Q<VisualElement>("cadrer-la-vue");
            controle.Rafraichir(AvecProfondeurs(1));
            controle.Choisir(VueDeLaMare.Contemplation);
            Assert.That(cadrer.style.display.value, Is.EqualTo(DisplayStyle.None), "une seule profondeur : rien à cadrer");

            controle.Rafraichir(AvecProfondeurs(2));
            Assert.That(cadrer.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            controle.DemanderLeCadrage(true);
            Assert.That(racine.ClassListContains(VuesDeLaMare.CLASSE_CADRAGE), Is.True);

            controle.Choisir(VueDeLaMare.Normale);
            Assert.That(controle.CadrageDemande, Is.False, "revenir en vue normale range le cadrage");
            Assert.That(racine.ClassListContains(VuesDeLaMare.CLASSE_CADRAGE), Is.False);
            Assert.That(cadrer.style.display.value, Is.EqualTo(DisplayStyle.None));

            controle.DemanderLeCadrage(true);
            Assert.That(controle.CadrageDemande, Is.False, "en vue normale, les gestes sont déjà là");
        }

        [Test]
        public void La_partie_se_lance_en_vue_normale()
        {
            Assert.That(new VuesDeLaMare(null).Vue, Is.EqualTo(VueDeLaMare.Normale));
            Assert.That(VuesDeLaMare.ClasseDe(VueDeLaMare.Normale), Is.Null);
        }
    }
}
