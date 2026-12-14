using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// #99 (validé le 2026-12-11) : ce que « Le chemin connu » refait seul se dit une fois par
    /// vie, quand il a fini — jamais avant une renaissance, jamais sans le nœud.
    public class CheminRefaitTests
    {
        const long DEPART = 1_700_000_000_000L;

        /// Une vie passée a ouvert quatre creux ; on repart du premier, avec de quoi tout payer.
        static EtatJeu Revenu(int renaissances, params string[] noeuds)
        {
            var e = Reducteur.EtatInitial(7);
            var densites = e.Permanent.Densites.ToArray();
            foreach (var palier in new[] { 0, 1, 2, 3 }) densites[palier] = 1;
            // Les tribus de ces creux, accueillies et montées à dix (#164 Q2).
            var succes = new System.Collections.Generic.Dictionary<string, EntreeDeSucces>(e.Permanent.Succes);
            foreach (var espece in IdlePond.Noyau.Donnees.Especes.Toutes.Where(t => t.Palier <= 3))
                succes[$"seuil-{espece.Id}-{Automatismes.NIVEAU_QUI_FAIT_CONNAITRE}"] = new EntreeDeSucces(0, PalierDeVoix.Pente);
            return e with
            {
                Cycle = e.Cycle with { ManaCourant = Decimal.Parse("1e9"), PaliersOuverts = 1 },
                Permanent = e.Permanent with
                {
                    ContenanceMana = Decimal.Parse("1e300"), Densites = densites, Succes = succes,
                    NoeudsTechnique = noeuds, NombreDeRenaissances = renaissances,
                },
            };
        }

        static Partie Jouer(EtatJeu etat, int pas)
        {
            var partie = new Partie(new HorlogeFigee(DEPART), etat);
            for (var i = 0; i < pas; i++) partie.Avancer(0.1);
            return partie;
        }

        static string[] DuChemin(Partie p) => p.AAnnoncer.Where(a => a.StartsWith(Partie.ANNONCE_DU_CHEMIN)).ToArray();

        [Test, Description("le chemin refait seul se dit une fois, avec ce qu'il a refait")]
        public void Le_chemin_refait_se_dit_une_fois()
        {
            var partie = Jouer(Revenu(1, Partie.NOEUD_DU_CHEMIN_CONNU), 600);
            var annonces = DuChemin(partie);
            Assert.That(annonces, Has.Length.EqualTo(1), "une fois");
            var comptes = annonces[0].Substring(Partie.ANNONCE_DU_CHEMIN.Length).Split('|');
            Assert.That(int.Parse(comptes[0]), Is.EqualTo(3), "trois creux rouverts : de 1 à 4");
            Assert.That(int.Parse(comptes[1]), Is.GreaterThanOrEqualTo(1), "au moins une tribu réaccueillie");
            for (var i = 0; i < 300; i++) partie.Avancer(0.1);
            Assert.That(DuChemin(partie), Has.Length.EqualTo(1), "pas deux fois dans la même vie");
        }

        [Test, Description("sans le nœud, ou avant toute renaissance : rien")]
        public void Sans_le_noeud_ou_sans_renaissance_rien()
        {
            Assert.That(DuChemin(Jouer(Revenu(1), 600)), Is.Empty, "sans le chemin connu");
            Assert.That(DuChemin(Jouer(Revenu(0, Partie.NOEUD_DU_CHEMIN_CONNU), 600)), Is.Empty, "première vie");
        }
    }
}
