using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The world without its weight (2026-12-28). The map held 66,000 objects and every one was created on entering, wherever the hero
    /// was: the window froze and Windows said "no responde". When the game is built (Editor/SceneSlimmer) the trees, tufts, flowers and glints
    /// become a table -which model, where- and the painted ground a list of names; here only what lies around the camera exists. In the editor,
    /// where the scene is not slimmed, this component is simply not there.</summary>
    [DefaultExecutionOrder(-9000)]
    public class SceneryStore : MonoBehaviour
    {
        public GameObject[] models; public Transform[] parents; public byte[] modelParent;      // one asleep object of each kind, and the group it hung from
        public Vector2[] at, scale; public ushort[] model; public Color32[] tint; public bool[] flip;
        public string[] groundName; public Vector2[] groundAt; public int[] groundOrder; public Rect[] groundRect; public Transform groundRoot;

        public static SceneryStore I { get; private set; }
        public int Awake_ => _live.Count; public int Total => at.Length; public int GroundAwake { get { int n = 0; foreach (var g in _ground) if (g != null && g.sr) n++; return n; } }

        const float Cell = 16f, Wake = 12f, Doze = 26f; const int PerFrame = 24;              // beyond the edge of the screen
        readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>(); readonly Dictionary<int, GameObject> _live = new Dictionary<int, GameObject>(); readonly List<int> _gone = new List<int>();
        bool[] _dead; float _next; Vector2 _last = new Vector2(1e6f, 0); int[] _parts;
        static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        void Awake()
        {
            I = this; _dead = new bool[at.Length]; _ground = new Tile[groundName.Length]; _parts = new int[models.Length];
            for (int i = 0; i < models.Length; i++) _parts[i] = models[i].GetComponents<Component>().Length;
            for (int i = 0; i < at.Length; i++) { long k = Key(Mathf.FloorToInt(at[i].x / Cell), Mathf.FloorToInt(at[i].y / Cell)); if (!_cells.TryGetValue(k, out var l)) _cells[k] = l = new List<int>(); l.Add(i); }
        }
        void OnDestroy() { if (I == this) I = null; foreach (var t in _ground) if (t != null && t.pic) { if (t.pic.texture) Destroy(t.pic.texture); Destroy(t.pic); } }

        /// <summary>What stands where something else is built goes for good. Glints (light on the water) only when asked for.</summary>
        public static int Clear(Func<Vector2, bool> where, bool glints = false)
        {
            var s = I; if (!s) return 0; int n = 0;
            for (int i = 0; i < s.at.Length; i++)
            {
                if (s._dead[i] || !glints && s.parents[s.modelParent[s.model[i]]].name == "WaterGlints" || !where(s.at[i])) continue;
                s._dead[i] = true; n++; if (s._live.TryGetValue(i, out var g)) { if (g) { g.SetActive(false); Destroy(g); } s._live.Remove(i); }
            }
            return n;
        }

        /// <summary>Every piece still standing, for the map screen.</summary>
        public IEnumerable<(SpriteRenderer look, Vector2 at, Vector2 scale, bool flip, Color32 tint)> Pieces()
        {
            var sr = new SpriteRenderer[models.Length]; for (int i = 0; i < sr.Length; i++) sr[i] = models[i].GetComponent<SpriteRenderer>();
            for (int i = 0; i < at.Length; i++) if (!_dead[i]) yield return (sr[model[i]], at[i], scale[i], flip[i], tint[i]);
        }

        static Rect View() { var c = Camera.main; if (!c) return new Rect(0, 0, 0, 0); float h = c.orthographic ? c.orthographicSize : 6f, w = h * c.aspect; Vector2 p = c.transform.position; return new Rect(p.x - w, p.y - h, w * 2, h * 2); }
        static bool In(Rect r, float m, Vector2 p) => p.x > r.xMin - m && p.x < r.xMax + m && p.y > r.yMin - m && p.y < r.yMax + m;

        void LateUpdate()
        {
            if (Time.unscaledTime < _next && ((Vector2)(Camera.main ? Camera.main.transform.position : default) - _last).sqrMagnitude < 16f) return; Tick();
        }

        /// <summary>Brings what is near and puts away what is far. After a jump (a gate, a boat) all of it at once, so nobody sees it grow.</summary>
        public void Tick()
        {
            if (!Camera.main) return; var v = View(); bool jump = (v.center - _last).sqrMagnitude > 400f; _last = v.center; _next = Time.unscaledTime + 0.1f; int budget = jump ? int.MaxValue : PerFrame;
            int x0 = Mathf.FloorToInt((v.xMin - Wake) / Cell), x1 = Mathf.FloorToInt((v.xMax + Wake) / Cell), y0 = Mathf.FloorToInt((v.yMin - Wake) / Cell), y1 = Mathf.FloorToInt((v.yMax + Wake) / Cell);
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++)
                    if (_cells.TryGetValue(Key(x, y), out var l)) foreach (int i in l)
                        {
                            if (_dead[i] || _live.ContainsKey(i) || !In(v, Wake, at[i])) continue; if (budget <= 0 && !In(v, 4f, at[i])) { _next = 0; continue; } budget--; _live[i] = Raise(i);
                        }
            _gone.Clear(); foreach (var kv in _live) { if (!kv.Value) { _dead[kv.Key] = true; _gone.Add(kv.Key); } else if (!In(v, Doze, at[kv.Key]) && Untouched(kv.Key, kv.Value)) { _raised.Remove(kv.Value); Destroy(kv.Value); _gone.Add(kv.Key); } }
            foreach (int i in _gone) _live.Remove(i); Ground(v, jump);
        }

        GameObject Raise(int i)
        {
            int m = model[i]; var g = Instantiate(models[m], at[i], Quaternion.identity, parents[modelParent[m]]); g.name = models[m].name; g.transform.localScale = new Vector3(scale[i].x, scale[i].y, 1);
            var sr = g.GetComponent<SpriteRenderer>(); sr.color = tint[i]; sr.flipX = flip[i]; g.SetActive(true); _raised.Add(g); return g;
        }
        /// <summary>A felled tree, one on fire or one somebody hid stays until it is itself again.</summary>
        bool Untouched(int i, GameObject g) => g.activeSelf && g.GetComponents<Component>().Length == _parts[model[i]] && !(g.TryGetComponent<Choppable>(out var c) && c.Touched) && !(g.TryGetComponent<Breakable>(out var b) && b.Broken);
        /// <summary>One of the pieces it raised (the map screen draws them from the table).</summary>
        public static bool Owns(Transform t) => I && t.parent && System.Array.IndexOf(I.parents, t.parent) >= 0 && I._raised.Contains(t.gameObject);
        readonly HashSet<GameObject> _raised = new HashSet<GameObject>();

        // ------------------------------------------------------------ the painted ground
        class Tile { public ResourceRequest wait; public Task<Baked> job; public SpriteRenderer sr; public Sprite pic; public float used; }
        struct Baked { public int w, h; public float ppu; public Vector2 pivot; public byte[] px; }
        /// <summary>Unpacks a picture of the ground (SceneSlimmer.PackGround); runs on another thread, the game does not wait for it.</summary>
        static Baked Unpack(byte[] f)
        {
            using var m = new MemoryStream(f); using var r = new BinaryReader(m); var b = new Baked { w = r.ReadInt32(), h = r.ReadInt32(), ppu = r.ReadSingle(), pivot = new Vector2(r.ReadSingle(), r.ReadSingle()) }; b.px = new byte[b.w * b.h * 4];
            using var z = new DeflateStream(m, CompressionMode.Decompress); int at = 0, n; while (at < b.px.Length && (n = z.Read(b.px, at, b.px.Length - at)) > 0) at += n; return b;
        }
        Tile[] _ground; Rect _want; float _wantUntil;
        /// <summary>The map screen looks at this part of the world: its ground is brought too, a few pictures at a time.</summary>
        public static void Want(Rect r) { if (I) { I._want = r; I._wantUntil = Time.unscaledTime + 1.5f; } }

        void Ground(Rect v, bool jump)
        {
            var near = new Rect(v.xMin - 14, v.yMin - 14, v.width + 28, v.height + 28); var far = new Rect(v.xMin - 30, v.yMin - 30, v.width + 60, v.height + 60); bool map = Time.unscaledTime < _wantUntil; int asked = 0, laid = 0;
            foreach (var t in _ground) if (t != null && (t.wait != null || t.job != null)) asked++;
            for (int i = 0; i < _ground.Length; i++)
            {
                var r = groundRect[i]; var t = _ground[i]; bool seen = r.Overlaps(v), need = seen || r.Overlaps(near) || map && r.Overlaps(_want);
                if (t == null)
                {
                    if (!need || !seen && asked >= 4) continue; _ground[i] = t = new Tile();
                    if (seen) { var f = Resources.Load<TextAsset>("Suelo/" + groundName[i]); if (f) { Lay(i, t, Unpack(f.bytes)); Resources.UnloadAsset(f); } } else { t.wait = Resources.LoadAsync<TextAsset>("Suelo/" + groundName[i]); asked++; }
                }
                else if (t.wait != null && (seen || t.wait.isDone)) { var f = t.wait.asset as TextAsset; t.wait = null; if (f) { var bytes = f.bytes; Resources.UnloadAsset(f); t.job = Task.Run(() => Unpack(bytes)); } }
                if (t.job != null && (seen || t.job.IsCompleted) && (seen || laid++ == 0)) { var b = t.job.Result; t.job = null; Lay(i, t, b); }       // one a frame, unless it is already on screen
                if (need) { t.used = Time.unscaledTime; continue; }
                if (t.sr == null || r.Overlaps(far) || Time.unscaledTime - t.used < 4f) continue;
                WorldPictures.RemoveGround(t.pic); Destroy(t.sr.gameObject); if (t.pic) { Destroy(t.pic.texture); Destroy(t.pic); } _ground[i] = null;
            }
        }
        void Lay(int i, Tile t, Baked a)
        {
            var tex = new Texture2D(a.w, a.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = groundName[i] }; tex.LoadRawTextureData(a.px); tex.Apply(false, true);
            t.pic = Sprite.Create(tex, new Rect(0, 0, a.w, a.h), a.pivot, a.ppu, 0, SpriteMeshType.FullRect); t.pic.name = groundName[i]; var g = new GameObject("ground"); g.transform.SetParent(groundRoot, false); g.transform.position = groundAt[i]; t.sr = g.AddComponent<SpriteRenderer>();
            t.sr.sprite = t.pic; t.sr.sortingOrder = groundOrder[i]; if (WaterFx.Ground) t.sr.sharedMaterial = WaterFx.Ground; WorldPictures.AddGround(t.pic, groundRect[i]);
        }
    }
}
