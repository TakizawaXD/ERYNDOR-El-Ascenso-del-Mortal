using UnityEngine;

namespace WoodsGame
{
    /// <summary>Footprints (2026-12-05): the hero - and the enemies, townsfolk and animals walking near the camera - leave
    /// little prints on soft ground (sand, snow, mud, ash) that fade after a while, and after stepping in a blood stain
    /// the next steps are red, paler with each one, and stay longer. Each walker keeps its own <see cref="Walker"/> (which
    /// foot, how bloody its feet are). A fixed pool of tiny sprites under one object per map (gone on the next load).</summary>
    public class Footprints : MonoBehaviour
    {
        const int Max = 360;
        const int Order = -13;                            // over the ground, under the blood stains (-12) and the props
        const float Px = 1f / CameraFollow.PPU;
        const int BloodSteps = 12;                        // how many red prints one puddle gives

        class Print { public SpriteRenderer sr; public float life, total; public Color c; }

        static Footprints _i;
        static Sprite _vert, _horz;

        /// <summary>What one walker's feet remember: which foot is next, how many red steps are left, when the next print is due.</summary>
        public class Walker { public bool left; public int bloody; public Color bloodC; public float next; }

        readonly Print[] _prints = new Print[Max];
        int _next;
        static readonly Walker Hero = new Walker();
        static Camera _cam;

        static Footprints I
        {
            get
            {
                if (_i) return _i;
                _i = new GameObject("Footprints").AddComponent<Footprints>();
                return _i;
            }
        }

        /// <summary>One step of the hero: <paramref name="feet"/> where the foot lands, <paramref name="dir"/> where they walk.</summary>
        public static void Step(Vector2 feet, Vector2 dir) => I.DoStep(feet, dir, Hero, 1f);

        /// <summary>A step of anyone else, every <paramref name="interval"/> seconds while it moves (only near the camera).</summary>
        public static void Walk(Vector2 feet, Vector2 vel, Walker w, float interval, float width = 1f)
        {
            if (w == null || Time.time < w.next || vel.sqrMagnitude < 0.04f) return;
            w.next = Time.time + interval;
            if (!_cam) _cam = Camera.main;
            if (_cam && ((Vector2)_cam.transform.position - feet).sqrMagnitude > 16f * 16f) return;    // nobody would see it
            I.DoStep(feet, vel, w, width);
        }

        void DoStep(Vector2 feet, Vector2 dir, Walker w, float width)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            if (Blood.StainAt(feet, out var bc)) { w.bloody = BloodSteps; w.bloodC = bc; }

            Color c; float life;
            if (w.bloody > 0)
            {
                float k = w.bloody / (float)BloodSteps;                   // the boot dries a little with every step
                c = new Color(w.bloodC.r * 0.75f, w.bloodC.g * 0.75f, w.bloodC.b * 0.75f, 0.25f + 0.65f * k);
                life = 30f;
                w.bloody--;
            }
            else if (!Soft(Sfx.Surface(feet), out c, out life)) { w.left = !w.left; return; }

            w.left = !w.left;
            bool vertical = Mathf.Abs(dir.y) >= Mathf.Abs(dir.x);
            Vector2 side = vertical ? Vector2.right : Vector2.up;
            Vector2 at = feet + side * (w.left ? -1.5f : 1.5f) * width * Px;     // left and right foot apart
            Place(at, vertical, c, life);
        }

        /// <summary>Ground that keeps a print, with its colour and how long it lasts.</summary>
        static bool Soft(string surface, out Color c, out float life)
        {
            switch (surface)
            {
                case "sand": c = new Color(0.42f, 0.29f, 0.14f, 0.38f); life = 14f; return true;
                case "snow": c = new Color(0.42f, 0.52f, 0.74f, 0.5f); life = 22f; return true;
                case "mud":  c = new Color(0.14f, 0.09f, 0.04f, 0.5f); life = 16f; return true;
                case "ash":  c = new Color(0.07f, 0.05f, 0.05f, 0.45f); life = 12f; return true;
                case "dirt": c = new Color(0.24f, 0.16f, 0.08f, 0.22f); life = 8f; return true;
            }
            c = Color.clear; life = 0f; return false;
        }

        void Place(Vector2 at, bool vertical, Color c, float life)
        {
            var pr = _prints[_next];
            if (pr == null)
            {
                var go = new GameObject("print");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = Order;
                pr = _prints[_next] = new Print { sr = sr };
            }
            _next = (_next + 1) % Max;                                    // the oldest one is reused
            pr.sr.sprite = vertical ? Vert() : Horz();
            pr.sr.transform.position = new Vector3(Mathf.Round(at.x / Px) * Px, Mathf.Round(at.y / Px) * Px, 0f);
            pr.c = c; pr.sr.color = c;
            pr.life = pr.total = life;
            pr.sr.gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < Max; i++)
            {
                var pr = _prints[i];
                if (pr == null || pr.life <= 0f) continue;
                pr.life -= dt;
                if (pr.life <= 0f) { pr.sr.gameObject.SetActive(false); continue; }
                float fade = Mathf.Clamp01(pr.life / Mathf.Min(4f, pr.total * 0.4f));     // fades out over its last seconds
                var col = pr.c; col.a *= fade; pr.sr.color = col;
            }
        }

        // ------------------------------------------------------------------ the print, drawn in code
        static Sprite Vert() => _vert ? _vert : _vert = Make(new[] { "##", "#+", "  ", "##" });
        static Sprite Horz() => _horz ? _horz : _horz = Make(new[] { "## #", "#+ #" });

        static Sprite Make(string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[h - 1 - y][x];
                    tex.SetPixel(x, y, ch == '#' ? Color.white : ch == '+' ? new Color(1, 1, 1, 0.7f) : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), CameraFollow.PPU);
        }

        void OnDestroy() { if (_i == this) _i = null; }
    }
}
