using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #45 : chaque renaissance laisse une vie, exacte et unique ; une vieille partie
    /// dit ses vies sans relevé, sans inventer de chiffres.
    /// </summary>
    public class HistoriqueDesViesTests
    {
        [Test]
        public void Deux_renaissances_laissent_deux_vies_dans_l_ordre()
        {
            var etat = EtatDeTravail.Creer();
            var premiere = IdlePond.Noyau.Renaissance.Renaitre(etat);
            var seconde = IdlePond.Noyau.Renaissance.Renaitre(premiere);
            var vies = LectureDesVies.Achevees(seconde);
            Assert.That(vies.Select(v => v.Numero), Is.EqualTo(new[] { 2, 1 }), "la plus récente d'abord");
            Assert.That(vies[1].PaliersOuverts, Is.EqualTo(etat.Cycle.PaliersOuverts));
            Assert.That(vies[1].DureeSecondes, Is.EqualTo(etat.Cycle.DureeSecondes));
            Assert.That(vies[1].Souffle.Value.Eq(premiere.Permanent.Souffle.Sub(etat.Permanent.Souffle)), Is.True,
                "le Souffle réellement obtenu");
            Assert.That(LectureDesVies.SansReleve(seconde), Is.EqualTo(0));
            Assert.That(LectureDesVies.Actuelle(seconde).Numero, Is.EqualTo(3));
        }

        [Test]
        public void Une_vieille_partie_dit_ses_vies_sans_releve()
        {
            var e = Reducteur.EtatInitial(1);
            var vieille = e with
            {
                Permanent = e.Permanent with { NombreDeRenaissances = 3 },
                Telemetrie = e.Telemetrie with { Cycles = new MesureDeCycle[0] },
            };
            Assert.That(LectureDesVies.Achevees(vieille), Is.Empty, "aucune vie inventée");
            Assert.That(LectureDesVies.SansReleve(vieille), Is.EqualTo(3));
        }

        [Test]
        public void L_ecran_montre_les_plus_recentes_et_compte_les_autres()
        {
            var e = Reducteur.EtatInitial(1);
            var n = LectureDesVies.MONTREES_AU_PLUS + 5;
            var cycles = Enumerable.Range(0, n)
                .Select(i => new MesureDeCycle(i, 60 * (i + 1), 2, new Decimal(1), new Decimal(i))).ToList();
            var longue = e with
            {
                Permanent = e.Permanent with { NombreDeRenaissances = n },
                Telemetrie = e.Telemetrie with { Cycles = cycles },
            };
            var vies = LectureDesVies.Achevees(longue);
            Assert.That(vies.Count, Is.EqualTo(LectureDesVies.MONTREES_AU_PLUS));
            Assert.That(vies[0].Numero, Is.EqualTo(n));
            Assert.That(LectureDesVies.NonMontrees(longue), Is.EqualTo(5));
        }
    }
}
