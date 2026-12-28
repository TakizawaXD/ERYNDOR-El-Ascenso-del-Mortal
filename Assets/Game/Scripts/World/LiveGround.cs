using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The ground answers to the creatures (user, 2026-12-26): ice that slips and covers the shallows, webs that hold you until you cut or burn them, fire
    /// that eats the plants and leaves the earth black, venom that spoils the puddles it touches, clouds of spores and the holes of what digs. Fire
    /// melts ice and burns webs, ice puts fire out, rain does too. One object looks after all of it; never more than Max stains at once.</summary>
    public class LiveGround : MonoBehaviour
    {
        public enum Kind { Ice, Web, Fire, Venom, Spores, Hole }
        public class Patch { public Kind kind; public Vector2 at; public float r, born, until, next; public int dmg; public SpriteRenderer sr; public Sprite[] art; public int frame; public EnemyController owner; }
        public const int Max = 56;
        static readonly string[] File = { "hielo", "tela", "fuego", "veneno", "esporas", "agujero" };
        static readonly float[] Fps = { 0f, 0f, 9f, 5f, 5f, 0f };
        static LiveGround _i; readonly List<Patch> _all = new List<Patch>(); readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>(); float _nextFoes, _nextCut;

        /// <summary>How well the hero's boots hold (1 = firm ground) and how fast they go through it.</summary>
        public static float Grip { get; private set; } = 1f;
        public static float Pace { get; private set; } = 1f;
        public static int Count => _i ? _i._all.Count : 0;
        public static int CountOf(Kind k) { int n = 0; if (_i) foreach (var p in _i._all) if (p.kind == k) n++; return n; }
        /// <summary>The stain of that kind under a point, or null.</summary>
        public static Patch At(Vector2 at, Kind k) { if (_i) foreach (var p in _i._all) if (p.kind == k && Inside(p, at)) return p; return null; }
        static bool Inside(Patch p, Vector2 at) { Vector2 d = at - p.at; d.y *= 1.6f; return d.sqrMagnitude < p.r * p.r; }

        /// <summary>Leaves a stain. Returns null where there is no ground for it.</summary>
        public static Patch Put(Kind k, Vector2 at, float r, float secs, int dmg = 0, EnemyController owner = null)
        {
            var w = WorldInfo.Current; bool water = w != null && w.IsWorld && w.InShallows(at); if (w != null && w.IsWorld && !w.Walkable(at) && !water && k != Kind.Spores) return null;
            if (_i == null) { _i = new GameObject("LiveGround").AddComponent<LiveGround>(); }
            if (water && k == Kind.Fire) { Steam(at); return null; }                                    // water does not burn
            if (water && k == Kind.Venom) { r *= 1.6f; secs *= 1.8f; }                                    // it spreads through the puddle
            if (k == Kind.Fire && _i.Raining(at)) secs *= 0.4f;
            Touch(at, k == Kind.Fire ? Element.Fire : k == Kind.Ice ? Element.Frost : Element.None, r);
            foreach (var o in _i._all) if (o.kind == k && (o.at - at).sqrMagnitude < 0.3f * r * r) { o.until = Mathf.Max(o.until, Time.time + secs); o.r = Mathf.Max(o.r, r); o.dmg = Mathf.Max(o.dmg, dmg); _i.Size(o); return o; }
            if (_i._all.Count >= Max) _i.Drop(0);
            var p = new Patch { kind = k, at = at, r = r, born = Time.time, until = Time.time + secs, next = Time.time + 0.5f, dmg = dmg, owner = owner, art = StripArt.Get("Suelo/" + File[(int)k], 48, 16) };
            p.sr = _i._pool.Count > 0 ? _i._pool.Pop() : _i.New(); p.sr.gameObject.SetActive(true); p.sr.transform.position = at; p.frame = Fps[(int)k] > 0 ? 0 : Random.Range(0, Mathf.Max(1, p.art.Length));
            p.sr.sprite = p.art.Length > 0 ? p.art[p.frame] : null; p.sr.flipX = Random.value < 0.5f; p.sr.sortingOrder = k == Kind.Spores ? 70 : k == Kind.Web ? -26 : k == Kind.Fire ? -24 : -28; _i.Size(p); _i._all.Add(p);
            if (k == Kind.Fire) { TerrainFx.Hit(at + Vector2.up * 0.3f, Element.Fire, r); var g = LightGlow.Attach(p.sr.transform, Vector2.zero, 1.8f, new Color(1f, 0.55f, 0.2f), 0.6f, true); if (g) g.name = "luz"; }
            return p;
        }
        SpriteRenderer New() { var g = new GameObject("stain"); g.transform.SetParent(transform, false); return g.AddComponent<SpriteRenderer>(); }
        void Size(Patch p) => p.sr.transform.localScale = Vector3.one * Mathf.Clamp(Mathf.Round(p.r / 1.25f * 4f) / 4f, 0.5f, 2f);

        /// <summary>A flame or a frost passed over here, whoever sent it: ice melts, webs burn, fires go out.</summary>
        public static void Touch(Vector2 at, Element e, float r)
        {
            if (_i == null || e != Element.Fire && e != Element.Frost) return;
            for (int i = _i._all.Count - 1; i >= 0; i--)
            {
                if (i >= _i._all.Count) continue; var p = _i._all[i]; if ((p.at - at).sqrMagnitude > (p.r + r) * (p.r + r) * 0.6f) continue;
                if (e == Element.Fire && p.kind == Kind.Ice) { Steam(p.at); _i.Drop(i); }
                else if (e == Element.Fire && p.kind == Kind.Spores) { Motes.Burst(p.at, new Color(1f, 0.7f, 0.2f), 16, 3f); _i.Drop(i); }
                else if (e == Element.Fire && p.kind == Kind.Web) { for (int k = 0; k < 14; k++) Motes.One(p.at + Random.insideUnitCircle * p.r, new Vector2(0f, Random.Range(0.6f, 1.6f)), new Color(1f, 0.55f, 0.15f), 0.6f, 2f); Sfx.PlayAt("fireball", p.at, 0.35f); _i.Drop(i); }
                else if (e == Element.Frost && p.kind == Kind.Fire) { Steam(p.at); _i.Drop(i); }
            }
        }
        static void Steam(Vector2 at) { for (int k = 0; k < 10; k++) Motes.One(at + Random.insideUnitCircle * 0.7f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1.2f)), new Color(0.85f, 0.9f, 0.95f, 0.7f), 0.9f, 3f, false); Sfx.PlayAt("splash", at, 0.35f); }

        /// <summary>Something heavy goes through here: crates, bushes, jars and stones break. The marked ones (secret walls, mountain boulders) hold.</summary>
        public static int Smash(Vector2 at, float r)
        {
            int n = Physics2D.OverlapCircle(at, r, ContactFilter2D.noFilter, Buf), broke = 0;
            for (int i = 0; i < n; i++) { var b = Buf[i] ? Buf[i].GetComponentInParent<Breakable>() : null; if (b == null || b.Broken || b.hits > 1 || !string.IsNullOrEmpty(b.onceKey) || b.OnBreak != null) continue; b.Break(); broke++; }
            return broke;
        }
        static readonly Collider2D[] Buf = new Collider2D[32];
        /// <summary>Takes every stain away (tests, travelling).</summary>
        public static void Clear() { if (_i) for (int i = _i._all.Count - 1; i >= 0; i--) _i.Drop(i); Grip = Pace = 1f; }

        void Drop(int i)
        {
            var p = _all[i]; _all.RemoveAt(i); if (p.sr == null) return; for (int c = p.sr.transform.childCount - 1; c >= 0; c--) Destroy(p.sr.transform.GetChild(c).gameObject); p.sr.gameObject.SetActive(false); _pool.Push(p.sr);
        }
        void OnDestroy() { if (_i == this) { _i = null; Grip = Pace = 1f; } }
        bool Raining(Vector2 at) { var ws = WeatherSystem.Current; var w = WorldInfo.Current; return ws != null && ws.Raining && ws.Kind == WeatherSystem.Precip.Rain && w != null && w.IsWorld && !w.Underground(at) && Interior.Current == null; }

        /// <summary>Is that creature at home in it?</summary>
        static bool Immune(EnemyController e, Kind k)
        {
            var s = SpeciesDB.Of(e.typeId); if (e.isBoss || e.Hidden) return true;
            switch (k)
            {
                case Kind.Web: return s.nature == SpeciesDB.Nature.Spider || s.Light;
                case Kind.Ice: return s.home == "hielo" || s.Light;
                case Kind.Fire: return s.home == "igneo" || s.home == "infernal" || e.kind == EnemyKind.Demon;
                case Kind.Venom: case Kind.Spores: return s.home == "hongos" || s.home == "pantano" || s.home == "osario" || s.nature == SpeciesDB.Nature.Stone || ToxicPool.LivesInPoison(e);
                default: return true;
            }
        }

        void Update()
        {
            if (_all.Count == 0) { Grip = Pace = 1f; return; } if (GameManager.Paused) return;
            var h = PlayerController.Current; bool alive = h != null && !h.health.IsDead && !Mount.Riding; Vector2 feet = h ? (Vector2)h.transform.position : new Vector2(-9999, 0); float grip = 1f, pace = 1f;
            bool foes = Time.time >= _nextFoes; if (foes) _nextFoes = Time.time + 0.35f; bool cut = h != null && Time.time - PlayerController.LastSwing < 0.15f && Time.time > _nextCut;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                if (i >= _all.Count) continue; var p = _all[i]; float left = p.until - Time.time; if (left <= 0f || p.sr == null) { Drop(i); continue; }
                float fps = Fps[(int)p.kind]; if (fps > 0f && p.art.Length > 1) { int f = (int)((Time.time - p.born) * fps) % p.art.Length; if (f != p.frame) { p.frame = f; p.sr.sprite = p.art[f]; } }
                float a = Mathf.Min(1f, Mathf.Min(left * 1.2f, (Time.time - p.born) * 5f)); p.sr.color = new Color(1f, 1f, 1f, p.kind == Kind.Spores ? a * 0.75f : a);
                if (p.kind == Kind.Spores) { p.at += new Vector2(Mathf.Sin(p.born * 7f) * 0.25f, 0.06f) * Time.deltaTime; p.sr.transform.position = p.at; }
                if (cut && p.kind == Kind.Web && ((Vector2)h.transform.position + h.facing * 0.8f - p.at).sqrMagnitude < (p.r + 0.4f) * (p.r + 0.4f)) { _nextCut = Time.time + 0.1f; Motes.Burst(p.at, Color.white, 14, 2.5f, false); Sfx.PlayAt("hit", p.at, 0.4f); Drop(i); continue; }
                bool on = alive && Inside(p, feet);
                if (on)
                    switch (p.kind)
                    {
                        case Kind.Ice: grip = Mathf.Min(grip, 0.16f); break;
                        case Kind.Web: pace = Mathf.Min(pace, 0.45f); break;
                        case Kind.Hole: pace = Mathf.Min(pace, 0.6f); break;
                        case Kind.Venom: pace = Mathf.Min(pace, 0.88f); if (Time.time >= p.next) { p.next = Time.time + 1f; Poison.Apply(h.health, 3f, 1); } break;
                        case Kind.Spores: if (Time.time >= p.next) { p.next = Time.time + 1.1f; Poison.Apply(h.health, 3f, 1); StatusFx.Apply(h.health, "asfixia", 2.5f, true); } break;
                        case Kind.Fire: if (Time.time >= p.next) { p.next = Time.time + 0.8f; h.health.Damage(new DamageInfo { amount = Mathf.Max(1, p.dmg), source = Team.Enemy, element = Element.Fire, direction = Vector2.up, ranged = true }); } break;
                    }
                if (foes && p.kind != Kind.Hole)
                    foreach (var e in EnemyController.Active)
                    {
                        if (e == null || e.Asleep || e.health.IsDead || !Inside(p, e.transform.position) || Immune(e, p.kind)) continue;
                        if (p.kind == Kind.Web || p.kind == Kind.Ice) e.Bog(0.6f); else if (p.kind == Kind.Fire) Burning.Apply(e.health, 2f, 1); else Poison.Apply(e.health, 3f, 1);
                    }
                if (p.kind == Kind.Fire && Raining(p.at) && Random.value < Time.deltaTime * 0.5f) { Steam(p.at); Drop(i); }
            }
            Grip = grip; Pace = pace;
        }
    }
}
