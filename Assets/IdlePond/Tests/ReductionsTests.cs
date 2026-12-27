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
    /// L'effet réel d'un rang de plus d'une amélioration de lieu (ticket #32), calculé par le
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

        /* ─── Arbitrage du 2026-12-09 : l'effet réel d'un rang, dans Mare → Améliorations ─── */

        [Test, Description("#162 : le Vase meuble dit son effet réel sur ce que la Noue capte, comme l'Herbier")]
        public void Vase_meuble_dit_l_effet_reel_sur_la_captation()
        {
            var etat = QuatreBrasses(1e9);
            var vase = Reductions.De(etat, RegistreDesBonus.ParId("noue-vase"));
            Assert.That(vase, Is.Not.Null, "le vairon capte : la captation se chiffre");
            Assert.That(vase.Ouvert, Is.True);
            Assert.That(vase.Rang, Is.EqualTo(0));
            Assert.That(vase.Cout.Eq(Economie.CoutDeBonus(etat, vase.Bonus)), Is.True);
            Assert.That(vase.Apres.Gt(vase.Avant), Is.True, "le Vase meuble fait capter plus");
        }

        [Test, Description("ticket #32 : chaque bonus chiffrable dit son geste, et consulter ne dépense rien")]
        public void Les_effets_reels_se_lisent_sans_rien_depenser()
        {
            var etat = QuatreBrasses(1e9);
            var mana = etat.Cycle.ManaCourant;
            var herbier = Reductions.De(etat, RegistreDesBonus.ParId("noue-herbier"));
            Assert.That(herbier, Is.Not.Null, "le vairon capte : la captation se chiffre");
            Assert.That(herbier.Apres.Gt(herbier.Avant), Is.True, "l'Herbier fait capter plus");
            foreach (var bonus in RegistreDesBonus.Tous) _ = Reductions.De(etat, bonus);
            Assert.That(etat.Cycle.ManaCourant.Eq(mana), Is.True);
            Assert.That(etat.Cycle.Bonus.Count, Is.EqualTo(0));
        }
    }
}
