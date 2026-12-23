using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le journal d'une vraie partie (spec du 2026-12-02) : une ligne par moment qui compte,
    /// les touchers et les achats des techniques comptés dans la minute.
    public class JournalTests
    {
        const long DEPART = 1_764_673_200_000;

        static (Journal journal, HorlogeFigee horloge, EtatJeu etat) Neuf()
        {
            var horloge = new HorlogeFigee(DEPART);
            return (new Journal(horloge), horloge, EtatDeTravail.Creer());
        }

        static List<JObject> Lignes(Journal journal) => journal.Vider().Select(JObject.Parse).ToList();

        [Test, Description("chaque ligne porte l'instant, le temps de jeu et son type")]
        public void Chaque_ligne_porte_l_instant_le_temps_de_jeu_et_son_type()
        {
            var (journal, _, etat) = Neuf();
            journal.Session("lancement", etat, "WebGLPlayer", "1080x2400");
            var lignes = Lignes(journal);
            Assert.That(lignes.Count, Is.EqualTo(1));
            Assert.That((long)lignes[0]["t"], Is.EqualTo(DEPART));
            Assert.That((double)lignes[0]["jeu"], Is.EqualTo(etat.TempsJeuSecondes));
            Assert.That((string)lignes[0]["type"], Is.EqualTo("session"));
            Assert.That((string)lignes[0]["raison"], Is.EqualTo("lancement"));
            Assert.That((string)lignes[0]["plateforme"], Is.EqualTo("WebGLPlayer"));
            Assert.That((string)lignes[0]["ecran"], Is.EqualTo("1080x2400"));
            Assert.That((int)lignes[0]["creux"], Is.EqualTo(etat.Cycle.PaliersOuverts));
        }

        [Test, Description("un achat du joueur fait une ligne ; un achat automatique se compte dans la minute")]
        public void Un_achat_du_joueur_fait_une_ligne_un_achat_automatique_se_compte()
        {
            var (journal, _, etat) = Neuf();
            journal.Evenements(new[]
            {
                new EvenementDeJeu(GenreDEvenement.CransMontes, "vairon", 3),
                new EvenementDeJeu(GenreDEvenement.CransMontes, "vairon", 4, Automatique: true),
            }, etat);
            var achats = Lignes(journal);
            Assert.That(achats.Count, Is.EqualTo(1));
            Assert.That((string)achats[0]["type"], Is.EqualTo("achat"));
            Assert.That((string)achats[0]["genre"], Is.EqualTo("CransMontes"));
            Assert.That((string)achats[0]["sujet"], Is.EqualTo("vairon"));
            Assert.That((double)achats[0]["valeur"], Is.EqualTo(3));
            Assert.That(achats[0]["manaRestant"], Is.Not.Null);

            journal.Avancer(60, etat);
            var minute = Lignes(journal).Single();
            Assert.That((string)minute["type"], Is.EqualTo("minute"));
            Assert.That((int)minute["achatsAuto"], Is.EqualTo(1));
        }

        [Test, Description("une offrande à la pierre fait sa ligne d'achat")]
        public void Une_offrande_fait_sa_ligne()
        {
            var (journal, _, etat) = Neuf();
            journal.Evenements(new[] { new EvenementDeJeu(GenreDEvenement.OffrandeFaite, null, 1) }, etat);
            var ligne = Lignes(journal).Single();
            Assert.That((string)ligne["type"], Is.EqualTo("achat"));
            Assert.That((string)ligne["genre"], Is.EqualTo("OffrandeFaite"));
        }

        [Test, Description("les touchers se comptent dans la minute, et le compte repart à chaque minute")]
        public void Les_touchers_se_comptent_dans_la_minute()
        {
            var (journal, _, etat) = Neuf();
            for (var i = 0; i < 7; i++) journal.Toucher();
            journal.Avancer(59.9, etat);
            Assert.That(journal.EnAttente, Is.EqualTo(0));
            journal.Avancer(0.2, etat);
            var premiere = Lignes(journal).Single();
            Assert.That((int)premiere["touchers"], Is.EqualTo(7));
            Assert.That(premiere["manaParSeconde"], Is.Not.Null);
            Assert.That(premiere["contenance"] != null, Is.EqualTo(Constantes.CONTENANCE_ACTIVE), "la capacité, seulement quand elle existe");
            Assert.That((int)premiere["niveauHeros"], Is.EqualTo(etat.Cycle.NiveauDuHeros));
            journal.Avancer(60, etat);
            Assert.That((int)Lignes(journal).Single()["touchers"], Is.EqualTo(0));
        }

        [Test, Description("#110 : les tiroirs ouverts se comptent dans la minute, par tiroir, puis le compte repart")]
        public void Les_tiroirs_ouverts_se_comptent_dans_la_minute()
        {
            var (journal, _, etat) = Neuf();
            journal.Navigation("Especes");
            journal.Navigation("Especes");
            journal.Navigation("Journal");
            journal.Navigation(null);
            journal.Avancer(60, etat);
            var tiroirs = (JObject)Lignes(journal).Single()["tiroirs"];
            Assert.That((int)tiroirs["Especes"], Is.EqualTo(2));
            Assert.That((int)tiroirs["Journal"], Is.EqualTo(1));
            Assert.That(tiroirs.Count, Is.EqualTo(2));
            journal.Avancer(60, etat);
            Assert.That(Lignes(journal).Single()["tiroirs"], Is.Null, "une minute sans navigation n'en dit rien");
        }

        [Test, Description("la mare pleine fait une ligne ; un succès ne fait pas deux lignes")]
        public void La_mare_pleine_fait_une_ligne_et_un_succes_n_en_fait_pas_deux()
        {
            var (journal, _, etat) = Neuf();
            journal.Evenements(new[]
            {
                new EvenementDeJeu(GenreDEvenement.ContenancePleine),
                new EvenementDeJeu(GenreDEvenement.SuccesObtenu, "x"),
            }, etat);
            var lignes = Lignes(journal);
            Assert.That(lignes.Select(l => (string)l["type"]), Is.EqualTo(new[] { "pleine" }));

            journal.Succes(new[] { "x" }, etat);
            var succes = Lignes(journal).Single();
            Assert.That((string)succes["type"], Is.EqualTo("succes"));
            Assert.That((string)succes["id"], Is.EqualTo("x"));
        }

        [Test, Description("une absence et un lieu font chacun leur ligne")]
        public void Une_absence_et_un_lieu_font_leur_ligne()
        {
            var (journal, _, etat) = Neuf();
            journal.Absence(new AbsenceMesuree(10_800, 7_200, 21_600, 2), etat);
            journal.Lieu("gour", etat);
            var lignes = Lignes(journal);
            Assert.That((string)lignes[0]["type"], Is.EqualTo("absence"));
            Assert.That((double)lignes[0]["absentes"], Is.EqualTo(10_800));
            Assert.That((double)lignes[0]["creditees"], Is.EqualTo(7_200));
            Assert.That((double)lignes[0]["plafond"], Is.EqualTo(21_600));
            Assert.That((int)lignes[0]["succes"], Is.EqualTo(2));
            Assert.That((string)lignes[1]["type"], Is.EqualTo("lieu"));
            Assert.That((string)lignes[1]["id"], Is.EqualTo("gour"));
        }

        [Test, Description("une pause dit sa raison et la durée de la session")]
        public void Une_pause_dit_sa_raison_et_la_duree_de_la_session()
        {
            var (journal, _, etat) = Neuf();
            journal.Pause("sortie", etat, 125.5);
            var ligne = Lignes(journal).Single();
            Assert.That((string)ligne["type"], Is.EqualTo("pause"));
            Assert.That((string)ligne["raison"], Is.EqualTo("sortie"));
            Assert.That((double)ligne["dureeSession"], Is.EqualTo(125.5));
        }

        [Test, Description("une renaissance reprend les champs de l'ancienne télémétrie ; un relevé sans cycle n'écrit rien")]
        public void Une_renaissance_reprend_les_champs_de_l_ancienne_telemetrie()
        {
            var (journal, _, etat) = Neuf();
            journal.Renaissance(Telemetrie.Relever(etat), etat);
            Assert.That(journal.EnAttente, Is.EqualTo(0), "aucun cycle clos : rien à écrire");

            var uneVie = IdlePond.Simulateur.Simulateur.Simuler(1, limiteDeContenu: Assises.PALIERS_LIVRES);
            journal.Renaissance(uneVie.Releve, etat);
            var ligne = Lignes(journal).Single();
            Assert.That((string)ligne["type"], Is.EqualTo("renaissance"));
            Assert.That((int)ligne["renaissances"], Is.EqualTo(1));
            Assert.That((double)ligne["dureeSecondes"], Is.EqualTo(uneVie.Cycles[0].DureeEcouleeSecondes));
            foreach (var champ in new[] { "cycle", "paliersOuverts", "productionPicParSeconde", "souffleGagne",
                         "intervalleMoyenEntreSuccesSecondes", "tempsEcouleSecondes" })
                Assert.That(ligne.ContainsKey(champ), Is.True, champ);
        }

        [Test, Description("une coupure (partie effacée ou importée) fait une ligne, et la minute repart de zéro")]
        public void Une_coupure_fait_une_ligne_et_repart_de_zero()
        {
            var (journal, _, etat) = Neuf();
            for (var i = 0; i < 5; i++) journal.Toucher();
            journal.Avancer(30, etat);
            journal.Coupure("effacee", etat);
            journal.Avancer(30, etat);
            Assert.That(journal.EnAttente, Is.EqualTo(1));
            var coupure = Lignes(journal).Single();
            Assert.That((string)coupure["type"], Is.EqualTo("partie"));
            Assert.That((string)coupure["raison"], Is.EqualTo("effacee"));
            journal.Avancer(30, etat);
            Assert.That((int)Lignes(journal).Single()["touchers"], Is.EqualTo(0));
        }

        [Test, Description("le journal sur disque ajoute à la suite et se relit ; un dossier neuf se lit vide")]
        public void Le_journal_sur_disque_ajoute_et_relit()
        {
            var dossier = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "idlepond-journal-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(JournalSurDisque.Lire(dossier), Is.Empty);
                JournalSurDisque.Ajouter(dossier, new[] { "{\"a\":1}", "{\"b\":2}" });
                JournalSurDisque.Ajouter(dossier, new[] { "{\"c\":3}" });
                JournalSurDisque.Ajouter(dossier, new string[0]);
                Assert.That(JournalSurDisque.Lire(dossier), Is.EqualTo(new[] { "{\"a\":1}", "{\"b\":2}", "{\"c\":3}" }));
            }
            finally { if (System.IO.Directory.Exists(dossier)) System.IO.Directory.Delete(dossier, true); }
        }

        [Test, Description("vider rend les lignes en attente, une seule fois")]
        public void Vider_vide_le_tampon()
        {
            var (journal, _, etat) = Neuf();
            journal.Lieu("gour", etat);
            journal.Lieu("aven", etat);
            Assert.That(journal.Vider().Count, Is.EqualTo(2));
            Assert.That(journal.Vider().Count, Is.EqualTo(0));
        }
    }
}
