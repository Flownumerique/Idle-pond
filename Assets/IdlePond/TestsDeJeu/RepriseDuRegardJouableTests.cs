using System.Collections;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// #124 (option B, 2026-12-11) : à la reprise, la mare montre le dernier regard gardé, s'il
    /// tient encore ; après une renaissance, le fond. Le regard s'écrit avec la sauvegarde.
    /// </summary>
    public class RepriseDuRegardJouableTests
    {
        Partie partie;
        SceneDeLaMare scene;

        [SetUp]
        public void Preparer()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L), ScenePixelTests.EtatDeLaNoue(16, false));
            ServicesDePartie.Installer(partie);
        }

        [TearDown]
        public void Ranger()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        IEnumerator Charger()
        {
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            for (var i = 0; i < 30; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Le_regard_garde_revient_a_la_reprise()
        {
            DernierRegard.Ecrire(Boucle.DossierDeSauvegarde(), DernierRegard.Depuis(ModeDeCadrage.Lieu, 2, 0, 0));
            yield return Charger();
            Assert.That(scene.BandeObservee, Is.EqualTo(2), "le creux regardé avant la fermeture");
        }

        [UnityTest]
        public IEnumerator Apres_une_renaissance_on_repart_du_fond()
        {
            DernierRegard.Ecrire(Boucle.DossierDeSauvegarde(), DernierRegard.Depuis(ModeDeCadrage.Lieu, 2, 0, 5));
            yield return Charger();
            Assert.That(scene.BandeObservee, Is.Null, "un regard d'une autre vie ne revient pas");
            Assert.That(scene.Mode, Is.EqualTo(ModeDeCadrage.Lieu));
        }

        [UnityTest]
        public IEnumerator Le_regard_s_ecrit_avec_la_sauvegarde()
        {
            yield return Charger();
            scene.Observer(1);
            // La boucle sauvegarde toutes les dix secondes.
            yield return new WaitForSecondsRealtime(11f);
            var garde = DernierRegard.Lire(Boucle.DossierDeSauvegarde());
            Assert.That(garde, Is.Not.Null);
            Assert.That(DernierRegard.Revalider(garde, partie.Etat).Bande, Is.EqualTo(1));
        }
    }
}
