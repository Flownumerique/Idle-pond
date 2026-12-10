using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le volet de gestion (navigation du 2026-12-08, ticket #26) : trois hauteurs, une
    /// mémoire de session, l'épingle au PC.
    public class VoletTests
    {
        [SetUp, TearDown]
        public void Oublier() => Volet.Oublier();

        [Test]
        public void Trois_hauteurs_dans_l_ordre_et_la_mare_garde_toujours_de_l_eau()
        {
            Assert.That(Volet.Part(HauteurDuVolet.Compact), Is.LessThan(Volet.Part(HauteurDuVolet.Intermediaire)));
            Assert.That(Volet.Part(HauteurDuVolet.Intermediaire), Is.LessThan(Volet.Part(HauteurDuVolet.Etendu)));
            Assert.That(Volet.Part(HauteurDuVolet.Etendu), Is.LessThanOrEqualTo(0.8f), "un cinquième d'eau au moins");
            Assert.That(Volet.Part(HauteurDuVolet.Intermediaire), Is.EqualTo(0.58f), "l'intermédiaire est le volet d'avant");
            Assert.That(Volet.CLASSES_DE_HAUTEUR, Is.Unique);
        }

        [Test]
        public void Agrandir_et_reduire_s_arretent_aux_bords()
        {
            Assert.That(Volet.Plus(HauteurDuVolet.Etendu), Is.EqualTo(HauteurDuVolet.Etendu));
            Assert.That(Volet.Moins(HauteurDuVolet.Compact), Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(Volet.Plus(HauteurDuVolet.Compact), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.Moins(HauteurDuVolet.Etendu), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.Suivante(HauteurDuVolet.Etendu), Is.EqualTo(HauteurDuVolet.Compact), "la poignée fait le tour");
        }

        [Test]
        public void Lacher_la_poignee_choisit_la_hauteur_la_plus_proche()
        {
            Assert.That(Volet.LaPlusProche(0.1f), Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(Volet.LaPlusProche(0.5f), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.LaPlusProche(0.75f), Is.EqualTo(HauteurDuVolet.Etendu));
            Assert.That(Volet.LaPlusProche(1.4f), Is.EqualTo(HauteurDuVolet.Etendu), "tirer trop loin ne couvre pas la mare");
            Assert.That(Volet.LaPlusProche(-1f), Is.EqualTo(HauteurDuVolet.Compact));
        }

        [Test, Description("UI-UX-V2-NAVIGATION §2 : chaque tiroir s'ouvre à sa hauteur, puis garde celle choisie")]
        public void Chaque_tiroir_a_sa_hauteur_et_garde_le_choix()
        {
            Assert.That(Volet.HauteurDe(Tiroir.Toi), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.HauteurDe(Tiroir.Especes), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.HauteurDe(Tiroir.Debloquer), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.HauteurDe(Tiroir.Journal), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.HauteurDe(Tiroir.Oeuf), Is.EqualTo(HauteurDuVolet.Etendu), "L'œuf s'ouvre pour préparer");
            Volet.Retenir(Tiroir.Toi, HauteurDuVolet.Compact);
            Assert.That(Volet.HauteurDe(Tiroir.Toi), Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(Volet.HauteurDe(Tiroir.Especes), Is.EqualTo(HauteurDuVolet.Intermediaire), "l'autre tiroir n'est pas écrasé");
        }

        [Test, Description("épinglé, le volet revient après le Menu ou une vue réduite ; jamais les réglages")]
        public void Epingle_le_volet_revient_apres_une_interruption()
        {
            Assert.That(Volet.RevientApresInterruption(true, Tiroir.Especes), Is.True);
            Assert.That(Volet.RevientApresInterruption(false, Tiroir.Especes), Is.False);
            Assert.That(Volet.RevientApresInterruption(true, Tiroir.Reglages), Is.False);
            Assert.That(Volet.RevientApresInterruption(true, Tiroir.Aucun), Is.False);
        }

        [Test]
        public void La_session_repart_des_hauteurs_d_ouverture()
        {
            Volet.Retenir(Tiroir.Toi, HauteurDuVolet.Etendu);
            Volet.Epingle = true;
            Volet.Replie = true;
            Volet.Oublier();
            Assert.That(Volet.HauteurDe(Tiroir.Toi), Is.EqualTo(HauteurDuVolet.Intermediaire));
            Assert.That(Volet.Epingle, Is.False);
            Assert.That(Volet.Replie, Is.False);
        }

        [Test, Description("#135 (Q27) : au PC, le volet est épinglé tant que le joueur n'a rien choisi")]
        public void Au_pc_le_volet_est_epingle_par_defaut()
        {
            Volet.Oublier();
            Assert.That(Volet.EpingleAuPc, Is.True);
            Assert.That(Volet.Epingle, Is.False, "hors PC, rien n'est épinglé par défaut");
            Volet.Epingle = !Volet.EpingleAuPc;
            Assert.That(Volet.EpingleAuPc, Is.False, "le choix du joueur l'emporte");
            Volet.Oublier();
            Assert.That(Volet.EpingleAuPc, Is.True);
        }
    }
}
