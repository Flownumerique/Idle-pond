using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// La Noue élargie (#30 ; `docs/etudes/2026-12-09-noue-elargie.md`) : trois couches — la
    /// géométrie naturelle, ce que les améliorations locales de la vie ajoutent, le refuge
    /// réalisé qui reste. Projection pure de l'état ; aucune économie, aucune sauvegarde.
    /// </summary>
    public class NoueElargieTests
    {
        static EtatJeu NoueOuverte(int vase = 0, int herbier = 0, int racines = 0, int eauCalme = 0, int creux = 6)
        {
            var e = Reducteur.EtatInitial(1);
            var bonus = new Dictionary<string, int>
            {
                [NoueElargie.VASE] = vase, [NoueElargie.HERBIER] = herbier,
                [NoueElargie.RACINES] = racines, [NoueElargie.EAU_CALME] = eauCalme,
            };
            return e with { Cycle = e.Cycle with { PaliersOuverts = creux, Bonus = bonus } };
        }

        static readonly VueDeLaNoue EPANOUIE = new VueDeLaNoue(5, 5, 3, 5);

        [Test, Description("les quatre ids lus par la scène sont les améliorations locales de la Noue, toutes")]
        public void Les_ids_sont_ceux_du_registre()
        {
            // Les galeries des loches (#190) n'élargissent pas la Noue : seules les quatre de la maîtrise.
            var elargissent = RegistreDesBonus.DuLieu(NoueElargie.LIEU).Where(b => b.Cavite == null).ToList();
            Assert.That(elargissent.Select(b => b.Id),
                Is.EquivalentTo(new[] { NoueElargie.VASE, NoueElargie.HERBIER, NoueElargie.RACINES, NoueElargie.EAU_CALME }));
            Assert.That(elargissent.Sum(b => b.RangMax), Is.EqualTo(18));
        }

        [TestCase(0, 576, AspectDuLieu.Naturel)]
        [TestCase(2, 576, AspectDuLieu.Naturel)]
        [TestCase(3, 636, AspectDuLieu.Developpe)]
        [TestCase(7, 636, AspectDuLieu.Developpe)]
        [TestCase(8, 696, AspectDuLieu.Developpe)]
        [TestCase(12, 696, AspectDuLieu.Developpe)]
        [TestCase(13, 756, AspectDuLieu.Epanoui)]
        [TestCase(18, 756, AspectDuLieu.Epanoui)]
        public void La_largeur_et_l_aspect_suivent_la_somme_des_rangs(int rangs, int largeur, AspectDuLieu aspect)
        {
            Assert.That(Gabarits.LARGEUR_DU_DECOR + NoueElargie.ExtensionDe(rangs), Is.EqualTo(largeur));
            Assert.That(NoueElargie.AspectDe(rangs), Is.EqualTo(aspect));
            Assert.That(NoueElargie.ExtensionDe(18), Is.EqualTo(NoueElargie.EXTENSION_MAX));
        }

        [Test, Description("pas un élargissement par achat : la largeur ne bouge qu'aux seuils, et une seule amélioration ne suffit pas à épanouir")]
        public void Chaque_achat_n_elargit_pas()
        {
            var changements = Enumerable.Range(1, 18).Count(r => NoueElargie.ExtensionDe(r) != NoueElargie.ExtensionDe(r - 1));
            Assert.That(changements, Is.EqualTo(3));
            foreach (var max in RegistreDesBonus.DuLieu(NoueElargie.LIEU).Select(b => b.RangMax))
                Assert.That(NoueElargie.AspectDe(max), Is.Not.EqualTo(AspectDuLieu.Epanoui));
            // La même somme, par deux voies : la même largeur.
            Assert.That(new VueDeLaNoue(Vase: 5, Herbier: 3).Extension, Is.EqualTo(new VueDeLaNoue(Racines: 3, EauCalme: 5).Extension));
        }

        [Test, Description("la vue lit les rangs de la vie ; la clef change à l'achat ; la renaissance ramène la Noue naturelle")]
        public void La_vue_lit_les_rangs_et_la_renaissance_les_oublie()
        {
            var etat = NoueOuverte(vase: 2, herbier: 3, racines: 1, eauCalme: 4);
            var vue = VueDeScene.Depuis(etat);
            Assert.That(vue.Noue, Is.EqualTo(new VueDeLaNoue(2, 3, 1, 4)));
            Assert.That(vue.Noue.Aspect, Is.EqualTo(AspectDuLieu.Developpe));
            Assert.That(VueDeScene.Depuis(NoueOuverte(vase: 2, herbier: 3, racines: 1, eauCalme: 5)).Clef, Is.Not.EqualTo(vue.Clef));
            Assert.That(VueDeScene.Depuis(NoueOuverte()).Noue, Is.EqualTo(VueDeLaNoue.NATURELLE));

            var apres = VueDeScene.Depuis(Renaissance.Renaitre(etat));
            Assert.That(apres.Noue, Is.EqualTo(VueDeLaNoue.NATURELLE), "les améliorations locales retombent à zéro");
            Assert.That(apres.Noue.Extension, Is.EqualTo(0));
        }

        [Test, Description("le relief est déterministe, et un rang de plus ajoute sans rien déplacer")]
        public void Un_rang_de_plus_ajoute_sans_deplacer()
        {
            Assert.That(NoueElargie.Relief(EPANOUIE, 6), Is.EqualTo(NoueElargie.Relief(EPANOUIE, 6)));
            Assert.That(NoueElargie.Relief(VueDeLaNoue.NATURELLE, 6), Is.Empty, "naturelle : rien d'ajouté");
            // À largeur égale (rangs 8 à 12), chaque rang de plus garde tous les pixels posés.
            var avant = new VueDeLaNoue(2, 2, 2, 2);
            foreach (var apres in new[] { avant with { Vase = 3 }, avant with { Racines = 3 }, avant with { EauCalme = 3 } })
            {
                Assert.That(apres.Extension, Is.EqualTo(avant.Extension));
                var ensemble = new HashSet<(int, int)>(NoueElargie.Relief(apres, 6).Select(p => (p.X, p.Y)));
                Assert.That(NoueElargie.Relief(avant, 6).All(p => ensemble.Contains((p.X, p.Y))), Is.True, apres.ToString());
                Assert.That(NoueElargie.Relief(apres, 6).Count, Is.GreaterThan(NoueElargie.Relief(avant, 6).Count));
            }
            // Dès le premier rang, avant tout élargissement, chaque amélioration se voit.
            foreach (var un in new[] { new VueDeLaNoue(Vase: 1), new VueDeLaNoue(Herbier: 1), new VueDeLaNoue(Racines: 1) })
                Assert.That(NoueElargie.Relief(un, 6), Is.Not.Empty, un.ToString());
        }

        [Test, Description("le relief reste dans le décor réel de la Noue")]
        public void Le_relief_reste_dans_le_decor()
        {
            foreach (var noue in new[] { new VueDeLaNoue(1, 1, 1, 1), new VueDeLaNoue(3, 3, 2, 2), EPANOUIE })
                foreach (var creux in new[] { 1, 3, 6 })
                {
                    var bords = NoueElargie.Bords(noue.Extension);
                    var tous = NoueElargie.Relief(noue, creux).Concat(NoueElargie.Cavite(creux)).Concat(NoueElargie.Abords(creux, true)).ToList();
                    Assert.That(tous.All(p => p.X >= bords.Gauche && p.X < bords.Droite), Is.True, $"{noue} / {creux}");
                    Assert.That(tous.All(p => p.Y <= 0 && p.Y > -creux * Gabarits.HAUTEUR_DE_BANDE), Is.True, $"{noue} / {creux}");
                }
        }

        [Test, Description("le bras a toujours de l'eau entre la paroi extérieure et l'ancien bord, qui garde sa place")]
        public void Le_bras_a_de_l_eau_et_l_ancien_bord_reste()
        {
            var noue = Assises.ParId(NoueElargie.LIEU);
            for (var y = 0; y > -noue.NombreDePaliers * Gabarits.HAUTEUR_DE_BANDE; y--)
            {
                foreach (var e in new[] { 60, 120, 180 })
                    Assert.That(NoueElargie.FaceDuPilier(y), Is.GreaterThanOrEqualTo(NoueElargie.BordExterieur(y, e)), $"y = {y}, extension {e}");
                // Le pilier : de sa face gauche à l'ancien bord, de la roche, d'un tenant, autour du joint.
                Assert.That(NoueElargie.FaceDuPilier(y), Is.LessThan(NoueElargie.JOINT_DU_PILIER));
                Assert.That(Puits.BordGauche(y), Is.GreaterThan(NoueElargie.JOINT_DU_PILIER));
                // Les découpes emportent tout le bord ondulé des deux parois.
                Assert.That(Puits.BordDroit(y), Is.InRange(NoueElargie.DEBUT_DE_LA_FACE + 12, NoueElargie.FIN_DE_LA_FACE - 1));
                Assert.That(Puits.BordGauche(y) + 12, Is.LessThan(NoueElargie.FIN_DE_LA_PAROI_GAUCHE));
            }
            Assert.That(NoueElargie.Bords(NoueElargie.EXTENSION_MAX).Largeur, Is.EqualTo(756));
            Assert.That(NoueElargie.Bords(0), Is.EqualTo(BordsDuDecor.ORDINAIRES));
        }

        [Test, Description("la cavité du refuge : la même quelle que soit la largeur, dans la paroi droite du dernier creux, loin de la brèche")]
        public void La_cavite_ne_bouge_pas()
        {
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var noue = Assises.ParId(NoueElargie.LIEU);
            Assert.That(c.Bande, Is.EqualTo(noue.IndexPremierPalier + noue.NombreDePaliers - 1), "le dernier creux de la Noue");
            Assert.That(c.X - c.DemiLargeur, Is.GreaterThan(Lieux.XDeLaBreche + 100), "à l'opposé de la brèche");
            Assert.That(c.X + c.DemiLargeur + 1, Is.LessThan(NoueElargie.DROITE_DU_DECOR));
            Assert.That(NoueElargie.Cavite(5), Is.Empty, "rien tant que son creux n'est pas ouvert");
            var cavite = NoueElargie.Cavite(6);
            Assert.That(cavite, Is.Not.Empty);
            Assert.That(cavite.All(p => p.X > Puits.BordDroit(p.Y)), Is.True, "creusée dans la paroi droite");
            Assert.That(NoueElargie.Cavite(6), Is.EqualTo(cavite));
            // Le relief de la vie ne la recouvre jamais.
            var places = new HashSet<(int, int)>(cavite.Select(p => (p.X, p.Y)));
            Assert.That(NoueElargie.Relief(EPANOUIE, 6).Any(p => places.Contains((p.X, p.Y))), Is.False);
        }

        [Test, Description("troisième couche : le refuge réalisé reste, indépendant des rangs de la vie et de la largeur")]
        public void Les_abords_du_refuge_sont_permanents()
        {
            Assert.That(NoueElargie.Abords(6, false), Is.Empty, "pas de refuge réalisé : rien");
            var abords = NoueElargie.Abords(6, true);
            Assert.That(abords, Is.Not.Empty, "une Noue au refuge se distingue d'une Noue naturelle");
            Assert.That(NoueElargie.Abords(5, true), Is.Empty, "pas avant que le creux soit ouvert");
            // La vue : la troisième couche passe par un drapeau à part, que la renaissance ne touche pas.
            var vue = new VueDeScene(new VueDePalier[0], new VueDuHeros(1, 0, new string[0]), false, false, null, null, true);
            Assert.That(vue.RefugeRealise, Is.True);
            Assert.That(vue.Noue, Is.EqualTo(VueDeLaNoue.NATURELLE), "un refuge réalisé dans une Noue revenue naturelle");
            Assert.That(vue.Clef, Is.Not.EqualTo(new VueDeScene(new VueDePalier[0], new VueDuHeros(1, 0, new string[0]), false, false).Clef));
            Assert.That(VueDeScene.Depuis(NoueOuverte()).RefugeRealise, Is.False);
        }

        [Test, Description("caméra : sans décalage, les cadrages d'avant au pixel ; le lieu se parcourt jusqu'aux bords réels, pas au-delà")]
        public void Le_lieu_se_parcourt_dans_ses_bornes()
        {
            var bords = NoueElargie.Bords(NoueElargie.EXTENSION_MAX);
            foreach (var d in new[] { Cadrage.Dimensions(1600, 430), Cadrage.Dimensions(1080, 768), Cadrage.Dimensions(1080, 1700) })
            {
                var centre = d.Rapproche ? Gabarits.X_DU_HEROS : Gabarits.LARGEUR_VISEE / 2;
                Assert.That(Cadrage.Cadrer(d, 6, 7, bords), Is.EqualTo(Cadrage.Cadrer(d, 6, 7)), "sans décalage, rien ne bouge");
                Assert.That(Cadrage.Cadrer(d, 6, 7, BordsDuDecor.ORDINAIRES), Is.EqualTo(Cadrage.Cadrer(d, 6, 7)));
                var aGauche = Cadrage.DecalageBorne(centre, d.Largeur, bords, -10000, d.Rapproche);
                Assert.That(Cadrage.Cadrer(d, 6, 7, bords, aGauche).Gauche, Is.EqualTo(bords.Gauche), $"{d}");
                var aDroite = Cadrage.DecalageBorne(centre, d.Largeur, bords, 10000, d.Rapproche);
                var champ = Cadrage.Cadrer(d, 6, 7, bords, aDroite);
                Assert.That(champ.Gauche + champ.Largeur, Is.EqualTo(bords.Droite), $"{d}");
                Assert.That(Cadrage.DecalageBorne(centre, d.Largeur, bords, 0, d.Rapproche), Is.EqualTo(0));
            }
            Assert.That(Cadrage.PasLateral(400), Is.EqualTo(133));
            Assert.That(Cadrage.PasLateral(120), Is.EqualTo(48));
            // Un champ plus large que le décor reste centré dessus.
            Assert.That(Cadrage.GaucheBornee(-500, 1000, bords), Is.EqualTo(bords.Gauche + (bords.Largeur - 1000) / 2));
        }

        [Test, Description("caméra : la vue d'ensemble montre toute la largeur du lieu, comme avant quand il est naturel")]
        public void L_ensemble_montre_tout_le_lieu()
        {
            Assert.That(Cadrage.DimensionsDEnsemble(1080, 2400, 6, Cadrage.LargeurDEnsemble(0)), Is.EqualTo(Cadrage.DimensionsDEnsemble(1080, 2400, 6)));
            var e = NoueElargie.EXTENSION_MAX;
            var d = Cadrage.DimensionsDEnsemble(1080, 2400, 6, Cadrage.LargeurDEnsemble(e));
            Assert.That(d.Largeur, Is.GreaterThanOrEqualTo(Gabarits.LARGEUR_VISEE + e));
            var champ = Cadrage.Cadrer(d, 6, 7, NoueElargie.Bords(e), 0, Cadrage.CentreDEnsemble(e));
            Assert.That(champ.Gauche, Is.LessThanOrEqualTo(-e), "le bras entier");
            Assert.That(champ.Gauche + champ.Largeur, Is.GreaterThanOrEqualTo(Gabarits.LARGEUR_VISEE), "et la Noue d'origine");
        }

        [Test, Description("déplacements : un poisson qui va au bras garde le bout de son trajet près des siens, et y va vraiment")]
        public void L_excursion_mene_au_bras()
        {
            var t = Nage.TrajetDe(0, 1, Gabarits.CADRE_D_ESPECE);
            Assert.That(NoueElargie.Excursion(t, 0), Is.EqualTo(t));
            foreach (var e in new[] { 60, 120, 180 })
            {
                var x = NoueElargie.Excursion(t, e);
                Assert.That(x.X0 + x.Amplitude, Is.EqualTo(t.X0 + t.Amplitude));
                Assert.That(x.X0, Is.LessThan(NoueElargie.JOINT_DU_PILIER));
                Assert.That(x.X0, Is.GreaterThan(NoueElargie.BordExterieur(x.Y, e)));
                Assert.That(x.Amplitude / x.Periode, Is.LessThanOrEqualTo(NoueElargie.VITESSE_D_EXCURSION + 0.001));
            }
            Assert.That(Enumerable.Range(0, 8).Count(n => NoueElargie.FaitUneExcursion(n, AspectDuLieu.Naturel)), Is.EqualTo(0));
            Assert.That(Enumerable.Range(0, 8).Count(n => NoueElargie.FaitUneExcursion(n, AspectDuLieu.Developpe)), Is.EqualTo(2));
            Assert.That(Enumerable.Range(0, 8).Count(n => NoueElargie.FaitUneExcursion(n, AspectDuLieu.Epanoui)), Is.EqualTo(4));
        }

        [Test, Description("la faune du bras : seulement quand il existe, et dedans")]
        public void La_faune_du_bras_reste_dans_le_bras()
        {
            Assert.That(NoueElargie.FleursDuBras(new VueDeLaNoue(Herbier: 2), 6), Is.Empty, "pas de bras (rangs 2 : Noue naturelle) : pas d'herbier du bras");
            Assert.That(NoueElargie.FleursDuBras(EPANOUIE, 6).Count, Is.EqualTo(4));
            for (var s = 0.0; s < 20; s += 0.7)
            {
                Assert.That(NoueElargie.EtincelleDuBras(2, 1, s, 0), Is.Null);
                var p = NoueElargie.EtincelleDuBras(2, 1, s, 180);
                if (p != null) Assert.That(p.X, Is.InRange(NoueElargie.BordExterieur(p.Y, 180), NoueElargie.FaceDuPilier(p.Y)));
                var l = NoueElargie.LibelluleDuBras(s, 180);
                Assert.That(l.X, Is.LessThan(NoueElargie.JOINT_DU_PILIER));
            }
        }

        [Test, Description("NoueElargie.cs est pur : pas de moteur")]
        public void NoueElargie_est_pure()
        {
            Assert.That(File.ReadAllText("Assets/IdlePond/Jeu/Scene/NoueElargie.cs"), Does.Not.Contain("using UnityEngine"));
        }
    }
}
