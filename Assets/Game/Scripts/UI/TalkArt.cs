using UnityEngine;

namespace WoodsGame
{
    /// <summary>The pieces of the conversation box (2026-12-07), drawn once in code: the plate with its gold frame and
    /// corner studs, the portrait's gilded frame, backdrop and glass shine, the name ribbon, the gold rule, the glowing
    /// bar and the arrow of the chosen answer, and the vignette that darkens the world behind.</summary>
    public static class TalkArt
    {
        static Sprite _plate, _frame, _backdrop, _shine, _ribbon, _rule, _bar, _arrow, _vignette;

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Ink = new Color32(0x0a, 0x06, 0x10, 0xff);
        static readonly Color32 Gold = new Color32(0xe0, 0xb0, 0x52, 0xff);
        static readonly Color32 GoldHi = new Color32(0xff, 0xe2, 0x96, 0xff);
        static readonly Color32 GoldLo = new Color32(0x8a, 0x5c, 0x22, 0xff);
        static readonly Color32 Fill = new Color32(0x17, 0x12, 0x2a, 0xf4);
        static readonly Color32 FillHi = new Color32(0x2c, 0x23, 0x48, 0xff);

        static Texture2D Tex(int w, int h, Color32[] px)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(false);
            return t;
        }

        static Sprite Make(int w, int h, Color32[] px, int border = 0) =>
            Sprite.Create(Tex(w, h, px), new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));

        /// <summary>The box: ink edge, gold line lit on top, a dark line, the blue fill with a faint inner line, gold
        /// diamond studs in the corners.</summary>
        public static Sprite Plate()
        {
            if (_plate) return _plate;
            const int S = 24, B = 8;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - 1 - x, S - 1 - y));
                    Color32 c = d == 0 ? Ink : d == 1 ? (y >= S - 2 ? GoldHi : y <= 1 ? GoldLo : Gold) : d == 2 ? GoldLo : d == 3 ? Ink : d == 5 ? FillHi : Fill;
                    // rounded corners
                    int cx = Mathf.Min(x, S - 1 - x), cy = Mathf.Min(y, S - 1 - y);
                    if (cx + cy < 1) c = Clear;
                    px[y * S + x] = c;
                }
            // corner studs: a little gold diamond in each corner
            foreach (var (ox, oy) in new[] { (4, 4), (S - 5, 4), (4, S - 5), (S - 5, S - 5) })
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int m = Mathf.Abs(dx) + Mathf.Abs(dy);
                        if (m > 2) continue;
                        px[(oy + dy) * S + ox + dx] = m == 2 ? GoldLo : (dx <= 0 && dy >= 0 ? GoldHi : Gold);
                    }
            return _plate = Make(S, S, px, B);
        }

        static Sprite _note, _tail, _band;
        /// <summary>A small plate for notices, speech bubbles and keys: thin gold line, dark blue inside.</summary>
        static Sprite _chip;
        /// <summary>The small notice: a quiet dark tag with a hair of gold (2026-12-28: no notice crosses the screen any more).</summary>
        public static Sprite Chip()
        {
            if (_chip) return _chip;
            const int S = 12; var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int cx = Mathf.Min(x, S - 1 - x), cy = Mathf.Min(y, S - 1 - y), d = Mathf.Min(cx, cy);
                    px[y * S + x] = cx + cy < 2 ? Clear : d == 0 || cx + cy == 2 ? new Color32(Gold.r, Gold.g, Gold.b, 120) : new Color32(Ink.r, Ink.g, Ink.b, 215);
                }
            return _chip = Make(S, S, px, 4);
        }

        public static Sprite Note()
        {
            if (_note) return _note;
            const int S = 12; var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int cx = Mathf.Min(x, S - 1 - x), cy = Mathf.Min(y, S - 1 - y), d = Mathf.Min(cx, cy);
                    Color32 c = cx + cy < 2 ? Clear : d == 0 || cx + cy == 2 ? Ink : d == 1 || cx + cy == 3 ? (y > S / 2 ? Gold : GoldLo) : Fill;
                    px[y * S + x] = c;
                }
            return _note = Make(S, S, px, 4);
        }

        /// <summary>The little tail under a speech bubble (its top row covers the bubble's lower edge).</summary>
        public static Sprite Tail()
        {
            if (_tail) return _tail;
            const int W = 7, H = 5; var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int m = Mathf.Abs(x - 3), half = y - 1;                       // y = 0 is the tip
                    px[y * W + x] = m > half + 1 ? Clear : m == half + 1 ? Ink : m == half ? GoldLo : Fill;
                }
            return _tail = Make(W, H, px);
        }

        /// <summary>The band behind the big titles: dark in the middle, gone at both ends, a gold line above and below.</summary>
        public static Sprite Band()
        {
            if (_band) return _band;
            const int W = 128, H = 32; var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float f = Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / 40f); bool line = y == 1 || y == H - 2;
                    px[y * W + x] = line ? new Color32(Gold.r, Gold.g, Gold.b, (byte)(f * 210)) : new Color32(Ink.r, Ink.g, Ink.b, (byte)(f * 190));
                }
            return _band = Make(W, H, px);
        }

        /// <summary>The portrait's frame: a thick bevelled gold border.</summary>
        public static Sprite Frame()
        {
            if (_frame) return _frame;
            const int S = 16;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - 1 - x, S - 1 - y));
                    bool lit = x < S / 2 && y >= S / 2 || (y >= S - 4 && x < S - 4);
                    Color32 c = d == 0 ? Ink : d == 1 ? (lit ? GoldHi : Gold) : d == 2 ? Gold : d == 3 ? GoldLo : Clear;
                    if (d == 0 && Mathf.Min(x, S - 1 - x) + Mathf.Min(y, S - 1 - y) < 1) c = Clear;
                    px[y * S + x] = c;
                }
            return _frame = Make(S, S, px, 4);
        }

        /// <summary>The backdrop behind the speaker: a soft vertical gradient with a lighter glow in the middle (white,
        /// tinted per speaker by the Image colour).</summary>
        public static Sprite Backdrop()
        {
            if (_backdrop) return _backdrop;
            const int S = 32;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float gy = y / (float)(S - 1);
                    float dx = (x - S / 2f) / (S / 2f), dy = (y - S * 0.55f) / (S / 2f);
                    float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float v = 0.35f + 0.35f * gy + 0.3f * glow;
                    // a few dithered stars of light
                    if (((x * 7 + y * 13) % 29) == 0) v += 0.08f;
                    byte b = (byte)Mathf.Clamp(v * 255f, 0, 255);
                    px[y * S + x] = new Color32(b, b, b, 255);
                }
            var sp = Make(S, S, px);
            sp.texture.filterMode = FilterMode.Bilinear;
            return _backdrop = sp;
        }

        /// <summary>A faint diagonal shine on the portrait's glass and a dark rim at its bottom.</summary>
        public static Sprite Shine()
        {
            if (_shine) return _shine;
            const int S = 32;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int k = x + (S - 1 - y);
                    byte a = (byte)(k >= 4 && k <= 7 ? 40 : k >= 10 && k <= 11 ? 26 : 0);
                    var c = new Color32(255, 255, 255, a);
                    if (y < 4) c = new Color32(0, 0, 0, (byte)(90 - y * 22));
                    px[y * S + x] = c;
                }
            return _shine = Make(S, S, px);
        }

        /// <summary>The name ribbon: deep red with gold edges and swallow-tail ends.</summary>
        public static Sprite Ribbon()
        {
            if (_ribbon) return _ribbon;
            const int W = 16, H = 14;
            var px = new Color32[W * H];
            var red = new Color32(0x86, 0x20, 0x26, 0xff); var redHi = new Color32(0xb0, 0x34, 0x34, 0xff); var redLo = new Color32(0x58, 0x12, 0x1a, 0xff);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int ey = Mathf.Min(y, H - 1 - y);
                    // the notches at both ends
                    int notch = Mathf.Max(0, 3 - Mathf.Abs(y - H / 2));
                    if (x < notch || W - 1 - x < notch) { px[y * W + x] = Clear; continue; }
                    Color32 c = ey == 0 ? Ink : ey == 1 ? (y > H / 2 ? GoldHi : Gold) : ey == 2 ? GoldLo : y > H / 2 + 2 ? redHi : y < 5 ? redLo : red;
                    if (x == notch || W - 1 - x == notch) c = ey <= 1 ? c : Ink;
                    px[y * W + x] = c;
                }
            return _ribbon = Make(W, H, px, 5);
        }

        /// <summary>The rule under the words: a gold line fading out at both ends with a diamond in the middle.</summary>
        public static Sprite Rule()
        {
            if (_rule) return _rule;
            const int W = 128, H = 5;
            var px = new Color32[W * H];
            for (int x = 0; x < W; x++)
            {
                float fade = Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / 28f);
                px[2 * W + x] = new Color32(Gold.r, Gold.g, Gold.b, (byte)(fade * 200));
                px[1 * W + x] = new Color32(0, 0, 0, (byte)(fade * 120));
            }
            int m = W / 2;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 2) px[(2 + dy) * W + m + dx] = Mathf.Abs(dx) + Mathf.Abs(dy) == 2 ? GoldLo : GoldHi;
            return _rule = Make(W, H, px);
        }

        /// <summary>The glow behind the chosen answer: gold, strongest at the left, gone by the right.</summary>
        public static Sprite Bar()
        {
            if (_bar) return _bar;
            const int W = 64, H = 10;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = Mathf.Pow(1f - x / (float)W, 1.6f) * (y == 0 || y == H - 1 ? 0.35f : 0.6f);
                    px[y * W + x] = y == 0 && x < W / 2 ? new Color32(GoldHi.r, GoldHi.g, GoldHi.b, (byte)(a * 255)) : new Color32(0x9a, 0x6a, 0x26, (byte)(a * 150));
                }
            var sp = Make(W, H, px);
            return _bar = sp;
        }

        /// <summary>The arrow: a small gold triangle pointing right.</summary>
        public static Sprite Arrow()
        {
            if (_arrow) return _arrow;
            const int W = 5, H = 7;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int half = 3 - Mathf.Abs(y - 3);
                    px[y * W + x] = x <= half ? (x == half || y == 0 || y == H - 1 ? GoldLo : y > 3 ? GoldHi : Gold) : Clear;
                }
            return _arrow = Make(W, H, px);
        }

        /// <summary>Darker at the edges and the bottom, clear in the middle (behind the box the world stays visible).</summary>
        public static Sprite Vignette()
        {
            if (_vignette) return _vignette;
            const int W = 64, H = 36;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - W / 2f) / (W / 2f), dy = (y - H * 0.6f) / (H * 0.6f);
                    float v = Mathf.Clamp01(Mathf.Sqrt(dx * dx * 0.7f + dy * dy) - 0.25f);
                    v = Mathf.Max(v, Mathf.Clamp01(1f - y / (H * 0.45f)) * 0.9f);        // the bottom, under the box
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(v) * 255));
                }
            var sp = Make(W, H, px);
            sp.texture.filterMode = FilterMode.Bilinear;
            return _vignette = sp;
        }

        static readonly Color[] Tints =
        {
            new Color(0.45f, 0.62f, 0.85f), new Color(0.48f, 0.75f, 0.52f), new Color(0.82f, 0.62f, 0.42f), new Color(0.72f, 0.5f, 0.78f),
            new Color(0.85f, 0.52f, 0.5f), new Color(0.5f, 0.75f, 0.78f), new Color(0.8f, 0.74f, 0.45f),
        };

        /// <summary>The colour of a speaker's backdrop: always the same for the same name.</summary>
        public static Color Tint(string name)
        {
            int h = 0;
            if (name != null) foreach (char c in name) h = h * 31 + c;
            return Tints[Mathf.Abs(h) % Tints.Length];
        }
    }
}
