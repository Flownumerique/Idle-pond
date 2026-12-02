using System.Collections;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// La fin dans la vraie Mare (spec du 2026-12-02) : au fond de tout, « Dédier à la pierre »
    /// remplace « Creuser plus bas » ; la dernière offrande ouvre le générique, et « La mare
    /// continue » rend la partie, intacte.
    /// </summary>
    public class FinJouableTests
    {
        VisualElement racine;

        static EtatJeu AuFond(int offrandes)
        {
            var e = Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = Constantes.NOMBRE_DE_PALIERS },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = Constantes.NOMBRE_DE_PALIERS, Offrandes = offrandes },
            };
            // Les chapitres déjà ouverts (jusqu'à la veille de « Franchir ») : seul le dernier s'annoncera.
            e = Recit.Verifier(e);
            return e with { Cycle = e.Cycle with { ManaCourant = Economie.Contenance(e) } };
        }

        [UnitySetUp]
        public IEnumerator Charger()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            var franchir = (int)Chapitres.ParId(Chapitres.FRANCHIR).Declencheur.Seuil;
            ServicesDePartie.Installer(new Partie(new HorlogeFigee(1_700_000_000_000L), AuFond(franchir - 1)));
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            racine = null;
            for (var i = 0; i < 120 && racine == null; i++)
            {
                yield return null;
                var document = Object.FindAnyObjectByType<UIDocument>();
                racine = document != null ? document.rootVisualElement?.Q<VisualElement>("racine") : null;
            }
            Assert.That(racine, Is.Not.Null, "l'interface ne s'est jamais branchée");
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        [UnityTest]
        public IEnumerator Au_fond_la_pierre_remplace_le_creusement_et_la_derniere_offrande_ouvre_le_generique()
        {
            yield return null;
            Assert.That(racine.Q<VisualElement>("creuser").resolvedStyle.display, Is.EqualTo(DisplayStyle.None), "plus rien à creuser");
            var pierre = racine.Q<VisualElement>("pierre");
            Assert.That(pierre.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "la pierre est là");
            var generique = racine.Q<VisualElement>("generique");
            Assert.That(generique.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));

            yield return Doigt.Toucher(racine.Q<VisualElement>("bouton-dedier"));
            Assert.That(ServicesDePartie.Partie.Etat.Permanent.Offrandes,
                Is.EqualTo((int)Chapitres.ParId(Chapitres.FRANCHIR).Declencheur.Seuil), "l'offrande est faite");

            for (var i = 0; i < 30 && generique.resolvedStyle.display != DisplayStyle.Flex; i++) yield return null;
            Assert.That(generique.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "« Franchir » ouvre le générique");

            var continuer = racine.Q<VisualElement>("generique-continuer");
            continuer.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(continuer);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(continuer);
            Assert.That(generique.ClassListContains("accueil-sortant"), Is.True, "le toucher atteint « La mare continue »");
            // Le fondu dure un quart de seconde.
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(generique.resolvedStyle.display, Is.EqualTo(DisplayStyle.None), "la mare continue");
            Assert.That(pierre.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "la pierre reste là");
        }
    }
}
