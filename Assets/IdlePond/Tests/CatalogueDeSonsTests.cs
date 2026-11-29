using IdlePond.Editeur;
using IdlePond.Jeu.Scene;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le catalogue des sons (spec du 2026-11-29) : des lectures sûres, et, une fois les sons
    /// générés, un clip pour chacun.
    /// </summary>
    public class CatalogueDeSonsTests
    {
        [Test, Description("un nom inconnu ou un catalogue vide rendent null, sans lever")]
        public void Les_lectures_sont_sures()
        {
            var c = ScriptableObject.CreateInstance<CatalogueDeSons>();
            Assert.That(c.De("toucher"), Is.Null);
            c.Clips = null;
            Assert.That(c.De("toucher"), Is.Null);
            c.Clips = new CatalogueDeSons.Clip[] { null, new CatalogueDeSons.Clip { Nom = "roche" } };
            Assert.That(c.De("toucher"), Is.Null);
            Object.DestroyImmediate(c);
        }

        [Test, Description("le catalogue généré a un clip pour chaque son provisoire")]
        public void Le_catalogue_genere_est_complet()
        {
            var c = AssetDatabase.LoadAssetAtPath<CatalogueDeSons>(Chemins.SONS);
            Assert.That(c, Is.Not.Null, "lancer « IdlePond ▸ Générer les sons provisoires »");
            foreach (var nom in SonsProvisoires.NOMS) Assert.That(c.De(nom), Is.Not.Null, nom);
        }

        [Test, Description("la scène de la mare référence le catalogue des sons")]
        public void La_mare_a_ses_sons()
        {
            var scene = System.IO.File.ReadAllText("Assets/IdlePond/Scenes/Mare.unity");
            var guid = AssetDatabase.AssetPathToGUID(Chemins.SONS);
            Assert.That(guid, Is.Not.Empty);
            Assert.That(scene, Does.Contain(guid));
        }

        [Test, Description("aucun son n'est normalisé à l'import : les niveaux voulus tiennent")]
        public void Aucun_son_n_est_normalise()
        {
            foreach (var nom in SonsProvisoires.NOMS)
            {
                var meta = System.IO.File.ReadAllText(Chemins.ART + "/" + SonsProvisoires.Chemin(nom) + ".meta");
                Assert.That(meta, Does.Contain("normalize: 0"), nom);
            }
        }
    }
}
