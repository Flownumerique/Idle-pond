using System;

namespace IdlePond.Editeur
{
    /// <summary>
    /// IdlePond — un encodeur WAV pur (PCM 16 bits mono), sans Unity. Comme `Png` pour les
    /// sprites : les sons provisoires ont les mêmes octets dans l'éditeur, sous .NET, partout,
    /// et leur `.meta` ne bouge pas d'une machine à l'autre (spec du 2026-11-29).
    /// </summary>
    public static class Wav
    {
        public const int FREQUENCE = 22050;

        /// Des échantillons dans [-1, 1] (bornés au-delà) → un fichier `.wav`.
        public static byte[] Encoder(float[] echantillons)
        {
            var n = echantillons.Length;
            var o = new byte[44 + 2 * n];
            Ecrire(o, 0, "RIFF"); U32(o, 4, 36 + 2 * n); Ecrire(o, 8, "WAVE");
            Ecrire(o, 12, "fmt "); U32(o, 16, 16);
            U16(o, 20, 1);              // PCM
            U16(o, 22, 1);              // mono
            U32(o, 24, FREQUENCE);
            U32(o, 28, FREQUENCE * 2);  // octets par seconde
            U16(o, 32, 2);              // octets par échantillon
            U16(o, 34, 16);
            Ecrire(o, 36, "data"); U32(o, 40, 2 * n);
            for (var i = 0; i < n; i++)
            {
                var e = Math.Max(-1f, Math.Min(1f, echantillons[i]));
                var v = (int)Math.Round(e * 32767.0, MidpointRounding.AwayFromZero);
                U16(o, 44 + 2 * i, v);
            }
            return o;
        }

        static void Ecrire(byte[] o, int i, string s) { for (var k = 0; k < 4; k++) o[i + k] = (byte)s[k]; }
        static void U16(byte[] o, int i, int v) { o[i] = (byte)v; o[i + 1] = (byte)(v >> 8); }
        static void U32(byte[] o, int i, int v) { o[i] = (byte)v; o[i + 1] = (byte)(v >> 8); o[i + 2] = (byte)(v >> 16); o[i + 3] = (byte)(v >> 24); }
    }
}
