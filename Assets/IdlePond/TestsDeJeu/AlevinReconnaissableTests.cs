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
    /// Reconnaître son alevin (ticket #20) : la fiche « Toi » montre le poisson de la mare, au
    /// même stade ; les représentants ne l'écrasent pas tant qu'il est petit ; le premier
    /// toucher de la séance le désigne d'un éclair.
    /// </summary>
    public class AlevinReconnaissableTests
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

        [UnityTest]
        public IEnumerator Les_representants_nagent_a_la_taille_de_leur_troupe_tant_que_l_alevin_est_petit()
        {
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(1, false));
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            yield return null;
            yield return null;
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(0));
            Assert.That(scene.Nageurs.Representants, Is.EqualTo(2), "le Coryphée et la Doyenne restent en tête de leur troupe");
            Assert.That(scene.Nageurs.RepresentantsEnGrand, Is.EqualTo(0));
            Assert.That(scene.Nageurs.LargeurDuRepresentant(Tribus.VAIRON), Is.EqualTo(Gabarits.CADRE_D_ESPECE.Largeur));
            // Les longueurs de poisson, pas les cadres : celui des tribus, commun, tient la voile
            // de l'ombre et dépasse en largeur le corps de l'alevin sans être plus long.
            Assert.That(Gabarits.LONGUEUR_DE_TROUPE, Is.LessThan(Gabarits.LONGUEURS_DU_CORPS[0]),
                "l'alevin reste le plus grand de la surface");

            // Niveau 16 : stade 2, 63 px — il a rattrapé les représentants, qui nagent en grand.
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            yield return null;
            yield return null;
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(2));
            Assert.That(scene.Nageurs.Representants, Is.EqualTo(2));
            Assert.That(scene.Nageurs.RepresentantsEnGrand, Is.EqualTo(2));
            Assert.That(scene.Nageurs.LargeurDuRepresentant(Tribus.VAIRON), Is.EqualTo(Gabarits.CADRE_DE_REPRESENTANT.Largeur));
        }

        [UnityTest]
        public IEnumerator Le_premier_toucher_de_la_seance_allume_l_alevin_une_seule_fois()
        {
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(1, false));
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            yield return null;
            yield return null;
            Assert.That(scene.Heros.PremierToucherRecu, Is.False);
            Assert.That(scene.Heros.EclairAllume, Is.False);

            partie.Toucher();
            yield return null;
            Assert.That(scene.Heros.PremierToucherRecu, Is.True);
            Assert.That(scene.Heros.EclairAllume, Is.True, "au premier toucher, il s'allume");
            Assert.That(scene.Heros.SursautA(Time.timeAsDouble), Is.EqualTo(4), "et bondit plus haut qu'à l'ordinaire");

            yield return new WaitForSeconds(0.7f);
            Assert.That(scene.Heros.EclairAllume, Is.False);
            partie.Toucher();
            yield return null;
            Assert.That(scene.Heros.EclairAllume, Is.False, "les touchers suivants le font seulement sursauter");
            Assert.That(scene.Heros.SursautA(Time.timeAsDouble), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator La_fiche_montre_le_poisson_de_la_mare_au_meme_stade()
        {
            // Une partie reprise : l'état arrive tout fait, sans passer par les achats.
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            UIDocument document = null;
            for (var i = 0; i < 120 && document == null; i++)
            {
                yield return null;
                var d = Object.FindAnyObjectByType<UIDocument>();
                if (d != null && d.rootVisualElement?.Q<VisualElement>("portrait-du-heros") != null) document = d;
            }
            Assert.That(document, Is.Not.Null, "la fiche du héros n'a pas de portrait");
            document.GetComponent<RacineDeLInterface>().Ouvrir(Tiroir.Toi);
            yield return null;
            yield return null;

            var portrait = document.rootVisualElement.Q<VisualElement>("portrait-du-heros");
            Assert.That(portrait.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "le portrait remplace l'icône");
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(2));
            // Le corps nage (six images par seconde) : c'est l'une des images du stade de la mare.
            var nage = new System.Collections.Generic.List<Sprite>();
            for (var i = 0; i < Gabarits.IMAGES_DE_NAGE; i++) nage.Add(scene.Catalogue.CorpsDe(2, i));
            Assert.That(nage, Has.Member(portrait.Q("portrait-corps").style.backgroundImage.value.sprite),
                "le corps du stade qu'il a dans la mare");
            Assert.That(portrait.Q("portrait-marque-noue").style.backgroundImage.value.sprite, Is.SameAs(scene.Catalogue.MarqueDe("noue", 2)),
                "et la marque de la Noue");
            Assert.That(portrait.Q("portrait-runes"), Is.Null, "pas d'éveil sans renaissance");
            var marque = portrait.Q("portrait-marque-noue").layout;
            var corps = portrait.Q("portrait-corps").layout;
            Assert.That(marque.position, Is.EqualTo(corps.position), "la marque tombe sur le corps");
            // Revue #20 : dessiné, le portrait est le centre de la fiche, plus large que la vignette.
            var vignette = document.rootVisualElement.Q("vignette-heros");
            Assert.That(vignette.parent.ClassListContains("fiche-tete-grande"), "le portrait prend la tête de la fiche");
            Assert.That(vignette.layout.width, Is.GreaterThan(176f), "et toute sa largeur");

            // Il redevient petit (une renaissance) : la fiche suit la mare.
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(1, false));
            yield return null;
            yield return null;
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(0));
            var petit = new System.Collections.Generic.List<Sprite>();
            for (var i = 0; i < Gabarits.IMAGES_DE_NAGE; i++) petit.Add(scene.Catalogue.CorpsDe(0, i));
            Assert.That(petit, Has.Member(portrait.Q("portrait-corps").style.backgroundImage.value.sprite));
        }
    }
}
