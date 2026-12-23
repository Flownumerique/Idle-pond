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
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Le panneau Mare refait (2026-12-21) : l'onglet Améliorations, une seule liste, toutes les
    /// améliorations des lieux atteints à la suite ; l'effet en court d'abord, le nom dessous.
    /// </summary>
    public class AmeliorationsEnUneListeTests
    {
        RacineDeLInterface racine;
        VisualElement arbre;
        Partie partie;
        QuantiteDAchat? quantiteDOrigine;

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            quantiteDOrigine = magasin.Courants.QuantiteDAchat;
            magasin.Modifier(r => r with { QuantiteDAchat = QuantiteDAchat.Un });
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
        public void Ranger()
        {
            if (quantiteDOrigine.HasValue) Boucle.ObtenirOuCreerLesReglages().Modifier(r => r with { QuantiteDAchat = quantiteDOrigine.Value });
            ServicesDePartie.Oublier();
        }

        static bool Visible(VisualElement e) => e != null && e.resolvedStyle.display != DisplayStyle.None
            && (e.parent == null || Visible(e.parent));

        /// Le Gour atteint (l'Aven non), de quoi tout payer, l'onglet Améliorations ouvert.
        IEnumerator OuvrirAuGour()
        {
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { ManaCourant = new Decimal(1e12), PaliersOuverts = Assises.ParId("gour").IndexPremierPalier + 2 },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e15) },
            });
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Doigt.Toucher(arbre.Q("mare-ameliorations"));
            yield return new WaitForSecondsRealtime(0.3f);
        }

        [UnityTest]
        public IEnumerator Toutes_les_ameliorations_des_lieux_atteints_se_suivent()
        {
            yield return OuvrirAuGour();
            foreach (var id in new[] { "noue-vase", "noue-eau-calme", "gour-roche-tendre", "gour-vasques" })
                Assert.That(Visible(arbre.Q("bonus-" + id)), Is.True, id);
            Assert.That(Visible(arbre.Q("bonus-aven-veines")), Is.False, "l'Aven n'est pas atteint");
            Assert.That(arbre.Q("ameliorations-lieux"), Is.Null, "plus de puces de lieu");
            Assert.That(arbre.Q("bonus-noue-eau-calme").worldBound.yMin, Is.LessThan(arbre.Q("bonus-gour-roche-tendre").worldBound.yMin), "la Noue avant le Gour");
        }

        [UnityTest]
        public IEnumerator L_effet_court_vient_en_tete()
        {
            yield return OuvrirAuGour();
            // Rien ne produit encore : l'en-tête dit ce que le bonus touche, lieu compris (2026-12-23).
            Assert.That(arbre.Q<Label>("bonus-effet-court-noue-vase").text, Is.EqualTo("Tribus de la Noue +10\u00A0%/\u2060rang"));
            Assert.That(arbre.Q<Label>("bonus-effet-court-gour-roche-tendre").text, Does.StartWith("Creuser"));
            Assert.That(arbre.Q<Label>("bonus-nom-noue-vase").text, Does.StartWith("Vase nourricière"));
        }

        [UnityTest, Description("maquette validée : des rangées compactes, le rang sur la ligne ; toucher l'effet ouvre le détail")]
        public IEnumerator Le_detail_d_une_amelioration_s_ouvre_au_toucher()
        {
            yield return OuvrirAuGour();
            var rangee = arbre.Q("bonus-noue-vase");
            Assert.That(arbre.Q<Label>("bonus-nom-noue-vase").text, Does.EndWith("0/5"), "le rang sur la ligne");
            var detail = rangee.Q(className: "rangee-bonus-detail");
            Assert.That(Visible(detail), Is.False, "fermé par défaut");
            yield return Doigt.Toucher(arbre.Q("bonus-effet-court-noue-vase"));
            yield return null;
            Assert.That(Visible(detail), Is.True);
            Assert.That(Visible(arbre.Q("bonus-effet-noue-vase")), Is.True, "l'effet réel se lit dans le détail");
        }

        [UnityTest]
        public IEnumerator Un_lien_de_lieu_amene_ses_ameliorations_en_vue()
        {
            yield return OuvrirAuGour();
            var defilement = arbre.Q<ScrollView>("defilement");
            defilement.scrollOffset = Vector2.zero;
            racine.OuvrirLaMare(PageDeLaMare.Ameliorations, "gour");
            yield return new WaitForSecondsRealtime(0.4f);
            var vue = defilement.contentViewport.worldBound;
            var rangee = arbre.Q("bonus-gour-roche-tendre").worldBound;
            Assert.That(rangee.yMin, Is.GreaterThanOrEqualTo(vue.yMin - 1).And.LessThan(vue.yMax), "la première amélioration du Gour est en vue");
        }
    }
}
