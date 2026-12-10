using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// La hiérarchie des retours tactiles (décision de l'auteur, 2026-12-10).
    public class VibrationsTests
    {
        [Test, Description("2026-12-10 : le héros qui grandit vibre court ; un nouveau stade un peu plus ; un lot une seule fois")]
        public void La_hierarchie_des_vibrations_du_heros()
        {
            var niveau = new EvenementDeJeu(GenreDEvenement.HerosGrandi, null, 5);
            var stade = new EvenementDeJeu(GenreDEvenement.HerosGrandi, Evenements.SUJET_TRANSFORMATION, 16);
            Assert.That(Vibrations.DureeMs(niveau), Is.EqualTo(25));
            Assert.That(Vibrations.DureeMs(stade), Is.GreaterThan(Vibrations.DureeMs(niveau)));
            Assert.That(Vibrations.DureeMs(stade), Is.LessThan(Vibrations.PERCEE_MS));
            Assert.That(Vibrations.DureeMs(new EvenementDeJeu(GenreDEvenement.CransMontes, "vairon", 10)), Is.EqualTo(0));
            Assert.That(Vibrations.DuLot(new[] { niveau, stade, niveau }), Is.EqualTo(Vibrations.DureeMs(stade)));
        }

        [Test, Description("le changement de stade du héros se lit dans l'événement")]
        public void Le_changement_de_stade_est_marque()
        {
            var etat = EtatDeTravail.Creer();
            var avant = etat with { Cycle = etat.Cycle with { NiveauDuHeros = 15 } };
            var apres = avant with { Cycle = avant.Cycle with { NiveauDuHeros = 16 } };
            var e = Evenements.Entre(avant, apres).Single(x => x.Genre == GenreDEvenement.HerosGrandi);
            Assert.That(e.Sujet, Is.EqualTo(Evenements.SUJET_TRANSFORMATION));
            var encore = apres with { Cycle = apres.Cycle with { NiveauDuHeros = 17 } };
            Assert.That(Evenements.Entre(apres, encore).Single(x => x.Genre == GenreDEvenement.HerosGrandi).Sujet, Is.Null);
        }
    }
}
