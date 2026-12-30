using UnityEngine;

namespace WoodsGame
{
    /// <summary>Region grid of the open world: names the area the player is in and marks it discovered.</summary>
    public class WorldInfo : MonoBehaviour
    {
        public static WorldInfo Current { get; private set; }

        [Tooltip("one string per tile row, top row first; each char is a region id")]
        public string[] regionRows;
        [Tooltip("\"id NAME\" entries")]
        public string[] regionNames;
        [Tooltip("terrain letters per row (same layout as regionRows) - used to find walkable spawn points")]
        public string[] terrainRows;
        public int width = 240, height = 160;
        public const string SolidTerrain = "wOcCLk";        // 2026-12-07: the swamp (s) is no longer a wall: the hero wades through it (ShoreWade)

        // ---------------------------------------------------------------- the shallows (2026-12-07)
        /// <summary>Water you can wade into: lakes, the sea and the poisoned pools (s).</summary>
        public const string WadeWater = "wOs";
        /// <summary>A shallow cell: lake or sea water right by firm ground, where the water goes on at least three cells
        /// further out (so a narrow river or a moat is never crossed on foot: both its banks fail the test). The hero
        /// wades here with the water at his knees (ShoreWade); the collision leaves these cells open.</summary>
        public static bool ShoreCell(System.Func<int, int, char> T, int x, int row)
        {
            if (WadeWater.IndexOf(T(x, row)) < 0) return false;
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dy = k == 2 ? 1 : k == 3 ? -1 : 0;
                if (SolidTerrain.IndexOf(T(x - dx, row - dy)) >= 0) continue;          // no firm ground on that side
                bool open = true;
                for (int s = 1; s <= 3 && open; s++) if (WadeWater.IndexOf(T(x + dx * s, row + dy * s)) < 0) open = false;
                if (open) return true;
            }
            return false;
        }

        /// <summary>Is this world point in the shallows (water the hero stands in)?</summary>
        public bool InShallows(Vector2 world)
        {
            char c = Cell(Mathf.FloorToInt(world.x), height - 1 - Mathf.FloorToInt(world.y)); return c != '\0' && WadeWater.IndexOf(c) >= 0;
        }
        /// <summary>The ground letter of a cell of the joined map (row 0 = north edge of the old world), the kingdoms' lands beyond its edges included ('\0' = nothing).</summary>
        public char Cell(int x, int row) => terrainRows == null ? '\0' : row >= 0 && row < terrainRows.Length && x >= 0 && x < terrainRows[row].Length ? terrainRows[row][x] : RealmLand.Terrain(x, row);
        public Sprite mapSprite;
        [Tooltip("map (scene) id from MapDB: World, City_Valle, City_Ciudadela, City_Puerto, Zone_MonteCeniza")]
        public string mapId = "World";
        public string kind = "world";              // world | city | zone
        [Tooltip("show a title card when you walk into another region (the overworld); towns show their own name on arrival")]
        public bool announceRegions = true;
        public bool IsWorld => kind == "world";
        [Tooltip("the overworld part of the one map (cells); the underground lies to its right")]
        public int surfaceWidth = 240, surfaceHeight = 160;
        /// <summary>Rows of the Southern Lands added below the world at runtime (SouthLands, 2026-12-07).</summary>
        [System.NonSerialized] public int southRows;
        /// <summary>The whole surface the world map shows: the old world and the lands below it.</summary>
        public Rect PaintedArea => new Rect(0, height - surfaceHeight - southRows, surfaceWidth, surfaceHeight + southRows);
        /// <summary>...and the lands of the kingdoms, west and north of it.</summary>
        public Rect MapArea { get { var r = PaintedArea; return RealmLand.On ? Rect.MinMaxRect(-RealmLand.West, r.yMin, r.xMax, r.yMax + RealmLand.North) : r; } }

        /// <summary>Cave of the underground at this point (null on the surface).</summary>
        public MapDB.PlaceDef CaveAt(Vector2 pos) => pos.x >= surfaceWidth ? MapDB.PlaceAt(pos, "cave") : null;
        /// <summary>Town (or Monte Ceniza, kind "zone") at this point.</summary>
        public MapDB.PlaceDef TownAt(Vector2 pos) => pos.x < surfaceWidth ? MapDB.PlaceAt(pos, "town") : null;
        public bool Underground(Vector2 pos) => pos.x >= surfaceWidth;

        /// <summary>The player stands in a cave right now (caves behave like big interiors: dark, no weather, own map).</summary>
        public static MapDB.PlaceDef PlayerCave
        {
            get
            {
                var wi = Current; var p = PlayerController.Current;
                return wi != null && p != null ? wi.CaveAt(p.transform.position) : null;
            }
        }
        public static bool PlayerUnderground
        {
            get { var wi = Current; var p = PlayerController.Current; return wi != null && p != null && wi.Underground(p.transform.position) && !RealmCity.Contains(p.transform.position); }
        }

        /// <summary>What the camera may show around this point: the surface, or only the cave you are in.</summary>
        public Rect ViewBounds(Vector2 pos)
        {
            if (pos.x >= RealmCity.X0 - 1 && RealmCity.Contains(pos)) return RealmCity.ViewOf(pos); int west = RealmLand.On ? RealmLand.West : 0, north = RealmLand.On ? RealmLand.North : 0;
            if (VoidDimension.Contains(pos)) return VoidDimension.Bounds;
            if (HellDimension.Contains(pos)) return HellDimension.ViewRect(pos);       // Hell: its open map, or one of its dungeons
            var cave = CaveAt(pos);
            if (cave != null) { var b = cave.Bounds; return new Rect(b.xMin - 1, b.yMin - 1, b.width + 2, b.height + 2); }
            if (southRows > 0 && LandBridge.Near(pos)) return Rect.MinMaxRect(-west, height - surfaceHeight - southRows, surfaceWidth, height + north);                     // on the land bridge: both lands at once
            if (southRows > 0 && pos.y < height - surfaceHeight) return new Rect(-west, height - surfaceHeight - southRows, surfaceWidth + west, southRows);   // the Southern Lands
            return new Rect(-west, height - surfaceHeight, surfaceWidth + west, surfaceHeight + north);
        }

        char _current = '\0';
        float _next;

        void Awake()
        {
            Current = this;
            // the Poison Swamp and the Sunken Mire (2026-12-07) are carved into the one big map when it loads
            if (IsWorld && mapId == "World") { var clock = System.Diagnostics.Stopwatch.StartNew(); long last = 0; void Took(string n) { Debug.Log($"[Carga] {n}: {clock.ElapsedMilliseconds - last} ms"); last = clock.ElapsedMilliseconds; } PoisonSwamp.Apply(this); SunkenCave.Apply(this); Took("pantano"); SouthLands.Apply(this); Took("tierras del sur"); LandBridge.Apply(this); Took("puente"); RealmLand.Apply(this); Took("reinos"); SunkenCave.Settle(this); CaveSites.Apply(this); Trails.Apply(this); Took("cuevas"); StairsFix.Schedule(); CastleKeeps.Schedule(); Plateaus.Schedule(this); EgyptZone.Schedule(this); }
            if (IsWorld) StartCoroutine(PlaceBoards());
        }
        void OnDestroy() { if (Current == this) Current = null; }

        System.Collections.IEnumerator PlaceBoards() { yield return new WaitForSeconds(0.6f); JobBoard.PlaceAll(this); yield return null; Doctor.PlaceAll(this); yield return null; HellRift.PlaceEarth(this); }

        public char RegionAt(Vector2 world)
        {
            if (world.x >= RealmCity.X0 - 1 && RealmCity.Contains(world)) return RealmCity.RegionOf(world);
            int x = Mathf.FloorToInt(world.x), row = height - 1 - Mathf.FloorToInt(world.y);
            if (regionRows == null || row < 0 || row >= regionRows.Length || x < 0 || x >= regionRows[row].Length) return RealmLand.Region(x, row);
            return regionRows[row][x];
        }

        /// <summary>Open ground (not water, cliff, lava, wall). Out of the map = false.</summary>
        public bool Walkable(Vector2 world)
        {
            int x = Mathf.FloorToInt(world.x), row = height - 1 - Mathf.FloorToInt(world.y); char c = Cell(x, row);
            return c != '\0' && SolidTerrain.IndexOf(c) < 0 && !(c == 'p' && RealmLand.InCity(x, row));                  // the streets of the capitals are no wilderness: RealmCity.Walkable
        }

        public string NameOf(char id)
        {
            if (regionNames != null)
                foreach (var n in regionNames) if (n.Length > 2 && n[0] == id) return n.Substring(2);
            return "";
        }

        void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.3f;
            var p = PlayerController.Current;
            if (p == null || Interior.Current != null || RealmCity.PlayerInside) return;
            char r = RegionAt(p.transform.position);
            if (r == '\0' || r == _current) return;
            bool first = _current == '\0';
            _current = r;
            bool isNew = GameManager.State.Set("region_" + r);
            if (announceRegions && (!first || isNew)) UIRoot.TitleCard(NameOf(r), "");      // the name alone, without the zone level (2026-12-26)
            else if (!announceRegions && isNew) UIRoot.Toast("NUEVA REGIÓN DESCUBIERTA: " + NameOf(r), 2.4f);
            if (isNew) { Quests.Refresh(); if (!first) Sfx.Jingle("discover"); }
        }
    }
}
