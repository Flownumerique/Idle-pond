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
                "Boutons d'action", "Cartes", "Filtres, puces, annonce", "Six états", "Cadres pixel",
            }));
        }

        [Test, Description("refonte, phase 2 : chaque composant touchable a une case par état, dans l'ordre")]
        public void Chaque_composant_a_ses_six_etats()
        {
            var planche = PlancheDesComposants.Construire();
            var rangees = planche.Query<VisualElement>(className: "etats-rangee").ToList();
            Assert.That(rangees, Has.Count.EqualTo(8));
            foreach (var rangee in rangees)
            {
                var libelles = rangee.Query<Label>(className: "etats-libelle").ToList().Select(l => l.text);
                Assert.That(libelles, Is.EqualTo(PlancheDesComposants.LIBELLES_DES_ETATS));
            }
        }

        [Test, Description("un état posé à l'arrêt porte la classe jumelle de sa pseudo-classe")]
        public void Les_etats_portent_leur_classe_jumelle()
        {
            var planche = PlancheDesComposants.Construire();
            var filtres = planche.Query<VisualElement>(className: "etats-rangee").ToList()[3]
                .Query<VisualElement>(className: "filtre").ToList();
            Assert.That(filtres, Has.Count.EqualTo(6));
            Assert.That(filtres[1].ClassListContains("etat-survol"), Is.True);
            Assert.That(filtres[2].ClassListContains("etat-enfonce"), Is.True);
            Assert.That(filtres[3].ClassListContains("etat-focus"), Is.True);
            Assert.That(filtres[4].ClassListContains("actif"), Is.True);
            Assert.That(filtres[5].ClassListContains("inactif") && !filtres[5].enabledSelf, Is.True);
        }

        [Test, Description("Mare.uss : chaque :hover, :active, :focus a sa classe jumelle dans la même règle")]
        public void Chaque_pseudo_classe_a_sa_jumelle()
        {
            var chemin = System.IO.Path.Combine(UnityEngine.Application.dataPath, "IdlePond", "Jeu", "UI", "Mare.uss");
            var uss = System.Text.RegularExpressions.Regex.Replace(System.IO.File.ReadAllText(chemin), @"/\*.*?\*/", "",
                System.Text.RegularExpressions.RegexOptions.Singleline);
            foreach (System.Text.RegularExpressions.Match regle in System.Text.RegularExpressions.Regex.Matches(uss, @"([^{}]+)\{"))
            {
                var selecteurs = regle.Groups[1].Value.Split(',').Select(s => s.Trim()).ToList();
                foreach (var s in selecteurs.Where(s => System.Text.RegularExpressions.Regex.IsMatch(s, @":(hover|active|focus)\b")))
                {
                    var jumeau = System.Text.RegularExpressions.Regex.Replace(s, @":hover\b", ".etat-survol");
                    jumeau = System.Text.RegularExpressions.Regex.Replace(jumeau, @":active\b", ".etat-enfonce");
                    jumeau = System.Text.RegularExpressions.Regex.Replace(jumeau, @":focus\b", ".etat-focus");
                    jumeau = System.Text.RegularExpressions.Regex.Replace(jumeau, @"^\.pc ", "");
                    Assert.That(selecteurs, Does.Contain(jumeau), $"« {s} » n'a pas de jumeau « {jumeau} »");
                }
            }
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
