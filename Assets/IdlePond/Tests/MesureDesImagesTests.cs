using IdlePond.Jeu;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// La mesure des images (#52) : cadence, centiles, saccades et mémoire, sans moteur.
    public class MesureDesImagesTests
    {
        [Test, Description("soixante images de 16 ms et une de 100 ms : la médiane, le pire et la saccade")]
        public void Les_centiles_et_les_saccades()
        {
            var m = new MesureDesImages();
            for (var i = 0; i < 99; i++) m.Image(0.0165);
            m.Image(0.1);
            Assert.That(m.Images, Is.EqualTo(100));
            Assert.That(m.Centile(50), Is.EqualTo(17));
            Assert.That(m.Centile(99), Is.EqualTo(17));
            Assert.That(m.Centile(100), Is.EqualTo(101));
            var json = m.EnJson();
            Assert.That((double)json["pireMs"], Is.EqualTo(100).Within(1e-9));
            Assert.That((long)json["saccades"], Is.EqualTo(1));
            Assert.That((double)json["partLentes"], Is.EqualTo(0.01).Within(1e-9));
            Assert.That(m.ImagesParSeconde, Is.EqualTo(100 / (99 * 0.0165 + 0.1)).Within(1e-9));
        }

        [Test, Description("une durée absurde (onglet caché) ou nulle n'est pas une image")]
        public void Les_durees_absurdes_sont_ignorees()
        {
            var m = new MesureDesImages();
            m.Image(0);
            m.Image(-1);
            m.Image(double.NaN);
            m.Image(120);
            Assert.That(m.Images, Is.EqualTo(0));
            Assert.That(m.Centile(95), Is.EqualTo(0));
            Assert.That(m.Resume(), Does.StartWith("0 i/s"));
        }

        [Test, Description("une image très longue tombe dans la dernière case, son centile est le pire")]
        public void Une_image_tres_longue()
        {
            var m = new MesureDesImages();
            m.Image(0.5);
            Assert.That(m.Centile(50), Is.EqualTo(500).Within(1e-9));
        }

        [Test, Description("la mémoire : début, fin, plus haut ; une plateforme muette n'écrit rien")]
        public void La_memoire()
        {
            var m = new MesureDesImages();
            m.Memoire(0);
            Assert.That(m.EnJson().ContainsKey("memoireDebutOctets"), Is.False);
            m.Memoire(100);
            m.Memoire(300);
            m.Memoire(200);
            var json = m.EnJson();
            Assert.That((long)json["memoireDebutOctets"], Is.EqualTo(100));
            Assert.That((long)json["memoireFinOctets"], Is.EqualTo(200));
            Assert.That((long)json["memoireMaxOctets"], Is.EqualTo(300));
        }

        [Test, Description("le contexte accompagne la mesure")]
        public void Le_contexte()
        {
            var m = new MesureDesImages();
            m.Contexte["energie"] = "oui";
            Assert.That((string)m.EnJson()["contexte"]["energie"], Is.EqualTo("oui"));
        }
    }
}
