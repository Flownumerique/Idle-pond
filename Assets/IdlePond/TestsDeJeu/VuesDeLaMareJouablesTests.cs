using System.Collections;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Ticket #46 : contempler la mare, ou la garder avec le seul mana, puis revenir sans rien
    /// perdre. Le tiroir ouvert se ferme en entrant ; tout revient en sortant.
    /// </summary>
    public class VuesDeLaMareJouablesTests
    {
        RacineDeLInterface racine;
        VisualElement arbre;

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            ServicesDePartie.Installer(new Partie(new HorlogeFigee(1_700_000_000_000L)));
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        static bool Affiche(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None
            && e.resolvedStyle.visibility != Visibility.Hidden;

        [UnityTest]
        public IEnumerator Contempler_cache_l_interface_et_revenir_la_rend()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            racine.ChoisirLaVue(VueDeLaMare.Contemplation);
            yield return null;
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun), "le tiroir se ferme");
            Assert.That(Affiche(arbre.Q("dock")), Is.False);
            Assert.That(Affiche(arbre.Q("navigation-laterale")), Is.False);
            Assert.That(Affiche(arbre.Q("barre")), Is.False);
            Assert.That(Affiche(arbre.Q("creuser")), Is.False, "pas d'achat sans bouton");
            Assert.That(Affiche(arbre.Q("retour-de-vue")), Is.True);
            Assert.That(Affiche(arbre.Q("scene")), Is.True, "la mare reste");

            racine.ChoisirLaVue(VueDeLaMare.Normale);
            yield return null;
            yield return null;
            // Au PC en paysage, la colonne de gauche tient lieu de dock (recette du 18 décembre).
            Assert.That(Affiche(arbre.Q("dock")) || Affiche(arbre.Q("navigation-laterale")), Is.True, "la navigation revient");
            Assert.That(Affiche(arbre.Q("barre")), Is.True);
            Assert.That(Affiche(arbre.Q("retour-de-vue")), Is.False);
        }

        [UnityTest]
        public IEnumerator L_affichage_minimal_garde_le_mana_et_son_debit()
        {
            racine.ChoisirLaVue(VueDeLaMare.Minimaliste);
            yield return null;
            yield return null;
            Assert.That(Affiche(arbre.Q("mana-valeur")), Is.True);
            Assert.That(Affiche(arbre.Q("dock")), Is.False);
            Assert.That(Affiche(arbre.Q("toucher-valeur")), Is.False);
            Assert.That(Affiche(arbre.Q("retour-de-vue")), Is.True);
            racine.ChoisirLaVue(VueDeLaMare.Normale);
        }
    }
}
