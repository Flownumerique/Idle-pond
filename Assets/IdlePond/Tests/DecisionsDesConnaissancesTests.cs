using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// #164, décisions A à D de l'auteur (2026-12-14, `etudes/2026-12-14-consolidation-des-decisions.md`
    /// §7) : une tribu se connaît par un accueil réussi ; « Le chemin connu » ne rachète que ce qui
    /// a déjà été acheté ; la pause générale arrête tout ce qui se fait seul ; un verbe hérité
    /// s'ouvre sans points et s'efface quand l'usage l'apprend.
    /// </summary>
    public class DecisionsDesConnaissancesTests
    {
        static EtatJeu Riche(params string[] noeuds)
        {
            var e = Reducteur.EtatInitial(1);
            return e with
            {
                Cycle = e.Cycle with { ManaCourant = Decimal.Parse("1e12"), PaliersOuverts = 4 },
                Permanent = e.Permanent with { ContenanceMana = Decimal.Parse("1e15"), NoeudsTechnique = noeuds },
            };
        }

        [Test, Description("B : un accueil réussi fait la tribu connue, pour toujours ; un accueil refusé, non")]
        public void Un_accueil_reussi_fait_la_tribu_connue()
        {
            var vairon = Especes.ParId("vairon");
            var etat = Riche();
            Assert.That(Automatismes.EstConnue(etat, vairon), Is.False);
            var pauvre = etat with { Cycle = etat.Cycle with { ManaCourant = Decimal.Zero } };
            Assert.That(Automatismes.EstConnue(Reducteur.Debloquer(pauvre, vairon.Id), vairon), Is.False, "refusé faute de mana");
            var accueilli = Reducteur.Debloquer(etat, vairon.Id);
            Assert.That(Automatismes.EstConnue(accueilli, vairon), Is.True);
            Assert.That(Automatismes.EstConnue(Renaissance.Renaitre(accueilli), vairon), Is.True, "la renaissance ne l'oublie pas");
        }

        [Test, Description("C : le chemin connu ne rachète que ce qui a déjà été acheté une fois")]
        public void Le_chemin_connu_ne_rachete_que_ce_qui_a_ete_achete()
        {
            var etat = Riche("renaissance-heure", "renaissance-lire-l-eau", "renaissance-ce-qui-reste", "renaissance-coquille", "renaissance-chemin-connu");
            var rien = etat;
            for (var i = 0; i < 50; i += 1) rien = Automatismes.Appliquer(rien);
            Assert.That(rien.Cycle.Bonus.Values.Sum(), Is.EqualTo(0), "jamais rien acheté : rien n'est racheté");

            var dejaAchete = etat with { Permanent = etat.Permanent with { BonusAchetes = new[] { "noue-herbier" } } };
            for (var i = 0; i < 50; i += 1) dejaAchete = Automatismes.Appliquer(dejaAchete);
            Assert.That(Economie.RangDeBonus(dejaAchete, "noue-herbier"), Is.GreaterThan(0));
            Assert.That(dejaAchete.Cycle.Bonus.Keys, Is.EquivalentTo(new[] { "noue-herbier" }));
        }

        [Test, Description("C : acheter à la main inscrit le bonus, une fois, dans l'ordre du registre")]
        public void Acheter_inscrit_le_bonus()
        {
            var etat = Reducteur.AcheterUnBonus(Reducteur.AcheterUnBonus(Riche(), "noue-herbier"), "noue-vase");
            Assert.That(etat.Permanent.BonusAchetes, Is.EqualTo(new[] { "noue-vase", "noue-herbier" }));
            var encore = Reducteur.AcheterUnBonus(etat, "noue-vase");
            Assert.That(encore.Permanent.BonusAchetes, Is.SameAs(etat.Permanent.BonusAchetes));
        }

        [Test, Description("D : en pause, rien ne se fait seul ; la reprise ne rattrape rien ; les gestes à la main restent")]
        public void La_pause_arrete_ce_qui_se_fait_seul()
        {
            var etat = Riche("recrutement-approche", "recrutement-habitudes") with { };
            etat = etat with { Permanent = etat.Permanent with { TribusAccueillies = new[] { "vairon" } } };
            Assert.That(Automatismes.Appliquer(etat), Is.Not.SameAs(etat), "sans pause, le vairon revient seul");
            var enPause = Reducteur.MettreLesAutomatismesEnPause(etat, true);
            Assert.That(Automatismes.Appliquer(enPause), Is.SameAs(enPause));
            Assert.That(Reducteur.Debloquer(enPause, "vairon").Cycle.Especes["vairon"].Debloquee, Is.True, "à la main, oui");
            Assert.That(Reducteur.MettreLesAutomatismesEnPause(enPause, true), Is.SameAs(enPause));
            var repris = Reducteur.MettreLesAutomatismesEnPause(enPause, false);
            Assert.That(repris.Permanent.AutomatismesEnPause, Is.False);
            Assert.That(repris.Cycle.ManaCourant.Eq(enPause.Cycle.ManaCourant), Is.True, "aucun rattrapage");
        }

        [Test, Description("A : un verbe hérité s'ouvre sans points, et s'efface quand l'usage apprend le nœud")]
        public void Un_verbe_herite_s_efface_quand_il_est_appris()
        {
            var etat = Riche("creusement-etaiement", "creusement-drainage", "creusement-galeries", "creusement-percement");
            etat = etat with { Permanent = etat.Permanent with { NoeudsHerites = new[] { "creusement-file" } } };
            Assert.That(Technique.CapacitesDeLArbre(etat), Does.Contain(CapaciteId.FileDeDescente));
            var compteurs = Technique.CreditCompteur(etat.Permanent.CompteursTechnique, BrancheTechnique.Creusement, 1e30);
            var appris = Technique.Apprendre(etat with { Permanent = etat.Permanent with { CompteursTechnique = compteurs } }, BrancheTechnique.Creusement);
            Assert.That(appris.Permanent.NoeudsTechnique, Does.Contain("creusement-file"));
            Assert.That(appris.Permanent.NoeudsHerites, Is.Empty);
            Assert.That(Technique.CapacitesDeLArbre(appris), Does.Contain(CapaciteId.FileDeDescente));
        }
    }
}
