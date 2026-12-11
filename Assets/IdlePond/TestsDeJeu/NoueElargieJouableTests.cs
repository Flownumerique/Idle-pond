using System.Collections;
using System.Collections.Generic;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// La Noue élargie dans la scène (#30) : le décor suit les améliorations locales, le cadrage
    /// « le lieu » se parcourt jusqu'aux bords réels et pas plus loin, la renaissance ramène la
    /// Noue naturelle.
    /// </summary>
    public class NoueElargieJouableTests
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

        internal static EtatJeu Epanouie()
        {
            var e = ScenePixelTests.EtatDeLaNoue(16, false);
            var bonus = new Dictionary<string, int>
            {
                [NoueElargie.VASE] = 5, [NoueElargie.HERBIER] = 5, [NoueElargie.RACINES] = 3, [NoueElargie.EAU_CALME] = 5,
            };
            return e with { Cycle = e.Cycle with { Bonus = bonus } };
        }

        [UnityTest]
        public IEnumerator Le_lieu_se_parcourt_jusqu_aux_bords_reels()
        {
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1600, 430);
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            yield return null;
            yield return null;
            var naturel = scene.Rendu.Champ;
            Assert.That(scene.Decor.Extension, Is.EqualTo(0));
            Assert.That(scene.PeutExplorer(-1), Is.False, "une Noue naturelle ne se parcourt pas");

            partie.Remplacer(Epanouie());
            yield return null;
            yield return null;
            Assert.That(scene.Decor.Extension, Is.EqualTo(NoueElargie.EXTENSION_MAX));
            Assert.That(scene.Rendu.Champ, Is.EqualTo(naturel), "élargir ne bouge pas la caméra : mêmes repères");
            Assert.That(scene.PeutExplorer(-1), Is.True);

            for (var i = 0; i < 30; i++) scene.Explorer(-1);
            yield return null;
            Assert.That(scene.Rendu.Champ.Gauche, Is.EqualTo(NoueElargie.Bords(NoueElargie.EXTENSION_MAX).Gauche), "jusqu'au bord gauche réel");
            Assert.That(scene.PeutExplorer(-1), Is.False, "et pas plus loin");
            for (var i = 0; i < 30; i++) scene.Explorer(+1);
            yield return null;
            Assert.That(scene.Rendu.Champ.Gauche + scene.Rendu.Champ.Largeur, Is.EqualTo(NoueElargie.DROITE_DU_DECOR));
            Assert.That(scene.PeutExplorer(+1), Is.False);

            // La renaissance : les améliorations locales retombent, la Noue redevient naturelle.
            partie.Remplacer(Renaissance.Renaitre(partie.Etat));
            yield return null;
            yield return null;
            Assert.That(scene.Decor.Extension, Is.EqualTo(0));
            Assert.That(scene.PeutExplorer(+1) || scene.PeutExplorer(-1), Is.False);
        }
    }
}
