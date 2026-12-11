using System;
using System.Collections;
using System.IO;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Le catalogue des composants en images (ticket #55) : la planche (`PlancheDesComposants`)
    /// posée dans la vraie interface, au format téléphone, section par section, en contraste
    /// normal puis renforcé. `Logs/captures/composants-<n>[-contraste].png`.
    /// Lancées par `outils/unity.sh captures`, ignorées ailleurs.
    /// </summary>
    public class CapturesDeControleDesComposants
    {
        [UnityTest]
        public IEnumerator Ecrire_la_planche_des_composants()
        {
            if (Environment.GetEnvironmentVariable("IDLEPOND_CAPTURES") != "1") Assert.Ignore("captures : outils/unity.sh captures");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("captures : il faut un affichage (pas -nographics)");

            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            ServicesDePartie.Installer(new Partie(new HorlogeFigee(1_700_000_000_000L)));
            ServicesDePartie.DemanderLAccueil(premiereFois: false);
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            UIDocument document = null;
            VisualElement racine = null;
            for (var i = 0; i < 120 && racine == null; i++)
            {
                yield return null;
                document = Object.FindAnyObjectByType<UIDocument>();
                racine = document?.rootVisualElement?.Q<VisualElement>("racine");
            }
            Assert.That(racine, Is.Not.Null);
            Boucle.ObtenirOuCreerLesReglages().Modifier(r => r with { Affichage = FormatDAffichage.Telephone });

            var panneau = document.panelSettings;
            var dossier = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "captures"));
            Directory.CreateDirectory(dossier);
            var rt = new RenderTexture(1080, 2340, 24, RenderTextureFormat.ARGB32);
            panneau.targetTexture = rt;
            var planche = (ScrollView)PlancheDesComposants.Construire();
            racine.Add(planche);
            try
            {
                foreach (var contraste in new[] { false, true })
                {
                    racine.EnableInClassList("contraste", contraste);
                    var sections = planche.contentContainer.Query<VisualElement>(className: "panneau").ToList();
                    for (var n = 0; n < sections.Count; n++)
                    {
                        if (n == 0) planche.scrollOffset = Vector2.zero;
                        else planche.ScrollTo(sections[n]);
                        yield return new WaitForSeconds(0.4f);
                        Ecrire(rt, Path.Combine(dossier, $"composants-{n + 1}{(contraste ? "-contraste" : "")}.png"));
                    }
                }
            }
            finally
            {
                racine.EnableInClassList("contraste", false);
                planche.RemoveFromHierarchy();
                panneau.targetTexture = null;
                Object.Destroy(rt);
            }
        }

        static void Ecrire(RenderTexture rt, string chemin)
        {
            var precedente = RenderTexture.active;
            RenderTexture.active = rt;
            var lue = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            lue.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            lue.Apply();
            RenderTexture.active = precedente;
            File.WriteAllBytes(chemin, lue.EncodeToPNG());
            Object.Destroy(lue);
        }
    }
}
