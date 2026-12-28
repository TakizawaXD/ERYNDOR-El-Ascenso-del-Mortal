using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Wading in the shallows (2026-12-07): by the shore of a lake or the sea the hero walks into the water
    /// (WorldInfo.ShoreCell leaves one band of cells open). There the water reaches his knees: a mask hides his legs
    /// below the waterline, rings ripple around him, each step splashes, and he goes a little slower.</summary>
    [RequireComponent(typeof(PlayerController))]
    public class ShoreWade : MonoBehaviour
    {
        public const float Knee = 0.32f, Slow = 0.72f;
        public static bool In { get; private set; }
        /// <summary>What the hero is standing in: 0 nothing, 1 water, 2 poison, 3 snow.</summary>
        public static int Medium { get; private set; }
        // per medium: how deep (the waterline over his feet), how slow, the step sound
        static readonly float[] Depth = { 0f, Knee, 0.28f, 0.2f };
        static readonly float[] SlowOf = { 1f, Slow, 0.66f, 0.86f };
        static readonly string[] StepSfx = { "", "wade", "wade", "step_snow" };
        float _nextSting;

        PlayerController _p;
        SpriteMask _mask;
        SpriteRenderer _ring;
        static Sprite[][] _frames;
        static Sprite _maskSprite;
        readonly List<SpriteRenderer> _body = new List<SpriteRenderer>();
        float _nextCheck, _nextStep, _frameT;
        Vector2 _lastPos;

        void Start()
        {
            _p = GetComponent<PlayerController>();
            MakeArt();
            var m = new GameObject("KneeMask");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = new Vector3(0, Knee, 0);
            _mask = m.AddComponent<SpriteMask>(); _mask.sprite = _maskSprite; _mask.enabled = false;
            var r = new GameObject("KneeWater");
            r.transform.SetParent(transform, false);
            r.transform.localPosition = new Vector3(0, Knee - 0.06f, 0);
            _ring = r.AddComponent<SpriteRenderer>(); _ring.sprite = _frames[1][0]; _ring.enabled = false;
            _ring.spriteSortPoint = SpriteSortPoint.Pivot;
            _lastPos = transform.position;
        }

        void OnDisable() { if (In) Set(false); }

        void Update()
        {
            if (_p == null) return;
            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + 0.08f;
                var wi = WorldInfo.Current;
                int m = wi != null && Interior.Current == null && !_p.health.IsDead ? MediumAt(wi, transform.position) : 0;
                if (m != Medium)
                {
                    Medium = m;
                    Set(m != 0);
                    if (m == 1 || m == 2) { Sfx.Play("splash", 0.5f); Ripple(); }
                    else if (m == 3) Sfx.Play("step_snow", 0.6f);
                }
            }
            if (!In) return;
            // the poison bites through the boots (the swamp's own bog does this itself)
            if (Medium == 2 && Time.time >= _nextSting && PlayerController.WadeSwamp >= 1f && "V$d".IndexOf(WorldInfo.Current.RegionAt(transform.position)) >= 0)
            {
                _nextSting = Time.time + 0.9f;
                Poison.Apply(_p.health, 4f, Mathf.Max(1, Mathf.RoundToInt(_p.health.maxHP * 0.025f)));
            }
            // the rings: faster while moving
            Vector2 pos = transform.position;
            float moved = (pos - _lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
            _lastPos = pos;
            _frameT += Time.deltaTime * (moved > 0.3f ? 10f : 4f);
            var fr = _frames[Medium];
            _ring.sprite = fr[(int)_frameT % fr.Length];
            if (moved > 0.3f && Time.time >= _nextStep)
            {
                _nextStep = Time.time + (Medium == 3 ? 0.3f : 0.34f);
                Sfx.Play(StepSfx[Medium], Medium == 3 ? 0.55f : 0.45f);
                Ripple();
            }
        }

        void Set(bool on)
        {
            In = on;
            PlayerController.WadeShore = on ? SlowOf[Medium] : 1f;
            _mask.enabled = on; _ring.enabled = on;
            if (on)
            {
                _mask.transform.localPosition = new Vector3(0, Depth[Medium], 0);
                _ring.transform.localPosition = new Vector3(0, Depth[Medium] - 0.06f, 0);
            }
            if (on)
            {
                _body.Clear();
                foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == _ring || !IsBody(sr)) continue;
                    _body.Add(sr);
                }
            }
            foreach (var sr in _body)
            {
                if (!sr) continue;
                sr.maskInteraction = on ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
                if (sr.name.ToLowerInvariant().Contains("shadow")) sr.enabled = !on;
            }
            if (!on) _body.Clear();
            // the shadow under the hero is drowned too
            foreach (Transform t in transform)
                if (t.name.ToLowerInvariant().Contains("shadow") && t.TryGetComponent<SpriteRenderer>(out var sh)) sh.enabled = !on;
        }

        /// <summary>Only the hero's body and gear sink: not his light, aura, shadow or effects (masking the light cut a
        /// square out of the night around him).</summary>
        bool IsBody(SpriteRenderer sr)
        {
            string n = sr.name.ToLowerInvariant();
            if (n.Contains("shadow") || n.Contains("glow") || n.Contains("light") || n.Contains("aura") || n.Contains("fx") || n.Contains("ring")
                || n.Contains("trail") || n.Contains("ghost") || n.Contains("halo") || n.Contains("water")) return false;
            if (sr.GetComponentInParent<LightGlow>() != null) return false;
            var b = sr.bounds.size;
            return b.x <= 3.2f && b.y <= 3.2f;                     // big soft sprites (lights, auras) are never the body
        }

        void Ripple() => Fx.Spawn(Medium == 3 ? FxKind.Dust : FxKind.Sparkle, (Vector2)transform.position + new Vector2(Random.Range(-0.3f, 0.3f), Depth[Medium]));

        /// <summary>What the ground at this point is: shallows of water (1), of poison (2), deep snow (3), or firm (0).</summary>
        public static int MediumAt(WorldInfo wi, Vector2 pos)
        {
            int x = Mathf.FloorToInt(pos.x), row = wi.height - 1 - Mathf.FloorToInt(pos.y);
            char t = wi.Cell(x, row); if (t == '\0' || SeaVoyage.On) return 0;                 // on the deck of a ship nobody wades
            if ((t == 'w' || t == 'O' || t == 's') && LiveGround.At(pos, LiveGround.Kind.Ice) != null) return 0;      // frozen over: you walk on it (and slip)
            if (t == 'w' || t == 'O') return 1;
            if (t == 's' || t == PoisonSwamp.Bog) return 2;
            if (t == 'n') return 3;
            // the snowfields of the north (e), the fjords (5) and the glacier (6): off the roads, bridges and rock
            if ("e56".IndexOf(wi.RegionAt(pos)) >= 0 && "pP#=HDcCdFkaL".IndexOf(t) < 0 && WorldInfo.SolidTerrain.IndexOf(t) < 0) return 3;
            return 0;
        }

        /// <summary>The mask (a tall block whose bottom edge is the waterline) and four frames of rings on the water.</summary>
        static void MakeArt()
        {
            if (_frames != null) return;
            var mt = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var white = new Color32[16]; for (int i = 0; i < 16; i++) white[i] = new Color32(255, 255, 255, 255);
            mt.SetPixels32(white); mt.Apply();
            _maskSprite = Sprite.Create(mt, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 4f / 3f);   // 3 x 3 units, bottom at the pivot
            const int W = 28, H = 10;
            _frames = new Sprite[4][];
            _frames[0] = _frames[1] = Rings(W, H, new Color32(70, 150, 200, 150), new Color32(225, 240, 245, 230), new Color32(40, 100, 150, 120), false);
            _frames[2] = Rings(W, H, new Color32(92, 150, 40, 170), new Color32(190, 235, 90, 230), new Color32(50, 90, 30, 150), false);
            _frames[3] = Rings(W, H, new Color32(236, 242, 252, 235), new Color32(255, 255, 255, 255), new Color32(196, 210, 232, 230), true);
        }

        /// <summary>Four frames of the stuff around the legs: rings of foam on water and poison, a heaped drift on snow.</summary>
        static Sprite[] Rings(int W, int H, Color32 water, Color32 foam, Color32 deep, bool snow)
        {
            var frames = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[W * H];
                float cx = (W - 1) / 2f, cy = (H - 1) / 2f;
                float rx = 7.5f + f * 1.4f, ry = 2.2f + f * 0.45f;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x - cx) / rx, dy = (y - cy) / ry, d = dx * dx + dy * dy;
                        float inner = ((x - cx) / 6f) * ((x - cx) / 6f) + ((y - cy) / 2f) * ((y - cy) / 2f);
                        Color32 c = new Color32(0, 0, 0, 0);
                        if (snow)
                        {
                            // a lumpy drift around the boots that crumbles a little each frame
                            float lump = 1f + 0.25f * Mathf.Sin(x * 1.7f + f * 0.9f);
                            if (inner <= lump) c = y < cy ? deep : water;
                            if (inner <= lump && y >= cy + 1 && ((x * 3 + f) % 4) == 0) c = foam;
                            if (d > 0.9f && d <= 1.0f && ((x + y + f) % 3 == 0)) c = foam;          // flying flakes
                        }
                        else
                        {
                            if (inner <= 1f) c = (y < cy) ? deep : water;               // the water around the legs
                            if (d > 0.78f && d <= 1.05f && ((x + f) % 5 != 0)) c = foam; // the ring
                        }
                        px[y * W + x] = c;
                    }
                tex.SetPixels32(px); tex.Apply();
                frames[f] = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
            }
            return frames;
        }
    }
}
