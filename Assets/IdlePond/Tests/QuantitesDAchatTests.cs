using System.Collections.Generic;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le panneau Mare refait (2026-12-21) : la quantité achetée se choisit une fois, en haut
    /// (×1, ×5, ×10, Max) ; chaque tribu a un seul bouton qui la suit.
    /// </summary>
    public class QuantitesDAchatTests
    {
        static readonly Espece VAIRON = Especes.ParId("vairon");

        static EtatJeu Avec(double mana, int niveau)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, niveau) };
            return e with
            {
                Cycle = e.Cycle with { ManaCourant = new Decimal(mana), Especes = especes },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            };
        }

        [TestCase(QuantiteDAchat.Un, 1)]
        [TestCase(QuantiteDAchat.Cinq, 5)]
        [TestCase(QuantiteDAchat.Dix, 10)]
        public void Un_cinq_dix_achetent_exactement(QuantiteDAchat quantite, int crans)
        {
            var etat = Avec(1e9, 4);
            var attendu = Economie.LotDeNiveauxExact(etat, VAIRON, crans);
            var lot = QuantitesDAchat.Lot(etat, VAIRON, quantite);
            Assert.That(lot.Crans, Is.EqualTo(crans));
            Assert.That(lot.Cout.ToNumber(), Is.EqualTo(attendu.Cout.ToNumber()));
            Assert.That(lot.Payable, Is.True);
        }

        [Test]
        public void Dix_impayable_garde_le_prix_des_dix()
        {
            var etat = Avec(0, 4);
            var lot = QuantitesDAchat.Lot(etat, VAIRON, QuantiteDAchat.Dix);
            Assert.That(lot.Crans, Is.EqualTo(10));
            Assert.That(lot.Cout.ToNumber(), Is.EqualTo(Economie.LotDeNiveauxExact(etat, VAIRON, 10).Cout.ToNumber()));
            Assert.That(lot.Payable, Is.False);
        }

        [Test]
        public void Max_sans_mana_dit_un_niveau_impayable()
        {
            var etat = Avec(0, 4);
            var lot = QuantitesDAchat.Lot(etat, VAIRON, QuantiteDAchat.Max);
            Assert.That(lot.Crans, Is.EqualTo(1));
            Assert.That(lot.Cout.ToNumber(), Is.EqualTo(Economie.CoutDeNiveau(etat, VAIRON, 4).ToNumber()));
            Assert.That(lot.Payable, Is.False);
        }

        [Test]
        public void Max_paie_autant_que_possible()
        {
            var etat = Avec(5000, 4);
            var attendu = Economie.LotMaximalDeNiveaux(etat, VAIRON);
            var lot = QuantitesDAchat.Lot(etat, VAIRON, QuantiteDAchat.Max);
            Assert.That(attendu.Crans, Is.GreaterThan(1), "le test suppose plusieurs niveaux payables");
            Assert.That(lot.Crans, Is.EqualTo(attendu.Crans));
            Assert.That(lot.Cout.ToNumber(), Is.EqualTo(attendu.Cout.ToNumber()));
            Assert.That(lot.Payable, Is.True);
        }

        [Test]
        public void Un_reglage_ancien_se_relit_en_x1()
        {
            var r = Reglages.Deserialiser("{\"version\": 2, \"muet\": true}", out var lisible);
            Assert.That(lisible, Is.True);
            Assert.That(r.QuantiteDAchat, Is.EqualTo(QuantiteDAchat.Un));
        }

        [Test]
        public void Le_choix_se_garde_dans_le_fichier()
        {
            var r = Reglages.ParDefaut with { QuantiteDAchat = QuantiteDAchat.Dix };
            Assert.That(Reglages.Deserialiser(Reglages.Serialiser(r), out _).QuantiteDAchat, Is.EqualTo(QuantiteDAchat.Dix));
        }

        [Test]
        public void Libelles()
        {
            Assert.That(QuantitesDAchat.Libelle(QuantiteDAchat.Un), Is.EqualTo("×1"));
            Assert.That(QuantitesDAchat.Libelle(QuantiteDAchat.Cinq), Is.EqualTo("×5"));
            Assert.That(QuantitesDAchat.Libelle(QuantiteDAchat.Dix), Is.EqualTo("×10"));
            Assert.That(QuantitesDAchat.Libelle(QuantiteDAchat.Max), Is.EqualTo("Max"));
        }
    }
}
