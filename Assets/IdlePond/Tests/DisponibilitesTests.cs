using System.Collections.Generic;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// L'état commun d'un achat (ticket #56) : payable ou pourquoi pas, et l'attente estimée par
    /// le réducteur de la partie rejoué sur une copie — jamais par une formule à part.
    /// </summary>
    public class DisponibilitesTests
    {
        static EtatJeu Productif(double mana, double contenance)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, 5) };
            return e with
            {
                Cycle = e.Cycle with { Especes = especes, ManaCourant = new Decimal(mana) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(contenance) },
            };
        }

        [Test]
        public void Payable_quand_le_mana_y_est_et_que_la_mare_le_porte()
        {
            var etat = Productif(1000, 1e9);
            var d = Disponibilites.EnMana(etat, new Decimal(500));
            Assert.That(d.Payable, Is.True);
            Assert.That(Format.RaisonDeBlocage(d), Is.Null, "rien à expliquer");
        }

        [Test]
        public void L_attente_est_celle_du_reducteur()
        {
            var etat = Productif(0, 1e12);
            var production = Economie.ProductionTotaleParSeconde(etat);
            Assume.That(production.Gt(0), Is.True);
            var prix = production.Mul(120);
            var d = Disponibilites.EnMana(etat, prix);
            Assert.That(d.Cause, Is.EqualTo(CauseDeBlocage.ManqueDeMana));
            Assert.That(d.AttenteSecondes, Is.Not.Null);
            var t = d.AttenteSecondes.Value;
            Assert.That(t, Is.EqualTo(120).Within(1));
            Assert.That(Reducteur.Tick(etat, t * 1.002 + 0.01).Cycle.ManaCourant.Gte(prix), Is.True, "à l'heure dite, c'est payable");
            Assert.That(Reducteur.Tick(etat, t * 0.98).Cycle.ManaCourant.Lt(prix), Is.True, "pas avant");
            Assert.That(etat.Cycle.ManaCourant.Eq(0), Is.True, "l'estimation ne touche pas à la partie");
            StringAssert.StartsWith("Manque ", Format.RaisonDeBlocage(d));
            StringAssert.Contains("environ", Format.RaisonDeBlocage(d));
        }

        [Test]
        public void Une_contenance_qui_monte_avec_le_sejour_compte_dans_l_attente()
        {
            var etat = Productif(0, 100);
            var maintenant = Economie.Contenance(etat);
            var auMieux = Disponibilites.ContenanceAtteignable(etat);
            Assume.That(auMieux.Gt(maintenant.Mul(1.5)), Is.True);
            // Au-dessus de la contenance actuelle, mais à portée de séjour.
            var prix = maintenant.Mul(1.2);
            var d = Disponibilites.EnMana(etat, prix);
            Assert.That(d.Cause, Is.EqualTo(CauseDeBlocage.ManqueDeMana));
            if (d.AttenteSecondes.HasValue)
                Assert.That(Reducteur.Tick(etat, d.AttenteSecondes.Value * 1.01 + 1).Cycle.ManaCourant.Gte(prix), Is.True);
        }

        [Test]
        public void Au_dela_de_ce_que_la_mare_peut_contenir_l_attente_n_y_mene_pas()
        {
            Assume.That(Constantes.CONTENANCE_ACTIVE, Is.True, "capacité éteinte (2026-12-21) : rien n'est trop cher pour une vie");
            var etat = Productif(0, 100);
            var prix = Disponibilites.ContenanceAtteignable(etat).Mul(10);
            var d = Disponibilites.EnMana(etat, prix);
            Assert.That(d.Cause, Is.EqualTo(CauseDeBlocage.Contenance));
            Assert.That(d.AttenteSecondes, Is.Null, "pas de compte à rebours fictif");
            StringAssert.Contains("renaissance", Format.RaisonDeBlocage(d));
        }

        [Test]
        public void Le_souffle_ne_s_attend_pas()
        {
            var etat = Productif(0, 1e9);
            etat = etat with { Permanent = etat.Permanent with { Souffle = new Decimal(2) } };
            var d = Disponibilites.EnSouffle(etat, new Decimal(5));
            Assert.That(d.Cause, Is.EqualTo(CauseDeBlocage.ManqueDeSouffle));
            Assert.That(d.Manque.Eq(3), Is.True);
            Assert.That(d.AttenteSecondes, Is.Null);
            StringAssert.Contains("œuf", Format.RaisonDeBlocage(d));
            Assert.That(Disponibilites.EnSouffle(etat, new Decimal(2)).Payable, Is.True);
        }

        [Test]
        public void Condition_et_maximum_se_disent()
        {
            Assert.That(Format.RaisonDeBlocage(Disponibilites.SousCondition(new Decimal(10), "s’ouvre à la maîtrise 3")),
                Is.EqualTo("s’ouvre à la maîtrise 3"));
            Assert.That(Format.RaisonDeBlocage(Disponibilites.AuMaximum()), Is.EqualTo("Au maximum"));
        }

        [Test]
        public void Les_tres_grands_nombres_ne_cassent_rien()
        {
            var etat = Productif(0, 1e300);
            var d = Disponibilites.EnMana(etat, Decimal.Pow10(280));
            Assert.That(d.Payable, Is.False);
            Assert.That(Format.RaisonDeBlocage(d), Is.Not.Null.And.Not.Empty);
        }
    
        static EtatJeu ALaPierre(double mana)
        {
            var e = Productif(mana, 1e6);
            return e with { Cycle = e.Cycle with { PaliersOuverts = Constantes.NOMBRE_DE_PALIERS } };
        }

        [Test, Description("#56, 2026-12-10 : dédier suit la vraie condition de la pierre")]
        public void Dedier_suit_la_condition_de_la_pierre()
        {
            var pleine = ALaPierre(0);
            pleine = pleine with { Cycle = pleine.Cycle with { ManaCourant = Pierre.Prix(pleine) } };
            Assert.That(Disponibilites.PourDedier(pleine).Payable, Is.EqualTo(Pierre.PeutDedier(pleine)));

            var vide = ALaPierre(0);
            var d = Disponibilites.PourDedier(vide);
            Assert.That(d.Payable, Is.False);
            if (d.AttenteSecondes is double t)
                Assert.That(Pierre.PeutDedier(Reducteur.Tick(vide, t * 1.01 + 1)), Is.True, "l'attente mène vraiment à l'offrande");

            var loin = Productif(0, 1e6);
            Assert.That(Disponibilites.PourDedier(loin).AttenteSecondes, Is.Null, "pierre non atteinte : pas d'estimation");
        }
}
}
