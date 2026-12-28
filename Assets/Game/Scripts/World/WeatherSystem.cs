using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Weather for the open world: wind (drives the Woods/SpriteWind vegetation shader through global properties),
    /// rain showers that come and go on their own (streaks, splashes on the ground, a darker sky, a rain loop) and glowing green
    /// spores drifting over the grass. Lives on the world's Level object; built by GameBuilder.BuildWeather.
    /// Everything follows the camera, so cost is constant however big the map is. Hidden inside houses.</summary>
    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Current { get; private set; }
        /// <summary>Tests switch the automatic rain cycle off to drive it by hand.</summary>
        public static bool AutoCycle = true;

        [Header("Art (set by the builder)")]
        public Sprite drop;
        public Sprite[] splash;
        public AudioClip rainLoop;

        [Header("Cycle (real seconds)")]
        public Vector2 clearTime = new Vector2(150, 330);
        public Vector2 rainTime = new Vector2(70, 160);
        public float fadeTime = 7f;

        [Header("Look")]
        public int maxDrops = 320;
        public int maxSpores = 34;
        public Color rainTint = new Color(0.72f, 0.77f, 0.88f);
        public float baseWind = 1f;

        public const int RainOrder = DayNightLighting.OverlayOrder - 2;       // under the night tint -> rain darkens at night
        public const int SporeOrder = DayNightLighting.OverlayOrder + 2;      // additive glow above the night tint

        static readonly int IdStrength = Shader.PropertyToID("_WindStrength"), IdGust = Shader.PropertyToID("_WindGust"),
            IdDir = Shader.PropertyToID("_WindDir");

        /// <summary>The weather of the moment (2026-11-30): it is not only rain any more. Dry skies (clear, passing
        /// clouds, morning fog, a windy day with leaves in the air) alternate with wet ones (drizzle, a shower, a storm
        /// with thunder). In Valgrimm a storm is a blizzard, in the desert a sandstorm. After a daytime shower a rainbow
        /// may appear.</summary>
        public enum Sky { Clear, Cloudy, Fog, Windy, Drizzle, Rain, Storm }
        public Sky Weather { get; private set; } = Sky.Clear;

        /// <summary>The kind of rain (2026-12-06): a fine drizzle, rain with the sun out, a passing shower in patches, a steady
        /// rain, a downpour, a storm. Rain falls in drifting patches (a noise mask carried by the wind), so it never covers the
        /// whole screen: you see it come over the fields and walk out of it.</summary>
        public enum RainStyle { Llovizna, LluviaDeSol, Chubasco, Normal, Aguacero, Tormenta }
        public RainStyle Style { get; private set; } = RainStyle.Normal;
        Vector2 _cellOff;

        /// <summary>How much of the ground a style wets (higher = smaller patches).</summary>
        float CoverThreshold => Style switch
        {
            RainStyle.Llovizna => 0.44f, RainStyle.LluviaDeSol => 0.52f, RainStyle.Chubasco => 0.56f,
            RainStyle.Normal => 0.4f, RainStyle.Aguacero => 0.3f, _ => 0.24f,
        };
        float TintAmount => Style switch
        {
            RainStyle.LluviaDeSol => 0f, RainStyle.Llovizna => 0.3f, RainStyle.Chubasco => 0.45f,
            RainStyle.Normal => 0.55f, RainStyle.Aguacero => 0.8f, _ => 1f,
        };
        /// <summary>0..1 how wet the ground is right here (the rain patch over this spot).</summary>
        public float RainMask(Vector2 at) => Mathf.PerlinNoise((at.x + _cellOff.x) * 0.045f + 11.3f, (at.y + _cellOff.y) * 0.045f + 4.7f);

        /// <summary>0 = clear, 1 = full shower.</summary>
        public float Intensity { get; private set; }
        public bool Raining => _target > 0f;
        /// <summary>0..1 how covered the sky is (clouds, fog, rain): dims the sunset glow.</summary>
        public float Overcast => Mathf.Clamp01(Mathf.Max(_cloudK * 0.8f, Mathf.Max(_fogK, Intensity)));
        public float CloudCover => _cloudK;
        public float FogAmount => _fogK;
        public float Wind { get; private set; }
        public float Gust { get; private set; }
        public int ActiveDrops { get; private set; }
        public int ActiveSplashes { get; private set; }
        public int VisibleSpores { get; private set; }

        float _target, _timer, _fadeSpeed = 1f / 7f, _flash, _nextFlash;
        float _cloudK, _cloudT, _fogK, _fogT, _windK, _windT, _rainbowK, _rainbowLeft, _thunderIn = -1f;
        float _windDir = 1f;
        Camera _cam;
        Transform _root;
        SpriteRenderer _tint, _flashSr;
        AudioSource _audio;

        /// <summary>What falls in a shower depends on the biome: rain on the plains and forests, snow in Valgrimm,
        /// a sandstorm in the desert, ash and embers over Drakmor and the Forbidden Tower lands.</summary>
        public enum Precip { Rain, Snow, Sand, Ash }
        public Precip Kind { get; private set; }
        public static Precip KindFor(char region) =>
            region == 'e' || region == 'T' || region == '5' || region == '6' ? Precip.Snow : region == 'f' ? Precip.Sand : region == 'g' || region == 'h' ? Precip.Ash : Precip.Rain;

        struct Drop { public Transform t; public SpriteRenderer sr; public Vector2 pos; public float groundY, speed, phase; public bool live; public Precip kind; }
        struct Splash { public SpriteRenderer sr; public float age; }
        struct Spore { public Transform t; public SpriteRenderer sr; public Vector2 pos, vel; public float phase, size; }
        struct Blob { public Transform t; public SpriteRenderer sr; public Vector2 pos; public float size, speed, phase, unit; }
        struct Leaf { public Transform t; public SpriteRenderer sr; public Vector2 pos; public float spin, phase, speed; }
        Blob[] _clouds, _fogBanks;
        Leaf[] _leaves;
        SpriteRenderer _fogVeil, _rainbow;
        AudioSource _thunder;
        Drop[] _drops;
        readonly List<Splash> _splashes = new List<Splash>();
        readonly Queue<SpriteRenderer> _splashPool = new Queue<SpriteRenderer>();
        Spore[] _spores;

        void Awake()
        {
            Current = this;
            _timer = Random.Range(clearTime.x, clearTime.y) * 0.5f;    // first shower comes a bit sooner
            _windDir = Random.value < 0.5f ? -1f : 1f;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Shader.SetGlobalFloat(IdStrength, 0f); Shader.SetGlobalFloat(IdGust, 0f);
        }

        void Start()
        {
            _cam = Camera.main;
            _root = new GameObject("WeatherFx").transform;
            _root.SetParent(transform, false);
            var a = GameAssets.I;

            _drops = new Drop[maxDrops];
            for (int i = 0; i < maxDrops; i++)
            {
                var go = new GameObject("drop");
                go.transform.SetParent(_root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = drop; sr.sortingOrder = RainOrder; sr.enabled = false;
                _drops[i] = new Drop { t = go.transform, sr = sr };
            }
            for (int i = 0; i < 90; i++) _splashPool.Enqueue(NewSplash());

            if (_cam)
            {
                // the rain darkens the world (multiply), the lightning brightens it (additive)
                _tint = Overlay("RainTint", a ? a.matMultiply : null, RainOrder + 1);
                _flashSr = Overlay("Lightning", a ? a.matAdditive : null, DayNightLighting.OverlayOrder + 1);
            }

            _spores = new Spore[maxSpores];
            for (int i = 0; i < maxSpores; i++)
            {
                var go = new GameObject("spore");
                go.transform.SetParent(_root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = a ? a.lightSprite : null; sr.sortingOrder = SporeOrder; sr.enabled = false;
                if (a && a.matAdditive) sr.sharedMaterial = a.matAdditive;
                _spores[i] = new Spore { t = go.transform, sr = sr, phase = Random.value * 50f, size = Random.Range(0.16f, 0.3f) };
                RespawnSpore(ref _spores[i], true);
            }

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = rainLoop; _audio.loop = true; _audio.playOnAwake = false; _audio.volume = 0f; _audio.spatialBlend = 0f;

            // cloud shadows sliding over the land, fog banks, leaves in the wind
            var light = a ? a.lightSprite : DayNightLighting.White;
            _clouds = new Blob[7];
            for (int i = 0; i < _clouds.Length; i++) _clouds[i] = NewBlob("cloud", light, RainOrder - 1, Random.Range(9f, 16f));
            _fogBanks = new Blob[9];
            for (int i = 0; i < _fogBanks.Length; i++) _fogBanks[i] = NewBlob("fog", light, RainOrder, Random.Range(7f, 12f));
            var leafCols = new[] { new Color(0.42f, 0.66f, 0.26f), new Color(0.58f, 0.74f, 0.3f), new Color(0.85f, 0.6f, 0.2f), new Color(0.74f, 0.36f, 0.16f) };
            _leaves = new Leaf[46];
            for (int i = 0; i < _leaves.Length; i++)
            {
                var go = new GameObject("leaf"); go.transform.SetParent(_root, false);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = DayNightLighting.White; sr.sortingOrder = RainOrder; sr.enabled = false;
                go.transform.localScale = new Vector3(0.1f, 0.065f, 1);
                sr.color = leafCols[i % leafCols.Length];
                _leaves[i] = new Leaf { t = go.transform, sr = sr, spin = Random.Range(-400f, 400f), phase = Random.value * 30f, speed = Random.Range(0.7f, 1.3f) };
            }
            if (_cam)
            {
                _fogVeil = Overlay("FogVeil", null, RainOrder);
                _rainbow = new GameObject("Rainbow").AddComponent<SpriteRenderer>();
                _rainbow.transform.SetParent(_cam.transform, false);
                _rainbow.transform.localPosition = new Vector3(0, 0, 9f);
                _rainbow.sprite = RainbowSprite(); _rainbow.sortingOrder = DayNightLighting.OverlayOrder + 1; _rainbow.enabled = false;
                if (a && a.matAdditive) _rainbow.sharedMaterial = a.matAdditive;
            }
            _thunder = gameObject.AddComponent<AudioSource>();
            _thunder.playOnAwake = false; _thunder.spatialBlend = 0f; _thunder.clip = ThunderClip();
        }

        Blob NewBlob(string name, Sprite sp, int order, float size)
        {
            var go = new GameObject(name); go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = order; sr.enabled = false;
            var b = new Blob { t = go.transform, sr = sr, size = size, speed = Random.Range(0.5f, 1.1f), phase = Random.value * 40f,
                               unit = sp ? sp.pixelsPerUnit / Mathf.Max(1f, sp.rect.width) : 1f };      // sprite width -> 1 world unit
            b.pos = (_cam ? (Vector2)_cam.transform.position : Vector2.zero) + new Vector2(Random.Range(-20f, 20f), Random.Range(-12f, 12f));
            return b;
        }

        /// <summary>A soft seven-band arc drawn once (screen blend, so it glows over the scene).</summary>
        static Sprite RainbowSprite()
        {
            const int W = 192, H = 96;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            var bands = new[] { new Color(1f, 0.2f, 0.2f), new Color(1f, 0.55f, 0.1f), new Color(1f, 0.95f, 0.2f), new Color(0.3f, 0.9f, 0.3f),
                                new Color(0.2f, 0.6f, 1f), new Color(0.35f, 0.3f, 0.9f), new Color(0.6f, 0.3f, 0.85f) };
            float cx = W / 2f, outer = W * 0.48f, width = W * 0.12f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float r = Mathf.Sqrt((x - cx) * (x - cx) + y * y);
                    float k = (outer - r) / width;                                   // 0 at the red edge, 1 at the violet edge
                    if (k < 0f || k >= 1f) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                    var c = bands[Mathf.Min(bands.Length - 1, (int)(k * bands.Length))];
                    float edge = Mathf.Sin(k * Mathf.PI);                            // soft inner and outer rims
                    float foot = Mathf.Clamp01(y / (H * 0.35f));                     // fades where it meets the ground
                    px[y * W + x] = new Color(c.r, c.g, c.b, edge * foot);
                }
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 16);
        }

        /// <summary>A rolling thunderclap made on the fly (low rumble with a crack at the start), so no sound file is needed.</summary>
        static AudioClip ThunderClip()
        {
            const int rate = 22050; int n = rate * 4;
            var data = new float[n];
            float lp = 0f, lp2 = 0f;
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float white = (float)(rng.NextDouble() * 2 - 1);
                lp += (white - lp) * 0.035f;                                         // deep rumble
                lp2 += (white - lp2) * 0.25f;                                        // the first crack
                float env = Mathf.Exp(-t * 0.9f) * (0.75f + 0.25f * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 2.1f));
                float crack = t < 0.35f ? lp2 * Mathf.Exp(-t * 9f) * 0.8f : 0f;
                data[i] = Mathf.Clamp((lp * 5.5f * env + crack) * Mathf.Min(1f, t * 30f), -1f, 1f);
            }
            var clip = AudioClip.Create("thunder", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        SpriteRenderer Overlay(string name, Material m, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_cam.transform, false);
            go.transform.localPosition = new Vector3(0, 0, 9f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = DayNightLighting.White; sr.sortingOrder = order; sr.enabled = false;
            if (m) sr.sharedMaterial = m;
            return sr;
        }

        SpriteRenderer NewSplash()
        {
            var go = new GameObject("splash");
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = RainOrder; sr.enabled = false;
            return sr;
        }

        // ------------------------------------------------------------ control
        /// <summary>Starts or stops a shower (fades over `fade` seconds; 0 = instantly).</summary>
        public void SetRain(bool on, float fade = -1f) => SetSky(on ? Sky.Rain : Sky.Clear, fade);

        static bool Wet(Sky k) => k >= Sky.Drizzle;

        /// <summary>Changes the weather (fades over `fade` seconds; 0 = instantly).</summary>
        public void SetSky(Sky sky, float fade = -1f)
        {
            if (fade < 0) fade = fadeTime;
            bool wasRain = Wet(Weather) && Kind == Precip.Rain;
            Weather = sky;
            float rr = Random.value;
            Style = sky == Sky.Drizzle ? (!DayNight.IsNight && rr < 0.45f ? RainStyle.LluviaDeSol : RainStyle.Llovizna)
                  : sky == Sky.Rain ? (rr < 0.4f ? RainStyle.Chubasco : rr < 0.75f ? RainStyle.Normal : RainStyle.Aguacero)
                  : sky == Sky.Storm ? RainStyle.Tormenta : Style;
            _target = !Wet(sky) ? 0f : Style switch
            {
                RainStyle.Llovizna => 0.35f, RainStyle.LluviaDeSol => 0.3f, RainStyle.Chubasco => 0.75f, RainStyle.Normal => 0.65f, _ => 1f,
            };
            _cloudT = sky == Sky.Clear ? 0.2f : sky == Sky.Fog ? 0f : sky == Sky.Windy ? 0.5f : sky == Sky.Drizzle ? 0.8f : 1f;
            _fogT = sky == Sky.Fog ? 1f : sky == Sky.Drizzle ? 0.2f : 0f;
            _windT = sky == Sky.Windy ? 1f : sky == Sky.Storm ? 1.2f : 0f;
            _fadeSpeed = fade <= 0.01f ? 1000f : 1f / fade;
            _timer = Wet(sky) ? Random.Range(rainTime.x, rainTime.y) * (sky == Sky.Drizzle ? 0.8f : 1f)
                              : Random.Range(clearTime.x, clearTime.y) * (sky == Sky.Fog ? 0.6f : 1f);
            if (Wet(sky)) _nextFlash = sky == Sky.Storm ? Random.Range(4f, 10f) : Random.Range(12f, 30f);
            // after a daytime shower the sun comes back through the drops: sometimes a rainbow
            if (wasRain && !Wet(sky) && sky != Sky.Fog && !DayNight.IsNight && Random.value < 0.55f) _rainbowLeft = Random.Range(60f, 100f);

            bool outside = Interior.Current == null && !WorldInfo.PlayerUnderground && fade > 0.01f;
            if (!outside) return;
            switch (sky)
            {
                case Sky.Fog: UIRoot.Toast("UNA NIEBLA ESPESA CUBRE EL CAMPO", 2.4f); break;
                case Sky.Drizzle: if (Kind == Precip.Rain && Style == RainStyle.LluviaDeSol) UIRoot.Toast("LLUEVE CON SOL", 2f); break;
                case Sky.Rain: if (Kind == Precip.Rain && Style == RainStyle.Aguacero) UIRoot.Toast("CAE UN AGUACERO", 2f); break;
                case Sky.Windy: UIRoot.Toast("SE LEVANTA UN VIENTO FUERTE", 2.4f); break;
                case Sky.Storm:
                    UIRoot.Toast(Kind == Precip.Snow ? "SE DESATA UNA VENTISCA" : Kind == Precip.Sand ? "SE ACERCA UNA TORMENTA DE ARENA" : "SE DESATA UNA TORMENTA", 2.4f);
                    break;
            }
            if (_rainbowLeft > 0f && !Wet(sky)) UIRoot.Toast("UN ARCOIRIS TRAS LA LLUVIA", 2.4f);
        }

        /// <summary>The next weather: dry and wet skies take turns; fog is a thing of the early morning.</summary>
        Sky NextSky()
        {
            if (_cam != null && WorldInfo.Current != null && WorldInfo.Current.IsWorld && RegionSky.Hint(WorldInfo.Current.RegionAt(_cam.transform.position)) is Sky told) return told;   // the forecast
            int h = DayNight.Hour; var sn = Seasons.Current;              // each season has its own skies
            if (!Wet(Weather))
            {
                // summer: the dry sky often stays; when it breaks, it breaks in a storm. Spring drizzles, autumn pours
                if (sn == Season.Summer && Random.value < 0.4f) return Sky.Clear;
                float r = Random.value * 9f, a = sn == Season.Spring ? 5f : sn == Season.Summer ? 1f : 3f, b = sn == Season.Summer ? 4f : sn == Season.Autumn ? 7.5f : 7f;
                return r < a ? Sky.Drizzle : r < b ? Sky.Rain : Sky.Storm;
            }
            float fog = (h >= 3 && h <= 10 ? 4f : 0.6f) * (sn == Season.Autumn ? 1.6f : sn == Season.Summer ? 0.3f : 1f), wind = sn == Season.Autumn ? 5f : 2f;
            float x = Random.value * (7f + wind + fog);
            return x < 4f ? Sky.Clear : x < 7f ? Sky.Cloudy : x < 7f + wind ? Sky.Windy : Sky.Fog;
        }

        // ------------------------------------------------------------ update
        void Update()
        {
            float dt = GameManager.Paused ? 0f : Time.deltaTime;
            float t = Time.time;

            if (AutoCycle && dt > 0f)
            {
                _timer -= dt;
                if (_timer <= 0f) SetSky(NextSky());
            }
            float step = _fadeSpeed * Mathf.Max(dt, 0f);
            Intensity = Mathf.MoveTowards(Intensity, _target, step);
            _cloudK = Mathf.MoveTowards(_cloudK, _cloudT, step * 0.6f);
            _fogK = Mathf.MoveTowards(_fogK, _fogT, step * 0.35f);                 // fog gathers and lifts slowly
            _windK = Mathf.MoveTowards(_windK, _windT, step);
            if (_rainbowLeft > 0f) _rainbowLeft -= dt;
            _rainbowK = Mathf.MoveTowards(_rainbowK, _rainbowLeft > 0f && !DayNight.IsNight && !Wet(Weather) ? 1f : 0f, dt / 8f);

            // wind: a steady breeze, slow gusts (stronger in the rain); direction flips now and then between showers
            float g = Mathf.PerlinNoise(t * 0.11f, 3.7f);
            Gust = Mathf.Clamp01((g - 0.45f) * 2.4f + _windK * 0.35f) * (0.8f + Intensity * 0.9f + _windK * 0.8f);
            Wind = baseWind * (0.75f + 0.25f * Mathf.PerlinNoise(t * 0.05f, 9.1f)) + Intensity * 0.8f + _windK * 1.4f;
            if (!Raining && Gust < 0.02f && Random.value < dt * 0.01f) _windDir = -_windDir;
            Shader.SetGlobalFloat(IdStrength, Wind);
            Shader.SetGlobalFloat(IdGust, Gust);
            Shader.SetGlobalFloat(IdDir, _windDir);

            bool inside = Interior.Current != null || WorldInfo.PlayerUnderground;      // caves: no sky
            if (_cam == null) _cam = Camera.main;
            var wiK = WorldInfo.Current;
            if (_cam != null && wiK != null) { Kind = KindFor(wiK.RegionAt(_cam.transform.position)); if (Kind == Precip.Rain && Seasons.Current == Season.Winter) Kind = Precip.Snow; }   // winter: it snows everywhere
            if (_cam == null) return;
            float h = _cam.orthographicSize, w = h * _cam.aspect;
            Vector2 c = _cam.transform.position;
            var view = new Rect(c.x - w - 1f, c.y - h - 1f, 2 * w + 2f, 2 * h + 3f);

            float storm = Weather == Sky.Storm ? 1.25f : 1f;                     // blizzards and sandstorms are thicker
            // the rain patches drift with the wind
            _cellOff += new Vector2(-_windDir * (1.2f + Gust * 2f + _windK), 0.4f) * dt;
            UpdateRain(dt, inside ? 0f : Mathf.Min(1f, Intensity * (Kind == Precip.Rain ? 1f : storm)), view);
            UpdateSpores(dt, inside, view, t);
            UpdateOverlays(dt, inside, h, w);
            UpdateSkyLife(dt, inside, view, h, w, t);

            if (_audio && _audio.clip)
            {
                float vol = (inside ? 0.25f : 0.6f) * Intensity * Sfx.sfxVolume * (Kind == Precip.Rain ? 1f : 0f);
                _audio.volume = vol;
                if (vol > 0.001f && !_audio.isPlaying) _audio.Play();
                else if (vol <= 0.001f && _audio.isPlaying) _audio.Stop();
            }
        }

        void UpdateRain(float dt, float k, Rect view)
        {
            int want = Mathf.RoundToInt(maxDrops * k * GfxSettings.WeatherMul);
            float slant = 0.18f * _windDir * (1f + Gust);
            int live = 0;
            for (int i = 0; i < _drops.Length; i++)
            {
                ref var d = ref _drops[i];
                if (!d.live)
                {
                    if (i >= want) continue;
                    SpawnDrop(ref d, view, true);
                }
                switch (d.kind)
                {
                    case Precip.Rain: d.pos += new Vector2(slant * (Style == RainStyle.Tormenta ? 2.2f : Style == RainStyle.Aguacero ? 1.4f : 1f), -1f) * d.speed * dt; break;
                    case Precip.Sand: d.pos += new Vector2(_windDir, -0.14f) * d.speed * dt; break;
                    default:        // snow and ash flutter down, carried by the gusts
                        d.pos += new Vector2(Mathf.Sin(Time.time * 1.3f + d.phase) * 0.6f + _windDir * (0.25f + Gust * 1.2f), -1f) * d.speed * dt;
                        break;
                }
                bool outside = d.pos.x < view.xMin - 2f || d.pos.x > view.xMax + 2f || d.pos.y < view.yMin - 2f;
                if (d.pos.y <= d.groundY || outside)
                {
                    if (!outside && d.kind == Precip.Rain) SpawnSplash(new Vector2(d.pos.x, d.groundY));
                    if (i >= want) { d.live = false; d.sr.enabled = false; continue; }
                    SpawnDrop(ref d, view, false);
                }
                d.t.position = new Vector3(d.pos.x, d.pos.y, 0);
                live++;
            }
            ActiveDrops = live;

            for (int i = _splashes.Count - 1; i >= 0; i--)
            {
                var s = _splashes[i];
                s.age += dt;
                int f = (int)(s.age * 16f);
                if (splash == null || f >= splash.Length) { s.sr.enabled = false; _splashPool.Enqueue(s.sr); _splashes.RemoveAt(i); continue; }
                s.sr.sprite = splash[f];
                _splashes[i] = s;
            }
            ActiveSplashes = _splashes.Count;
        }

        void SpawnDrop(ref Drop d, Rect view, bool anywhere)
        {
            // a drop falls 3-9 units on screen before it "hits" the ground at groundY (top-down: the ground is where it lands)
            float fall = Random.Range(3f, 9f);
            float gx = Random.Range(view.xMin, view.xMax), gy = Random.Range(view.yMin, view.yMax);
            d.groundY = gy;
            d.pos = new Vector2(gx, gy + (anywhere ? Random.Range(0f, fall) : fall));
            d.kind = Kind; d.phase = Random.value * 20f;
            d.live = true;
            d.sr.enabled = true;
            switch (Kind)
            {
                case Precip.Rain:
                {
                    // only inside the rain patches: a few tries for a wet spot, else this drop waits
                    bool wet = false;
                    float th = CoverThreshold;
                    for (int k = 0; k < 8 && !wet; k++)
                    {
                        if (RainMask(new Vector2(gx, gy)) > th) { wet = true; break; }
                        gx = Random.Range(view.xMin, view.xMax); gy = Random.Range(view.yMin, view.yMax);
                    }
                    if (!wet) { d.live = false; d.sr.enabled = false; d.pos = new Vector2(gx, view.yMin - 10f); d.groundY = view.yMin - 9f; return; }
                    d.groundY = gy; d.pos = new Vector2(gx, gy + (anywhere ? Random.Range(0f, fall) : fall));
                    float len = 1f, a0 = 0.45f, a1 = 0.85f, sl = 0.18f;
                    switch (Style)
                    {
                        case RainStyle.Llovizna: d.speed = Random.Range(10f, 14f); len = 0.55f; a0 = 0.25f; a1 = 0.5f; break;
                        case RainStyle.LluviaDeSol: d.speed = Random.Range(13f, 17f); len = 0.7f; a0 = 0.35f; a1 = 0.7f; break;
                        case RainStyle.Chubasco: d.speed = Random.Range(17f, 23f); len = 1f; break;
                        case RainStyle.Aguacero: d.speed = Random.Range(22f, 28f); len = 1.3f; a0 = 0.55f; a1 = 0.95f; sl = 0.25f; break;
                        case RainStyle.Tormenta: d.speed = Random.Range(24f, 30f); len = 1.35f; a0 = 0.55f; a1 = 0.95f; sl = 0.4f; break;
                        default: d.speed = Random.Range(17f, 24f); break;
                    }
                    d.sr.sprite = drop; d.t.localScale = new Vector3(1f, len, 1f);
                    d.sr.color = Style == RainStyle.LluviaDeSol ? new Color(1f, 0.95f, 0.75f, Random.Range(a0, a1)) : new Color(1, 1, 1, Random.Range(a0, a1));
                    d.t.rotation = Quaternion.Euler(0, 0, -Mathf.Atan(sl * _windDir) * Mathf.Rad2Deg);
                    break;
                }
                case Precip.Snow:
                    d.speed = Random.Range(1.2f, 2.6f); d.sr.sprite = DayNightLighting.White; d.t.rotation = Quaternion.identity;
                    float sz = Random.Range(0.07f, 0.16f); d.t.localScale = new Vector3(sz, sz, 1);
                    d.sr.color = new Color(1f, 1f, 1f, Random.Range(0.6f, 0.95f));
                    d.groundY = gy - Random.Range(0f, 3f);
                    break;
                case Precip.Ash:
                    d.speed = Random.Range(0.9f, 2f); d.sr.sprite = DayNightLighting.White; d.t.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
                    float az = Random.Range(0.06f, 0.13f); d.t.localScale = new Vector3(az, az, 1);
                    d.sr.color = Random.value < 0.18f ? new Color(1f, 0.55f, 0.15f, 0.9f) : new Color(0.35f, 0.32f, 0.33f, Random.Range(0.5f, 0.85f));
                    break;
                default:            // sand: long, low, fast streaks along the wind
                    d.speed = Random.Range(11f, 17f); d.sr.sprite = drop; d.t.localScale = new Vector3(1f, Random.Range(0.8f, 1.4f), 1);
                    d.t.rotation = Quaternion.Euler(0, 0, _windDir > 0 ? 82f : -82f);
                    d.sr.color = new Color(0.98f, 0.82f, 0.55f, Random.Range(0.35f, 0.7f));
                    d.pos = new Vector2(_windDir > 0 ? view.xMin - Random.Range(0f, 3f) : view.xMax + Random.Range(0f, 3f), gy + Random.Range(0f, 2f));
                    if (anywhere) d.pos.x = Random.Range(view.xMin, view.xMax);
                    d.groundY = view.yMin - 5f;
                    break;
            }
        }

        void SpawnSplash(Vector2 at)
        {
            if (splash == null || splash.Length == 0) return;
            if (Random.value > 0.7f) return;
            var sr = _splashPool.Count > 0 ? _splashPool.Dequeue() : NewSplash();
            sr.transform.position = at;
            sr.sprite = splash[0]; sr.enabled = true;
            _splashes.Add(new Splash { sr = sr, age = 0f });
        }

        void UpdateSpores(float dt, bool inside, Rect view, float t)
        {
            // glowing green spores: everywhere green, more at night, fewer while it pours, none in snow / desert / ash
            var wi = WorldInfo.Current;
            char reg = wi != null ? wi.RegionAt(_cam.transform.position) : 'a';
            bool barren = reg == 'e' || reg == 'f' || reg == 'g';
            float night = DayNight.Darkness(DayNight.Clock);
            float k = inside || barren ? 0f : Mathf.Clamp01(0.45f + night * 0.55f - Intensity * 0.35f);
            int want = Mathf.RoundToInt(_spores.Length * k);
            int vis = 0;
            for (int i = 0; i < _spores.Length; i++)
            {
                ref var s = ref _spores[i];
                if (i >= want) { s.sr.enabled = false; continue; }
                if (!view.Contains(s.pos)) RespawnSpore(ref s, false, view);
                s.pos += (s.vel + new Vector2(Mathf.Sin(t * 0.7f + s.phase) * 0.25f + _windDir * Gust * 0.6f, Mathf.Cos(t * 0.9f + s.phase) * 0.12f)) * dt;
                float pulse = 0.55f + 0.45f * Mathf.Sin(t * 2.3f + s.phase * 2f);
                s.sr.enabled = true;
                s.sr.color = new Color(0.55f, 1f, 0.35f, (0.35f + night * 0.45f) * pulse);
                s.t.position = new Vector3(s.pos.x, s.pos.y, 0);
                float sz = s.size * (0.8f + 0.2f * pulse);
                s.t.localScale = new Vector3(sz, sz, 1);
                vis++;
            }
            VisibleSpores = vis;
        }

        void RespawnSpore(ref Spore s, bool first, Rect view = default)
        {
            if (first || view.width <= 0) { s.pos = new Vector2(Random.Range(-15f, 15f), Random.Range(-9f, 9f)) + (_cam ? (Vector2)_cam.transform.position : Vector2.zero); }
            else s.pos = new Vector2(Random.Range(view.xMin, view.xMax), Random.Range(view.yMin, view.yMax));
            s.vel = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.05f, 0.25f));
        }

        void UpdateOverlays(float dt, bool inside, float h, float w)
        {
            float size = h * 2f + 2f;
            if (_tint)
            {
                float k = inside ? 0f : Intensity * (Kind == Precip.Rain ? TintAmount : 1f);
                _tint.enabled = k > 0.001f;
                _tint.transform.localScale = new Vector3(w * 2f + 2f, size, 1);
                var tc = Kind == Precip.Snow ? new Color(0.88f, 0.92f, 1f) : Kind == Precip.Sand ? new Color(1f, 0.84f, 0.62f)
                       : Kind == Precip.Ash ? new Color(0.78f, 0.66f, 0.64f) : rainTint;
                _tint.color = Color.Lerp(Color.white, tc, k);
            }
            if (_flashSr)
            {
                bool lightning = Kind == Precip.Rain && Intensity > 0.8f && (Weather == Sky.Storm || Weather == Sky.Rain);
                if (lightning && dt > 0f)
                {
                    _nextFlash -= dt;
                    if (_nextFlash <= 0f)
                    {
                        if (!inside) _flash = 1f;
                        if (!inside && Weather == Sky.Storm && Random.value < 0.6f && PlayerController.Current != null && !WorldInfo.PlayerUnderground)
                        {   // v2.0: some bolts fall near: they split trees and light the woods
                            Vector2 bolt = (Vector2)PlayerController.Current.transform.position + Random.insideUnitCircle.normalized * Random.Range(3f, 8f);
                            if (WorldInfo.Current != null && WorldInfo.Current.TownAt(bolt) == null && !BuildMode.AnyBuiltNear(bolt, 4f)) TerrainFx.Lightning(bolt, 6, Team.Neutral);
                        }
                        _nextFlash = Weather == Sky.Storm ? Random.Range(5f, 14f) : Random.Range(14f, 40f);
                        _thunderIn = Random.Range(0.3f, 2.2f);                       // the thunder comes after the flash
                    }
                }
                if (_thunderIn >= 0f && dt > 0f)
                {
                    _thunderIn -= dt;
                    if (_thunderIn < 0f && _thunder && _thunder.clip)
                    {
                        _thunder.pitch = Random.Range(0.8f, 1.1f);
                        _thunder.PlayOneShot(_thunder.clip, (inside ? 0.35f : 0.8f) * Sfx.sfxVolume);
                    }
                }
                _flash = Mathf.MoveTowards(_flash, 0f, dt * 3.5f);
                // a double flicker: bright, dim, bright, fade
                float f = _flash > 0.75f ? 1f : _flash > 0.6f ? 0.3f : _flash;
                _flashSr.enabled = f > 0.01f;
                _flashSr.transform.localScale = new Vector3(w * 2f + 2f, size, 1);
                _flashSr.color = new Color(0.75f, 0.82f, 1f, 0.35f * f);
            }
        }

        // ------------------------------------------------------------ clouds, fog, leaves, rainbow
        void UpdateSkyLife(float dt, bool inside, Rect view, float h, float w, float t)
        {
            var wi = WorldInfo.Current;
            char reg = wi != null && _cam ? wi.RegionAt(_cam.transform.position) : 'a';
            bool green = reg != 'e' && reg != 'f' && reg != 'g' && reg != 'h';
            float dark = DayNight.Darkness(DayNight.Clock);
            Vector2 drift = new Vector2(_windDir, 0.25f) * (0.8f + Wind * 0.6f);

            // cloud shadows: big soft dark patches gliding over the ground with the wind (none at night: no sun)
            float ck = inside ? 0f : _cloudK * (1f - dark);
            for (int i = 0; i < _clouds.Length; i++)
            {
                ref var b = ref _clouds[i];
                bool on = ck > 0.02f && i < Mathf.CeilToInt(_clouds.Length * ck);
                b.sr.enabled = on;
                if (!on) continue;
                b.pos += drift * b.speed * dt;
                if (Far(b.pos, view, b.size)) b.pos = Upwind(view, b.size);
                b.t.position = new Vector3(b.pos.x, b.pos.y, 0);
                b.t.localScale = new Vector3(b.size * 1.4f * b.unit, b.size * b.unit, 1);
                b.sr.color = new Color(0.08f, 0.08f, 0.16f, 0.2f * ck);
            }

            // fog: a pale veil over everything plus thicker banks drifting slowly through it
            float fk = inside || reg == 'f' || reg == 'g' || reg == 'h' ? 0f : _fogK;
            if (_fogVeil)
            {
                _fogVeil.enabled = fk > 0.01f;
                _fogVeil.transform.localScale = new Vector3(w * 2f + 2f, h * 2f + 2f, 1);
                _fogVeil.color = new Color(0.84f, 0.87f, 0.92f, 0.38f * fk);
            }
            for (int i = 0; i < _fogBanks.Length; i++)
            {
                ref var b = ref _fogBanks[i];
                b.sr.enabled = fk > 0.01f;
                if (!b.sr.enabled) continue;
                b.pos += new Vector2(_windDir * 0.35f, Mathf.Sin(t * 0.2f + b.phase) * 0.08f) * b.speed * dt;
                if (Far(b.pos, view, b.size)) b.pos = Upwind(view, b.size);
                b.t.position = new Vector3(b.pos.x, b.pos.y, 0);
                float breathe = 1f + 0.08f * Mathf.Sin(t * 0.3f + b.phase);
                b.t.localScale = new Vector3(b.size * 1.6f * breathe * b.unit, b.size * 0.8f * breathe * b.unit, 1);
                b.sr.color = new Color(0.9f, 0.92f, 0.96f, 0.45f * fk);
            }

            // leaves torn from the trees on a windy day or in a storm (only where there are trees)
            float lk = inside || !green ? 0f : Mathf.Clamp01(_windK);
            int wantLeaves = Mathf.RoundToInt(_leaves.Length * lk);
            for (int i = 0; i < _leaves.Length; i++)
            {
                ref var l = ref _leaves[i];
                if (i >= wantLeaves) { l.sr.enabled = false; continue; }
                if (!l.sr.enabled || Far(l.pos, view, 1f))
                {
                    l.pos = new Vector2(_windDir > 0 ? view.xMin - Random.Range(0f, 4f) : view.xMax + Random.Range(0f, 4f), Random.Range(view.yMin, view.yMax));
                    if (!l.sr.enabled) l.pos.x = Random.Range(view.xMin, view.xMax);
                    l.sr.enabled = true;
                }
                float flutter = Mathf.Sin(t * 3.1f + l.phase);
                l.pos += new Vector2(_windDir * (3.5f + Gust * 4f) * l.speed, flutter * 1.2f - 0.3f) * dt;
                l.t.position = new Vector3(l.pos.x, l.pos.y, 0);
                l.t.rotation = Quaternion.Euler(0, 0, t * l.spin + l.phase * 20f);
                var c = l.sr.color; c.a = 0.9f * Mathf.Min(1f, lk * 2f); l.sr.color = c;
            }

            // the rainbow: high in the sky, fades in and out
            if (_rainbow)
            {
                float rk = inside || Kind != Precip.Rain ? 0f : _rainbowK;
                _rainbow.enabled = rk > 0.01f;
                if (_rainbow.enabled)
                {
                    float scale = w * 2f * 0.9f / (192f / 16f);
                    _rainbow.transform.localScale = new Vector3(scale, scale, 1);
                    _rainbow.transform.localPosition = new Vector3(w * 0.15f, -h * 0.1f, 9f);
                    _rainbow.color = new Color(1f, 1f, 1f, 0.33f * rk);
                }
            }
        }

        static bool Far(Vector2 p, Rect view, float size) =>
            p.x < view.xMin - size * 2f || p.x > view.xMax + size * 2f || p.y < view.yMin - size * 2f || p.y > view.yMax + size * 2f;

        Vector2 Upwind(Rect view, float size) =>
            new Vector2(_windDir > 0 ? view.xMin - size * 1.5f : view.xMax + size * 1.5f, Random.Range(view.yMin - size, view.yMax + size));
    }
}
