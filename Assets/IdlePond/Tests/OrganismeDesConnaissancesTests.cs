using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine.UIElements;
using O = IdlePond.Jeu.Scene.OrganismeDesConnaissances;

namespace IdlePond.Tests
{
    /// <summary>
    /// #164, choix E (validé le 2026-12-14) : l'organisme des Connaissances, déduit des nœuds
    /// appris, qui pousse d'une pousse par nœud.
    /// </summary>
    public class OrganismeDesConnaissancesTests
    {
        static string[] DeLaBranche(BrancheTechnique b, int jusqua) =>
            NoeudsTechnique.Tous.Where(n => n.Branche == b && n.Rang <= jusqua).Select(n => n.Id).ToArray();

        static int Compte(int[] pixels, int couleur) => pixels.Count(p => p == couleur);

        [Test]
        public void Chaque_noeud_appris_fait_pousser_quelque_chose()
        {
            var appris = new System.Collections.Generic.List<string>();
            var avant = O.Dessiner(appris);
            foreach (var noeud in NoeudsTechnique.Tous.Where(n => O.EstActive(n.Branche)).OrderBy(n => n.Rang))
            {
                appris.Add(noeud.Id);
                var apres = O.Dessiner(appris);
                Assert.That(apres, Is.Not.EqualTo(avant), noeud.Id);
                Assert.That(Compte(apres, O.CORPS) + Compte(apres, O.OMBRE), Is.GreaterThanOrEqualTo(Compte(avant, O.CORPS) + Compte(avant, O.OMBRE) - 3), noeud.Id);
                avant = apres;
            }
            Assert.That(O.Dessiner(appris), Is.EqualTo(O.Dessiner(appris.ToArray())), "déterministe");
        }

        [Test]
        public void Construction_reste_un_bourgeon_qui_ne_compte_pas()
        {
            var construction = DeLaBranche(BrancheTechnique.Construction, 5);
            Assert.That(O.Dessiner(construction), Is.EqualTo(O.Dessiner(new string[0])));
            Assert.That(O.Total(construction), Is.EqualTo(0));
            Assert.That(O.Total(DeLaBranche(BrancheTechnique.Creusement, 3)), Is.EqualTo(3));
        }

        [Test]
        public void Un_verbe_garde_sa_lueur()
        {
            var chiffre = DeLaBranche(BrancheTechnique.Amelioration, 1);   // Répétition
            var verbe = DeLaBranche(BrancheTechnique.Amelioration, 2);     // Main sûre
            Assert.That(Compte(O.Dessiner(chiffre), O.LUMIERE), Is.EqualTo(0));
            Assert.That(Compte(O.Dessiner(verbe), O.LUMIERE), Is.EqualTo(1));
        }

        [Test, Description("le pointillé : à la sélection, la prochaine pousse seulement ; rien de terminé ni d'inactif")]
        public void L_apercu_ne_se_montre_qu_a_la_selection()
        {
            var deux = DeLaBranche(BrancheTechnique.Creusement, 2);
            Assert.That(Compte(O.Dessiner(deux), O.APERCU), Is.EqualTo(0));
            Assert.That(Compte(O.Dessiner(deux, selection: BrancheTechnique.Creusement), O.APERCU), Is.GreaterThan(0));
            Assert.That(Compte(O.Dessiner(DeLaBranche(BrancheTechnique.Creusement, 5), selection: BrancheTechnique.Creusement), O.APERCU), Is.EqualTo(0));
            Assert.That(Compte(O.Dessiner(deux, selection: BrancheTechnique.Construction), O.APERCU), Is.EqualTo(0));
        }

        [Test]
        public void Toucher_une_ramification_la_choisit()
        {
            foreach (var (branche, angle, _) in O.BRANCHES)
            {
                var pousses = O.Pousses(angle);
                foreach (var p in pousses.Take(3))
                {
                    var attendue = O.EstActive(branche) ? branche : (BrancheTechnique?)null;
                    Assert.That(O.BrancheSous(p.Fin.X, p.Fin.Y), Is.EqualTo(attendue), branche + " " + p.Fin);
                }
            }
            Assert.That(O.BrancheSous(48, 79), Is.Null, "la pierre");
        }

        [Test, Description("rapproché au début, il s'élargit en grandissant, à la proportion de la toile")]
        public void Le_cadrage_s_elargit_avec_l_organisme()
        {
            var rien = O.Cadrage(new string[0]);
            var tout = O.Cadrage(NoeudsTechnique.Tous.Select(n => n.Id));
            Assert.That(rien.Largeur, Is.LessThan(tout.Largeur));
            Assert.That(rien.Largeur, Is.GreaterThanOrEqualTo(O.LARGEUR_MINIMALE));
            foreach (var c in new[] { rien, tout })
            {
                Assert.That(c.X, Is.GreaterThanOrEqualTo(0));
                Assert.That(c.Y, Is.GreaterThanOrEqualTo(0));
                Assert.That(c.X + c.Largeur, Is.LessThanOrEqualTo(O.LARGEUR));
                Assert.That(c.Y + c.Hauteur, Is.EqualTo(O.HAUTEUR), "posé sur la pierre");
                Assert.That((double)c.Largeur / c.Hauteur, Is.EqualTo((double)O.LARGEUR / O.HAUTEUR).Within(0.06));
            }
            Assert.That(O.Decouper(O.Dessiner(new string[0]), rien).Length, Is.EqualTo(rien.Largeur * rien.Hauteur));
        }

        [Test]
        public void La_pousse_sort_eclate_puis_se_pose()
        {
            Assert.That(O.ImageDeLaPousse(0, false), Is.EqualTo((0.0, 1)));
            Assert.That(O.ImageDeLaPousse(O.DUREE_DE_SORTIE + 0.01, false), Is.EqualTo((1.0, 2)));
            Assert.That(O.ImageDeLaPousse(O.DUREE_DE_LA_POUSSE - 0.01, false), Is.EqualTo((1.0, 1)));
            Assert.That(O.ImageDeLaPousse(O.DUREE_DE_LA_POUSSE, false), Is.Null);
            Assert.That(O.ImageDeLaPousse(0, true), Is.EqualTo((1.0, 1)), "mouvement réduit : entière d'emblée");
            Assert.That(O.ImageDeLaPousse(O.DUREE_DE_LA_POUSSE_REDUITE, true), Is.Null);
        }

        static EtatJeu Avec(params string[] noeuds)
        {
            var e = Reducteur.EtatInitial(1);
            return e with { Permanent = e.Permanent with { NoeudsTechnique = noeuds } };
        }

        [Test, Description("rien ne se rejoue au chargement ; un nœud appris pousse une fois, puis le suivant")]
        public void Dans_la_fiche_chaque_noeud_pousse_une_fois()
        {
            var vue = new ConnaissancesQuiPoussent(new VisualElement(), () => false);
            var un = DeLaBranche(BrancheTechnique.Creusement, 1);
            vue.Rafraichir(Avec(un));
            Assert.That(vue.EnTrainDePousser, Is.Null, "au chargement, rien ne pousse");

            var trois = DeLaBranche(BrancheTechnique.Creusement, 3);
            vue.Rafraichir(Avec(trois));
            Assert.That(vue.EnTrainDePousser, Is.EqualTo(trois[1]));
            Assert.That(vue.EnAttente, Is.EqualTo(1));
            vue.Rafraichir(Avec(trois));
            Assert.That(vue.EnAttente, Is.EqualTo(1), "pas deux fois");

            vue.Avancer(O.DUREE_DE_LA_POUSSE);
            Assert.That(vue.EnTrainDePousser, Is.EqualTo(trois[2]));
            vue.Avancer(O.DUREE_DE_LA_POUSSE);
            Assert.That(vue.EnTrainDePousser, Is.Null);
            Assert.That(vue.Pixels, Is.EqualTo(O.Decouper(O.Dessiner(trois), O.Cadrage(trois))));

            vue.Choisir(BrancheTechnique.Creusement);
            Assert.That(vue.Pixels.Contains(O.APERCU), Is.True);
            vue.Choisir(null);
            Assert.That(vue.Pixels.Contains(O.APERCU), Is.False);

            vue.Rafraichir(Avec(un));
            Assert.That(vue.EnTrainDePousser, Is.Null, "une partie remplacée ne rejoue rien");
            Assert.That(vue.Pixels, Is.EqualTo(O.Decouper(O.Dessiner(un), O.Cadrage(un))));
        }

        [Test]
        public void Un_toucher_se_lit_dans_l_image_posee_contain()
        {
            var cadre = (X: 10, Y: 20, Largeur: 60, Hauteur: 50);
            // 120 × 200 : l'image tient en largeur, ×2, centrée en hauteur (marge de 50).
            var (x, y) = ConnaissancesQuiPoussent.PointDeLaToile(60, 100, 120, 200, cadre);
            Assert.That(x, Is.EqualTo(10 + 30).Within(1e-6));
            Assert.That(y, Is.EqualTo(20 + 25).Within(1e-6));
        }
    }
}
