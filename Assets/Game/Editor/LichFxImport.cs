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
            if (!assetPath.Replace("\\", "/").Contains("/Resources/LichFx/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
