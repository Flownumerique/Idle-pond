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
    /// Le panneau Mare refait (2026-12-21) : la quantité achetée se choisit en haut de l'onglet
    /// Tribus (×1, ×5, ×10, Max) ; chaque tribu a un seul bouton qui la suit, et une jauge
    /// « niveau / prochain seuil ». Toutes les tribus atteintes dans une seule liste.
    /// </summary>
    public class QuantiteDAchatJouableTests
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

        static bool Visible(VisualElement e) => e != null && e.resolvedStyle.display != DisplayStyle.None;

        /// Le vairon accueilli au niveau voulu, le mana et les brasses ouvertes donnés.
        IEnumerator Poser(int niveau, double mana, int paliersOuverts = 2)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, niveau) };
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { ManaCourant = new Decimal(mana), Especes = especes, PaliersOuverts = paliersOuverts },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e15) },
            });
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        IEnumerator Choisir(string puce)
        {
            yield return Doigt.Toucher(arbre.Q(puce));
            yield return null;
            yield return null;
        }

        VisualElement Bouton => arbre.Q("achat-vairon");
        string Libelle => Bouton.Q<Label>(className: "base").text;
        string Cout => arbre.Q("espece-vairon").Q<Label>(className: "bouton-cout").text;

        [UnityTest]
        public IEnumerator Le_selecteur_regle_tous_les_boutons()
        {
            yield return Poser(4, 1e9);
            Assert.That(Visible(arbre.Q("quantite-achat")), Is.True, "le sélecteur est en haut de l'onglet");
            Assert.That(Libelle, Is.EqualTo("+1"));
            yield return Choisir("quantite-cinq");
            Assert.That(arbre.Q("quantite-cinq").ClassListContains("actif"), Is.True);
            Assert.That(Libelle, Is.EqualTo("+5"));
            Assert.That(Cout, Is.EqualTo(Format.Cout(QuantitesDAchat.Lot(partie.Etat, Especes.ParId("vairon"), QuantiteDAchat.Cinq).Cout)));
        }

        [UnityTest]
        public IEnumerator Un_seul_bouton_par_tribu()
        {
            yield return Poser(4, 1e9);
            Assert.That(arbre.Q("au-seuil-vairon"), Is.Null);
            Assert.That(arbre.Q("lot-dix-vairon"), Is.Null);
            Assert.That(arbre.Q("lot-max-vairon"), Is.Null);
            Assert.That(arbre.Q("espece-vairon").Query(className: "bouton").ToList(), Has.Count.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Acheter_en_x10_monte_de_dix()
        {
            yield return Poser(4, 1e9);
            yield return Choisir("quantite-dix");
            yield return Doigt.Toucher(Bouton);
            Assert.That(partie.Etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(14));
        }

        [UnityTest]
        public IEnumerator Max_sans_mana_reste_eteint()
        {
            yield return Poser(4, 0);
            yield return Choisir("quantite-max");
            Assert.That(Libelle, Is.EqualTo("+1"));
            Assert.That(Bouton.ClassListContains("inactif"), Is.True);
            yield return Doigt.Toucher(Bouton);
            Assert.That(partie.Etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(4), "rien n'est acheté");
        }

        [UnityTest]
        public IEnumerator Le_choix_se_garde_dans_les_reglages()
        {
            yield return Poser(4, 1e9);
            yield return Choisir("quantite-dix");
            Assert.That(Boucle.ObtenirOuCreerLesReglages().Courants.QuantiteDAchat, Is.EqualTo(QuantiteDAchat.Dix));
        }

        [UnityTest]
        public IEnumerator La_jauge_dit_niveau_sur_seuil()
        {
            yield return Poser(12, 1e9);
            Assert.That(arbre.Q<Label>("jauge-vairon").text, Is.EqualTo("12/25"));
            Assert.That(Visible(arbre.Q("jauge-vairon")), Is.True, "la jauge se lit sans ouvrir le détail");
        }

        [UnityTest, Description("maquette validée : des lignes compactes ; toucher le nom ouvre le détail, le retoucher le ferme")]
        public IEnumerator Le_detail_s_ouvre_au_toucher_du_nom()
        {
            yield return Poser(4, 1e9);
            var ligne = arbre.Q("espece-vairon");
            var detail = ligne.Q(className: "rangee-espece-detail");
            Assert.That(Visible(detail), Is.False, "fermé par défaut");
            Assert.That(Visible(arbre.Q("jauge-vairon")), Is.True, "la jauge reste sur la ligne");
            yield return Doigt.Toucher(ligne.Q(className: "rangee-espece-tete"));
            yield return null;
            Assert.That(Visible(detail), Is.True);
            yield return Doigt.Toucher(ligne.Q(className: "rangee-espece-tete"));
            yield return null;
            Assert.That(Visible(detail), Is.False);
            Assert.That(partie.Etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(4), "ouvrir n'achète rien");
        }

        [UnityTest, Description("revue finale : l'aperçu dit un niveau de plus ; en ×5 il contredirait le bouton, il se tait")]
        public IEnumerator L_apercu_d_un_niveau_se_tait_hors_de_x1()
        {
            yield return Poser(4, 1e9);
            yield return Doigt.Toucher(arbre.Q("espece-vairon").Q(className: "rangee-espece-tete"));
            yield return null;
            Assert.That(Visible(arbre.Q("apercu-vairon")), Is.True, "en ×1, l'aperçu dit le niveau suivant");
            yield return Choisir("quantite-cinq");
            Assert.That(Visible(arbre.Q("apercu-vairon")), Is.False, "en ×5, pas d'aperçu d'un seul niveau");
        }

        [UnityTest]
        public IEnumerator Une_tribu_de_la_Noue_s_achete_au_Gour()
        {
            yield return Poser(4, 1e9, Assises.ParId("gour").IndexPremierPalier + 2);
            Assert.That(Visible(arbre.Q("espece-vairon")), Is.True, "la Noue reste dans la liste unique");
            yield return Doigt.Toucher(Bouton);
            Assert.That(partie.Etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(5));
        }
    }
}
