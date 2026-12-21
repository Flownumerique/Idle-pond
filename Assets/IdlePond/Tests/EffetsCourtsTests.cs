using System.Collections.Generic;
using IdlePond.Jeu.UI;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le panneau Mare refait (2026-12-21) : une amélioration dit d'abord ce qu'elle fait, en
    /// court ; son nom, qui laisse deviner l'effet (choix B de l'auteur), vient dessous.
    public class EffetsCourtsTests
    {
        [TestCase("noue-vase", "+10 % de mana")]
        [TestCase("noue-racines", "+20 % de mana")]
        [TestCase("gour-roche-tendre", "−8 % pour creuser")]
        [TestCase("gour-courant", "+25 % de mana")]
        [TestCase("gour-abris", "−20 % pour accueillir")]
        [TestCase("gour-vasques", "−10 % pour améliorer")]
        public void Effets_courts(string id, string attendu) =>
            Assert.That(Format.EffetCourt(RegistreDesBonus.ParId(id)), Is.EqualTo(attendu));

        static readonly Dictionary<string, string> NOMS = new Dictionary<string, string>
        {
            ["noue-vase"] = "Vase nourricière", ["noue-herbier"] = "Herbier dense", ["noue-racines"] = "Racines-abris", ["noue-eau-calme"] = "Eau dormante",
            ["gour-roche-tendre"] = "Roche qui cède", ["gour-courant"] = "Courant nourricier", ["gour-abris"] = "Abris d’accueil", ["gour-vasques"] = "Vasques de croissance",
            ["aven-veines"] = "Éclat qui cède", ["aven-eclat"] = "Lueur nourricière", ["aven-recif"] = "Récif d’accueil", ["aven-fossiles"] = "Fossiles de croissance",
            ["fosse-glace-friable"] = "Glace qui cède", ["fosse-gel"] = "Gel nourricier", ["fosse-cites"] = "Cités d’accueil", ["fosse-silence"] = "Silence de croissance",
            ["faille-basalte"] = "Basalte qui cède", ["faille-braise"] = "Braise nourricière", ["faille-forges"] = "Forges d’accueil", ["faille-coulees"] = "Coulées de croissance",
            ["saumure-sel-tendre"] = "Sel qui cède", ["saumure-sel"] = "Saumure nourricière", ["saumure-ruines"] = "Ruines d’accueil", ["saumure-memoire"] = "Mémoire de croissance",
        };

        [Test]
        public void Les_24_noms()
        {
            foreach (var paire in NOMS)
                Assert.That(Textes.DuBonus(paire.Key).Nom, Is.EqualTo(paire.Value), paire.Key);
        }
    }
}
