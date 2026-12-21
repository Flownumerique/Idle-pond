using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// Les aperçus et les confirmations à l'écran (tickets #19 et #25, 2026-12-07) : « Creuser
    /// plus bas » épuré (ticket #71, son seul prix) ; l'achat confirmé dans la carte de l'espèce ;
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
        public void Ranger()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        static bool Visible(VisualElement e)
        {
            for (var courant = e; courant != null; courant = courant.parent)
                if (courant.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        static Label RaisonDeCreuser(VisualElement arbre) => arbre.Q("creuser").Q<Label>(className: "raison-d-achat");

        [UnityTest, Description("ticket #71 : autour de Creuser, le bouton et son prix ; ni aperçu, ni autre achat, ni lien de réduction")]
        public IEnumerator Creuser_ne_dit_que_son_prix()
        {
            var creuser = arbre.Q("creuser");
            Assert.That(creuser.Q("creuser-apercus"), Is.Null);
            Assert.That(creuser.Q("creuser-autre-achat"), Is.Null);
            Assert.That(creuser.Q("creuser-moins-cher"), Is.Null, "les réductions vivent dans Mare → Améliorations (ticket #32)");
            var prix = Economie.CoutDeDescente(partie.Etat, partie.Etat.Cycle.PaliersOuverts);
            Assert.That(arbre.Q(className: "bouton-creuser").Q<Label>(className: "bouton-cout").text, Is.EqualTo(Format.Cout(prix)));
            yield break;
        }

        [UnityTest, Description("ticket #71 : sous le prix, Creuser s'éteint sans écrire ce qui manque ni l'attente ; au-dessus, il creuse et débite son prix")]
        public IEnumerator Creuser_s_eteint_sans_texte_puis_creuse_au_prix_affiche()
        {
            var palier = partie.Etat.Cycle.PaliersOuverts;
            var prix = Economie.CoutDeDescente(partie.Etat, palier);
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { ManaCourant = prix.Mul(new IdlePond.Noyau.Decimal(0.5)) } });
            yield return null;
            yield return null;
            var bouton = arbre.Q(className: "bouton-creuser");
            Assert.That(bouton.ClassListContains("inactif"), Is.True, "éteint, faute de mana");
            var raison = RaisonDeCreuser(arbre);
            Assert.That(raison == null || !Visible(raison), Is.True, "ni le manque ni l'attente sous le bouton");

            var solde = prix.Mul(new IdlePond.Noyau.Decimal(2));
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { ManaCourant = solde } });
            yield return null;
            yield return null;
            Assert.That(bouton.ClassListContains("inactif"), Is.False, "allumé dès que le prix est réuni");
            yield return Doigt.Toucher(bouton);
            yield return null;
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(palier + 1), "la descente a eu lieu");
            // Le mana a pu gagner un peu entre deux images (débit, toucher) : le prix est parti.
            var debite = solde.Sub(partie.Etat.Cycle.ManaCourant);
            Assert.That(debite.Gte(prix.Mul(0.9)) && debite.Lte(prix), Is.True, "le prix affiché est débité");
        }

        [UnityTest]
        public IEnumerator Un_cran_achete_se_confirme_dans_la_carte()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSeconds(0.5f);
            // Panneau Mare refait (2026-12-21) : l'aperçu vit avec le détail, ouvert d'un toucher.
            yield return Doigt.Toucher(arbre.Q("espece-vairon").Q(className: "rangee-espece-tete"));
            yield return null;
            Assert.That(Visible(arbre.Q("apercu-vairon")), Is.True, "l'aperçu avant l'achat");
            // Le bouton d'un cran, pas « jusqu'au prochain bonus » (#35, dans le détail).
            var bouton = arbre.Q("espece-vairon").Query(className: "bouton").ToList().First(b => !b.ClassListContains("bouton-au-seuil") && !b.ClassListContains("bouton-lot"));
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
            // Un tiroir qui couvre la mare : pas la colonne fixe du PC, à côté d'elle (refonte
            // du 18 décembre), sous laquelle les annonces se lisent.
            Volet.EpingleChoisi = false;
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
