using System.IO;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>Dumps the code-drawn art (cats, pet shop, touch icons) to PNG sheets for a look outside the game.</summary>
    public static class ArtPreview
    {
        public static void Dump()
        {
            string dir = System.Environment.GetEnvironmentVariable("ART_PREVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = "Temp/ArtPreview";
            Directory.CreateDirectory(dir);
            const int scale = 6;
            // cats: one row per coat (with collar), every frame
            int cols = 19, cw = CatArt.W, ch = CatArt.H;
            var sheet = new Texture2D(cols * cw * scale, CatArt.Coats * ch * scale, TextureFormat.RGBA32, false);
            var bg = new Color32[sheet.width * sheet.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(96, 128, 80, 255);
            sheet.SetPixels32(bg);
            for (int c = 0; c < CatArt.Coats; c++)
            {
                var s = CatArt.Get(c, c % 2 == 0);
                var all = new System.Collections.Generic.List<Sprite>();
                all.AddRange(s.idle); all.AddRange(s.walk); all.AddRange(s.run); all.AddRange(s.sit); all.AddRange(s.scratch); all.AddRange(s.sleep);
                for (int f = 0; f < all.Count && f < cols; f++) Blit(sheet, all[f].texture, f * cw * scale, (CatArt.Coats - 1 - c) * ch * scale, scale);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(dir, "cats.png"), sheet.EncodeToPNG());

            var shop = PetShopSprite();
            var st = new Texture2D(shop.width * 6, shop.height * 6, TextureFormat.RGBA32, false);
            var bg2 = new Color32[st.width * st.height]; for (int i = 0; i < bg2.Length; i++) bg2[i] = new Color32(96, 128, 80, 255); st.SetPixels32(bg2);
            Blit(st, shop, 0, 0, 6); st.Apply();
            File.WriteAllBytes(Path.Combine(dir, "shop.png"), st.EncodeToPNG());

            string[] icons = { "attack", "heavy", "bow", "magic", "roll", "block", "parry", "use", "potion", "cycle", "pause", "menu", "map", "journal", "bag", "sheet", "tree", "build", "summon", "loadout", "up", "down", "left", "right", "ok", "back", "one", "two", "three" };
            var it = new Texture2D(10 * 72, ((icons.Length + 9) / 10) * 72, TextureFormat.RGBA32, false);
            var bg3 = new Color32[it.width * it.height]; for (int i = 0; i < bg3.Length; i++) bg3[i] = new Color32(60, 50, 90, 255); it.SetPixels32(bg3);
            for (int i = 0; i < icons.Length; i++) Blit(it, TouchIcons.Get(icons[i]).texture, (i % 10) * 72 + 4, (it.height / 72 - 1 - i / 10) * 72 + 4, 1);
            it.Apply();
            File.WriteAllBytes(Path.Combine(dir, "icons.png"), it.EncodeToPNG());
            Debug.Log("[ArtPreview] done " + dir);
        }

        static Texture2D PetShopSprite()
        {
            var m = typeof(PetShop).GetMethod("Stall", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return ((Sprite)m.Invoke(null, null)).texture;
        }

        static void Blit(Texture2D dst, Texture2D src, int ox, int oy, int k)
        {
            for (int y = 0; y < src.height; y++)
                for (int x = 0; x < src.width; x++)
                {
                    var c = src.GetPixel(x, y);
                    if (c.a <= 0.01f) continue;
                    for (int dy = 0; dy < k; dy++)
                        for (int dx = 0; dx < k; dx++)
                        {
                            int px = ox + x * k + dx, py = oy + y * k + dy;
                            if (px >= dst.width || py >= dst.height) continue;
                            var b = dst.GetPixel(px, py);
                            dst.SetPixel(px, py, Color.Lerp(b, new Color(c.r, c.g, c.b, 1), c.a));
                        }
                }
        }
    }
}
