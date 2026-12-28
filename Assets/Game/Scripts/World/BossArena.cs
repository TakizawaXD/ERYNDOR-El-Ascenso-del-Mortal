using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A boss's lair: when the fight starts with the player inside, a rune wall seals the circle, the boss theme plays
    /// and the objective appears. Beating the boss opens it again; dying or leaving it reset. While the player stands in it,
    /// the arena's own light and fog replace the region's (ZoneAtmosphere).
    /// The whole room (2026-11-30): in a cave the fight takes the boss's entire room, not the painted circle. The room is found
    /// from the map: the walkable ground around the boss is eroded so the narrow corridors fall away, the room core is
    /// flood-filled, grown back to the walls, and only the corridor mouths are sealed with runes. Out in the open (no walls
    /// near) a wide circle is used instead of the old tight one.</summary>
    public class BossArena : MonoBehaviour
    {
        static readonly List<BossArena> All = new List<BossArena>();

        public EnemyController boss;
        public Vector2 size = new Vector2(9.5f, 5.8f);            // ellipse half-axes (matches the painted floor)
        public string bossTitle = "", subtitle = "", objective = "";
        public Color tint = new Color(0.75f, 0.7f, 0.95f);       // multiply colour of the arena light
        public Color fogColor = new Color(0.6f, 0.4f, 0.9f, 0.25f);
        public Color glowColor = new Color(0.7f, 0.35f, 1f);
        public int theme;

        public bool Sealed { get; private set; }
        public bool Cleared { get; private set; }
        public static BossArena Inside { get; private set; }
        public static BossArena Fighting { get; private set; }

        EdgeCollider2D _wall;
        GameObject _wallFx;
        float _flare = 1f;

        // ---- the room around the boss (world cells)
        const int RoomRadius = 26;          // how far to look for the room's walls
        const int Erode = 2;                // corridors up to 2 * Erode wide are not part of the room
        const float OpenWiden = 1.7f;       // no walls around: the circle grows by this much
        bool _roomBuilt, _roomMode;
        HashSet<Vector2Int> _room, _core;
        readonly List<GameObject> _doors = new List<GameObject>();

        public static BossArena For(EnemyController e)
        {
            foreach (var a in All) if (a != null && a.boss == e) return a;
            return null;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable()
        {
            All.Remove(this);
            if (Inside == this) Inside = null;
            if (Fighting == this) { Fighting = null; Sfx.BossMusic(false); BossHud.Hide(); }
        }

        void Awake()
        {
            var seal = transform.Find("Seal");
            if (seal != null)
            {
                _wall = seal.GetComponent<EdgeCollider2D>();
                _wallFx = seal.gameObject;
                if (_wall) _wall.enabled = false;
                foreach (var r in seal.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;
            }
        }

        void Update()
        {
            if (!_roomBuilt) BuildRoom();
            var p = PlayerController.Current;
            bool inside = p != null && Contains(p.transform.position);
            if (inside) Inside = this; else if (Inside == this) Inside = null;

            if (!Cleared && (boss == null || !boss.gameObject.activeInHierarchy) && !Sealed) { Cleared = true; SetFlare(0.6f); }
            if (Cleared && !Sealed) return;

            if (!Sealed)
            {
                bool deep = p != null && Contains(p.transform.position, 1.2f);
                if (deep && boss != null && boss.Engaged && !boss.health.IsDead && !p.health.IsDead) Seal();
                return;
            }
            if (boss == null || boss.health.IsDead) { Victory(); return; }
            if (p == null || p.health.IsDead || !inside) Open();
        }

        void Seal()
        {
            Sealed = true; Fighting = this;
            if (_roomMode) SetDoors(true);
            else
            {
                if (_wall) _wall.enabled = true;
                if (_wallFx) foreach (var r in _wallFx.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = true;
            }
            MonsterVoices.Roar(boss.GetComponent<EnemyController>());
            Sfx.BossMusic(true);
            CameraFollow.Shake(0.3f, 0.12f);
            if (boss.GetComponent<SummonerBoss>() == null) UIRoot.TitleCard(bossTitle, subtitle);
            BossHud.Show(boss, objective);
            SetFlare(1.25f);
        }

        void Open()
        {
            Sealed = false;
            if (Fighting == this) Fighting = null;
            if (_wall) _wall.enabled = false;
            if (_wallFx) foreach (var r in _wallFx.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;
            SetDoors(false);
            Sfx.BossMusic(false);
            BossHud.Hide();
            SetFlare(1f);
        }

        void Victory()
        {
            Open();
            Cleared = true;
            Sfx.Play("boss_win");
            UIRoot.TitleCard("¡VICTORIA!", (bossTitle.Length > 0 ? bossTitle : "EL JEFE") + " HA CAÍDO");
            BossHud.Completed(objective);
            SetFlare(0.6f);
        }

        /// <summary>Phase change: braziers and runes blaze brighter.</summary>
        public void Flare(int phase) { SetFlare(1.25f + 0.15f * (phase - 1)); }

        void SetFlare(float k)
        {
            _flare = k;
            foreach (var g in GetComponentsInChildren<LightGlow>(true)) g.extra = k;
            foreach (var a in GetComponentsInChildren<ArenaProp>(true)) a.boost = Mathf.Min(1.6f, k);
        }

        public float FlareLevel => _flare;

        /// <summary>Is a point inside the arena: the boss's room (margin &gt; 0: away from its walls), or the ellipse shrunk by margin?</summary>
        public bool Contains(Vector2 world, float margin = 0f)
        {
            if (!_roomBuilt) BuildRoom();
            if (_roomMode)
            {
                var c = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
                return margin > 0f ? _core.Contains(c) : _room.Contains(c);
            }
            Vector2 d = world - (Vector2)transform.position;
            float rx = Mathf.Max(0.5f, size.x - margin), ry = Mathf.Max(0.5f, size.y - margin);
            return (d.x * d.x) / (rx * rx) + (d.y * d.y) / (ry * ry) < 1f;
        }
            // ================================================================ the room
        void BuildRoom()
        {
            _roomBuilt = true;
            var wi = WorldInfo.Current;
            if (wi == null) return;
            Vector2Int c0 = new Vector2Int(Mathf.FloorToInt(transform.position.x), Mathf.FloorToInt(transform.position.y));
            int n = RoomRadius * 2 + 1;
            var walk = new bool[n, n];
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                    walk[x, y] = wi.Walkable(new Vector2(c0.x - RoomRadius + x + 0.5f, c0.y - RoomRadius + y + 0.5f));

            // erode: a cell stays when its whole (2*Erode+1)^2 square is walkable -> the corridors disappear
            var core = new bool[n, n];
            for (int x = Erode; x < n - Erode; x++)
                for (int y = Erode; y < n - Erode; y++)
                {
                    bool ok = true;
                    for (int dx = -Erode; dx <= Erode && ok; dx++)
                        for (int dy = -Erode; dy <= Erode; dy++) if (!walk[x + dx, y + dy]) { ok = false; break; }
                    core[x, y] = ok;
                }

            // the core cell nearest to the boss, then flood the core from it
            Vector2Int start = new Vector2Int(-1, -1);
            for (int r = 0; r <= RoomRadius && start.x < 0; r++)
                for (int x = RoomRadius - r; x <= RoomRadius + r && start.x < 0; x++)
                    for (int y = RoomRadius - r; y <= RoomRadius + r; y++)
                        if (x >= 0 && y >= 0 && x < n && y < n && core[x, y]) { start = new Vector2Int(x, y); break; }
            if (start.x < 0) { Widen(); return; }

            var filled = new bool[n, n];
            var q = new Queue<Vector2Int>();
            q.Enqueue(start); filled[start.x, start.y] = true;
            bool touchesEdge = false;
            int count = 0;
            while (q.Count > 0)
            {
                var v = q.Dequeue(); count++;
                if (v.x <= Erode || v.y <= Erode || v.x >= n - 1 - Erode || v.y >= n - 1 - Erode) touchesEdge = true;
                foreach (var d in Dirs)
                {
                    var w = v + d;
                    if (w.x < 0 || w.y < 0 || w.x >= n || w.y >= n || filled[w.x, w.y] || !core[w.x, w.y]) continue;
                    filled[w.x, w.y] = true; q.Enqueue(w);
                }
            }
            // no walls close around the boss (open ground): a wide circle instead of the room
            if (touchesEdge || count < 12) { Widen(); return; }

            // grow the core back to the walls: the room is every walkable cell within Erode of it
            _core = new HashSet<Vector2Int>(); _room = new HashSet<Vector2Int>();
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                {
                    if (filled[x, y]) _core.Add(new Vector2Int(c0.x - RoomRadius + x, c0.y - RoomRadius + y));
                    if (!walk[x, y]) continue;
                    bool near = false;
                    for (int dx = -Erode; dx <= Erode && !near; dx++)
                        for (int dy = -Erode; dy <= Erode; dy++)
                        {
                            int ax = x + dx, ay = y + dy;
                            if (ax >= 0 && ay >= 0 && ax < n && ay < n && filled[ax, ay]) { near = true; break; }
                        }
                    if (near) _room.Add(new Vector2Int(c0.x - RoomRadius + x, c0.y - RoomRadius + y));
                }

            // the doors: walkable cells just outside the room (the corridor mouths) get a rune block
            var doors = new HashSet<Vector2Int>();
            foreach (var cell in _room)
                foreach (var d in Dirs)
                {
                    var o = cell + d;
                    if (_room.Contains(o) || doors.Contains(o)) continue;
                    if (wi.Walkable(new Vector2(o.x + 0.5f, o.y + 0.5f))) doors.Add(o);
                }
            _roomMode = true;
            var a = GameAssets.I;
            var frames = a != null ? a.hellPortal : null;
            foreach (var o in doors)
            {
                var go = new GameObject("RoomSeal");
                go.transform.SetParent(transform, true);
                go.transform.position = new Vector3(o.x + 0.5f, o.y + 0.5f, 0);
                var bc = go.AddComponent<BoxCollider2D>(); bc.size = Vector2.one;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = Mathf.RoundToInt(-(o.y + 0.5f) * 10) + 5;
                sr.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.85f);
                if (frames != null && frames.Length > 0)
                {
                    sr.sprite = frames[0];
                    go.transform.localScale = new Vector3(0.55f, 0.55f, 1);
                    var an = go.AddComponent<SpriteAnim>(); an.frames = frames; an.fps = 10; an.loop = true; an.destroyAtEnd = false;
                }
                go.SetActive(false);
                _doors.Add(go);
            }
        }

        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>Open ground: keep the old ellipse, but much wider (its rune wall is scaled with it).</summary>
        void Widen()
        {
            _roomMode = false;
            size *= OpenWiden;
            // spread the rune wall out (its pieces keep their size) and its collider with it
            if (_wallFx != null)
                foreach (Transform t in _wallFx.transform) t.localPosition = new Vector3(t.localPosition.x * OpenWiden, t.localPosition.y * OpenWiden, t.localPosition.z);
            if (_wall != null)
            {
                var pts = _wall.points;
                for (int i = 0; i < pts.Length; i++) pts[i] *= OpenWiden;
                _wall.points = pts;
            }
        }

        void SetDoors(bool on)
        {
            foreach (var d in _doors) if (d != null && d.activeSelf != on) d.SetActive(on);
            if (on && _doors.Count > 0) foreach (var d in _doors) if (d != null) Fx.Spawn(FxKind.Summon, d.transform.position, -1, 10f);
        }
    }
}
