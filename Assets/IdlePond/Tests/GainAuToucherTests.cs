using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le gain au toucher se perçoit (ticket #18, 2026-12-07) : la barre garde une décimale tant
    /// qu'un toucher rapporte une fraction de mana, et les rafales se regroupent en un seul
    /// chiffre qui garde le montant exact.
    /// </summary>
    public class GainAuToucherTests
    {
        const long DEPART = 1_700_000_000_000L;

        [SetUp, TearDown]
        public void RemettreLaNotation() => Format.Notation = Notation.Suffixes;

        static GainDuToucher Gain(double mana, bool plein = false) => new GainDuToucher(new Decimal(mana), new Decimal(mana * 10), plein);

        [Test, Description("une décimale au dixième, arrondie vers le bas, sous mille")]
        public void Le_montant_au_dixieme()
        {
            Assert.That(Format.MontantAuDixieme(new Decimal(41.37)), Is.EqualTo("41,3"));
            Assert.That(Format.MontantAuDixieme(new Decimal(58)), Is.EqualTo("58,0"));
            Assert.That(Format.MontantAuDixieme(new Decimal(0.1)), Is.EqualTo("0,1"));
            Assert.That(Format.MontantAuDixieme(new Decimal(999.96)), Is.EqualTo("999,9"));
            // Dès mille, l'écriture habituelle : un dixième n'y bouge plus rien.
            Assert.That(Format.MontantAuDixieme(new Decimal(1500)), Is.EqualTo(Format.Montant(new Decimal(1500))));
        }

        [Test, Description("la barre garde la décimale tant que le toucher rapporte une fraction")]
        public void La_decimale_tant_que_le_toucher_rapporte_une_fraction()
        {
            Assert.That(Format.ToucherFractionnaire(new Decimal(0.1)), Is.True);
            Assert.That(Format.ToucherFractionnaire(new Decimal(2.5)), Is.True);
            Assert.That(Format.ToucherFractionnaire(new Decimal(2)), Is.False);
            Assert.That(Format.ToucherFractionnaire(new Decimal(12.02)), Is.False, "un centième ne se voit pas au dixième");
            Assert.That(Format.ToucherFractionnaire(new Decimal(1500.5)), Is.False);
        }

        [Test, Description("une partie neuve : le toucher rapporte une fraction, la barre l'écrit au dixième")]
        public void Une_partie_neuve_se_lit_au_dixieme()
        {
            var etat = Reducteur.EtatInitial(1);
            var valeur = Economie.ValeurDuToucher(etat);
            Assert.That(Format.ToucherFractionnaire(valeur), Is.EqualTo(System.Math.Abs(valeur.ToNumber() - System.Math.Round(valeur.ToNumber())) >= 0.05));
            Assert.That(Barre.TexteDuMana(etat with { Cycle = etat.Cycle with { ManaCourant = new Decimal(41.37) } }),
                Is.EqualTo(Format.ToucherFractionnaire(valeur) ? "41,3" : "41"));
        }

        [Test, Description("dix touchers rapprochés au même endroit : un seul chiffre, la somme exacte")]
        public void Une_rafale_se_regroupe_sans_perdre_le_montant()
        {
            var rafale = new RafaleDeTouchers();
            var attendu = Decimal.Zero;
            for (var i = 0; i < 10; i++)
            {
                var gain = Gain(0.1);
                attendu = attendu.Add(gain.Mana);
                var regroupe = rafale.Ajouter(gain, 1000 + i * 80, new Vector2(100 + i, 200));
                Assert.That(regroupe, Is.EqualTo(i > 0), $"toucher {i + 1}");
            }
            Assert.That(rafale.Total.Mana.ToString(), Is.EqualTo(attendu.ToString()));
            Assert.That(CoucheDuToucher.TexteDeLEnvol(rafale.Total), Is.EqualTo("+1,0").Or.EqualTo("+1"));
        }

        [Test, Description("une pause, un autre endroit ou une mare devenue pleine : une nouvelle rafale")]
        public void Une_rafale_se_coupe()
        {
            var rafale = new RafaleDeTouchers();
            rafale.Ajouter(Gain(0.1), 1000, new Vector2(100, 200));
            Assert.That(rafale.Ajouter(Gain(0.1), 1000 + RafaleDeTouchers.FENETRE_MS + 1, new Vector2(100, 200)), Is.False, "trop tard");
            Assert.That(rafale.Ajouter(Gain(0.1), 2000, new Vector2(100 + RafaleDeTouchers.RAYON_PX + 1, 200)), Is.False, "trop loin");
            Assert.That(rafale.Ajouter(Gain(0.1, plein: true), 2050, new Vector2(100 + RafaleDeTouchers.RAYON_PX + 1, 200)), Is.False, "plus la même chose à dire");
            Assert.That(rafale.Total.Plein, Is.True);
            Assert.That(rafale.Total.APorter.ToString(), Is.EqualTo(new Decimal(1).ToString()));
        }

        [Test, Description("dix touchers créditent dix fois le gain rendu, rien de plus, rien de moins")]
        public void Dix_touchers_creditent_dix_fois_le_gain()
        {
            var horloge = new HorlogeFigee(DEPART);
            var depart = Reducteur.EtatInitial(1);
            var partie = new Partie(horloge, depart);
            var rendus = Enumerable.Range(0, 10).Select(_ =>
            {
                horloge.AvancerMs(90);
                return partie.Toucher();
            }).ToList();
            Assert.That(rendus.All(g => g.Mana.Gt(0)), Is.True, "chaque toucher rapporte");
            var somme = rendus.Aggregate(Decimal.Zero, (s, g) => s.Add(g.Mana));
            var credite = partie.Etat.Cycle.ManaCourant.Sub(depart.Cycle.ManaCourant);
            Assert.That(System.Math.Abs(credite.ToNumber() - somme.ToNumber()), Is.LessThan(1e-9));
            Assert.That(System.Math.Abs(somme.ToNumber() - 10 * Economie.ValeurDuToucher(depart).ToNumber()),
                Is.LessThan(1e-9 + 0.01 * somme.ToNumber()), "dix fois la valeur d'un toucher");
        }
    }
}
