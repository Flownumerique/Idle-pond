using System.Collections.Generic;
using IdlePond.Jeu.UI;
using IdlePond.Noyau.Donnees;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le panneau Mare refait (2026-12-21) : une amélioration dit d'abord ce qu'elle fait ; son
    /// nom, qui laisse deviner l'effet (choix B de l'auteur), vient dessous. 2026-12-23 : ce
    /// qu'elle touche dit toujours son lieu, et le gain réel du prochain rang passe en tête.
    public class EffetsCourtsTests
    {
        [TestCase("noue-vase", "tribus de la Noue +10\u00A0%/\u2060rang")]
        [TestCase("noue-racines", "tribus de la Noue +20\u00A0%/\u2060rang")]
        [TestCase("gour-courant", "tribus du Gour +25\u00A0%/\u2060rang")]
        [TestCase("aven-eclat", "tribus de l’Aven +25\u00A0%/\u2060rang")]
        public void Effets_courts(string id, string attendu) =>
            Assert.That(Format.PorteeDuBonus(RegistreDesBonus.ParId(id)), Is.EqualTo(attendu));

        [Test, Description("2026-12-23 : le gain d'un bonus de production se lit en mana/s et en part du total, pas en « +10 % de mana »")]
        public void Le_gain_reel_d_un_bonus_de_production()
        {
            var etat = EtatDeTravail.Creer();
            var vase = RegistreDesBonus.ParId("noue-vase");
            Assume.That(Economie.BonusOuvert(etat, vase), Is.True);
            var r = Reductions.De(etat, vase);
            var gain = r.Apres.Sub(r.Avant);
            Assert.That(gain.Gt(Decimal.Zero), Is.True);
            var attendu = "+" + Format.Montant(gain) + "\u00A0mana/s (+";
            Assert.That(Format.GainDuProchainRang(r), Does.StartWith(attendu).And.EndWith("\u00A0%)"));
            // La part est celle du total, plus petite que les 10 % du lieu dès qu'il y a d'autres tribus ailleurs.
            Assert.That(gain.Div(r.Avant).ToNumber(), Is.LessThanOrEqualTo(0.10 + 1e-9));
        }

        [Test, Description("rien de chiffrable : pas de gain, l'en-tête garde la portée")]
        public void Sans_gain_rien_n_est_ecrit()
        {
            var etat = Reducteur.EtatInitial(1);
            Assert.That(Format.GainDuProchainRang(Reductions.De(etat, RegistreDesBonus.ParId("noue-vase"))), Is.Null);
        }

        static readonly Dictionary<string, string> NOMS = new Dictionary<string, string>
        {
            ["noue-vase"] = "Vase nourricière", ["noue-herbier"] = "Herbier dense", ["noue-racines"] = "Racines-abris", ["noue-eau-calme"] = "Eau dormante",
            ["gour-courant"] = "Courant nourricier",
            ["aven-eclat"] = "Lueur nourricière",
            ["fosse-gel"] = "Gel nourricier",
            ["faille-braise"] = "Braise nourricière",
            ["saumure-sel"] = "Saumure nourricière",
        };

        [Test]
        public void Les_noms()
        {
            foreach (var paire in NOMS)
                Assert.That(Textes.DuBonus(paire.Key).Nom, Is.EqualTo(paire.Value), paire.Key);
        }
    }
}
