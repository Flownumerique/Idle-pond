using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>Étape 2 : fouiller, voyager pour apprendre, garder ou briser (plan du 2026-12-27).</summary>
    public class BoucleDesReliquesTests
    {
        static readonly Reglage BOUCLE = Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true };
        const string NOUE_1 = "cavite-noue-1", GOUR_1 = "cavite-gour-1";

        /// Toute la mare ouverte jusqu'à `creux`, chaque tribu au niveau `niveau`, riche.
        static EtatJeu Partie(int creux = 20, int niveau = 60, double mana = 1e60, params string[] sans)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, BOUCLE);
            var especes = Especes.Toutes.Where(x => x.Palier < creux && !sans.Contains(x.Assise)).ToDictionary(x => x.Id, _ => new EtatEspece(true, niveau));
            return Fouilles.Preparer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = creux, Especes = especes, ManaCourant = new Decimal(mana) },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = creux },
            });
        }

        static EtatJeu Changer(EtatJeu e, Func<BouclePermanente, BouclePermanente> f) => BoucleDesReliques.Avec(e, f(BoucleDesReliques.Acquis(e)));
        /// Zones, chemins et améliorations : rien qui change la production.
        static EtatJeu Savant(EtatJeu e) => Changer(e, b => b with { Savoirs = RegistreDesSavoirs.Tous.Where(s => s.Tribu == null).Select(s => s.Id).ToList() });
        static EtatJeu Tenir(EtatJeu e, params string[] reliques) => e with
        {
            Cycle = e.Cycle with { Reliques = reliques },
            Permanent = e.Permanent with { ReliquesTrouvees = e.Permanent.ReliquesTrouvees.Union(reliques).ToList() },
        };
        static EtatJeu Apprendre(EtatJeu e, string noeud) => e with { Permanent = e.Permanent with { NoeudsTechnique = e.Permanent.NoeudsTechnique.Append(noeud).ToList() } };
        static EtatJeu Travaille(EtatJeu e, string cavite, int rangs) { for (var i = 0; i < rangs; i++) e = Fouilles.Travailler(e, cavite); return e; }
        static CaviteAFouiller C(string id) => RegistreDesFouilles.ParId(id);
        static double Debit(EtatJeu e) => Economie.ProductionTotaleParSeconde(e).Log10();

        /* ─── Les données ────────────────────────────────────────────────────── */

        [Test]
        public void Dix_huit_cavites_reprennent_les_dix_huit_reliques_et_les_voyages_en_apportent_six()
        {
            CollectionAssert.AreEquivalent(Reliques.Toutes.Select(r => r.Id), RegistreDesFouilles.Toutes.Select(c => c.Relique));
            Assert.AreEqual(6, Reliques.DeVoyage.Count);
            Assert.AreEqual(3 + 4 + 6 + 2 * Especes.Toutes.Count, RegistreDesSavoirs.Tous.Count);
            Assert.AreEqual(7, RegistreDuCorail.Tous.Count);
            foreach (var regle in Enum.GetValues(typeof(RegleDeSavoir)).Cast<RegleDeSavoir>().Where(r => r != RegleDeSavoir.Aucune))
                Assert.AreEqual(1, RegistreDesSavoirs.Tous.Count(s => s.Regle == regle), regle.ToString());
        }

        [Test]
        public void Le_savoir_qui_ouvre_une_percee_se_gagne_dans_les_lieux_d_avant()
        {
            foreach (var savoir in RegistreDesSavoirs.Tous.Where(s => (s.OuvreVers ?? s.MeneVers) != null))
                Assert.Less(Assises.ParId(savoir.Lieu).Rang, Assises.ParId(savoir.OuvreVers ?? savoir.MeneVers).Rang, savoir.Id);
        }

        [Test]
        public void Hors_de_la_boucle_rien_n_existe()
        {
            var e = Reducteur.EtatInitial(7);
            Assert.IsNull(e.Permanent.Boucle);
            Assert.AreSame(e, BoucleDesReliques.Entrer(e));
            Assert.AreSame(e, Fouilles.Travailler(e, NOUE_1));
            Assert.AreSame(e, Voyages.Partir(e, "vairon", "noue"));
            Assert.AreSame(e, Oeuf.Nourrir(e, "corail-garder-deux"));
            Assert.IsFalse(Persistance.Serialiser(e).Contenu.ToString().Contains("boucle"));
        }

        /* ─── Fouiller ───────────────────────────────────────────────────────── */

        [Test]
        public void Les_cavites_se_decouvrent_par_le_peuple_du_lieu_puis_ses_niveaux_puis_une_relique_d_ailleurs()
        {
            Assert.IsFalse(Fouilles.Decouverte(Partie(creux: 5), C(NOUE_1)), "pas avant le Gour");
            var bas = Partie(niveau: 49);
            Assert.IsTrue(Fouilles.Decouverte(bas, C(NOUE_1)));
            Assert.IsFalse(Fouilles.Decouverte(bas, C("cavite-noue-2")));
            Assert.IsTrue(Fouilles.Decouverte(Partie(niveau: 50), C("cavite-noue-2")));
            Assert.IsFalse(Fouilles.Decouverte(Fouilles.Preparer(Tenir(bas, "relique-noue-1")), C("cavite-noue-3")));
            Assert.IsTrue(Fouilles.Decouverte(Fouilles.Preparer(Tenir(bas, "relique-gour-1")), C("cavite-noue-3")));
        }

        [Test]
        public void Sans_travaux_la_fouille_ne_commence_pas_et_cinq_rangs_au_plus()
        {
            var e = Partie();
            Assert.AreSame(e, Fouilles.Commencer(e, NOUE_1));
            e = Travaille(e, NOUE_1, 5);
            Assert.AreEqual(5, Fouilles.Rangs(e, C(NOUE_1)));
            Assert.AreSame(e, Fouilles.Travailler(e, NOUE_1));
            var pauvre = Partie(mana: 0);
            Assert.AreSame(pauvre, Fouilles.Travailler(pauvre, NOUE_1));
        }

        [Test]
        public void Le_lieu_se_tait_puis_la_relique_vaut_pour_toute_la_mare()
        {
            var e = Travaille(Partie(), NOUE_1, 1);
            var fouille = Fouilles.Commencer(e, NOUE_1);
            foreach (var t in Especes.DeLAssise("noue")) Assert.IsTrue(Economie.ProductionDeLEspece(fouille, t).Eq(0));
            Assert.AreEqual(3600, Fouilles.SecondesRestantes(fouille, C(NOUE_1), false), 1e-6);
            var fini = Reducteur.TickDetaille(fouille, 3600);
            CollectionAssert.AreEqual(new[] { NOUE_1 }, fini.Fouillees);
            CollectionAssert.Contains(fini.Etat.Cycle.Reliques, "relique-noue-1");
            Assert.AreEqual(Debit(e) + Math.Log10(1.5), Debit(fini.Etat), 1e-9);
            Assert.IsTrue(Cavites.EstOuverte(fini.Etat, RegistreDesCavites.Toutes[0]), "le passage des loches reste ouvert");
        }

        [Test]
        public void Arreter_ne_perd_rien_et_la_premiere_avancee_passe_la_renaissance()
        {
            var e = Reducteur.Tick(Fouilles.Commencer(Travaille(Partie(), NOUE_1, 1), NOUE_1), 1000);
            e = Fouilles.Arreter(e, NOUE_1);
            Assert.AreEqual(100000, Fouilles.Avancee(e, C(NOUE_1)), 1e-6);
            Assert.AreEqual(100000, Fouilles.Avancee(Renaissance.Renaitre(e), C(NOUE_1)), 1e-6);
        }

        [Test]
        public void Une_reprise_est_deux_fois_plus_courte_et_appartient_a_sa_vie()
        {
            var e = Partie() ;
            e = e with { Permanent = e.Permanent with { ReliquesTrouvees = new[] { "relique-noue-1" } } };
            e = Fouilles.Commencer(Travaille(e, NOUE_1, 1), NOUE_1);
            Assert.AreEqual(1800, Fouilles.SecondesRestantes(e, C(NOUE_1), false), 1e-6);
            e = Reducteur.Tick(e, 600);
            Assert.AreEqual(0, Fouilles.Avancee(Renaissance.Renaitre(e), C(NOUE_1)));
            Assert.AreEqual(30000, Fouilles.Avancee(Renaissance.Renaitre(Tenir(e, "relique-fosse-2")), C(NOUE_1)), 1e-6, "l'écaille de quartz en garde la moitié");
        }

        [Test]
        public void Une_fouille_a_la_fois_puis_deux_et_jamais_deux_dans_un_lieu()
        {
            var e = Travaille(Travaille(Travaille(Partie(), NOUE_1, 1), GOUR_1, 1), "cavite-noue-2", 1);
            e = Fouilles.Commencer(e, NOUE_1);
            Assert.AreEqual(Fouilles.Refus.TropDeFouilles, Fouilles.Raison(e, C(GOUR_1)));
            e = Changer(e, b => b with { Corail = new[] { "corail-garder-deux", "corail-deux-fouilles" } });
            Assert.AreEqual(Fouilles.Refus.LieuDejaFouille, Fouilles.Raison(e, C("cavite-noue-2")));
            Assert.AreEqual(2, BoucleDesReliques.DeLaVie(Fouilles.Commencer(e, GOUR_1)).Fouilles.Count);
        }

        [Test]
        public void Une_seule_tribu_fouille_deux_fois_moins_vite_et_les_autres_continuent()
        {
            var e = Travaille(Partie(), NOUE_1, 1);
            Assert.AreSame(e, Fouilles.Commencer(e, NOUE_1, "vairon"), "il faut le savoir");
            e = Fouilles.Commencer(Savant(e), NOUE_1, "vairon");
            Assert.AreEqual(7200, Fouilles.SecondesRestantes(e, BoucleDesReliques.DeLaVie(e).Fouilles[0]), 1e-6);
            Assert.IsTrue(Economie.ProductionDeLEspece(e, Especes.ParId("vairon")).Eq(0));
            Assert.IsTrue(Economie.ProductionDeLEspece(e, Especes.ParId("loche")).Gt(0));
        }

        [Test]
        public void Les_reliques_de_regle_changent_la_fouille()
        {
            var e = Fouilles.Commencer(Travaille(Travaille(Partie(), NOUE_1, 1), GOUR_1, 2), NOUE_1);
            Assert.AreEqual(1000, Fouilles.Avancee(Reducteur.Toucher(Tenir(e, "relique-noue-2"), 100).Etat, C(NOUE_1)), 1e-6, "la plume");
            Assert.AreEqual(300, Fouilles.Vitesse(Tenir(e, "relique-gour-2"), C(NOUE_1), false), 1e-9, "la dent");
            var elan = Reducteur.Tick(Tenir(e, "relique-aven-2"), 3600);
            Assert.AreEqual(0.10 * C(GOUR_1).Travail, Fouilles.Avancee(Fouilles.Commencer(elan, GOUR_1), C(GOUR_1)), 1e-3, "le verre de foudre");
        }

        [Test]
        public void Recreuser_donne_des_fragments_une_fois_par_vie()
        {
            var e = Travaille(Savant(Tenir(Partie(), "relique-noue-1")), NOUE_1, 5);
            e = Reducteur.Tick(Fouilles.Commencer(e, NOUE_1), 3600);
            Assert.AreEqual(Constantes.FRAGMENTS_EN_RECREUSANT, BoucleDesReliques.Acquis(e).Fragments);
            Assert.AreSame(e, Fouilles.Commencer(e, NOUE_1));
        }

        [Test]
        public void Les_reprises_partent_seules_dans_un_lieu_mineur_et_restent_arretees_si_le_joueur_les_arrete()
        {
            var e = Partie(creux: 40);
            e = e with { Permanent = e.Permanent with { ReliquesTrouvees = new[] { "relique-noue-1" } } };
            e = Changer(e, b => b with { Corail = RegistreDuCorail.Tous.Take(4).Select(n => n.Id).ToList() });
            Assert.Less(Fouilles.PartDuLieu(e, "noue"), Constantes.PART_POUR_REPRENDRE_SEUL);
            e = Reducteur.Tick(Travaille(e, NOUE_1, 1), 1);
            Assert.IsNotNull(Fouilles.EnCours(e, NOUE_1));
            Assert.AreEqual(0, Fouilles.FouillesMenees(e));
            e = Reducteur.Tick(Fouilles.Arreter(e, NOUE_1), 1);
            Assert.IsNull(Fouilles.EnCours(e, NOUE_1));
        }

        [Test]
        public void Les_trois_habitudes_ont_un_effet_dans_la_boucle()
        {
            var e = Apprendre(Travaille(Travaille(Partie(), NOUE_1, 1), GOUR_1, 1), BoucleDesReliques.RENTRER_A_L_HEURE);
            e = Reducteur.Tick(Fouilles.ChoisirLaSuivante(Fouilles.Commencer(e, NOUE_1), GOUR_1), 3600);
            Assert.IsNotNull(Fouilles.EnCours(e, GOUR_1), "la suivante commence seule");
            var nee = Renaissance.Renaitre(Apprendre(e, BoucleDesReliques.CE_QUI_RESTE));
            Assert.AreEqual(1, Fouilles.Rangs(nee, C(NOUE_1)), "un rang de travaux");
            nee = Renaissance.Renaitre(Apprendre(e, BoucleDesReliques.COQUILLE_EPAISSE));
            Assert.IsTrue(nee.Cycle.Especes.ContainsKey("vairon"), "la première tribu est déjà là");
            Assert.IsTrue(Economie.CoutDeDeblocage(nee, Especes.ParId("loche")).Eq(0));
        }

        /* ─── Voyager ────────────────────────────────────────────────────────── */

        [Test]
        public void Le_premier_voyage_rapporte_la_relique_et_du_savoir_le_suivant_du_savoir()
        {
            var e = Voyages.Partir(Partie(creux: 30), "epinoche", "gour");
            var un = Reducteur.TickDetaille(e, 1500);
            Assert.AreEqual("relique-gour-voyage", un.Retours.Single().Relique);
            Assert.AreEqual(2, BoucleDesReliques.Acquis(un.Etat).Savoir);
            var deux = Reducteur.TickDetaille(Voyages.Partir(un.Etat, "epinoche", "gour"), 1500);
            Assert.IsNull(deux.Retours.Single().Relique);
            Assert.AreEqual(4, BoucleDesReliques.Acquis(deux.Etat).Savoir);
        }

        [Test]
        public void Un_voyage_passe_la_renaissance_sans_son_mana()
        {
            var e = Renaissance.Renaitre(Reducteur.Tick(Voyages.Partir(Partie(creux: 30), "epinoche", "gour"), 700));
            Assert.IsFalse(Expeditions.EnVoyage(e, "epinoche"));
            var r = Reducteur.TickDetaille(e, 100).Retours.Single();
            Assert.IsTrue(r.Mana.Eq(0));
            Assert.AreEqual(2, r.Savoir);
            Assert.AreEqual("relique-gour-voyage", r.Relique);
        }

        [Test]
        public void Fouille_et_voyage_ne_se_melangent_pas()
        {
            var e = Fouilles.Commencer(Travaille(Partie(creux: 30), NOUE_1, 1), NOUE_1);
            Assert.AreSame(e, Voyages.Partir(e, "vairon", "noue"), "une tribu d'un lieu fouillé reste");
            var gour = Especes.DeLAssise("gour")[0].Id;
            Assert.AreSame(e, Voyages.Partir(e, gour, "noue"), "personne ne va dans un lieu fouillé");
            var parti = Voyages.Partir(Travaille(Partie(creux: 30), NOUE_1, 1), "vairon", "noue");
            Assert.AreEqual(Fouilles.Refus.TribuEnVoyage, Fouilles.Raison(parti, C(NOUE_1)));
        }

        [Test]
        public void Traverser_et_deux_voyages_demandent_leur_savoir()
        {
            var e = Partie(creux: 30);
            Assert.AreSame(e, Voyages.Partir(e, "epinoche", "gour", traverse: true));
            var traversee = Reducteur.TickDetaille(Voyages.Partir(Savant(e), "epinoche", "gour", traverse: true), 2400).Retours.Single();
            Assert.AreEqual(3, traversee.Savoir);
            var un = Voyages.Partir(e, "epinoche", "gour");
            Assert.AreSame(un, Voyages.Partir(un, "vairon", "noue"));
            Assert.AreEqual(2, Voyages.EnCours(Voyages.Partir(Savant(un), "vairon", "noue")).Count);
        }

        [Test]
        public void Le_savoir_se_depense_dans_l_ordre_qu_on_veut_et_chaque_achat_se_paie_une_fois()
        {
            var e = Changer(Partie(), b => b with { Savoir = 5, LieuxVisites = new[] { "gour" } });
            var su = Voyages.Apprendre(e, "savoir-gour-fil");
            Assert.AreEqual(0, BoucleDesReliques.Acquis(su).Savoir);
            Assert.AreEqual(Debit(e), Debit(su), 1e-12, "une règle ne multiplie rien");
            Assert.AreSame(su, Voyages.Apprendre(su, "savoir-gour-fil"));
            Assert.AreSame(su, Voyages.Apprendre(su, "savoir-noue-froid"), "pas assez de savoir");
            Assert.AreSame(e, Voyages.Apprendre(e, "savoir-chemin-fosse"), "personne n'est allé dans l'Aven");
        }

        [Test]
        public void Une_tribu_evolue_au_niveau_demande_et_le_reste_dans_la_vie_suivante()
        {
            var jeune = Changer(Partie(niveau: 49), b => b with { Savoir = 9, LieuxVisites = new[] { "noue" } });
            Assert.AreSame(jeune, Voyages.Apprendre(jeune, "savoir-stade-3-vairon"), "niveau 50");
            var e = Changer(Partie(niveau: 100), b => b with { Savoir = 9, LieuxVisites = new[] { "noue" } });
            Assert.AreSame(e, Voyages.Apprendre(e, "savoir-stade-4-vairon"), "le III d'abord");
            var vairon = Especes.ParId("vairon");
            var trois = Voyages.Apprendre(e, "savoir-stade-3-vairon");
            Assert.AreEqual(3, Economie.ProductionDeLEspece(trois, vairon).Div(Economie.ProductionDeLEspece(e, vairon)).ToNumber(), 1e-9);
            Assert.AreEqual(1, Economie.ProductionDeLEspece(trois, Especes.ParId("loche")).Div(Economie.ProductionDeLEspece(e, Especes.ParId("loche"))).ToNumber(), 1e-9);
            var quatre = Voyages.Apprendre(trois, "savoir-stade-4-vairon");
            Assert.AreEqual(Debit(trois) + Math.Log10(1.6), Debit(quatre), 1e-9);
            Assert.AreEqual(6, BoucleDesReliques.Acquis(quatre).Savoir);
            Assert.AreEqual(4, BoucleDesReliques.StadeAchete(Renaissance.Renaitre(quatre), "vairon"));
        }

        [Test]
        public void Une_expedition_vers_l_Aven_demande_son_chemin()
        {
            var e = Partie(creux: 30);
            var aven = Especes.DeLAssise("aven").First(x => x.Palier < 24);
            Assert.AreEqual(Voyages.Refus.SansChemin, Voyages.Raison(e, aven, Assises.ParId("aven"), ButDeVoyage.Apprendre, false));
            Assert.AreSame(e, Voyages.Partir(e, aven.Id, "aven"));
            Assert.IsNotNull(Voyages.Partir(Savant(e), aven.Id, "aven").Cycle.Expedition);
        }

        [Test]
        public void Une_percee_neuve_demande_deux_cavites_et_son_savoir_une_percee_deja_faite_ne_demande_rien()
        {
            var fosse = Assises.ParId("fosse").IndexPremierPalier;
            var e = Partie(creux: fosse);
            Assert.AreEqual(2, BoucleDesReliques.CavitesManquantes(e));
            Assert.AreEqual("savoir-noue-froid", BoucleDesReliques.SavoirManquant(e).Id);
            Assert.AreSame(e, Reducteur.Creuser(e));
            var ouvert = Savant(Tenir(e, "relique-aven-1", "relique-aven-2"));
            Assert.AreEqual(fosse + 1, Reducteur.Creuser(ouvert).Cycle.PaliersOuverts);
            var dejaFait = e with { Permanent = e.Permanent with { ProfondeurMaxAtteinte = fosse + 1 } };
            Assert.IsTrue(Economie.PerceeOuverte(dejaFait));
        }

        /* ─── Garder ou briser ───────────────────────────────────────────────── */

        [Test]
        public void Garder_eveille_deux_fois_au_plus_et_briser_paie_la_prime_une_seule_fois()
        {
            var e = Tenir(Partie(), "relique-noue-1", "relique-gour-exploit");
            for (var vie = 0; vie < 4; vie++) e = Renaissance.Renaitre(e, new[] { "relique-gour-exploit" });
            Assert.AreEqual(2, BoucleDesReliques.Eveil(e, "relique-gour-exploit"));
            Assert.AreEqual(3, BoucleDesReliques.Acquis(e).Fragments, "le galet : 1 fragment, prime de trois");
            e = Renaissance.Renaitre(Tenir(e, "relique-noue-1"), new string[0]);
            Assert.AreEqual(4, BoucleDesReliques.Acquis(e).Fragments);
        }

        [Test]
        public void Des_vies_vides_ne_rapportent_ni_fragment_ni_souffle()
        {
            var e = Renaissance.Renaitre(Savant(Tenir(Partie(), "relique-noue-1")));
            var souffle = e.Permanent.Souffle;
            for (var i = 0; i < 20; i++) e = Renaissance.Renaitre(Reducteur.Tick(e, 60));
            Assert.AreEqual(0, BoucleDesReliques.Acquis(e).Fragments);
            Assert.IsTrue(e.Permanent.Souffle.Eq(souffle));
        }

        [Test]
        public void La_garde_proposee_prend_les_plus_fortes_et_s_applique_sans_choix()
        {
            var e = Tenir(Partie(), "relique-noue-2", "relique-noue-1", "relique-gour-exploit");
            CollectionAssert.AreEqual(new[] { "relique-gour-exploit" }, Oeuf.GardeProposee(e));
            CollectionAssert.AreEqual(new[] { "relique-gour-exploit" }, Renaissance.Renaitre(e).Cycle.Reliques);
        }

        [Test]
        public void Une_relique_dans_la_glace_dort_une_vie_puis_revient_sans_prendre_de_place()
        {
            var e = Tenir(Savant(Partie()), "relique-noue-1", "relique-gour-1");
            e = Changer(e, b => b with { Eveils = new Dictionary<string, int> { ["relique-gour-1"] = 1 } });
            e = Renaissance.Renaitre(e, new ChoixDansLOeuf(new[] { "relique-noue-1" }, DansLaGlace: "relique-gour-1"));
            CollectionAssert.AreEqual(new[] { "relique-noue-1" }, e.Cycle.Reliques);
            Assert.AreEqual(0, BoucleDesReliques.Acquis(e).Fragments);
            e = Renaissance.Renaitre(e, new[] { "relique-noue-1" });
            CollectionAssert.AreEquivalent(new[] { "relique-noue-1", "relique-gour-1" }, e.Cycle.Reliques);
            Assert.AreEqual(1, BoucleDesReliques.Eveil(e, "relique-gour-1"));
        }

        [Test]
        public void Fondre_ajoute_un_eveil_au_dela_de_la_limite_sans_fragments()
        {
            var e = Changer(Tenir(Savant(Partie()), "relique-noue-1", "relique-gour-1"), b => b with { Eveils = new Dictionary<string, int> { ["relique-noue-1"] = 2 } });
            var apres = Renaissance.Renaitre(e, new ChoixDansLOeuf(new[] { "relique-noue-1" }, Fondue: "relique-gour-1", Forge: "relique-noue-1"));
            Assert.AreEqual(3, BoucleDesReliques.Eveil(apres, "relique-noue-1"));
            Assert.AreEqual(0, BoucleDesReliques.Acquis(apres).Fragments);
            Assert.AreEqual(0, BoucleDesReliques.Eveil(Renaissance.Renaitre(apres, new string[0]), "relique-noue-1"), "brisée, elle perd tout");
        }

        [Test]
        public void Le_corail_se_nourrit_dans_l_ordre_et_ouvre_des_places()
        {
            var e = Changer(Partie(), b => b with { Fragments = 10 });
            Assert.AreSame(e, Oeuf.Nourrir(e, "corail-deux-fouilles"));
            e = Oeuf.Nourrir(e, "corail-garder-deux");
            Assert.AreEqual(2, Renaissance.ReliquesGardables(e));
            Assert.AreEqual(6, BoucleDesReliques.Acquis(e).Fragments);
        }

        [Test]
        public void L_exploit_d_un_lieu_donne_des_fragments_une_seule_fois()
        {
            var e = Reducteur.Tick(Reducteur.Tick(Partie(creux: 6, niveau: 100), 1), 1);
            Assert.AreEqual(Constantes.FRAGMENTS_D_UN_EXPLOIT, BoucleDesReliques.Acquis(e).Fragments);
        }

        /* ─── Le pas et la sauvegarde ────────────────────────────────────────── */

        [TestCase(false), TestCase(true)]
        public void Huit_heures_d_un_coup_ou_minute_par_minute(bool absent)
        {
            var e = Changer(Partie(creux: 30, mana: 1e40), b => b with { Corail = RegistreDuCorail.Tous.Take(4).Select(n => n.Id).ToList() });
            e = Apprendre(Savant(e), BoucleDesReliques.RENTRER_A_L_HEURE);
            foreach (var c in new[] { NOUE_1, GOUR_1, "cavite-noue-2" }) e = Travaille(e, c, 1);
            e = Fouilles.ChoisirLaSuivante(Fouilles.Commencer(Fouilles.Commencer(e, NOUE_1), GOUR_1), "cavite-noue-2");
            var aven = Especes.DeLAssise("aven").First(x => x.Palier < 24).Id;
            e = Voyages.Partir(e, aven, "aven");
            Assert.AreEqual(1, Voyages.EnCours(e).Count);
            var unPas = Reducteur.TickDetaille(e, 28800, absent);
            var pas = e; var fouillees = new List<string>();
            for (var i = 0; i < 480; i++) { var r = Reducteur.TickDetaille(pas, 60, absent, i * 60); pas = r.Etat; fouillees.AddRange(r.Fouillees); }
            CollectionAssert.AreEqual(unPas.Fouillees, fouillees);
            Assert.AreEqual(3, fouillees.Count);
            CollectionAssert.AreEqual(unPas.Etat.Cycle.Reliques, pas.Cycle.Reliques);
            Assert.AreEqual(1, unPas.Etat.Cycle.ManaCourant.Div(pas.Cycle.ManaCourant).ToNumber(), 1e-9);
            Assert.AreEqual(BoucleDesReliques.Acquis(unPas.Etat).Savoir, BoucleDesReliques.Acquis(pas).Savoir);
        }

        [Test]
        public void La_boucle_se_sauve_et_se_relit_a_l_identique()
        {
            var e = Changer(Savant(Tenir(Partie(creux: 30), "relique-noue-1", "relique-gour-voyage")), b => b with
            {
                Fragments = 7, Savoir = 3, DansLaGlace = "relique-aven-1", Brisees = new[] { "relique-noue-3" , "relique-noue-1" }.Where(r => Reliques.ParId(r) != null).ToList(),
                Eveils = new Dictionary<string, int> { ["relique-noue-1"] = 2 }, Fondues = new Dictionary<string, int> { ["relique-noue-1"] = 1 },
                Corail = new[] { "corail-garder-deux", "corail-deux-fouilles" }, LieuxVisites = new[] { "gour" }, ExploitsPayes = new[] { "noue" },
            });
            e = Fouilles.Commencer(Travaille(e, "cavite-noue-2", 2), "cavite-noue-2", "vairon");
            e = Voyages.Partir(Voyages.Partir(e, "epinoche", "gour", traverse: false), Especes.DeLAssise("aven")[0].Id, "aven");
            e = Reducteur.Tick(e, 90);
            var save = Persistance.Serialiser(e);
            var relu = Persistance.Deserialiser(save, Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE));
            Assert.AreEqual(save.Contenu.ToString(), Persistance.Serialiser(relu).Contenu.ToString());
            Assert.AreEqual(e.Cycle.Expedition, relu.Cycle.Expedition);
            Assert.IsNotNull(relu.Cycle.Boucle.Fouilles.Single().Tribu);
        }

        /// Le 2026-12-28 : une fouille menée par tout le lieu, sans tribu désignée, rendait la partie illisible.
        [Test]
        public void Une_fouille_sans_tribu_designee_se_relit()
        {
            var e = Fouilles.Commencer(Travaille(Partie(), NOUE_1, 1), NOUE_1);
            Assert.IsNull(e.Cycle.Boucle.Fouilles.Single().Tribu);
            var relu = Persistance.Deserialiser(Persistance.Serialiser(e), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE));
            Assert.AreEqual(NOUE_1, relu.Cycle.Boucle.Fouilles.Single().Cavite);
        }

        [Test]
        public void Une_ancienne_partie_entre_une_seule_fois_et_ne_perd_rien()
        {
            var vieille = Reducteur.EtatInitial(1);
            vieille = vieille with
            {
                Cycle = vieille.Cycle with { PaliersOuverts = 40, Reliques = new[] { "relique-noue-2" } },
                Permanent = vieille.Permanent with
                {
                    ProfondeurMaxAtteinte = 40, ReliquesTrouvees = new[] { "relique-noue-2", "relique-aven-1" }, Souffle = new Decimal(5),
                    AmeliorationsDeRenaissance = new Dictionary<string, int> { [AmeliorationsDeRenaissance.RELIQUES_ID] = 2 },
                },
            };
            var depart = Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE);
            var e = Persistance.Deserialiser(Persistance.Serialiser(vieille), depart);
            Assert.AreEqual(5 + 50 + 300, e.Permanent.Souffle.ToNumber(), 1e-9, "deux rangs rendus");
            Assert.IsTrue(Fouilles.Connue(e, C("cavite-aven-1")));
            Assert.That(BoucleDesReliques.Acquis(e).Savoirs, Does.Contain("savoir-noue-froid").And.Contain("savoir-stade-4-vairon"));
            var encore = Persistance.Deserialiser(Persistance.Serialiser(e), depart);
            Assert.AreEqual(355, encore.Permanent.Souffle.ToNumber(), 1e-9);
        }

        [Test]
        public void Le_detail_de_captation_dit_vrai_dans_la_boucle()
        {
            var e = Changer(Savant(Tenir(Partie(), "relique-noue-1", "relique-gour-voyage")), b => b with { Savoirs = b.Savoirs.Concat(new[] { "savoir-stade-3-vairon", "savoir-stade-3-loche", "savoir-stade-4-loche" }).ToList(), Corail = RegistreDuCorail.Tous.Take(5).Select(n => n.Id).ToList() });
            e = Fouilles.Commencer(Travaille(e, "cavite-noue-2", 1), "cavite-noue-2");
            foreach (var t in new[] { "vairon", "epinoche" }.Select(Especes.ParId))
            {
                var produit = Economie.DetailDeCaptation(e, t).Aggregate(new Decimal(1), (p, l) => p.Mul(l.Valeur));
                Assert.AreEqual(1, produit.Div(Economie.ProductionDeLEspece(e, t)).ToNumber(), 1e-9, t.Id);
            }
            var toucher = Economie.DetailDuToucher(e).Aggregate(new Decimal(1), (p, l) => p.Mul(l.Valeur));
            Assert.AreEqual(1, toucher.Div(Economie.ValeurDuToucher(e)).ToNumber(), 1e-9);
        }
    }
}
