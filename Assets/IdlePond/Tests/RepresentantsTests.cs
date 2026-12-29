using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>Le représentant de l'eau basse (2026-12-28) : rencontrer, céder, accueillir.</summary>
    public class RepresentantsTests
    {
        static readonly Reglage BOUCLE = Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true };

        static EtatJeu Partie(EtatRepresentant eauBasse = null, int creux = 30, double duree = 0)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, BOUCLE);
            e = e with
            {
                Cycle = e.Cycle with
                {
                    PaliersOuverts = creux, DureeSecondes = duree,
                    Especes = Especes.Toutes.Where(x => x.Palier < creux).ToDictionary(x => x.Id, _ => new EtatEspece(true, 60)),
                },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = creux },
            };
            return BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e) with { EauBasse = eauBasse });
        }

        static readonly EtatRepresentant ACCUEILLI = new EtatRepresentant(Constantes.DON_A_L_EAU_BASSE_SECONDES, 0);

        /// Tout y est sauf ce qu'on retire.
        static EtatJeu Attirant(int loches = 100, bool evoluee = true, int reliques = 3)
        {
            var e = Partie();
            e = e with
            {
                Cycle = e.Cycle with { Especes = e.Cycle.Especes.ToDictionary(p => p.Key, p => p.Key == "loche" ? p.Value with { Niveau = loches } : p.Value) },
                Permanent = e.Permanent with { ReliquesTrouvees = Reliques.DuLieu("noue").Take(reliques).Select(r => r.Id).ToList() },
            };
            return BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e) with { Savoirs = evoluee ? new[] { "savoir-stade-3-vairon" } : new string[0] });
        }

        [Test]
        public void Une_expedition_le_ramene_quand_tout_est_reuni_et_pas_avant()
        {
            EtatJeu Rentrer(EtatJeu e) => Reducteur.Tick(Voyages.Partir(e, "epinoche", "gour"), 3600);
            Assert.IsFalse(Representants.Rencontre(Rentrer(Partie())), "la première expédition ne suffit pas");
            Assert.IsFalse(Representants.Rencontre(Rentrer(Attirant(loches: 99))));
            Assert.IsFalse(Representants.Rencontre(Rentrer(Attirant(evoluee: false))));
            Assert.IsFalse(Representants.Rencontre(Rentrer(Attirant(reliques: 2))));
            Assert.IsFalse(Representants.Rencontre(Reducteur.Tick(Attirant(), 3600)), "sans expédition, personne ne vient");
            var rentre = Rentrer(Attirant());
            Assert.IsTrue(Representants.Rencontre(rentre));
            Assert.IsFalse(Representants.Accueilli(rentre));
            Assert.IsEmpty(PhrasesDesRepresentants.Lire(Attirant()), "aucun indice avant lui");
        }

        [Test]
        public void Un_geste_refuse_rend_le_meme_etat()
        {
            var inconnu = Partie();
            Assert.AreSame(inconnu, Representants.Ceder(inconnu, 0.5));
            var connu = Partie(new EtatRepresentant(0, 0));
            Assert.AreSame(connu, Representants.Ceder(connu, 0));
            Assert.AreSame(connu, Representants.Ceder(connu, 0.9));
            var chezToi = Partie(ACCUEILLI);
            Assert.AreSame(chezToi, Representants.Ceder(chezToi, 0.5));
        }

        [Test]
        public void Ceder_prend_la_part_dite_et_remonte_son_eau()
        {
            var rien = Partie(new EtatRepresentant(0, 0));
            var moitie = Representants.Ceder(rien, 0.5);
            Assert.AreEqual(0.5, Royaume.ManaParSeconde(moitie).Div(Royaume.ManaParSeconde(rien)).ToNumber(), 1e-12);
            Assert.AreEqual(7200, Representants.SecondesDuDon(moitie), 1e-9);
            var apres = Reducteur.Tick(moitie, 600);
            Assert.AreEqual(300, Representants.Lire(apres).Donne, 1e-9);
            Assert.AreEqual(0.5, apres.Cycle.ManaCourant.Sub(moitie.Cycle.ManaCourant).Div(Reducteur.Tick(rien, 600).Cycle.ManaCourant.Sub(rien.Cycle.ManaCourant)).ToNumber(), 1e-9);
        }

        [Test]
        public void Ce_qui_est_donne_passe_la_renaissance_et_la_sauvegarde()
        {
            var e = Partie(new EtatRepresentant(1234.5, 0.25));
            Assert.AreEqual(new EtatRepresentant(1234.5, 0.25), Representants.Lire(Renaissance.Renaitre(e)));
            var relu = Persistance.Deserialiser(Persistance.Serialiser(e), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE));
            Assert.AreEqual(new EtatRepresentant(1234.5, 0.25), Representants.Lire(relu));
        }

        /// Le don finit et l'heure du réveil passe au milieu d'une absence : le découpage n'y change rien.
        [TestCase(3000, 0.5), TestCase(3600, 0.0)]
        public void Huit_heures_en_un_pas_valent_huit_heures_par_petits_pas(double donne, double cession)
        {
            var e = Partie(new EtatRepresentant(donne, cession), duree: 100);
            var un = Reducteur.Tick(e, 8 * 3600);
            var petits = e;
            for (var i = 0; i < 8 * 60; i++) petits = Reducteur.Tick(petits, 60);
            Assert.IsTrue(Representants.Accueilli(un));
            Assert.AreEqual(Representants.Lire(un), Representants.Lire(petits));
            Assert.AreEqual(1, un.Cycle.ManaCourant.Div(petits.Cycle.ManaCourant).ToNumber(), 1e-9);
        }

        [Test]
        public void Accueilli_il_double_la_premiere_heure_de_chaque_vie_et_elle_seule()
        {
            double Rapport(double duree) => Economie.ProductionTotaleParSeconde(Partie(ACCUEILLI, duree: duree))
                .Div(Economie.ProductionTotaleParSeconde(Partie(duree: duree))).ToNumber();
            Assert.AreEqual(Constantes.FORCE_DU_REVEIL, Rapport(0), 1e-9);
            Assert.AreEqual(Constantes.FORCE_DU_REVEIL, Rapport(Constantes.DUREE_DU_REVEIL_SECONDES - 1), 1e-9);
            Assert.AreEqual(1, Rapport(Constantes.DUREE_DU_REVEIL_SECONDES), 1e-9);
            // Le trajet se refait : la renaissance rouvre la mare au premier creux.
            Assert.AreEqual(1, Renaissance.Renaitre(Partie(ACCUEILLI)).Cycle.PaliersOuverts);
        }

        [Test]
        public void Son_peuple_ajoute_ses_bras_au_royaume_sans_prendre_la_part_des_autres()
        {
            var sans = Partie(creux: Constantes.NOMBRE_DE_PALIERS);
            var avec = Partie(ACCUEILLI, Constantes.NOMBRE_DE_PALIERS);
            Assert.AreSame(sans, Royaume.Confier(sans, Representants.EAU_BASSE, Tache.Batir));
            Assert.AreEqual(Royaume.Peuples(sans).Count + 1, Royaume.Peuples(avec).Count);
            Assert.That(Royaume.Part(avec, Tache.Capter), Is.GreaterThan(Royaume.Part(sans, Tache.Capter)));
            var veille = Royaume.Confier(avec, Representants.EAU_BASSE, Tache.Veiller);
            Assert.AreEqual(Royaume.Part(sans, Tache.Capter), Royaume.Part(veille, Tache.Capter), 1e-12);
            Assert.AreEqual("Le peuple de l’eau basse", PhrasesDuRoyaume.Lire(avec).Peuples.Last().Nom);
        }

        [Test]
        public void La_carte_dit_ce_qui_manque_puis_ce_qu_il_apporte()
        {
            var carte = PhrasesDesRepresentants.Lire(Partie(new EtatRepresentant(1800, 0.5))).Single();
            Assert.That(carte.Avancee, Does.Contain("50 %").And.Contain("Pleine dans"));
            Assert.AreEqual("ceder-50", carte.Choix.Single(c => c.Actif).Id);
            var chezToi = PhrasesDesRepresentants.Lire(Partie(ACCUEILLI)).Single();
            Assert.IsEmpty(chezToi.Choix);
            Assert.That(chezToi.Demande, Does.Contain("60 premières minutes").And.Contain("×2"));
        }
    }
}
