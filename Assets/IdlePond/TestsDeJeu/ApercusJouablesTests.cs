using System.Collections;
using System.Collections.Generic;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Les aperçus et les confirmations à l'écran (tickets #19 et #25, 2026-12-07) : ce que la
    /// descente ferait, sous « Creuser plus bas » ; l'achat confirmé dans la carte de l'espèce ;
    /// une annonce de chapitre qui mène à la Bibliothèque ; et les annonces qui attendent qu'un
    /// tiroir se referme.
    /// </summary>
    public class ApercusJouablesTests
    {
        Partie partie;
        RacineDeLInterface racine;
        VisualElement arbre;

        static EtatJeu Surface()
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, 1) };
            return e with
            {
                Cycle = e.Cycle with { Especes = especes, ManaCourant = new IdlePond.Noyau.Decimal(1e4) },
                Permanent = e.Permanent with { ContenanceMana = new IdlePond.Noyau.Decimal(1e9) },
            };
        }

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L), Surface());
            ServicesDePartie.Installer(partie);
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
            yield return null;
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        static bool Visible(VisualElement e)
        {
            for (var courant = e; courant != null; courant = courant.parent)
                if (courant.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        [UnityTest]
        public IEnumerator Creuser_dit_ou_l_on_va_et_le_debit_d_apres()
        {
            var apercu = Apercus.DeLaDescente(partie.Etat);
            var texte = arbre.Q<Label>("creuser-apercu").text;
            Assert.That(texte, Does.Contain(Format.Profondeur(apercu.Apres)));
            Assert.That(texte, Does.Contain(Format.Debits(apercu)));
            Assert.That(Visible(arbre.Q("creuser-autre-achat")), Is.True, "l'autre achat se lit aussi");
            yield break;
        }

        [UnityTest]
        public IEnumerator L_autre_achat_ouvre_Especes()
        {
            yield return Doigt.Toucher(arbre.Q("creuser-autre-achat"));
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes));
        }

        [UnityTest]
        public IEnumerator Un_cran_achete_se_confirme_dans_la_carte()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Visible(arbre.Q("apercu-vairon")), Is.True, "l'aperçu avant l'achat");
            var bouton = arbre.Q("espece-vairon").Q(className: "bouton");
            yield return Doigt.Toucher(bouton);
            yield return null;
            Assert.That(partie.Etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(2), "l'achat a eu lieu");
            var confirmation = arbre.Q<Label>("confirmation-vairon");
            Assert.That(Visible(confirmation), Is.True, "la carte confirme");
            Assert.That(confirmation.text, Does.StartWith("Niveau 2"));
            Assert.That(Visible(arbre.Q("apercu-vairon")), Is.False, "la confirmation prend la place de l'aperçu");
        }

        [UnityTest]
        public IEnumerator Une_annonce_de_chapitre_mene_a_la_bibliotheque()
        {
            // Le premier pas ouvre « La première heure ».
            for (var i = 0; i < 120 && arbre.Q(className: "annonce-de-chapitre") == null; i++) yield return null;
            var annonce = arbre.Q(className: "annonce-de-chapitre");
            Assert.That(annonce, Is.Not.Null, "l'annonce du chapitre paraît");
            Assert.That(arbre.Q("annonces").childCount, Is.EqualTo(1), "une seule annonce à la fois");
            yield return new WaitForSeconds(0.2f);
            yield return Doigt.Toucher(annonce);
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Journal));
            Assert.That(racine.RayonOuvert, Is.EqualTo(RayonDeLaBibliotheque.Recit), "le lien mène au rayon du récit");
            // Revue Carnet : l'annonce ouvre CE chapitre dans le lecteur, qui le marque lu.
            Assert.That(racine.ChapitreEnLecture, Is.EqualTo("chapitre-la-premiere-heure"));
            yield return new WaitForSeconds(0.2f);
            Assert.That(arbre.Q("journal-lecteur").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(arbre.Q("chapitre-chapitre-la-premiere-heure").ClassListContains("journal-chapitre-nouveau"), Is.False,
                "ouvert dans le lecteur, il est lu");
        }

        [UnityTest]
        public IEnumerator Tiroir_ouvert_les_annonces_attendent()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            for (var i = 0; i < 60; i++) yield return null;
            Assert.That(partie.AAnnoncer, Is.Not.Empty, "une annonce attend");
            Assert.That(arbre.Q("annonces").childCount, Is.EqualTo(0), "rien sous le tiroir");
            racine.Ouvrir(Tiroir.Aucun);
            yield return null;
            yield return null;
            Assert.That(arbre.Q("annonces").childCount, Is.EqualTo(1), "le tiroir refermé, elle paraît");
        }
    }
}
