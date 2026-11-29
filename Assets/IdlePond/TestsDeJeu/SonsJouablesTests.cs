using System.Collections;
using System.Linq;
using IdlePond.Jeu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Le son dans la vraie scène (spec du 2026-11-29) : l'ambiance de la Noue joue dès
    /// l'arrivée, et un toucher fait sonner une voix.
    /// </summary>
    public class SonsJouablesTests
    {
        const long DEPART_MS = 1_700_000_000_000L;
        Partie partie;

        [SetUp]
        public void Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(DEPART_MS));
            ServicesDePartie.Installer(partie);
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        static AudioSource[] Sources() => Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude);

        [UnityTest]
        public IEnumerator L_ambiance_joue_et_le_toucher_sonne()
        {
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            for (var i = 0; i < 30; i++) yield return null;

            var ambiance = Sources().FirstOrDefault(s => s.clip != null && s.clip.name == "ambiance-noue");
            Assert.That(ambiance, Is.Not.Null, "l'ambiance de la Noue n'est posée sur aucune source");
            Assert.That(ambiance.isPlaying, Is.True);
            Assert.That(ambiance.loop, Is.True);

            partie.Toucher();
            yield return null;
            var voix = Sources().FirstOrDefault(s => s.clip != null && s.clip.name == "toucher");
            Assert.That(voix, Is.Not.Null, "le toucher n'a fait sonner aucune voix");
            Assert.That(voix.isPlaying, Is.True);
            Assert.That(voix.pitch, Is.InRange(0.89f, 1.123f));
        }
    }
}
