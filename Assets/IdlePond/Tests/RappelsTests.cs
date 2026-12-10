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
    
        [Test, Description("2026-12-10 : une renaissance qui rappelle l'expédition annule son rappel")]
        public void Ce_qui_n_a_plus_lieu_est_annule()
        {
            var etat = EtatDeTravail.Creer();
            var enRoute = etat with { Cycle = etat.Cycle with { Expedition = new EtatExpedition("vairon", "gour", 3600, new Decimal(10)) } };
            var programmes = Rappels.Programmer(enRoute, 0);
            var sans = etat with { Cycle = etat.Cycle with { Expedition = null } };
            var r = Rappels.Reconcilier(programmes, Rappels.Programmer(sans, 1000));
            Assert.That(r.Annuler.Any(x => x.Genre == GenreDeRappel.ExpeditionRentree), Is.True);
            Assert.That(r.Programmer.Any(x => x.Genre == GenreDeRappel.ExpeditionRentree), Is.False);
        }

        [Test, Description("rien ne bouge : rien à faire ; l'instant bouge : on reprogramme")]
        public void Reconcilier_ne_touche_que_ce_qui_change()
        {
            var a = new RappelProgramme(GenreDeRappel.ExpeditionRentree, 3_600_000, "x", false);
            var stable = Rappels.Reconcilier(new[] { a }, new[] { a with { InstantMs = a.InstantMs + 1000 } });
            Assert.That(stable.Annuler, Is.Empty);
            Assert.That(stable.Programmer, Is.Empty);
            var bouge = Rappels.Reconcilier(new[] { a }, new[] { a with { InstantMs = a.InstantMs + 600_000 } });
            Assert.That(bouge.Annuler.Count, Is.EqualTo(1));
            Assert.That(bouge.Programmer.Single().InstantMs, Is.EqualTo(a.InstantMs + 600_000));
        }

        [Test, Description("prévoir ne touche pas à la partie : un rappel ne crédite rien")]
        public void Prevoir_ne_change_rien()
        {
            var etat = EtatDeTravail.Creer();
            etat = etat with { Cycle = etat.Cycle with { Expedition = new EtatExpedition("vairon", "gour", 3600, new Decimal(10)) } };
            var avant = Persistance.Exporter(etat, 0);
            Rappels.Programmer(etat, 0);
            Assert.That(Persistance.Exporter(etat, 0), Is.EqualTo(avant));
        }
}
}
