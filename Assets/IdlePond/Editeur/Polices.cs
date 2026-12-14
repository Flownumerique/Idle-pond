using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace IdlePond.Editeur
{
    /// <summary>
    /// IdlePond — la police de repli de l'interface (2026-12-14). Nunito, la police de tout ce qui
    /// se lit, n'a pas la flèche « → » (U+2192) des aperçus « avant → après » : sur WebGL elle
    /// s'affichait en carré. JetBrains Mono, déjà livrée, l'a : elle devient le repli global du
    /// panneau (`PanelTextSettings`), pour ce caractère et tout autre qui manquerait à Nunito.
    /// Les assets sont modifiés en place : leurs GUID ne changent pas.
    /// </summary>
    public static class Polices
    {
        public const string SOURCE_DU_REPLI = "Assets/IdlePond/Jeu/Polices/JetBrainsMono-Regular.ttf";
        public const string REPLI = "Assets/IdlePond/Jeu/Polices/Repli.asset";
        public const string TEXTE_DU_PANNEAU = "Assets/IdlePond/Jeu/UI/TexteDuPanneau.asset";
        const string REGLAGES_DU_PANNEAU = "Assets/IdlePond/Jeu/UI/PanelSettings.asset";

        [MenuItem("IdlePond/Configurer la police de repli")]
        public static void Configurer()
        {
            var reglages = AssetDatabase.LoadAssetAtPath<PanelSettings>(REGLAGES_DU_PANNEAU);
            if (reglages == null) throw new System.InvalidOperationException("Pas de réglages du panneau : générer les scènes d'abord.");
            reglages.textSettings = TexteDuPanneau();
            EditorUtility.SetDirty(reglages);
            AssetDatabase.SaveAssets();
            Debug.Log("IdlePond : police de repli configurée (" + REPLI + ").");
        }

        /// Les réglages de texte du panneau, avec le repli ; créés s'ils manquent.
        public static PanelTextSettings TexteDuPanneau()
        {
            var texte = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(TEXTE_DU_PANNEAU);
            if (texte == null)
            {
                texte = ScriptableObject.CreateInstance<PanelTextSettings>();
                AssetDatabase.CreateAsset(texte, TEXTE_DU_PANNEAU);
            }
            var repli = Repli();
            texte.fallbackFontAssets = new List<FontAsset> { repli };
            EditorUtility.SetDirty(texte);
            return texte;
        }

        static FontAsset Repli()
        {
            var repli = AssetDatabase.LoadAssetAtPath<FontAsset>(REPLI);
            if (repli != null) return repli;
            var source = AssetDatabase.LoadAssetAtPath<Font>(SOURCE_DU_REPLI);
            if (source == null) throw new System.InvalidOperationException("Police introuvable : " + SOURCE_DU_REPLI);
            // Dynamique : les glyphes se rastérisent à la demande, depuis la police livrée.
            repli = FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
            repli.name = "Repli";
            AssetDatabase.CreateAsset(repli, REPLI);
            // L'atlas et son matériau vivent dans l'asset, sinon ils sont perdus au rechargement.
            foreach (var atlas in repli.atlasTextures) if (atlas != null) { atlas.name = "Repli Atlas"; AssetDatabase.AddObjectToAsset(atlas, repli); }
            if (repli.material != null) { repli.material.name = "Repli Material"; AssetDatabase.AddObjectToAsset(repli.material, repli); }
            return repli;
        }
    }
}
