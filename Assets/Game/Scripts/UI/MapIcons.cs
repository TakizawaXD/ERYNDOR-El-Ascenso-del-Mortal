using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The little pixel symbols of the map (2026-12-05): drawn here from text patterns, so they need no art file.
    /// Each icon is 9x9: '#' the main colour, '+' a lighter one, '.' a dark outline, ' ' clear. White main colour, so the
    /// map tints them (a cave is cyan, a boss red...).</summary>
    public static class MapIcons
    {
        public enum Icon { Town, Fire, Cave, Boss, Quest, Ready, Elite, Enemy, Chest, Player, Pin, Exit, Shop, Built, Volcano, Cursor, Dot, Bed, Npc, Portal, Dungeon, Ore, Soul, Lock, Roof, Arrow, Castle, Fish, Job }

        static readonly Dictionary<Icon, string[]> Patterns = new Dictionary<Icon, string[]>
        {
            [Icon.Town] = new[] { "    .    ", "   .#.   ", "  .###.  ", " .#####. ", ".#######.", " .#+#+#. ", " .#+#+#. ", " .#####. ", " ....... " },
            [Icon.Fire] = new[] { "    .    ", "   .#.   ", "  .##.   ", "  .#+#.  ", " .#++#.  ", " .#+++#. ", " .##+##. ", "..#####..", " .......  " },
            [Icon.Cave] = new[] { "  .....  ", " .#####. ", ".#######.", ".##...##.", ".#.   .#.", ".#.   .#.", ".#.   .#.", ".#.   .#.", "...   ..." },
            [Icon.Boss] = new[] { "  .....  ", " .#####. ", ".#######.", ".#..#..#.", ".#..#..#.", ".#######.", " .##.##. ", " .#+#+#. ", "  .....  " },
            [Icon.Quest] = new[] { "  .....  ", "  .###.  ", "  .###.  ", "  .###.  ", "  .###.  ", "   .#.   ", "  .....  ", "  .###.  ", "  .....  " },
            [Icon.Ready] = new[] { " ....... ", ".#######.", ".##...##.", " ..  .##.", "   .###. ", "   .##.  ", "   ....  ", "   .##.  ", "   ....  " },
            [Icon.Elite] = new[] { "    .    ", "   .#.   ", "  .###.  ", " .##+##. ", ".##+++##.", " .##+##. ", "  .###.  ", "   .#.   ", "    .    " },
            [Icon.Enemy] = new[] { "         ", "         ", "   ...   ", "  .###.  ", "  .###.  ", "  .###.  ", "   ...   ", "         ", "         " },
            [Icon.Chest] = new[] { "         ", " ....... ", ".#######.", ".#+++++#.", ".........", ".###+###.", ".#######.", " ....... ", "         " },
            [Icon.Player] = new[] { "    .    ", "   .+.   ", "   .+.   ", "  .+++.  ", "  .+++.  ", " .+++++. ", " .++.++. ", ".++. .++.", "...   ..." },
            [Icon.Pin] = new[] { "  .....  ", " .#####. ", ".##+++##.", ".##+++##.", " .#####. ", "  .###.  ", "   .#.   ", "   .#.   ", "    .    " },
            [Icon.Exit] = new[] { " ....... ", " .#####. ", " .#...#. ", " .#. .#. ", " .#.+.#. ", " .#. .#. ", " .#. .#. ", "...   ...", "         " },
            [Icon.Shop] = new[] { "  .....  ", " .#####. ", ".##+#+##.", ".#+###+#.", ".##+#+##.", ".#+###+#.", ".##+#+##.", " .#####. ", "  .....  " },
            [Icon.Built] = new[] { "         ", " ....... ", " .#+#+#. ", " .#####. ", " .#+#+#. ", " .#####. ", " ....... ", "         ", "         " },
            [Icon.Volcano] = new[] { "   .+.   ", "  .+#+.  ", "  .###.  ", " .#####. ", " .#####. ", ".#######.", ".#######.", ".#######.", "........." },
            [Icon.Cursor] = new[] { "   ...   ", "   .#.   ", "   .#.   ", "....#....", ".###.###.", "....#....", "   .#.   ", "   .#.   ", "   ...   " },
            [Icon.Dot] = new[] { "         ", "         ", "         ", "   ...   ", "   .#.   ", "   ...   ", "         ", "         ", "         " },
            [Icon.Bed] = new[] { "         ", "         ", ".+.      ", ".+.......", ".+#######", ".+#######", ".........", ".       .", "         " },
            [Icon.Arrow] = new[] { "    .    ", "   .#.   ", "  .###.  ", " .#####. ", ".#######.", "...###...", "  .###.  ", "  .###.  ", "  .....  " },
            [Icon.Portal] = new[] { "  .....  ", " .##### .", ".##...##.", ".#.+++.#.", ".#.+++.#.", ".#.+++.#.", ".#.+++.#.", ".##...##.", "...   ..." },
            [Icon.Dungeon] = new[] { ".........", ".#######.", ".#######.", ".....###.", "    .###.", "  ...###.", "  .#####.", "....#####", "........." },
            [Icon.Ore] = new[] { "    .    ", "   .+.   ", "  .+#.   ", "  .+#..  ", ".. .#.+. ", ".+..#.#. ", ".+#.#.#. ", ".+####.. ", " ......  " },
            [Icon.Soul] = new[] { "  ....   ", " .####.  ", ".######. ", ".#.##.#. ", ".######. ", ".#####.  ", " .###.   ", "  .##.   ", "   ...   " },
            [Icon.Roof] = new[] { "    .    ", "   .#.   ", "  .###.  ", " .##+##. ", ".#######.", ".........", " .#. .#. ", " .#. .#. ", " ... ... " },
            [Icon.Lock] = new[] { "  .....  ", " .#...#. ", " .#. .#. ", ".........", ".#######.", ".##.+.##.", ".###+###.", ".#######.", "........." },
            [Icon.Castle] = new[] { ".#. . .#.", ".##.#.##.", ".#######.", ".##+#+##.", ".##+#+##.", ".#######.", ".##...##.", ".##. .##.", "....  ..." },
            [Icon.Fish] = new[] { "         ", "  ....  .", " .####..#", ".#+####.#", ".########", ".#####.##", " .###. .#", "  ...   .", "         " },
            [Icon.Job] = new[] { ".........", ".#######.", ".#.....#.", ".#######.", ".#....##.", ".#######.", ".........", "   .#.   ", "   ...   " },
            [Icon.Npc] = new[] { "   ...   ", "  .###.  ", "  .###.  ", "   ...   ", "  .###.  ", " .#####. ", " .#####. ", " .#####. ", " ....... " },
        };

        static readonly Dictionary<Icon, Sprite> _cache = new Dictionary<Icon, Sprite>();

        public static Sprite Get(Icon i)
        {
            if (_cache.TryGetValue(i, out var s) && s != null) return s;
            var rows = Patterns[i];
            const int N = 9;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                string row = y < rows.Length ? rows[y] : "";
                for (int x = 0; x < N; x++)
                {
                    char c = x < row.Length ? row[x] : ' ';
                    px[(N - 1 - y) * N + x] = c == '#' ? new Color32(255, 255, 255, 255)
                                             : c == '+' ? new Color32(255, 255, 230, 255)
                                             : c == '.' ? new Color32(16, 12, 24, 230)
                                             : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 9f);
            s.name = "mapicon_" + i;
            return _cache[i] = s;
        }

        // the colours of the map's symbols
        public static readonly Color Gold = new Color32(0xff, 0xd0, 0x5a, 0xff), Cyan = new Color32(0x7f, 0xe6, 0xff, 0xff),
            Fire = new Color32(0xff, 0x9a, 0x30, 0xff), Red = new Color32(0xff, 0x44, 0x3c, 0xff), Quest = new Color32(0xff, 0xe0, 0x40, 0xff),
            Ready = new Color32(0x8a, 0xf0, 0x6a, 0xff), Chest = new Color32(0xd8, 0x9a, 0x50, 0xff), PinCol = new Color32(0xff, 0x5a, 0xd8, 0xff),
            Built = new Color32(0xc8, 0xb8, 0xa0, 0xff), Npc = new Color32(0xb8, 0xd8, 0xff, 0xff);
    }
}
