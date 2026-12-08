using System.Collections;
using System.Linq;
using IdlePond.Jeu;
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
    /// La vitrine des reliques (spec du 2026-11-28) : une niche par relique, rangées par lieu ;
    /// sombre tant qu'elle manque, dorée une fois trouvée ; toucher une niche ouvre sa fiche.
    /// </summary>
    public class VitrineDesReliquesTests
    {
        RacineDeLInterface racine;
        VisualElement arbre;
        Partie partie;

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

        /// La Noue seule, rien de trouvé.
        static EtatJeu LaNoue(params string[] trouvees)
        {
            var e = ScenePixelTests.EtatDeLaNoue(16, false);
            return e with { Permanent = e.Permanent with { ReliquesTrouvees = trouvees } };
        }

        IEnumerator OuvrirLeJournal(EtatJeu etat)
        {
            partie.Remplacer(etat);
            racine.OuvrirLaBibliotheque(RayonDeLaBibliotheque.Reliques);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        static IEnumerator Amener(VisualElement element)
        {
            element.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(element);
            yield return null;
            yield return null;
        }

        static bool Visible(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        [UnityTest]
        public IEnumerator Sans_relique_toutes_les_niches_sombres_et_zero()
        {
            yield return OuvrirLeJournal(LaNoue());

            var niches = arbre.Query(className: "niche").ToList().Where(Visible).ToList();
            Assert.That(niches.Count, Is.EqualTo(Noyau.Donnees.Reliques.DuLieu("noue").Count), "seules les niches des lieux atteints");
            Assert.That(niches.All(n => n.ClassListContains("manquante") && !n.ClassListContains("trouvee")), Is.True);
            Assert.That(arbre.Q<Label>("vitrine-compte").text, Is.EqualTo(E.VITRINE_TROUVEES_AUCUNE), "pas de total");
            Assert.That(Visible(arbre.Q("vitrine-fiche")), Is.False);
        }

        [UnityTest]
        public IEnumerator Une_relique_trouvee_brille_et_compte()
        {
            yield return OuvrirLeJournal(LaNoue("relique-noue-1"));

            var niche = arbre.Q("niche-relique-noue-1");
            Assert.That(niche.ClassListContains("trouvee"), Is.True);
            Assert.That(niche.ClassListContains("manquante"), Is.False);
            Assert.That(arbre.Q("niche-relique-noue-2").ClassListContains("manquante"), Is.True);
            Assert.That(arbre.Q<Label>("vitrine-compte").text, Is.EqualTo(E.VITRINE_TROUVEES_UNE));
        }

        [UnityTest]
        public IEnumerator Toucher_une_niche_ouvre_sa_fiche_toucher_encore_la_ferme()
        {
            // Les expéditions ouvertes : la fiche peut alors nommer les tribus qui rapportent.
            var noue = LaNoue("relique-noue-1");
            yield return OuvrirLeJournal(noue with
            {
                Permanent = noue.Permanent with { ProfondeurMaxAtteinte = Constantes.PROFONDEUR_DES_EXPEDITIONS },
            });

            var deux = arbre.Q("niche-relique-noue-2");
            yield return Amener(deux);
            yield return Doigt.Toucher(deux);
            yield return null;
            var fiche = arbre.Q("vitrine-fiche");
            Assert.That(Visible(fiche), Is.True);
            Assert.That(TexteDe(fiche), Does.Contain(Format.NomDeLEspece("loche")));

            var un = arbre.Q("niche-relique-noue-1");
            yield return Amener(un);
            yield return Doigt.Toucher(un);
            yield return null;
            Assert.That(Visible(fiche), Is.True);
            Assert.That(TexteDe(fiche), Does.Contain(Format.NomDeLaRelique("relique-noue-1")));
            Assert.That(TexteDe(fiche), Does.Not.Contain(Format.NomDeLEspece("loche")));
            Assert.That(un.ClassListContains("choisie"), Is.True);
            Assert.That(arbre.Query(className: "choisie").ToList().Count, Is.EqualTo(1), "une seule niche est choisie");

            yield return Doigt.Toucher(un);
            yield return null;
            Assert.That(Visible(arbre.Q("vitrine-fiche")), Is.False);
            Assert.That(arbre.Query(className: "choisie").ToList().Count, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Avant_les_expeditions_la_fiche_ne_les_nomme_pas()
        {
            var noue = LaNoue();
            Assume.That(Expeditions.Debloquees(noue), Is.False);
            yield return OuvrirLeJournal(noue);

            var deux = arbre.Q("niche-relique-noue-2");
            yield return Amener(deux);
            yield return Doigt.Toucher(deux);
            yield return null;
            var texte = TexteDe(arbre.Q("vitrine-fiche"));
            var assise = Reliques.ParId("relique-noue-2").Assise;
            Assert.That(texte, Does.Contain(Format.Remplir(E.RELIQUE_ENCORE_CACHEE, Format.DuLieu(assise))));
            foreach (var espece in Reliques.ParId("relique-noue-2").Tribus)
                Assert.That(texte, Does.Not.Contain(Format.NomDeLEspece(espece)));
            Assert.That(texte, Does.Not.Contain(Format.Remplir(E.RELIQUE_A_RAPPORTER, Format.NomDeLAssise(assise))));
        }

        [UnityTest, Description("revue Carnet : un lieu jamais atteint n'a pas de rangée dans la vitrine")]
        public IEnumerator Un_lieu_non_atteint_garde_son_secret()
        {
            yield return OuvrirLeJournal(LaNoue());
            var gour = Reliques.ParId("relique-gour-1").Assise;
            Assert.That(Visible(arbre.Q("niche-relique-gour-1")), Is.False, "ni niche");
            Assert.That(Visible(arbre.Q("vitrine-groupe-" + gour)), Is.False, "ni rangée");
        }

        [UnityTest, Description("revue Carnet : trouvée n'est pas tenue ; seule la relique tenue agit")]
        public IEnumerator Trouvee_et_tenue_se_distinguent()
        {
            var noue = LaNoue("relique-noue-1", "relique-noue-2");
            yield return OuvrirLeJournal(noue with { Cycle = noue.Cycle with { Reliques = new[] { "relique-noue-1" } } });
            Assert.That(arbre.Q("niche-relique-noue-1").ClassListContains("tenue"), Is.True);
            Assert.That(arbre.Q("niche-relique-noue-2").ClassListContains("tenue"), Is.False);
            var deux = arbre.Q("niche-relique-noue-2");
            yield return Amener(deux);
            yield return Doigt.Toucher(deux);
            yield return null;
            Assert.That(TexteDe(arbre.Q("vitrine-fiche")), Does.Contain(E.RELIQUE_PAS_TENUE));
            var un = arbre.Q("niche-relique-noue-1");
            yield return Amener(un);
            yield return Doigt.Toucher(un);
            yield return null;
            Assert.That(TexteDe(arbre.Q("vitrine-fiche")), Does.Contain(E.RELIQUE_TENUE));
        }

        [UnityTest]
        public IEnumerator Une_relique_d_exploit_manquante_d_un_lieu_atteint_dit_sa_condition()
        {
            yield return OuvrirLeJournal(LaNoue());

            var niche = arbre.Q("niche-relique-noue-exploit");
            yield return Amener(niche);
            yield return Doigt.Toucher(niche);
            yield return null;
            var texte = TexteDe(arbre.Q("vitrine-fiche"));
            var condition = Format.Remplir(E.RELIQUE_D_EXPLOIT_CONDITION, Format.DuLieu(Reliques.ParId("relique-noue-exploit").Assise),
                Constantes.SEUIL_DU_DRAPEAU_PERMANENT);
            Assert.That(texte, Does.Contain(condition));
            Assert.That(texte, Does.Contain(E.INCONNU));
            Assert.That(texte, Does.Not.Contain(E.RELIQUE_LIEU_INCONNU));
        }

        /// Tous les textes d'un conteneur, bout à bout.
        static string TexteDe(VisualElement racine) =>
            string.Join("\n", racine.Query<Label>().ToList().Select(l => l.text));
    }
}
