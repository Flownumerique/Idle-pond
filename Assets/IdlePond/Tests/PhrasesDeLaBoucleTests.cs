using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>Ce que les écrans de la boucle des reliques disent (étape 2, 2026-12-27). Sans moteur.</summary>
    public class PhrasesDeLaBoucleTests
    {
        static EtatJeu Partie(int creux, double mana = 1e60, int niveau = 60)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true });
            return Fouilles.Preparer(e with
            {
                Cycle = e.Cycle with
                {
                    PaliersOuverts = creux, ManaCourant = new Decimal(mana),
                    Especes = Especes.Toutes.Where(x => x.Palier < creux).ToDictionary(x => x.Id, _ => new EtatEspece(true, niveau)),
                },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = creux },
            });
        }

        static EtatJeu Changer(EtatJeu e, Func<BouclePermanente, BouclePermanente> f) => BoucleDesReliques.Avec(e, f(BoucleDesReliques.Acquis(e)));
        static EtatJeu Tenir(EtatJeu e, params string[] r) => e with { Cycle = e.Cycle with { Reliques = r }, Permanent = e.Permanent with { ReliquesTrouvees = r } };
        static CaviteAFouiller Noue1 => RegistreDesFouilles.ParId("cavite-noue-1");

        /// Une phrase finie : pas de trou, pas de vide, pas d'espace double.
        static void Propre(string phrase, string ou)
        {
            if (phrase == null) return;
            Assert.IsNotEmpty(phrase.Trim(), ou);
            StringAssert.DoesNotContain("{", phrase, ou);
            StringAssert.DoesNotContain("  ", phrase, ou);
            TestContext.WriteLine(ou + " : " + phrase);
        }

        [Test]
        public void Hors_de_la_boucle_aucun_ecran_n_en_parle()
        {
            var e = Reducteur.EtatInitial(7);
            Assert.IsNull(PhrasesDeLaBoucle.Mur(e));
            Assert.IsNull(PhrasesDeLaBoucle.Lire(e, Noue1));
            Assert.IsFalse(PhrasesDeLaBoucle.SavoirsVisibles(e));
            Assert.IsFalse(PhrasesDeLaBoucle.CorailVisible(e));
        }

        [Test]
        public void Une_cavite_dit_ses_travaux_puis_sa_fouille_puis_ce_qu_elle_a_rendu()
        {
            var e = Partie(20);
            var fermee = PhrasesDeLaBoucle.Lire(e, Noue1);
            Assert.IsTrue(fermee.TravauxOuverts);
            Assert.IsNotNull(fermee.Refus, "sans travaux, le bouton dit pourquoi il attend");
            e = Fouilles.Travailler(e, Noue1.Id);
            var prete = PhrasesDeLaBoucle.Lire(e, Noue1);
            Assert.IsNull(prete.Refus);
            Assert.IsNotNull(prete.Cout);
            e = Fouilles.Commencer(e, Noue1.Id);
            Assert.IsTrue(PhrasesDeLaBoucle.Lire(e, Noue1).EnCours);
            var finie = Reducteur.TickDetaille(e, 3600);
            Assert.IsNull(PhrasesDeLaBoucle.Lire(finie.Etat, Noue1).Geste, "vide");
            Propre(PhrasesDeLaBoucle.FouilleFinie(Noue1.Id), "fouille finie");
            Propre(PhrasesDeLaBoucle.FouilleFinie(Noue1.Id + "|recreusee"), "recreusee");
            foreach (var c in new[] { fermee, prete })
                foreach (var phrase in new[] { c.Nom, c.Etat, c.Indice, c.Garde, c.Cout, c.Temps, c.Travaux, c.Geste, c.Refus }) Propre(phrase, "cavite");
        }

        [Test]
        public void Chaque_mur_dit_ce_qui_manque_et_l_objectif_y_mene_avant_la_renaissance()
        {
            var vus = new List<string>();
            foreach (var percee in Enumerable.Range(1, Constantes.NOMBRE_DE_PALIERS - 1).Where(Economie.EstUnePercee))
            {
                var e = Partie(percee);
                var mur = PhrasesDeLaBoucle.Mur(e);
                if (mur == null) continue;
                Propre(mur, "creux " + percee);
                vus.Add(mur);
                Assert.AreEqual(GenreDObjectif.Fouiller, Objectifs.Choisir(e, false).Genre, "creux " + percee);
                // Les cavités fouillées, il reste le savoir.
                var tenues = Changer(Tenir(e, RegistreDesFouilles.Toutes.Select(c => c.Relique).ToArray()),
                    b => b);
                if (PhrasesDeLaBoucle.Mur(tenues) is string savoir)
                {
                    Propre(savoir, "creux " + percee + ", savoir");
                    Assert.AreEqual(GenreDObjectif.Apprendre, Objectifs.Choisir(tenues, false).Genre);
                }
            }
            Assert.IsNotEmpty(vus);
        }

        [Test]
        public void Chaque_annonce_nomme_son_lieu_ou_sa_cavite()
        {
            foreach (var c in RegistreDesFouilles.Toutes)
            {
                Propre(PhrasesDeLaBoucle.CaviteDecouverte(c.Id), c.Id);
                Propre(PhrasesDeLaBoucle.FouilleFinie(c.Id), c.Id);
            }
            foreach (var a in Assises.Toutes) Propre(PhrasesDeLaBoucle.PeupleAuComplet(a.Id), a.Id);
            Assert.IsTrue(PhrasesDeLaBoucle.EstDeLaBoucle("relique-gour-voyage", 0));
            Assert.IsFalse(PhrasesDeLaBoucle.EstDeLaBoucle("relique-gour-1", 0));
            Propre(PhrasesDeLaBoucle.Retour("vairon", "noue", "relique-noue-voyage", 1, new Decimal(12)), "retour");
        }

        [Test]
        public void Un_depart_dit_ce_que_la_tribu_rapportera_et_pourquoi_elle_attend()
        {
            var e = Partie(30);
            var total = 0;
            foreach (var espece in Especes.Toutes.Where(x => x.Palier < 30))
                foreach (var depart in PhrasesDeLaBoucle.Departs(e, espece))
                {
                    total++;
                    Propre(depart.Libelle, espece.Id);
                    Propre(depart.Rapportera, espece.Id);
                    var parti = Voyages.Partir(e, espece.Id, depart.Lieu.Id, depart.But, depart.Traverse);
                    Assert.AreEqual(depart.Refus == null, !ReferenceEquals(parti, e), "le bouton dit ce que fait le noyau");
                }
            Assert.Greater(total, 0);
            var premier = Especes.Toutes.First(x => PhrasesDeLaBoucle.Departs(e, x).Any(d => d.Refus == null));
            var lieu = PhrasesDeLaBoucle.Departs(e, premier).First(d => d.Refus == null).Lieu;
            var enRoute = Voyages.Partir(e, premier.Id, lieu.Id);
            var autre = Especes.Toutes.First(x => x != premier && PhrasesDeLaBoucle.Departs(enRoute, x).Count > 0);
            Assert.IsTrue(PhrasesDeLaBoucle.Departs(enRoute, autre).All(d => d.Refus != null));
        }

        [Test]
        public void Le_corail_montre_le_prochain_et_les_savoirs_tout_ce_qui_se_prend()
        {
            var e = Changer(Partie(20), b => b with { Savoir = 4, Fragments = 99, LieuxVisites = new[] { "noue" } });
            Assert.IsTrue(PhrasesDeLaBoucle.SavoirsVisibles(e));
            Assert.IsTrue(PhrasesDeLaBoucle.CorailVisible(e));
            void Relire()
            {
                foreach (var s in PhrasesDeLaBoucle.Savoirs(e).Concat(PhrasesDeLaBoucle.Corail(e)))
                {
                    foreach (var phrase in new[] { s.Nom, s.Effet, s.Etat, s.Prix, s.Manque, s.Groupe, s.Verbe }) Propre(phrase, s.Id);
                    if (s.Prix != null) Assert.AreEqual(s.Manque == null, s.Payable, s.Id + " : payable, ou dit pourquoi pas");
                }
                Propre(PhrasesDeLaBoucle.SuiteDesSavoirs(e), "suite");
            }
            Relire();
            var groupes = PhrasesDeLaBoucle.Savoirs(e).Select(s => s.Groupe).ToList();
            CollectionAssert.AreEqual(groupes.Distinct().SelectMany(g => groupes.Where(x => x == g)), groupes, "chaque titre une seule fois");
            Assert.AreEqual("corail-garder-deux", PhrasesDeLaBoucle.Corail(e).Single(c => c.Payable).Id);
            Assert.That(PhrasesDeLaBoucle.Savoirs(e).Count(s => s.Payable), Is.GreaterThan(1), "on choisit");
            e = Voyages.Apprendre(e, "savoir-stade-3-vairon");
            Assert.That(PhrasesDeLaBoucle.Savoirs(e).Where(s => s.Prix != null).Select(s => s.Id),
                Does.Contain("savoir-stade-4-vairon").And.No.Member("savoir-stade-3-vairon"));
            foreach (var pied in new[] { "corail-garder-deux", "corail-deux-fouilles", "corail-garder-trois" }) e = CorailNourri.Nourrir(e, pied);
            Relire();
            Assert.That(PhrasesDeLaBoucle.Corail(e).Count(c => c.Payable), Is.GreaterThan(3), "on choisit sa branche");
            e = Changer(e, b => b with { Corail = RegistreDuCorail.Finis.Select(n => n.Id).ToList(), Noyaux = new Dictionary<string, int> { ["corail-noyau-mare"] = 2 } });
            Assert.That(PhrasesDeLaBoucle.Corail(e).Single(c => c.Id == "corail-noyau-mare").Nom, Does.EndWith("niveau 2"));
            Relire();
        }

        [Test]
        public void L_oeuf_montre_les_deux_issues_et_le_compte_est_celui_du_noyau()
        {
            var e = Tenir(Partie(20), "relique-noue-1", "relique-gour-1", "relique-noue-voyage");
            foreach (var r in e.Cycle.Reliques)
            {
                var (gardee, brisee) = PhrasesDeLaBoucle.Issues(e, r);
                Propre(gardee, r);
                Propre(brisee, r);
                foreach (var ligne in PhrasesDeLaBoucle.FicheDeRelique(e, r)) Propre(ligne, r);
            }
            var choix = Oeuf.Retenu(e, null);
            var attendu = Oeuf.Brisees(e, choix).Sum(r => Oeuf.FragmentsDe(e, r));
            StringAssert.Contains(attendu.ToString(), PhrasesDeLaBoucle.BilanDuChoix(e, choix));
            Propre(PhrasesDeLaBoucle.BilanDuChoix(e, new ChoixDansLOeuf(new string[0])), "rien gardé");
            Assert.AreEqual(attendu, BoucleDesReliques.Acquis(IdlePond.Noyau.Renaissance.Renaitre(e, choix)).Fragments);
        }
    }
}
