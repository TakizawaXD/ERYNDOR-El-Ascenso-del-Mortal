using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace WoodsArt
{
    /// <summary>The v2.0 pixel art read with Resources.Load (Keeps, Homestead, Icons2, Fx2, Pets, Living): 16 px per cell, point filter,
    /// standing on its base. "_anim_WxH" sheets are sliced. Runs only the first time a picture is imported.</summary>
    public class ResourceArtImport : AssetPostprocessor
    {
        static readonly string[] Roots = { "Assets/Game/Resources/Keeps/", "Assets/Game/Resources/Homestead/", "Assets/Game/Resources/Icons2/", "Assets/Game/Resources/Fx2/", "Assets/Game/Resources/Pets/", "Assets/Game/Resources/Living/", "Assets/Game/Resources/Mutations/" };

        void OnPreprocessTexture()
        {
            bool mine = false;
            foreach (var r in Roots) mine |= assetPath.StartsWith(r);
            if (!mine || !assetImporter.importSettingsMissing) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite; ti.spritePixelsPerUnit = assetPath.Contains("/Icons2/") ? 32 : 16; ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None;
            Vector2 pivot = assetPath.Contains("/Icons2/") || assetPath.Contains("/Fx2/") ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect; st.spriteExtrude = 0; st.spriteAlignment = (int)SpriteAlignment.Custom; st.spritePivot = pivot;
            ti.SetTextureSettings(st);
            var m = Regex.Match(assetPath, @"_anim_(\d+)x(\d+)\.png$");
            if (!m.Success) { ti.spriteImportMode = SpriteImportMode.Single; return; }
            int cw = int.Parse(m.Groups[1].Value), ch = int.Parse(m.Groups[2].Value);
            var head = new byte[24];
            using (var f = System.IO.File.OpenRead(assetPath)) f.Read(head, 0, 24);
            int w = head[18] << 8 | head[19], h = head[22] << 8 | head[23];
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.spriteImportMode = SpriteImportMode.Multiple;
            var metas = new SpriteMetaData[(w / cw) * (h / ch)];
            for (int i = 0; i < metas.Length; i++)
                metas[i] = new SpriteMetaData { name = name + "_" + i, rect = new Rect(i % (w / cw) * cw, h - (i / (w / cw) + 1) * ch, cw, ch), alignment = (int)SpriteAlignment.Custom, pivot = pivot };
#pragma warning disable 618
            ti.spritesheet = metas;
#pragma warning restore 618
        }
    }
}
