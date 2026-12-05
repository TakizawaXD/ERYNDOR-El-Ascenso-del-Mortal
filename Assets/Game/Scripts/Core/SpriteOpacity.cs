using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>How many visible pixels a sprite has (alpha &gt; 40). Used to pick a body for the corpse: many death
    /// animations end on an empty frame (the creature fades away), and copying that frame left an invisible corpse.
    /// Textures needn't be readable: each one is copied once through a RenderTexture and cached.</summary>
    public static class SpriteOpacity
    {
        static readonly Dictionary<Sprite, int> _bySprite = new Dictionary<Sprite, int>();
        static readonly Dictionary<Texture2D, Color32[]> _byTex = new Dictionary<Texture2D, Color32[]>();

        public static int Count(Sprite s)
        {
            if (s == null || s.texture == null) return 0;
            if (_bySprite.TryGetValue(s, out int n)) return n;
            n = -1;
            try
            {
                var tex = s.texture;
                var px = Pixels(tex);
                var r = s.textureRect;
                int x0 = Mathf.FloorToInt(r.x), y0 = Mathf.FloorToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
                n = 0;
                for (int y = y0; y < y0 + h && y < tex.height; y++)
                    for (int x = x0; x < x0 + w && x < tex.width; x++)
                        if (px[y * tex.width + x].a > 40) n++;
            }
            catch { n = -1; }                                              // unknown: the caller treats it as "visible"
            _bySprite[s] = n;
            return n;
        }

        static Color32[] Pixels(Texture2D tex)
        {
            if (_byTex.TryGetValue(tex, out var px)) return px;
            if (tex.isReadable) px = tex.GetPixels32();
            else
            {
                var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var prev = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                copy.Apply(false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                px = copy.GetPixels32();
                Object.Destroy(copy);
            }
            _byTex[tex] = px;
            return px;
        }
    }
}
