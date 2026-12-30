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
    /// <summary>Le corail refait (2026-12-30) : un arbre, des branches qu'on choisit, des noyaux sans fin.</summary>
    public class CorailTests
    {
        static readonly Reglage BOUCLE = Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true };

        static EtatJeu Partie(int fragments = 0, int creux = 20, params string[] nourris)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, BOUCLE);
            e = Fouilles.Preparer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = creux, ManaCourant = new Decimal(1e60), Especes = Especes.Toutes.Where(x => x.Palier < creux).ToDictionary(x => x.Id, _ => new EtatEspece(true, 60)) },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = creux },
            });
            return Changer(e, b => b with { Fragments = fragments, Corail = nourris.Select(n => "corail-" + n).ToList() });
        }
        static EtatJeu Changer(EtatJeu e, Func<BouclePermanente, BouclePermanente> f) => BoucleDesReliques.Avec(e, f(BoucleDesReliques.Acquis(e)));
        static EtatJeu Avec(EtatJeu e, params string[] nourris) => Changer(e, b => b with { Corail = b.Corail.Concat(nourris.Select(n => "corail-" + n)).ToList() });
        static EtatJeu Noyau(EtatJeu e, string id, int niveau) => Changer(e, b => b with { Noyaux = new Dictionary<string, int> { ["corail-" + id] = niveau } });
        static EtatJeu Tenir(EtatJeu e, params string[] reliques) => e with { Cycle = e.Cycle with { Reliques = reliques.Select(r => "relique-" + r).ToList() } };
        static double Mana(EtatJeu e) => Economie.ProductionTotaleParSeconde(e).ToNumber();
        static double Rapport(Decimal a, Decimal b) => a.Div(b).ToNumber();

        [Test]
        public void L_arbre_se_tient()
        {
            Assert.AreEqual(RegistreDuCorail.Tous.Count, RegistreDuCorail.Tous.Select(n => n.Id).Distinct().Count());
            foreach (var n in RegistreDuCorail.Tous)
            {
                var avant = RegistreDuCorail.ParId(n.Apres);
                if (avant == null) { Assert.AreEqual("corail-garder-deux", n.Id); continue; }
                Assert.IsFalse(avant.SansFin, n.Id + " : rien ne pousse après un noyau");
                Assert.That(avant.Branche, Is.EqualTo(n.Branche).Or.EqualTo(BrancheDeCorail.Pied), n.Id);
                Assert.Greater(n.Valeur, 0, n.Id);
            }
            foreach (var b in Enum.GetValues(typeof(BrancheDeCorail)).Cast<BrancheDeCorail>().Where(b => b != BrancheDeCorail.Pied))
                Assert.That(RegistreDuCorail.Noyaux.Count(n => n.Branche == b), Is.GreaterThan(0), b + " a son noyau");
            foreach (EffetDeCorail effet in Enum.GetValues(typeof(EffetDeCorail)))
                Assert.That(RegistreDuCorail.Tous.Any(n => n.Effet == effet), effet.ToString());
        }

        [Test]
        public void Un_noeud_s_ouvre_apres_celui_d_avant_et_se_paie_une_fois()
        {
            var e = Partie(30);
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-deux-fouilles"));
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-paires"), "le pied d'abord");
            e = CorailNourri.Nourrir(e, "corail-garder-deux");
            Assert.AreEqual(2, Renaissance.ReliquesGardables(e));
            Assert.AreEqual(26, BoucleDesReliques.Acquis(e).Fragments);
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-garder-deux"));
            e = Changer(CorailNourri.Nourrir(CorailNourri.Nourrir(e, "corail-deux-fouilles"), "corail-garder-trois"), b => b with { Fragments = 99 });
            Assert.AreEqual(3, Renaissance.ReliquesGardables(e));
            // Deux branches s'offrent en même temps.
            Assert.AreNotSame(e, CorailNourri.Nourrir(e, "corail-paires"));
            Assert.AreNotSame(e, CorailNourri.Nourrir(e, "corail-arrivee-10"));
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-noyau-mare"));
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-inconnu"));
        }

        [Test]
        public void Un_noyau_se_nourrit_sans_fin_et_coute_toujours_plus()
        {
            var e = Partie(int.MaxValue, 20, "garder-deux", "arrivee-10");
            var noyau = RegistreDuCorail.ParId("corail-noyau-mare");
            var mana = Mana(e);
            for (var i = 1; i <= 40; i++)
            {
                var prix = CorailNourri.Prix(e, noyau);
                e = CorailNourri.Nourrir(e, noyau.Id);
                Assert.AreEqual(i, CorailNourri.Niveau(e, noyau));
                Assert.Greater(CorailNourri.Prix(e, noyau), prix);
            }
            Assert.AreEqual(1, Mana(e) / mana / Math.Pow(1 + noyau.Valeur, 40), 1e-9);
            Assert.AreEqual(int.MaxValue, CorailNourri.Prix(Noyau(e, "noyau-mare", 5000), noyau), "le prix ne déborde pas");
        }

        [Test]
        public void Les_voyages_et_le_royaume_s_ouvrent_quand_on_les_decouvre()
        {
            var e = Partie(999, 20, "garder-deux", "deux-fouilles", "garder-trois");
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-voyages-courts"));
            var allee = Changer(e, b => b with { LieuxVisites = new[] { "noue" } });
            Assert.AreNotSame(allee, CorailNourri.Nourrir(allee, "corail-voyages-courts"));
            Assert.AreSame(e, CorailNourri.Nourrir(e, "corail-ouvrages-legers"));
            var pierre = e with { Permanent = e.Permanent with { ProfondeurMaxAtteinte = Constantes.NOMBRE_DE_PALIERS } };
            Assert.AreNotSame(pierre, CorailNourri.Nourrir(pierre, "corail-ouvrages-legers"));
        }

        [Test]
        public void Une_relique_profonde_rend_plus_de_fragments_et_l_oeuf_en_ajoute()
        {
            var e = Changer(Partie(), b => b with { Brisees = Reliques.Toutes.Select(r => r.Id).ToList() });
            var parLieu = Assises.Toutes.Select(a => Oeuf.FragmentsDe(e, RegistreDesFouilles.DuLieu(a.Id).Last().Relique)).ToList();
            var derniere = RegistreDesFouilles.DuLieu("saumure").Last().Relique;
            CollectionAssert.IsOrdered(parLieu);
            Assert.Greater(parLieu.Last(), 9 * parLieu.First());
            Assert.AreEqual(Math.Ceiling(parLieu.Last() * 1.5), Oeuf.FragmentsDe(Avec(e, "brisure"), derniere));
            Assert.AreEqual(parLieu.Last() * 2, Oeuf.FragmentsDe(Noyau(Avec(e, "garder-deux"), "noyau-fragments", 10), derniere));
            Assert.AreEqual(5, Oeuf.FragmentsDe(Avec(Partie(), "premieres-brisures"), "relique-noue-1"));
        }

        [Test]
        public void Les_reliques_font_plus()
        {
            var e = Tenir(Partie(), "noue-1", "noue-2", "noue-exploit");
            Assert.AreEqual(Constantes.FORCE_D_UNE_PAIRE, Mana(Avec(e, "paires")) / Mana(e), 1e-9);
            Assert.AreEqual(Constantes.FORCE_D_UNE_PAIRE * Constantes.FORCE_D_UN_TRIO, Mana(Avec(e, "paires", "trios")) / Mana(e), 1e-9);
            Assert.AreEqual(1 + RegistreDuCorail.ParId("corail-noyau-reliques").Valeur * 5 * 3, Mana(Noyau(Avec(e, "garder-deux"), "noyau-reliques", 5)) / Mana(Avec(e, "garder-deux")), 1e-9);
            var eveillee = Changer(e, b => b with { Eveils = new Dictionary<string, int> { ["relique-noue-1"] = 3 } });
            Assert.AreEqual(Constantes.EVEILS_AU_PLUS, BoucleDesReliques.Eveil(eveillee, "relique-noue-1"));
            Assert.AreEqual(Constantes.EVEILS_AU_PLUS + 1, BoucleDesReliques.Eveil(Avec(eveillee, "eveil-de-plus"), "relique-noue-1"));
            Assert.Greater(BoucleDesReliques.Force(Avec(eveillee, "eveils-forts"), "relique-noue-1"), BoucleDesReliques.Force(eveillee, "relique-noue-1"));
        }

        [Test]
        public void La_fouille_coute_moins_et_va_plus_vite()
        {
            var c = RegistreDesFouilles.ParId("cavite-noue-1");
            var e = Partie();
            Assert.AreEqual(0.75, Rapport(Fouilles.PrixDuRang(Avec(e, "travaux-legers"), c), Fouilles.PrixDuRang(e, c)), 1e-9);
            Assert.AreEqual(3, Fouilles.FouillesPermises(Avec(e, "deux-fouilles", "trois-fouilles")));
            var connue = e with { Permanent = e.Permanent with { ReliquesTrouvees = new[] { c.Relique } } };
            Assert.AreEqual(0.75, Fouilles.Travail(Avec(connue, "reprises-courtes"), c) / Fouilles.Travail(connue, c), 1e-9);
            Assert.AreEqual(1, Fouilles.Rangs(Renaissance.Renaitre(Avec(connue, "rang-offert")), c));
            Assert.AreEqual(0, Fouilles.Rangs(Renaissance.Renaitre(connue), c));
            var fouille = Fouilles.Commencer(Fouilles.Travailler(e, c.Id), c.Id);
            double Reste(EtatJeu x) => Fouilles.SecondesRestantes(x, BoucleDesReliques.DeLaVie(x).Fouilles.Single());
            Assert.AreEqual(1.5, Reste(Avec(fouille, "garder-deux")) / Reste(Noyau(Avec(fouille, "garder-deux"), "noyau-fouille", 5)), 1e-9);
            Assert.AreEqual(1, Mana(Avec(fouille, "moitie-de-l-eau", "eau-entiere")) / Mana(e), 1e-9);
        }

        [Test]
        public void La_mare_repart_plus_haut_et_grandit_pour_moins()
        {
            var e = Partie();
            Assert.AreEqual(1, Economie.NiveauDeDepart(e));
            Assert.AreEqual(10, Economie.NiveauDeDepart(Avec(e, "arrivee-10")));
            Assert.AreEqual(50, Economie.NiveauDeDepart(Avec(e, "arrivee-10", "arrivee-25", "arrivee-50")));
            var loche = Especes.ParId("loche");
            Assert.AreEqual(0.75, Rapport(Economie.CoutDeDeblocage(Avec(e, "accueil-leger"), loche), Economie.CoutDeDeblocage(e, loche)), 1e-9);
            Assert.AreEqual(0.9, Rapport(Economie.CoutDeNiveau(Avec(e, "niveaux-legers"), loche, 60), Economie.CoutDeNiveau(e, loche, 60)), 1e-9);
            e = Changer(e, b => b with { Savoirs = new[] { "savoir-stade-3-loche" } });
            Assert.AreEqual(Constantes.FORCE_DU_STADE_III + 1, BoucleDesReliques.ForceDuStade(Avec(e, "evolution-forte"), loche));
        }

        [Test]
        public void Un_voyage_dure_moins_et_rapporte_plus()
        {
            var e = Changer(Partie(creux: 30), b => b with { Savoirs = RegistreDesSavoirs.Tous.Where(s => s.Tribu == null).Select(s => s.Id).ToList() });
            var gour = Assises.ParId("gour");
            Assert.AreEqual(0.7 / 1.5, Voyages.Duree(Noyau(Avec(e, "voyages-courts", "voyages-plus-courts"), "noyau-voyages", 10), gour, false) / Voyages.Duree(e, gour, false), 1e-9);
            double Revenir(EtatJeu x, Func<BouclePermanente, int> lire)
            {
                x = Voyages.Partir(x, "epinoche", "gour");
                Assert.AreEqual(1, Voyages.EnCours(x).Count);
                return lire(BoucleDesReliques.Acquis(Reducteur.Tick(x, 28800)));
            }
            Assert.AreEqual(2, Revenir(Avec(e, "savoir-rapporte", "savoir-double"), b => b.Savoir) - Revenir(e, b => b.Savoir));
            Assert.AreEqual(2 * gour.Rang, Revenir(Avec(e, "fragments-rapportes", "fragments-doubles"), b => b.Fragments) - Revenir(e, b => b.Fragments));
        }

        [Test]
        public void Le_noyau_du_Souffle_paie_a_chaque_renaissance()
        {
            var e = Partie(creux: 40);
            e = e with { Cycle = e.Cycle with { ProductionPicParSeconde = new Decimal(1e30) } };
            var avant = Renaissance.Renaitre(Avec(e, "garder-deux")).Permanent.Souffle.ToNumber();
            Assert.Greater(avant, 0);
            Assert.AreEqual(avant * 6, Renaissance.Renaitre(Noyau(Avec(e, "garder-deux"), "noyau-souffle", 10)).Permanent.Souffle.ToNumber(), 1);
        }

        [Test]
        public void Une_sauvegarde_abimee_ne_garde_que_ce_qui_existe()
        {
            var e = Noyau(Partie(5, 20, "garder-deux"), "noyau-mare", 7);
            var save = Persistance.Serialiser(e);
            var boucle = save.Contenu.SelectToken("$..noyaux");
            boucle["corail-garder-deux"] = 3; boucle["corail-noyau-royaume"] = -2;
            var lu = BoucleDesReliques.Acquis(Persistance.Deserialiser(save, Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE)));
            CollectionAssert.AreEqual(new[] { "corail-garder-deux" }, lu.Corail);
            Assert.AreEqual(7, lu.Noyaux.Single().Value);
        }
    }
}
