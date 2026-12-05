using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>Keeps the material icons in step with ui_materials_16x16.png. The art import rules only slice a sheet the
    /// first time it is imported, so when Tools/ArtGen2 grows the sheet with new icons (mana potion, trophies) the extra cells
    /// were never cut and GameAssets kept the old 40 sprites. This re-slices the sheet whenever its size no longer matches
    /// its sprites (keeping the old names, so existing references survive) and then hands the new list to GameAssets.</summary>
    [InitializeOnLoad]
    public class MatIconsSync : AssetPostprocessor
    {
        const string Sheet = "Assets/Art/UI/Icons/ui_materials_16x16.png";
        const string AssetsPath = "Assets/Game/Resources/GameAssets.asset";
        const int Cell = 16;

        static MatIconsSync()
        {
            // after a script reload: a sheet with uncut cells is reimported (which slices it, then Sync runs)
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                var ti = AssetImporter.GetAtPath(Sheet) as TextureImporter;
                if (ti == null) return;
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
#pragma warning disable 618
                if (ti.spritesheet.Length != (w / Cell) * (h / Cell)) AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceUpdate);
#pragma warning restore 618
                else Sync();
            };
        }

        void OnPreprocessTexture()
        {
            if (assetPath != Sheet) return;
            var ti = (TextureImporter)assetImporter;
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            int cols = w / Cell, rows = h / Cell;
#pragma warning disable 618
            var old = ti.spritesheet;
            if (old.Length == cols * rows || cols == 0 || rows == 0) return;
            var pivot = old.Length > 0 ? old[0].pivot : new Vector2(0.5f, 0.5f);
            var metas = new List<SpriteMetaData>();
            for (int r = 0, i = 0; r < rows; r++)
                for (int c = 0; c < cols; c++, i++)
                    metas.Add(new SpriteMetaData
                    {
                        name = "ui_materials_16x16_" + i,                  // same names as before: cells 0..39 keep their ids
                        rect = new Rect(c * Cell, h - (r + 1) * Cell, Cell, Cell),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = pivot,
                    });
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritesheet = metas.ToArray();
#pragma warning restore 618
            Debug.Log($"[MatIconsSync] sliced {metas.Count} material icons (was {old.Length})");
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!imported.Contains(Sheet)) return;
            EditorApplication.delayCall += Sync;
        }

        [MenuItem("WoodsGame/Refresh material icons")]
        public static void Sync()
        {
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>(AssetsPath);
            if (a == null) return;
            var icons = WoodsArt.EditorTools.ArtAssetBuilder.SlicedSprites(Sheet);
            if (icons == null || icons.Length == 0) return;
            if (a.matIcons != null && a.matIcons.Length == icons.Length && a.matIcons.SequenceEqual(icons)) return;
            a.matIcons = icons;
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MatIconsSync] {icons.Length} material icons");
            if (icons.Length < CraftDB.Mats.Max(m => m.icon) + 1) Debug.LogError("[MatIconsSync] some material icons are missing (Tools/ArtGen2)");
        }
    }
}
