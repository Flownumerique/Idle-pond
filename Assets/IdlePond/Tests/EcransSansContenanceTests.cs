using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace IdlePond.Tests
{
    /// <summary>
    /// Capacité éteinte (2026-12-21) : plus rien à l'écran ne parle de capacité. La barre n'a plus
    /// de réserve ; la fiche du héros n'a plus ni gain du séjour, ni tuile de capacité, ni détail.
    /// </summary>
    public class EcransSansContenanceTests
    {
        static bool Visible(VisualElement e) => e.style.display != DisplayStyle.None;

        [Test]
        public void La_barre_n_a_plus_de_reserve()
        {
            var racine = new VisualElement();
            var barre = new Barre(racine, () => { });
            barre.Rafraichir(EtatDeTravail.Creer());
            Assert.That(Visible(racine.Q("barre-reserve")), Is.EqualTo(Constantes.CONTENANCE_ACTIVE));
        }

        [Test]
        public void La_fiche_du_heros_ne_parle_plus_de_capacite()
        {
            var racine = new VisualElement();
            var fiche = new FicheDuHeros(racine);
            fiche.Rafraichir(EtatDeTravail.Creer());
            Assert.That(Visible(racine.Q(className: "fiche-sejour")), Is.EqualTo(Constantes.CONTENANCE_ACTIVE), "gain du séjour");
            Assert.That(Visible(racine.Q("fiche-contenance-detail")), Is.EqualTo(Constantes.CONTENANCE_ACTIVE), "détail de la capacité");
            Assert.That(Visible(racine.Q(className: "contenance-bloque")), Is.False, "plus de quoi porter");
            foreach (var label in racine.Query<Label>().ToList())
                if (label.text == IdlePond.Noyau.Donnees.Textes.Ecran.FICHE_CONTENANCE)
                    Assert.That(Visible(label.parent), Is.EqualTo(Constantes.CONTENANCE_ACTIVE), "tuile de capacité");
        }
    }
}
