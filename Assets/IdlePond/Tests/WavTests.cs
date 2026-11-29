using IdlePond.Editeur;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// L'encodeur WAV des sons provisoires (spec du 2026-11-29) : PCM 16 bits mono à 22 050 Hz,
    /// les mêmes octets partout, comme `Png`.
    /// </summary>
    public class WavTests
    {
        static string Texte(byte[] o, int debut) => System.Text.Encoding.ASCII.GetString(o, debut, 4);
        static int U32(byte[] o, int i) => o[i] | o[i + 1] << 8 | o[i + 2] << 16 | o[i + 3] << 24;
        static short I16(byte[] o, int i) => (short)(o[i] | o[i + 1] << 8);

        [Test, Description("l'en-tête dit RIFF, WAVE, 22 050 Hz, 16 bits, mono")]
        public void L_en_tete_est_celui_d_un_wav_pcm()
        {
            var o = Wav.Encoder(new float[10]);
            Assert.That(o.Length, Is.EqualTo(44 + 20));
            Assert.That(Texte(o, 0), Is.EqualTo("RIFF"));
            Assert.That(U32(o, 4), Is.EqualTo(36 + 20));
            Assert.That(Texte(o, 8), Is.EqualTo("WAVE"));
            Assert.That(Texte(o, 12), Is.EqualTo("fmt "));
            Assert.That(I16(o, 20), Is.EqualTo(1), "PCM");
            Assert.That(I16(o, 22), Is.EqualTo(1), "mono");
            Assert.That(U32(o, 24), Is.EqualTo(Wav.FREQUENCE));
            Assert.That(Wav.FREQUENCE, Is.EqualTo(22050));
            Assert.That(I16(o, 34), Is.EqualTo(16));
            Assert.That(Texte(o, 36), Is.EqualTo("data"));
            Assert.That(U32(o, 40), Is.EqualTo(20));
        }

        [Test, Description("les échantillons sont bornés et arrondis au plus proche")]
        public void Les_echantillons_sont_bornes()
        {
            var o = Wav.Encoder(new[] { 1f, -1f, 2f, -3f, 0f, 0.5f });
            Assert.That(I16(o, 44), Is.EqualTo(32767));
            Assert.That(I16(o, 46), Is.EqualTo(-32767));
            Assert.That(I16(o, 48), Is.EqualTo(32767));
            Assert.That(I16(o, 50), Is.EqualTo(-32767));
            Assert.That(I16(o, 52), Is.EqualTo(0));
            Assert.That(I16(o, 54), Is.EqualTo(16384));
        }
    }
}
