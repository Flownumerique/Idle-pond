using System.Collections;
using System.Collections.Generic;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Le bilan d'absence (ticket #24, 2026-12-07) : la durée et le gain crédité en avant, le
    /// reste dans un détail qu'on ouvre ; un bouton Reprendre ; et il s'en va dès qu'un tiroir
    /// s'ouvre, sans rien annoncer que le solde présent ne permette plus.
    /// </summary>
    public class BilanDAbsenceTests
    {
        const long DEPART = 1_700_000_000_000L;
        const long ABSENCE_MS = 7 * 60 * 1000L;

        HorlogeFigee horloge;
        Partie partie;
        RacineDeLInterface racine;
        VisualElement arbre;
        EtatJeu avantLAbsence;

        /// La Noue, le vairon rallié : de quoi gagner du mana loin de la mare.
        static EtatJeu EtatQuiProduit()
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, 1) };
            return e with { Cycle = e.Cycle with { Especes = especes, ManaCourant = IdlePond.Noyau.Decimal.Zero } };
        }

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            horloge = new HorlogeFigee(DEPART);
            avantLAbsence = EtatQuiProduit();
            partie = new Partie(horloge, avantLAbsence);
            ServicesDePartie.Installer(partie);
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;

            horloge.AvancerMs(ABSENCE_MS);
            partie.Reprendre();
            yield return null;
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

        Decimal ManaCredite() => HorsLigne.Crediter(avantLAbsence, DEPART, DEPART + ABSENCE_MS).Etat.Cycle.ManaCourant;

        /// La boucle fait tourner la mare image par image pendant le test : un peu de production
        /// passive s'ajoute. Un second crédit de l'absence, lui, doublerait presque le solde.
        static void Environ(Decimal attendu, Decimal lu, string pourquoi)
        {
            var ecart = System.Math.Abs(lu.ToNumber() - attendu.ToNumber());
            Assert.That(ecart, Is.LessThan(attendu.ToNumber() * 0.05), $"{pourquoi} : attendu ≈ {attendu}, lu {lu}");
        }

        [UnityTest]
        public IEnumerator Le_bilan_montre_la_duree_et_le_gain_et_un_bouton_reprendre()
        {
            Assert.That(Visible(arbre.Q("retour")), Is.True, "le bilan est là au retour");
            Assert.That(arbre.Q<Label>("retour-mana").text, Does.Contain("+"), "le gain crédité");
            Assert.That(Visible(arbre.Q("retour-mana")), Is.True, "le gain est en avant, pas dans le détail");
            var reprendre = arbre.Q("retour-reprendre");
            Assert.That(reprendre, Is.Not.Null, "un bouton Reprendre");
            Assert.That(Visible(reprendre), Is.True);
            Assert.That(reprendre.Q<Label>().text, Is.EqualTo(E.RETOUR_REPRENDRE));
            yield break;
        }

        [Ignore("capacité éteinte (2026-12-21) : ni séjour ni mare pleine")]
        [UnityTest]
        public IEnumerator Les_coefficients_et_la_contenance_attendent_dans_le_detail()
        {
            // Sept minutes ne rapportent pas encore de séjour : trois heures, si.
            yield return Doigt.Toucher(arbre.Q("retour-reprendre"));
            horloge.AvancerMs(3 * 3_600_000L);
            partie.Reprendre();
            yield return null;
            yield return null;
            Assert.That(Visible(arbre.Q("retour-voir-detail")), Is.True, "il y a de quoi déplier");
            var detail = arbre.Q("retour-detail");
            Assert.That(detail, Is.Not.Null);
            Assert.That(Visible(detail), Is.False, "le détail est replié au retour");
            Assert.That(Visible(arbre.Q("retour-sejour")), Is.False);
            Assert.That(Visible(arbre.Q("retour-tranches")), Is.False);

            yield return Doigt.Toucher(arbre.Q("retour-voir-detail"));
            Assert.That(Visible(detail), Is.True, "un toucher l'ouvre");
            Assert.That(Visible(arbre.Q("retour-sejour")), Is.True, "le séjour rapporté est dedans");
            Assert.That(Visible(arbre.Q("retour")), Is.True, "ouvrir le détail ne ferme pas le bilan");

            yield return Doigt.Toucher(arbre.Q("retour-voir-detail"));
            Assert.That(Visible(detail), Is.False, "un second toucher le replie");
        }

        [UnityTest]
        public IEnumerator Le_bilan_n_annonce_plus_la_descente()
        {
            // Le solde change dès le premier achat : seul le bouton Creuser dit ce qui est
            // possible à l'instant (le bilan annonçait une descente devenue hors de prix).
            Assert.That(arbre.Q("retour-descente"), Is.Null);
            yield break;
        }

        [UnityTest]
        public IEnumerator Reprendre_ferme_le_bilan()
        {
            yield return Doigt.Toucher(arbre.Q("retour-reprendre"));
            yield return null;
            Assert.That(Visible(arbre.Q("retour")), Is.False);
            Assert.That(partie.Retour, Is.Null);
        }

        [UnityTest]
        public IEnumerator Ouvrir_un_tiroir_ferme_le_bilan()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            yield return null;
            Assert.That(Visible(arbre.Q("retour")), Is.False, "le bilan ne reste pas derrière le tiroir");
            Assert.That(partie.Retour, Is.Null);

            racine.Ouvrir(Tiroir.Aucun);
            yield return null;
            Assert.That(Visible(arbre.Q("retour")), Is.False, "refermer le tiroir ne le fait pas revenir");
        }

        [UnityTest]
        public IEnumerator Une_reprise_puis_un_achat_ne_credite_l_absence_qu_une_fois()
        {
            Assert.That(ManaCredite().Gt(0), Is.True, "l'absence a rapporté");
            Environ(ManaCredite(), partie.Etat.Cycle.ManaCourant, "le crédit de l'absence");
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            var apresCredit = partie.Etat;
            partie.Monter("vairon");
            yield return null;
            racine.Ouvrir(Tiroir.Aucun);
            yield return null;
            Assert.That(partie.Etat.Cycle.ManaCourant.Lt(apresCredit.Cycle.ManaCourant), Is.True, "l'achat a bien eu lieu");
            Environ(Reducteur.Ameliorer(apresCredit, "vairon").Cycle.ManaCourant, partie.Etat.Cycle.ManaCourant,
                "l'achat débite le solde crédité une fois, rien de plus");
            Assert.That(Visible(arbre.Q("retour")), Is.False, "la mare est dégagée");
        }
    }
}
