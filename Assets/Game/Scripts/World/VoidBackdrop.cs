using UnityEngine;

namespace WoodsGame
{
    /// <summary>The void around castles, caves and houses (2026-12-07). Those places float outside the world map, and around
    /// their walls the camera showed its plain sea-blue background. Now a living abyss fills it, themed by the place: a
    /// dark gradient, two layers of fog drifting at different depths, and motes in the air - embers rising in the Ash
    /// Fortress, snow in the ice crypts, bubbles in the Drowned Fortress, spores among the roots, dust in the caves, a warm
    /// dusk around the houses. It follows the camera and draws behind everything; on the open map it is hidden.</summary>
    public class VoidBackdrop : MonoBehaviour
    {
        enum Motes { Dust, Embers, Snow, Bubbles, Spores, Sparks }

        struct Theme
        {
            public Color top, bottom, fog;
            public Motes motes;
            public Color mote;
            public float fogSpeed;
        }

        const int Count = 56;
        const float FogTile = 16f;

        Camera _cam;
        Transform _root;
        SpriteRenderer _base, _glow, _fogA, _fogB;
        SpriteRenderer[] _dots;
        Vector2[] _pos, _vel;
        float[] _phase, _life;
        char _themeKey = '\0';
        Theme _theme;
        float _alpha;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<VoidBackdrop>() != null) return;
            var go = new GameObject("VoidBackdrop");
            DontDestroyOnLoad(go);
            go.AddComponent<VoidBackdrop>().Build();
        }

        void Build()
        {
            _root = new GameObject("Backdrop").transform;
            _root.SetParent(transform, false);
            _base = Layer("base", Solid(), -321, SpriteDrawMode.Simple);
            _glow = Layer("glow", Gradient(), -320, SpriteDrawMode.Simple);
            _glow.flipY = true;                                    // brighter below: the glow of the deep
            var fog = Fog();
            _fogA = Layer("fogA", fog, -319, SpriteDrawMode.Tiled);
            _fogB = Layer("fogB", fog, -318, SpriteDrawMode.Tiled);
            _fogB.flipX = true; _fogB.flipY = true;
            var dot = Dot();
            _dots = new SpriteRenderer[Count]; _pos = new Vector2[Count]; _vel = new Vector2[Count]; _phase = new float[Count]; _life = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                _dots[i] = Layer("mote", dot, -317, SpriteDrawMode.Simple);
                _life[i] = -1f;
            }
            _root.gameObject.SetActive(false);
        }

        SpriteRenderer Layer(string name, Sprite s, int order, SpriteDrawMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order; sr.drawMode = mode;
            return sr;
        }

        static Sprite Gradient()
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(Color.black, Color.white, y / 63f));
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 64f);    // 1/64 x 1 unit: scaled to the view
        }

        /// <summary>A soft, seamless cloud texture (tiles every 16 units).</summary>
        static Sprite Fog()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = 0f, amp = 0.55f; int f = 2;
                    for (int o = 0; o < 4; o++, amp *= 0.5f, f *= 2) v += amp * Tile(x / (float)n, y / (float)n, f, o * 17.3f);
                    float a = Mathf.Clamp01((v - 0.42f) * 2.2f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / FogTile, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Perlin noise that wraps every 1 (f cells across).</summary>
        static float Tile(float u, float v, int f, float seed)
        {
            float x = u * f, y = v * f;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float a = Mathf.PerlinNoise((x0 % f) + seed, (y0 % f) + seed), b = Mathf.PerlinNoise(((x0 + 1) % f) + seed, (y0 % f) + seed);
            float c = Mathf.PerlinNoise((x0 % f) + seed, ((y0 + 1) % f) + seed), d = Mathf.PerlinNoise(((x0 + 1) % f) + seed, ((y0 + 1) % f) + seed);
            float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        static Sprite Solid()
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false); tex.SetPixel(0, 0, Color.white); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        static Sprite Dot()
        {
            var tex = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) tex.SetPixel(x, y, (x == 1 || y == 1) ? Color.white : new Color(1, 1, 1, 0.35f));
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), 16f);
        }

        // ---------------------------------------------------------------- themes
        static Theme For(char key)
        {
            Color C(float r, float g, float b) => new Color(r, g, b);
            switch (key)
            {
                case 'I': return new Theme { top = C(0.08f, 0.02f, 0.02f), bottom = C(0.32f, 0.08f, 0.03f), fog = new Color(0.55f, 0.18f, 0.08f, 0.35f), motes = Motes.Embers, mote = C(1f, 0.55f, 0.2f), fogSpeed = 0.5f };   // Fortaleza de Ceniza
                case 'G': case 'r': case 'y': return new Theme { top = C(0.02f, 0.05f, 0.1f), bottom = C(0.1f, 0.2f, 0.3f), fog = new Color(0.6f, 0.8f, 0.95f, 0.28f), motes = Motes.Snow, mote = C(0.9f, 0.96f, 1f), fogSpeed = 0.7f };   // ice crypts
                case 'L': return new Theme { top = C(0.0f, 0.04f, 0.08f), bottom = C(0.02f, 0.18f, 0.24f), fog = new Color(0.2f, 0.55f, 0.6f, 0.3f), motes = Motes.Bubbles, mote = C(0.6f, 0.9f, 1f), fogSpeed = 0.3f };    // los Ahogados
                case 'D': return new Theme { top = C(0.02f, 0.05f, 0.02f), bottom = C(0.08f, 0.18f, 0.06f), fog = new Color(0.3f, 0.5f, 0.2f, 0.28f), motes = Motes.Spores, mote = C(0.6f, 1f, 0.4f), fogSpeed = 0.35f };   // Raíces
                case 'F': case 'J': return new Theme { top = C(0.03f, 0.01f, 0.07f), bottom = C(0.16f, 0.06f, 0.26f), fog = new Color(0.45f, 0.25f, 0.7f, 0.3f), motes = Motes.Sparks, mote = C(0.8f, 0.55f, 1f), fogSpeed = 0.45f };   // noche eterna, torre del brujo
                case 'K': return new Theme { top = C(0.06f, 0.0f, 0.02f), bottom = C(0.26f, 0.03f, 0.07f), fog = new Color(0.6f, 0.1f, 0.15f, 0.3f), motes = Motes.Embers, mote = C(1f, 0.3f, 0.35f), fogSpeed = 0.4f };   // castillo maldito
                case 'H': return new Theme { top = C(0.07f, 0.05f, 0.02f), bottom = C(0.3f, 0.22f, 0.1f), fog = new Color(0.8f, 0.6f, 0.3f, 0.3f), motes = Motes.Dust, mote = C(1f, 0.85f, 0.55f), fogSpeed = 0.9f };     // las Arenas
                case 'E': return new Theme { top = C(0.01f, 0.05f, 0.05f), bottom = C(0.05f, 0.2f, 0.18f), fog = new Color(0.3f, 0.7f, 0.6f, 0.28f), motes = Motes.Sparks, mote = C(0.5f, 1f, 0.85f), fogSpeed = 0.4f };  // Primordiales
                case 'h': return new Theme { top = C(0.06f, 0.03f, 0.01f), bottom = C(0.2f, 0.11f, 0.05f), fog = new Color(0.9f, 0.6f, 0.3f, 0.12f), motes = Motes.Dust, mote = C(1f, 0.8f, 0.5f), fogSpeed = 0.15f };     // a house
                case 'C': return new Theme { top = C(0.03f, 0.03f, 0.05f), bottom = C(0.14f, 0.14f, 0.18f), fog = new Color(0.5f, 0.5f, 0.6f, 0.28f), motes = Motes.Dust, mote = C(0.85f, 0.85f, 0.95f), fogSpeed = 0.4f };  // Rocagrís
                default:  return new Theme { top = C(0.02f, 0.02f, 0.03f), bottom = C(0.11f, 0.09f, 0.12f), fog = new Color(0.45f, 0.4f, 0.5f, 0.22f), motes = Motes.Dust, mote = C(0.8f, 0.75f, 0.85f), fogSpeed = 0.3f };   // caves
            }
        }

        // ---------------------------------------------------------------- per frame
        void LateUpdate()
        {
            if (_root == null) return;
            if (_cam == null) _cam = Camera.main;
            var wi = WorldInfo.Current;
            bool on = _cam != null && wi != null && (Interior.Current != null || wi.Underground(_cam.transform.position) && !RealmCity.Contains(_cam.transform.position));
            _alpha = Mathf.MoveTowards(_alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            bool show = _alpha > 0.01f;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show || _cam == null || wi == null) return;   // between two scenes there is no camera, and in the menu no world

            Vector2 c = _cam.transform.position;
            char key = Interior.Current != null ? 'h' : wi.RegionAt(c);
            if (Interior.Current == null && !DungeonAtmosphere.IsCastleRegion(key) && key != 'r' && key != 'y') key = '\0';
            if (key != _themeKey) { _themeKey = key; _theme = For(key); for (int i = 0; i < Count; i++) _life[i] = -1f; }

            float h = _cam.orthographicSize * 2f + 2f, w = h * _cam.aspect + 2f;
            _root.position = new Vector3(c.x, c.y, 0f);
            float t = Time.time;

            // the deep: a vertical gradient that breathes a little
            _base.transform.localScale = new Vector3(w + 1f, h + 1f, 1f);
            var top = _theme.top;
            _base.color = new Color(top.r, top.g, top.b, _alpha);
            _glow.transform.localScale = new Vector3(w * 64f, h, 1f);
            float breathe = 0.75f + 0.25f * Mathf.Sin(t * 0.4f);
            var bot = _theme.bottom;
            _glow.color = new Color(bot.r, bot.g, bot.b, breathe * _alpha);

            // two fogs drifting at different speeds and depths (parallax against the camera)
            Fog(_fogA, c, w, h, new Vector2(0.6f, 0.15f) * _theme.fogSpeed * t, 0.35f, _theme.fog.a);
            Fog(_fogB, c, w, h, new Vector2(-0.35f, 0.1f) * _theme.fogSpeed * t, 0.65f, _theme.fog.a * 0.7f);

            // the motes
            for (int i = 0; i < Count; i++) Mote(i, c, w, h);
        }

        void Fog(SpriteRenderer sr, Vector2 cam, float w, float h, Vector2 drift, float parallax, float a)
        {
            sr.size = new Vector2(w + FogTile * 2f, h + FogTile * 2f);
            Vector2 off = -(cam * parallax + drift);
            off.x = Mathf.Repeat(off.x, FogTile); off.y = Mathf.Repeat(off.y, FogTile);
            sr.transform.localPosition = new Vector3(off.x - FogTile / 2f, off.y - FogTile / 2f, 0f);
            var f = _theme.fog;
            sr.color = new Color(f.r, f.g, f.b, a * _alpha);
        }

        void Mote(int i, Vector2 cam, float w, float h)
        {
            var sr = _dots[i];
            float dt = Time.deltaTime;
            if (_life[i] <= 0f)
            {
                // a new one, anywhere in view (rising ones start low, falling ones high)
                _pos[i] = new Vector2(Random.Range(-w / 2f, w / 2f), Random.Range(-h / 2f, h / 2f));
                _phase[i] = Random.value * 10f;
                _life[i] = Random.Range(4f, 9f);
                switch (_theme.motes)
                {
                    case Motes.Embers: _vel[i] = new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1.3f)); break;
                    case Motes.Snow: _vel[i] = new Vector2(Random.Range(-0.3f, 0.1f), -Random.Range(0.4f, 0.9f)); break;
                    case Motes.Bubbles: _vel[i] = new Vector2(0f, Random.Range(0.4f, 0.9f)); break;
                    case Motes.Spores: _vel[i] = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.05f, 0.3f)); break;
                    case Motes.Sparks: _vel[i] = Random.insideUnitCircle * 0.3f; break;
                    default: _vel[i] = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.08f, 0.08f)); break;
                }
                float s = _theme.motes == Motes.Bubbles ? Random.Range(1f, 1.8f) : Random.Range(0.6f, 1.3f);
                sr.transform.localScale = new Vector3(s, s, 1f);
            }
            _life[i] -= dt;
            _phase[i] += dt;
            var v = _vel[i];
            if (_theme.motes == Motes.Bubbles || _theme.motes == Motes.Snow) v.x += Mathf.Sin(_phase[i] * 2f) * 0.25f;
            _pos[i] += v * dt;
            // wrap inside the view
            if (_pos[i].y > h / 2f) _pos[i].y -= h; else if (_pos[i].y < -h / 2f) _pos[i].y += h;
            if (_pos[i].x > w / 2f) _pos[i].x -= w; else if (_pos[i].x < -w / 2f) _pos[i].x += w;
            sr.transform.localPosition = new Vector3(_pos[i].x, _pos[i].y, 0f);
            float fade = Mathf.Clamp01(_life[i]) * Mathf.Clamp01((9f - _life[i]) * 0.8f);
            float flicker = _theme.motes == Motes.Embers || _theme.motes == Motes.Sparks ? 0.55f + 0.45f * Mathf.Sin(_phase[i] * 9f) : 1f;
            var m = _theme.mote;
            sr.color = new Color(m.r, m.g, m.b, 0.75f * fade * flicker * _alpha);
        }
    }
}
