using System.Collections;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// #41 (revue Exploration, « fiche lieu ») : dans Explorer, la carte d'un lieu atteint dit ses
    /// tribus accueillies et mène au lieu (la caméra), à ses améliorations et à ses tribus au
    /// Carnet — sans rien dépenser. Un lieu fermé n'a pas ces liens.
    /// </summary>
    public class FicheDeLieuJouableTests
    {
        Partie partie;
        RacineDeLInterface racine;
        SceneDeLaMare scene;
        VisualElement arbre;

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
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            yield return null;
            yield return null;
        }

        [TearDown]
        public void Ranger()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        static bool Visible(VisualElement e)
        {
            if (e == null) return false;
            for (var x = e; x != null; x = x.parent)
                if (x.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        IEnumerator ToucherDansExplorer(string nom)
        {
            racine.Ouvrir(Tiroir.Debloquer);
            yield return null;
            yield return null;
            var lien = arbre.Q<VisualElement>(nom);
            Assert.That(Visible(lien), Is.True, nom);
            lien.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(lien);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(lien);
            yield return null;
        }

        [UnityTest]
        public IEnumerator La_premiere_cavite_est_une_tuile_achetable_avant_les_details_du_lieu()
        {
            var id = RegistreDesCavites.PASSAGE_DES_LOCHES;
            var prix = Cavites.Prix(RegistreDesCavites.ParId(id));
            var e = partie.Etat;
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 4, ManaCourant = prix.Mul(2), CavitesOuvertes = System.Array.Empty<string>() },
                Permanent = e.Permanent with { TribusAccueillies = new[] { "vairon", "loche" }, ContenanceMana = new IdlePond.Noyau.Decimal(1e12) },
            });
            racine.Ouvrir(Tiroir.Debloquer);
            racine.ChoisirLaHauteur(HauteurDuVolet.Etendu);
            yield return new WaitForSecondsRealtime(0.3f);
            var lieu = arbre.Q("lieu-noue");
            var fiche = arbre.Q("fiche-de-cavite-" + id);
            var bouton = arbre.Q("bouton-ouvrir-" + id);
            Assert.That(lieu.ClassListContains("carte"), Is.False, "section à plat, identifiant conservé");
            Assert.That(fiche.ClassListContains("tuile"), Is.True);
            Assert.That(lieu.IndexOf(fiche), Is.LessThan(lieu.IndexOf(lieu.Q(className: "explorer-lieu-details"))));
            var boucle = Object.FindAnyObjectByType<Boucle>();
            boucle.enabled = false;
            try
            {
                var avant = partie.Etat;
                bouton.GetFirstAncestorOfType<ScrollView>().ScrollTo(bouton);
                yield return null;
                yield return null;
                yield return Doigt.Toucher(bouton);
                Assert.That(Cavites.EstOuverte(partie.Etat, RegistreDesCavites.ParId(id)), Is.True);
                Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant.Cycle.ManaCourant.Sub(prix)));
                Assert.That(partie.Etat.Permanent, Is.SameAs(avant.Permanent));
            }
            finally { boucle.enabled = true; }
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(Visible(bouton), Is.False, "le prix et la commande disparaissent après l'ouverture");
        }

        [UnityTest]
        public IEnumerator La_fiche_dit_ses_tribus_et_un_lieu_ferme_n_a_pas_de_liens()
        {
            racine.Ouvrir(Tiroir.Debloquer);
            yield return null;
            yield return null;
            var tribus = IdlePond.Noyau.Donnees.Especes.Toutes.Count(e => e.Assise == "noue");
            Assert.That(arbre.Q<Label>("lieu-tribus-noue").text, Is.EqualTo(string.Format(E.TRIBUS_ACCUEILLIES, 2, tribus)));
            Assert.That(Visible(arbre.Q<VisualElement>("visiter-gour")), Is.False, "le Gour n'est pas atteint");
            Assert.That(arbre.Q<Label>("lieu-magie-noue").text, Is.EqualTo(string.Format(E.MARQUES_MAGIE, "La Sève")));
            Assert.That(Visible(arbre.Q<VisualElement>("lieu-magie-gour")), Is.False, "la magie d'un lieu fermé ne se dit pas");
            Assert.That(arbre.Q<Label>("lieu-marque-noue").text,
                Is.EqualTo(string.Format(E.LIEU_SA_MARQUE, IdlePond.Noyau.Donnees.Textes.MARQUES_DU_HEROS["noue"].Libelle)), "la marque acquise");

            // Sans la marque de la Noue, la fiche n'en dit rien.
            var etat = partie.Etat;
            partie.Remplacer(etat with { Permanent = etat.Permanent with { Couches = System.Array.Empty<string>() } });
            yield return null;
            yield return null;
            Assert.That(Visible(arbre.Q<VisualElement>("lieu-marque-noue")), Is.False, "une marque non acquise ne se nomme pas");
        }

        [UnityTest]
        public IEnumerator Visiter_mene_la_camera_au_lieu_sans_rien_depenser()
        {
            var mana = partie.Etat.Cycle.ManaCourant.ToNumber();
            scene.Observer(3);
            yield return ToucherDansExplorer("visiter-noue");
            Assert.That(scene.BandeObservee, Is.EqualTo(0), "le premier creux de la Noue");
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(mana));
        }

        [UnityTest]
        public IEnumerator Ses_ameliorations_et_le_carnet_s_ouvrent_sur_ce_lieu()
        {
            yield return ToucherDansExplorer("vers-ameliorations-noue");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes));
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo("noue"));

            yield return ToucherDansExplorer("carnet-de-noue");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Journal));
            Assert.That(racine.RayonOuvert, Is.EqualTo(RayonDeLaBibliotheque.Tribus));
        }
    
        /* ─── #41, arbitrage du 2026-12-16 : la miniature du lieu ───────────────────── */

        [UnityTest]
        public IEnumerator La_miniature_se_montre_selon_le_volet_et_se_replie()
        {
            // Au téléphone : au PC, la miniature garde sa grande taille à toute hauteur du volet.
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            var format = magasin.Courants.Affichage;
            magasin.Modifier(r => r with { Affichage = FormatDAffichage.Telephone });
            try
            {
                yield return Miniature();
            }
            finally
            {
                magasin.Modifier(r => r with { Affichage = format });
            }

            // Le lien qui la replie, puis la déplie (au format des autres touchers de ces tests).
            // Le volet vient de changer de hauteur : son réancrage différé (120 ms) ramènerait le
            // défilement après celui du toucher, et le lien sous le dock du PC (#218).
            yield return new WaitForSecondsRealtime(0.2f);
            var apercu = arbre.Q<VisualElement>("apercu-noue");
            yield return ToucherEnHaut("apercu-repli-noue");
            Assert.That(apercu.ClassListContains("apercu-du-lieu-replie"), Is.True, "repliée");
            Assert.That(Visible(apercu), Is.False, "repliée");
            yield return ToucherEnHaut("apercu-repli-noue");
            Assert.That(Visible(apercu), Is.True, "dépliée");
        }

        IEnumerator Miniature()
        {
            Volet.EpingleChoisi = false;
            scene.Observer(2);
            racine.Ouvrir(Tiroir.Debloquer);
            racine.ChoisirLaHauteur(HauteurDuVolet.Intermediaire);
            yield return null;
            yield return null;
            yield return null;
            var apercu = arbre.Q<VisualElement>("apercu-noue");
            Assert.That(Visible(apercu), Is.False, "téléphone : la miniature démarre repliée");
            Assert.That(arbre.Q("apercu-repli-noue").Q<Label>().text, Is.EqualTo(E.LIEU_VOIR_LA_CARTE));
            yield return ToucherEnHaut("apercu-repli-noue");
            Assert.That(Visible(apercu), Is.True, "la demande explicite la rend");
            var intermediaire = apercu.resolvedStyle.height;
            Assert.That(apercu.Q<VisualElement>("apercu-heros"), Is.Not.Null, "le héros, au fond, dans son anneau");
            Assert.That(apercu.Q<Label>("apercu-numero-2")?.ClassListContains("apercu-du-lieu-numero-observe"), Is.True, "le creux montré, en or");
            Assert.That(apercu.Q<Label>("apercu-numero-1")?.ClassListContains("apercu-du-lieu-numero-observe"), Is.False);

            racine.ChoisirLaHauteur(HauteurDuVolet.Etendu);
            yield return null;
            yield return null;
            Assert.That(apercu.resolvedStyle.height, Is.GreaterThan(intermediaire), "étendu : plus grande");

            racine.ChoisirLaHauteur(HauteurDuVolet.Compact);
            yield return null;
            yield return null;
            Assert.That(Visible(apercu), Is.False, "compact : masquée");

            racine.ChoisirLaHauteur(HauteurDuVolet.Intermediaire);
        }

        /// Toucher un élément du volet après l'avoir amené en haut de la vue (loin du bas, que la
        /// barre des tiroirs peut recouvrir).
        IEnumerator ToucherEnHaut(string nom)
        {
            var element = arbre.Q<VisualElement>(nom);
            var vue = element.GetFirstAncestorOfType<ScrollView>();
            vue.scrollOffset = new Vector2(0, vue.scrollOffset.y + element.worldBound.yMin - vue.contentViewport.worldBound.yMin - 20);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(element);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Toucher_un_creux_agrandit_d_abord_puis_y_mene_sans_rien_depenser()
        {
            var mana = partie.Etat.Cycle.ManaCourant.ToNumber();
            // Le volet d'un téléphone : au PC, épinglé, il ne change pas de hauteur.
            Volet.EpingleChoisi = false;
            scene.Observer(4);
            racine.ChoisirLaHauteur(HauteurDuVolet.Intermediaire);
            racine.Ouvrir(Tiroir.Debloquer);
            yield return null;

            // Des creux trop petits pour le doigt : le premier toucher agrandit, la caméra ne bouge pas.
            racine.AllerAuCreux(1, ApercuDuLieu.HAUTEUR_MIN_D_UN_CREUX - 1);
            yield return null;
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Etendu));
            Assert.That(scene.BandeObservee, Is.EqualTo(4));

            // Assez grands : la caméra va au creux, le volet rend la mare.
            racine.AllerAuCreux(1, ApercuDuLieu.HAUTEUR_MIN_D_UN_CREUX + 1);
            yield return null;
            Assert.That(scene.BandeObservee, Is.EqualTo(1));
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(mana), "aucune dépense");

            // Au doigt, volet étendu : le creux sous le doigt.
            racine.ChoisirLaHauteur(HauteurDuVolet.Etendu);
            yield return ToucherDansExplorer("apercu-noue");
            Assert.That(scene.BandeObservee, Is.InRange(0, 5), "un creux de la Noue");
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact));
        }

        [UnityTest]
        public IEnumerator Bouger_les_reperes_de_la_miniature_conserve_les_pixels_du_fond()
        {
            var apercu = new ApercuDuLieu("noue", _ => null, _ => null);
            apercu.Racine.style.width = 600;
            apercu.Racine.style.height = 400;
            arbre.Add(apercu.Racine);
            try
            {
                var etat = partie.Etat;
                apercu.Rafraichir(etat, 0, 0);
                yield return null;
                yield return null;
                var toile = apercu.Racine.Q(className: "apercu-du-lieu-toile");
                var texture = toile.style.backgroundImage.value.texture;
                var pixels = apercu.Pixels;
                var herosAvant = apercu.Racine.Q("apercu-heros").style.top.value.value;
                Assert.That(texture, Is.Not.Null);
                apercu.Rafraichir(etat, 2, 3);
                Assert.That(apercu.Pixels, Is.SameAs(pixels), "aucun nouveau tableau de pixels ni peinture du fond");
                Assert.That(toile.style.backgroundImage.value.texture, Is.SameAs(texture));
                Assert.That(apercu.Racine.Q("apercu-numero-2").ClassListContains("apercu-du-lieu-numero-observe"), Is.True);
                Assert.That(apercu.Racine.Q("apercu-numero-0").ClassListContains("apercu-du-lieu-numero-observe"), Is.False);
                Assert.That(apercu.Racine.Q("apercu-heros").style.top.value.value, Is.Not.EqualTo(herosAvant));

                var terrainModifie = etat with { Cycle = etat.Cycle with { PaliersOuverts = 5 } };
                apercu.Rafraichir(terrainModifie, 2, 3);
                Assert.That(apercu.Pixels, Is.Not.SameAs(pixels), "le terrain modifié se repeint même si sa hauteur tient dans la même texture");
            }
            finally { apercu.Racine.RemoveFromHierarchy(); }
        }

        [UnityTest]
        public IEnumerator Glisser_sur_la_miniature_ne_visite_pas_un_creux_et_le_toucher_suivant_fonctionne()
        {
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            var ancienFormat = magasin.Courants.Affichage;
            var boucle = Object.FindAnyObjectByType<Boucle>();
            try
            {
                magasin.Modifier(r => r with { Affichage = FormatDAffichage.Pc });
                Volet.EpingleChoisi = false;
                scene.Observer(4);
                racine.Ouvrir(Tiroir.Debloquer);
                racine.ChoisirLaHauteur(HauteurDuVolet.Etendu);
                yield return new WaitForSecondsRealtime(0.3f);
                var apercu = arbre.Q("apercu-noue");
                var vue = apercu.GetFirstAncestorOfType<ScrollView>();
                vue.ScrollTo(apercu);
                yield return null;
                yield return null;
                var depart = apercu.worldBound.center;
                Assert.That(vue.contentViewport.worldBound.Contains(depart), Is.True, "le geste commence dans la miniature visible");
                boucle.enabled = false;
                var avant = partie.Etat;
                var cibleX = scene.Navigation.CibleX;
                var cibleY = scene.Navigation.CibleY;
                yield return Doigt.Glisser(apercu, depart, depart + new Vector2(40, 0));
                Assert.That(scene.BandeObservee, Is.EqualTo(4));
                Assert.That(scene.Navigation.CibleX, Is.EqualTo(cibleX));
                Assert.That(scene.Navigation.CibleY, Is.EqualTo(cibleY));
                Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Etendu), "le glisser ne choisit pas de destination");
                Assert.That(partie.Etat, Is.SameAs(avant));

                yield return Doigt.ToucherEn(apercu, depart);
                Assert.That(scene.BandeObservee, Is.Not.EqualTo(4));
                Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact));
                Assert.That(partie.Etat, Is.SameAs(avant), "le toucher confirmé reste une visite sans paiement");
            }
            finally
            {
                boucle.enabled = true;
                magasin.Modifier(r => r with { Affichage = ancienFormat });
            }
        }

        [UnityTest]
        public IEnumerator La_miniature_libere_ses_textures_et_se_reconstruit_apres_detachement()
        {
            var apercu = new ApercuDuLieu("noue", _ => null, _ => null);
            apercu.Racine.style.width = 600;
            apercu.Racine.style.height = 400;
            var etat = partie.Etat;
            var petite = etat with { Cycle = etat.Cycle with { PaliersOuverts = 2 } };
            apercu.Rafraichir(petite, 0, 0);
            Assert.That(apercu.Pixels, Is.Null, "aucune peinture avant l'attachement du panneau");
            arbre.Add(apercu.Racine);
            try
            {
                yield return null;
                var toile = apercu.Racine.Q(className: "apercu-du-lieu-toile");
                var premiere = toile.style.backgroundImage.value.texture;
                Assert.That(premiere, Is.Not.Null);
                apercu.Rafraichir(etat, 1, 2);
                var suivante = toile.style.backgroundImage.value.texture;
                var pixels = apercu.Pixels;
                Assert.That(suivante, Is.Not.SameAs(premiere), "la taille du terrain a changé");
                yield return null;
                Assert.That(premiere == null, Is.True, "l'ancienne texture est détruite à la fin de l'image");
                Assert.That(suivante.filterMode, Is.EqualTo(FilterMode.Point));

                apercu.Racine.RemoveFromHierarchy();
                Assert.That(apercu.Pixels, Is.Null, "les tableaux sont libérés avec la texture");
                Assert.That(toile.style.backgroundImage.value.texture, Is.Null, "le style ne retient pas la texture détruite");
                yield return null;
                Assert.That(suivante == null, Is.True);

                arbre.Add(apercu.Racine);
                yield return null;
                var reconstruite = toile.style.backgroundImage.value.texture;
                Assert.That(reconstruite, Is.Not.Null, "un rattachement reconstruit le fond depuis la lecture conservée");
                Assert.That(apercu.Pixels, Is.EqualTo(pixels));
                Assert.That(apercu.Pixels, Is.Not.SameAs(pixels));
                apercu.Rafraichir(etat, 1, 2);
                Assert.That(toile.style.backgroundImage.value.texture, Is.SameAs(reconstruite));
                Assert.That(apercu.Racine.Q("apercu-heros"), Is.Not.Null);
            }
            finally { apercu.Racine.RemoveFromHierarchy(); }
        }
    }
}
