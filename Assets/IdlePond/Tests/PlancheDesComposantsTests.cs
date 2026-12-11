using System.Linq;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace IdlePond.Tests
{
    /// Ticket #55 : la planche des composants se construit hors de toute partie, et montre
    /// chaque cause de blocage du #56 avec sa ligne d'explication.
    public class PlancheDesComposantsTests
    {
        [Test, Description("la planche a ses six sections, dans l'ordre")]
        public void La_planche_a_ses_sections()
        {
            var planche = PlancheDesComposants.Construire();
            Assert.That(planche.name, Is.EqualTo(PlancheDesComposants.NOM));
            Assert.That(PlancheDesComposants.Sections(planche), Is.EqualTo(new[]
            {
                "Textes et couleurs", "Compteurs et jauge", "Boutons d'achat (#56)",
                "Boutons d'action", "Cartes", "Filtres, puces, annonce",
            }));
        }

        [Test, Description("chaque bouton d'achat bloqué dit pourquoi ; le payable ne dit rien")]
        public void Chaque_blocage_se_dit()
        {
            var planche = PlancheDesComposants.Construire();
            var achats = planche.Query<VisualElement>(className: "bouton-large")
                .Where(b => b.Q<Label>(className: "bouton-cout") != null).ToList();
            Assert.That(achats, Has.Count.EqualTo(8));
            Assert.That(achats[0].ClassListContains("inactif"), Is.False, "le payable est actif");
            Assert.That(achats.Skip(1).All(b => b.ClassListContains("inactif")), Is.True, "les autres sont éteints");
            var raisons = planche.Query<Label>(className: "raison-d-achat").ToList()
                .Where(l => l.style.display != DisplayStyle.None && !string.IsNullOrEmpty(l.text)).ToList();
            Assert.That(raisons, Has.Count.EqualTo(7), "une ligne par cause, aucune sous le payable");
        }
    }
}
