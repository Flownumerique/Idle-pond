using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #27 : les petits caractères tiennent 4,5:1 (WCAG) sur les fonds où ils se posent.
    /// Les couleurs sont lues dans `Theme.uss`, la seule source : changer un jeton change le test.
    /// </summary>
    public class ContrasteDesTextesTests
    {
        const string Theme = "Assets/IdlePond/Jeu/UI/Theme.uss";

        static double[] Couleur(string css, string nom)
        {
            var m = Regex.Match(css, @"--" + nom + @":\s*rgb\((\d+),\s*(\d+),\s*(\d+)\)");
            Assert.That(m.Success, Is.True, nom);
            return new[] { double.Parse(m.Groups[1].Value), double.Parse(m.Groups[2].Value), double.Parse(m.Groups[3].Value) };
        }

        static double Luminance(double[] c)
        {
            double Canal(double v)
            {
                v /= 255;
                return v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Canal(c[0]) + 0.7152 * Canal(c[1]) + 0.0722 * Canal(c[2]);
        }

        static double Contraste(double[] a, double[] b)
        {
            var (x, y) = (Luminance(a), Luminance(b));
            return (System.Math.Max(x, y) + 0.05) / (System.Math.Min(x, y) + 0.05);
        }

        [TestCase("couleur-jour")]
        [TestCase("couleur-jour-doux")]
        [TestCase("couleur-jour-tu")]
        [TestCase("couleur-mana")]
        [TestCase("couleur-souffle")]
        [TestCase("couleur-densite")]
        [TestCase("couleur-trouble")]
        [Description("chaque couleur de texte tient 4,5:1 sur l'abysse, le fond et la surface des cartes")]
        public void Un_texte_tient_le_contraste_sur_les_fonds_des_cartes(string texte)
        {
            var css = File.ReadAllText(Theme);
            foreach (var fond in new[] { "couleur-abysse", "couleur-fond", "couleur-surface" })
                Assert.That(Contraste(Couleur(css, texte), Couleur(css, fond)), Is.GreaterThanOrEqualTo(4.5), $"{texte} sur {fond}");
        }

        [Test, Description("le libellé et le prix d'un achat actif (abysse) tiennent sur le mana et sur le Souffle")]
        public void Un_bouton_actif_se_lit()
        {
            var css = File.ReadAllText(Theme);
            Assert.That(Contraste(Couleur(css, "couleur-abysse"), Couleur(css, "couleur-mana")), Is.GreaterThanOrEqualTo(4.5));
            Assert.That(Contraste(Couleur(css, "couleur-abysse"), Couleur(css, "couleur-souffle")), Is.GreaterThanOrEqualTo(4.5));
        }
    }
}
