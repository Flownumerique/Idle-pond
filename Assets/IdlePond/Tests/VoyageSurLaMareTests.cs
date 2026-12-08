using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>Ticket #43 : le voyage en cours, lu sur l'état, sans durée inventée.</summary>
    public class VoyageSurLaMareTests
    {
        [Test]
        public void Sans_voyage_rien()
        {
            Assert.That(LectureDuVoyage.Lire(Reducteur.EtatInitial(1)), Is.Null);
            Assert.That(LectureDuVoyage.Lire(null), Is.Null);
        }

        [Test]
        public void Le_voyage_dit_sa_tribu_son_lieu_et_la_part_faite()
        {
            var lieu = Assises.Toutes[0];
            var duree = Expeditions.DureeSecondes(lieu);
            var espece = Especes.Toutes[0].Id;
            var e = Reducteur.EtatInitial(1);
            var etat = e with { Cycle = e.Cycle with { Expedition = new EtatExpedition(espece, lieu.Id, duree / 4, Decimal.Zero) } };
            var voyage = LectureDuVoyage.Lire(etat);
            Assert.That(voyage.Espece, Is.EqualTo(espece));
            Assert.That(voyage.Lieu, Is.EqualTo(lieu.Id));
            Assert.That(voyage.SecondesRestantes, Is.EqualTo(duree / 4).Within(1e-9));
            Assert.That(voyage.Part, Is.EqualTo(0.75).Within(1e-9));
        }

        [Test]
        public void La_part_reste_entre_zero_et_un()
        {
            var lieu = Assises.Toutes[0];
            var e = Reducteur.EtatInitial(1);
            var trop = e with { Cycle = e.Cycle with { Expedition = new EtatExpedition(Especes.Toutes[0].Id, lieu.Id, 1e12, Decimal.Zero) } };
            Assert.That(LectureDuVoyage.Lire(trop).Part, Is.EqualTo(0));
            var fini = e with { Cycle = e.Cycle with { Expedition = new EtatExpedition(Especes.Toutes[0].Id, lieu.Id, -3, Decimal.Zero) } };
            Assert.That(LectureDuVoyage.Lire(fini).Part, Is.EqualTo(1));
            Assert.That(LectureDuVoyage.Lire(fini).SecondesRestantes, Is.EqualTo(0));
        }
    }
}
