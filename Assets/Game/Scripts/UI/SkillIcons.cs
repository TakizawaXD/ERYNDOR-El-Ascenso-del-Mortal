using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Pixel icons of the skill tree (2026-12-06): every node shows what it does at a glance. Actives by how they act
    /// (a dash, a whirl, a nova...), improvements by what they add (fire, frost, area, recharge...), passives by their main bonus
    /// (life, armour, criticals, coins...). 7x7 glyphs drawn in white and tinted by the panel.</summary>
    public static class SkillIcons
    {
        static readonly Dictionary<string, string[]> Glyphs = new Dictionary<string, string[]>
        {
            ["sword"] = new[] { "......#", ".....#.", "....#..", "#..#...", ".##....", ".##....", "#..#..." },
            ["dash"] = new[] { "...#...", "....#..", "#.#.##.", ".#.####", "#.#.##.", "....#..", "...#..." },
            ["whirl"] = new[] { "..###..", ".#...#.", "#..#..#", "#.#.#.#", "#..#...", ".#...#.", "..###.." },
            ["slam"] = new[] { "#######", "#######", "...#...", "...#...", "...#...", "#..#..#", ".#.#.#." },
            ["volley"] = new[] { "#...#..", ".#...#.", "..#...#", ".#...#.", "#...#..", ".......", "#######" },
            ["nova"] = new[] { "#..#..#", ".#.#.#.", "..###..", "#######", "..###..", ".#.#.#.", "#..#..#" },
            ["zone"] = new[] { "..###..", ".#...#.", "#..#..#", "#.###.#", "#..#..#", ".#...#.", "..###.." },
            ["rain"] = new[] { ".#####.", "#######", ".......", "#..#..#", ".......", ".#..#..", "#..#..#" },
            ["buff"] = new[] { "...#...", "..###..", ".#####.", "...#...", "..###..", ".#####.", "...#..." },
            ["heal"] = new[] { "..###..", "..###..", "#######", "#######", "#######", "..###..", "..###.." },
            ["shield"] = new[] { "#######", "#.....#", "#..#..#", "#.###.#", ".#.#.#.", "..#.#..", "...#..." },
            ["blink"] = new[] { "....##.", "...##..", "..##...", ".######", "...##..", "..##...", ".##...." },
            ["skull"] = new[] { ".#####.", "#######", "#..#..#", "#######", ".##.##.", ".#.#.#.", "......." },
            ["leap"] = new[] { "..###..", ".#...#.", "#.....#", "#.....#", ".......", "#.....#", "##...##" },
            ["aura"] = new[] { "#..#..#", ".......", "..###..", "#.###.#", "..###..", ".......", "#..#..#" },
            ["fire"] = new[] { "...#...", "..##...", "..###.#", ".#####.", "##.####", "##..###", ".#####." },
            ["frost"] = new[] { "...#...", "#.###.#", ".#.#.#.", "#######", ".#.#.#.", "#.###.#", "...#..." },
            ["holy"] = new[] { "...#...", "...#...", "#######", "...#...", "...#...", "...#...", "..###.." },
            ["venom"] = new[] { "...#...", "..###..", ".#####.", "#######", "##.####", "###.###", ".#####." },
            ["wide"] = new[] { ".......", ".#...#.", "##...##", "#######", "##...##", ".#...#.", "......." },
            ["long"] = new[] { "....#..", ".....#.", "#######", ".....#.", "....#..", ".......", "#.#.#.#" },
            ["quick"] = new[] { ".#####.", "#..#..#", "#..#..#", "#..##.#", "#.....#", "#.....#", ".#####." },
            ["power"] = new[] { "...#...", "..###..", "..###..", "..###..", "...#...", ".......", "...#..." },
            ["leech"] = new[] { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#...", "..#.#.." },
            ["heart"] = new[] { ".......", ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." },
            ["armor"] = new[] { "##...##", "#######", ".#####.", ".#####.", ".#####.", ".#####.", ".##.##." },
            ["crit"] = new[] { "...#...", ".#####.", ".#...#.", "###.###", ".#...#.", ".#####.", "...#..." },
            ["coin"] = new[] { "..###..", ".#####.", "##.#.##", "##.#.##", "##.#.##", ".#####.", "..###.." },
            ["book"] = new[] { "##...##", "#.#.#.#", "#.#.#.#", "#.#.#.#", "#.#.#.#", "##.#.##", "...#..." },
            ["percent"] = new[] { "##...#.", "##..#..", "...#...", "..#....", ".#..##.", "#...##.", "......." },
            ["boot"] = new[] { "..###..", "..###..", "..###..", "..###..", "..####.", "#######", "#######" },
            ["bolt"] = new[] { "...##..", "..##...", ".####..", "...###.", "...##..", "..##...", ".##...." },
            ["bow"] = new[] { "#####..", ".....#.", "#.....#", ".#....#", "..#...#", "...#.#.", "#####.." },
            ["star"] = new[] { "...#...", "...#...", "#######", ".#####.", "..###..", ".##.##.", "#.....#" },
            ["hammer"] = new[] { "######.", "######.", "..#....", "..#....", "..#....", "..#....", "..#...." },
            ["key"] = new[] { ".###...", "#...#..", "#...#..", ".###...", "..#....", "..###..", "..#.#.." },
            ["crown"] = new[] { ".......", "#..#..#", "##.#.##", "#######", "#######", "#######", "......." },
            ["map"] = new[] { "#######", "#..#..#", "#.##..#", "#...#.#", "#..##.#", "#.....#", "#######" },
            ["soul"] = new[] { "..###..", ".#####.", "##.#.##", "#######", "#######", "#.#.#.#", "......." },
            ["eye"] = new[] { ".......", "..###..", ".#...#.", "#..#..#", ".#...#.", "..###..", "......." },
        };

        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        /// <summary>The icon of a skill: its own 16x16 picture in colour (SkillArt), the old glyph if that fails.</summary>
        public static Sprite For(SkillDef d) => SkillArt.For(d) ?? Make(Key(d));

        public static string Key(SkillDef d)
        {
            if (d == null) return "sword";
            if (d.kind == SkillKind.Active && d.ability != null)
                switch (d.ability.prim)
                {
                    case Prim.Dash: return "dash";
                    case Prim.Whirl: return "whirl";
                    case Prim.Slam: return "slam";
                    case Prim.Volley: return "volley";
                    case Prim.Nova: return "nova";
                    case Prim.Zone: return "zone";
                    case Prim.Rain: return "rain";
                    case Prim.Buff: return "buff";
                    case Prim.Heal: return "heal";
                    case Prim.Shield: return "shield";
                    case Prim.Blink: return "blink";
                    case Prim.Execute: return "skull";
                    case Prim.Leap: return "leap";
                    default: return "aura";
                }
            if (d.kind == SkillKind.Mod)
                switch (d.modType)
                {
                    case "fire": return "fire";
                    case "frost": return "frost";
                    case "holy": return "holy";
                    case "venom": return "venom";
                    case "wide": return "wide";
                    case "long": return "long";
                    case "quick": return "quick";
                    case "leech": return "leech";
                    default: return "power";
                }
            switch (d.flag)
            {
                case "second_wind": return "heart";
                case "antidote": return "venom";
                case "treasure": case "looter": return "coin";
                case "bosshunter": return "skull";
                case "careful": return "hammer";
                case "keen_eye": return "eye";
            }
            var m = d.mods;
            if (m == null) return "sword";
            if (m.coinPct > 0) return "coin";
            if (m.xpPct > 0) return "book";
            if (m.discount > 0) return "percent";
            if (m.healPct > 0) return "heal";
            if (m.crit > 0 && m.meleePct == 0) return "crit";
            if (m.armor > 0) return "armor";
            if (m.hp > 0) return "heart";
            if (m.abilityPct > 0) return "nova";
            if (m.cdr > 0) return "quick";
            if (m.speed > 0 || m.dodge > 0) return "boot";
            if (m.stamina > 0 || m.staminaRegen > 0) return "bolt";
            if (m.magicDmg > 0 && m.meleeDmg == 0) return "star";
            if (m.arrowDmg > 0 && m.meleeDmg == 0) return "bow";
            if (m.crit > 0) return "crit";
            return "sword";
        }

        public static Sprite Make(string key)
        {
            if (_cache.TryGetValue(key, out var sp) && sp) return sp;
            if (!Glyphs.TryGetValue(key, out var g)) g = Glyphs["sword"];
            const int n = 7;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    string row = g[n - 1 - y];
                    px[y * n + x] = x < row.Length && row[x] == '#' ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "skill_" + key;
            _cache[key] = sp;
            return sp;
        }
    }
}
