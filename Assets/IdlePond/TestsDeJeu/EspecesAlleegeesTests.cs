using System.Collections;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// La liste Espèces au rythme de l'exploration (ticket #35) : le banc présent d'abord, un
    /// seul indice pour la prochaine rencontre, les lieux inaccessibles repliés, et la façon
    /// d'améliorer seulement une fois une espèce accueillie.
    /// </summary>
    public class EspecesAlleegeesTests
    {
        Partie partie;

        [SetUp]
        public void Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        static bool Montre(VisualElement e) => e != null && e.resolvedStyle.display != DisplayStyle.None;

        [UnityTest]
        public IEnumerator Une_partie_neuve_montre_le_banc_present_et_un_seul_indice()
        {
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            UIDocument document = null;
            for (var i = 0; i < 120 && document == null; i++)
            {
                yield return null;
                var d = Object.FindAnyObjectByType<UIDocument>();
                if (d != null && d.rootVisualElement?.Q<VisualElement>("filtres-especes") != null) document = d;
            }
            Assert.That(document, Is.Not.Null);
            document.GetComponent<RacineDeLInterface>().Ouvrir(Tiroir.Especes);
            yield return null;
            yield return null;

            var racine = document.rootVisualElement;
            var premiere = Especes.Toutes.OrderBy(e => e.Palier).First();
            var seconde = Especes.Toutes.Where(e => e.Palier > premiere.Palier).OrderBy(e => e.Palier).First();
            // Les rangées de bonus d'Explorer partagent la classe : on ne lit que celles des tribus.
            var montrees = racine.Query<VisualElement>(className: "rangee-espece").ToList()
                .Where(c => c.name != null && c.name.StartsWith("espece-")).Where(Montre).Select(c => c.name).ToList();
            Assert.That(montrees, Is.EqualTo(new[] { "espece-" + premiere.Id, "espece-" + seconde.Id }),
                "le banc présent, puis l'indice de la prochaine rencontre, rien d'autre");
            Assert.That(Montre(racine.Q<VisualElement>("filtres-especes")), Is.False, "un seul lieu : pas de filtres");
            Assert.That(Montre(racine.Q<VisualElement>("comparaison")), Is.False, "aucune tribu à comparer");
            Assert.That(Montre(racine.Q<VisualElement>("lieu-a-venir")), Is.False);

            partie.Convaincre(premiere.Id);
            yield return null;
            yield return null;
            Assert.That(Montre(racine.Q<VisualElement>("espece-" + premiere.Id)), Is.True, "la carte du premier vairon est là");
            Assert.That(Montre(racine.Q<VisualElement>("au-seuil-" + premiere.Id)), Is.True, "« jusqu'au prochain bonus » dans son détail");
            Assert.That(Montre(racine.Q<VisualElement>("filtres-especes")), Is.False, "toujours un seul lieu");
            Assert.That(Montre(racine.Q<VisualElement>("comparaison")), Is.False, "une seule tribu : rien à comparer");
            // La seconde tribu se trouve plus bas : on y creuse, de quoi l'accueillir.
            var etat = partie.Etat;
            partie.Remplacer(etat with
            {
                Cycle = etat.Cycle with { PaliersOuverts = seconde.Palier + 1, ManaCourant = new IdlePond.Noyau.Decimal(1e9) },
                Permanent = etat.Permanent with { ContenanceMana = new IdlePond.Noyau.Decimal(1e12) },
            });
            partie.Convaincre(seconde.Id);
            yield return null;
            yield return null;
            Assert.That(partie.Etat.Cycle.Especes[seconde.Id].Debloquee, Is.True, "la seconde tribu est accueillie");
            Assert.That(Montre(racine.Q<VisualElement>("comparaison")), Is.True, "la comparaison paraît à la deuxième tribu");
        }
    }
}
