using UnityEngine;

namespace WoodsGame
{
    /// <summary>A pool of bubbling poison (2026-12-07), in the Poison Swamp and the Sunken Mire. Step in it and you are
    /// poisoned (Poison: one point a second, it never kills on its own); the enemies that wander through it are poisoned
    /// too, except the creatures of the swamp (slimes, toxic blood), which live in it. It glows green in the dark.</summary>
    public class ToxicPool : MonoBehaviour
    {
        static Sprite[][] _frames;
        SpriteRenderer _sr;
        Sprite[] _anim;
        float _t, _nextHero, _nextFoes, _rx = 0.85f, _ry = 0.42f;

        public static ToxicPool Make(Transform parent, Vector2 at, float size, int seed, bool alwaysGlow)
        {
            Build();
            var go = new GameObject("ToxicPool");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = new Vector3(size, size, 1f);
            var p = go.AddComponent<ToxicPool>();
            p._sr = go.AddComponent<SpriteRenderer>();
            p._anim = _frames[Mathf.Abs(seed) % _frames.Length];
            p._sr.sprite = p._anim[0];
            p._sr.sortingOrder = -90;
            p._rx *= size; p._ry *= size;
            p._t = (seed & 7) * 0.37f;
            LightGlow.Attach(go.transform, Vector2.zero, 1.6f * size, new Color(0.45f, 1f, 0.25f), 0.5f, alwaysGlow);
            return p;
        }

        /// <summary>Two shapes, three frames each (the bubbles rise and pop in different places).</summary>
        static void Build()
        {
            if (_frames != null) return;
            _frames = new Sprite[2][];
            for (int v = 0; v < 2; v++)
            {
                _frames[v] = new Sprite[3];
                for (int f = 0; f < 3; f++) _frames[v][f] = Frame(v, f);
            }
        }

        static Sprite Frame(int v, int f)
        {
            const int W = 28, H = 15;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            var rim = new Color32(34, 62, 22, 255); var deep = new Color32(64, 150, 30, 235); var body = new Color32(98, 200, 44, 235);
            var lite = new Color32(170, 250, 90, 255); var foam = new Color32(220, 255, 170, 255);
            float cx = W / 2f - 0.5f, cy = H / 2f - 0.5f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float wob = v == 0 ? Mathf.Sin(x * 0.7f) * 0.06f : Mathf.Sin(x * 0.45f + 1f) * 0.09f + Mathf.Cos(y * 0.9f) * 0.05f;
                    float d = Mathf.Pow((x - cx) / (W / 2f), 2) + Mathf.Pow((y - cy) / (H / 2f), 2) + wob;
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (d < 1f) c = d > 0.78f ? rim : d > 0.5f ? body : deep;
                    if (d < 0.5f && y > cy + 1 && x < cx && ((x + y) & 3) == 0) c = body;
                    px[y * W + x] = c;
                }
            // bubbles: a different set each frame
            int[,] spots = { { 8, 6 }, { 18, 8 }, { 13, 4 }, { 21, 5 }, { 6, 8 }, { 15, 9 } };
            for (int i = 0; i < spots.GetLength(0); i++)
            {
                if ((i + f + v) % 3 != 0) continue;
                int bx = spots[i, 0], by = spots[i, 1];
                bool pop = (i + f) % 2 == 0;
                Set(px, W, H, bx, by, pop ? foam : lite);
                Set(px, W, H, bx + 1, by, lite); Set(px, W, H, bx, by + 1, lite);
                if (pop) { Set(px, W, H, bx - 1, by, lite); Set(px, W, H, bx, by - 1, lite); }
            }
            // a shine along the top edge
            for (int x = 9; x < 19; x++) Set(px, W, H, x, H - 3, (x & 1) == 0 ? lite : body);
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        }

        static void Set(Color32[] px, int w, int h, int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || px[y * w + x].a == 0) return;
            px[y * w + x] = c;
        }

        void OnEnable() => PerfCuller.Register(this);

        bool Inside(Vector2 at)
        {
            Vector2 d = at - (Vector2)transform.position;
            return (d.x / _rx) * (d.x / _rx) + (d.y / _ry) * (d.y / _ry) < 1f;
        }

        void Update()
        {
            if (GameManager.Paused) return;
            _t += Time.deltaTime * 3f;
            _sr.sprite = _anim[(int)_t % _anim.Length];

            var p = PlayerController.Current;
            if (p != null && p.health != null && !p.health.IsDead && Time.time >= _nextHero && Inside(p.transform.position))
            {
                _nextHero = Time.time + 1f;
                Poison.Apply(p.health, 4f, 1);
                Sfx.PlayAt("hit_venom", transform.position, 0.3f);
            }
            if (Time.time >= _nextFoes)
            {
                _nextFoes = Time.time + 0.6f;
                foreach (var e in EnemyController.Active)
                {
                    if (e == null || e.health == null || e.health.IsDead) continue;
                    if (!Inside(e.transform.position) || LivesInPoison(e)) continue;
                    Poison.Apply(e.health, 5f, 2);
                }
            }
        }

        /// <summary>The swamp's own creatures are not hurt by it.</summary>
        public static bool LivesInPoison(EnemyController e)
        {
            string n = e.gameObject.name;
            return n.Contains("Toxic") || n.Contains("Slime") || n.Contains("VERMIS");
        }
    }
}
