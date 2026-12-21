using System.Collections;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Ticket #31 (revue Espèces, §2) : depuis la fiche d'une tribu ralliée, « Observer la tribu »
    /// mène la caméra à son banc et rend la mare ; « Découvrir son histoire » ouvre le Carnet à
    /// son entrée. Ni l'un ni l'autre ne dépense ni ne récolte.
    /// </summary>
    public class FicheDeTribuJouableTests
    {
        Partie partie;
        RacineDeLInterface racine;
        SceneDeLaMare scene;
        VisualElement arbre;

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            yield return null;
            yield return null;
        }

        [TearDown]
        public void Ranger()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        /// Visible : ni lui ni aucun de ses parents n'est caché.
        static bool Visible(VisualElement e)
        {
            if (e == null) return false;
            for (var x = e; x != null; x = x.parent)
                if (x.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        IEnumerator ToucherLeLien(string nom)
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            yield return null;
            var lien = arbre.Q<VisualElement>(nom);
            // Panneau Mare refait (2026-12-21) : la ligne est compacte ; on ouvre son détail.
            var ligne = lien?.GetFirstAncestorOfType<VisualElement>();
            while (ligne != null && !ligne.ClassListContains("rangee-espece")) ligne = ligne.parent;
            if (ligne != null && !Visible(lien)) yield return Doigt.Toucher(ligne.Q(className: "rangee-espece-tete"));
            yield return null;
            Assert.That(Visible(lien), Is.True, nom + " : visible sur la fiche d'une tribu ralliée");
            // ScrollTo pose le lien au ras du bas de la vue, où le moindre réancrage le sort du
            // cadre : on attend le réancrage différé du volet (120 ms), puis on le centre.
            yield return new WaitForSecondsRealtime(0.2f);
            var vue = lien.GetFirstAncestorOfType<ScrollView>();
            if (vue != null)
            {
                vue.ScrollTo(lien);
                yield return null;
                vue.scrollOffset += new Vector2(0, lien.worldBound.center.y - vue.contentViewport.worldBound.center.y);
                yield return null;
                yield return null;
            }
            Assert.That(lien.panel.Pick(lien.worldBound.center), Is.EqualTo(lien).Or.Matches<VisualElement>(e => e.FindCommonAncestor(lien) == lien),
                nom + " : rien ne le couvre");
            yield return Doigt.Toucher(lien);
            yield return null;
        }

        /// Le lien « Observer » de la fiche est dans la partie visible de la liste.
        bool FicheEnVue(string espece)
        {
            var lien = arbre.Q<VisualElement>("observer-" + espece);
            var vue = lien.GetFirstAncestorOfType<ScrollView>().contentViewport.worldBound;
            var b = lien.worldBound;
            return b.yMax > vue.yMin && b.yMin < vue.yMax;
        }

        [UnityTest]
        public IEnumerator Observer_la_tribu_mene_a_son_banc_sans_rien_depenser()
        {
            var bande = scene.BandeDeLEspece("vairon");
            Assert.That(bande, Is.Not.Null, "le vairon est rallié, sa bande est ouverte");
            var mana = partie.Etat.Cycle.ManaCourant;
            var niveau = partie.Etat.Cycle.Especes["vairon"].Niveau;

            yield return ToucherLeLien("observer-vairon");

            var attendue = bande.Value >= scene.BandesOuvertes - 1 ? (int?)null : bande;
            Assert.That(scene.BandeObservee, Is.EqualTo(attendue), "la caméra est allée à sa bande");
            Assert.That(scene.VueDEnsemble, Is.False);
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact), "le volet rend la mare");
            yield return new WaitForSeconds(0.3f);
            Assert.That(FicheEnVue("vairon"), Is.True, "volet compact : la fiche observée reste sous la main");
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.Regard), Is.EqualTo(1), "le banc se signale une fois");
            Assert.That(partie.Etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(niveau), "rien d'acheté");
            Assert.That(partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(mana.ToNumber()), "rien de dépensé");

            // Revenir à la liste : le volet remonte, la fiche est toujours sous les yeux (en
            // paysage, le volet compact est une colonne étroite : la liste change de hauteur, un
            // défilement en pixels ne suffit pas — on garde la carte, pas le nombre).
            racine.ChoisirLaHauteur(HauteurDuVolet.Intermediaire);
            yield return new WaitForSeconds(0.3f);
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes), "la fiche n'a pas été quittée");
            Assert.That(FicheEnVue("vairon"), Is.True, "la fiche du vairon est encore dans la vue");
        }

        [UnityTest]
        public IEnumerator Decouvrir_son_histoire_ouvre_le_carnet_a_son_entree()
        {
            yield return ToucherLeLien("histoire-loche");

            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Journal), "le Carnet");
            Assert.That(racine.RayonOuvert, Is.EqualTo(RayonDeLaBibliotheque.Tribus), "sur ses tribus");
            Assert.That(Visible(arbre.Q<VisualElement>("tribu-loche")), Is.True, "l'entrée de la loche");
        }

        [UnityTest]
        public IEnumerator Une_tribu_pas_encore_ralliee_n_a_pas_ces_liens()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            yield return null;
            foreach (var espece in IdlePond.Noyau.Donnees.Especes.Toutes)
            {
                if (partie.Etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) && vivante.Niveau > 0) continue;
                Assert.That(Visible(arbre.Q<VisualElement>("observer-" + espece.Id)), Is.False, espece.Id);
            }
        }
    }
}
