using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Blood (2026-12-04): a hit sprays little square pixels that fly out in the blow's direction, fall to the
    /// ground and leave stains that stay on the floor of the map (up to <see cref="MaxStains"/>, the oldest fade away).
    /// Only creatures of flesh bleed: skeletons, liches and spirits don't, slimes bleed green.
    /// Everything lives under one object per map, so changing map cleans it up.</summary>
    public class Blood : MonoBehaviour
    {
        public const int MaxDrops = 160, MaxStains = 180;
        const float Px = 1f / CameraFollow.PPU;
        const int FlyOrder = 115, StainOrder = -12;     // drops over the fighters; stains over the ground, under props

        public static readonly Color Red = new Color(0.62f, 0.04f, 0.06f), Green = new Color(0.36f, 0.72f, 0.2f),
                                     Dark = new Color(0.42f, 0.02f, 0.05f), Ember = new Color(0.78f, 0.26f, 0.06f);

        class Drop
        {
            public Transform t; public SpriteRenderer sr;
            public Vector2 ground, vel; public float h, vh; public Color c; public bool live, stain;
        }
        class Stain { public SpriteRenderer sr; public float born, fade = -1f, radius; public Vector2 at; public Color c; }

        static Blood _i;
        static Sprite _pixel;
        static Sprite[] _splats;

        readonly List<Drop> _drops = new List<Drop>();
        readonly Queue<Stain> _stains = new Queue<Stain>();
        readonly List<Stain> _fading = new List<Stain>();

        static Blood I
        {
            get
            {
                if (_i) return _i;
                _i = new GameObject("Blood").AddComponent<Blood>();      // belongs to the map: gone on the next load
                return _i;
            }
        }

        // ------------------------------------------------------------------ who bleeds what
        /// <summary>The colour an enemy bleeds, or null if it doesn't bleed (bones, spirits, ice).</summary>
        public static Color? ColorOf(EnemyController e)
        {
            if (!e) return null;
            string id = CaveForms.Base(e.typeId) ?? "";
            if (JefeDB.Get(id) is JefeDB.Row j) return j.dry ? (Color?)null : j.id == "JefeReinaEscarabajo" ? Green : j.kind == EnemyKind.Demon ? Dark : Red;
            if (id == HeroSoul.TypeId) return null;                                                        // a spirit
            if (id.StartsWith("Skeleton") || id.StartsWith("Lich") || id == "DemonWraith" || id == "FrostColossus" ||
                id == "FlameSkull" || id == "LavaGolem") return null;                                  // bone, spirit, ice, rock
            if (id.StartsWith("Slime") || id == "BloodToxic") return Green;
            if (id == "BloodMagma" || id == "DemonAsh" || id == "FireSlug" || id == "LavaSlime") return Ember;
            if (id.StartsWith("Demon") || id == "Devil" || id.StartsWith("Imp")) return Dark;
            return Red;
        }

        /// <summary>The spray of one blow: more pixels for big, critical or heavy hits, a puddle on the killing one.</summary>
        public static void Hit(Vector2 body, Vector2 feet, DamageInfo d, Color c, float maxHp, bool killed)
        {
            if (d.dot || d.amount <= 0) return;
            float share = Mathf.Clamp01(d.amount / Mathf.Max(1f, maxHp));
            int n = 6 + Mathf.RoundToInt(share * 22f) + (d.crit ? 6 : 0) + (d.heavy ? 4 : 0);
            Vector2 dir = d.direction.sqrMagnitude > 0.01f ? d.direction.normalized : Random.insideUnitCircle.normalized;
            Spray(body, feet.y, dir, killed ? n + 14 : n, c);
            if (killed) { Splat(feet, c, 1.6f); for (int i = 0; i < 3; i++) Splat(feet + Random.insideUnitCircle * 0.35f, c, 1f); }
        }

        /// <summary>Throws <paramref name="count"/> pixels from <paramref name="from"/> mostly along <paramref name="dir"/>;
        /// they fall to the ground line <paramref name="groundY"/> (the victim's feet) and leave little stains.</summary>
        public static void Spray(Vector2 from, float groundY, Vector2 dir, int count, Color c)
        {
            var b = I;
            float height = Mathf.Max(0.1f, from.y - groundY);
            for (int k = 0; k < count; k++)
            {
                var d = b.Get();
                if (d == null) return;
                Vector2 v = (dir + Random.insideUnitCircle * 0.75f).normalized * Random.Range(1.2f, 4.2f);
                d.ground = new Vector2(from.x, groundY + Random.Range(-0.18f, 0.18f));
                d.vel = new Vector2(v.x, v.y * 0.55f);                          // top-down: "y" spread is depth, flatter
                d.h = height + Random.Range(-0.1f, 0.1f);
                d.vh = Random.Range(0.5f, 3.2f);
                d.c = Shade(c, Random.Range(0.8f, 1.15f));
                d.stain = Random.value < 0.55f;
                d.live = true;
                d.sr.color = d.c;
                d.sr.sortingOrder = FlyOrder;
                d.t.localScale = Vector3.one * (Random.value < 0.25f ? 2f : 1f);
                d.t.gameObject.SetActive(true);
                d.t.position = d.ground + Vector2.up * d.h;
            }
        }

        /// <summary>Leaves a stain on the floor (size 1 = a few pixels, 1.6 = a puddle).</summary>
        public static void Splat(Vector2 at, Color c, float size = 1f) => I.AddStain(at, c, size);

        /// <summary>Is there fresh blood under these feet? (2026-12-05: stepping in it leaves red footprints.)</summary>
        public static bool StainAt(Vector2 feet, out Color c)
        {
            c = Red;
            if (!_i) return false;
            foreach (var s in _i._stains)
            {
                if (!s.sr || s.radius < 0.12f) continue;                     // the tiny specks don't wet a boot
                float r = s.radius + 0.12f;
                if ((s.at - feet).sqrMagnitude < r * r) { c = s.c; return true; }
            }
            return false;
        }

        // ------------------------------------------------------------------ simulation
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            foreach (var d in _drops)
            {
                if (!d.live) continue;
                d.vh -= 14f * dt;
                d.h += d.vh * dt;
                d.ground += d.vel * dt;
                d.vel *= 1f - 1.5f * dt;
                if (d.h <= 0f)
                {
                    d.live = false;
                    d.t.gameObject.SetActive(false);
                    if (d.stain) AddStain(d.ground, d.c, Random.Range(0.25f, 0.6f));
                    continue;
                }
                d.t.position = new Vector3(Snap(d.ground.x), Snap(d.ground.y + d.h), 0f);
            }
            for (int i = _fading.Count - 1; i >= 0; i--)
            {
                var s = _fading[i];
                s.fade -= dt;
                if (!s.sr) { _fading.RemoveAt(i); continue; }
                var col = s.sr.color; col.a = Mathf.Clamp01(s.fade / 1.5f) * 0.9f; s.sr.color = col;
                if (s.fade <= 0f) { Destroy(s.sr.gameObject); _fading.RemoveAt(i); }
            }
        }

        static float Snap(float v) => Mathf.Round(v / Px) * Px;

        Drop Get()
        {
            foreach (var d in _drops) if (!d.live) return d;
            if (_drops.Count >= MaxDrops) return null;
            var go = new GameObject("drop");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            var nd = new Drop { t = go.transform, sr = sr };
            _drops.Add(nd);
            return nd;
        }

        void AddStain(Vector2 at, Color c, float size)
        {
            if (_stains.Count >= MaxStains)
            {
                var old = _stains.Dequeue();
                old.fade = 1.5f;
                _fading.Add(old);
            }
            var go = new GameObject("stain");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(Snap(at.x), Snap(at.y), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            var splats = Splats();
            int pick = size >= 1.4f ? Random.Range(splats.Length - 2, splats.Length)          // the big ones are puddles
                     : size >= 0.8f ? Random.Range(2, splats.Length - 2) : Random.Range(0, 3);
            sr.sprite = splats[pick];
            sr.flipX = Random.value < 0.5f; sr.flipY = Random.value < 0.5f;
            sr.sortingOrder = StainOrder;
            var col = Shade(c, Random.Range(0.6f, 0.8f)); col.a = 0.9f;                      // dries darker than it flies
            sr.color = col;
            _stains.Enqueue(new Stain { sr = sr, born = Time.time, at = at, c = c, radius = sr.sprite.rect.width / CameraFollow.PPU * 0.4f });
        }

        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        // ------------------------------------------------------------------ pixel art made in code
        static Sprite Pixel()
        {
            if (_pixel) return _pixel;
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            return _pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), CameraFollow.PPU);
        }

        /// <summary>Eight splat shapes, small to big: a blob of random overlapping circles plus a few loose specks.</summary>
        static Sprite[] Splats()
        {
            if (_splats != null) return _splats;
            var rnd = new System.Random(4242);
            int[] sizes = { 3, 4, 5, 6, 8, 9, 12, 14 };
            _splats = new Sprite[sizes.Length];
            for (int s = 0; s < sizes.Length; s++)
            {
                int n = sizes[s], W = n + 4;
                var tex = new Texture2D(W, W) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var px = new Color[W * W];
                float cx = W / 2f, cy = W / 2f;
                int blobs = 1 + n / 3;
                for (int b = 0; b < blobs; b++)
                {
                    float bx = cx + (float)(rnd.NextDouble() - 0.5) * n * 0.5f, by = cy + (float)(rnd.NextDouble() - 0.5) * n * 0.35f;
                    float r = n * (0.18f + (float)rnd.NextDouble() * 0.22f);
                    for (int y = 0; y < W; y++)
                        for (int x = 0; x < W; x++)
                        {
                            float dx = x + 0.5f - bx, dy = (y + 0.5f - by) * 1.4f;       // flattened: it lies on the floor
                            if (dx * dx + dy * dy <= r * r) px[y * W + x] = Color.white;
                        }
                }
                for (int k = 0; k < n / 2; k++)                                           // specks around it
                {
                    int x = rnd.Next(W), y = rnd.Next(W);
                    px[y * W + x] = new Color(1f, 1f, 1f, 0.85f);
                }
                tex.SetPixels(px); tex.Apply();
                _splats[s] = Sprite.Create(tex, new Rect(0, 0, W, W), new Vector2(0.5f, 0.5f), CameraFollow.PPU);
            }
            return _splats;
        }

        void OnDestroy() { if (_i == this) _i = null; }
    }
}
