using System;
using System.IO;
using IdlePond.Jeu;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le relevé envoyé au PC (spec du 2026-12-02) : journal, ancienne télémétrie et partie, en
    /// un seul JSON.
    public class ReleveTests
    {
        const long DEPART = 1_764_673_200_000;

        static void DansUnDossier(Action<string> corps)
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-releve-" + Guid.NewGuid().ToString("N"));
            try { corps(dossier); }
            finally { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }
        }

        [Test, Description("le paquet porte le journal, l'ancienne télémétrie et la partie")]
        public void Le_paquet_porte_journal_ancienne_telemetrie_et_partie() => DansUnDossier(dossier =>
        {
            JournalSurDisque.Ajouter(dossier, new[] { "{\"type\":\"session\"}", "{\"type\":\"minute\"}" });
            File.WriteAllText(Path.Combine(dossier, PaquetDeReleve.ANCIENNE_TELEMETRIE), "{\"renaissances\":1}\n");
            new Partie(new HorlogeFigee(DEPART)).Sauvegarder(dossier);

            var paquet = JObject.Parse(PaquetDeReleve.Construire(dossier, DEPART, "WebGLPlayer", "1080x2400"));
            Assert.That((int)paquet["version"], Is.EqualTo(1));
            Assert.That((long)paquet["envoyeLe"], Is.EqualTo(DEPART));
            Assert.That((string)paquet["plateforme"], Is.EqualTo("WebGLPlayer"));
            Assert.That((string)paquet["ecran"], Is.EqualTo("1080x2400"));
            Assert.That(((JArray)paquet["journal"]).Count, Is.EqualTo(2));
            Assert.That((string)paquet["journal"][1]["type"], Is.EqualTo("minute"));
            Assert.That(((JArray)paquet["telemetrieAncienne"]).Count, Is.EqualTo(1));
            Assert.That(paquet["partie"], Is.InstanceOf<JObject>());
        });

        [Test, Description("un dossier neuf donne un paquet vide, mais valide")]
        public void Un_dossier_neuf_donne_un_paquet_vide_mais_valide() => DansUnDossier(dossier =>
        {
            var paquet = JObject.Parse(PaquetDeReleve.Construire(dossier, DEPART, "WindowsEditor", "800x600"));
            Assert.That(((JArray)paquet["journal"]).Count, Is.EqualTo(0));
            Assert.That(((JArray)paquet["telemetrieAncienne"]).Count, Is.EqualTo(0));
            Assert.That(paquet["partie"].Type, Is.EqualTo(JTokenType.Null));
        });

        [Test, Description("#52 : la mesure des performances part avec le relevé, seulement si elle tourne")]
        public void La_mesure_des_performances_part_avec_le_releve() => DansUnDossier(dossier =>
        {
            Assert.That(JObject.Parse(PaquetDeReleve.Construire(dossier, DEPART, "WebGLPlayer", "1x1")).ContainsKey("performances"), Is.False);
            var mesure = new MesureDesImages();
            mesure.Image(0.02);
            var paquet = JObject.Parse(PaquetDeReleve.Construire(dossier, DEPART, "WebGLPlayer", "1x1", mesure.EnJson()));
            Assert.That((long)paquet["performances"]["images"], Is.EqualTo(1));
        });

        [Test, Description("une ligne tronquée (plantage en pleine écriture) est sautée")]
        public void Une_ligne_tronquee_est_sautee() => DansUnDossier(dossier =>
        {
            JournalSurDisque.Ajouter(dossier, new[] { "{\"type\":\"session\"}", "{\"t\":12" });
            var paquet = JObject.Parse(PaquetDeReleve.Construire(dossier, DEPART, "WebGLPlayer", "1x1"));
            Assert.That(((JArray)paquet["journal"]).Count, Is.EqualTo(1));
        });

        [Test, Description("le bouton dit ce que l'envoi a fait")]
        public void Le_bouton_dit_ce_que_l_envoi_a_fait()
        {
            Assert.That(EnvoiDuReleve.Libelle("envoye"), Is.EqualTo("Envoyé au PC."));
            Assert.That(EnvoiDuReleve.Libelle("telecharge"), Is.EqualTo("Pas de PC : téléchargé sur l'appareil."));
            Assert.That(EnvoiDuReleve.Libelle("ecrit:C:/x/r.json"), Is.EqualTo("Écrit dans C:/x/r.json"));
            Assert.That(EnvoiDuReleve.Libelle("echec"), Is.EqualTo("L'envoi a échoué."));
            Assert.That(EnvoiDuReleve.Libelle("n'importe quoi"), Is.EqualTo("L'envoi a échoué."));
        }

        [Test, Description("un envoi sans réponse se clôt en échec après le délai de sécurité, et le bouton se libère")]
        public void Un_envoi_sans_reponse_se_clot_en_echec()
        {
            var attente = new AttenteDEnvoi();
            string issue = null;
            Assert.That(attente.Commencer(s => issue = s, 100), Is.True);
            Assert.That(attente.Commencer(_ => { }, 101), Is.False, "un seul envoi à la fois");
            attente.Verifier(100 + AttenteDEnvoi.DELAI_DE_SECURITE_S - 0.1);
            Assert.That(issue, Is.Null);
            Assert.That(attente.EnCours, Is.True);
            attente.Verifier(100 + AttenteDEnvoi.DELAI_DE_SECURITE_S + 0.1);
            Assert.That(issue, Is.EqualTo("echec"));
            Assert.That(attente.EnCours, Is.False);
            attente.Recu("envoye");
            Assert.That(issue, Is.EqualTo("echec"), "une réponse tardive ne rappelle pas deux fois");
        }

        [Test, Description("une réponse avant le délai clôt l'envoi une seule fois")]
        public void Une_reponse_clot_l_envoi_une_fois()
        {
            var attente = new AttenteDEnvoi();
            var appels = 0;
            attente.Commencer(_ => appels++, 0);
            attente.Recu("envoye");
            attente.Verifier(1000);
            Assert.That(appels, Is.EqualTo(1));
            Assert.That(attente.EnCours, Is.False);
        }

        [Test, Description("le nom du fichier téléchargé dit la date et l'heure, en UTC")]
        public void Le_nom_de_fichier_dit_la_date() =>
            Assert.That(PaquetDeReleve.NomDeFichier(DEPART), Is.EqualTo("idlepond-releve-20251202-1100.json"));
    }
}
