using System.Collections;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Revisiter les profondeurs (ticket #28) et la vue d'ensemble (#29) : rien que la caméra.
    /// Remonter voir ne coûte rien et ne rapporte rien ; une descente ramène au fond ; dans la
    /// vue d'ensemble, toucher une profondeur y va au lieu de récolter.
    /// </summary>
    public class VisiteTests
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

        static VisualElement Racine() => Object.FindAnyObjectByType<UIDocument>()?.rootVisualElement;

        /// Ces tests regardent la caméra, pas la production : la boucle arrêtée, le mana ne
        /// bouge plus d'une image à l'autre, et seul un toucher qui récolterait le changerait.
        static void FigerLaProduction() => BasculerLaBoucle(false);

        /// La boucle fait aussi suivre l'écran à l'état : on la relance une fois le mana relu.
        static void RelancerLaProduction() => BasculerLaBoucle(true);

        static void BasculerLaBoucle(bool active)
        {
            var boucle = Object.FindAnyObjectByType<Boucle>();
            if (boucle != null) boucle.enabled = active;
        }

        static IEnumerator ToucherLaCommande(VisualElement commande)
        {
            Assert.That(commande, Is.Not.Null);
            Racine().Q<ScrollView>("visite-defilement").ScrollTo(commande);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(commande);
        }

        [UnityTest]
        public IEnumerator Le_bloc_camera_evite_les_informations_et_le_bas_de_la_scene()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10 } });
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            var ui = Object.FindAnyObjectByType<RacineDeLInterface>();
            for (var n = 0; n < 30; n++) yield return null;
            ui.Ouvrir(Tiroir.Debloquer);
            for (var n = 0; n < 10; n++) yield return null;
            var racine = Racine();
            var bloc = racine.Q("visite").worldBound;
            var infos = racine.Q("informations-de-la-mare").worldBound;
            var scene = racine.Q("scene").worldBound;
            Assert.That(bloc.xMin, Is.GreaterThanOrEqualTo(scene.xMin - 1));
            Assert.That(bloc.xMax, Is.LessThanOrEqualTo(scene.xMax + 1));
            Assert.That(bloc.yMin, Is.GreaterThanOrEqualTo(scene.yMin - 1));
            Assert.That(bloc.yMax, Is.LessThanOrEqualTo(scene.yMax + 1));
            Assert.That(bloc.Overlaps(infos), Is.False, "lieu, objectif et voyage se suivent hors des commandes");
            var scroller = racine.Q<ScrollView>("visite-defilement");
            Assert.That(scroller.worldBound.height, Is.GreaterThan(0));
            FigerLaProduction();
            var avant = partie.Etat;
            scroller.scrollOffset = new Vector2(0, 1000);
            yield return null;
            Assert.That(partie.Etat, Is.SameAs(avant), "défiler les commandes ne joue aucune action");
            RelancerLaProduction();
        }

        [UnityTest]
        public IEnumerator Remonter_voir_ne_bouge_que_la_camera()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 4 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            VisualElement plusHaut = null;
            for (var i = 0; i < 120 && (plusHaut == null || plusHaut.resolvedStyle.display == DisplayStyle.None); i++)
            {
                yield return null;
                plusHaut = Racine()?.Q("visite-plus-haut");
            }
            Assert.That(plusHaut, Is.Not.Null);
            Assert.That(plusHaut.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "deux profondeurs ouvertes : on peut remonter voir");
            Assert.That(scene.BandeObservee, Is.Null, "on part du fond");
            var hautDuFond = scene.Rendu.Champ.Haut;
            FigerLaProduction();
            var avant = partie.Etat;

            yield return ToucherLaCommande(plusHaut);
            yield return null;
            Assert.That(scene.BandeObservee, Is.EqualTo(2));
            yield return ToucherLaCommande(plusHaut);
            yield return null;
            yield return null;
            Assert.That(scene.BandeObservee, Is.EqualTo(1));
            Assert.That(scene.Rendu.Champ.Haut, Is.GreaterThanOrEqualTo(hautDuFond), "la caméra remonte");
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant.Cycle.ManaCourant), "visiter ne coûte rien");
            RelancerLaProduction();
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(4));

            // Revenir au fond : le bouton paraît à la mise à jour de l'écran que la boucle relancée fait.
            VisualElement auFond = null;
            for (var i = 0; i < 120 && (auFond == null || auFond.resolvedStyle.display == DisplayStyle.None); i++)
            {
                yield return null;
                auFond = Racine()?.Q("visite-au-fond");
            }
            // Une image de plus : la mise en page place le bouton qui vient de paraître.
            yield return null;
            yield return ToucherLaCommande(auFond);
            yield return null;
            Assert.That(scene.BandeObservee, Is.Null, "au fond");

            // Une descente ne reprend pas une caméra détachée du héros.
            scene.Observer(1);
            yield return null;
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { PaliersOuverts = 5 } });
            // La nouvelle profondeur entre dans la vue après l'ouverture du sol : quelques images.
            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(scene.BandeObservee, Is.EqualTo(1), "la consultation reste indépendante de la descente");
            Assert.That(scene.Navigation.SuitLeHeros, Is.False);
        }

        [UnityTest]
        public IEnumerator La_vue_d_ensemble_choisit_une_profondeur_sans_recolter()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 4 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            VisualElement ensemble = null;
            for (var i = 0; i < 120 && (ensemble == null || ensemble.resolvedStyle.display == DisplayStyle.None); i++)
            {
                yield return null;
                ensemble = Racine()?.Q("visite-ensemble");
            }
            Assert.That(ensemble, Is.Not.Null);
            yield return ToucherLaCommande(ensemble);
            yield return null;
            yield return null;
            Assert.That(scene.VueDEnsemble, Is.True);

            FigerLaProduction();
            var mana = partie.Etat.Cycle.ManaCourant;
            var eau = Racine().Q("toucher");
            var b = eau.worldBound;
            yield return Doigt.ToucherEn(eau, new Vector2(b.center.x, b.y + b.height * 0.1f));
            yield return null;
            Assert.That(scene.VueDEnsemble, Is.False, "toucher une profondeur y va, de près");
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(mana), "dans la vue d'ensemble, le toucher ne récolte pas");
        }

        [UnityTest, Description("navigation du 2026-12-08 (#46) : la vue de près marche dès la première profondeur, sans rien coûter")]
        public IEnumerator La_vue_de_pres_marche_des_la_premiere_profondeur()
        {
            partie.Remplacer(Reducteur.EtatInitial(1));
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            VisualElement pres = null;
            for (var i = 0; i < 120 && (pres == null || pres.resolvedStyle.display == DisplayStyle.None); i++)
            {
                yield return null;
                pres = Racine()?.Q("cadrage-heros");
            }
            Assert.That(pres, Is.Not.Null);
            Assert.That(scene.Mode, Is.EqualTo(ModeDeCadrage.Lieu), "le lieu est la vue principale");
            var champDuLieu = scene.Rendu.Champ;
            FigerLaProduction();
            var mana = partie.Etat.Cycle.ManaCourant;
            yield return ToucherLaCommande(pres);
            yield return null;
            yield return null;
            Assert.That(scene.Mode, Is.EqualTo(ModeDeCadrage.Heros));
            Assert.That(scene.Rendu.Champ.Largeur, Is.LessThan(champDuLieu.Largeur), "plus près");
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(mana), "changer de cadrage ne récolte rien");
            RelancerLaProduction();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(pres.ClassListContains("actif"), Is.True);
            yield return ToucherLaCommande(Racine().Q("cadrage-lieu"));
            yield return null;
            Assert.That(scene.Mode, Is.EqualTo(ModeDeCadrage.Lieu));
        }

        [UnityTest, Description("ticket #41 : la carte, depuis la vue d'ensemble, mène à un creux sans rien coûter")]
        public IEnumerator La_carte_mene_a_un_creux_decouvert()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 5 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            for (var i = 0; i < 120 && Racine()?.Q("visite-ensemble") == null; i++) yield return null;
            yield return null;
            scene.MontrerLEnsemble(true);
            // La visite se rafraîchit au pas de la partie (dix fois par seconde).
            yield return new WaitForSecondsRealtime(0.3f);
            var bouton = Racine().Q("visite-carte");
            Assert.That(bouton.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "la carte s'ouvre depuis la vue d'ensemble");
            yield return ToucherLaCommande(bouton);
            yield return null;
            Assert.That(Racine().Q("carte-des-profondeurs").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            FigerLaProduction();
            var avant = partie.Etat;
            yield return Doigt.Toucher(Racine().Q("carte-mode-liste"));
            yield return Doigt.Toucher(Racine().Q("carte-bande-1"));
            yield return null;
            Assert.That(scene.BandeObservee, Is.EqualTo(1));
            Assert.That(scene.VueDEnsemble, Is.False);
            Assert.That(Racine().Q("carte-des-profondeurs").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant.Cycle.ManaCourant), "rien ne se paie, rien ne se récolte");
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(5));
        }
    
        [UnityTest, Description("revue Exploration, ticket #32 : « Améliorations du lieu » ouvre Mare → Améliorations sur le lieu de la rangée, par son id, sans rien acheter")]
        public IEnumerator Le_lien_des_bonus_vise_le_lieu_de_sa_rangee()
        {
            var second = Assises.Toutes[1];
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = second.IndexPremierPalier + 1 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            RacineDeLInterface racine = null;
            for (var i = 0; i < 120 && (racine == null || Racine()?.Q("visite-ensemble") == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            scene.MontrerLEnsemble(true);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return ToucherLaCommande(Racine().Q("visite-carte"));
            yield return null;
            yield return Doigt.Toucher(Racine().Q("carte-mode-liste"));
            FigerLaProduction();
            var avant = partie.Etat;
            var lien = Racine().Q("carte-vers-les-bonus-" + second.IndexPremierPalier);
            Assert.That(lien, Is.Not.Null, "le second lieu a son lien");
            yield return Doigt.Toucher(lien);
            yield return null;
            Assert.That(racine.LieuVise, Is.EqualTo(second.Id));
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes), "Mare");
            Assert.That(racine.PageDeLaMareOuverte, Is.EqualTo(PageDeLaMare.Ameliorations));
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo(second.Id));
            Assert.That(Racine().Q("mare-territoire-" + second.Id).ClassListContains("actif"), Is.True, "sa puce est choisie");
            // Un autre lieu atteint, visé par son id, plutôt que le lieu actuel.
            var premier = Assises.Toutes[0];
            racine.OuvrirLesAmeliorations(premier.Id);
            yield return null;
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo(premier.Id));
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant.Cycle.ManaCourant), "rien ne se paie");
            Assert.That(partie.Etat.Cycle.Bonus, Is.EqualTo(avant.Cycle.Bonus), "aucun bonus acheté");
        }

        [UnityTest]
        public IEnumerator Consulter_et_fermer_la_carte_conserve_le_regard_et_le_zoom()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            var ui = Object.FindAnyObjectByType<RacineDeLInterface>();
            for (var n = 0; n < 30; n++) yield return null;
            scene.Observer(2);
            scene.ZoomerLaCamera(1.5);
            yield return null;
            var x = scene.Navigation.CibleX;
            var y = scene.Navigation.CibleY;
            var zoom = scene.Navigation.Zoom;
            var mode = scene.Mode;
            var avant = partie.Etat.Cycle.ManaCourant;
            FigerLaProduction();
            ui.OuvrirLaCarte();
            yield return null;
            yield return null;
            Assert.That(ui.CarteOuverte, Is.True);
            Assert.That(scene.Mode, Is.EqualTo(mode));
            Assert.That(scene.Navigation.CibleX, Is.EqualTo(x));
            Assert.That(scene.Navigation.CibleY, Is.EqualTo(y));
            Assert.That(scene.Navigation.Zoom, Is.EqualTo(zoom));
            yield return Doigt.Toucher(Racine().Q("carte-fermer"));
            Assert.That(ui.CarteOuverte, Is.False);
            Assert.That(scene.Navigation.Zoom, Is.EqualTo(zoom));
            Assert.That(scene.Navigation.CibleY, Is.EqualTo(y));
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant));
            RelancerLaProduction();
        }

        [UnityTest]
        public IEnumerator Choisir_un_creux_sur_la_coupe_ne_change_que_la_camera()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            var ui = Object.FindAnyObjectByType<RacineDeLInterface>();
            for (var n = 0; n < 30; n++) yield return null;
            ui.OuvrirLaCarte();
            yield return null;
            yield return null;
            var image = Racine().Q("carte-coupe");
            var k = image.worldBound.width / CoupeDuRoyaume.LARGEUR;
            var point = image.worldBound.position + new Vector2((float)CoupeDuRoyaume.X(225) * k, (float)CoupeDuRoyaume.Milieu(1) * k);
            FigerLaProduction();
            var avant = partie.Etat.Cycle.ManaCourant;
            var herosAvant = scene.BandeDuHeros;
            yield return Doigt.ToucherEn(image, point);
            Assert.That(ui.CarteOuverte, Is.False);
            Assert.That(scene.BandeObservee, Is.EqualTo(1));
            Assert.That(scene.BandeDuHeros, Is.EqualTo(herosAvant));
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant));
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(10));
            RelancerLaProduction();
        }
}
}
