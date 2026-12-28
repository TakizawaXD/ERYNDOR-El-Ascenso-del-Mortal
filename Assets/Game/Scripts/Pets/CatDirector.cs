using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Puts the cats in the world (v1.1.0), all at runtime so the scene does not change: two stray cats in every town
    /// you walk into (the same coat every time; a tamed one is gone for good), the pet shop of each town on a free spot near
    /// its centre, and your own cat next to you whenever the world is loaded.</summary>
    public class CatDirector : MonoBehaviour
    {
        const int StraysPerTown = 2;
        readonly Dictionary<string, StrayCat> _strays = new Dictionary<string, StrayCat>();
        readonly Dictionary<string, PetShop> _shops = new Dictionary<string, PetShop>();
        readonly HashSet<string> _noShop = new HashSet<string>();
        float _next;
        WorldInfo _world;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<CatDirector>() != null) return;
            var go = new GameObject("CatDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<CatDirector>();
        }

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.7f;
            var p = PlayerController.Current;
            var s = GameManager.State;
            var wi = WorldInfo.Current;
            if (p == null || s == null || LevelInfo.Current == null) return;
            if (wi != _world) { _world = wi; _strays.Clear(); _shops.Clear(); _noShop.Clear(); }   // a new scene: the old ones are gone
            Vector2 hero = p.transform.position;

            ExoticPet.Tend(p, s);
            // your cat
            if (s.activeCat >= s.cats.Count) s.activeCat = s.cats.Count - 1;
            if (s.activeCat >= 0 && PetCat.Current == null && !p.health.IsDead)
            {
                s.catWaits = false;
                PetCat.Spawn(s.activeCat, Free(hero + new Vector2(-0.9f, -0.3f), hero));
            }

            if (wi == null || !wi.IsWorld) return;
            var town = wi.TownAt(hero);
            if (town != null)
            {
                for (int i = 0; i < StraysPerTown; i++)
                {
                    string id = town.id + "_" + i;
                    if (s.Has(Cats.TamedFlag + id)) continue;
                    if (_strays.TryGetValue(id, out var c) && c != null) continue;
                    Vector2 at = Spot(town, hero, 3f, 1);
                    if (at == Vector2.zero) continue;
                    int coat = Mathf.Abs((town.id + i).GetHashCode()) % CatArt.Coats;
                    _strays[id] = StrayCat.Spawn(id, coat, at);
                }
                if (!_noShop.Contains(town.id) && (!_shops.TryGetValue(town.id, out var shop) || shop == null))
                {
                    Vector2 at = Spot(town, town.Center, 0f, 3, 14f);
                    if (at == Vector2.zero) _noShop.Add(town.id);
                    else _shops[town.id] = PetShop.Spawn(at);
                }
            }
            // strays you left far behind go back to their alleys
            var gone = new List<string>();
            foreach (var kv in _strays) if (kv.Value == null || Vector2.Distance(kv.Value.transform.position, hero) > 45f) gone.Add(kv.Key);
            foreach (var k in gone) { if (_strays[k] != null) Destroy(_strays[k].gameObject); _strays.Remove(k); }
        }

        static bool Road(char c) => c == '_' || c == 'p' || c == '=' || c == '#';

        /// <summary>A free walkable spot inside the town: off the roads, clear of buildings and props. size: cells across.</summary>
        Vector2 Spot(MapDB.PlaceDef town, Vector2 around, float minFromHero, int size, float radius = 9f)
        {
            var wi = WorldInfo.Current;
            var p = PlayerController.Current;
            var bounds = town.Bounds;
            int tries = size > 1 ? 160 : 30;
            for (int t = 0; t < tries; t++)
            {
                // a spiral outwards from the centre for the shop (stable place), random for the cats
                Vector2 at;
                if (size > 1) { float a = t * 2.4f, r = 1.5f + t * radius / tries; at = around + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
                else at = around + Random.insideUnitCircle * radius;
                at = new Vector2(Mathf.Floor(at.x) + 0.5f, Mathf.Floor(at.y) + 0.5f);
                if (!bounds.Contains(at)) continue;
                if (p != null && Vector2.Distance(at, p.transform.position) < minFromHero) continue;
                bool ok = true;
                for (int dy = 0; dy <= (size > 1 ? 2 : 0) && ok; dy++)
                    for (int dx = -size / 2 - (size > 1 ? 1 : 0); dx <= size / 2 + (size > 1 ? 1 : 0) && ok; dx++)
                    {
                        Vector2 c = at + new Vector2(dx, dy);
                        if (!wi.Walkable(c) || Road(Terrain(wi, c))) ok = false;
                    }
                if (!ok) continue;
                Vector2 box = size > 1 ? new Vector2(3.2f, 3f) : new Vector2(0.6f, 0.5f);
                if (Physics2D.OverlapBox(at + Vector2.up * (box.y * 0.5f - 0.2f), box, 0f) != null) continue;
                // the shop also keeps a clear step in front of it
                if (size > 1 && (!wi.Walkable(at + Vector2.down) || Physics2D.OverlapBox(at + Vector2.down * 1.1f, new Vector2(1.6f, 0.8f), 0f) != null)) continue;
                return at;
            }
            return Vector2.zero;
        }

        static char Terrain(WorldInfo wi, Vector2 w)
        {
            int x = Mathf.FloorToInt(w.x), row = wi.height - 1 - Mathf.FloorToInt(w.y);
            return wi.Cell(x, row);
        }

        static Vector2 Free(Vector2 want, Vector2 fallback)
        {
            var wi = WorldInfo.Current;
            if (wi == null || !wi.IsWorld || wi.Walkable(want)) return want;
            for (int i = 0; i < 8; i++)
            {
                Vector2 c = fallback + (Vector2)(Quaternion.Euler(0, 0, i * 45) * Vector2.right) * 0.9f;
                if (wi.Walkable(c)) return c;
            }
            return fallback;
        }
    }
}
