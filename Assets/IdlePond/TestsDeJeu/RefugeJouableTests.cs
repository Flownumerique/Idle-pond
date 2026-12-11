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
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Le refuge dans la vraie Mare (spec du premier refuge permanent, 7.4) : la proposition se
    /// lit dans Explorer, « Aménager » ne paie qu'une fois, la fiche rappelle ensuite ce que le
    /// refuge tient ; après la renaissance, on se réveille au refuge, et le premier regard sur la
    /// berge joue le premier retour à La Noue (#77), une seule fois.
    /// </summary>
    public class RefugeJouableTests
    {
        RacineDeLInterface racine;
        VisualElement arbre;
        SceneDeLaMare scene;

        static Decimal Prix => Refuges.Prix(Amenagements.ParId(Amenagements.REFUGE));

        /// Au-delà d'« Un endroit », la proposition connue, la Noue ouverte dans cette vie, de quoi
        /// payer deux fois, et une contenance qui porte ce mana.
        static EtatJeu PasseUnEndroit()
        {
            var e = Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 38 },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = 38, NombreDeRenaissances = 4, ContenanceMana = Prix.Mul(1000) },
            };
            e = Reducteur.Tick(e, 0.1);
            return e with { Cycle = e.Cycle with { ManaCourant = Prix.Mul(2) } };
        }

        static void BasculerLaBoucle(bool active)
        {
            var boucle = Object.FindAnyObjectByType<Boucle>();
            if (boucle != null) boucle.enabled = active;
        }

        static bool Visible(VisualElement e) => e != null && e.resolvedStyle.display != DisplayStyle.None;

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            ServicesDePartie.Installer(new Partie(new HorlogeFigee(1_700_000_000_000L), PasseUnEndroit()));
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void Ranger()
        {
            BasculerLaBoucle(true);
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        [UnityTest]
        public IEnumerator Amenager_une_fois_puis_se_reveiller_au_refuge_et_revenir_a_la_berge()
        {
            var partie = ServicesDePartie.Partie;
            Assert.That(Refuges.EstDecouvert(partie.Etat, Amenagements.REFUGE), Is.True);
            // La production arrêtée : seul « Aménager » touche au mana.
            BasculerLaBoucle(false);
            var avant = partie.Etat.Cycle.ManaCourant;

            racine.Ouvrir(Tiroir.Debloquer);
            yield return new WaitForSecondsRealtime(0.5f);
            var fiche = arbre.Q("fiche-du-refuge");
            Assert.That(Visible(fiche), Is.True, "la proposition se lit dans la carte de la Noue");
            Assert.That(arbre.Q("debloquer").Q("lieu-noue").Contains(fiche), Is.True, "dans la carte de la Noue");
            var bouton = arbre.Q("bouton-amenager");
            Assert.That(Visible(bouton), Is.True);
            bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
            // L'élément qui vient de paraître attend une image de mise en page.
            yield return null;
            yield return null;
            yield return Doigt.Toucher(bouton);
            // Un second appui, une rafale : le noyau ne paie rien deux fois.
            partie.Amenager(Amenagements.REFUGE);
            Assert.That(Refuges.EstRealise(partie.Etat, Amenagements.REFUGE), Is.True, "le toucher aménage");
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(avant.Sub(Prix)), "un seul débit");
            yield return null;
            Assert.That(Visible(arbre.Q("bouton-amenager")), Is.False, "réalisé : plus de bouton");
            Assert.That(Visible(arbre.Q("refuge-tient")), Is.True, "la fiche rappelle ce que le refuge tient");

            // La renaissance : réveil au refuge, la Noue ouverte, plus bas refermé.
            racine.Ouvrir(Tiroir.Aucun);
            partie.Renaitre();
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(Amenagements.ParId(Amenagements.REFUGE).CreuxTenus));
            Assert.That(partie.Etat.Cycle.Especes, Is.Empty, "les tribus sont à reconvaincre");
            Assert.That(PremierRetourALaNoue.Eligible(partie.Etat), Is.True);
            for (var i = 0; i < 30; i++) yield return null;

            // Le premier regard sur la berge : la scène commence, se consigne, et s'annonce.
            scene.Observer(PremierRetourALaNoue.BERGE);
            yield return null;
            partie.Remplacer(partie.Etat);
            for (var i = 0; i < 30 && !partie.Etat.Permanent.ScenesJouees.Contains(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE); i++)
                yield return null;
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Contain(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE), "consignée dès qu'elle commence");
            Assert.That(partie.AAnnoncer, Does.Contain(Partie.ANNONCE_DE_SCENE + MisesEnScene.PREMIER_RETOUR_A_LA_NOUE));
            // #77 : les vairons du début quittent la berge en file vers l'arche.
            Assert.That(scene.FileDuCortege.Cortege, Is.Not.Null, "le cortège est lancé");
            yield return null;
            Assert.That(scene.FileDuCortege.Visibles, Is.EqualTo(IdlePond.Jeu.Scene.Cortege.DANS_LA_FILE), "toute la file est sur la berge");
            yield return new WaitForSecondsRealtime((PremierRetourALaNoue.DELAI_AVANT_LA_DESCENTE_MS + 500) / 1000f);
            // Le refuge est au dernier creux ouvert : y descendre, c'est revenir au fond (null).
            Assert.That(scene.BandeObservee, Is.Null, "la caméra suit les vairons jusqu'au refuge");

            // Une seconde visite : rien ne se rejoue.
            var etatApres = partie.Etat;
            scene.Observer(PremierRetourALaNoue.BERGE);
            partie.Remplacer(partie.Etat);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(partie.Etat.Permanent.ScenesJouees, Is.SameAs(etatApres.Permanent.ScenesJouees), "jouée une seule fois");
            // Le cortège passe sous l'arche puis s'efface : la scène ne laisse rien derrière elle.
            var cortege = scene.FileDuCortege.Cortege;
            if (cortege != null)
                yield return new WaitForSecondsRealtime((float)(cortege.Fin - Time.timeAsDouble) + 0.3f);
            Assert.That(scene.FileDuCortege.Cortege, Is.Null, "fini");
            Assert.That(scene.FileDuCortege.Visibles, Is.EqualTo(0), "plus aucun vairon du cortège");
        }
    }
}
