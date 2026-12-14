using System.Linq;
using IdlePond.Editeur;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace IdlePond.Tests
{
    /// <summary>
    /// 2026-12-14 : Nunito n'a pas la flèche « → » des aperçus « avant → après » (elle s'affichait
    /// en carré sur WebGL). Le panneau a un repli global qui l'a.
    /// </summary>
    public class PoliceDeRepliTests
    {
        [Test]
        public void Le_panneau_a_un_repli_qui_a_la_fleche()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/IdlePond/Jeu/UI/PanelSettings.asset");
            Assert.That(reglages, Is.Not.Null);
            Assert.That(reglages.textSettings, Is.Not.Null, "les réglages de texte du panneau");
            var replis = reglages.textSettings.fallbackFontAssets;
            Assert.That(replis, Is.Not.Null.And.Not.Empty);
            var repli = AssetDatabase.LoadAssetAtPath<FontAsset>(Polices.REPLI);
            Assert.That(replis, Does.Contain(repli));
            Assert.That(repli.sourceFontFile, Is.Not.Null, "dynamique : sa police livrée avec lui");
            Assert.That(repli.HasCharacter('\u2192', false, true), Is.True, "la flèche");
        }
    }
}
