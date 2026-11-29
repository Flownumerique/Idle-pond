using System;

namespace IdlePond.Editeur
{
    /// <summary>
    /// IdlePond — un petit synthétiseur pur pour les sons provisoires (spec du 2026-11-29).
    /// Déterministe : le bruit vient d'un xorshift à graine fixe, jamais de `System.Random`.
    /// Tout travaille sur des `double[]` à `Wav.FREQUENCE` ; `EnFlottants` passe à l'encodeur.
    /// </summary>
    public static class Synthe
    {
        public const double F = Wav.FREQUENCE;

        public static int Echantillons(double secondes) => (int)Math.Round(secondes * F);

        /// Un bruit blanc dans [-1, 1], toujours le même pour une graine.
        public sealed class Bruit
        {
            uint s;
            public Bruit(uint graine) { s = graine == 0 ? 0x9E3779B9u : graine; }
            public double Suivant()
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                return s / 2147483647.5 - 1.0;
            }
            /// Un nombre dans [0, 1[ : pour semer des instants, des hauteurs.
            public double Uniforme() => (Suivant() + 1.0) / 2.0 * 0.999999;
        }

        public static double[] BruitBlanc(int n, uint graine)
        {
            var b = new Bruit(graine);
            var x = new double[n];
            for (var i = 0; i < n; i++) x[i] = b.Suivant();
            return x;
        }

        /// Un passe-bas à un pôle, en place. `coupure(i)` : la fréquence de coupure à l'échantillon i.
        public static double[] PasseBas(double[] x, Func<int, double> coupure)
        {
            var y = 0.0;
            for (var i = 0; i < x.Length; i++)
            {
                var a = 1.0 - Math.Exp(-2.0 * Math.PI * coupure(i) / F);
                y += a * (x[i] - y);
                x[i] = y;
            }
            return x;
        }

        public static double[] PasseBas(double[] x, double coupure) => PasseBas(x, _ => coupure);

        /// Ajoute un sinus dont la fréquence suit `frequence(t)` et l'amplitude `enveloppe(t)`,
        /// à partir de `debut` secondes. La phase est intégrée : un glissando ne claque pas.
        public static void Sinus(double[] x, double debut, double duree, Func<double, double> frequence, Func<double, double> enveloppe)
        {
            var i0 = Echantillons(debut);
            var n = Echantillons(duree);
            var phase = 0.0;
            for (var k = 0; k < n && i0 + k < x.Length; k++)
            {
                var t = k / F;
                phase += 2.0 * Math.PI * frequence(t) / F;
                if (i0 + k >= 0) x[i0 + k] += Math.Sin(phase) * enveloppe(t);
            }
        }

        /// Une attaque linéaire puis une décroissance exponentielle de constante `tau`.
        public static Func<double, double> Percussion(double amplitude, double attaque, double tau) =>
            t => amplitude * (t < attaque ? t / attaque : Math.Exp(-(t - attaque) / tau));

        public static void Multiplier(double[] x, Func<double, double> enveloppe)
        {
            for (var i = 0; i < x.Length; i++) x[i] *= enveloppe(i / F);
        }

        public static void Ajouter(double[] dans, double[] x, double gain = 1.0, int decalage = 0)
        {
            for (var i = 0; i < x.Length && i + decalage < dans.Length; i++)
                if (i + decalage >= 0) dans[i + decalage] += gain * x[i];
        }

        /// Un écho : des copies de plus en plus faibles, `retard` secondes l'une après l'autre.
        public static void Echo(double[] x, double retard, double gain, int repetitions)
        {
            var d = Echantillons(retard);
            var source = (double[])x.Clone();
            var g = gain;
            for (var r = 1; r <= repetitions; r++, g *= gain) Ajouter(x, source, g, d * r);
        }

        /// Une boucle sans couture : `x` a `n + m` échantillons ; les `m` derniers, qui suivent
        /// naturellement le `n`-ième, sont fondus sur le début. La fin enchaîne alors sur le
        /// début comme elle enchaînait sur sa propre suite.
        public static double[] Boucler(double[] x, int n, int m)
        {
            var y = new double[n];
            Array.Copy(x, y, n);
            for (var i = 0; i < m; i++)
            {
                var a = (double)i / m;
                y[i] = x[i] * a + x[n + i] * (1 - a);
            }
            return y;
        }

        /// Ramène la crête à `crete`, puis fond les `fondu` dernières secondes à zéro (un
        /// effet qui s'arrête ne claque pas). `fondu` à 0 pour une boucle.
        public static double[] Finir(double[] x, double crete, double fondu)
        {
            var max = 0.0;
            foreach (var v in x) max = Math.Max(max, Math.Abs(v));
            var g = max > 0 ? crete / max : 0;
            var nf = Echantillons(fondu);
            for (var i = 0; i < x.Length; i++)
            {
                x[i] *= g;
                var reste = x.Length - 1 - i;
                if (nf > 0 && reste < nf) x[i] *= (double)reste / nf;
            }
            return x;
        }

        public static float[] EnFlottants(double[] x)
        {
            var f = new float[x.Length];
            for (var i = 0; i < x.Length; i++) f[i] = (float)x[i];
            return f;
        }
    }
}
