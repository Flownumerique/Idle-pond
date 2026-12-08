using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// La plongée après une descente (ticket #22) : le fond s'ouvre, puis l'alevin descend.
    public class PlongeeTests
    {
        const int CHUTE = 84;

        [Test, Description("il attend que le fond s'ouvre, descend sans jamais remonter, puis arrive")]
        public void Il_attend_puis_descend_jusqu_a_sa_place()
        {
            Assert.That(Plongee.Decalage(0, CHUTE), Is.EqualTo(CHUTE), "il est encore dans l'ancienne bande");
            Assert.That(Plongee.Decalage(Plongee.ATTENTE * 0.9, CHUTE), Is.EqualTo(CHUTE), "le fond s'ouvre d'abord");
            var precedent = CHUTE;
            for (var age = Plongee.ATTENTE; age <= Plongee.DUREE; age += 0.05)
            {
                var d = Plongee.Decalage(age, CHUTE);
                Assert.That(d, Is.LessThanOrEqualTo(precedent), "il ne remonte jamais");
                precedent = d;
            }
            Assert.That(Plongee.Decalage(Plongee.DUREE, CHUTE), Is.EqualTo(0));
            Assert.That(Plongee.Decalage(10, CHUTE), Is.EqualTo(0));
            Assert.That(Plongee.Decalage(0.5, 0), Is.EqualTo(0), "sans chute, rien");
        }

        [Test, Description("la caméra le suit, sans remonter plus haut que d'où elle partait")]
        public void La_camera_le_suit_sans_depasser_son_depart()
        {
            Assert.That(Plongee.DecalageDeLaCamera(0, CHUTE, 40), Is.EqualTo(40));
            Assert.That(Plongee.DecalageDeLaCamera(0, CHUTE, 0), Is.EqualTo(0), "tout tient dans le cadre : elle ne bouge pas");
            Assert.That(Plongee.DecalageDeLaCamera(Plongee.DUREE, CHUTE, 40), Is.EqualTo(0));
        }

        [Test, Description("les annonces attendent la fin de la plongée")]
        public void Les_annonces_attendent_la_fin()
        {
            Assert.That(Plongee.DureeMs, Is.GreaterThanOrEqualTo((long)(Plongee.DUREE * 1000)));
            Assert.That(Plongee.ATTENTE, Is.LessThan(Puits.DUREE_DE_L_OUVERTURE), "il plonge avant la toute fin du recul de la roche");
        }
    }
}
