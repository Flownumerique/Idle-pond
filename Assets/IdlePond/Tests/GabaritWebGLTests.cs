using System.IO;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #49 : le gabarit WebGL doit rester résilient. Unity n'étant pas lancé ici, on lit le
    /// gabarit : Réessayer, la gestion des erreurs de téléchargement et de démarrage, et les
    /// variables Unity. Le comportement réel se rejoue avec outils/test_gabarit_webgl.js.
    /// </summary>
    public class GabaritWebGLTests
    {
        const string Chemin = "Assets/WebGLTemplates/IdlePond/index.html";

        static string Gabarit() => File.ReadAllText(Chemin);

        [Test, Description("le gabarit propose Réessayer, qui recharge la page (jamais deux instances Unity)")]
        public void Le_gabarit_propose_Reessayer_par_rechargement()
        {
            var html = Gabarit();
            Assert.That(html, Does.Contain("id=\"reessayer\""));
            Assert.That(html, Does.Contain("Réessayer"));
            Assert.That(html, Does.Contain("window.location.reload()"));
        }

        [Test, Description("le gabarit traite l'échec du loader, du démarrage, de WebGL et de WebAssembly")]
        public void Le_gabarit_traite_les_echecs_de_chargement()
        {
            var html = Gabarit();
            Assert.That(html, Does.Contain("script.onerror"));
            Assert.That(html, Does.Contain(".catch(function"));
            Assert.That(html, Does.Contain("webglcontextlost"));
            Assert.That(html, Does.Contain("webglDisponible"));
            Assert.That(html, Does.Contain("WebAssembly"));
            Assert.That(html, Does.Contain("Le chargement est lent"));
        }

        [Test, Description("le gabarit ne touche jamais à la sauvegarde : aucun effacement d'IndexedDB")]
        public void Le_gabarit_n_efface_aucune_sauvegarde()
        {
            var html = Gabarit();
            Assert.That(html, Does.Not.Contain("deleteDatabase"));
            Assert.That(html, Does.Not.Contain("localStorage.clear"));
            Assert.That(html, Does.Not.Contain("indexedDB.delete"));
        }

        [Test, Description("les variables du gabarit Unity sont préservées")]
        public void Les_variables_Unity_sont_preservees()
        {
            var html = Gabarit();
            foreach (var v in new[] { "{{{ PRODUCT_NAME }}}", "{{{ DATA_FILENAME }}}", "{{{ FRAMEWORK_FILENAME }}}",
                                      "{{{ CODE_FILENAME }}}", "{{{ LOADER_FILENAME }}}", "#if MEMORY_FILENAME" })
                Assert.That(html, Does.Contain(v));
        }
    }
}
