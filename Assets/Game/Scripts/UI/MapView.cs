using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>A window onto the world for the map screen and the minimap (2026-12-05).
    /// Far away it shows the painted map (world_map.png); close up it is built from the game's own pictures: the ground
    /// chunks the world is made of and, over them, its houses, towers, trees and rocks, exactly as they stand in the game.
    /// Caves have no painted map, so their map is always the real thing. Undiscovered regions stay under the fog.
    /// The window is given a centre (world units) and a scale (canvas pixels per world unit); markers are placed in world
    /// units too, between BeginMarkers and EndMarkers.</summary>
    public class MapView
    {
        public RectTransform Root { get; }
        public Vector2 Size { get; private set; }
        public Vector2 Center { get; private set; }
        public float Ppu { get; private set; } = 1f;

        readonly RectTransform _content;
        readonly RawImage _painted, _fog;
        readonly RectTransform _groundRoot, _decorRoot, _markerRoot, _clip, _clipInner;
        readonly List<Image> _ground = new List<Image>(), _decor = new List<Image>(), _marks = new List<Image>();
        int _markN; readonly Image _back; static readonly Color Unknown = new Color32(0x0e, 0x0b, 0x16, 0xff), Ocean = new Color32(28, 72, 108, 0xff);
        /// <summary>Beyond the painted map: open sea around the Earth, darkness anywhere else.</summary>
        public void Sea(bool on) => _back.color = on ? Ocean : Unknown;

        public MapView(Transform parent, string name, Vector2 size)
        {
            Root = UIRoot.Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var bg = Root.gameObject.AddComponent<Image>(); _back = bg; bg.color = Unknown;   // the unknown
            bg.raycastTarget = false;                                       // the map screen turns it on for its clicks
            Root.gameObject.AddComponent<RectMask2D>();
            Size = size;
            _content = UIRoot.Rect(Root, "Content", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // the pictures sit inside a clip: in a cave only the cave shows, never the next cave's ground (2026-12-07)
            _clip = UIRoot.Rect(_content, "Clip", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1e6f, 1e6f));
            _clip.gameObject.AddComponent<RectMask2D>();
            _clipInner = UIRoot.Rect(_clip, "In", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _painted = NewRaw(_clipInner, "Painted");
            _groundRoot = UIRoot.Rect(_clipInner, "Ground", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _decorRoot = UIRoot.Rect(_clipInner, "Decor", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _fog = NewRaw(_content, "Fog");
            _markerRoot = UIRoot.Rect(_content, "Markers", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        static RawImage NewRaw(Transform p, string name)
        {
            var r = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            r.transform.SetParent(p, false);
            r.raycastTarget = false;
            r.rectTransform.anchorMin = r.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            r.gameObject.SetActive(false);
            return r;
        }

        public void SetSize(Vector2 size) { Size = size; Root.sizeDelta = size; }

        /// <summary>Where a world point lands in the window (canvas pixels from its centre).</summary>
        public Vector2 ToView(Vector2 world) => (world - Center) * Ppu;
        public Vector2 ToWorld(Vector2 view) => Center + view / Ppu;
        public Rect WorldView => new Rect(Center - Size / (2f * Ppu), Size / Ppu);

        // Panning moves the content; the pictures are only laid out again when the scale changes or the window has
        // drifted far from where they were laid out (NeedsLayout / Layout).
        Vector2 _anchor; float _anchorPpu = -1;

        public void Look(Vector2 center, float ppu)
        {
            Center = center; Ppu = Mathf.Max(0.05f, ppu);
            _content.anchoredPosition = _anchorPpu > 0 ? (_anchor - Center) * Ppu : Vector2.zero;
        }

        public bool NeedsLayout => Mathf.Abs(Ppu - _anchorPpu) > 0.0001f || ((Center - _anchor) * Ppu).magnitude > Mathf.Min(Size.x, Size.y) * 0.3f;

        /// <summary>Starts a new layout of the layers around the current centre (call Painted / Fog / Ground / Decor after it).</summary>
        public void Layout()
        {
            _anchor = Center; _anchorPpu = Ppu;
            _content.anchoredPosition = Vector2.zero;
        }

        Vector2 Local(Vector2 world) => (world - _anchor) * Ppu;
        /// <summary>The world area the layers must cover: the window plus a band for panning.</summary>
        Rect LayoutView => Grow(WorldView, Mathf.Min(Size.x, Size.y) * 0.35f / Ppu + 1f);

        // ------------------------------------------------------------------ layers
        /// <summary>Only this world area shows its pictures (null: everything). Call after Layout.</summary>
        public void Clip(Rect? world)
        {
            if (world.HasValue) Place(_clip, world.Value);
            else { _clip.sizeDelta = new Vector2(1e6f, 1e6f); _clip.anchoredPosition = Vector2.zero; }
            _clipInner.anchoredPosition = -_clip.anchoredPosition;
        }

        public void Painted(Texture tex, Rect world)
        {
            bool on = tex != null;
            _painted.gameObject.SetActive(on);
            if (!on) return;
            _painted.texture = tex;
            Place(_painted.rectTransform, world);
        }

        public void Fog(Texture tex, Rect world)
        {
            bool on = tex != null;
            _fog.gameObject.SetActive(on);
            if (!on) return;
            _fog.texture = tex;
            Place(_fog.rectTransform, world);
        }

        /// <summary>More painted pieces over the map: the lands of the kingdoms (null: none).</summary>
        public void Patches(IEnumerable<(Texture2D tex, Rect rect)> list)
        {
            int n = 0; if (list != null) foreach (var (tex, rect) in list) { if (!rect.Overlaps(LayoutView)) continue; if (n == _patches.Count) { var r = NewRaw(_clipInner, "Patch"); r.transform.SetSiblingIndex(_groundRoot.GetSiblingIndex() + 1); _patches.Add(r); } var im = _patches[n++]; im.gameObject.SetActive(true); im.texture = tex; Place(im.rectTransform, rect); }
            for (int i = n; i < _patches.Count; i++) _patches[i].gameObject.SetActive(false);
        }
        readonly List<RawImage> _patches = new List<RawImage>();

        void Place(RectTransform rt, Rect world)
        {
            rt.sizeDelta = world.size * Ppu;
            rt.anchoredPosition = Local(world.center);
        }

        /// <summary>The ground of the game under the window (off: hidden).</summary>
        public void Ground(bool on)
        {
            int n = 0;
            if (on)
            {
                var view = LayoutView; SceneryStore.Want(view);
                foreach (var c in WorldPictures.Ground)
                {
                    if (!c.rect.Overlaps(view)) continue;
                    var img = Take(_ground, _groundRoot, n++);
                    img.sprite = c.sprite; img.color = Color.white;
                    img.rectTransform.sizeDelta = c.rect.size * Ppu;
                    img.rectTransform.anchoredPosition = Local(c.rect.center);
                }
            }
            for (int i = n; i < _ground.Count; i++) _ground[i].gameObject.SetActive(false);
        }

        /// <summary>The houses, towers, trees, rocks... of the game under the window, drawn back to front.</summary>
        public void Decor(bool on, int max = 700)
        {
            int n = 0;
            if (on)
            {
                var list = WorldPictures.DecorIn(LayoutView, max);
                foreach (var d in list)
                {
                    var img = Take(_decor, _decorRoot, n++);
                    img.sprite = d.sprite; img.color = d.color;
                    var rt = img.rectTransform;
                    rt.sizeDelta = d.size * Ppu;
                    rt.anchoredPosition = Local(d.center);
                    rt.localScale = new Vector3(d.flipX ? -1 : 1, d.flipY ? -1 : 1, 1);
                    img.transform.SetSiblingIndex(n - 1);
                }
            }
            for (int i = n; i < _decor.Count; i++) _decor[i].gameObject.SetActive(false);
        }

        static Rect Grow(Rect r, float m) => new Rect(r.xMin - m, r.yMin - m, r.width + 2 * m, r.height + 2 * m);

        static Image Take(List<Image> pool, Transform root, int i)
        {
            if (i < pool.Count) { pool[i].gameObject.SetActive(true); return pool[i]; }
            var img = UIRoot.Img(root, null, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.preserveAspect = false;
            pool.Add(img);
            return img;
        }

        // ------------------------------------------------------------------ markers
        public void BeginMarkers() { _markN = 0; }

        /// <summary>A symbol at a world point (size in canvas pixels). Returns null when it is outside the window.</summary>
        public Image Mark(Vector2 world, Sprite s, Color c, float size, float angle = 0f, bool clampToEdge = false)
        {
            Vector2 v = ToView(world);
            Vector2 half = Size / 2f - Vector2.one * (size / 2f);
            bool outside = Mathf.Abs(v.x) > half.x + size || Mathf.Abs(v.y) > half.y + size;
            if (outside && !clampToEdge) return null;
            if (outside) v = new Vector2(Mathf.Clamp(v.x, -half.x, half.x), Mathf.Clamp(v.y, -half.y, half.y));
            var img = Take(_marks, _markerRoot, _markN++);
            img.sprite = s; img.color = c;
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            v -= _content.anchoredPosition;                                   // window -> content
            rt.anchoredPosition = new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));
            rt.localEulerAngles = new Vector3(0, 0, angle);
            rt.localScale = Vector3.one;
            img.transform.SetAsLastSibling();
            return img;
        }

        public void EndMarkers() { for (int i = _markN; i < _marks.Count; i++) _marks[i].gameObject.SetActive(false); }
    }

    /// <summary>The pictures the world is drawn with, gathered once per loaded map for the map screen: the ground chunks
    /// (sprites of the "Ground" object) and the bigger static sprites standing on it (buildings, trees, rocks, ruins),
    /// bucketed in a coarse grid. Nothing that moves (actors, pickups) and no lighting overlays.</summary>
    public static class WorldPictures
    {
        public struct Chunk { public Sprite sprite; public Rect rect; }
        public struct Piece { public Sprite sprite; public Vector2 center, size; public bool flipX, flipY; public Color color; public float sortY; public int order; }

        const float Cell = 16f;
        static UnityEngine.SceneManagement.Scene _scene; static bool _have;
        static readonly List<Chunk> _ground = new List<Chunk>();
        static readonly Dictionary<long, List<Piece>> _decor = new Dictionary<long, List<Piece>>();
        static readonly List<Piece> _tmp = new List<Piece>();

        public static List<Chunk> Ground { get { Ensure(); return _ground; } }

        /// <summary>Ground streamed in at runtime (the Southern Lands): shown on the map while it is loaded.</summary>
        public static void AddGround(Sprite s, Rect r) { Ensure(); _ground.Add(new Chunk { sprite = s, rect = r }); }
        public static void RemoveGround(Sprite s) { Ensure(); _ground.RemoveAll(c => c.sprite == s); }

        static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        static void Ensure()
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (_have && sc == _scene) return;
            _scene = sc; _have = true;
            _ground.Clear(); _decor.Clear();
            var groundRoot = GameObject.Find("Ground");
            if (groundRoot != null)
                foreach (var sr in groundRoot.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.sprite == null) continue;
                    var b = LocalRect(sr);
                    _ground.Add(new Chunk { sprite = sr.sprite, rect = b });
                }
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sr.sprite == null || sr.sortingOrder <= -60 || sr.sortingOrder >= DayNightLighting.OverlayOrder - 20) continue;
                if (groundRoot != null && sr.transform.IsChildOf(groundRoot.transform) || SceneryStore.Owns(sr.transform)) continue;
                var r = LocalRect(sr);
                if (r.width > 16f || r.height > 16f) continue;                 // overlays, backdrops
                if (r.width < 0.9f && r.height < 1.2f) continue;              // grass tufts, flowers, pebbles
                var mat = sr.sharedMaterial;
                if (mat != null && (mat.name.Contains("Additive") || mat.name.Contains("Multiply"))) continue;
                if (sr.GetComponentInParent<Rigidbody2D>() != null || sr.GetComponentInParent<Actor>() != null || sr.GetComponentInParent<Villager>() != null
                    || sr.GetComponentInParent<Pickup>() != null || sr.GetComponentInParent<Corpse>() != null || sr.GetComponentInParent<Projectile>() != null) continue;
                if (sr.color.a < 0.5f) continue;
                var piece = new Piece { sprite = sr.sprite, center = r.center, size = r.size, flipX = sr.flipX, flipY = sr.flipY,
                                        color = sr.color, sortY = sr.transform.position.y, order = sr.sortingOrder };
                var k = Key(Mathf.FloorToInt(r.center.x / Cell), Mathf.FloorToInt(r.center.y / Cell));
                if (!_decor.TryGetValue(k, out var l)) _decor[k] = l = new List<Piece>();
                l.Add(piece);
            }
            if (!SceneryStore.I) return;                                    // the scenery that only exists near the hero (SceneryStore)
            foreach (var (look, at, scale, flip, tint) in SceneryStore.I.Pieces())
            {
                if (!look || !look.sprite || look.sortingOrder <= -60 || tint.a < 128) continue; var b = look.sprite.bounds; Vector2 size = new Vector2(b.size.x * scale.x, b.size.y * scale.y); if (size.x < 0.9f && size.y < 1.2f) continue;
                var mid = at + new Vector2(b.center.x * scale.x * (flip ? -1 : 1), b.center.y * scale.y); var k = Key(Mathf.FloorToInt(mid.x / Cell), Mathf.FloorToInt(mid.y / Cell)); if (!_decor.TryGetValue(k, out var l)) _decor[k] = l = new List<Piece>();
                l.Add(new Piece { sprite = look.sprite, center = mid, size = size, flipX = flip, color = tint, sortY = at.y, order = look.sortingOrder });
            }
        }

        /// <summary>World rectangle of a sprite as it is drawn (pivot, scale and flips included).</summary>
        static Rect LocalRect(SpriteRenderer sr)
        {
            var b = sr.sprite.bounds;
            var s = sr.transform.lossyScale;
            Vector2 c = b.center; c.x *= s.x * (sr.flipX ? -1 : 1); c.y *= s.y * (sr.flipY ? -1 : 1);
            Vector2 size = new Vector2(Mathf.Abs(b.size.x * s.x), Mathf.Abs(b.size.y * s.y));
            Vector2 center = (Vector2)sr.transform.position + c;
            return new Rect(center - size / 2f, size);
        }

        /// <summary>The pieces in a world rectangle, back to front (higher on the map first, then by sorting order).</summary>
        public static List<Piece> DecorIn(Rect r, int max)
        {
            Ensure();
            _tmp.Clear();
            int x0 = Mathf.FloorToInt(r.xMin / Cell) - 1, x1 = Mathf.FloorToInt(r.xMax / Cell) + 1;
            int y0 = Mathf.FloorToInt(r.yMin / Cell) - 1, y1 = Mathf.FloorToInt(r.yMax / Cell) + 1;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    if (_decor.TryGetValue(Key(x, y), out var l))
                        foreach (var p in l)
                            if (r.Contains(p.center)) _tmp.Add(p);
            // things laid flat on the ground (negative order) first, by order; everything standing, from the top of the map down
            _tmp.Sort((a, b) =>
            {
                int ba = Mathf.Min(0, a.order), bb = Mathf.Min(0, b.order);
                return ba != bb ? ba.CompareTo(bb) : b.sortY.CompareTo(a.sortY);
            });
            if (_tmp.Count > max) _tmp.RemoveRange(0, _tmp.Count - max);      // too many: the ones in front stay
            return _tmp;
        }

        /// <summary>Forget the pictures (a new building was placed, the map changed...).</summary>
        public static void Invalidate() { _have = false; }
    }
}
