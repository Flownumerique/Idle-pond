using System;
using System.Linq;
using IdlePond.Editeur;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Les sons provisoires (spec du 2026-11-29) : tous là, les mêmes octets à chaque fois,
    /// jamais muets ni saturés, et des ambiances qui bouclent sans clic.
    /// </summary>
    public class SonsProvisoiresTests
    {
        static readonly System.Collections.Generic.SortedDictionary<string, byte[]> SONS = SonsProvisoires.Produire();

        static float[] Lire(byte[] wav)
        {
            var n = (wav.Length - 44) / 2;
            var x = new float[n];
            for (var i = 0; i < n; i++) x[i] = (short)(wav[44 + 2 * i] | wav[45 + 2 * i] << 8) / 32767f;
            return x;
        }

        [Test, Description("les neuf sons de la spec, et eux seuls")]
        public void Tous_les_sons_sont_produits()
        {
            Assert.That(SONS.Keys, Is.EquivalentTo(SonsProvisoires.NOMS.Select(SonsProvisoires.Chemin)));
            Assert.That(SonsProvisoires.NOMS, Has.Length.EqualTo(10));
            Assert.That(SonsProvisoires.Chemin("toucher"), Is.EqualTo("Sons/toucher.wav"));
        }

        [Test, Description("deux productions rendent les mêmes octets")]
        public void La_production_est_deterministe()
        {
            var encore = SonsProvisoires.Produire();
            foreach (var son in SONS) Assert.That(encore[son.Key], Is.EqualTo(son.Value), son.Key);
        }

        [Test, Description("les ambiances durent 16 s, les effets au plus 3 s")]
        public void Les_durees()
        {
            foreach (var son in SONS)
            {
                var n = Lire(son.Value).Length;
                if (son.Key.Contains("ambiance")) Assert.That(n, Is.EqualTo(352800), son.Key);
                else Assert.That(n, Is.LessThanOrEqualTo(3 * Wav.FREQUENCE), son.Key);
            }
        }

        [Test, Description("ni muet, ni saturé")]
        public void Ni_muet_ni_sature()
        {
            foreach (var son in SONS)
            {
                var crete = Lire(son.Value).Max(v => Math.Abs(v));
                Assert.That(crete, Is.GreaterThanOrEqualTo(0.3f).And.LessThanOrEqualTo(1f), son.Key);
            }
        }

        [Test, Description("une ambiance boucle sans clic : la fin enchaîne sur le début comme sur sa suite")]
        public void Les_ambiances_bouclent_sans_couture()
        {
            foreach (var son in SONS.Where(s => s.Key.Contains("ambiance")))
            {
                var x = Lire(son.Value);
                // La couture ne saute pas plus qu'un pas ordinaire du même son.
                var pasLePlusGrand = Enumerable.Range(1, x.Length - 1).Max(i => Math.Abs(x[i] - x[i - 1]));
                Assert.That(Math.Abs(x[0] - x[x.Length - 1]), Is.LessThanOrEqualTo(pasLePlusGrand), son.Key);
            }
        }
    }
}
