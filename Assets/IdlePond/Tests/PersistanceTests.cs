using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Versionnage de save et aller-retour Decimal (§10, §12 jalon v0.1).
    ///
    /// Rétrofiter un versionnage sur des saves existantes coûte un wipe : le champ et la
    /// chaîne de migrations existent dès la v1, même vides. Les tests des migrations
    /// v1 → v7 du TypeScript disparaissent avec elles (spec §3) : la sauvegarde Unity
    /// repart en version 1.
    ///
    /// Les dossiers sont temporaires et jetés à la fin : aucun test ne touche à un
    /// dossier du joueur.
    /// </summary>
    public class PersistanceTests
    {
        static readonly HorlogeFigee Horloge2026 = new HorlogeFigee(1_790_000_000_000L);

        /// Joue `corps` dans un dossier neuf, puis le supprime, quoi qu'il arrive.
        static void DansUnDossier(Action<string> corps)
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-tests-" + Guid.NewGuid().ToString("N"));
            try { corps(dossier); }
            finally { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }
        }

        static void AssertEtatsIdentiques(EtatJeu obtenu, EtatJeu attendu) =>
            Comparateur.ComparerATolerance(Instantane.De(obtenu), Instantane.De(attendu), 0);

        /// Un état qui porte un peu de tout : succès, amélioration, renaissances, télémétrie.
        static EtatJeu EtatRiche()
        {
            var etat = EtatDeTravail.Creer();
            var resultat = Reducteur.TickDetaille(etat, 3600);
            etat = RegleDesSucces.EnregistrerIntervalleDeSucces(resultat.Etat, resultat.Declenches);
            etat = Renaissance.Renaitre(etat);
            etat = etat with { Permanent = etat.Permanent with { Souffle = Decimal.Parse("1.2345678901234567e30") } };
            etat = Reducteur.AcheterUneAmelioration(etat, AmeliorationsDeRenaissance.Toutes[0].Id);
            return Reducteur.Tick(etat, 61.5);
        }

        [Test, Description("l’expédition en cours et les reliques font l’aller-retour de la save")]
        public void Une_expedition_et_des_reliques_font_l_aller_retour()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with
            {
                Cycle = etat.Cycle with
                {
                    Expedition = new EtatExpedition("chabot", "gour", 1234.5, Decimal.Parse("4.2e6")),
                    Reliques = new[] { "relique-gour-1" },
                },
                Permanent = etat.Permanent with { ReliquesTrouvees = new[] { "relique-gour-1", "relique-noue-1" } },
            };

            var retour = Persistance.Deserialiser(Persistance.Serialiser(etat), Reducteur.EtatInitial(0));

            Assert.That(retour.Cycle.Expedition.Espece, Is.EqualTo("chabot"));
            Assert.That(retour.Cycle.Expedition.Assise, Is.EqualTo("gour"));
            Assert.That(retour.Cycle.Expedition.SecondesRestantes, Is.EqualTo(1234.5));
            Assert.That(retour.Cycle.Expedition.ManaPromis.ToString(), Is.EqualTo(Decimal.Parse("4.2e6").ToString()));
            Assert.That(retour.Cycle.Reliques, Is.EqualTo(new[] { "relique-gour-1" }));
            Assert.That(retour.Permanent.ReliquesTrouvees, Is.EqualTo(new[] { "relique-gour-1", "relique-noue-1" }));
        }

        [Test, Description("ticket #32 : les rangs des bonus de lieu font l’aller-retour de la save")]
        public void Les_bonus_de_lieu_font_l_aller_retour()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with
            {
                Cycle = etat.Cycle with
                {
                    PaliersOuverts = 9,
                    Bonus = new Dictionary<string, int> { ["noue-vase"] = 3, ["gour-courant"] = 1 },
                },
            };

            var retour = Persistance.Deserialiser(Persistance.Serialiser(etat), Reducteur.EtatInitial(0));

            Assert.That(Economie.RangDeBonus(retour, "noue-vase"), Is.EqualTo(3));
            Assert.That(Economie.RangDeBonus(retour, "gour-courant"), Is.EqualTo(1));
        }

        [Test, Description("2026-12-27 : une vieille save perd ses réductions de prix et ses techniques sans bruit, et garde le reste")]
        public void Une_vieille_save_perd_ses_reductions_sans_bruit()
        {
            var save = Persistance.Serialiser(Reducteur.EtatInitial(1));
            ((JObject)save.Contenu["cycle"])["bonus"] = new JObject { ["noue-vase"] = 3, ["gour-roche-tendre"] = 1, ["technique-pelle"] = 2 };
            ((JObject)save.Contenu["permanent"])["bonusAchetes"] = new JArray("technique-pelle", "noue-vase", "gour-roche-tendre");
            ((JObject)save.Contenu["permanent"])["noeudsTechnique"] = new JArray("renaissance-chemin-connu");

            var retour = Persistance.Deserialiser(save, Reducteur.EtatInitial(0));

            Assert.That(retour.Cycle.Bonus, Is.EqualTo(new Dictionary<string, int> { ["noue-vase"] = 3 }));
            Assert.That(retour.Permanent.BonusAchetes, Is.EqualTo(new[] { "noue-vase" }));
            Assert.That(retour.Permanent.NoeudsTechnique, Has.Member("renaissance-chemin-connu"));
            // « Le chemin connu » rachète la vie passée : il ne bute pas sur un bonus retiré.
            var riche = retour with { Cycle = retour.Cycle with { ManaCourant = Decimal.Parse("1e9") } };
            Assert.DoesNotThrow(() => Automatismes.Appliquer(riche));
        }

        [Test, Description("une expédition vers une espèce ou un lieu inconnus est une expédition absente")]
        public void Une_expedition_inconnue_se_charge_absente()
        {
            foreach (var (espece, lieu) in new[] { ("brochet-fantome", "gour"), ("chabot", "lieu-fantome") })
            {
                var etat = Reducteur.EtatInitial(1);
                etat = etat with { Cycle = etat.Cycle with { Expedition = new EtatExpedition(espece, lieu, 600, Decimal.Parse("1e3")) } };
                var retour = Persistance.Deserialiser(Persistance.Serialiser(etat), Reducteur.EtatInitial(0));
                Assert.That(retour.Cycle.Expedition, Is.Null, espece + " → " + lieu);
                // Et le pas suivant ne lève pas.
                Assert.DoesNotThrow(() => Reducteur.Tick(retour, 3600));
            }
        }

        [Test, Description("une save d’avant les expéditions se charge sans expédition ni relique")]
        public void Une_save_d_avant_les_expeditions_se_charge_sans_rien()
        {
            var save = Persistance.Serialiser(Reducteur.EtatInitial(1));
            ((JObject)save.Contenu["cycle"]).Remove("expedition");
            ((JObject)save.Contenu["cycle"]).Remove("reliques");
            ((JObject)save.Contenu["permanent"]).Remove("reliquesTrouvees");

            var retour = Persistance.Deserialiser(save, Reducteur.EtatInitial(0));

            Assert.That(retour.Cycle.Expedition, Is.Null);
            Assert.That(retour.Cycle.Reliques, Is.Empty);
            Assert.That(retour.Permanent.ReliquesTrouvees, Is.Empty);
        }

        [Test, Description("le réglage n’est PAS persisté : il appartient à la version du jeu, pas à la partie")]
        public void Le_reglage_n_est_PAS_persiste()
        {
            // R41. Un réglage persisté figerait l'ancienne courbe dans les saves
            // existantes au moment même où l'on recalibre — et le jour où la croissance du
            // séjour change de valeur, une partie en cours doit suivre.
            Assert.That(Constantes.REGLAGE_CANONIQUE.CroissanceDuSejourParPalier, Is.GreaterThan(0.0));
            var regle = Reducteur.EtatInitial(1) with { Reglage = new Reglage(1.5) };
            var save = Persistance.Serialiser(regle);
            Assert.That(save.Contenu.ToString(), Does.Not.Contain("croissanceDuSejour"));
            Assert.That(Persistance.Deserialiser(save, Reducteur.EtatInitial(1)).Reglage, Is.EqualTo(Constantes.REGLAGE_CANONIQUE));
        }

        [Test, Description("un Decimal fait l’aller-retour à l’exact")]
        public void Un_Decimal_fait_l_aller_retour_a_l_exact()
        {
            var valeurs = new[]
            {
                new Decimal(0),
                new Decimal(1),
                Decimal.Parse("1.2345678901234567e30"),
                new Decimal(2.4).Pow(61),
                new Decimal(1).Div(3),
            };
            foreach (var valeur in valeurs)
            {
                var retour = Persistance.DeserialiserDecimal(new JValue(Persistance.SerialiserDecimal(valeur)), new Decimal(-1));
                Assert.That(retour.Eq(valeur), Is.True, $"{valeur} n'est pas revenu identique");
            }
        }

        [Test, Description("un Decimal illisible retombe sur le repli plutôt que sur NaN")]
        public void Un_Decimal_illisible_retombe_sur_le_repli_plutot_que_sur_NaN()
        {
            Assert.That(Persistance.DeserialiserDecimal(null, new Decimal(7)).Eq(7), Is.True);
            Assert.That(Persistance.DeserialiserDecimal(new JObject(), new Decimal(7)).Eq(7), Is.True);
            Assert.That(Persistance.DeserialiserDecimal(new JValue("pas un nombre"), new Decimal(7)).Eq(7), Is.True);
            Assert.That(Persistance.DeserialiserDecimal(new JValue("NaN"), new Decimal(7)).Eq(7), Is.True);
        }

        [Test, Description("un état complet survit à un aller-retour par JSON")]
        public void Un_etat_complet_survit_a_un_aller_retour_par_JSON()
        {
            var depart = EtatRiche();
            Assert.That(depart.Permanent.Succes, Is.Not.Empty, "l'état d'essai doit porter des succès");
            Assert.That(depart.Permanent.AmeliorationsDeRenaissance, Is.Not.Empty);
            Assert.That(depart.Telemetrie.Cycles, Is.Not.Empty);

            var texte = Persistance.ComposerLeFichier(Persistance.Serialiser(depart), 42).ToString();
            var racine = JObject.Parse(texte);
            var retour = Persistance.Deserialiser(new SaveSerialisee((int)racine["versionSave"], (JObject)racine["contenu"]), Reducteur.EtatInitial(0));
            AssertEtatsIdentiques(retour, depart);
            Assert.That(retour.Prng, Is.EqualTo(depart.Prng));
        }

        [Test, Description("un état complet survit à un aller-retour par le fichier")]
        public void Un_etat_complet_survit_a_un_aller_retour_par_le_fichier()
        {
            DansUnDossier(dossier =>
            {
                var depart = EtatRiche();
                Persistance.Sauvegarder(dossier, depart, 123_456_789_012L);
                var charge = Persistance.Charger(dossier, Horloge2026);
                Assert.That(charge.NouvellePartie, Is.False);
                Assert.That(charge.FichierMisDeCote, Is.Null);
                AssertEtatsIdentiques(charge.Etat, depart);
            });
        }

        [Test, Description("les doubles font l’aller-retour au bit près, sous n’importe quelle culture")]
        public void Les_doubles_font_l_aller_retour_au_bit_pres()
        {
            // Persistés en chaînes : un nombre JSON passerait par le `double.Parse` du runtime,
            // pas toujours correctement arrondi sur le Mono d'Unity.
            var etat = Reducteur.EtatInitial(1);
            var tordu = etat with
            {
                TempsJeuSecondes = 0.1 + 0.2,
                Cycle = etat.Cycle with { AcquisDeSejour = 1.0 / 3.0, DureeSecondes = Math.PI * 1e7 },
            };
            var anterieure = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
                var save = Persistance.Serialiser(tordu);
                var texte = save.Contenu.ToString();
                var retour = Persistance.Deserialiser(new SaveSerialisee(1, JObject.Parse(texte)), Reducteur.EtatInitial(9));
                Assert.That(retour.TempsJeuSecondes.Equals(tordu.TempsJeuSecondes), Is.True);
                Assert.That(retour.Cycle.AcquisDeSejour.Equals(tordu.Cycle.AcquisDeSejour), Is.True);
                Assert.That(retour.Cycle.DureeSecondes.Equals(tordu.Cycle.DureeSecondes), Is.True);
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = anterieure; }
        }

        [Test, Description("la save porte une version et la chaîne de migrations existe")]
        public void La_save_porte_une_version_et_la_chaine_de_migrations_existe()
        {
            var save = Persistance.Serialiser(Reducteur.EtatInitial(1));
            Assert.That(save.VersionSave, Is.EqualTo(Constantes.VERSION_SAVE));
            Assert.That(Constantes.VERSION_SAVE, Is.EqualTo(4));
            Assert.That(Persistance.MIGRATIONS.Keys, Is.EquivalentTo(new[] { 1, 2, 3 }));
            Assert.That(() => { Persistance.Migrer(save); }, Throws.Nothing);
        }

        [Test, Description("une save v1 retrouve ses insufflations en améliorations de renaissance, rangs intacts")]
        public void Une_save_v1_retrouve_ses_insufflations_en_ameliorations_de_renaissance()
        {
            var riche = Reducteur.EtatInitial(0) with
            {
                Permanent = Reducteur.EtatInitial(0).Permanent with
                {
                    AmeliorationsDeRenaissance = new Dictionary<string, int>
                    {
                        [AmeliorationsDeRenaissance.GLOBALE_ID] = 3,
                        [AmeliorationsDeRenaissance.CibleeDe("vairon").Id] = 2,
                    },
                },
            };
            // Une save v1 : la même, écrite avec l'ancien vocabulaire.
            var contenu = Persistance.Serialiser(riche).Contenu;
            var permanent = (JObject)contenu["permanent"];
            var v1 = new JObject();
            foreach (var paire in ((JObject)permanent["ameliorations"]).Properties())
                v1[Persistance.PREFIXE_V1_DES_AMELIORATIONS + paire.Name.Substring("amelioration-".Length)] = paire.Value;
            permanent.Remove("ameliorations");
            permanent[Persistance.CLEF_V1_DES_AMELIORATIONS] = v1;

            var retour = Persistance.Deserialiser(new SaveSerialisee(1, contenu), Reducteur.EtatInitial(0));

            Assert.That(retour.Permanent.AmeliorationsDeRenaissance, Is.EquivalentTo(riche.Permanent.AmeliorationsDeRenaissance));
            Assert.That(retour.VersionSave, Is.EqualTo(Constantes.VERSION_SAVE));
        }

        [Test, Description("#164 : une save v2 qui savait la file sans les galeries garde son rang 3, qui est désormais les galeries")]
        public void Une_save_v2_qui_savait_la_file_recoit_les_galeries_a_son_rang()
        {
            EtatJeu Sachant(params string[] noeuds) => Reducteur.EtatInitial(0) with
            {
                Permanent = Reducteur.EtatInitial(0).Permanent with { NoeudsTechnique = noeuds },
            };
            IReadOnlyList<string> Relu(EtatJeu etat) =>
                Persistance.Deserialiser(new SaveSerialisee(2, Persistance.Serialiser(etat).Contenu), Reducteur.EtatInitial(0)).Permanent.NoeudsTechnique;

            Assert.That(Relu(Sachant("creusement-etaiement", "creusement-drainage", "creusement-file")),
                Is.EqualTo(new[] { "creusement-etaiement", "creusement-drainage", "creusement-galeries" }));
            // Décision A : la file reste sue, en droit hérité, sans points de plus.
            var heritee = Persistance.Deserialiser(new SaveSerialisee(2, Persistance.Serialiser(
                Sachant("creusement-etaiement", "creusement-drainage", "creusement-file")).Contenu), Reducteur.EtatInitial(0));
            Assert.That(heritee.Permanent.NoeudsHerites, Is.EqualTo(new[] { "creusement-file" }));
            Assert.That(Technique.CapacitesDeLArbre(heritee), Does.Contain(CapaciteId.FileDeDescente));
            Assert.That(Technique.CapacitesDeLArbre(heritee), Does.Contain(CapaciteId.CreusementAuto));
            Assert.That(Technique.PointsDisponibles(heritee, BrancheTechnique.Creusement), Is.GreaterThanOrEqualTo(
                Technique.PointsDisponibles(Sachant("creusement-etaiement", "creusement-drainage", "creusement-galeries"), BrancheTechnique.Creusement)),
                "le droit hérité ne coûte aucun point");
            // Les deux déjà sus : rien ne change ; ni l'un ni l'autre : rien non plus.
            Assert.That(Relu(Sachant("creusement-file", "creusement-galeries")), Is.EquivalentTo(new[] { "creusement-file", "creusement-galeries" }));
            Assert.That(Relu(Sachant("creusement-etaiement")), Is.EqualTo(new[] { "creusement-etaiement" }));
        }

        [Test, Description("#164 B et C : une save v2 apprend ses tribus accueillies et ses bonus achetés de ce qu'elle prouve, jamais de la densité")]
        public void Une_save_v2_retrouve_ses_accueils_et_ses_achats_prouves()
        {
            var e = Reducteur.EtatInitial(0);
            var densites = e.Permanent.Densites.ToArray();
            densites[Especes.ParId("loche").Palier] = 3;
            var etat = e with
            {
                Cycle = e.Cycle with
                {
                    Especes = new Dictionary<string, EtatEspece> { ["vairon"] = new EtatEspece(true, 4) },
                    Bonus = new Dictionary<string, int> { ["noue-herbier"] = 2 },
                },
                Permanent = e.Permanent with
                {
                    Densites = densites,
                    EspecesAyantAtteintCent = new[] { "chabot" },
                    Succes = new Dictionary<string, EntreeDeSucces> { ["seuil-epinoche-10"] = new EntreeDeSucces(1, PalierDeVoix.Pente) },
                },
            };
            var contenu = Persistance.Serialiser(etat).Contenu;
            var permanent = (JObject)contenu["permanent"];
            permanent.Remove("tribusAccueillies");
            permanent.Remove("bonusAchetes");
            var relu = Persistance.Deserialiser(new SaveSerialisee(2, contenu), Reducteur.EtatInitial(0));
            Assert.That(relu.Permanent.TribusAccueillies, Is.EqualTo(new[] { "vairon", "epinoche", "chabot" }), "ralliée, seuil 10, cent ; pas la loche au creux chargé");
            Assert.That(relu.Permanent.BonusAchetes, Is.EqualTo(new[] { "noue-herbier" }));
            // Et l'aller-retour en v3 garde tout, pause comprise.
            var enPause = Reducteur.MettreLesAutomatismesEnPause(relu, true);
            var retour = Persistance.Deserialiser(Persistance.Serialiser(enPause), Reducteur.EtatInitial(0));
            Assert.That(retour.Permanent.TribusAccueillies, Is.EqualTo(relu.Permanent.TribusAccueillies));
            Assert.That(retour.Permanent.BonusAchetes, Is.EqualTo(relu.Permanent.BonusAchetes));
            Assert.That(retour.Permanent.AutomatismesEnPause, Is.True);
        }

        [Test, Description("2026-12-23 : v3 → v4, le Souffle mis dans « Apprendre à porter » revient, le rang tombe à 0")]
        public void La_migration_rembourse_le_sejour()
        {
            Assume.That(Constantes.CONTENANCE_ACTIVE, Is.False);
            var etat = Reducteur.EtatInitial(0);
            etat = etat with
            {
                Permanent = etat.Permanent with
                {
                    Souffle = new Decimal(7),
                    AmeliorationsDeRenaissance = new Dictionary<string, int>
                    {
                        [AmeliorationsDeRenaissance.SEJOUR_ID] = 2,
                        [AmeliorationsDeRenaissance.GLOBALE_ID] = 3,
                    },
                },
            };
            var relu = Persistance.Deserialiser(new SaveSerialisee(3, Persistance.Serialiser(etat).Contenu), Reducteur.EtatInitial(0));
            var paye = Constantes.SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR * (1 + Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR);
            Assert.That(relu.Permanent.Souffle.ToNumber(), Is.EqualTo(7 + paye).Within(1e-9));
            Assert.That(relu.Permanent.AmeliorationsDeRenaissance.ContainsKey(AmeliorationsDeRenaissance.SEJOUR_ID), Is.False);
            Assert.That(relu.Permanent.AmeliorationsDeRenaissance[AmeliorationsDeRenaissance.GLOBALE_ID], Is.EqualTo(3), "les autres rangs ne bougent pas");
            // Une save déjà en v4 ne rembourse pas deux fois.
            var encore = Persistance.Deserialiser(Persistance.Serialiser(relu), Reducteur.EtatInitial(0));
            Assert.That(encore.Permanent.Souffle.ToNumber(), Is.EqualTo(7 + paye).Within(1e-9));
        }

        [Test, Description("v3 → v4 : un rang de séjour démesuré (save importée) est borné au dernier rang vendu")]
        public void Le_remboursement_du_sejour_est_borne()
        {
            Assume.That(Constantes.CONTENANCE_ACTIVE, Is.False);
            var contenu = Persistance.Serialiser(Reducteur.EtatInitial(0)).Contenu;
            contenu["permanent"]["souffle"] = Persistance.SerialiserDecimal(Decimal.Zero);
            contenu["permanent"]["ameliorations"] = new JObject { [AmeliorationsDeRenaissance.SEJOUR_ID] = int.MaxValue };
            var relu = Persistance.Deserialiser(new SaveSerialisee(3, contenu), Reducteur.EtatInitial(0));
            var attendu = Decimal.Zero;
            for (var k = 0; k < Constantes.RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR; k++)
                attendu = attendu.Add(new Decimal(Constantes.SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR).Mul(Decimal.Pow(Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR, k)));
            Assert.That(relu.Permanent.Souffle.ToNumber(), Is.EqualTo(attendu.ToNumber()).Within(attendu.ToNumber() * 1e-9));
        }

        [Test, Description("2026-12-23 : Tout effacer prend tout ce que le jeu écrit, et laisse les exports du joueur")]
        public void Tout_effacer_ne_laisse_que_les_exports()
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-tout-effacer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dossier);
            try
            {
                var duJeu = new[]
                {
                    "idlepond.json", "idlepond.json.tmp", "idlepond.secours-1.json", "idlepond.avant-import-20261223-120000.json",
                    "idlepond.avant-reinitialisation-20261223-120000.json", "reglages.json", "reglages.json.tmp",
                    "regard.json", "regard.json.tmp", "journal.jsonl", "telemetrie.jsonl", "idlepond-releve-20261223-1200.json",
                };
                var export = Persistance.NomDuFichierExporte(1_800_000_000_000);
                var aGarder = new[] { export, "notes.txt" };
                foreach (var nom in duJeu) File.WriteAllText(Path.Combine(dossier, nom), "x");
                foreach (var nom in aGarder) File.WriteAllText(Path.Combine(dossier, nom), "x");

                Assert.That(Persistance.ToutEffacer(dossier), Is.EqualTo(duJeu.Length));
                Assert.That(Directory.GetFiles(dossier).Select(Path.GetFileName).OrderBy(n => n), Is.EqualTo(aGarder.OrderBy(n => n)));
            }
            finally { Directory.Delete(dossier, true); }
        }

        [Test, Description("une save d’une version inconnue refuse de se charger en silence")]
        public void Une_save_d_une_version_inconnue_refuse_de_se_charger_en_silence()
        {
            // Une version SANS migration déclarée. Un trou dans la chaîne doit crier, pas
            // charger à moitié : rétrofiter un versionnage coûte un wipe, mais charger une
            // save qu'on ne sait pas lire en coûte un aussi.
            var save = new SaveSerialisee(-1, new JObject());
            var ex = Assert.Throws<InvalidOperationException>(() => Persistance.Migrer(save));
            Assert.That(ex.Message, Does.Match("Migration de save manquante"));
        }

        [Test, Description("une save plus récente que le jeu refuse de se charger à moitié")]
        public void Une_save_plus_recente_que_le_jeu_refuse_de_se_charger_a_moitie()
        {
            var save = new SaveSerialisee(Constantes.VERSION_SAVE + 1, new JObject());
            Assert.Throws<InvalidOperationException>(() => Persistance.Migrer(save));
        }

        [Test, Description("un champ inconnu est ignoré")]
        public void Un_champ_inconnu_est_ignore()
        {
            var depart = EtatRiche();
            var racine = Persistance.ComposerLeFichier(Persistance.Serialiser(depart), 1);
            racine["unChampDeLAvenir"] = "peu importe";
            var contenu = (JObject)racine["contenu"];
            contenu["cycle"]["unAutreChamp"] = 12;
            contenu["permanent"]["especes-fantomes"] = new JArray("x");
            contenu["permanent"]["succes"]["succes-qui-n-existe-pas"] = new JObject { ["obtenuAuCycle"] = 0, ["registre"] = "pente" };
            contenu["reglage"] = new JObject { ["croissanceDuSejourParPalier"] = 9 };

            // Une save du format courant : les migrations (v3 → v4 réécrit les densités) n'y jouent pas.
            var retour = Persistance.Deserialiser(new SaveSerialisee(Constantes.VERSION_SAVE, contenu), Reducteur.EtatInitial(0));
            AssertEtatsIdentiques(retour, depart);
            Assert.That(retour.Permanent.Succes.ContainsKey("succes-qui-n-existe-pas"), Is.False);
        }

        [Test, Description("un champ absent est remis à sa valeur par défaut")]
        public void Un_champ_absent_est_remis_a_sa_valeur_par_defaut()
        {
            var repli = Reducteur.EtatInitial(77, Assises.PALIERS_LIVRES);
            var contenu = Persistance.Serialiser(EtatRiche()).Contenu;
            ((JObject)contenu["cycle"]).Remove("niveauDuHeros");
            ((JObject)contenu["permanent"]).Remove("souffle");
            ((JObject)contenu["permanent"]).Remove("ameliorations");
            contenu.Remove("telemetrie");
            contenu.Remove("prng");

            var retour = Persistance.Deserialiser(new SaveSerialisee(1, contenu), repli);
            Assert.That(retour.Cycle.NiveauDuHeros, Is.EqualTo(repli.Cycle.NiveauDuHeros));
            Assert.That(retour.Permanent.Souffle.Eq(repli.Permanent.Souffle), Is.True);
            Assert.That(retour.Permanent.AmeliorationsDeRenaissance, Is.Empty);
            Assert.That(retour.Telemetrie.Cycles, Is.Empty);
            Assert.That(retour.Prng, Is.EqualTo(repli.Prng));
            // Ce que la save portait reste lu : un champ absent n'en emporte pas d'autres.
            Assert.That(retour.Permanent.NombreDeRenaissances, Is.EqualTo(1));
            Assert.That(retour.Permanent.Succes, Is.Not.Empty);
        }

        [Test, Description("une save vide se charge sur la partie neuve")]
        public void Une_save_vide_se_charge_sur_la_partie_neuve()
        {
            var repli = Reducteur.EtatInitial(5, Assises.PALIERS_LIVRES);
            var retour = Persistance.Deserialiser(new SaveSerialisee(1, new JObject()), repli);
            AssertEtatsIdentiques(retour, repli);
        }

        [Test, Description("sans fichier, le chargement rend une nouvelle partie")]
        public void Sans_fichier_le_chargement_rend_une_nouvelle_partie()
        {
            DansUnDossier(dossier =>
            {
                var charge = Persistance.Charger(dossier, Horloge2026);
                Assert.That(charge.NouvellePartie, Is.True);
                Assert.That(charge.FichierMisDeCote, Is.Null);
                Assert.That(charge.DernierInstantMs, Is.EqualTo(Horloge2026.MaintenantMs()));
                Assert.That(charge.Etat.LimiteDeContenu, Is.EqualTo(Assises.PALIERS_LIVRES));
                Assert.That((long)charge.Etat.Prng.Graine, Is.EqualTo(Horloge.GrainePourNouvellePartie(Horloge2026)));
            });
        }

        [Test, Description("dernierInstantMs est écrit à côté de l’état et relu")]
        public void DernierInstantMs_est_ecrit_a_cote_de_l_etat_et_relu()
        {
            DansUnDossier(dossier =>
            {
                Persistance.Sauvegarder(dossier, EtatRiche(), 1_234_567_890_123L);
                var racine = JObject.Parse(File.ReadAllText(Persistance.CheminDeLaSauvegarde(dossier)));
                Assert.That((long)racine["dernierInstantMs"], Is.EqualTo(1_234_567_890_123L));
                Assert.That((int)racine["versionSave"], Is.EqualTo(Constantes.VERSION_SAVE));
                Assert.That(Persistance.Charger(dossier, Horloge2026).DernierInstantMs, Is.EqualTo(1_234_567_890_123L));
            });
        }

        [Test, Description("une save illisible démarre une nouvelle partie et le fichier est mis de côté")]
        public void Une_save_illisible_demarre_une_nouvelle_partie_et_le_fichier_est_mis_de_cote()
        {
            var illisibles = new[]
            {
                "{ ceci n'est pas du JSON",
                "",
                "[1, 2, 3]",
                "{ \"contenu\": {} }",
                "{ \"versionSave\": 99, \"contenu\": {} }",
                "{ \"versionSave\": -4, \"contenu\": {} }",
                "{ \"versionSave\": 1, \"contenu\": [] }",
            };
            foreach (var texte in illisibles)
            {
                DansUnDossier(dossier =>
                {
                    Directory.CreateDirectory(dossier);
                    var chemin = Persistance.CheminDeLaSauvegarde(dossier);
                    File.WriteAllText(chemin, texte);

                    var charge = Persistance.Charger(dossier, Horloge2026);

                    Assert.That(charge.NouvellePartie, Is.True, texte);
                    Assert.That(charge.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(0), texte);
                    Assert.That(File.Exists(chemin), Is.False, "le fichier fautif ne doit plus être à sa place : " + texte);
                    Assert.That(charge.FichierMisDeCote, Is.Not.Null, texte);
                    Assert.That(Path.GetFileName(charge.FichierMisDeCote), Does.Match(@"^idlepond\.corrompue-\d{8}-\d{9}\.json$"), texte);
                    Assert.That(File.ReadAllText(charge.FichierMisDeCote), Is.EqualTo(texte), "le contenu est conservé, pas écrasé");
                });
            }
        }

        [Test, Description("deux saves illisibles ne s’écrasent pas entre elles")]
        public void Deux_saves_illisibles_ne_s_ecrasent_pas_entre_elles()
        {
            DansUnDossier(dossier =>
            {
                Directory.CreateDirectory(dossier);
                var chemin = Persistance.CheminDeLaSauvegarde(dossier);
                File.WriteAllText(chemin, "premiere");
                var premiere = Persistance.Charger(dossier, Horloge2026).FichierMisDeCote;
                File.WriteAllText(chemin, "seconde");
                var seconde = Persistance.Charger(dossier, Horloge2026).FichierMisDeCote;

                Assert.That(seconde, Is.Not.EqualTo(premiere));
                Assert.That(File.ReadAllText(premiere), Is.EqualTo("premiere"));
                Assert.That(File.ReadAllText(seconde), Is.EqualTo("seconde"));
            });
        }

        [Test, Description("l’écriture passe par un fichier temporaire, puis un remplacement")]
        public void L_ecriture_passe_par_un_fichier_temporaire_puis_un_remplacement()
        {
            DansUnDossier(dossier =>
            {
                var chemin = Persistance.CheminDeLaSauvegarde(dossier);
                var premier = EtatRiche();
                Persistance.Sauvegarder(dossier, premier, 1);
                Assert.That(Directory.GetFiles(dossier).Select(Path.GetFileName), Is.EqualTo(new[] { Persistance.NOM_DU_FICHIER }),
                    "aucun fichier temporaire ne reste après l'écriture");

                // Une coupure en pleine écriture précédente a laissé un `.tmp` bancal : il ne
                // doit ni être lu à la place de la sauvegarde, ni empêcher la suivante.
                File.WriteAllText(chemin + ".tmp", "{ tronqué");
                var charge = Persistance.Charger(dossier, Horloge2026);
                Assert.That(charge.NouvellePartie, Is.False);
                AssertEtatsIdentiques(charge.Etat, premier);

                var second = Reducteur.Tick(premier, 10);
                Persistance.Sauvegarder(dossier, second, 2);
                AssertEtatsIdentiques(Persistance.Charger(dossier, Horloge2026).Etat, second);
                Assert.That(Directory.GetFiles(dossier).Select(Path.GetFileName).Where(f => !f.StartsWith("idlepond.secours-")),
                    Is.EqualTo(new[] { Persistance.NOM_DU_FICHIER }), "aucun fichier temporaire ne reste");
            });
        }

        /* ─── Les copies de secours (lot 6) ─────────────────────────────────────────*/

        const long HEURE = Persistance.PERIODE_DE_SECOURS_MS;

        /// L'instant écrit dans un fichier de partie : ce qui dit de quand date une copie.
        static long InstantDe(string chemin) => (long)JObject.Parse(File.ReadAllText(chemin))["dernierInstantMs"];

        [Test, Description("la première sauvegarde ne fait pas de copie : il n’y avait rien à copier")]
        public void La_premiere_sauvegarde_ne_fait_pas_de_copie() => DansUnDossier(dossier =>
        {
            Persistance.Sauvegarder(dossier, EtatRiche(), 1_000);
            Assert.That(File.Exists(Persistance.CheminDeSecours(dossier, 0)), Is.False);
        });

        [Test, Description("l’ancienne sauvegarde devient une copie, puis au plus une copie par heure")]
        public void Au_plus_une_copie_de_secours_par_heure() => DansUnDossier(dossier =>
        {
            var etat = EtatRiche();
            Persistance.Sauvegarder(dossier, etat, 1_000);
            Persistance.Sauvegarder(dossier, etat, 11_000);
            var copie = Persistance.CheminDeSecours(dossier, 0);
            Assert.That(InstantDe(copie), Is.EqualTo(1_000), "la copie est la sauvegarde d’avant, pas la nouvelle");

            // Dix secondes, puis presque une heure plus tard : la copie ne bouge pas.
            Persistance.Sauvegarder(dossier, etat, 21_000);
            Persistance.Sauvegarder(dossier, etat, 11_000 + HEURE - 1);
            Assert.That(InstantDe(copie), Is.EqualTo(1_000));
            Assert.That(File.Exists(Persistance.CheminDeSecours(dossier, 1)), Is.False);

            // Une heure après la copie : la suivante, et la première recule d’un rang.
            Persistance.Sauvegarder(dossier, etat, 11_000 + HEURE);
            Assert.That(InstantDe(copie), Is.EqualTo(11_000 + HEURE - 1));
            Assert.That(InstantDe(Persistance.CheminDeSecours(dossier, 1)), Is.EqualTo(1_000));
        });

        [Test, Description("les copies tournent : jamais plus de trois, la plus vieille part")]
        public void Les_copies_tournent_et_la_plus_vieille_part() => DansUnDossier(dossier =>
        {
            var etat = EtatRiche();
            for (var heure = 0; heure <= 5; heure++) Persistance.Sauvegarder(dossier, etat, heure * HEURE);

            var copies = Directory.GetFiles(dossier, "idlepond.secours-*.json");
            Assert.That(copies.Length, Is.EqualTo(Persistance.COPIES_DE_SECOURS));
            Assert.That(Enumerable.Range(0, Persistance.COPIES_DE_SECOURS).Select(r => InstantDe(Persistance.CheminDeSecours(dossier, r))),
                Is.EqualTo(new[] { 4 * HEURE, 3 * HEURE, 2 * HEURE }), "de la plus récente à la plus ancienne");
        });

        [Test, Description("une horloge qui recule fait une copie tout de suite, sans attendre de la rattraper")]
        public void Une_horloge_qui_recule_fait_une_copie() => DansUnDossier(dossier =>
        {
            var etat = EtatRiche();
            Persistance.Sauvegarder(dossier, etat, 10 * HEURE);
            Persistance.Sauvegarder(dossier, etat, 10 * HEURE + 1);
            Persistance.Sauvegarder(dossier, etat, 2 * HEURE);
            Assert.That(InstantDe(Persistance.CheminDeSecours(dossier, 0)), Is.EqualTo(10 * HEURE + 1));
            Assert.That(InstantDe(Persistance.CheminDeSecours(dossier, 1)), Is.EqualTo(10 * HEURE));
        });

        [Test, Description("une sauvegarde illisible est reprise de la copie de secours la plus récente qui se lit")]
        public void Une_save_illisible_est_reprise_de_la_copie_la_plus_recente() => DansUnDossier(dossier =>
        {
            var ancienne = EtatRiche();
            var recente = Reducteur.Tick(ancienne, 600);
            Persistance.Sauvegarder(dossier, ancienne, 1_000);
            Persistance.Sauvegarder(dossier, recente, 1_000 + HEURE);
            Persistance.Sauvegarder(dossier, recente, 1_000 + 2 * HEURE);
            // Copies : -0 = récente (1 h), -1 = ancienne. La plus récente est abîmée elle aussi.
            File.WriteAllText(Persistance.CheminDeSecours(dossier, 0), "{ tronqué");
            File.WriteAllText(Persistance.CheminDeLaSauvegarde(dossier), "{ tronqué aussi");

            var charge = Persistance.Charger(dossier, Horloge2026);

            Assert.That(charge.NouvellePartie, Is.False);
            Assert.That(charge.RepriseDe, Is.EqualTo(Persistance.CheminDeSecours(dossier, 1)));
            Assert.That(charge.DernierInstantMs, Is.EqualTo(1_000), "l’absence court depuis la copie");
            AssertEtatsIdentiques(charge.Etat, ancienne);
            Assert.That(charge.FichierMisDeCote, Is.Not.Null, "la save abîmée est quand même gardée de côté");
        });

        [Test, Description("une sauvegarde absente est reprise du .tmp resté complet (coupure sur WebGL)")]
        public void Une_save_absente_est_reprise_du_tmp_complet() => DansUnDossier(dossier =>
        {
            var etat = EtatRiche();
            Persistance.Sauvegarder(dossier, etat, 5_000);
            var chemin = Persistance.CheminDeLaSauvegarde(dossier);
            File.Move(chemin, chemin + ".tmp");

            var charge = Persistance.Charger(dossier, Horloge2026);

            Assert.That(charge.NouvellePartie, Is.False);
            Assert.That(charge.RepriseDe, Is.EqualTo(chemin + ".tmp"));
            Assert.That(charge.FichierMisDeCote, Is.Null);
            AssertEtatsIdentiques(charge.Etat, etat);
        });

        [Test, Description("une sauvegarde lisible n’est jamais remplacée par une copie")]
        public void Une_save_lisible_n_est_pas_remplacee_par_une_copie() => DansUnDossier(dossier =>
        {
            var ancienne = EtatRiche();
            var recente = Reducteur.Tick(ancienne, 600);
            Persistance.Sauvegarder(dossier, ancienne, 1_000);
            Persistance.Sauvegarder(dossier, recente, 2_000);

            var charge = Persistance.Charger(dossier, Horloge2026);

            Assert.That(charge.RepriseDe, Is.Null);
            AssertEtatsIdentiques(charge.Etat, recente);
        });

        /* ─── Le code de partie (lot 6) ─────────────────────────────────────────────*/

        [Test, Description("un code de partie rend la même partie, et tient sur une ligne")]
        public void Un_code_de_partie_fait_l_aller_retour()
        {
            var etat = EtatRiche();
            var code = Persistance.Exporter(etat, 42);

            Assert.That(code, Does.StartWith(Persistance.PREFIXE_DU_CODE));
            Assert.That(code.Any(char.IsWhiteSpace), Is.False);
            var import = Persistance.Importer(code, Horloge2026);
            Assert.That(import.Reussi, Is.True, import.Refus);
            AssertEtatsIdentiques(import.Etat, etat);
        }

        [Test, Description("un code collé avec des blancs et des retours à la ligne se lit quand même")]
        public void Un_code_colle_avec_des_blancs_se_lit()
        {
            var etat = EtatRiche();
            var code = Persistance.Exporter(etat, 42);
            var abime = "  \n" + code.Substring(0, 30) + "\r\n" + code.Substring(30, 20) + " " + code.Substring(50) + "\n ";

            var import = Persistance.Importer(abime, Horloge2026);

            Assert.That(import.Reussi, Is.True, import.Refus);
            AssertEtatsIdentiques(import.Etat, etat);
        }

        [Test, Description("un code faux est refusé avec sa raison, sans lever")]
        public void Un_code_faux_est_refuse_avec_sa_raison()
        {
            var bon = Persistance.Exporter(EtatRiche(), 42);
            var cas = new (string Code, string Refus)[]
            {
                (null, Textes.Ecran.CODE_VIDE),
                ("   ", Textes.Ecran.CODE_VIDE),
                ("bonjour", Textes.Ecran.CODE_INCONNU),
                (bon.Substring(Persistance.PREFIXE_DU_CODE.Length), Textes.Ecran.CODE_INCONNU),
                (bon.Substring(0, bon.Length / 2), Textes.Ecran.CODE_ABIME),
                (Persistance.PREFIXE_DU_CODE + "@@@", Textes.Ecran.CODE_ABIME),
                (Persistance.PREFIXE_DU_CODE + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{\"versionSave\": 99, \"contenu\": {}}")),
                    Textes.Ecran.CODE_ABIME),
            };
            foreach (var (code, refus) in cas)
            {
                Import import = null;
                Assert.DoesNotThrow(() => import = Persistance.Importer(code, Horloge2026), code);
                Assert.That(import.Reussi, Is.False, code);
                Assert.That(import.Refus, Is.EqualTo(refus), code);
            }
        }

        /* ─── Le fichier de partie (#137) ───────────────────────────────────────────*/

        [Test, Description("#137 : un fichier exporté rend la même partie")]
        public void Un_fichier_de_partie_fait_l_aller_retour()
        {
            var etat = EtatRiche();
            var texte = Persistance.ExporterEnFichier(etat, 42);

            var import = Persistance.ImporterUnFichier(texte, Horloge2026);

            Assert.That(import.Reussi, Is.True, import.Refus);
            AssertEtatsIdentiques(import.Etat, etat);
        }

        [Test, Description("#137 : le fichier exporté est le format de la sauvegarde, et un code gardé dans un fichier se lit")]
        public void Le_fichier_est_le_format_de_la_sauvegarde_et_accepte_un_code()
        {
            var etat = EtatRiche();
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-fichier-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dossier);
            try
            {
                File.WriteAllText(Persistance.CheminDeLaSauvegarde(dossier), Persistance.ExporterEnFichier(etat, 42));
                AssertEtatsIdentiques(Persistance.Charger(dossier, Horloge2026).Etat, etat);
            }
            finally { Directory.Delete(dossier, true); }

            var code = "\uFEFF" + Persistance.Exporter(etat, 42) + "\r\n";
            var import = Persistance.ImporterUnFichier(code, Horloge2026);
            Assert.That(import.Reussi, Is.True, import.Refus);
            AssertEtatsIdentiques(import.Etat, etat);
        }

        [Test, Description("#137 : le nom proposé porte l'horodatage UTC")]
        public void Le_nom_du_fichier_exporte_porte_l_horodatage()
        {
            Assert.That(Persistance.NomDuFichierExporte(0), Is.EqualTo("idlepond-partie-19700101-000000.json"));
        }

        [Test, Description("#137 : un fichier faux est refusé avec sa raison, sans lever")]
        public void Un_fichier_faux_est_refuse_avec_sa_raison()
        {
            var bon = Persistance.ExporterEnFichier(EtatRiche(), 42);
            var cas = new (string Texte, string Refus)[]
            {
                (null, Textes.Ecran.FICHIER_VIDE),
                ("  \n", Textes.Ecran.FICHIER_VIDE),
                ("bonjour", Textes.Ecran.FICHIER_INCONNU),
                (new string('{', Persistance.TAILLE_MAX_D_UN_FICHIER + 1), Textes.Ecran.FICHIER_INCONNU),
                (bon.Substring(0, bon.Length / 2), Textes.Ecran.FICHIER_ABIME),
                ("{\"versionSave\": 99, \"contenu\": {}}", Textes.Ecran.FICHIER_ABIME),
                ("[1, 2]", Textes.Ecran.FICHIER_INCONNU),
                (Persistance.PREFIXE_DU_CODE + "@@@", Textes.Ecran.CODE_ABIME),
            };
            foreach (var (texte, refus) in cas)
            {
                Import import = null;
                Assert.DoesNotThrow(() => import = Persistance.ImporterUnFichier(texte, Horloge2026), texte?.Substring(0, Math.Min(40, texte.Length)));
                Assert.That(import.Reussi, Is.False, texte?.Substring(0, Math.Min(40, texte.Length)));
                Assert.That(import.Refus, Is.EqualTo(refus), texte?.Substring(0, Math.Min(40, texte.Length)));
            }
        }
    }
}
