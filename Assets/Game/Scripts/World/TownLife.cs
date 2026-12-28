using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The towns are alive (2026-12-06): while the hero walks a town there are butterflies over the grass by day,
    /// fireflies at night, birds crossing the sky (with their shadow on the ground), pigeons pecking in the streets that fly
    /// off when you come close, and banners in the colours of each kingdom waving beside the town signs. It also brings the
    /// King to the Ciudadela (KingNpc) and the townsfolk's words about him. Everything is made at runtime and kept to a few
    /// pieces around the hero, so the scene does not change and it costs nearly nothing.</summary>
    public class TownLife : MonoBehaviour
    {
        enum Kind { Butterfly, Firefly, Bird, Pigeon }

        class Critter
        {
            public Kind kind;
            public Transform t, shadow;
            public SpriteRenderer sr;
            public Sprite[] frames;
            public Vector2 pos, vel, home;
            public float life, phase, alt;
            public bool fleeing;
        }

        const int MaxCritters = 14;
        readonly List<Critter> _live = new List<Critter>();
        readonly HashSet<Sign> _bannered = new HashSet<Sign>();
        float _nextCheck, _nextBird;
        MapDB.PlaceDef _town;
        bool _kingTried;

        static Sprite[] _butterfly, _bird, _pigeon, _shadow;
        static Sprite _firefly;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<TownLife>() != null) return;
            var go = new GameObject("TownLife");
            DontDestroyOnLoad(go);
            go.AddComponent<TownLife>();
        }

        /// <summary>A small sprite from rows of text ('#' = colour, '.' = clear; 16 px per unit like everything else).</summary>
        public static Sprite Pixels(string[] rows, Color32 c, Vector2? pivot = null)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    string r = rows[h - 1 - y];
                    char ch = x < r.Length ? r[x] : '.';
                    px[y * w + x] = ch == '#' ? c : ch == 'o' ? new Color32((byte)(c.r * 0.55f), (byte)(c.g * 0.55f), (byte)(c.b * 0.55f), c.a)
                                  : ch == 'w' ? new Color32(240, 236, 220, 255) : ch == 'k' ? new Color32(40, 32, 30, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot ?? new Vector2(0.5f, 0.5f), 16f);
        }

        static void MakeSprites()
        {
            if (_bird != null) return;
            var white = new Color32(255, 255, 255, 255);
            _butterfly = new[] { Pixels(new[] { "#.#", "###", "#.#" }, white), Pixels(new[] { "...", ".#.", "###" }, white) };
            _bird = new[] { Pixels(new[] { "#...#", ".#.#.", "..#.." }, new Color32(40, 36, 44, 255)), Pixels(new[] { ".....", "##.##", "..#.." }, new Color32(40, 36, 44, 255)) };
            _pigeon = new[]
            {
                Pixels(new[] { "..##", "..#k", "###.", "oo#.", ".k.." }, new Color32(150, 150, 165, 255), new Vector2(0.5f, 0f)),
                Pixels(new[] { "....", "....", "####", "oo#k", ".k.." }, new Color32(150, 150, 165, 255), new Vector2(0.5f, 0f)),
                Pixels(new[] { "#...#", "##.##", ".###.", "..k.." }, new Color32(150, 150, 165, 255), new Vector2(0.5f, 0f)),
            };
            _shadow = new[] { Pixels(new[] { "###" }, new Color32(0, 0, 0, 70)) };
            _firefly = Pixels(new[] { "#" }, new Color32(220, 255, 120, 255));
        }

        void Update()
        {
            if (GameManager.Paused) return;
            var p = PlayerController.Current;
            if (p == null || WorldInfo.Current == null) { Clear(); return; }
            Vector2 hero = p.transform.position;

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + 1f;
                _town = MapDB.PlaceAt(hero, "town");
                if (_town != null) { Banners(_town); King(_town); }
            }
            Tick(hero);
            if (_town == null) return;

            bool night = DayNight.IsNight;
            var w = WeatherSystem.Current;
            bool rain = w != null && w.Raining;
            int want = rain ? 2 : night ? 8 : 9;
            if (_live.Count < want && Random.value < 0.08f)
            {
                if (night) { if (!rain) Spawn(Kind.Firefly, hero); }
                else Spawn(Random.value < 0.55f || rain ? Kind.Pigeon : Kind.Butterfly, hero);
            }
            if (!night && !rain && Time.time >= _nextBird)
            {
                _nextBird = Time.time + Random.Range(6f, 14f);
                Spawn(Kind.Bird, hero);
            }
        }

        void Spawn(Kind k, Vector2 hero)
        {
            if (_live.Count >= MaxCritters) return;
            MakeSprites();
            var wi = WorldInfo.Current;
            Vector2 at = Vector2.zero; bool ok = false;
            for (int i = 0; i < 6 && !ok; i++)
            {
                at = hero + new Vector2(Random.Range(-9f, 9f), Random.Range(-5.5f, 5.5f));
                if (k == Kind.Bird) { at = hero + new Vector2(-13f, Random.Range(-3f, 6f)); ok = true; break; }
                if ((at - hero).magnitude < 3f) continue;
                if (_town != null && !_town.Bounds.Contains(at)) continue;
                ok = wi == null || wi.Walkable(at);
                if (ok && k == Kind.Pigeon) ok = Physics2D.OverlapCircle(at, 0.3f) == null;
            }
            if (!ok) return;

            var c = new Critter { kind = k, pos = at, home = at, phase = Random.value * 10f, life = Random.Range(18f, 35f) };
            var go = new GameObject("Life_" + k);
            go.transform.SetParent(transform, false);
            c.t = go.transform;
            c.sr = go.AddComponent<SpriteRenderer>();
            switch (k)
            {
                case Kind.Butterfly:
                {
                    Color32[] cols = { new Color32(255, 250, 235, 255), new Color32(255, 220, 80, 255), new Color32(140, 200, 255, 255), new Color32(255, 160, 210, 255), new Color32(255, 150, 70, 255) };
                    c.frames = _butterfly; c.sr.color = cols[Random.Range(0, cols.Length)]; c.sr.sortingOrder = 40; c.alt = 0.9f;
                    break;
                }
                case Kind.Firefly:
                    c.frames = new[] { _firefly }; c.sr.sortingOrder = 41; c.alt = 0.6f;
                    LightGlow.Attach(go.transform, Vector2.zero, 0.9f, new Color(0.75f, 1f, 0.45f), 0.55f, false);
                    break;
                case Kind.Bird:
                    c.frames = _bird; c.sr.sortingOrder = 60; c.alt = 4.5f; c.life = 12f;
                    c.vel = new Vector2(Random.Range(3.2f, 4.6f), Random.Range(-0.4f, 0.4f));
                    var sh = new GameObject("shadow"); sh.transform.SetParent(transform, false);
                    var ssr = sh.AddComponent<SpriteRenderer>(); ssr.sprite = _shadow[0]; ssr.sortingOrder = -40;
                    c.shadow = sh.transform;
                    break;
                case Kind.Pigeon:
                    c.frames = _pigeon; c.sr.sortingOrder = 0; c.alt = 0f;
                    if (Random.value < 0.3f) c.sr.color = new Color(0.85f, 0.78f, 0.7f);
                    break;
            }
            c.sr.sprite = c.frames[0];
            c.t.position = c.pos + Vector2.up * c.alt;
            _live.Add(c);
        }

        void Tick(Vector2 hero)
        {
            float dt = Time.deltaTime, now = Time.time;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var c = _live[i];
                c.life -= dt;
                if (c.t == null) { _live.RemoveAt(i); continue; }
                switch (c.kind)
                {
                    case Kind.Butterfly:
                    {
                        Vector2 wish = new Vector2(Mathf.PerlinNoise(c.phase, now * 0.4f) - 0.5f, Mathf.PerlinNoise(now * 0.4f, c.phase) - 0.5f) * 2.4f;
                        wish += (c.home - c.pos) * 0.15f;
                        c.vel = Vector2.Lerp(c.vel, wish, dt * 2f);
                        c.pos += c.vel * dt;
                        float bob = Mathf.Sin(now * 6f + c.phase) * 0.12f;
                        c.t.position = c.pos + Vector2.up * (c.alt + bob);
                        c.sr.sprite = c.frames[(int)(now * 10f + c.phase) % 2];
                        c.sr.flipX = c.vel.x < 0;
                        break;
                    }
                    case Kind.Firefly:
                    {
                        Vector2 wish = new Vector2(Mathf.PerlinNoise(c.phase, now * 0.3f) - 0.5f, Mathf.PerlinNoise(now * 0.3f, c.phase) - 0.5f) * 1.2f;
                        wish += (c.home - c.pos) * 0.2f;
                        c.vel = Vector2.Lerp(c.vel, wish, dt);
                        c.pos += c.vel * dt;
                        c.t.position = c.pos + Vector2.up * (c.alt + Mathf.Sin(now * 1.3f + c.phase) * 0.3f);
                        float a = 0.35f + 0.65f * Mathf.Clamp01(Mathf.Sin(now * 2.2f + c.phase * 3f) * 0.5f + 0.5f);
                        c.sr.color = new Color(1f, 1f, 1f, a);
                        if (!DayNight.IsNight) c.life = Mathf.Min(c.life, 1f);
                        break;
                    }
                    case Kind.Bird:
                        c.pos += c.vel * dt;
                        c.t.position = c.pos + Vector2.up * c.alt;
                        c.sr.sprite = c.frames[(int)(now * 7f + c.phase) % 2];
                        if (c.shadow) c.shadow.position = c.pos + new Vector2(0.6f, -0.3f);
                        if (c.pos.x > hero.x + 14f) c.life = 0f;
                        break;
                    case Kind.Pigeon:
                        if (!c.fleeing && (hero - c.pos).sqrMagnitude < 2.2f * 2.2f)
                        {
                            c.fleeing = true;
                            c.vel = new Vector2(c.pos.x >= hero.x ? 1f : -1f, 1.3f).normalized * Random.Range(3.5f, 4.5f);
                            c.sr.sortingOrder = 55;
                            if (Random.value < 0.5f) Sfx.PlayAt("wpn_whiff", c.pos, 0.15f);
                        }
                        if (c.fleeing)
                        {
                            c.pos += c.vel * dt; c.alt += dt * 2.2f;
                            c.t.position = c.pos + Vector2.up * c.alt;
                            c.sr.sprite = c.frames[2];
                            c.sr.flipX = c.vel.x < 0;
                            c.sr.transform.localScale = new Vector3(1f, (int)(now * 12f) % 2 == 0 ? 1f : 0.6f, 1f);
                            if (c.alt > 6f) c.life = 0f;
                        }
                        else
                        {
                            // peck, look around, take a few steps
                            float k = Mathf.Repeat(now * 0.7f + c.phase, 3f);
                            c.sr.sprite = k < 0.35f || (k > 1.2f && k < 1.4f) ? c.frames[1] : c.frames[0];
                            if (k > 2f && k < 2.6f)
                            {
                                Vector2 step = new Vector2(Mathf.Sign(Mathf.Sin(c.phase * 7f + Mathf.Floor(now * 0.23f))), 0f) * 0.5f * dt;
                                var wi = WorldInfo.Current;
                                if (wi == null || wi.Walkable(c.pos + step)) c.pos += step;
                                c.sr.flipX = step.x < 0;
                            }
                            c.t.position = c.pos;
                        }
                        break;
                }
                bool far = (c.pos - hero).sqrMagnitude > 16f * 16f && c.kind != Kind.Bird;
                if (c.life <= 0f || far)
                {
                    if (c.shadow) Destroy(c.shadow.gameObject);
                    Destroy(c.t.gameObject);
                    _live.RemoveAt(i);
                }
            }
        }

        void Clear()
        {
            foreach (var c in _live) { if (c.shadow) Destroy(c.shadow.gameObject); if (c.t) Destroy(c.t.gameObject); }
            _live.Clear();
        }

        /// <summary>Two banners in the kingdom's colours beside every sign of the town (once).</summary>
        void Banners(MapDB.PlaceDef town)
        {
            var b = town.Bounds;
            Color32 col = town.id == "City_Ciudadela" ? new Color32(190, 40, 50, 255)
                        : town.id == "City_Invernalia" ? new Color32(60, 110, 200, 255)
                        : town.id == "City_Puerto" ? new Color32(30, 140, 140, 255) : new Color32(70, 150, 60, 255);
            foreach (var s in FindObjectsByType<Sign>(FindObjectsSortMode.None))
            {
                if (s == null || _bannered.Contains(s)) continue;
                if (!b.Contains(s.transform.position)) continue;
                _bannered.Add(s);
                if (s.GetComponent<NpcIdle>() != null || s.transform.Find("Sprite") != null) continue;   // a person, not a signpost
                if (s.text == null || s.text.Length < 20 || !s.text.Contains(".")) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 at = (Vector2)s.transform.position + new Vector2(side * 1.4f, 0.1f);
                    var wi = WorldInfo.Current;
                    if (wi != null && !wi.Walkable(at)) continue;
                    if (Physics2D.OverlapCircle(at, 0.25f) != null) continue;
                    var go = new GameObject("Banner");
                    go.transform.position = at;
                    go.AddComponent<TownBanner>().Build(col, side < 0);
                }
            }
        }

        /// <summary>The King, in the Ciudadela: a copy of the chamberlain's body with a crown, and two guards.</summary>
        void King(MapDB.PlaceDef town)
        {
            if (town.id != "City_Ciudadela") return;
            if (KingNpc.Current != null) { _kingTried = false; return; }
            if (_kingTried) return;
            _kingTried = true;
            GameObject chamberlain = null, herald = null;
            foreach (var s in FindObjectsByType<Sign>(FindObjectsSortMode.None))
            {
                if (s == null || s.text == null) continue;
                if (s.text.StartsWith("CHAMBEL"))
                {
                    chamberlain = s.gameObject;
                    s.text = "CHAMBELÁN: SU MAJESTAD EL REY ALDRIC RECIBE EN EL SALÓN DEL TRONO, AL FONDO DEL CUARTEL DEL REY. INCLÍNATE ANTE ÉL, Y NO LE HABLES DE LA GUERRA ANTES DE LA COMIDA.";
                }
                else if (s.text.StartsWith("HERALDO: EL REY BUSCA"))
                {
                    herald = s.gameObject;
                    s.text = "HERALDO: ¡OÍD, OÍD! SU MAJESTAD EL REY ALDRIC BUSCA HÉROES. DOS GUARDIANES SOSTIENEN EL SELLO DEL MONTE CENIZA: EL JEFE ORCO Y LA MADRE DE SANGRE.";
                }
            }
            if (chamberlain == null) return;
            // the royal guard: a knight of the town, or the herald
            GameObject guard = null; float bd = 60f;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string n = t.name;
                if (!(n.Contains("HeroKnight") || n.Contains("HeroCrusader")) || t.Find("Sprite") == null) continue;
                float d = Vector2.Distance(t.position, chamberlain.transform.position);
                if (d < bd) { bd = d; guard = t.gameObject; }
            }
            KingNpc.Spawn(chamberlain, guard != null ? guard : herald);
        }
    }

    /// <summary>A banner on a pole that waves in the wind (TownLife).</summary>
    public class TownBanner : MonoBehaviour
    {
        Sprite[] _frames;
        SpriteRenderer _sr;
        float _t;

        public void Build(Color32 col, bool flip)
        {
            string[] a = { "#.....", "#ooooo", "#oooo.", "#wwww.", "#oooo.", "#ooo..", "#oo...", "#.....", "#.....", "#.....", "#.....", "#....." };
            string[] b = { "#.....", "#ooooo", "#ooooo", "#wwww.", "#oooo.", "#oooo.", "#.oo..", "#.....", "#.....", "#.....", "#.....", "#....." };
            string[] c = { "#.....", "#oooo.", "#ooooo", "#.wwww", "#.oooo", "#..oo.", "#.....", "#.....", "#.....", "#.....", "#.....", "#....." };
            // pole in dark wood: '#' is the pole colour, 'o' the cloth (darkened kingdom colour is 'o' of the cloth sprite)
            _frames = new[] { Make(a, col), Make(b, col), Make(c, col) };
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = _frames[0];
            _sr.flipX = flip;
            _t = Random.value * 3f;
            PerfCuller.Register(this);
        }

        static Sprite Make(string[] rows, Color32 cloth)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[h - 1 - y][x];
                    px[y * w + x] = ch == '#' ? new Color32(92, 62, 40, 255) : ch == 'o' ? cloth : ch == 'w' ? new Color32(255, 214, 90, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(1f / w * 0.5f, 0f), 16f);
        }

        void Update()
        {
            _t += Time.deltaTime * 5f;
            _sr.sprite = _frames[(int)_t % _frames.Length];
        }
    }
}
