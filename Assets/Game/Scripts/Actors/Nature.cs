using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>How strong a creature is (2026-12-26). Lands have no level any more: the same creature is the same everywhere. It grows with the hero and
    /// never past him: a plain one keeps to about seven tenths of his level, the great beasts come close to it, a lord reaches it.
    /// Balance makes sure that neither its life nor its blow is more than he can deal with. It is never shown.</summary>
    public static class Nature
    {
        static readonly Dictionary<char, int> Lords = new Dictionary<char, int>
        {
            // the old world
            ['a'] = 1, ['i'] = 3, ['b'] = 6, ['c'] = 12, ['V'] = 15, ['j'] = 18, ['d'] = 22, ['f'] = 26, ['e'] = 30, ['h'] = 38, ['g'] = 45,
            // the Southern Lands
            ['P'] = 10, ['9'] = 14, ['0'] = 16, ['%'] = 18, ['^'] = 20, ['Y'] = 24, ['*'] = 24, ['M'] = 26, ['+'] = 28, ['S'] = 28, ['<'] = 30, [')'] = 32,
            ['7'] = 34, ['8'] = 36, ['T'] = 38, ['R'] = 40, ['5'] = 42, ['&'] = 44, ['@'] = 46, ['6'] = 50, ['!'] = 52, ['$'] = 56, ['>'] = 60,
            // under the ground: a little above the land over it
            ['u'] = 5, ['v'] = 7, ['w'] = 9, ['x'] = 12, ['q'] = 12, ['z'] = 22, ['B'] = 20, ['t'] = 24, ['W'] = 20, ['y'] = 30, ['r'] = 32, ['s'] = 36, ['A'] = 44,
            ['k'] = 28, ['l'] = 30, ['m'] = 34, ['n'] = 36,
            // the insides of the castles
            ['C'] = 8, ['D'] = 14, ['E'] = 20, ['F'] = 28, ['G'] = 36, ['H'] = 34, ['I'] = 50, ['J'] = 44, ['K'] = 18, ['L'] = 26,
            ['N'] = 30, ['Q'] = 44, ['U'] = 34, ['O'] = 65, ['X'] = 24, ['Z'] = 30, ['1'] = 42, ['2'] = 40, ['3'] = 32, ['4'] = 36,
        };

        /// <summary>The strength of the lord of a land.</summary>
        public static int Lord(char region) => Lords.TryGetValue(region, out var l) ? l : 1;

        /// <summary>A rat 1, a goblin 1, a minotaur 14, a lava golem 18, an obsidian beast 28, a flesh titan 40.</summary>
        static int Kind(int bornXp) => Mathf.Clamp(Mathf.RoundToInt(6.5f * Mathf.Sqrt(Mathf.Max(1, bornXp)) - 10f), 1, 60);

        public static int Of(EnemyController e)
        {
            int hero = Mathf.Max(1, GameManager.State != null ? GameManager.State.level : 1); if (e.isBoss) return hero;
            return Mathf.Clamp(Mathf.RoundToInt(hero * Mathf.Lerp(0.7f, 0.95f, Mathf.InverseLerp(1, 45, Kind(e.BornXp)))), 1, hero);
        }
    }
}
