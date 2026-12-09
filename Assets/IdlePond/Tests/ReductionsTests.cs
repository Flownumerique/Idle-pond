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

        /* ─── Arbitrage du 2026-12-09 : l'effet réel d'un rang, dans Mare → Améliorations ─── */

        [Test, Description("ticket #32 : avant le Gour, Vase meuble dit le prix de la prochaine descente avant et après, celui que l'achat donne")]
        public void Vase_meuble_dit_l_effet_reel_sur_la_prochaine_descente()
        {
            var etat = QuatreBrasses(1e9);
            var vase = Reductions.De(etat, RegistreDesBonus.ParId("noue-vase"));
            Assert.That(vase, Is.Not.Null);
            Assert.That(vase.Ouvert, Is.True);
            Assert.That(vase.Rang, Is.EqualTo(0));
            Assert.That(vase.Cout.Eq(Economie.CoutDeBonus(etat, vase.Bonus)), Is.True);
            Assert.That(vase.Avant.Eq(Economie.CoutDeDescente(etat, 4)), Is.True);
            var achete = Reducteur.AcheterUnBonus(etat, "noue-vase");
            Assert.That(vase.Apres.Eq(Economie.CoutDeDescente(achete, 4)), Is.True);
            Assert.That(vase.Apres.Lt(vase.Avant), Is.True);
        }

        [Test, Description("ticket #32 : un bonus de creusement d'un autre lieu ne prétend rien sur la prochaine descente")]
        public void Un_bonus_d_un_autre_lieu_ne_chiffre_pas_la_descente_d_ici()
        {
            var etat = QuatreBrasses(1e9);
            Assert.That(Reductions.De(etat, RegistreDesBonus.ParId("gour-roche-tendre")), Is.Null);
            Assert.That(Reductions.De(etat, RegistreDesBonus.ParId("technique-pelle")), Is.Not.Null, "une technique vaut partout");
        }

        [Test, Description("ticket #32 : chaque bonus chiffrable dit son geste, et consulter ne dépense rien")]
        public void Les_effets_reels_se_lisent_sans_rien_depenser()
        {
            var etat = QuatreBrasses(1e9);
            var mana = etat.Cycle.ManaCourant;
            var herbier = Reductions.De(etat, RegistreDesBonus.ParId("noue-herbier"));
            Assert.That(herbier, Is.Not.Null, "le vairon capte : la captation se chiffre");
            Assert.That(herbier.Apres.Gt(herbier.Avant), Is.True, "l'Herbier fait capter plus");
            var croissance = Reductions.De(etat, RegistreDesBonus.ParId("technique-croissance"));
            Assert.That(croissance, Is.Not.Null);
            Assert.That(croissance.Avant.Eq(Economie.CoutDeCroissance(etat, etat.Cycle.NiveauDuHeros)), Is.True);
            Assert.That(Reductions.De(etat, RegistreDesBonus.ParId("technique-patience")), Is.Null, "un confort n'a pas de geste à chiffrer");
            foreach (var bonus in RegistreDesBonus.Tous) _ = Reductions.De(etat, bonus);
            Assert.That(etat.Cycle.ManaCourant.Eq(mana), Is.True);
            Assert.That(etat.Cycle.Bonus.Count, Is.EqualTo(0));
        }
    }
}
