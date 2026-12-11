using System.Collections;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// #30 : glisser le doigt sur l'eau explore la Noue élargie d'un pas, comme les flèches ; un
    /// geste court ou vertical n'explore pas ; une Noue naturelle ne se parcourt pas.
    /// </summary>
    public class GlisserJouableTests
    {
        Partie partie;
        RacineDeLInterface racine;
        SceneDeLaMare scene;
        VisualElement toucher;

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            toucher = racine.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("toucher");
        }

        [TearDown]
        public void Ranger()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        IEnumerator Glisser(float dx, float dy)
        {
            var centre = toucher.worldBound.center;
            yield return Doigt.Glisser(toucher, centre, centre + new Vector2(dx, dy));
        }

        [UnityTest]
        public IEnumerator Glisser_explore_la_noue_elargie()
        {
            partie.Remplacer(NoueElargieJouableTests.Epanouie());
            scene.Choisir(ModeDeCadrage.Lieu);
            scene.Recentrer();
            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(scene.PeutExplorer(-1) || scene.PeutExplorer(+1), Is.True, "la Noue épanouie se parcourt");

            var sens = scene.PeutExplorer(+1) ? +1 : -1;
            // Le doigt tire l'eau : glisser vers la gauche montre ce qui est à droite (+1).
            yield return Glisser(-sens * 200f, 10f);
            Assert.That(System.Math.Sign(scene.DecalageDuLieu), Is.EqualTo(sens), "un pas du côté montré");

            var apres = scene.DecalageDuLieu;
            yield return Glisser(-sens * 30f, 0f);
            Assert.That(scene.DecalageDuLieu, Is.EqualTo(apres), "trop court : un toucher, pas un glisser");
            yield return Glisser(-sens * 150f, 160f);
            Assert.That(scene.DecalageDuLieu, Is.EqualTo(apres), "trop vertical : pas un glisser");
        }

        [UnityTest]
        public IEnumerator Une_noue_naturelle_ne_se_parcourt_pas()
        {
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            scene.Choisir(ModeDeCadrage.Lieu);
            scene.Recentrer();
            for (var i = 0; i < 5; i++) yield return null;
            yield return Glisser(-200f, 0f);
            yield return Glisser(200f, 0f);
            Assert.That(scene.DecalageDuLieu, Is.EqualTo(0));
        }
    }
}
