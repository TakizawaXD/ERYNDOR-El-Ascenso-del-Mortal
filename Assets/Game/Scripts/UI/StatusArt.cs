using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Pixel art drawn in code (2026-12-07): the status glyphs (8x8, white, tinted by the HUD), the survival
    /// icons (food, warmth, torch) and the 16x16 icons of the new survival items (fuel, torch, roast meat, ration).</summary>
    public static class StatusArt
    {
        static readonly string[][] Glyphs =
        {
            new[] { "...##...", "...##...", "..####..", "..####..", ".######.", ".######.", ".######.", "..####.." },   // 0 hemorragia
            new[] { "#..#..#.", ".#.#.#..", "..###...", "#######.", "..###...", ".#.#.#..", "#..#..#.", "........" },   // 1 congelación
            new[] { "....###.", "...###..", "..###...", ".######.", "...###..", "..###...", ".##.....", "#......." },   // 2 electrocutado
            new[] { ".######.", "########", "#..##..#", "#..##..#", "########", ".##..##.", ".######.", ".#.##.#." },   // 3 maldición
            new[] { "..##....", "..##....", "........", "##....##", "##....##", "...##...", "..####..", "...##..." },   // 4 peste
            new[] { ".##.....", "#..#.##.", "#..##..#", ".##.#..#", ".....##.", "..##....", ".#..#...", "..##...." },   // 5 corrosión
            new[] { ".#..#..#", "#..#..#.", ".#..#..#", "........", ".######.", "#......#", "#.#..#.#", ".######." },   // 6 putrefacción
            new[] { "...##...", "..#..#..", "..#..#..", "..#..#..", "..####..", ".######.", ".######.", "..####.." },   // 7 fiebre
            new[] { "..####..", ".###....", "###.....", "###.....", "###.....", "###.....", ".###....", "..####.." },   // 8 oscuridad
            new[] { "#..#..#.", ".#..#..#", ".#..#..#", "..#..#..", "..#..#..", "...#..#.", "...#..#.", "....#..#" },   // 9 laceración
            new[] { ".....##.", "....#..#", "....#..#", ".##..##.", "#..#....", "#..#..#.", ".##..#.#", "......#." },   // 10 asfixia
            new[] { "...##...", "...##...", "########", ".######.", "..####..", ".##..##.", "##....##", "........" },   // 11 quemadura arcana
            new[] { "########", ".##..##.", ".##..##.", ".##..##.", "..#..#..", "..#..#..", "........", "........" },   // 12 ponzoña
            new[] { "...##...", "...##...", "...##...", "...##...", "########", ".######.", "..####..", "...##..." },   // 13 debilidad
            new[] { "........", "..####..", ".#####..", ".######.", "########", "########", ".######.", "........" },   // 14 petrificación
            new[] { "...#....", ".#.#.#..", "..###...", "#######.", "..###...", ".#.#.#..", "...#....", "........" },   // 15 hipotermia
            new[] { "........", "........", "#......#", "########", ".######.", "..####..", "........", "........" },   // 16 inanición
            // HUD
            new[] { ".###....", "#####...", "#####...", "#####...", ".####...", "....#...", ".....##.", ".....##." },   // 17 comida
            new[] { "...#....", "...##...", "..###...", ".####.#.", ".######.", "########", ".######.", "..####.." },   // 18 calor
            new[] { "...#....", "..###...", "..###...", "...#....", "...#....", "...#....", "...#....", "...#...." },   // 19 antorcha
        };
        public const int Food = 17, Heat = 18, Torch = 19;

        static readonly Dictionary<int, Sprite> _glyphs = new Dictionary<int, Sprite>();
        static readonly Dictionary<int, Sprite> _mats = new Dictionary<int, Sprite>();
        static Sprite _square;

        /// <summary>An 8x8 white glyph (tint it with the Image colour).</summary>
        public static Sprite Glyph(int i)
        {
            if (i < 0 || i >= Glyphs.Length) return null;
            if (_glyphs.TryGetValue(i, out var s) && s) return s;
            var rows = Glyphs[i];
            var tex = NewTex(8, 8);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    tex.SetPixel(x, 7 - y, rows[y][x] == '#' ? Color.white : Color.clear);
            tex.Apply();
            return _glyphs[i] = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        }

        /// <summary>A plain white pixel for backgrounds and bars.</summary>
        public static Sprite Square
        {
            get
            {
                if (_square) return _square;
                var tex = NewTex(1, 1); tex.SetPixel(0, 0, Color.white); tex.Apply();
                return _square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
        }

        // ---------------------------------------------------------------- item icons (MatDef.icon 100+)
        static readonly Dictionary<char, Color32> Pal = new Dictionary<char, Color32>
        {
            ['k'] = new Color32(34, 22, 24, 255), ['b'] = new Color32(118, 72, 40, 255), ['B'] = new Color32(172, 112, 62, 255),
            ['o'] = new Color32(242, 142, 44, 255), ['y'] = new Color32(255, 224, 96, 255), ['r'] = new Color32(196, 70, 42, 255),
            ['R'] = new Color32(140, 46, 30, 255), ['w'] = new Color32(240, 234, 218, 255), ['G'] = new Color32(52, 46, 52, 255),
            ['g'] = new Color32(110, 108, 120, 255), ['t'] = new Color32(222, 192, 134, 255), ['n'] = new Color32(92, 150, 62, 255),
        };

        static readonly Dictionary<int, string[]> MatArt = new Dictionary<int, string[]>
        {
            [100] = new[] { "............", "...kkkkkk...", "..kGGGGGGk..", "..kkkkkkkk..", "..kbbbbbbk..", ".kbBbbbbbbk.",
                            ".kbBbbbbbbk.", ".kbbbbbbbbk.", ".kbGGGGGGbk.", ".kbbbbbbbbk.", "..kbbbbbbk..", "...kkkkkk..." },
            [101] = new[] { ".....y......", "....yoy.....", "...yooy.....", "...orro.....", "....rr......", "....kbk.....",
                            ".....bk.....", ".....Bb.....", "......bk....", "......Bb....", ".......bk...", ".......kk..." },
            [102] = new[] { "............", "....kkkk....", "...krRRrk...", "..krRRRRrk..", "..kRRrRRRk..", "..krRRRRrk..",
                            "...krRRrk...", "....kkwk....", "......kwk...", ".......kwwk.", ".......kwwk.", "........kk.." },
            [103] = new[] { "............", "..kkkkkkkk..", ".ktttttttk..", ".kttbttttk..", ".ktttttttk..", ".kbbbbbbbbk.",
                            ".ktttttttk..", ".kttttnttk..", ".ktttttttk..", "..kkkkkkkk..", "............", "............" },
            // 2026-12-07: the golden seed (a villager turns it into one more healing flask) and the healing flask itself
            [104] = new[] { "......n.....", ".....nnk....", "....kn.n....", "....kkkk....", "...kyyyok...", "..kyywyyok..",
                            "..kywyyyok..", "..kyyyyook..", "..kyyyoook..", "...kooook...", "....kkkk....", "............" },
            [105] = new[] { "....kkkk....", "....kBBk....", ".....kk.....", "....kwwk....", "...krrrrk...", "..krwrrrRk..",
                            "..krrrrrRk..", "..krrrrRRk..", "..kRrrrRRk..", "...kRRRRk...", "....kkkk....", "............" },
        };

        public static Sprite Mat(int i)
        {
            if (_mats.TryGetValue(i, out var s) && s) return s;
            if (!MatArt.TryGetValue(i, out var rows)) return null;
            var tex = NewTex(16, 16);
            var clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) tex.SetPixel(x, y, clear);
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 12; x++)
                    if (Pal.TryGetValue(rows[y][x], out var c)) tex.SetPixel(x + 2, 15 - (y + 2), c);
            tex.Apply();
            return _mats[i] = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        static Texture2D NewTex(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    }
}
