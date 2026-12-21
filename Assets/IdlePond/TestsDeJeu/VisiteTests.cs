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

        static void Touche(VisualElement cible, KeyCode touche)
        {
            cible.Focus();
            using (var evt = KeyDownEvent.GetPooled('\0', touche, EventModifiers.None)) cible.SendEvent(evt);
        }

        [UnityTest, Description("#135 : le bloc caméra lit sa largeur voulue (--largeur-commandes) au PC, quelle que soit la fenêtre")]
        public IEnumerator Le_bloc_camera_prend_sa_largeur_voulue_au_PC()
        {
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            var origine = magasin.Courants.Affichage;
            magasin.Modifier(r => r with { Affichage = FormatDAffichage.Pc });
            try
            {
                yield return ScenePixelTests.ChargerLaMare(_ => { });
                for (var i = 0; i < 10; i++) yield return null;
                var bloc = Racine().Q("visite");
                Assert.That(bloc, Is.Not.Null);
                // 420 unités voulues, moins ce que la scène reprendrait si elle était étroite : jamais
                // la largeur de son seul contenu, qui la laissait à ~110 et cachait « Le lieu ».
                Assert.That(bloc.resolvedStyle.width, Is.GreaterThan(300f), "la largeur voulue est lue sur le bloc");
                Assert.That(bloc.resolvedStyle.width, Is.LessThanOrEqualTo(421f));
            }
            finally { magasin.Modifier(r => r with { Affichage = origine }); }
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

        [UnityTest, Description("#41 : le lien imbriqué des améliorations s'active au clavier sans visiter le creux de sa rangée")]
        public IEnumerator Le_lien_des_bonus_se_prend_au_clavier_sans_deplacer_la_camera()
        {
            var second = Assises.Toutes[1];
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = second.IndexPremierPalier + 1 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            var ui = Object.FindAnyObjectByType<RacineDeLInterface>();
            for (var n = 0; n < 30; n++) yield return null;
            scene.Observer(1);
            scene.ZoomerLaCamera(1.5);
            yield return null;
            FigerLaProduction();
            try
            {
                foreach (var touche in new[] { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space })
                {
                    ui.OuvrirLaCarte();
                    yield return null;
                    Touche(Racine().Q("carte-mode-liste"), KeyCode.Return);
                    yield return null;
                    var lien = Racine().Q("carte-vers-les-bonus-" + second.IndexPremierPalier);
                    Assert.That(lien.focusable, Is.True);
                    Assert.That(lien.tabIndex, Is.GreaterThanOrEqualTo(0));
                    lien.Focus();
                    yield return null;
                    var vue = Racine().Q<ScrollView>("carte-liste");
                    Assert.That(vue.contentViewport.worldBound.Overlaps(lien.worldBound), Is.True, "le focus amène le lien en vue");
                    var avant = partie.Etat;
                    var x = scene.Navigation.CibleX;
                    var y = scene.Navigation.CibleY;
                    var zoom = scene.Navigation.Zoom;
                    Touche(lien, touche);
                    yield return null;
                    Assert.That(ui.CarteOuverte, Is.False);
                    Assert.That(ui.TiroirOuvert, Is.EqualTo(Tiroir.Especes));
                    Assert.That(ui.PageDeLaMareOuverte, Is.EqualTo(PageDeLaMare.Ameliorations));
                    Assert.That(ui.LieuDesAmeliorations, Is.EqualTo(second.Id));
                    Assert.That(scene.BandeObservee, Is.EqualTo(1), "la rangée parente ne reçoit pas l'activation");
                    Assert.That(scene.Navigation.CibleX, Is.EqualTo(x));
                    Assert.That(scene.Navigation.CibleY, Is.EqualTo(y));
                    Assert.That(scene.Navigation.Zoom, Is.EqualTo(zoom));
                    Assert.That(partie.Etat, Is.SameAs(avant), "aucune commande de partie");
                }
            }
            finally { RelancerLaProduction(); }
        }

        [UnityTest, Description("#41 : la fermeture au clavier ne libère les raccourcis qu'à l'image suivante")]
        public IEnumerator La_carte_retient_la_touche_qui_la_ferme()
        {
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            var conteneur = new VisualElement();
            Racine().Add(conteneur);
            var carte = new CarteDesProfondeurs(conteneur, () => null);
            try
            {
                Assert.That(carte.RetientLesRaccourcis, Is.False);
                foreach (var touche in new[] { KeyCode.Return, KeyCode.Space })
                {
                    carte.Ouvrir(true);
                    yield return null;
                    Assert.That(carte.RetientLesRaccourcis, Is.True);
                    Touche(conteneur.Q("carte-fermer"), touche);
                    Assert.That(carte.Ouverte, Is.False);
                    Assert.That(carte.RetientLesRaccourcis, Is.True, "Update peut suivre l'activation dans la même image");
                    yield return null;
                    Assert.That(carte.RetientLesRaccourcis, Is.False, "la fermeture ne bloque pas la suite de la partie");
                }
            }
            finally { conteneur.RemoveFromHierarchy(); }
        }

        [UnityTest, Description("#41 : fermer la carte rend le focus à la navigation visible, pas au bouton du volet caché")]
        public IEnumerator Fermer_la_carte_rend_un_focus_visible_sur_PC_et_telephone()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10 } });
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            var ui = Object.FindAnyObjectByType<RacineDeLInterface>();
            for (var n = 0; n < 30; n++) yield return null;
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            var ancienFormat = magasin.Courants.Affichage;
            bool Visible(VisualElement element)
            {
                if (element == null) return false;
                for (var p = element; p != null; p = p.parent)
                    if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) return false;
                return true;
            }
            try
            {
                foreach (var format in new[] { FormatDAffichage.Pc, FormatDAffichage.Telephone })
                {
                    magasin.Modifier(r => r with { Affichage = format });
                    ui.Ouvrir(Tiroir.Debloquer);
                    yield return new WaitForSecondsRealtime(0.3f);
                    var source = Racine().Q("explorer-carte");
                    source.Focus();
                    Assert.That(Racine().panel.focusController.focusedElement, Is.SameAs(source));
                    ui.OuvrirLaCarte();
                    yield return new WaitForSecondsRealtime(0.3f);
                    Assert.That(Visible(source), Is.False, "le volet est fermé");
                    Touche(Racine().Q("carte-fermer"), KeyCode.Return);
                    yield return null;
                    var navigation = Racine().Q("navigation-debloquer").Q(className: "navigation-categorie");
                    var attendu = Visible(navigation) ? navigation : Racine().Q("dock-explorer");
                    Assert.That(Visible(attendu), Is.True);
                    Assert.That(Racine().panel.focusController.focusedElement, Is.SameAs(attendu));
                }
            }
            finally { magasin.Modifier(r => r with { Affichage = ancienFormat }); }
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

        [UnityTest]
        public IEnumerator Glisser_sur_la_coupe_la_garde_ouverte_et_permet_le_toucher_suivant()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10 } });
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            var ui = Object.FindAnyObjectByType<RacineDeLInterface>();
            for (var n = 0; n < 30; n++) yield return null;
            scene.Observer(3);
            ui.OuvrirLaCarte();
            yield return null;
            yield return null;
            var image = Racine().Q("carte-coupe");
            var k = image.worldBound.width / CoupeDuRoyaume.LARGEUR;
            var point = image.worldBound.position + new Vector2((float)CoupeDuRoyaume.X(225) * k, (float)CoupeDuRoyaume.Milieu(1) * k);
            FigerLaProduction();
            try
            {
                var avant = partie.Etat;
                var cibleX = scene.Navigation.CibleX;
                var cibleY = scene.Navigation.CibleY;
                var herosAvant = scene.BandeDuHeros;
                yield return Doigt.Glisser(image, point, point + new Vector2(40, 0));
                Assert.That(ui.CarteOuverte, Is.True);
                Assert.That(scene.BandeObservee, Is.EqualTo(3));
                Assert.That(scene.Navigation.CibleX, Is.EqualTo(cibleX));
                Assert.That(scene.Navigation.CibleY, Is.EqualTo(cibleY));
                Assert.That(scene.BandeDuHeros, Is.EqualTo(herosAvant));
                Assert.That(partie.Etat, Is.SameAs(avant));

                yield return Doigt.ToucherEn(image, point);
                Assert.That(ui.CarteOuverte, Is.False);
                Assert.That(scene.BandeObservee, Is.EqualTo(1));
                Assert.That(partie.Etat, Is.SameAs(avant));
            }
            finally { RelancerLaProduction(); }
        }

        [UnityTest]
        public IEnumerator Annuler_redimensionner_ou_detacher_une_carte_retire_l_appui_en_cours()
        {
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            var image = new VisualElement();
            image.style.position = Position.Absolute;
            image.style.left = 30;
            image.style.top = 30;
            image.style.width = 200;
            image.style.height = 200;
            var choix = 0;
            new ToucherUneCarte(image, _ => choix++);
            Racine().Add(image);
            yield return null;
            var point = Vector2.zero;
            void Appuyer()
            {
                point = image.worldBound.center;
                using (var evt = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = point, button = 0 }))
                    image.SendEvent(evt);
            }
            void Relacher()
            {
                using (var evt = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = point, button = 0 }))
                    image.SendEvent(evt);
            }
            try
            {
                Appuyer();
                using (var evt = PointerCancelEvent.GetPooled()) image.SendEvent(evt);
                Relacher();
                Assert.That(choix, Is.Zero);
                Appuyer();
                image.style.width = 240;
                yield return null;
                Relacher();
                Assert.That(choix, Is.Zero);
                Appuyer();
                image.RemoveFromHierarchy();
                Racine().Add(image);
                yield return null;
                Relacher();
                Assert.That(choix, Is.Zero);
                Appuyer();
                Relacher();
                Assert.That(choix, Is.EqualTo(1), "le nouvel appui ne s'active qu'une fois après le rattachement");
            }
            finally { image.RemoveFromHierarchy(); }
        }
}
}
