using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// La partie : l'équivalent du magasin Zustand. Elle ne porte aucune règle — chaque
    /// acte est un appel au réducteur du noyau, et c'est ce que ces tests vérifient : le
    /// même état que le réducteur appelé à la main, puis les événements qui l'annoncent.
    /// </summary>
    public class PartieTests
    {
        const long H = 3600_000;
        const long DEPART = 1_790_000_000_000L;

        sealed class Ecoute
        {
            public readonly List<EtatJeu> Changements = new List<EtatJeu>();
            public readonly List<IReadOnlyList<string>> Succes = new List<IReadOnlyList<string>>();
            public readonly List<AbsenceCreditee> Retours = new List<AbsenceCreditee>();

            public Ecoute(Partie partie)
            {
                partie.EtatChange += etat => Changements.Add(etat);
                partie.SuccesDeclenches += declenches => Succes.Add(declenches);
                partie.RetourAffiche += retour => Retours.Add(retour);
            }
        }

        /// Un état qui peut tout acheter : du mana et de la place pour le garder.
        static EtatJeu EtatAise()
        {
            var etat = Partie.NouvelEtat(new HorlogeFigee(DEPART));
            return etat with
            {
                Cycle = etat.Cycle with { ManaCourant = Decimal.Parse("1e12") },
                Permanent = etat.Permanent with
                {
                    ContenanceMana = Decimal.Parse("1e14"),
                    Souffle = Decimal.Parse("1e12"),
                },
            };
        }

        /// Le même, sans un sou : tout achat y est refusé.
        static EtatJeu EtatPauvre()
        {
            var etat = Partie.NouvelEtat(new HorlogeFigee(DEPART));
            return etat with { Cycle = etat.Cycle with { ManaCourant = Decimal.Zero } };
        }

        static void AssertEtatsIdentiques(EtatJeu obtenu, EtatJeu attendu) =>
            Comparateur.ComparerATolerance(Instantane.De(obtenu), Instantane.De(attendu), 0);

        static void DansUnDossier(Action<string> corps)
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-tests-" + Guid.NewGuid().ToString("N"));
            try { corps(dossier); }
            finally { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }
        }

        [Test, Description("une partie neuve part de ce que le jeu livre, avec la graine de l’horloge")]
        public void Une_partie_neuve_part_de_ce_que_le_jeu_livre()
        {
            var partie = new Partie(new HorlogeFigee(DEPART));
            Assert.That(partie.Etat.LimiteDeContenu, Is.EqualTo(Assises.PALIERS_LIVRES));
            Assert.That(partie.Etat.VersionSave, Is.EqualTo(Constantes.VERSION_SAVE));
            Assert.That((long)partie.Etat.Prng.Graine, Is.EqualTo(DEPART & 0xFFFFFFFF));
            Assert.That(partie.DernierInstantMs, Is.EqualTo(DEPART));
            Assert.That(partie.Retour, Is.Null);
            Assert.That(partie.AAnnoncer, Is.Empty);
        }

        [Test, Description("creuser applique le réducteur du noyau et annonce le nouvel état")]
        public void Creuser_applique_le_reducteur_du_noyau_et_annonce_le_nouvel_etat()
        {
            var depart = EtatAise();
            var partie = new Partie(new HorlogeFigee(DEPART), depart);
            var ecoute = new Ecoute(partie);
            partie.Creuser();
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(depart.Cycle.PaliersOuverts + 1));
            AssertEtatsIdentiques(partie.Etat, Reducteur.Creuser(depart));
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));
            Assert.That(ecoute.Changements[0], Is.SameAs(partie.Etat));
        }

        [Test, Description("convaincre, monter, grandir, améliorer et renaître sont les actes du noyau")]
        public void Convaincre_monter_grandir_acheter_une_amelioration_et_renaitre_sont_les_actes_du_noyau()
        {
            var depart = EtatAise();
            var partie = new Partie(new HorlogeFigee(DEPART), depart);
            var ecoute = new Ecoute(partie);
            var espece = Especes.Toutes.First(e => e.Palier < depart.Cycle.PaliersOuverts).Id;
            var amelioration = AmeliorationsDeRenaissance.Toutes[0].Id;

            var attendu = Reducteur.Debloquer(depart, espece);
            partie.Convaincre(espece);
            AssertEtatsIdentiques(partie.Etat, attendu);
            Assert.That(partie.Etat.Cycle.Especes[espece].Debloquee, Is.True);

            attendu = Reducteur.Ameliorer(attendu, espece);
            partie.Monter(espece);
            AssertEtatsIdentiques(partie.Etat, attendu);
            Assert.That(partie.Etat.Cycle.Especes[espece].Niveau, Is.EqualTo(2));

            attendu = Reducteur.Grandir(attendu);
            partie.Grandir();
            AssertEtatsIdentiques(partie.Etat, attendu);
            Assert.That(partie.Etat.Cycle.NiveauDuHeros, Is.EqualTo(depart.Cycle.NiveauDuHeros + 1));

            attendu = Reducteur.AcheterUneAmelioration(attendu, amelioration);
            partie.AcheterUneAmelioration(amelioration);
            AssertEtatsIdentiques(partie.Etat, attendu);
            Assert.That(partie.Etat.Permanent.AmeliorationsDeRenaissance[amelioration], Is.EqualTo(1));

            attendu = Renaissance.Renaitre(attendu);
            partie.Renaitre();
            AssertEtatsIdentiques(partie.Etat, attendu);
            Assert.That(partie.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(1));

            Assert.That(ecoute.Changements, Has.Count.EqualTo(5), "un événement par acte accepté");
        }

        [Test, Description("un acte refusé rend le même état, sans exception et sans événement")]
        public void Un_acte_refuse_rend_le_meme_etat_sans_exception_et_sans_evenement()
        {
            var pauvre = EtatPauvre();
            var partie = new Partie(new HorlogeFigee(DEPART), pauvre);
            var ecoute = new Ecoute(partie);
            var espece = Especes.Toutes[0].Id;

            Assert.That(() =>
            {
                partie.Creuser();
                partie.Convaincre(espece);
                partie.Convaincre("espece-inconnue");
                partie.Monter(espece);
                partie.Monter("espece-inconnue");
                partie.Grandir();
                partie.AcheterUneAmelioration(AmeliorationsDeRenaissance.Toutes[0].Id);
                partie.AcheterUneAmelioration("amelioration-inconnue");
            }, Throws.Nothing);

            Assert.That(partie.Etat, Is.SameAs(pauvre));
            Assert.That(ecoute.Changements, Is.Empty);
        }

        [Test, Description("avancer, c’est le tick du noyau plus l’intervalle entre deux succès")]
        public void Avancer_c_est_le_tick_du_noyau_plus_l_intervalle_entre_deux_succes()
        {
            var depart = EtatDeTravail.Creer();
            var partie = new Partie(new HorlogeFigee(DEPART), depart);
            var ecoute = new Ecoute(partie);

            var tick = Reducteur.TickDetaille(depart, 0.1);
            Assert.That(tick.Declenches, Is.Not.Empty, "l'état d'essai doit faire tomber des succès au premier pas");
            partie.Avancer(0.1);

            // Puis les verbes que l’état d’essai a appris en se construisant jouent, après le pas.
            AssertEtatsIdentiques(partie.Etat,
                Automatismes.Appliquer(RegleDesSucces.EnregistrerIntervalleDeSucces(tick.Etat, tick.Declenches)));
            Assert.That(partie.Etat.Telemetrie.IntervallesEntreSucces, Has.Count.EqualTo(1));
            Assert.That(partie.Etat.Telemetrie.SecondesDepuisDernierSucces, Is.EqualTo(0.0));
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));
            Assert.That(ecoute.Succes, Has.Count.EqualTo(1));
            Assert.That(ecoute.Succes[0], Is.EqualTo(tick.Declenches));
            // Les chapitres du récit s'annoncent aussi (2026-12-01) : on les met de côté ici.
            Assert.That(SansChapitres(partie.AAnnoncer), Is.EqualTo(tick.Declenches));

            partie.OublierAnnonce(tick.Declenches[0]);
            Assert.That(partie.AAnnoncer, Does.Not.Contain(tick.Declenches[0]));
            Assert.That(SansChapitres(partie.AAnnoncer), Has.Count.EqualTo(tick.Declenches.Count - 1));
        }

        [Test, Description("un pas sans succès ne déclenche que le changement d’état")]
        public void Un_pas_sans_succes_ne_declenche_que_le_changement_d_etat()
        {
            var partie = new Partie(new HorlogeFigee(DEPART), EtatPauvre());
            var ecoute = new Ecoute(partie);
            partie.Avancer(0.1);
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));
            Assert.That(ecoute.Succes, Is.Empty);
            // Au premier pas d'une partie, le premier chapitre s'ouvre : il est là (2026-12-01).
            Assert.That(partie.AAnnoncer, Is.EqualTo(new[] { Partie.ANNONCE_DE_CHAPITRE + "chapitre-la-premiere-heure" }));
            Assert.That(partie.Etat.TempsJeuSecondes, Is.EqualTo(0.1).Within(1e-12));
            partie.Avancer(0.1);
            Assert.That(partie.AAnnoncer, Has.Count.EqualTo(1), "un chapitre ne s'ouvre qu'une fois");
        }

        static List<string> SansChapitres(IEnumerable<string> annonces) =>
            annonces.Where(a => !a.StartsWith(Partie.ANNONCE_DE_CHAPITRE)).ToList();

        [Test, Description("un dt non positif ou NaN est ignoré, jamais rattrapé à l’envers")]
        public void Un_dt_non_positif_ou_NaN_est_ignore()
        {
            var depart = EtatDeTravail.Creer();
            var partie = new Partie(new HorlogeFigee(DEPART), depart);
            var ecoute = new Ecoute(partie);
            foreach (var dt in new[] { 0.0, -1.0, double.NaN, double.NegativeInfinity })
                partie.Avancer(dt);
            Assert.That(partie.Etat, Is.SameAs(depart));
            Assert.That(ecoute.Changements, Is.Empty);
        }

        [Test, Description("le temps joué n’est pas crédité une seconde fois au retour de pause")]
        public void Le_temps_joue_n_est_pas_credite_une_seconde_fois()
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge, EtatDeTravail.Creer());
            for (var i = 0; i < 120; i++)
            {
                horloge.AvancerMs(1000);
                partie.Avancer(1.0);
            }
            Assert.That(partie.DernierInstantMs, Is.EqualTo(DEPART + 120_000));

            var avant = partie.Etat;
            partie.Reprendre();
            Assert.That(partie.Etat, Is.SameAs(avant));
            Assert.That(partie.Retour, Is.Null);
        }

        [Test, Description("reprendre crédite l’absence en un pas et annonce le retour")]
        public void Reprendre_credite_l_absence_en_un_pas_et_annonce_le_retour()
        {
            var depart = EtatDeTravail.Creer();
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge, depart);
            var ecoute = new Ecoute(partie);

            horloge.AvancerMs(3 * H);
            partie.Reprendre();

            var attendu = HorsLigne.Crediter(depart, DEPART, DEPART + 3 * H);
            AssertEtatsIdentiques(partie.Etat, attendu.Etat);
            Assert.That(partie.DernierInstantMs, Is.EqualTo(DEPART + 3 * H));
            Assert.That(partie.Retour, Is.EqualTo(new AbsenceCreditee(3 * 3600.0)));
            Assert.That(ecoute.Retours, Is.EqualTo(new[] { new AbsenceCreditee(3 * 3600.0) }));
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));

            partie.OublierRetour();
            Assert.That(partie.Retour, Is.Null);
        }

        [Test, Description("une absence trop brève est créditée mais pas annoncée")]
        public void Une_absence_trop_breve_est_creditee_mais_pas_annoncee()
        {
            // Recharger la page n'est pas revenir de quelque part, et « la mare a tourné
            // sans toi pendant 0 s » n'apprend rien à personne.
            var depart = EtatDeTravail.Creer();
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge, depart);
            var ecoute = new Ecoute(partie);

            horloge.AvancerMs(30_000);
            partie.Reprendre();

            Assert.That(partie.Etat.TempsJeuSecondes, Is.EqualTo(depart.TempsJeuSecondes + 30).Within(1e-9));
            Assert.That(partie.Retour, Is.Null);
            Assert.That(ecoute.Retours, Is.Empty);
        }

        [Test, Description("un recul d’horloge ne crédite rien, ne retire rien et ne réécrit pas le passé")]
        public void Un_recul_d_horloge_ne_credite_rien_ne_retire_rien()
        {
            var depart = EtatDeTravail.Creer();
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge, depart);
            var ecoute = new Ecoute(partie);

            horloge.AvancerMs(-5 * H);
            partie.Reprendre();

            Assert.That(partie.Etat, Is.SameAs(depart));
            Assert.That(partie.Retour, Is.Null);
            Assert.That(ecoute.Changements, Is.Empty);
            Assert.That(ecoute.Retours, Is.Empty);
        }

        [Test, Description("remplacer pose l’état d’un bloc et prend l’instant présent")]
        public void Remplacer_pose_l_etat_d_un_bloc_et_prend_l_instant_present()
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge);
            var ecoute = new Ecoute(partie);
            var autre = EtatDeTravail.Creer();
            horloge.AvancerMs(1234);
            partie.Remplacer(autre);
            Assert.That(partie.Etat, Is.SameAs(autre));
            Assert.That(partie.DernierInstantMs, Is.EqualTo(DEPART + 1234));
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));
        }

        [Test, Description("sauvegarder puis rouvrir rend la même partie, et l’absence est créditée une fois")]
        public void Sauvegarder_puis_rouvrir_rend_la_meme_partie_et_l_absence_est_creditee_une_fois()
        {
            DansUnDossier(dossier =>
            {
                var horloge = new HorlogeFigee(DEPART);
                var partie = new Partie(horloge, EtatDeTravail.Creer());
                // Une heure de jeu, puis on quitte : la sauvegarde prend l'instant de sortie.
                horloge.AvancerMs(H);
                partie.Avancer(3600);
                partie.Sauvegarder(dossier);
                Assert.That(partie.DernierInstantMs, Is.EqualTo(DEPART + H));

                // Deux heures plus tard : seules ces deux heures sont une absence. Sans
                // l'instant de sortie, l'heure jouée serait créditée une seconde fois.
                horloge.AvancerMs(2 * H);
                var rouverte = Partie.Ouvrir(horloge, dossier);
                var attendu = HorsLigne.Crediter(partie.Etat, DEPART + H, DEPART + 3 * H);
                AssertEtatsIdentiques(rouverte.Etat, attendu.Etat);
                Assert.That(rouverte.Retour, Is.EqualTo(new AbsenceCreditee(2 * 3600.0)));
                Assert.That(rouverte.DernierInstantMs, Is.EqualTo(DEPART + 3 * H));
            });
        }

        [Test, Description("ouvrir sans sauvegarde démarre une partie neuve, sans retour")]
        public void Ouvrir_sans_sauvegarde_demarre_une_partie_neuve_sans_retour()
        {
            DansUnDossier(dossier =>
            {
                var partie = Partie.Ouvrir(new HorlogeFigee(DEPART), dossier);
                AssertEtatsIdentiques(partie.Etat, Partie.NouvelEtat(new HorlogeFigee(DEPART)));
                Assert.That(partie.Retour, Is.Null);
            });
        }

        [Test, Description("ouvrir une sauvegarde illisible démarre une partie neuve et garde le fichier")]
        public void Ouvrir_une_sauvegarde_illisible_demarre_une_partie_neuve_et_garde_le_fichier()
        {
            DansUnDossier(dossier =>
            {
                Directory.CreateDirectory(dossier);
                File.WriteAllText(Persistance.CheminDeLaSauvegarde(dossier), "{ tronqué");
                var partie = Partie.Ouvrir(new HorlogeFigee(DEPART), dossier);
                Assert.That(partie.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(0));
                Assert.That(Directory.GetFiles(dossier, "idlepond.corrompue-*.json").Length, Is.EqualTo(1));
            });
        }

        [Test, Description("les services portent la partie d’une scène à l’autre")]
        public void Les_services_portent_la_partie_d_une_scene_a_l_autre()
        {
            ServicesDePartie.Oublier();
            try
            {
                Assert.That(ServicesDePartie.EstInstallee, Is.False);
                Assert.Throws<InvalidOperationException>(() => { var _ = ServicesDePartie.Partie; });

                var amorce = new Partie(new HorlogeFigee(DEPART));
                ServicesDePartie.Installer(amorce);
                Assert.That(ServicesDePartie.Partie, Is.SameAs(amorce));
                // Mare.unity lancée après l'Amorce reprend la partie, elle n'en crée pas une autre.
                Assert.That(ServicesDePartie.ObtenirOuCreer(() => new Partie(new HorlogeFigee(0))), Is.SameAs(amorce));

                ServicesDePartie.Oublier();
                var seule = ServicesDePartie.ObtenirOuCreer(() => new Partie(new HorlogeFigee(DEPART)));
                Assert.That(ServicesDePartie.Partie, Is.SameAs(seule));
            }
            finally { ServicesDePartie.Oublier(); }
        }

        [Test, Description("chaque retour est relevé pour le journal, même trop bref pour la carte de retour")]
        public void Chaque_retour_est_releve_meme_trop_bref_pour_la_carte()
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge);
            var releves = new List<AbsenceMesuree>();
            partie.AbsenceRelevee += releves.Add;
            horloge.AvancerMs(5_000);
            partie.Reprendre();
            Assert.That(releves.Count, Is.EqualTo(1));
            Assert.That(releves[0].SecondesAbsentes, Is.EqualTo(5));
            Assert.That(partie.Retour, Is.Null);
        }

        [Test, Description("un recul d'horloge est relevé à zéro, sans rien créditer")]
        public void Un_recul_d_horloge_est_releve_a_zero()
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge);
            var releves = new List<AbsenceMesuree>();
            partie.AbsenceRelevee += releves.Add;
            horloge.AvancerMs(-60_000);
            partie.Reprendre();
            Assert.That(releves.Count, Is.EqualTo(1));
            Assert.That(releves[0].SecondesCreditees, Is.EqualTo(0));
            Assert.That(releves[0].SecondesAbsentes, Is.EqualTo(0));
        }

        [Test, Description("le plafond relevé est celui de la partie, et les succès de l'absence sont comptés")]
        public void Le_plafond_releve_est_celui_de_la_partie()
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge);
            var plafond = HorsLigne.CapHorsLigneCourantHeures(partie.Etat) * 3600;
            AbsenceMesuree releve = null;
            partie.AbsenceRelevee += r => releve = r;
            horloge.AvancerMs(3 * 3_600_000L);
            partie.Reprendre();
            Assert.That(releve.PlafondSecondes, Is.EqualTo(plafond));
            Assert.That(releve.SecondesAbsentes, Is.EqualTo(3 * 3600));
            Assert.That(releve.Succes, Is.GreaterThanOrEqualTo(0));
        }

        [Test, Description("l'ouverture se prend une fois, pour le journal qui n'écoutait pas encore : l'absence, les lieux, les succès")]
        public void L_ouverture_se_prend_une_fois() => DansUnDossier(dossier =>
        {
            var horloge = new HorlogeFigee(DEPART);
            new Partie(horloge).Sauvegarder(dossier);
            horloge.AvancerMs(2 * 3_600_000L);
            var partie = Partie.Ouvrir(horloge, dossier);
            var ouverture = partie.PrendreLOuverture();
            Assert.That(ouverture, Is.Not.Null);
            Assert.That(ouverture.Absence.SecondesAbsentes, Is.EqualTo(2 * 3600));
            Assert.That(ouverture.Lieux, Is.Not.Null);
            Assert.That(partie.PrendreLOuverture(), Is.Null);
        });

        [Test, Description("les succès tombés pendant l'absence de l'ouverture sont gardés pour le journal")]
        public void Les_succes_de_l_ouverture_sont_gardes() => DansUnDossier(dossier =>
        {
            var horloge = new HorlogeFigee(DEPART);
            var avant = new Partie(horloge, EtatDeTravail.Creer());
            avant.Sauvegarder(dossier);
            var dernier = avant.DernierInstantMs;
            horloge.AvancerMs(8 * 3_600_000L);
            var charge = Persistance.Charger(dossier, horloge);
            var attendus = HorsLigne.Crediter(charge.Etat, charge.DernierInstantMs, horloge.MaintenantMs()).Declenches ?? new string[0];
            Assume.That(attendus, Is.Not.Empty, "l'état de travail doit faire tomber un succès pendant huit heures");
            var ouverture = Partie.Ouvrir(horloge, dossier).PrendreLOuverture();
            Assert.That(ouverture.Succes, Is.EqualTo(attendus));
            Assert.That(ouverture.Absence.Succes, Is.EqualTo(attendus.Count));
        });

        [Test, Description("le journal suit la redirection de la sauvegarde : un atelier n'écrit pas dans celui du joueur")]
        public void Le_journal_suit_la_redirection_de_la_sauvegarde() => DansUnDossier(dossier =>
        {
            try
            {
                ServicesDePartie.RedirigerLaSauvegarde(dossier);
                Assert.That(Path.GetDirectoryName(JournalSurDisque.Chemin(Boucle.DossierDeSauvegarde())), Is.EqualTo(dossier));
                Assert.That(Path.GetFileName(JournalSurDisque.Chemin(dossier)), Is.EqualTo("journal.jsonl"));
            }
            finally { ServicesDePartie.Oublier(); }
        });
    
        [Test, Description("réinitialiser rend une partie neuve, et garde une copie relisible de l'ancienne")]
        public void Reinitialiser_rend_une_partie_neuve_et_garde_une_copie() => DansUnDossier(dossier =>
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge, EtatAise());
            partie.Creuser();
            var avant = partie.Etat;
            var ecoute = new Ecoute(partie);

            horloge.AvancerMs(5000);
            var copie = partie.Reinitialiser(dossier);

            AssertEtatsIdentiques(partie.Etat, Partie.NouvelEtat(horloge));
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));
            Assert.That(partie.AAnnoncer, Is.Empty);
            Assert.That(partie.Retour, Is.Null);

            Assert.That(copie, Is.Not.Null);
            Assert.That(Path.GetFileName(copie), Does.StartWith("idlepond.avant-reinitialisation-"));
            Directory.CreateDirectory(Path.Combine(dossier, "copie"));
            File.Copy(copie, Persistance.CheminDeLaSauvegarde(Path.Combine(dossier, "copie")));
            AssertEtatsIdentiques(Persistance.Charger(Path.Combine(dossier, "copie"), horloge).Etat, avant);

            AssertEtatsIdentiques(Persistance.Charger(dossier, horloge).Etat, partie.Etat);
        });

        [Test, Description("#137 : importer un fichier suit le chemin d'un code, copie et annonce comprises")]
        public void Importer_un_fichier_remplace_la_partie_et_garde_une_copie() => DansUnDossier(dossier =>
        {
            var horloge = new HorlogeFigee(DEPART);
            var ailleurs = new Partie(horloge, EtatAise());
            ailleurs.Creuser();
            var (texte, nom) = ailleurs.ExporterEnFichier();
            Assert.That(nom, Does.StartWith("idlepond-partie-").And.EndsWith(".json"));

            var partie = new Partie(horloge, EtatDeTravail.Creer());
            var avant = partie.Etat;
            Assert.That(partie.ExaminerUnFichier(texte).Reussi, Is.True);
            Assert.That(partie.Etat, Is.SameAs(avant), "examiner ne remplace rien");
            Assert.That(Directory.Exists(dossier) ? Directory.GetFiles(dossier) : Array.Empty<string>(), Is.Empty, "examiner n'écrit rien");

            var refuse = partie.ImporterUnFichier("bonjour", dossier);
            Assert.That(refuse.Reussi, Is.False);
            Assert.That(partie.Etat, Is.SameAs(avant));

            var import = partie.ImporterUnFichier(texte, dossier);

            Assert.That(import.Reussi, Is.True, import.Refus);
            AssertEtatsIdentiques(partie.Etat, ailleurs.Etat);
            Assert.That(partie.AAnnoncer, Is.EqualTo(new[] { Partie.ANNONCE_D_IMPORT_DE_FICHIER }));
            Assert.That(Directory.GetFiles(dossier, "idlepond.avant-import-*.json").Length, Is.EqualTo(1));
        });

        [Test, Description("importer un code remplace la partie, garde une copie de l'ancienne, et s'annonce")]
        public void Importer_un_code_remplace_la_partie_et_garde_une_copie() => DansUnDossier(dossier =>
        {
            var horloge = new HorlogeFigee(DEPART);
            var ailleurs = new Partie(horloge, EtatAise());
            ailleurs.Creuser();
            var code = ailleurs.Exporter();

            var partie = new Partie(horloge, EtatDeTravail.Creer());
            var avant = partie.Etat;
            var ecoute = new Ecoute(partie);
            horloge.AvancerMs(5000);

            var import = partie.Importer(code, dossier);

            Assert.That(import.Reussi, Is.True, import.Refus);
            AssertEtatsIdentiques(partie.Etat, ailleurs.Etat);
            Assert.That(ecoute.Changements, Has.Count.EqualTo(1));
            Assert.That(partie.AAnnoncer, Is.EqualTo(new[] { Partie.ANNONCE_D_IMPORT }));
            Assert.That(partie.DernierInstantMs, Is.EqualTo(DEPART + 5000), "l'absence ne court qu'à partir de l'import");
            AssertEtatsIdentiques(Persistance.Charger(dossier, horloge).Etat, partie.Etat);

            var copies = Directory.GetFiles(dossier, "idlepond.avant-import-*.json");
            Assert.That(copies.Length, Is.EqualTo(1));
            Directory.CreateDirectory(Path.Combine(dossier, "copie"));
            File.Copy(copies[0], Persistance.CheminDeLaSauvegarde(Path.Combine(dossier, "copie")));
            AssertEtatsIdentiques(Persistance.Charger(Path.Combine(dossier, "copie"), horloge).Etat, avant);
        });

        [Test, Description("un code refusé ne touche ni à la partie ni au disque")]
        public void Un_code_refuse_ne_touche_a_rien() => DansUnDossier(dossier =>
        {
            var partie = new Partie(new HorlogeFigee(DEPART), EtatAise());
            var avant = partie.Etat;
            var ecoute = new Ecoute(partie);

            var import = partie.Importer("pas un code", dossier);

            Assert.That(import.Reussi, Is.False);
            Assert.That(partie.Etat, Is.SameAs(avant));
            Assert.That(ecoute.Changements, Is.Empty);
            Assert.That(Directory.Exists(dossier), Is.False, "rien n'a été écrit");
        });

        [Test, Description("une partie reprise d'une copie de secours le dit au joueur")]
        public void Une_partie_reprise_d_une_copie_s_annonce() => DansUnDossier(dossier =>
        {
            var horloge = new HorlogeFigee(DEPART);
            var partie = new Partie(horloge, EtatAise());
            partie.Sauvegarder(dossier);
            horloge.AvancerMs(10_000);
            partie.Sauvegarder(dossier);
            File.WriteAllText(Persistance.CheminDeLaSauvegarde(dossier), "{ tronqué");

            var rouverte = Partie.Ouvrir(horloge, dossier);

            Assert.That(rouverte.AAnnoncer, Does.Contain(Partie.ANNONCE_DE_SECOURS));
            Assert.That(Partie.Ouvrir(new HorlogeFigee(DEPART), Path.Combine(dossier, "vide")).AAnnoncer,
                Does.Not.Contain(Partie.ANNONCE_DE_SECOURS));
        });

        [Test, Description("réinitialiser sans aucune sauvegarde sur le disque ne lève pas")]
        public void Reinitialiser_sans_sauvegarde_ne_leve_pas() => DansUnDossier(dossier =>
        {
            var partie = new Partie(new HorlogeFigee(DEPART), EtatAise());
            Assert.DoesNotThrow(() => partie.Reinitialiser(dossier));
            Assert.That(File.Exists(Persistance.CheminDeLaSauvegarde(dossier)), Is.True);
        });
    }
}
