using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Wild plants (v2.0): each land grows its own and they change with the season. They appear around the hero (always
    /// the same ones in the same places) and E picks what they give: berries, apples, seeds, flowers, wood.</summary>
    public class WildPlants : MonoBehaviour
    {
        const int RX = 20, RY = 13;
        readonly Dictionary<Vector2Int, WildPlant> _live = new Dictionary<Vector2Int, WildPlant>();
        static readonly Dictionary<Vector2Int, float> Picked = new Dictionary<Vector2Int, float>();
        readonly List<Vector2Int> _gone = new List<Vector2Int>();
        Vector2Int _at = new Vector2Int(int.MinValue, 0);
        static readonly Collider2D[] Buf = new Collider2D[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<WildPlants>() == null) { var go = new GameObject("WildPlants"); DontDestroyOnLoad(go); go.AddComponent<WildPlants>(); } }

        static readonly (string art, string gives, int n)[] Fields = { ("bayas", "bayas", 2), ("frambuesa", "bayas", 3), ("girasol", "semilla", 1), ("amapola", "semilla", 1), ("lavanda", "flor_luna", 1), ("helecho", "hierba", 1), ("rosal", "bayas", 1) };
        static readonly (string art, string gives, int n)[] Desert = { ("cactus", "frasco_agua", 1), ("espino", "lena", 1), ("cactus", "bayas", 1) };
        static readonly (string art, string gives, int n)[] Dark = { ("seta_gigante", "seta_azul", 2), ("espino", "lena", 1), ("helecho", "raiz", 1) };
        static readonly (string art, string gives, int n)[] Cold = { ("escarcha", "cristal", 1), ("bayas", "bayas", 1), ("espino", "lena", 1) };
        static readonly (string art, string gives, int n)[] Burnt = { ("espino", "lena", 1), ("espino", "ceniza", 1) };

        static (string art, string gives, int n)[] For(char r)
        {
            if (Survival.ColdRegion(r)) return Cold;
            switch (r)
            {
                case 'f': case ')': case '8': case 'R': case '>': return Desert;
                case 'd': case 'h': case 'c': case '!': case '$': case '7': return Dark;
                case 'g': case '&': case '@': return Burnt;
            }
            return Fields;
        }

        static uint Hash(int x, int y) { uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663); h ^= h >> 13; h *= 0x5bd1e995; return h ^ (h >> 15); }

        void Update()
        {
            var p = PlayerController.Current; var wi = WorldInfo.Current;
            if (p == null || wi == null || !wi.IsWorld || GameManager.State == null || WorldInfo.PlayerUnderground || RealmCity.PlayerInside || Interior.Current != null) { if (_live.Count > 0) Clear(); return; }
            var c = new Vector2Int(Mathf.FloorToInt(p.transform.position.x), Mathf.FloorToInt(p.transform.position.y));
            if ((c - _at).sqrMagnitude < 4) return;
            _at = c; _gone.Clear();
            foreach (var kv in _live) if (kv.Value == null || Mathf.Abs(kv.Key.x - c.x) > RX + 3 || Mathf.Abs(kv.Key.y - c.y) > RY + 3) _gone.Add(kv.Key);
            foreach (var k in _gone) { if (_live[k] != null) Destroy(_live[k].gameObject); _live.Remove(k); }
            int cut = Seasons.Current == Season.Winter ? 5 : Seasons.Current == Season.Spring ? 16 : 11;      // per thousand cells
            for (int y = c.y - RY; y <= c.y + RY; y++)
                for (int x = c.x - RX; x <= c.x + RX; x++)
                {
                    uint h = Hash(x, y); if (h % 1000 >= cut) continue;
                    var k = new Vector2Int(x, y); if (_live.ContainsKey(k)) continue;
                    if (Picked.TryGetValue(k, out var when) && Homestead.Now - when < 1080f) continue;
                    Vector2 at = new Vector2(x + 0.5f, y + 0.3f);
                    if (!wi.Walkable(at) || Fishing.Water(at) || wi.TownAt(at) != null || CastleKeeps.Near(at) != null || BuildMode.AnyBuiltNear(at, 1.2f)) continue;
                    if (Physics2D.OverlapCircle(at + Vector2.up * 0.3f, 0.7f, ContactFilter2D.noFilter, Buf) > 0) continue;
                    var set = For(wi.RegionAt(at)); var d = set[(int)(h / 1000 % (uint)set.Length)];
                    if (set != Burnt && set != Desert && h / 7919 % 5 == 0) d = (Seasons.Herb, Seasons.Herb, 1);      // one in five is the herb of the season
                    _live[k] = Grow(k, at, d);
                }
        }

        WildPlant Grow(Vector2Int cell, Vector2 at, (string art, string gives, int n) d)
        {
            var go = new GameObject("Plant_" + d.art); go.transform.SetParent(transform, false); go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = HomeArt.One("planta_" + d.art); sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var w = go.AddComponent<WildPlant>(); w.gives = d.gives; w.n = d.n; w.cell = cell; w.promptHeight = 1.7f;
            return w;
        }

        public static void Pick(WildPlant w) => Picked[w.cell] = Homestead.Now;
        void Clear() { foreach (var v in _live.Values) if (v != null) Destroy(v.gameObject); _live.Clear(); _at = new Vector2Int(int.MinValue, 0); }
    }
}
