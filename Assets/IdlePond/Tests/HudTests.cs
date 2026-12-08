using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le HUD (guide UI/UX V2 §3, ticket #55) : solde, débit, gain d'un toucher, lieu et
    /// profondeur OBSERVÉE — pas la plus basse atteinte.
    /// </summary>
    public class HudTests
    {
        [Test]
        public void Le_toucher_se_lit_dans_la_barre_avec_sa_valeur()
        {
            var etat = Reducteur.EtatInitial(1);
            var attendu = Format.Production(Economie.ValeurDuToucher(etat));
            Assert.That(Barre.TexteDuToucher(etat), Is.EqualTo("+" + attendu + " par toucher"));
            Assert.That(Barre.TexteDuToucher(etat), Does.Not.Contain("+0 ").And.Not.Contain("."),
                "ni zéro, ni point décimal");
        }

        [Test]
        public void L_etiquette_dit_la_profondeur_observee()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with { Cycle = etat.Cycle with { PaliersOuverts = 4 } };
            Assert.That(Lieu.ProfondeurLue(etat, null), Is.EqualTo(3), "sans observation, le fond");
            Assert.That(Lieu.ProfondeurLue(etat, 0), Is.EqualTo(0), "remonté voir la surface");
            Assert.That(Lieu.ProfondeurLue(etat, 9), Is.EqualTo(3), "jamais plus bas que le fond");
            Assert.That(Lieu.ProfondeurLue(etat, -2), Is.EqualTo(0));
        }
    }
}
