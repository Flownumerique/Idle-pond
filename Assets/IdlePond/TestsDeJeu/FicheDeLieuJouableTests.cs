using System.Collections;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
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
    }
}
