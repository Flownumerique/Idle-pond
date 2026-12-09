using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Les menus et les statistiques se révèlent quand ils deviennent utiles (ticket #23,
    /// 2026-12-07), d'après l'état seul : une partie reprise retrouve d'emblée ce qu'elle a acquis.
    /// </summary>
    public class RevelationTests
    {
        static EtatJeu Neuve() => Reducteur.EtatInitial(1);

        [Test, Description("une partie neuve : Toi, et rien de ce qui ne sert pas encore")]
        public void Une_partie_neuve_ne_montre_que_l_utile()
        {
            var etat = Neuve() with { Cycle = Neuve().Cycle with { ManaCourant = Decimal.Zero } };
            Assert.That(Revelation.Montre(etat, Tiroir.Toi), Is.True);
            Assert.That(Revelation.Montre(etat, Tiroir.Especes), Is.False, "pas un banc payable");
            Assert.That(Revelation.Montre(etat, Tiroir.Journal), Is.False, "rien de découvert");
            Assert.That(Revelation.Montre(etat, Tiroir.Debloquer), Is.False, "rien à acheter là");
            Assert.That(Revelation.Montre(etat, Tiroir.Oeuf), Is.False, "la renaissance est loin");
            Assert.That(Revelation.SouffleUtile(etat), Is.False);
        }

        [Test, Description("Espèces paraît quand le premier banc est payable, et reste avec un rallié")]
        public void Especes_au_premier_banc()
        {
            var etat = Neuve();
            var vairon = Especes.Toutes.First(e => e.Id == "vairon");
            var payable = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.CoutDeDeblocage(etat, vairon) } };
            Assert.That(Revelation.Montre(payable, Tiroir.Especes), Is.True);
            var rallie = Reducteur.Debloquer(payable, "vairon");
            var pauvre = rallie with { Cycle = rallie.Cycle with { ManaCourant = Decimal.Zero } };
            Assert.That(Revelation.Montre(pauvre, Tiroir.Especes), Is.True, "un rallié garde le tiroir");
        }

        [Test, Description("la Bibliothèque paraît à la première découverte : un succès, un second creux")]
        public void La_bibliotheque_a_la_premiere_decouverte()
        {
            var etat = Neuve();
            var succes = RegistreDesSucces.Tous.First().Id;
            var avecUnSucces = etat with
            {
                Permanent = etat.Permanent with
                {
                    Succes = new Dictionary<string, EntreeDeSucces>(etat.Permanent.Succes) { [succes] = new EntreeDeSucces(0, default) },
                },
            };
            Assert.That(Revelation.Montre(avecUnSucces, Tiroir.Journal), Is.True);
            var plusBas = etat with { Cycle = etat.Cycle with { PaliersOuverts = etat.Cycle.PaliersOuverts + 1 } };
            Assert.That(Revelation.Montre(plusBas, Tiroir.Journal), Is.True);
        }

        [Test, Description("arbitrage du 2026-12-09 : Explorer, qui ne montre que des destinations, à la première descente")]
        public void Explorer_a_la_premiere_descente()
        {
            var etat = Neuve() with { Cycle = Neuve().Cycle with { ManaCourant = Decimal.Zero } };
            Assert.That(Revelation.Montre(etat, Tiroir.Debloquer), Is.False);
            var plusBas = etat with { Cycle = etat.Cycle with { PaliersOuverts = 2 } };
            Assert.That(Revelation.Montre(plusBas, Tiroir.Debloquer), Is.True, "la première descente");
            var bonus = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.CoutDeBonus(etat, RegistreDesBonus.ParId("noue-vase")) } };
            Assert.That(Revelation.Montre(bonus, Tiroir.Debloquer), Is.False, "un achat n'est pas une destination");
        }

        [Test, Description("arbitrage du 2026-12-09 : Mare paraît aussi quand une amélioration du lieu est payable, ou déjà achetée")]
        public void Mare_a_la_premiere_amelioration_du_lieu()
        {
            var etat = Neuve() with { Cycle = Neuve().Cycle with { ManaCourant = Decimal.Zero } };
            var vase = RegistreDesBonus.ParId("noue-vase");
            var payable = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.CoutDeBonus(etat, vase) } };
            if (Economie.BonusOuvert(payable, vase))
                Assert.That(Revelation.Montre(payable, Tiroir.Especes), Is.True, "une amélioration du lieu payable");
            var achete = etat with { Cycle = etat.Cycle with { Bonus = new Dictionary<string, int> { ["noue-vase"] = 1 } } };
            Assert.That(Revelation.Montre(achete, Tiroir.Especes), Is.True, "une amélioration déjà achetée");
            var technique = etat with { Cycle = etat.Cycle with { Bonus = new Dictionary<string, int> { ["technique-pelle"] = 1 } } };
            Assert.That(Revelation.Montre(technique, Tiroir.Especes), Is.False, "une technique est chez le héros");
        }

        [Test, Description("l'œuf et le Souffle à l'approche d'une renaissance, et pour toujours après la première")]
        public void L_oeuf_et_le_souffle_a_l_approche_de_la_renaissance()
        {
            var etat = Neuve();
            var bloque = etat with { Cycle = etat.Cycle with { PaliersOuverts = Assises.PALIERS_LIVRES } };
            Assert.That(Economie.EstBloque(bloque), Is.True, "la fixture : plus rien à creuser");
            Assert.That(Revelation.Montre(bloque, Tiroir.Oeuf), Is.True);
            Assert.That(Revelation.SouffleUtile(bloque), Is.True);
            var revenu = etat with { Permanent = etat.Permanent with { NombreDeRenaissances = 1 } };
            foreach (var tiroir in new[] { Tiroir.Toi, Tiroir.Especes, Tiroir.Debloquer, Tiroir.Oeuf, Tiroir.Journal })
                Assert.That(Revelation.Montre(revenu, tiroir), Is.True, tiroir.ToString());
        }

        [Test, Description("une fois révélé, un menu ne se cache plus pendant la séance")]
        public void Une_revelation_ne_se_reprend_pas()
        {
            var revelees = new Revelation.Memoire();
            var etat = Neuve();
            var bloque = etat with { Cycle = etat.Cycle with { PaliersOuverts = Assises.PALIERS_LIVRES } };
            Assert.That(revelees.Montre(bloque, Tiroir.Oeuf), Is.True);
            Assert.That(revelees.Montre(etat, Tiroir.Oeuf), Is.True, "l'œuf reste");
        }
    }
}
