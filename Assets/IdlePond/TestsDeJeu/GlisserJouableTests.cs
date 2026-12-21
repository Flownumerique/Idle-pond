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
    /// Navigation libre : glisser dans les deux axes sans commande économique, appel et suivi.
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

        IEnumerator VerifierLeRetourDEnsemble(bool attendre)
        {
            partie.Remplacer(NoueElargieJouableTests.Epanouie());
            yield return null;
            yield return null;
            scene.Choisir(ModeDeCadrage.Heros);
            scene.Navigation.Poser(140, -210);
            scene.Navigation.ReglerLeZoom(1.7);
            scene.MontrerLEnsemble(true);
            if (attendre) { yield return null; yield return null; }
            scene.MontrerLEnsemble(false);
            yield return null;
            Assert.That(scene.Mode, Is.EqualTo(ModeDeCadrage.Heros));
            Assert.That(scene.Navigation.CibleX, Is.EqualTo(140));
            Assert.That(scene.Navigation.CibleY, Is.EqualTo(-210));
            Assert.That(scene.Navigation.Zoom, Is.EqualTo(1.7));
            Assert.That(scene.Navigation.SuitLeHeros, Is.False, "revenir ne reprend pas un suivi détaché");
        }

        [UnityTest]
        public IEnumerator Ensemble_restitue_le_regard_et_le_zoom() => VerifierLeRetourDEnsemble(true);

        [UnityTest]
        public IEnumerator Un_aller_retour_entre_deux_images_restitue_aussi_le_regard() => VerifierLeRetourDEnsemble(false);

        [UnityTest]
        public IEnumerator Le_cadrage_libre_au_fond_montre_la_rive_en_portrait()
        {
            partie.Remplacer(NoueElargieJouableTests.Epanouie());
            yield return null;
            yield return null;
            scene.ImposerLaTaille(390, 600);
            scene.Choisir(ModeDeCadrage.Lieu);
            scene.Navigation.Poser(225, -100000, false, true);
            yield return null;
            var fond = -scene.BandesOuvertes * Gabarits.HAUTEUR_DE_BANDE;
            Assert.That(scene.Rendu.Champ.Bas, Is.LessThan(fond), "la roche à creuser est visible");
            Assert.That(scene.Rendu.Champ.Haut, Is.GreaterThanOrEqualTo(fond + Gabarits.HAUTEUR_DE_BANDE));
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
            Assert.That(System.Math.Abs(scene.DecalageDuLieu), Is.GreaterThanOrEqualTo(System.Math.Abs(apres)), "le petit glisser est continu");
            yield return Glisser(-sens * 150f, 160f);
            Assert.That(scene.Navigation.SuitLeHeros, Is.False, "le déplacement diagonal est aussi libre");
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
            Assert.That(scene.Navigation.CibleX, Is.InRange(BordsDuDecor.ORDINAIRES.Gauche, BordsDuDecor.ORDINAIRES.Droite));
        }

        [UnityTest]
        public IEnumerator Glisser_ne_recolte_pas_et_ne_paie_rien()
        {
            partie.Remplacer(NoueElargieJouableTests.Epanouie());
            yield return null;
            yield return null;
            var boucle = Object.FindAnyObjectByType<Boucle>();
            boucle.enabled = false;
            var avant = partie.Etat;
            yield return Glisser(60, -120);
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant.Cycle.ManaCourant));
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(avant.Cycle.PaliersOuverts));
            Assert.That(partie.Etat.Cycle.Bonus, Is.EqualTo(avant.Cycle.Bonus));
            boucle.enabled = true;
        }

        [UnityTest]
        public IEnumerator Appeler_le_heros_conserve_la_camera_et_recentrer_reprend_le_suivi()
        {
            partie.Remplacer(NoueElargieJouableTests.Epanouie());
            yield return null;
            yield return null;
            scene.Observer(0);
            yield return new WaitForSecondsRealtime(0.5f);
            var x = scene.Navigation.CibleX;
            var y = scene.Navigation.CibleY;
            var depart = scene.Promenade.Position;
            Assert.That(scene.FaireVenirLeHeros(), Is.True);
            yield return null;
            Assert.That(scene.Navigation.CibleX, Is.EqualTo(x));
            Assert.That(scene.Navigation.CibleY, Is.EqualTo(y));
            Assert.That(scene.Promenade.EnRoute, Is.True);
            Assert.That(System.Math.Abs(scene.Promenade.Position.Y - depart.Y), Is.LessThanOrEqualTo(PromenadeDuHeros.VITESSE * 0.1 + 1e-9), "à un arrondi près");
            scene.RecentrerSurLeHeros();
            Assert.That(scene.Navigation.SuitLeHeros, Is.True);
        }
    }
}
