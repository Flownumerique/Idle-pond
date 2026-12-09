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

        [Test, Description("le Carnet paraît à la première entrée à lire : un succès, un chapitre")]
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
            Assert.That(Revelation.Montre(etat, Tiroir.Journal), Is.False, "rien à lire encore");
            var avecUnChapitre = etat with
            {
                Permanent = etat.Permanent with
                {
                    Chapitres = new Dictionary<string, EntreeDeSucces> { [Chapitres.Tous.First().Id] = new EntreeDeSucces(0, default) },
                },
            };
            Assert.That(Revelation.Montre(avecUnChapitre, Tiroir.Journal), Is.True, "un chapitre à lire");
        }

        [Test, Description("arbitrage du 2026-12-09 : Explorer quand le passage au Gour peut s'ouvrir, pas avant")]
        public void Explorer_au_passage_du_gour()
        {
            var depart = Neuve();
            var gour = Assises.Toutes[1];
            var riche = new Decimal(1e30);
            var neuve = depart with { Permanent = depart.Permanent with { ContenanceMana = riche } };
            Assert.That(Revelation.Montre(neuve with { Cycle = neuve.Cycle with { ManaCourant = Decimal.Zero } }, Tiroir.Debloquer), Is.False, "partie neuve");

            // Juste avant le seuil : on est devant la percée, mais rien ne l'ouvre.
            var devant = neuve with { Cycle = neuve.Cycle with { PaliersOuverts = gour.IndexPremierPalier, ManaCourant = riche } };
            Assert.That(Economie.EstUnePercee(devant.Cycle.PaliersOuverts), Is.True, "la fixture : le prochain creux est la percée");
            Assert.That(Economie.PerceeOuverte(devant), Is.False, "la fixture : des tribus restent à rallier");
            Assert.That(Revelation.Montre(devant, Tiroir.Debloquer), Is.False, "la percée est fermée");

            // Les tribus ralliées mais pas de quoi payer : toujours rien.
            var especes = new Dictionary<string, EtatEspece>(devant.Cycle.Especes);
            foreach (var tribu in Economie.TribusARallierPourPercer(devant))
                especes[tribu.Id] = new EtatEspece(true, 1);
            var rallies = devant with { Cycle = devant.Cycle with { Especes = especes } };
            var pauvre = rallies with { Cycle = rallies.Cycle with { ManaCourant = Decimal.Zero } };
            Assert.That(Economie.PerceeOuverte(pauvre), Is.True);
            Assert.That(Revelation.Montre(pauvre, Tiroir.Debloquer), Is.False, "le creux n'est pas payable");

            // Au seuil : le passage s'ouvre.
            Assert.That(Revelation.Montre(rallies, Tiroir.Debloquer), Is.True, "le passage s'ouvre");

            // Une sauvegarde avancée rechargée : le Gour est creusé, l'entrée est là sans mana.
            var avance = neuve with { Cycle = neuve.Cycle with { PaliersOuverts = gour.IndexPremierPalier + 1, ManaCourant = Decimal.Zero } };
            Assert.That(Revelation.Montre(avance, Tiroir.Debloquer), Is.True, "le passage est franchi");

            // Un achat n'est pas une destination.
            var bonus = neuve with { Cycle = neuve.Cycle with { ManaCourant = Economie.CoutDeBonus(neuve, RegistreDesBonus.ParId("noue-vase")) } };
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
