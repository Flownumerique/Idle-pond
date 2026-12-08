using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #59 : les sons et les vibrations restent dans l'ordre des trois intensités.
    /// </summary>
    public class IntensitesDeRetourTests
    {
        static IEnumerable<EvenementDeJeu> TousLesGenres()
        {
            var percee = Enumerable.Range(1, 200).First(Economie.EstUnePercee);
            var creux = Enumerable.Range(2, 200).First(c => !Economie.EstUnePercee(c));
            foreach (GenreDEvenement genre in Enum.GetValues(typeof(GenreDEvenement)))
            {
                if (genre == GenreDEvenement.CreuxOuvert)
                {
                    yield return new EvenementDeJeu(genre, Valeur: percee);
                    yield return new EvenementDeJeu(genre, Valeur: creux);
                }
                else yield return new EvenementDeJeu(genre, "vairon", 1);
            }
        }

        [Test]
        public void Un_retour_courant_ne_vibre_jamais()
        {
            foreach (var e in TousLesGenres().Where(e => IntensitesDeRetour.De(e) == IntensiteDeRetour.Courant))
                Assert.That(Vibrations.DureeMs(e), Is.EqualTo(0), e.Genre.ToString());
        }

        [Test]
        public void Un_retour_exceptionnel_sonne_et_vibre()
        {
            var exceptionnels = TousLesGenres().Where(e => IntensitesDeRetour.De(e) == IntensiteDeRetour.Exceptionnel).ToList();
            Assert.That(exceptionnels.Select(e => e.Genre), Is.EquivalentTo(new[] { GenreDEvenement.CreuxOuvert, GenreDEvenement.Renaissance }));
            foreach (var e in exceptionnels)
            {
                Assert.That(Sons.EffetDe(e), Is.Not.Null, e.Genre.ToString());
                Assert.That(Vibrations.DureeMs(e), Is.GreaterThan(0), e.Genre.ToString());
            }
        }

        [Test]
        public void Plus_fort_ne_vibre_jamais_moins()
        {
            var vibrants = TousLesGenres().Where(e => Vibrations.DureeMs(e) > 0).ToList();
            foreach (var a in vibrants)
            foreach (var b in vibrants)
                if (IntensitesDeRetour.De(a) < IntensitesDeRetour.De(b))
                    Assert.That(Vibrations.DureeMs(a), Is.LessThan(Vibrations.DureeMs(b)), $"{a.Genre} contre {b.Genre}");
        }

        [Test, Description("#22 : la première brasse est un seuil, pas un creux ordinaire")]
        public void La_premiere_brasse_est_un_seuil()
        {
            Assume.That(Economie.EstUnePercee(IntensitesDeRetour.PREMIERE_BRASSE), Is.False);
            var e = new EvenementDeJeu(GenreDEvenement.CreuxOuvert, Valeur: IntensitesDeRetour.PREMIERE_BRASSE);
            Assert.That(IntensitesDeRetour.De(e), Is.EqualTo(IntensiteDeRetour.Seuil));
        }

        [Test]
        public void Le_creux_ordinaire_et_la_percee_ne_se_confondent_pas()
        {
            var parGenre = TousLesGenres().Where(e => e.Genre == GenreDEvenement.CreuxOuvert).ToList();
            Assert.That(parGenre.Select(IntensitesDeRetour.De), Is.EquivalentTo(new[] { IntensiteDeRetour.Exceptionnel, IntensiteDeRetour.Courant }));
            Assert.That(parGenre.Select(Sons.EffetDe), Is.EquivalentTo(new Effet?[] { Effet.Percee, Effet.Roche }));
        }
    }
}
