using UnityEditor;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>Resources/LichFx (El Lich Pestilente's skulls, bursts and circles, Tools/CharAnim/lichpack.py): crisp pixel
    /// strips that LichFx cuts into frames at runtime - point filter, no compression, no mipmaps.</summary>
    public class LichFxImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string at = assetPath.Replace("\\", "/"); if (at.StartsWith(GameBuilder.JefePortraits)) { Portrait(at); return; }
            if (!at.Contains("/Resources/LichFx/") && !at.Contains("/Resources/EspectroFx/") && !at.Contains("/Resources/JefeFx/") && !at.Contains("/Resources/Suelo/") && !at.Contains("/Resources/Guaridas/") && !at.Contains("/Resources/Natural/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }

        [System.Serializable] class Pivot { public float[] pivot; }
        /// <summary>The first picture of each great boss: all his prefab carries (the sheets load when the hero comes near, JefeLook).</summary>
        void Portrait(string at)
        {
            string id = System.IO.Path.GetFileNameWithoutExtension(at), man = $"Assets/Art/Characters/{id}/{id}_animations.json"; var p = System.IO.File.Exists(man) ? JsonUtility.FromJson<Pivot>(System.IO.File.ReadAllText(man)).pivot : new[] { 0.5f, 0.1f };
            var ti = (TextureImporter)assetImporter; ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.spritePixelsPerUnit = 16; ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s); s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = new Vector2(p[0], p[1]); s.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(s);
        }
    }
}
