using UnityEngine;

namespace WoodsGame
{
    /// <summary>The Samurai's arrows (2026-12-27): a long dark shaft with white and red feathers. They shove the enemy back and make him
    /// reel for a moment, so the bow keeps them away from him.</summary>
    public static class SamuraiArrow
    {
        static Sprite _s;
        static readonly string[] Rows =
        {
            ".KKKK...........",
            "KwswsK......KK..",
            "KswswBBBBBBBSSK.",
            "KwswsK......KK..",
            ".KKKK...........",
        };

        public static Sprite Picture()
        {
            if (_s != null) return _s; int w = Rows[0].Length, h = Rows.Length; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "samurai_arrow" };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                t.SetPixel(x, h - 1 - y, Rows[y][x] switch { 'K' => (Color)new Color32(0, 0, 0, 255), 'w' => new Color32(0xe9, 0xe2, 0xd8, 255), 's' => new Color32(0xd2, 0x49, 0x3a, 255), 'B' => new Color32(0x7b, 0x4e, 0x16, 255), 'S' => new Color32(0xe8, 0xf1, 0xf4, 255), _ => Color.clear });
            t.Apply(); return _s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        public static void Dress(Projectile p, SpriteRenderer sr, Element el)
        {
            p.push = 9f; p.reel = 0.45f; if (sr) sr.sprite = Picture(); if (el == Element.None) WeaponFx.Trail(p.gameObject, new Color(0.85f, 0.25f, 0.2f, 0.7f), 0.08f);
        }
    }
}
