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
    /// Le volet « Creuser moins cher » (ticket #32) : à 4 brasses, Vase meuble et Pelle de nacre
    /// côte à côte, avec le prix réel de la prochaine descente avant et après, calculé par le
    /// réducteur de l'achat. Consulter ne dépense rien.
    /// </summary>
    public class ReductionsTests
    {
        static EtatJeu QuatreBrasses(double mana)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, 3) };
            return e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 4, Especes = especes, ManaCourant = new Decimal(mana) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            };
        }

        [Test]
        public void A_quatre_brasses_Creuser_compare_le_bonus_du_lieu_et_la_technique()
        {
            var etat = QuatreBrasses(1e9);
            var reductions = Reductions.PourCreuser(etat);
            var ids = reductions.Select(r => r.Bonus.Id).ToList();
            Assert.That(ids, Does.Contain("noue-vase"));
            Assert.That(ids, Does.Contain("technique-pelle"));
            Assert.That(reductions.All(r => r.Bonus.Terme == TermeDeFormule.CoutCreuser), Is.True);
            foreach (var r in reductions.Where(r => r.Ouvert && !r.AuMaximum))
            {
                Assert.That(r.Avant.Eq(Economie.CoutDeDescente(etat, 4)), Is.True, r.Bonus.Id);
                Assert.That(r.Apres.Lt(r.Avant), Is.True, r.Bonus.Id + " baisse le prix");
                // L'après est celui que l'achat donne vraiment.
                var achete = Reducteur.AcheterUnBonus(etat, r.Bonus.Id);
                Assert.That(r.Apres.Eq(Economie.CoutDeDescente(achete, 4)), Is.True, r.Bonus.Id);
            }
            Assert.That(Reductions.UneAchetable(reductions, etat), Is.True);
            Assert.That(Reductions.UneAchetable(reductions, QuatreBrasses(0)), Is.False);
        }

        [Test]
        public void L_avant_compte_les_autres_reductions_actives()
        {
            var etat = Reducteur.AcheterUnBonus(QuatreBrasses(1e9), "noue-vase");
            Assert.That(Economie.RangDeBonus(etat, "noue-vase"), Is.EqualTo(1));
            var pelle = Reductions.PourCreuser(etat).Single(r => r.Bonus.Id == "technique-pelle");
            Assert.That(pelle.Avant.Eq(Economie.CoutDeDescente(etat, 4)), Is.True);
            Assert.That(pelle.Avant.Lt(Economie.CoutDeDescente(QuatreBrasses(1e9), 4)), Is.True, "le Vase meuble acheté compte");
            var vase = Reductions.PourCreuser(etat).Single(r => r.Bonus.Id == "noue-vase");
            Assert.That(vase.Rang, Is.EqualTo(1));
        }

        [Test]
        public void Consulter_ne_depense_rien_et_tout_creuse_ne_propose_rien()
        {
            var etat = QuatreBrasses(1e9);
            var mana = etat.Cycle.ManaCourant;
            _ = Reductions.PourCreuser(etat);
            _ = Reductions.PourAmeliorer(etat);
            Assert.That(etat.Cycle.ManaCourant.Eq(mana), Is.True);
            Assert.That(etat.Cycle.Bonus.Count, Is.EqualTo(0));
            var fond = etat with { Cycle = etat.Cycle with { PaliersOuverts = Constantes.NOMBRE_DE_PALIERS } };
            if (Economie.ToutEstCreuse(fond)) Assert.That(Reductions.PourCreuser(fond), Is.Empty);
        }

        [Test]
        public void Ameliorer_rattache_Geste_sur_au_niveau_d_une_espece_accueillie()
        {
            var etat = QuatreBrasses(1e9);
            var geste = Reductions.PourAmeliorer(etat).Single(r => r.Bonus.Id == "technique-geste");
            Assert.That(geste.Espece, Is.Not.Null);
            Assert.That(geste.Espece.Id, Is.EqualTo("vairon"));
            Assert.That(geste.Avant.Eq(Economie.CoutDeNiveau(etat, geste.Espece, 3)), Is.True);
            if (geste.Ouvert) Assert.That(geste.Apres.Lt(geste.Avant), Is.True);
        }
    }
}
