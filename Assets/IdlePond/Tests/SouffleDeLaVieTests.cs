using System.IO;
using IdlePond.Jeu;
using IdlePond.Noyau;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;
using NoyauRenaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le Souffle récompense ce qu'on construit pendant la vie (décision de l'auteur du
    /// 2026-12-21, option A) : gain = S(pic de la vie) − S(débit de départ). Avant, renaître à la
    /// chaîne sans jouer rapportait +43 Souffle à chaque fois sur `vie1-prete-a-renaitre`.
    /// </summary>
    public class SouffleDeLaVieTests
    {
        static EtatJeu Partie(string nom)
        {
            var chemin = Path.Combine(UnityEngine.Application.dataPath, "..", "outils", "recette", "parties", nom + ".txt");
            var import = Persistance.Importer(File.ReadAllText(chemin).Trim(), new HorlogeFigee(1_700_000_000_000L));
            Assert.That(import.Refus, Is.Null, nom);
            return import.Etat;
        }

        static EtatJeu Attendre(EtatJeu etat, int secondes)
        {
            for (var s = 0; s < secondes; s++) etat = Reducteur.Tick(etat, 1);
            return etat;
        }

        static Decimal S(Decimal debit)
        {
            var rapport = debit.Div(Constantes.PRODUCTION_DE_REFERENCE);
            if (rapport.Lte(1)) return Decimal.Zero;
            return new Decimal(Constantes.SOUFFLE_BASE).Mul(Decimal.Pow(rapport, Constantes.SOUFFLE_EXPOSANT)).Floor();
        }

        [Test]
        public void Une_vie_vide_ne_rapporte_rien()
        {
            var etat = NoyauRenaissance.Renaitre(Attendre(Partie("vie1-prete-a-renaitre"), 5));
            for (var vie = 0; vie < 5; vie++)
            {
                etat = Attendre(etat, 5);
                Assert.That(NoyauRenaissance.GainDeSoufflePrevu(etat).ToNumber(), Is.EqualTo(0), "vie vide n° " + (vie + 1));
                var avant = etat.Permanent.Souffle;
                etat = NoyauRenaissance.Renaitre(etat);
                Assert.That(etat.Permanent.Souffle.ToNumber(), Is.EqualTo(avant.ToNumber()), "rien en banque");
            }
        }

        [Test]
        public void Le_depart_est_retenu_a_la_renaissance()
        {
            var apres = NoyauRenaissance.Renaitre(Attendre(Partie("vie1-prete-a-renaitre"), 5));
            Assert.That(apres.Cycle.ProductionDeDepartParSeconde.ToNumber(), Is.EqualTo(Economie.ProductionTotaleParSeconde(apres).ToNumber()).Within(1e-9).Percent);
            Assert.That(apres.Cycle.ProductionDeDepartParSeconde.Gt(0), Is.True);
        }

        [Test]
        public void Une_vraie_vie_paie_son_pic_moins_son_depart()
        {
            var etat = Attendre(Partie("vie1-prete-a-renaitre"), 5);
            var attendu = S(etat.Cycle.ProductionPicParSeconde).Sub(S(etat.Cycle.ProductionDeDepartParSeconde));
            Assert.That(NoyauRenaissance.GainDeSoufflePrevu(etat).ToNumber(), Is.EqualTo(attendu.ToNumber()));
            Assert.That(attendu.Gt(0), Is.True);
        }

        [Test]
        public void Le_depart_survit_a_la_sauvegarde()
        {
            var etat = NoyauRenaissance.Renaitre(Attendre(Partie("vie1-prete-a-renaitre"), 5));
            var relu = Persistance.Deserialiser(Persistance.Serialiser(etat), Reducteur.EtatInitial(0));
            Assert.That(relu.Cycle.ProductionDeDepartParSeconde.ToNumber(), Is.EqualTo(etat.Cycle.ProductionDeDepartParSeconde.ToNumber()).Within(1e-9).Percent);
        }

        [Test]
        public void Une_sauvegarde_sans_depart_se_relit_a_zero() =>
            Assert.That(Partie("vie1-prete-a-renaitre").Cycle.ProductionDeDepartParSeconde.ToNumber(), Is.EqualTo(0));
    }
}
