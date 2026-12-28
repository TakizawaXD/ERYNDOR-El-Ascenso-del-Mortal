using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The capitals are guarded from outside (2026-12-26): two patrols on foot, with the flag, walk around the walls; two on horseback ride
    /// a wider ring, where the beasts begin; riders flank the gate and sentries stand along the way. All in the colours of their flag and
    /// each with a temper (GuardSoul). The patrols go on walking when nobody looks; only those near the hero have a body.</summary>
    public class RealmPatrol : MonoBehaviour
    {
        const float Show = 30f, Hide = 40f, Near = 62f;
        class Ring { public readonly List<Vector2> way = new List<Vector2>(); public readonly List<float> at = new List<float>(); public bool closed; public float Len => at.Count > 0 ? at[at.Count - 1] : 0; }
        class Party { public Ring ring; public float s, dir = 1, halt, greet; public bool horse; public int n, seed; public readonly List<Walker> folk = new List<Walker>(); }
        class Sentry { public Vector2 at, face; public bool horse; public int seed; public Walker w; }
        class City { public RealmLand.Land land; public bool ready, seen; public readonly List<Party> parties = new List<Party>(); public readonly List<Sentry> posts = new List<Sentry>(); }
        readonly Dictionary<string, City> _cities = new Dictionary<string, City>(); WorldInfo _of; float _next, _chat; Vector2 _was;
        public static RealmPatrol I { get; private set; }
        void Awake() { I = this; }
        void OnDestroy() { Clear(); if (I == this) I = null; }

        static bool Outdoors => WorldSim.Awake_ && RealmLand.Built && Interior.Current == null && !WorldInfo.PlayerUnderground && !Beyond.Inside && !GameManager.Ended;
        IEnumerable<Walker> Bodies() { foreach (var c in _cities.Values) { foreach (var p in c.parties) foreach (var w in p.folk) yield return w; foreach (var s in c.posts) if (s.w) yield return s.w; } }
        void Clear() { foreach (var c in _cities.Values) { foreach (var p in c.parties) Dismiss(p); foreach (var s in c.posts) if (s.w) { s.w.Return(); s.w = null; } } }
        static void Dismiss(Party p) { foreach (var w in p.folk) if (w) w.Return(); p.folk.Clear(); }

        void Update()
        {
            var wi = WorldInfo.Current; if (wi != _of) { StopAllCoroutines(); _cities.Clear(); _of = wi; } if (GameManager.Paused) return; if (!Outdoors) { if (Time.time > _next + 3f && !GameManager.Transitioning) { _next = Time.time; Clear(); } return; }
            if (Time.time < _next) return; float dt = Mathf.Min(1f, Time.time - _next + 0.2f); _next = Time.time + 0.2f; Vector2 hero = PlayerController.Current.transform.position; bool jump = (hero - _was).sqrMagnitude > 200f || Time.timeSinceLevelLoad < 3f; _was = hero;
            for (int k = 0; k < Realms.All.Length; k++)
            {
                var d = Realms.All[k]; bool close = RealmCity.Gap(k, hero) < Near; if (!_cities.TryGetValue(d.id, out var c)) { if (!close) continue; c = new City { land = RealmLand.Of(d) }; _cities[d.id] = c; if (c.land != null) StartCoroutine(Plan(c)); }
                if (!c.ready) continue; bool now = jump || !c.seen; c.seen = true; foreach (var p in c.parties) March(c, p, hero, now, dt); foreach (var s in c.posts) Stand(c, s, hero, now);
            }
            if (Time.time > _chat) { _chat = Time.time + Random.Range(4f, 8f); Chatter(hero); }
        }

        // ------------------------------------------------------------ on the round
        static Vector2 On(Ring r, float s)
        {
            float L = r.Len; if (r.closed) s = Mathf.Repeat(s, L); else s = Mathf.Clamp(s, 0, L); int i = r.at.BinarySearch(s); if (i < 0) i = ~i; if (i <= 0) return r.way[0]; if (i >= r.way.Count) return r.way[r.way.Count - 1];
            return Vector2.Lerp(r.way[i - 1], r.way[i], Mathf.InverseLerp(r.at[i - 1], r.at[i], s));
        }
        static void Turn(Party p) { if (!p.ring.closed) { if (p.s >= p.ring.Len) { p.s = p.ring.Len; p.dir = -1; } else if (p.s <= 0) { p.s = 0; p.dir = 1; } } else p.s = Mathf.Repeat(p.s, p.ring.Len); }
        void March(City c, Party p, Vector2 hero, bool jump, float dt)
        {
            p.folk.RemoveAll(w => !w || !w.gameObject.activeSelf); float pace = p.horse ? 2.7f : 1.3f;
            if (p.folk.Count == 0)
            {
                p.s += p.dir * pace * dt; Turn(p); Vector2 at = On(p.ring, p.s); if ((at - hero).sqrMagnitude > Show * Show || !jump && Walker.OnScreen(at, 0.2f)) return;
                for (int i = 0; i < p.n; i++) { Vector2 q = On(p.ring, p.s - p.dir * i * (p.horse ? 2f : 1.2f)); if (Walker.Open(q)) Rent(c, p, q, i, pace); } return;
            }
            var lead = p.folk[0]; bool far = true, fight = false; foreach (var w in p.folk) { if (((Vector2)w.transform.position - hero).sqrMagnitude < Hide * Hide) far = false; if (w.Fighting) { fight = true; if (w.soul != null) w.soul.fought = true; } } if (far) { Dismiss(p); return; }
            if (fight) return; foreach (var w in p.folk) { w.home = w.transform.position; if (w.soul != null && w.soul.fought) { w.soul.fought = false; if (Random.value < 0.6f) w.Say(w.soul.After()); } }
            // somebody they know comes close: they rein in and greet
            if (Time.time > p.greet) foreach (var w in p.folk) if (w.Near(p.horse ? 2.6f : 2.2f)) { p.greet = Time.time + 28f; p.halt = Time.time + 5f; if (w.soul != null) w.Say(w.soul.Hail(), 3.2f); break; }
            foreach (var w in p.folk) w.busy = Time.time < p.halt; if (Time.time < p.halt) return;
            Vector2 to = On(p.ring, p.s); for (int k = 0; k < 6 && ((Vector2)lead.transform.position - to).magnitude < 2.2f; k++) { p.s += p.dir * 1f; Turn(p); to = On(p.ring, p.s); } foreach (var w in p.folk) if (w.Stuck) w.Slip();
            foreach (var w in p.folk) w.face = to - (Vector2)lead.transform.position; lead.follow = null; lead.Goal = to; for (int i = 1; i < p.folk.Count; i++) p.folk[i].follow = p.folk[i - 1].transform;
        }
        void Rent(City c, Party p, Vector2 at, int i, float pace)
        {
            string realm = c.land.def.id; int seed = p.seed + i; var w = Walker.Rent(RealmUniform.Knight(seed * 5 + i, p.horse ? RealmUniform.Riders : null), at, "Guardia", "patrulla"); if (w == null) return;
            w.Uniform(realm); GuardSoul.Enlist(w, realm, seed, null, p.horse ? "Guardia a caballo" : i == 0 ? "Portaestandarte" : "Guardia de la ronda"); w.speed = pace; w.march = true; w.followGap = p.horse ? 2f : 1.25f; w.leash = p.horse ? 18f : 14f; w.damage += p.horse ? 2 : 1;
            if (p.horse) { w.sight += 2f; w.Ride(realm); } else if (i == 0) RealmUniform.Banner(w, realm); p.folk.Add(w);
        }
        void Stand(City c, Sentry s, Vector2 hero, bool jump)
        {
            if (s.w && !s.w.gameObject.activeSelf) s.w = null; float d = (s.at - hero).magnitude;
            if (s.w == null)
            {
                if (d > Show - 2f || !jump && Walker.OnScreen(s.at, 0.1f)) return; Vector2 at = s.at; for (int k = 0; k < 40 && !Walker.Open(at, 0.3f); k++) at = s.at + (Vector2)(Quaternion.Euler(0, 0, k * 45f) * Vector2.right) * (0.6f + k / 8 * 0.7f); if (!Walker.Open(at, 0.3f)) return;
                string realm = c.land.def.id; s.w = Walker.Rent(RealmUniform.Knight(s.seed * 3, s.horse ? RealmUniform.Riders : null), at, "Guardia", "guardia"); if (s.w == null) return; s.w.Uniform(realm); GuardSoul.Enlist(s.w, realm, s.seed, null, s.horse ? "Guardia a caballo" : "Centinela"); s.w.face = s.face; if (s.horse) { s.w.speed = 2.6f; s.w.damage += 2; s.w.Ride(realm); } return;
            }
            if (((Vector2)s.w.transform.position - hero).magnitude > Hide) { s.w.Return(); s.w = null; return; }
            var w = s.w; if (w.Fighting) { if (w.soul != null) w.soul.fought = true; return; } if (w.soul != null && w.soul.fought) { w.soul.fought = false; w.Say(w.soul.After()); }
            if (w.Goal == null && ((Vector2)w.transform.position - w.home).sqrMagnitude > 0.6f) w.Goal = w.home;
            if (w.soul != null && Time.time > w.soul.next && w.Near(3f)) { w.soul.next = Time.time + Random.Range(24f, 40f); w.Say(w.soul.Hail(), 3f); }
        }

        /// <summary>Two guards side by side have something to say to each other; one alone talks to the wall.</summary>
        void Chatter(Vector2 hero)
        {
            var near = new List<Walker>(); foreach (var w in Bodies()) if (w && w.soul != null && !w.Fighting && w.Near(9f)) near.Add(w); if (near.Count == 0) return; var a = near[Random.Range(0, near.Count)]; if (Random.value > 0.55f * a.soul.temper.chat) return;
            var b = near.Find(w => w != a && ((Vector2)w.transform.position - (Vector2)a.transform.position).sqrMagnitude < 25f); if (b != null) StartCoroutine(TownCrowd.Chat(a, b, GuardSoul.Exchange(a.soul, b.soul))); else a.Say(a.soul.Mutter());
        }

        // ------------------------------------------------------------ the rounds are found on the ground itself
        /// <summary>The way around a capital at some distance from its walls: only over ground that can be reached on foot from the gate.</summary>
        IEnumerator Plan(City c)
        {
            var l = c.land; int salt = 100 + l.def.Index * 100; var inner = new Ring(); var outer = new Ring(); yield return Trace(l, 8f, inner);
            foreach (float off in new[] { 24f, 18f, 30f, 14f }) { var r = new Ring(); yield return Trace(l, off, r); if (r.closed || r.Len > outer.Len * 1.15f) outer = r; if (outer.closed && outer.Len > 380f) break; }        // the widest ring that goes all the way round
            void Send(Ring r, int n, bool horse, float where, float dir, int seed) { if (r.Len > 20f) c.parties.Add(new Party { ring = r, n = n, horse = horse, s = r.Len * where, dir = dir, seed = salt + seed }); }
            Send(inner, 3, false, 0.02f, 1, 0); Send(inner, 3, false, 0.52f, 1, 5); Send(outer, 3, true, 0.1f, -1, 10); Send(outer, 2, true, 0.6f, -1, 15); Send(inner, 2, true, 0.27f, -1, 20);
            foreach (float x in new[] { -4.5f, 4.5f }) c.posts.Add(new Sentry { at = l.gate + new Vector2(x, -4f), face = new Vector2(-x, 0), horse = true, seed = salt + (x < 0 ? 30 : 31) });
            for (int i = 0; i * 34f < inner.Len; i++) { Vector2 at = On(inner, i * 34f + 9f); if ((at - l.gate).magnitude > 9f) c.posts.Add(new Sentry { at = at + (l.city.center - at).normalized, face = Combat.Snap4(at - l.city.center), seed = salt + 40 + i }); }
            c.ready = true; Debug.Log($"[Reinos] guardia de {l.def.id}: ronda {inner.Len:0} ({inner.closed}), jinetes {outer.Len:0} ({outer.closed}), {c.posts.Count} puestos");
        }
        IEnumerator Trace(RealmLand.Land l, float off, Ring ring)
        {
            var wi = WorldInfo.Current; const int M = 38; int x0 = l.cx - M, y0 = Mathf.FloorToInt(l.city.yMin) - M, w = RealmLand.CW + 2 * M, h = RealmLand.CH + 2 * M; var ok = new bool[w * h]; var from = new int[w * h];
            for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) ok[y * w + x] = wi.Walkable(new Vector2(x0 + x + 0.5f, y0 + y + 0.5f)); if (y % 24 == 23) yield return null; }
            var wide = new bool[w * h]; for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++) { int i = y * w + x; wide[i] = ok[i] && ok[i - 1] && ok[i + 1] && ok[i - w] && ok[i + w]; } yield return null;
            Vector2 P(int i) => new Vector2(x0 + i % w + 0.5f, y0 + i / w + 0.5f); int C(Vector2 p) => (Mathf.FloorToInt(p.y) - y0) * w + Mathf.FloorToInt(p.x) - x0; var q = new Queue<int>(); var step = new[] { 1, -1, w, -w };
            int Snap(Vector2 p, bool[] free, int reach) { int bx = Mathf.FloorToInt(p.x) - x0, by = Mathf.FloorToInt(p.y) - y0, best = -1; float bd = float.MaxValue; for (int dy = -reach; dy <= reach; dy++) for (int dx = -reach; dx <= reach; dx++) { int x = bx + dx, y = by + dy; if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1 || !free[y * w + x]) continue; float d = dx * dx + dy * dy; if (d < bd) { bd = d; best = y * w + x; } } return best; }
            var land = new bool[w * h]; int s0 = Snap(l.gate + Vector2.down * 3f, wide, 8); if (s0 < 0) yield break; land[s0] = true; q.Enqueue(s0); while (q.Count > 0) { int i = q.Dequeue(); foreach (int d in step) if (wide[i + d] && !land[i + d]) { land[i + d] = true; q.Enqueue(i + d); } } yield return null;
            // stones along the ideal rectangle, moved to the nearest ground that is really there
            var r = new Rect(l.city.x - off, l.city.y - off, l.city.width + 2 * off, l.city.height + 2 * off); var stones = new List<int>(); float per = 2 * (r.width + r.height); int n = Mathf.RoundToInt(per / 11f);
            for (int k = 0; k < n; k++) { float t = per * k / n; Vector2 p = t < r.width ? new Vector2(r.xMin + t, r.yMin) : t < r.width + r.height ? new Vector2(r.xMax, r.yMin + t - r.width) : t < 2 * r.width + r.height ? new Vector2(r.xMax - (t - r.width - r.height), r.yMax) : new Vector2(r.xMin, r.yMax - (t - 2 * r.width - r.height)); int i = Snap(p, land, 9); if (i >= 0 && (stones.Count == 0 || stones[stones.Count - 1] != i)) stones.Add(i); }
            if (stones.Count < 3) yield break; var legs = new List<List<Vector2>>(); int broken = -1;
            for (int k = 0; k < stones.Count; k++) { int a = stones[k], b = stones[(k + 1) % stones.Count]; var leg = Leg(a, b); legs.Add(leg); if (leg == null) broken = k; if (k % 2 == 1) yield return null; }
            // the longest stretch without a gap (all of it: a closed ring)
            int start = broken + 1, bestAt = 0, bestN = legs.Count; if (broken >= 0) { bestN = 0; int run = 0; for (int k = 0; k < legs.Count; k++) { if (legs[(start + k) % legs.Count] == null) { run = 0; continue; } run++; if (run > bestN) { bestN = run; bestAt = (start + k - run + 1) % legs.Count; } } }
            ring.closed = broken < 0; for (int k = 0; k < bestN; k++) foreach (var p in legs[(bestAt + k) % legs.Count]) { if (ring.way.Count > 0 && (ring.way[ring.way.Count - 1] - p).sqrMagnitude < 0.01f) continue; ring.at.Add(ring.way.Count == 0 ? 0 : ring.Len + (p - ring.way[ring.way.Count - 1]).magnitude); ring.way.Add(p); }

            List<Vector2> Leg(int a, int b)
            {
                float straight = (P(a) - P(b)).magnitude; int most = Mathf.CeilToInt(straight * 3f + 24f); System.Array.Clear(from, 0, from.Length); q.Clear(); from[a] = a + 1; q.Enqueue(a); int left = q.Count, deep = 0;
                while (q.Count > 0 && from[b] == 0) { int i = q.Dequeue(); foreach (int d in step) if (land[i + d] && from[i + d] == 0) { from[i + d] = i + 1; q.Enqueue(i + d); } if (--left == 0) { left = q.Count; if (++deep > most) break; } }
                if (from[b] == 0) return null; var cells = new List<Vector2>(); for (int i = b; ; i = from[i] - 1) { cells.Add(P(i)); if (i == a) break; } cells.Reverse();
                var way = new List<Vector2> { cells[0] }; int at = 0; while (at < cells.Count - 1) { int to = at + 1; for (int k = Mathf.Min(cells.Count - 1, at + 14); k > at + 1; k--) if (Free(cells[at], cells[k])) { to = k; break; } way.Add(cells[to]); at = to; } return way;
            }
            bool Free(Vector2 a, Vector2 b) { float len = (b - a).magnitude; for (float t = 0.4f; t < len; t += 0.4f) if (!land[C(a + (b - a) / len * t)]) return false; return true; }
        }

        // ------------------------------------------------------------ for tests
        public (int foot, int horse, int still, bool ready) Count(string realm) { if (!_cities.TryGetValue(realm, out var c)) return default; int f = 0, h = 0, s = 0; foreach (var p in c.parties) if (p.horse) h += p.folk.Count; else f += p.folk.Count; foreach (var x in c.posts) if (x.w) s++; return (f, h, s, c.ready); }
        public IEnumerable<(Vector2 at, bool horse, float len)> Rounds(string realm) { if (_cities.TryGetValue(realm, out var c)) foreach (var p in c.parties) yield return (p.folk.Count > 0 ? (Vector2)p.folk[0].transform.position : On(p.ring, p.s), p.horse, p.ring.Len); }
        public IEnumerable<Walker> All => Bodies();
    }
}
