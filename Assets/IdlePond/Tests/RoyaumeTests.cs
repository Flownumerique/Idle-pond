using System;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Simulateur;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>La phase 4 (2026-12-28) : les tâches, les ouvrages, la réserve, l'eau pure.</summary>
    public class RoyaumeTests
    {
        static readonly Reglage BOUCLE = Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true };

        static EtatJeu Partie(int creux = Constantes.NOMBRE_DE_PALIERS, double mana = 0, Reglage reglage = null)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, reglage ?? BOUCLE);
            return e with
            {
                Cycle = e.Cycle with
                {
                    PaliersOuverts = creux, ManaCourant = new Decimal(mana),
                    Especes = Especes.Toutes.Where(x => x.Palier < creux).ToDictionary(x => x.Id, _ => new EtatEspece(true, 60)),
                },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = Constantes.NOMBRE_DE_PALIERS },
            };
        }

        static EtatJeu Poser(EtatJeu e, Func<EtatRoyaume, EtatRoyaume> f) =>
            BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e) with { Royaume = f(Royaume.Lire(e)) });

        static EtatJeu Tous(EtatJeu e, Tache tache) => Assises.Toutes.Aggregate(e, (x, a) => Royaume.Confier(x, a.Id, tache));

        static EtatJeu Repartie(EtatJeu e)
        {
            e = Royaume.Confier(e, "aven", Tache.Veiller);
            e = Royaume.Confier(Royaume.Confier(e, "fosse", Tache.Batir), "faille", Tache.Batir);
            return Royaume.Confier(e, "saumure", Tache.Purifier);
        }

        [Test]
        public void Un_geste_refuse_rend_le_meme_etat()
        {
            var e = Partie(mana: 0);
            Assert.AreSame(e, Royaume.Confier(e, "noue", Tache.Capter), "déjà sa tâche");
            Assert.AreSame(e, Royaume.Confier(e, "nulle-part", Tache.Batir));
            Assert.AreSame(e, Royaume.Confier(e, "noue", (Tache)42));
            Assert.AreSame(e, Reducteur.Dedier(e), "rien à dédier");
            var hors = Partie(reglage: Constantes.REGLAGE_CANONIQUE);
            Assert.AreSame(hors, Royaume.Confier(hors, "noue", Tache.Batir), "hors de la boucle");
        }

        [Test]
        public void Chaque_peuple_porte_la_meme_part_et_son_don_la_renforce()
        {
            var e = Partie();
            Assert.AreEqual(6, Royaume.Peuples(e).Count);
            var batit = Royaume.Confier(e, "fosse", Tache.Batir);
            Assert.AreEqual(Constantes.FORCE_D_UN_DON / 6, Royaume.Part(batit, Tache.Batir), 1e-12);
            var sansDon = Royaume.Confier(e, "noue", Tache.Batir);
            Assert.AreEqual(1.0 / 6, Royaume.Part(sansDon, Tache.Batir), 1e-12);
        }

        [Test, Description("huit heures d'un coup ou par petits pas : le même royaume")]
        public void Huit_heures_en_un_pas_valent_huit_heures_par_petits_pas()
        {
            var e = Repartie(Partie());
            // De quoi finir des ouvrages et franchir des seuils en route.
            var debit = Economie.ProductionTotaleParSeconde(e);
            e = Poser(e, r => r with { Reserve = Royaume.PrixDuPalier(e).Sub(debit.Mul(Royaume.Part(e, Tache.Purifier) * 5000)),
                Avancee = Royaume.PrixDeLOuvrage(e, Royaume.Chantier(e)).Sub(debit.Mul(Royaume.Part(e, Tache.Batir) * 3000)) });
            var un = Reducteur.Tick(e, 8 * 3600);
            var petits = e;
            for (var i = 0; i < 8 * 3600 / 60; i++) petits = Reducteur.Tick(petits, 60);
            Assert.That(un.Permanent.Offrandes, Is.GreaterThan(0), "un seuil au moins est franchi");
            Assert.That(Royaume.Lire(un).Ouvrages, Is.Not.Empty, "un ouvrage au moins est debout");
            Assert.AreEqual(petits.Permanent.Offrandes, un.Permanent.Offrandes);
            CollectionAssert.AreEqual(Royaume.Lire(petits).Ouvrages, Royaume.Lire(un).Ouvrages);
            Assert.AreEqual(1, Royaume.Lire(un).Reserve.Div(Royaume.Lire(petits).Reserve).ToNumber(), 1e-6);
            Assert.AreEqual(1, un.Cycle.ManaCourant.Div(petits.Cycle.ManaCourant).ToNumber(), 1e-6);
        }

        [Test]
        public void Dedier_ne_prend_que_ce_que_le_seuil_demande_encore()
        {
            var e = Partie();
            var prix = Royaume.PrixDuPalier(e);
            var riche = Reducteur.Dedier(e with { Cycle = e.Cycle with { ManaCourant = prix.Mul(3) } });
            Assert.AreEqual(1, riche.Permanent.Offrandes);
            Assert.AreEqual(2, riche.Cycle.ManaCourant.Div(prix).ToNumber(), 1e-9);
            var pauvre = Reducteur.Dedier(e with { Cycle = e.Cycle with { ManaCourant = prix.Mul(0.25) } });
            Assert.AreEqual(0, pauvre.Permanent.Offrandes);
            Assert.AreEqual(0.25, Royaume.Lire(pauvre).Reserve.Div(prix).ToNumber(), 1e-9);
        }

        [Test]
        public void Au_huitieme_seuil_l_eau_est_pure_et_les_purificateurs_captent()
        {
            var e = Tous(Partie(), Tache.Purifier);
            Assert.That(Royaume.ManaParSeconde(e).Gt(0), Is.False);
            var pure = e with { Permanent = e.Permanent with { Offrandes = Constantes.PALIERS_DU_ROYAUME } };
            Assert.IsTrue(Royaume.Acheve(pure));
            Assert.IsTrue(Royaume.ManaParSeconde(pure).Gt(0));
            Assert.IsTrue(Royaume.ResteEnTout(pure).Eq(0));
        }

        [Test, Description("une tâche ne peut jamais arrêter une descente : loin de la pierre, tous captent")]
        public void Loin_de_la_pierre_tous_captent_et_rien_ne_se_perd()
        {
            var e = Poser(Tous(Partie(), Tache.Veiller), r => r with { Reserve = new Decimal(12), Ouvrages = new[] { "ouvrage-canaux" } });
            var vie = Renaissance.Renaitre(e);
            Assert.AreEqual(1, Royaume.Part(vie, Tache.Capter));
            Assert.AreEqual(Tache.Veiller, Royaume.TacheDe(vie, "noue"));
            Assert.IsTrue(Royaume.Lire(vie).Reserve.Eq(12));
            CollectionAssert.AreEqual(new[] { "ouvrage-canaux" }, Royaume.Lire(vie).Ouvrages);
        }

        [Test]
        public void Des_ouvrages_sans_veilleur_ralentissent_sans_jamais_arreter()
        {
            var e = Poser(Partie(), r => r with { Ouvrages = RegistreDesOuvrages.Tous.Select(o => o.Id).ToList() });
            Assert.That(Royaume.Entente(e), Is.LessThan(1).And.GreaterThan(0));
            Assert.That(Royaume.Entente(Royaume.Confier(e, "aven", Tache.Veiller)), Is.GreaterThan(Royaume.Entente(e)));
        }

        [Test, Description("un niveau de la tribu qui produit le plus se rembourse en moins d'une heure à l'arrivée")]
        public void Monter_une_tribu_rapporte_autour_de_la_pierre()
        {
            var texte = File.ReadAllText(Path.GetFullPath("outils/recette/parties/phase-4.json"));
            var e = Persistance.ImporterUnFichier(texte, new HorlogeFigee(1_800_000_000_000L), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE)).Etat;
            e = e with { Cycle = e.Cycle with { ManaCourant = Royaume.PrixDuPalier(e) } };
            var production = Economie.ProductionTotaleParSeconde(e);
            var retours = e.Cycle.Especes.Where(x => x.Value.Debloquee).Select(x => Reducteur.Ameliorer(e, x.Key))
                .Select(m => (Cout: e.Cycle.ManaCourant.Sub(m.Cycle.ManaCourant), Gain: Economie.ProductionTotaleParSeconde(m).Sub(production)))
                .Where(x => x.Gain.Gt(0)).Select(x => x.Cout.Div(x.Gain).ToNumber()).ToList();
            Assert.That(retours.Min(), Is.LessThan(3600));
        }

        [Test, Description("la pierre prend la mesure de la mare une fois : ni un voyage, ni une production qui monte n'y changent rien")]
        public void Les_seuils_suivent_la_mare_a_l_arrivee_et_multiplient_la_production()
        {
            var e = Partie();
            var prix = Royaume.PrixDuPalier(e);
            Assert.AreEqual(Constantes.PREMIER_PALIER_DU_ROYAUME_SECONDES, prix.Div(Economie.ProductionTotaleParSeconde(e)).ToNumber(), 1e-6);
            var enVoyage = Voyages.Partir(e, "epinoche", "gour");
            Assert.IsNotNull(enVoyage.Cycle.Expedition);
            Assert.AreEqual(1, Royaume.PrixDuPalier(enVoyage).Div(prix).ToNumber(), 1e-9);
            var monte = Reducteur.Tick(e, 1);
            monte = monte with { Cycle = monte.Cycle with { Especes = monte.Cycle.Especes.ToDictionary(p => p.Key, p => p.Value with { Niveau = 90 }) } };
            Assert.AreEqual(1, Royaume.PrixDuPalier(monte).Div(prix).ToNumber(), 1e-9);
            var riche = e with { Cycle = e.Cycle with { ManaCourant = prix.Mul(2) } };
            var franchi = Reducteur.Dedier(riche);
            Assert.AreEqual(1, franchi.Permanent.Offrandes);
            Assert.AreEqual(Constantes.FORCE_D_UN_SEUIL, Economie.ProductionTotaleParSeconde(franchi).Div(Economie.ProductionTotaleParSeconde(riche)).ToNumber(), 1e-9);
            Assert.AreEqual(Constantes.PROGRESSION_DU_ROYAUME, Royaume.PrixDuPalier(franchi).Div(prix).ToNumber(), 1e-9);
            var t = Especes.ParId("vairon");
            var produit = Economie.DetailDeCaptation(franchi, t).Aggregate(new Decimal(1), (p, l) => p.Mul(l.Valeur));
            Assert.AreEqual(1, produit.Div(Economie.ProductionDeLEspece(franchi, t)).ToNumber(), 1e-9);
            var relu = Persistance.Deserialiser(Persistance.Serialiser(monte), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE));
            Assert.AreEqual(1, Royaume.PrixDuPalier(relu).Div(prix).ToNumber(), 1e-9);
        }

        [Test]
        public void Le_royaume_se_relit_tel_qu_il_a_ete_ecrit()
        {
            var e = Poser(Repartie(Partie()), r => r with { Reserve = new Decimal(1.5e40), Avancee = new Decimal(2e39), Ouvrages = new[] { "ouvrage-canaux" } });
            var lu = Royaume.Lire(Persistance.Deserialiser(Persistance.Serialiser(e), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE)));
            var ecrit = Royaume.Lire(e);
            Assert.IsTrue(lu.Reserve.Eq(ecrit.Reserve) && lu.Avancee.Eq(ecrit.Avancee));
            CollectionAssert.AreEquivalent(ecrit.Taches, lu.Taches);
            CollectionAssert.AreEqual(ecrit.Ouvrages, lu.Ouvrages);
        }

        [Test]
        public void La_page_dit_le_seuil_le_chantier_et_chaque_peuple()
        {
            var page = PhrasesDuRoyaume.Lire(Repartie(Partie()));
            Assert.AreEqual("Seuil 1 sur 8", page.Seuil);
            Assert.AreEqual("En chantier : Les canaux", page.Chantier);
            Assert.AreEqual(6, page.Peuples.Count);
            Assert.AreEqual("Le peuple de la Noue", page.Peuples[0].Nom);
            Assert.AreEqual(Tache.Purifier, page.Peuples[5].Tache);
            var vie = PhrasesDuRoyaume.Lire(Partie(creux: 6));
            Assert.AreEqual(TextesDuRoyaume.Ecran.LOIN_DE_LA_PIERRE, vie.Temps);
            Assert.IsEmpty(vie.Peuples);
        }

        [Test, Description("du fond à l'eau pure : quelques heures, bâtir, répartir et monter les tribus y comptent")]
        public void Repartir_batir_et_monter_les_tribus_font_gagner_du_temps()
        {
            var texte = File.ReadAllText(Path.GetFullPath("outils/recette/parties/phase-4.json"));
            var depart = Persistance.ImporterUnFichier(texte, new HorlogeFigee(1_800_000_000_000L), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE)).Etat;
            double Heures(string nom, JoueurDuRoyaume j)
            {
                var p = RoyaumeSimule.Jouer(depart, j);
                if (!p.Finie) return j.HeuresMax;
                TestContext.WriteLine(FormattableString.Invariant($"{nom} : {p.Heures:0.0} h"));
                return p.Heures;
            }
            var attentif = Heures("attentif", new JoueurDuRoyaume());
            Assert.That(attentif, Is.InRange(1.5, 8));
            // Les cinq eaux aident sans être nécessaires : la fin s'atteint sans elles.
            var depuis = depart;
            EtatJeu Avec(bool toutes) => BoucleDesReliques.Avec(depuis, BoucleDesReliques.Acquis(depuis) with
            {
                EauBasse = toutes ? new EtatRepresentant(Constantes.DON_A_L_EAU_BASSE_SECONDES, 0) : null,
                Eaux = toutes ? new EtatDesEaux(Eaux.DeGestes.ToDictionary(x => x, Eaux.Demande)) : null,
            });
            double Fin(string nom, bool toutes)
            {
                var p = RoyaumeSimule.Jouer(Avec(toutes), new JoueurDuRoyaume());
                Assert.IsTrue(p.Finie, nom);
                TestContext.WriteLine(FormattableString.Invariant($"{nom} : {p.Heures:0.0} h"));
                return p.Heures;
            }
            var seul = Fin("sans aucune eau", false);
            Assert.That(seul, Is.LessThan(8));
            Assert.That(Fin("avec les cinq eaux", true), Is.LessThan(seul));
            Assert.That(Heures("sans monter de tribu", new JoueurDuRoyaume(HeuresPourRembourser: 0, HeuresMax: attentif * 2)), Is.GreaterThan(attentif * 1.5));
            Assert.That(Heures("sans bâtir", new JoueurDuRoyaume(Batit: false)), Is.GreaterThan(attentif * 1.1));
            Assert.That(Heures("sans rien confier", new JoueurDuRoyaume(Repartit: false)), Is.GreaterThan(attentif * 1.3));
        }
    }
}
