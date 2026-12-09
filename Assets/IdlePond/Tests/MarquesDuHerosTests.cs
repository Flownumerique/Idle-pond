using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// Ticket #20, arbitrage du 2026-12-09 : les marques du héros sont nommées, seulement
    /// quand elles sont acquises, et sans laisser croire à un bonus.
    public class MarquesDuHerosTests
    {
        static readonly string[] LIBELLES = { "Branchies de la Sève", "Membranes du Courant", "Lueur de l’Éclat", "Écailles du Gel", "Cuirasse de la Braise" };
        static readonly string[] TOUTES = { "noue", "gour", "aven", "fosse", "faille" };

        static EtatJeu AvecMarques(params string[] marques)
        {
            var etat = Reducteur.EtatInitial(1);
            return etat with { Permanent = etat.Permanent with { Couches = marques } };
        }

        [Test]
        public void Chaque_lieu_nomme_sa_marque_avec_son_origine_et_sa_magie()
        {
            var marques = LectureDesMarques.Acquises(TOUTES);
            Assert.That(marques.Select(m => m.Libelle), Is.EqualTo(LIBELLES));
            Assert.That(marques.Select(m => m.Origine), Is.EqualTo(new[] { "La Noue", "Le Gour", "L’Aven", "La Fosse", "La Faille" }));
            Assert.That(marques.Select(m => m.Magie), Is.EqualTo(new[] { "La Sève", "Le Courant", "L’Éclat", "Le Gel", "La Braise" }));
            Assert.That(marques.Select(m => m.Id), Is.EqualTo(TOUTES), "les identifiants internes ne changent pas");
            foreach (var m in marques)
            {
                Assert.That(m.Corps, Is.Not.Empty, m.Id);
                Assert.That(m.Apparence, Is.Not.Empty, m.Id);
            }
        }

        [Test]
        public void Aucune_marque_n_a_d_effet_et_le_texte_le_dit()
        {
            foreach (var m in LectureDesMarques.Acquises(TOUTES))
            {
                Assert.That(m.Effet, Is.EqualTo(E.MARQUES_SANS_EFFET), m.Id);
                Assert.That(LectureDesMarques.Lignes(m).Count, Is.EqualTo(5));
            }
            // Le noyau ne lit pas les marques : la même partie, avec ou sans, produit pareil.
            var sans = AvecMarques();
            var avec = AvecMarques(TOUTES);
            Assert.That(Economie.ProductionTotaleParSeconde(avec).ToNumber(), Is.EqualTo(Economie.ProductionTotaleParSeconde(sans).ToNumber()));
            Assert.That(Economie.Contenance(avec).ToNumber(), Is.EqualTo(Economie.Contenance(sans).ToNumber()));
        }

        [Test]
        public void Une_marque_non_acquise_n_est_ni_nommee_ni_montree()
        {
            Assert.That(LectureDesMarques.Acquises(new string[0]), Is.Empty);
            Assert.That(LectureDesMarques.Acquises(null), Is.Empty);
            var seule = LectureDesMarques.Acquises(new[] { "gour" });
            Assert.That(seule.Select(m => m.Libelle), Is.EqualTo(new[] { "Membranes du Courant" }));
        }

        [Test]
        public void La_saumure_n_ajoute_aucune_marque_corporelle()
        {
            Assert.That(LectureDesMarques.Acquises(new[] { "saumure" }), Is.Empty);
            Assert.That(LectureDesMarques.Acquises(new[] { "noue", "saumure" }).Select(m => m.Id), Is.EqualTo(new[] { "noue" }));
            Assert.That(Textes.MARQUES_DU_HEROS.ContainsKey("saumure"), Is.False);
        }

        [Test]
        public void L_ordre_est_celui_des_lieux_sans_doublon()
        {
            var marques = LectureDesMarques.Acquises(new[] { "faille", "noue", "noue", "inconnue" });
            Assert.That(marques.Select(m => m.Id), Is.EqualTo(new[] { "noue", "faille" }));
        }

        [Test]
        public void Les_marques_d_un_meme_ancrage_s_ecartent()
        {
            var marques = LectureDesMarques.Acquises(new[] { "gour", "fosse" });
            Assert.That(marques[0].Ancrage, Is.EqualTo(marques[1].Ancrage), "le Gour et la Fosse sont sur le dos");
            Assert.That(LectureDesMarques.RangsSurLAncrage(marques), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void Le_centre_d_un_point_tombe_dans_la_toile()
        {
            for (var stade = 0; stade < 4; stade++)
                foreach (AncrageId ancrage in System.Enum.GetValues(typeof(AncrageId)))
                {
                    var (toile, decalage) = PortraitDuHeros.Disposition(stade, 2);
                    var (x, y) = PortraitDuHeros.CentreDePoint(stade, decalage, ancrage, 0, 1f);
                    Assert.That(x, Is.InRange(0f, (float)toile.Largeur), $"stade {stade} {ancrage}");
                    Assert.That(y, Is.InRange(0f, (float)toile.Hauteur), $"stade {stade} {ancrage}");
                }
        }

        // ── L'interface : les points du portrait et la liste racontent la même chose ──

        static CatalogueDArt CatalogueDeTest()
        {
            var catalogue = ScriptableObject.CreateInstance<CatalogueDArt>();
            var texture = new Texture2D(4, 4);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            catalogue.Corps = new[] { new CatalogueDArt.Images { Sprites = new[] { sprite } } };
            return catalogue;
        }

        static System.Collections.Generic.List<string> Noms(VisualElement racine, string classe) =>
            racine.Query<VisualElement>(className: classe).ToList().Select(e => e.name).ToList();

        [Test]
        public void Les_points_et_la_liste_n_existent_que_pour_les_marques_acquises()
        {
            var catalogue = CatalogueDeTest();
            try
            {
                var racine = new VisualElement();
                var fiche = new FicheDuHeros(racine, () => catalogue);

                fiche.Rafraichir(AvecMarques());
                Assert.That(Noms(racine, "portrait-point"), Is.Empty);
                Assert.That(Noms(racine, "marque-ligne"), Is.Empty);

                fiche.Rafraichir(AvecMarques("noue", "gour", "saumure"));
                Assert.That(Noms(racine, "portrait-point"), Is.EqualTo(new[] { "portrait-point-noue", "portrait-point-gour" }));
                Assert.That(Noms(racine, "marque-ligne"), Is.EqualTo(new[] { "marque-ligne-noue", "marque-ligne-gour" }), "la liste est la même que les points");
                Assert.That(racine.Q("portrait-point-fosse"), Is.Null, "une marque non acquise n'a pas de point");
                Assert.That(racine.Q("portrait-point-saumure"), Is.Null);

                fiche.Rafraichir(AvecMarques(TOUTES));
                Assert.That(Noms(racine, "portrait-point").Count, Is.EqualTo(5));
                Assert.That(Noms(racine, "marque-ligne").Count, Is.EqualTo(5));
            }
            finally { Object.DestroyImmediate(catalogue); }
        }

        [Test]
        public void Choisir_une_marque_ouvre_sa_fiche()
        {
            var racine = new VisualElement();
            var marques = new MarquesDuHeros(racine);
            marques.Rafraichir(AvecMarques("aven"));
            Assert.That(marques.Choisie, Is.Null);
            Assert.That(racine.Q("marque-fiche").style.display.value, Is.EqualTo(DisplayStyle.None));

            marques.Choisir("aven");
            Assert.That(marques.Choisie, Is.EqualTo("aven"));
            Assert.That(racine.Q("marque-fiche").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(racine.Q<Label>("marque-fiche-titre").text, Is.EqualTo("Lueur de l’Éclat"));
            var textes = Enumerable.Range(0, 5).Select(i => racine.Q<Label>("marque-fiche-" + i).text).ToList();
            Assert.That(textes[0], Does.Contain("le flanc"));
            Assert.That(textes[2], Does.Contain("L’Aven"));
            Assert.That(textes[3], Does.Contain("L’Éclat"));
            Assert.That(textes[4], Does.Contain("Sans effet sur la mare"));

            marques.Choisir("fosse");
            Assert.That(marques.Choisie, Is.Null, "une marque non acquise n'ouvre rien");
        }
    }
}
