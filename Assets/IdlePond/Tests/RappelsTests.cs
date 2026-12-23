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

        [Test, Description("2026-12-23 : le creux payable est une estimation, vérifiée sur le noyau")]
        public void Le_creux_payable_est_une_estimation_verifiee()
        {
            var etat = Vide(EtatDeTravail.Creer());
            var attente = Rappels.AttenteDuCreuxPayable(etat);
            Assert.That(attente, Is.Not.Null);
            var cout = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
            Assert.That(Reducteur.Tick(etat, attente.Value * 1.01 + 1).Cycle.ManaCourant.Gte(cout), Is.True);
            if (attente.Value > 10) Assert.That(Reducteur.Tick(etat, attente.Value * 0.9).Cycle.ManaCourant.Gte(cout), Is.False);
            var rappels = Rappels.Prevoir(etat).Where(r => r.Genre == GenreDeRappel.CreuxPayable).ToList();
            if (Rappels.DELAI_MIN_S <= attente.Value)
            {
                Assert.That(rappels.Single().Estime, Is.True);
                Assert.That(rappels.Single().Texte, Is.EqualTo(Textes.Ecran.RAPPEL_CREUX_PAYABLE));
            }
            else Assert.That(rappels, Is.Empty);
        }

        [Test, Description("un creux déjà payable ne rappelle rien")]
        public void Un_creux_deja_payable_ne_rappelle_rien()
        {
            var etat = EtatDeTravail.Creer();
            var riche = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts) } };
            Assert.That(Rappels.AttenteDuCreuxPayable(riche), Is.Null);
            Assert.That(Rappels.Prevoir(riche).Any(r => r.Genre == GenreDeRappel.CreuxPayable), Is.False);
        }

        [Test, Description("capacité éteinte : la mare n'est jamais pleine, rien ne l'annonce")]
        public void Sans_capacite_la_mare_pleine_n_arrive_pas()
        {
            Assume.That(Constantes.CONTENANCE_ACTIVE, Is.False);
            Assert.That(Rappels.AttenteDeLaMarePleine(Vide(EtatDeTravail.Creer())), Is.Null);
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
