using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace WoodsGame.EditorTools
{
    /// <summary>Sprite atlases for the world art (2026-11-28, performance). Hundreds of small textures (trees, rocks, props,
    /// houses, effects, icons) become a few big ones, so the GPU draws the screen in far fewer batches. Pixel-art settings:
    /// point filter, no compression, no rotation or tight packing, 2 px padding. Packed only for builds (play mode keeps the
    /// original textures, so iterating stays fast). The tiling textures (…seamless…) and the big pre-rendered ground chunks
    /// stay out. Tools > Performance > Rebuild Sprite Atlases; the release build runs it too.</summary>
    public static class PerfAtlases
    {
        const string Dir = "Assets/Game/Atlases";
        static readonly (string name, string[] folders)[] Groups =
        {
            ("World_Nature", new[] { "Assets/Art/World/Nature" }),
            ("World_Structures", new[] { "Assets/Art/World/Structures" }),
            ("World_Props", new[] { "Assets/Art/World/Props", "Assets/Art/World/Catacombs", "Assets/Art/World/Arena", "Assets/Art/World/Hell" }),
            ("World_Effects", new[] { "Assets/Art/World/Effects", "Assets/Art/Effects" }),
            ("UI_Icons", new[] { "Assets/Art/UI/Icons" }),
        };

        [MenuItem("Tools/Performance/Rebuild Sprite Atlases")]
        public static void Rebuild()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2Build;
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Game", "Atlases");
            int made = 0;
            foreach (var (name, folders) in Groups)
            {
                var tex = new List<Object>();
                foreach (var f in folders.Where(AssetDatabase.IsValidFolder))
                    foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { f }))
                    {
                        string p = AssetDatabase.GUIDToAssetPath(guid);
                        if (p.Contains("seamless") || p.Contains("/Ground/") || p.Contains("light_radial")) continue;
                        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                        if (t == null || t.width > 1024 || t.height > 1024) continue;
                        if (!(AssetImporter.GetAtPath(p) is TextureImporter ti) || ti.textureType != TextureImporterType.Sprite) continue;
                        tex.Add(t);
                    }
                if (tex.Count == 0) continue;
                string path = $"{Dir}/{name}.spriteatlasv2";
                var atlas = new SpriteAtlasAsset();
                atlas.Add(tex.ToArray());
                SpriteAtlasAsset.Save(atlas, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(path) is SpriteAtlasImporter imp)
                {
                    imp.includeInBuild = true;
                    imp.packingSettings = new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 2, enableAlphaDilation = false };
                    imp.textureSettings = new SpriteAtlasTextureSettings { filterMode = FilterMode.Point, generateMipMaps = false, sRGB = true, readable = false, anisoLevel = 0 };
                    var ps = imp.GetPlatformSettings("DefaultTexturePlatform");
                    ps.maxTextureSize = 4096; ps.textureCompression = TextureImporterCompression.Uncompressed; ps.crunchedCompression = false;
                    imp.SetPlatformSettings(ps);
                    imp.SaveAndReimport();
                }
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[PerfAtlases] {made} sprite atlases ready in {Dir} (packed when building)");
        }
    }
}
