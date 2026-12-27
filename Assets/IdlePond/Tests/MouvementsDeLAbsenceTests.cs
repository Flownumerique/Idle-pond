using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// « Ce qui s'est passé pendant » (2026-12-01) : ce qui a bougé pendant l'absence, lu sur
    /// les deux états, et montré seulement avec le dernier nœud d'Entretien.
    public class MouvementsDeLAbsenceTests
    {
        static EtatJeu Depart() => Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);

        static EtatJeu Avec(EtatJeu e, string espece, bool debloquee, int niveau) => e with
        {
            Cycle = e.Cycle with
            {
                Especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { [espece] = new EtatEspece(debloquee, niveau) },
            },
        };

        [Test, Description("rien n'a bougé : vide")]
        public void Rien_n_a_bouge()
        {
            var e = Depart();
            Assert.That(MouvementsDeLAbsence.Entre(e, e).Vide, Is.True);
            Assert.That(Format.LignesDeLAbsence(MouvementsDeLAbsence.Entre(e, e)), Is.EqualTo(new[] { E.RETOUR_RIEN_D_AUTRE }));
            Assert.That(Format.LignesDeLAbsence(null), Is.Empty);
        }

        [Test, Description("les creux, les tribus ralliées, les crans, le héros, les bonus et l'arbre")]
        public void Tout_ce_qui_bouge_se_lit()
        {
            var avant = Avec(Depart(), "vairon", true, 3);
            avant = avant with { Cycle = avant.Cycle with { PaliersOuverts = 2, NiveauDuHeros = 2 } };
            var apres = Avec(Avec(avant, "vairon", true, 15), "loche", true, 1);
            apres = apres with
            {
                Cycle = apres.Cycle with
                {
                    PaliersOuverts = 5,
                    NiveauDuHeros = 4,
                    Bonus = new Dictionary<string, int>(apres.Cycle.Bonus) { ["noue-vase"] = 2 },
                },
                Permanent = apres.Permanent with
                {
                    NoeudsTechnique = apres.Permanent.NoeudsTechnique.Append("entretien-rapport").ToList(),
                },
            };

            var m = MouvementsDeLAbsence.Entre(avant, apres);

            Assert.That(m.CreuxOuverts, Is.EqualTo(3));
            Assert.That(m.TribusRalliees, Is.EqualTo(new[] { "loche" }));
            Assert.That(m.Crans, Is.EqualTo(new[] { ("vairon", 12), ("loche", 1) }));
            Assert.That(m.CroissancesDuHeros, Is.EqualTo(2));
            Assert.That(m.Bonus, Is.EqualTo(new[] { ("noue-vase", 2) }));
            Assert.That(m.NoeudsAppris, Is.EqualTo(new[] { "entretien-rapport" }));

            var lignes = Format.LignesDeLAbsence(m);
            Assert.That(lignes, Is.EqualTo(new[]
            {
                "Le peuple a creusé 3 creux de plus.",
                "Accueillies sans toi : la loche.",
                "Le vairon : +12 niveaux",
                "La loche : +1 niveau",
                "Tu as grandi 2 fois.",
                "Vase nourricière : +2 rangs",
                "Appris : Ce qui s’est passé pendant.",
            }));
        }

        [Test, Description("une énumération : « a », « a et b », « a, b et c »")]
        public void Enumerer()
        {
            Assert.That(Format.Enumerer(new[] { "a" }), Is.EqualTo("a"));
            Assert.That(Format.Enumerer(new[] { "a", "b" }), Is.EqualTo("a et b"));
            Assert.That(Format.Enumerer(new[] { "a", "b", "c" }), Is.EqualTo("a, b et c"));
        }

        [Test, Description("le rapport ne porte ce qui a bougé qu'avec le nœud « Ce qui s'est passé pendant »")]
        public void Seulement_avec_le_noeud()
        {
            var avant = Depart();
            var apres = avant with { Cycle = avant.Cycle with { PaliersOuverts = avant.Cycle.PaliersOuverts + 1 } };
            Assert.That(RapportDeRetour.Entre(avant, apres, 3600, 3600, null).Mouvements, Is.Null);

            var savant = apres with
            {
                Permanent = apres.Permanent with
                {
                    NoeudsTechnique = NoeudsTechnique.Tous.Where(n => n.Id == "entretien-rapport").Select(n => n.Id).ToList(),
                },
            };
            var rapport = RapportDeRetour.Entre(avant, savant, 3600, 3600, null);
            Assert.That(rapport.Mouvements, Is.Not.Null);
            Assert.That(rapport.Mouvements.CreuxOuverts, Is.EqualTo(1));
        }
    }
}
