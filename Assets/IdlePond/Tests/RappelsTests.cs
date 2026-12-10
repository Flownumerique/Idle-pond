using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// Les rappels hors du jeu (#138) : ce qui mérite une notification, et quand.
    public class RappelsTests
    {
        static EtatJeu Vide(EtatJeu etat) => etat with { Cycle = etat.Cycle with { ManaCourant = Decimal.Zero } };

        [Test, Description("une expédition en route : un rappel exact à son retour")]
        public void Une_expedition_en_route_donne_un_rappel_exact()
        {
            var etat = EtatDeTravail.Creer();
            etat = etat with { Cycle = etat.Cycle with { Expedition = new EtatExpedition("vairon", "gour", 3600, new Decimal(10)) } };
            var rappel = Rappels.Prevoir(etat).Single(r => r.Genre == GenreDeRappel.ExpeditionRentree);
            Assert.That(rappel.DansSecondes, Is.EqualTo(3600));
            Assert.That(rappel.Estime, Is.False);
            Assert.That(rappel.Texte, Is.EqualTo(Textes.Ecran.RAPPEL_EXPEDITION));
        }

        [Test, Description("rien pour ce qui arrive dans les cinq minutes")]
        public void Rien_dans_les_cinq_minutes()
        {
            var etat = EtatDeTravail.Creer();
            etat = etat with { Cycle = etat.Cycle with { Expedition = new EtatExpedition("vairon", "gour", 60, new Decimal(10)) } };
            Assert.That(Rappels.Prevoir(etat).Any(r => r.Genre == GenreDeRappel.ExpeditionRentree), Is.False);
        }

        [Test, Description("la mare pleine est une estimation, vérifiée sur le noyau")]
        public void La_mare_pleine_est_une_estimation_verifiee()
        {
            var etat = Vide(EtatDeTravail.Creer());
            var attente = Rappels.AttenteDeLaMarePleine(etat);
            Assume.That(attente, Is.Not.Null);
            var contenance = Economie.Contenance(etat);
            Assert.That(Reducteur.Tick(etat, attente.Value * 1.01 + 1).Cycle.ManaCourant.Gte(contenance), Is.True);
            if (attente.Value > 10) Assert.That(Reducteur.Tick(etat, attente.Value * 0.9).Cycle.ManaCourant.Gte(contenance), Is.False);
            var rappels = Rappels.Prevoir(etat).Where(r => r.Genre == GenreDeRappel.MarePleine).ToList();
            if (Rappels.DELAI_MIN_S <= attente.Value) Assert.That(rappels.Single().Estime, Is.True);
        }

        [Test, Description("une mare déjà pleine ne rappelle rien")]
        public void Une_mare_pleine_ne_rappelle_rien()
        {
            var etat = EtatDeTravail.Creer();
            var pleine = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.Contenance(etat) } };
            Assert.That(Rappels.AttenteDeLaMarePleine(pleine), Is.Null);
            Assert.That(Rappels.Prevoir(pleine).Any(r => r.Genre == GenreDeRappel.MarePleine), Is.False);
        }
    }
}
