using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — mesurer la fluidité réelle (#52). PUR : la boucle lui donne la durée de
    /// chaque image, et de temps en temps la mémoire ; il rend un résumé lisible et un objet
    /// JSON pour le relevé. Rien n'est mesuré tant qu'on ne l'a pas demandé (À propos), et
    /// rien n'est gardé dans la partie.
    ///
    /// Ce qui se mesure : le nombre d'images, la cadence moyenne, les temps d'image médian,
    /// 95ᵉ et 99ᵉ centiles et le pire, la part des images de plus de 33 ms (moins de 30 i/s)
    /// et de plus de 66 ms (une saccade visible), la mémoire au début, à la fin et au plus
    /// haut. Les temps d'image sont rangés dans un histogramme par milliseconde, pour qu'une
    /// longue séance ne fasse pas grossir la mesure.
    /// </summary>
    public sealed class MesureDesImages
    {
        /// L'histogramme : une case par milliseconde jusqu'à `CASES - 1`, la dernière pour le reste.
        public const int CASES = 251;
        public const double LENT_MS = 1000.0 / 30;
        public const double SACCADE_MS = 1000.0 / 15;

        readonly long[] histogramme = new long[CASES];
        long images;
        double secondes;
        double pireMs;
        long lentes;
        long saccades;
        long? memoireAuDebut;
        long memoireALaFin;
        long memoireAuPlusHaut;

        /// Le contexte, posé par l'appelant : ce qu'il faut pour comparer deux mesures.
        public readonly Dictionary<string, string> Contexte = new Dictionary<string, string>();

        public long Images => images;
        public double Secondes => secondes;

        /// Une image de `dt` secondes. Une durée nulle, négative ou absurde (plus d'une minute :
        /// l'onglet était caché) n'est pas une image qu'on a vue.
        public void Image(double dt)
        {
            if (!(dt > 0) || dt > 60) return;
            var ms = dt * 1000;
            images++;
            secondes += dt;
            if (ms > pireMs) pireMs = ms;
            if (ms > LENT_MS) lentes++;
            if (ms > SACCADE_MS) saccades++;
            histogramme[Math.Min(CASES - 1, (int)ms)]++;
        }

        /// La mémoire utilisée, en octets ; 0 ou moins : la plateforme ne la dit pas.
        public void Memoire(long octets)
        {
            if (octets <= 0) return;
            if (memoireAuDebut == null) memoireAuDebut = octets;
            memoireALaFin = octets;
            if (octets > memoireAuPlusHaut) memoireAuPlusHaut = octets;
        }

        public double ImagesParSeconde => secondes > 0 ? images / secondes : 0;

        /// Le temps d'image au centile `p` (0 à 100), en millisecondes : la borne haute de sa case.
        public double Centile(double p)
        {
            if (images == 0) return 0;
            var rang = (long)Math.Ceiling(p / 100.0 * images);
            if (rang < 1) rang = 1;
            long cumul = 0;
            for (var i = 0; i < CASES; i++)
            {
                cumul += histogramme[i];
                if (cumul >= rang) return i == CASES - 1 ? pireMs : i + 1;
            }
            return pireMs;
        }

        /// La ligne affichée par-dessus la mare pendant la mesure.
        public string Resume()
        {
            var c = CultureInfo.InvariantCulture;
            var ligne = string.Format(c, "{0:0} i/s · médiane {1:0} ms · 95 % {2:0} ms · pire {3:0} ms · saccades {4}",
                ImagesParSeconde, Centile(50), Centile(95), pireMs, saccades);
            if (memoireAuPlusHaut > 0) ligne += string.Format(c, " · mémoire {0:0} Mo (max {1:0})", memoireALaFin / 1048576.0, memoireAuPlusHaut / 1048576.0);
            return ligne;
        }

        /// La mesure, pour le relevé envoyé au PC.
        public JObject EnJson()
        {
            var o = new JObject
            {
                ["images"] = images,
                ["secondes"] = Math.Round(secondes, 3),
                ["imagesParSeconde"] = Math.Round(ImagesParSeconde, 2),
                ["medianeMs"] = Centile(50),
                ["centile95Ms"] = Centile(95),
                ["centile99Ms"] = Centile(99),
                ["pireMs"] = Math.Round(pireMs, 2),
                ["partLentes"] = images > 0 ? Math.Round((double)lentes / images, 4) : 0,
                ["saccades"] = saccades,
            };
            if (memoireAuDebut != null)
            {
                o["memoireDebutOctets"] = memoireAuDebut.Value;
                o["memoireFinOctets"] = memoireALaFin;
                o["memoireMaxOctets"] = memoireAuPlusHaut;
            }
            var contexte = new JObject();
            foreach (var paire in Contexte) contexte[paire.Key] = paire.Value;
            o["contexte"] = contexte;
            return o;
        }
    }
}
