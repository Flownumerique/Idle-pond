using System.Linq;
using System.Collections;
using System.Collections.Generic;
using IdlePond.Jeu;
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
    /// Les expéditions et les reliques à l'écran (spec du 2026-11-27) : on part depuis la fiche
    /// d'une tribu, et l'œuf laisse choisir les reliques qu'on garde.
    /// </summary>
    public class ExpeditionsJouablesTests
    {
        RacineDeLInterface racine;
        VisualElement arbre;
        Partie partie;

        /// La Noue au complet, le Gour ouvert jusqu'au chabot, et le chabot convaincu : de quoi
        /// partir vers la Noue ou vers le Gour. Aussi l'état des captures.
        internal static EtatJeu EtatAuGour()
        {
            var e = ScenePixelTests.EtatDeLaNoue(16, false);
            var chabot = Especes.ParId("chabot");
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes)
            {
                ["epinoche"] = new EtatEspece(true, 8),
                ["chabot"] = new EtatEspece(true, 5),
            };
            return e with
            {
                Cycle = e.Cycle with { PaliersOuverts = chabot.Palier + 1, Especes = especes, CreuxDemandes = 0 },
                Permanent = e.Permanent with
                {
                    Couches = new[] { Assises.Toutes[0].Id, Assises.Toutes[1].Id },
                    ProfondeurMaxAtteinte = Constantes.PROFONDEUR_DES_EXPEDITIONS,
                },
            };
        }

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        /// Le tiroir défile : on amène l'élément sous le doigt avant de le toucher.
        static IEnumerator Amener(VisualElement element)
        {
            element.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(element);
            yield return null;
            yield return null;
        }

        /// Visible à l'écran : ni lui ni aucun de ses parents n'est caché.
        static bool Visible(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        [UnityTest]
        public IEnumerator Partir_en_expedition_depuis_la_fiche()
        {
            partie.Remplacer(EtatAuGour());
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);

            var depart = arbre.Q("partir-chabot-" + Assises.Toutes[1].Id);
            Assert.That(depart, Is.Not.Null, "la fiche du chabot propose de partir vers le Gour");
            Assert.That(Visible(depart), Is.True);
            Assert.That(Visible(arbre.Q("partir-epinoche-" + Assises.Toutes[1].Id)), Is.True, "l'épinoche aussi peut partir");
            // Revue Expéditions §3 : l'aperçu dit ce que le départ promet et ce qu'il suspend, chiffres du noyau.
            var chabot = Especes.ParId("chabot");
            var gour = Assises.Toutes[1];
            var (bas, haut) = Expeditions.Fourchette(partie.Etat, chabot, gour);
            var attendu = Format.Remplir(Textes.Ecran.APERCU_DU_DEPART, Format.Montant(bas), Format.Montant(haut),
                Format.Montant(Economie.ProductionDeLEspece(partie.Etat, chabot).Mul(Expeditions.DureeSecondes(gour))));
            Assert.That(arbre.Q<Label>("apercu-chabot-" + gour.Id).text, Is.EqualTo(attendu));
            yield return Amener(depart);
            yield return Doigt.Toucher(depart);

            Assert.That(partie.Etat.Cycle.Expedition, Is.Not.Null, "le toucher fait partir la tribu");
            Assert.That(partie.Etat.Cycle.Expedition.Espece, Is.EqualTo("chabot"));
            Assert.That(partie.Etat.Cycle.Expedition.Assise, Is.EqualTo(Assises.Toutes[1].Id));
            yield return null;
            yield return null;
            Assert.That(Visible(arbre.Q("partir-epinoche-" + Assises.Toutes[1].Id)), Is.False,
                "une seule tribu part à la fois : plus de départ ailleurs");
            Assert.That(arbre.Q<Label>("voyage-chabot").text, Does.Contain(Format.NomDeLAssise(Assises.Toutes[1].Id)));
        }

        [UnityTest, Description("#41 : la carte des profondeurs dit, sur son lieu de destination, la tribu qui voyage")]
        public IEnumerator La_carte_dit_le_voyage_en_cours()
        {
            partie.Remplacer(EtatAuGour());
            var gour = Assises.Toutes[1];
            partie.PartirEnExpedition("chabot", gour.Id);
            yield return null;
            racine.OuvrirLaCarte();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Doigt.Toucher(arbre.Q("carte-mode-liste"));
            var voyages = arbre.Query<Label>(className: "carte-voyage").ToList().Where(Visible).ToList();
            Assert.That(voyages, Has.Count.EqualTo(1), "une seule ligne : le lieu de destination");
            Assert.That(voyages[0].text, Does.StartWith(Format.Capitale(Format.NomDeLEspece("chabot"))));
            Assert.That(partie.Etat.Cycle.Expedition, Is.Not.Null, "regarder la carte ne change rien au voyage");
        }

        [UnityTest]
        public IEnumerator L_oeuf_laisse_choisir_la_relique_qu_on_garde()
        {
            var e = EtatAuGour();
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { Reliques = new[] { "relique-noue-1", "relique-gour-2" } },
                Permanent = e.Permanent with
                {
                    AmeliorationsDeRenaissance = new Dictionary<string, int> { [IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance.RELIQUES_ID] = 1 },
                },
            });
            racine.Ouvrir(Tiroir.Oeuf);
            yield return new WaitForSecondsRealtime(0.5f);

            var garder = arbre.Q("garder-relique-gour-2");
            Assert.That(Visible(garder), Is.True);
            yield return Amener(garder);
            yield return Doigt.Toucher(garder);
            // Au rang 1, une seule : la seconde case ne se coche pas.
            var autre = arbre.Q("garder-relique-noue-1");
            yield return Amener(autre);
            yield return Doigt.Toucher(autre);
            Assert.That(garder.ClassListContains("cochee"), Is.True);
            Assert.That(autre.ClassListContains("cochee"), Is.False);

            var ouvrir = arbre.Q("ouvrir-l-oeuf");
            yield return Amener(ouvrir);
            yield return Doigt.Toucher(ouvrir);
            var rentrer = arbre.Q("rentrer-dans-l-oeuf");
            yield return Amener(rentrer);
            yield return Doigt.Toucher(rentrer);

            Assert.That(partie.Etat.Cycle.Reliques, Is.EquivalentTo(new[] { "relique-gour-2" }));
        }
    }
}
