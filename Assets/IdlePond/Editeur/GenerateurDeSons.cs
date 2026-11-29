using System;
using System.Linq;
using IdlePond.Jeu.Scene;
using UnityEditor;
using UnityEngine;

namespace IdlePond.Editeur
{
    /// <summary>
    /// IdlePond — écrit les sons provisoires sous `Art/Sons/` et remplit `Art/Sons.asset`
    /// (spec du 2026-11-29). Un vrai son déposé au nom d'un provisoire n'est jamais écrasé
    /// (même garde que les sprites). Relancer ensuite « Générer les scènes » si la scène de
    /// la mare n'a pas encore de catalogue de sons.
    /// </summary>
    public static class GenerateurDeSons
    {
        [MenuItem("IdlePond/Générer les sons provisoires")]
        public static void Generer()
        {
            try
            {
                GenerateurDeSprites.Ecrire(SonsProvisoires.Produire());
                Reconstruire();
                AssetDatabase.SaveAssets();
                Debug.Log("IdlePond : sons provisoires générés.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        [MenuItem("IdlePond/Reconstruire le catalogue des sons")]
        public static CatalogueDeSons Reconstruire()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<CatalogueDeSons>(Chemins.SONS);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<CatalogueDeSons>();
                AssetDatabase.CreateAsset(catalogue, Chemins.SONS);
            }
            catalogue.Clips = SonsProvisoires.NOMS.Select(nom =>
            {
                var chemin = Chemins.ART + "/" + SonsProvisoires.Chemin(nom);
                var son = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
                if (son == null) Debug.LogWarning("Catalogue des sons : aucun son à " + chemin);
                return new CatalogueDeSons.Clip { Nom = nom, Son = son };
            }).ToArray();
            EditorUtility.SetDirty(catalogue);
            return catalogue;
        }
    }
}
