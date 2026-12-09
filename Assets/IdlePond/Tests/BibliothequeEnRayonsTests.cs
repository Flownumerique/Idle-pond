using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine.UIElements;
using Succes = IdlePond.Jeu.UI.Succes;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #39 : la Bibliothèque s'ouvre sur un sommaire de cinq rayons ; chacun se lit seul,
    /// avec un retour au sommaire ; seuls les rayons qui ont le droit de compter comptent.
    /// </summary>
    public class BibliothequeEnRayonsTests
    {
        static bool Montre(VisualElement element) => element.style.display != DisplayStyle.None;

        static (Succes Succes, VisualElement Racine) Bibliotheque()
        {
            var racine = new VisualElement();
            return (new Succes(racine), racine);
        }

        static readonly string[] ACCES = { "rayon-recit", "rayon-tribus", "rayon-faune", "rayon-reliques", "rayon-savoir" };

        [Test]
        public void Elle_s_ouvre_sur_cinq_acces()
        {
            var (succes, racine) = Bibliotheque();
            Assert.That(succes.Rayon, Is.EqualTo(RayonDeLaBibliotheque.Sommaire));
            Assert.That(Montre(racine.Q("bibliotheque-sommaire")), Is.True);
            Assert.That(ACCES.All(nom => racine.Q(nom) != null), Is.True, "un accès par rayon");
            Assert.That(Montre(racine.Q("bibliotheque-retour")), Is.False, "le sommaire n'a pas de retour");
            Assert.That(Montre(racine.Q("rayon-reliques-contenu")), Is.False, "les rayons attendent");
        }

        [Test]
        public void Un_rayon_se_lit_seul_et_ramene_au_sommaire()
        {
            var (succes, racine) = Bibliotheque();
            RayonDeLaBibliotheque? annonce = null;
            succes.SurRayon = r => annonce = r;
            succes.Ouvrir(RayonDeLaBibliotheque.Reliques);
            Assert.That(annonce, Is.EqualTo(RayonDeLaBibliotheque.Reliques), "la racine remonte le tiroir");
            Assert.That(Montre(racine.Q("rayon-reliques-contenu")), Is.True);
            Assert.That(Montre(racine.Q("bibliotheque-sommaire")), Is.False);
            Assert.That(Montre(racine.Q("rayon-savoir-contenu")), Is.False);
            Assert.That(Montre(racine.Q("bibliotheque-retour")), Is.True);
            Assert.That(racine.Q("vitrine-compte"), Is.Not.Null, "la vitrine vit dans son rayon");
            succes.Ouvrir(RayonDeLaBibliotheque.Sommaire);
            Assert.That(Montre(racine.Q("bibliotheque-sommaire")), Is.True);
        }

        [Test]
        public void Tribus_et_faune_ne_comptent_pas()
        {
            var (succes, racine) = Bibliotheque();
            succes.Rafraichir(Reducteur.EtatInitial(1));
            foreach (var nom in new[] { "rayon-tribus", "rayon-faune" })
            {
                var compte = racine.Q(nom).Q<Label>(className: "bibliotheque-acces-compte");
                Assert.That(Montre(compte), Is.False, nom + " : un total trahirait ce qui reste");
            }
            var savoir = racine.Q("rayon-savoir").Q<Label>(className: "bibliotheque-acces-compte");
            Assert.That(Montre(savoir), Is.True, "les succès des lieux atteints se comptent déjà");
        }

        [Test]
        public void L_accueil_met_le_dernier_chapitre_ouvert_en_avant_et_l_ouvre_d_un_geste()
        {
            var (succes, racine) = Bibliotheque();
            var etat = Reducteur.EtatInitial(1);
            succes.Rafraichir(etat);
            Assert.That(Montre(racine.Q("bibliotheque-dernier")), Is.False, "aucun chapitre : rien à promettre");

            var chapitres = new System.Collections.Generic.Dictionary<string, EntreeDeSucces>();
            foreach (var c in Chapitres.Tous.Take(2)) chapitres[c.Id] = new EntreeDeSucces(0, default);
            succes.Rafraichir(etat with { Permanent = etat.Permanent with { Chapitres = chapitres } });
            Assert.That(Montre(racine.Q("bibliotheque-dernier")), Is.True);
            var carte = racine.Q("bibliotheque-dernier-carte");
            Assert.That(carte, Is.Not.Null);
            var dernier = Chapitres.Tous[1];
            Assert.That(racine.Q("bibliotheque-dernier").Query<Label>().ToList().Any(l => l.text == Textes.DuChapitre(dernier.Id).Titre), Is.True,
                "le titre exact du dernier chapitre ouvert");

            succes.LireLeChapitre(dernier.Id);
            Assert.That(succes.ChapitreEnLecture, Is.EqualTo(dernier.Id));
            Assert.That(succes.Rayon, Is.EqualTo(RayonDeLaBibliotheque.Recit));
        }
    }
}
