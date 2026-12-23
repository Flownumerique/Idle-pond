using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>Partir en expédition — spec 2026-11-27 « les expéditions et les reliques ».</summary>
    public class ExpeditionsTests
    {
        static string Noue => Assises.Toutes[0].Id;
        static string Gour => Assises.Toutes[1].Id;
        static Espece Epinoche => Especes.ParId("epinoche");
        static Espece Chabot => Especes.ParId("chabot");
        static Espece Vairon => Especes.ParId("vairon");

        [Test]
        public void Avant_douze_paliers_on_ne_part_pas()
        {
            var etat = Reducteur.EtatInitial(1);
            Assert.IsFalse(Expeditions.Debloquees(etat));
            Assert.AreSame(etat, Reducteur.PartirEnExpedition(etat, "vairon", Noue));
        }

        [Test]
        public void Les_expeditions_s_ouvrent_a_douze_paliers()
        {
            var etat = EtatDeTravail.Creer();
            var a11 = etat with { Cycle = etat.Cycle with { PaliersOuverts = 11 }, Permanent = etat.Permanent with { ProfondeurMaxAtteinte = 11 } };
            var a12 = a11 with { Cycle = a11.Cycle with { PaliersOuverts = 12 } };
            Assert.IsFalse(Expeditions.Debloquees(a11));
            Assert.IsTrue(Expeditions.Debloquees(a12));
            Assert.AreEqual(12, Constantes.PROFONDEUR_DES_EXPEDITIONS);
        }

        [Test]
        public void Une_renaissance_ne_les_referme_pas()
        {
            var etat = EtatDeTravail.Creer();
            var apres = etat with { Cycle = etat.Cycle with { PaliersOuverts = 1 }, Permanent = etat.Permanent with { ProfondeurMaxAtteinte = 12 } };
            Assert.IsTrue(Expeditions.Debloquees(apres));
        }

        [Test]
        public void Une_expedition_partie_avant_le_nouveau_seuil_rentre_quand_meme()
        {
            // Une save d'avant le 2026-11-28 : profondeur 9, l'épinoche partie au Gour.
            var en = Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()), "epinoche", Gour);
            var ancienne = en with { Permanent = en.Permanent with { ProfondeurMaxAtteinte = 9 } };
            Assert.IsFalse(Expeditions.Debloquees(ancienne));
            var resultat = Reducteur.TickDetaille(ancienne, 7200);
            Assert.IsNull(resultat.Etat.Cycle.Expedition);
            Assert.AreEqual(1, resultat.Retours.Count);
            Assert.AreSame(resultat.Etat, Reducteur.PartirEnExpedition(resultat.Etat, "vairon", Noue));
        }

        [Test]
        public void Une_tribu_du_Gour_va_au_Gour_et_a_la_Noue()
        {
            var etat = EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer());
            Assert.IsTrue(Expeditions.Debloquees(etat));
            CollectionAssert.AreEqual(new[] { Noue, Gour }, Expeditions.LieuxCompatibles(etat, Chabot).Select(a => a.Id).ToArray());
            CollectionAssert.AreEqual(new[] { Noue }, Expeditions.LieuxCompatibles(etat, Vairon).Select(a => a.Id).ToArray());
        }

        [Test]
        public void Les_lieux_de_la_tribu_et_ses_reliques_possibles_ne_dependent_pas_de_l_etat()
        {
            CollectionAssert.AreEqual(new[] { Noue, Gour }, Expeditions.LieuxDeLaTribu(Chabot).Select(a => a.Id).ToArray());
            CollectionAssert.AreEqual(new[] { Noue }, Expeditions.LieuxDeLaTribu(Vairon).Select(a => a.Id).ToArray());
            var possibles = Expeditions.ReliquesPossibles(Chabot, Assises.ParId(Noue)).Select(r => r.Id).ToArray();
            CollectionAssert.Contains(possibles, "relique-noue-2");
            CollectionAssert.DoesNotContain(possibles, "relique-noue-exploit");
            CollectionAssert.IsEmpty(Expeditions.ReliquesPossibles(Vairon, Assises.ParId(Gour)));
        }

        [Test]
        public void Partir_fige_le_mana_promis_et_la_duree()
        {
            var avant = EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer());
            var apres = Reducteur.PartirEnExpedition(avant, "epinoche", Gour);
            var attendu = Economie.ProductionDeLEspece(avant, Epinoche).Mul(7200).Mul(Expeditions.RendementAuDepart(avant) / 100.0);
            Assert.AreEqual(attendu.ToString(), apres.Cycle.Expedition.ManaPromis.ToString());
            Assert.AreEqual(7200, apres.Cycle.Expedition.SecondesRestantes);
            Assert.IsTrue(Expeditions.EnVoyage(apres, "epinoche"));
        }

        [Test]
        public void En_voyage_la_tribu_ne_produit_plus()
        {
            var avant = EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer());
            var apres = Reducteur.PartirEnExpedition(avant, "epinoche", Gour);
            Assert.AreEqual("0", Economie.ProductionDeLEspece(apres, Epinoche).ToString());
            foreach (var e in Especes.Toutes.Where(e => e.Id != "epinoche"))
                Assert.AreEqual(Economie.ProductionDeLEspece(avant, e).ToString(), Economie.ProductionDeLEspece(apres, e).ToString(), e.Id);
        }

        [Test]
        public void Une_seule_expedition_a_la_fois()
        {
            var en = Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()), "epinoche", Gour);
            Assert.AreSame(en, Reducteur.PartirEnExpedition(en, "vairon", Noue));
        }

        [Test]
        public void Un_lieu_est_atteint_ici_ou_dans_une_vie_passee()
        {
            var etat = EtatDeTravail.Creer();
            var gour = Assises.Toutes[1];
            var auDebut = etat with
            {
                Cycle = etat.Cycle with { PaliersOuverts = 1 },
                Permanent = etat.Permanent with { ProfondeurMaxAtteinte = 0 },
            };
            Assert.IsTrue(Expeditions.LieuAtteint(auDebut, Assises.Toutes[0]));
            Assert.IsFalse(Expeditions.LieuAtteint(auDebut, gour));
            var ici = auDebut with { Cycle = auDebut.Cycle with { PaliersOuverts = gour.IndexPremierPalier + 1 } };
            Assert.IsTrue(Expeditions.LieuAtteint(ici, gour));
            var avant = auDebut with { Permanent = auDebut.Permanent with { ProfondeurMaxAtteinte = gour.IndexPremierPalier + 1 } };
            Assert.IsTrue(Expeditions.LieuAtteint(avant, gour), "atteint dans une vie passée");
            Assert.IsFalse(Expeditions.LieuOuvert(avant, gour), "mais pas ouvert dans celle-ci");
        }

        [Test]
        public void Les_departs_refuses_rendent_le_meme_etat()
        {
            var etat = EtatDeTravail.Creer();
            Assert.AreSame(etat, Reducteur.PartirEnExpedition(etat, "vairon", Gour));
            var sans = etat with { Cycle = etat.Cycle with { Especes = etat.Cycle.Especes.Where(p => p.Key != "epinoche").ToDictionary(p => p.Key, p => p.Value) } };
            Assert.AreSame(sans, Reducteur.PartirEnExpedition(sans, "epinoche", Gour));
        }

        [Test]
        public void Un_lieu_ferme_est_refuse()
        {
            // Le Gour refermé (une renaissance l'a remonté) mais la percée atteinte une fois :
            // les expéditions restent débloquées, et l'épinoche, convaincue, pourrait partir
            // — vers la Noue, pas vers le Gour fermé.
            var etat = EtatDeTravail.Creer();
            var ferme = etat with
            {
                Cycle = etat.Cycle with { PaliersOuverts = Assises.Toutes[1].IndexPremierPalier },
                Permanent = etat.Permanent with { ProfondeurMaxAtteinte = 99 },
            };
            Assert.IsTrue(Expeditions.Debloquees(ferme));
            Assert.IsFalse(Expeditions.LieuOuvert(ferme, Assises.Toutes[1]));
            Assert.AreSame(ferme, Reducteur.PartirEnExpedition(ferme, "epinoche", Gour));
            Assert.AreNotSame(ferme, Reducteur.PartirEnExpedition(ferme, "epinoche", Noue));
        }

        [Test]
        public void Le_mana_promis_ne_bouge_plus()
        {
            var en = Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()), "epinoche", Gour);
            var mieux = Reducteur.Ameliorer(en, "epinoche");
            // L'amélioration a bien eu lieu : sinon le test ne prouverait rien.
            Assert.AreNotSame(en, mieux);
            Assert.AreEqual(en.Cycle.Expedition.ManaPromis.ToString(), mieux.Cycle.Expedition.ManaPromis.ToString());
        }

        /* ─── Le retour ───────────────────────────────────────────────────────── */

        static EtatJeu Partie() => Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()), "epinoche", Gour);

        /// Une graine dont le premier tirage passe (ou non) sous la chance de relique du Gour :
        /// on la cherche plutôt que de la figer, pour que le test survive au réglage de la chance.
        static EtatJeu AvecGraine(EtatJeu etat, bool chanceuse)
        {
            var chance = Constantes.CHANCES_DE_RELIQUE[Assises.Toutes[1].Rang - 1];
            for (uint g = 1; ; g++)
                if ((Prng.Tirer(new EtatPrng(g)).Valeur < chance) == chanceuse) return etat with { Prng = new EtatPrng(g) };
        }

        static EtatPrng Avance(EtatPrng prng, int tirages)
        {
            for (var i = 0; i < tirages; i++) prng = Prng.Tirer(prng).Suivant;
            return prng;
        }

        [Test]
        public void La_tribu_revient_au_bout_de_sa_duree()
        {
            var presque = Reducteur.TickDetaille(Partie(), 7199);
            Assert.IsTrue(Expeditions.EnVoyage(presque.Etat, "epinoche"));
            Assert.AreEqual(1, presque.Etat.Cycle.Expedition.SecondesRestantes, 1e-9);
            Assert.AreEqual(0, presque.Retours.Count);

            var revenue = Reducteur.TickDetaille(presque.Etat, 1);
            Assert.IsNull(revenue.Etat.Cycle.Expedition);
            Assert.AreEqual(1, revenue.Retours.Count);
            Assert.AreEqual("epinoche", revenue.Retours[0].Espece);
            Assert.AreEqual(Gour, revenue.Retours[0].Assise);
            Assert.IsTrue(Economie.ProductionDeLEspece(revenue.Etat, Epinoche).Gt(0));
        }

        [Test]
        public void Le_retour_verse_le_mana_promis()
        {
            var presque = Reducteur.Tick(Partie(), 7199);
            var production = Economie.ProductionTotaleParSeconde(presque);
            var revenue = Reducteur.TickDetaille(presque, 1);
            var attendu = Decimal.Min(presque.Cycle.ManaCourant.Add(production).Add(presque.Cycle.Expedition.ManaPromis),
                Economie.Contenance(revenue.Etat));
            var obtenu = revenue.Etat.Cycle.ManaCourant;
            Assert.AreEqual(0, obtenu.Sub(attendu).Abs().Div(attendu).ToNumber(), 1e-9);
            Assert.AreEqual(presque.Cycle.Expedition.ManaPromis.ToString(), revenue.Retours[0].Mana.ToString());
            // Le mana promis compte vraiment : sans lui, on serait en dessous.
            Assert.IsTrue(obtenu.Gt(presque.Cycle.ManaCourant.Add(production)));
        }

        [Ignore("capacité éteinte (2026-12-21) : plus de débordement")]
        [Test]
        public void Le_retour_au_dela_de_la_contenance_expire_vers_l_ambiant()
        {
            // Contenance basse : la jauge est déjà pleine quand la tribu rentre.
            var pleine = Reducteur.Tick(Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer(12345, "1e5")), "epinoche", Gour), 7199);
            Assert.IsTrue(pleine.Cycle.ManaCourant.Eq(Economie.Contenance(pleine)));
            var production = Economie.ProductionTotaleParSeconde(pleine);
            var revenue = Reducteur.TickDetaille(pleine, 1).Etat;
            Assert.IsTrue(revenue.Cycle.ManaCourant.Eq(Economie.Contenance(revenue)));
            Assert.IsTrue(revenue.Permanent.ManaAmbiant.Gt(pleine.Permanent.ManaAmbiant));
            // Rien ne se perd : ce qui n'entre pas dans la jauge est passé à l'ambiant.
            var avant = pleine.Cycle.ManaCourant.Add(pleine.Permanent.ManaAmbiant).Add(production).Add(pleine.Cycle.Expedition.ManaPromis);
            var apres = revenue.Cycle.ManaCourant.Add(revenue.Permanent.ManaAmbiant);
            Assert.AreEqual(0, apres.Sub(avant).Abs().Div(avant).ToNumber(), 1e-9);
        }

        [Ignore("capacité éteinte (2026-12-21) : plus de débordement")]
        [Test, Description("revue Expéditions : le retour dit le crédit réel et le débordement, mesurés à l'arrivée")]
        public void Le_retour_dit_ce_qui_est_credite_et_ce_qui_deborde()
        {
            var presque = Reducteur.Tick(Partie(), 7199);
            var retour = Reducteur.TickDetaille(presque, 1).Retours[0];
            Assert.AreEqual(retour.Mana.ToString(), retour.Credite.ToString(), "place libre : tout est crédité");
            Assert.IsFalse(retour.Expire.Gt(0));

            var pleine = Reducteur.Tick(Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer(12345, "1e5")), "epinoche", Gour), 7199);
            var plein = Reducteur.TickDetaille(pleine, 1).Retours[0];
            Assert.IsFalse(plein.Credite.Gt(0), "jauge pleine : rien n'entre");
            Assert.AreEqual(plein.Mana.ToString(), plein.Expire.ToString(), "tout retourne à l'eau");
        }

        [Test, Description("revue Expéditions : une relique déjà découverte se dit retrouvée")]
        public void Une_relique_deja_decouverte_n_est_pas_une_premiere()
        {
            var depart = AvecGraine(Partie(), true);
            var premier = Reducteur.TickDetaille(depart, 8000).Retours[0];
            Assert.IsNotNull(premier.Relique);
            Assert.IsTrue(premier.PremiereDecouverte);
            var connue = depart with { Permanent = depart.Permanent with { ReliquesTrouvees = new[] { premier.Relique } } };
            var encore = Reducteur.TickDetaille(connue, 8000).Retours[0];
            Assert.AreEqual(premier.Relique, encore.Relique);
            Assert.IsFalse(encore.PremiereDecouverte);
        }

        [Test]
        public void Le_tirage_est_reproductible()
        {
            foreach (var chanceuse in new[] { true, false })
            {
                var depart = AvecGraine(Partie(), chanceuse);
                var un = Reducteur.TickDetaille(depart, 8000);
                var deux = Reducteur.TickDetaille(depart, 8000);
                Assert.AreEqual(un.Retours[0].Relique, deux.Retours[0].Relique);
                Assert.AreEqual(un.Etat.Prng, deux.Etat.Prng);
                if (chanceuse)
                {
                    Assert.AreEqual("relique-gour-1", un.Retours[0].Relique);
                    Assert.AreEqual(Avance(depart.Prng, 2), un.Etat.Prng);
                }
                else
                {
                    Assert.IsNull(un.Retours[0].Relique);
                    Assert.AreEqual(Avance(depart.Prng, 1), un.Etat.Prng);
                }
            }
        }

        [Test]
        public void Sans_relique_a_trouver_seulement_le_mana()
        {
            var depart = AvecGraine(Partie(), true);
            depart = depart with { Cycle = depart.Cycle with { Reliques = new[] { "relique-gour-1" } } };
            Assert.AreEqual(0, Expeditions.ReliquesARapporter(depart, Epinoche, Assises.Toutes[1]).Count);
            var revenue = Reducteur.TickDetaille(depart, 7200);
            Assert.IsNull(revenue.Retours[0].Relique);
            Assert.IsTrue(revenue.Retours[0].Mana.Gt(0));
            CollectionAssert.AreEqual(new[] { "relique-gour-1" }, revenue.Etat.Cycle.Reliques);
            Assert.AreEqual(Avance(depart.Prng, 1), revenue.Etat.Prng);
        }

        [Test]
        public void Une_relique_trouvee_entre_au_journal_permanent()
        {
            var depart = AvecGraine(Partie(), true);
            var revenue = Reducteur.TickDetaille(depart, 7200).Etat;
            CollectionAssert.AreEqual(new[] { "relique-gour-1" }, revenue.Cycle.Reliques);
            CollectionAssert.AreEqual(new[] { "relique-gour-1" }, revenue.Permanent.ReliquesTrouvees);

            // Retrouvée dans une autre vie : le journal ne l'inscrit pas deux fois.
            var dejaVue = depart with { Permanent = depart.Permanent with { ReliquesTrouvees = new[] { "relique-gour-1" } } };
            var encore = Reducteur.TickDetaille(dejaVue, 7200).Etat;
            CollectionAssert.AreEqual(new[] { "relique-gour-1" }, encore.Cycle.Reliques);
            CollectionAssert.AreEqual(new[] { "relique-gour-1" }, encore.Permanent.ReliquesTrouvees);
        }

        [Test]
        public void Un_retour_pile_sur_la_fin_du_pas()
        {
            var depart = Partie();
            var revenue = Reducteur.TickDetaille(depart, 7200);
            Assert.IsNull(revenue.Etat.Cycle.Expedition);
            Assert.AreEqual(1, revenue.Retours.Count);
            Assert.AreEqual(7200, revenue.Etat.TempsJeuSecondes - depart.TempsJeuSecondes, 1e-9);
        }

        [Test]
        public void Une_absence_plafonnee_ne_ramene_que_ce_qui_tient_dedans()
        {
            const long QUARANTE_HUIT_HEURES_MS = 48L * 3600 * 1000;
            var depart = Partie();
            var plafond = HorsLigne.CapHorsLigneCourantHeures(depart) * 3600;
            Assert.That(plafond, Is.GreaterThan(7200).And.LessThan(48 * 3600));

            var normal = HorsLigne.Crediter(depart, 0, QUARANTE_HUIT_HEURES_MS);
            Assert.AreEqual(plafond, normal.SecondesCreditees, 1e-9);
            Assert.IsNull(normal.Etat.Cycle.Expedition);
            // Un seul retour : un ou deux tirages, pas davantage.
            Assert.That(normal.Etat.Prng, Is.EqualTo(Avance(depart.Prng, 1)).Or.EqualTo(Avance(depart.Prng, 2)));

            var longue = depart with
            {
                Cycle = depart.Cycle with { Expedition = depart.Cycle.Expedition with { SecondesRestantes = plafond + 3600 } },
            };
            var pasRevenue = HorsLigne.Crediter(longue, 0, QUARANTE_HUIT_HEURES_MS);
            Assert.IsNotNull(pasRevenue.Etat.Cycle.Expedition);
            Assert.AreEqual(3600, pasRevenue.Etat.Cycle.Expedition.SecondesRestantes, 1e-9);
            Assert.AreEqual(longue.Prng, pasRevenue.Etat.Prng);
        }

        /* ─── les reliques dans la production ─── */

        static EtatJeu Tenant(EtatJeu etat, params string[] ids) =>
            etat with { Cycle = etat.Cycle with { Reliques = ids } };

        [Test]
        public void Une_relique_de_tribu_multiplie_sa_tribu_seule()
        {
            var sans = EtatDeTravail.Creer();
            var avec = Tenant(sans, "relique-gour-2", "relique-noue-1");
            Assert.AreEqual(1.20, Economie.MultiplicateurDesReliques(avec, Especes.ParId("lamproie")), 1e-12);
            Assert.AreEqual(1.0, Economie.MultiplicateurDesReliques(avec, Chabot), 1e-12);
            // relique-noue-1 vise le vairon, convaincu : sa production monte de 1,20 exactement.
            Comparateur.ComparerATolerance(Economie.ProductionDeLEspece(sans, Vairon).Mul(1.2), Economie.ProductionDeLEspece(avec, Vairon));
            Assert.AreEqual(Economie.ProductionDeLEspece(sans, Epinoche).ToString(), Economie.ProductionDeLEspece(avec, Epinoche).ToString());
        }

        [Test]
        public void Une_relique_de_lieu_multiplie_les_tribus_du_lieu()
        {
            var sans = EtatDeTravail.Creer();
            var avec = Tenant(sans, "relique-gour-1");
            Comparateur.ComparerATolerance(Economie.ProductionDeLEspece(sans, Epinoche).Mul(1.15), Economie.ProductionDeLEspece(avec, Epinoche));
            Assert.AreEqual(1.15, Economie.MultiplicateurDesReliques(avec, Chabot), 1e-12);
            Assert.AreEqual(1.0, Economie.MultiplicateurDesReliques(avec, Vairon), 1e-12);
            Assert.AreEqual(Economie.ProductionDeLEspece(sans, Vairon).ToString(), Economie.ProductionDeLEspece(avec, Vairon).ToString());
        }

        [Test]
        public void Les_reliques_se_multiplient_entre_elles()
        {
            var etat = Tenant(EtatDeTravail.Creer(), "relique-noue-1", "relique-noue-2", "relique-gour-exploit");
            Assert.AreEqual(1.20 * 1.15 * 1.10, Economie.MultiplicateurDesReliques(etat, Vairon), 1e-12);
            Assert.AreEqual(1.15 * 1.10, Economie.MultiplicateurDesReliques(etat, Espece_("loche")), 1e-12);
        }

        static Espece Espece_(string id) => Especes.ParId(id);
    }
}
