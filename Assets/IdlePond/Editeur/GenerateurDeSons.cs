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
                NePasNormaliser();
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

        /// Le niveau de chaque son est voulu (une ambiance plus basse qu'un effet) ; normalisé à
        /// l'import, tout monterait au plafond et quatre voix sur l'ambiance satureraient. Vaut
        /// pour les vrais sons aussi. `normalize` n'a pas d'accesseur public.
        public static void NePasNormaliser()
        {
            foreach (var nom in SonsProvisoires.NOMS)
            {
                var importeur = AssetImporter.GetAtPath(Chemins.ART + "/" + SonsProvisoires.Chemin(nom));
                if (importeur == null) continue;
                var serialise = new SerializedObject(importeur);
                var normaliser = serialise.FindProperty("m_Normalize") ?? serialise.FindProperty("normalize");
                if (normaliser == null) { Debug.LogWarning("IdlePond : réglage de normalisation introuvable pour " + importeur.assetPath); continue; }
                if (!normaliser.boolValue) continue;
                normaliser.boolValue = false;
                serialise.ApplyModifiedPropertiesWithoutUndo();
                importeur.SaveAndReimport();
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
