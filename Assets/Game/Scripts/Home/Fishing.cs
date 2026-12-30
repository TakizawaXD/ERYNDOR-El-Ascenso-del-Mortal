using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Fishing (v2.0, done again 2026-12-29 so that it looks like fishing): by the water, E with the rod in the bag (or the rod from the bar).
    /// He raises the rod and casts, the float flies and lands, a shadow comes, noses the bait, and takes it: "¡PICA!", E or attack at once. Then the rod
    /// bends while he brings it in and the fish leaps out into his hands. What bites depends on the land and on the hour. Walking, or a blow, pulls the
    /// line in. Rod, line, float, rings and shadow are drawn pixel by pixel on one small picture, at the size of the hero's own pixels.</summary>
    public class Fishing : MonoBehaviour
    {
        public static bool Active { get; private set; }
        /// <summary>Tests: the next bite comes at once.</summary>
        public static float BiteDelay = -1f;
        /// <summary>What is going on (tests): lanza, espera, pica, recoge, saca.</summary>
        public static string Stage { get; private set; } = "";

        const float Reach = 3.4f, Far = 4.4f;

        /// <summary>Where the float would land: ahead, or else the nearest water around him.</summary>
        static bool Spot(PlayerController p, float reach, bool aheadOnly, out Vector2 dir, out Vector2 at)
        {
            Vector2 me = p.transform.position, f = Combat.Snap4(p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down); dir = f; at = me; float best = 99f;
            foreach (var d in new[] { f, new Vector2(f.y, f.x), -new Vector2(f.y, f.x), -f })
            {
                float first = 0.6f; while (first <= reach && !Water(me + d * first)) first += 0.2f;
                if (first <= reach && first + (d == f ? -1.5f : 0f) < best)
                {
                    float last = first; while (last < Far && Water(me + d * (last + 0.2f))) last += 0.2f;
                    if (last - first >= 0.3f) { best = first + (d == f ? -1.5f : 0f); dir = d; at = me + d * Mathf.Min(last - 0.2f, Mathf.Max(first + 1.3f, 2.6f)); }
                }
                if (aheadOnly) break;
            }
            return best < 99f;
        }

        /// <summary>E by the water with nothing else to use: true if he starts to fish.</summary>
        public static bool Offer(PlayerController p) => !Active && !Mount.Riding && GameManager.State.InBag("cana") > 0 && Spot(p, 2f, false, out _, out _) && TryStart(p);

        public static bool TryStart(PlayerController p)
        {
            if (Active) return false;
            if (!Spot(p, Reach, false, out var dir, out var at)) { UIRoot.Toast("ACÉRCATE AL AGUA PARA PESCAR", 1.8f); Sfx.Play("error", 0.6f); return false; }
            if (Mount.Riding) Mount.Current.Dismount();
            new GameObject("Fishing").AddComponent<Fishing>().Begin(p, dir, at); return true;
        }

        public static bool Water(Vector2 at)
        {
            var wi = WorldInfo.Current; if (wi == null || wi.terrainRows == null || Interior.Current != null) return false;
            int x = Mathf.FloorToInt(at.x), r = wi.height - 1 - Mathf.FloorToInt(at.y);
            return wi.Cell(x, r) is char t && t != '\0' && "wOs".IndexOf(t) >= 0;
        }

        // ---------------------------------------------------------------- the picture
        const int N = 192, Ox = 96, Oy = 88; Texture2D _tex; Color32[] _px; SpriteRenderer _sr; Sprite _pic; float _drawn;
        static readonly Color32 Ink = new Color32(31, 26, 26, 255), Wood = new Color32(146, 92, 48, 255), Tip = new Color32(206, 160, 96, 255), Grip = new Color32(92, 52, 34, 255),
            Thread = new Color32(232, 236, 244, 190), Red = new Color32(214, 52, 48, 255), Pale = new Color32(244, 240, 228, 255), Foam = new Color32(214, 238, 248, 210), Dark = new Color32(14, 34, 58, 120);
        /// <summary>The hands and the sleeve of each figure, in the colours of its own drawing.</summary>
        static readonly Dictionary<string, (Color32 hand, Color32 dark, Color32 sleeve)> Arms = new Dictionary<string, (Color32, Color32, Color32)>
        {
            ["Soldier"] = (new Color32(84, 118, 124, 255), new Color32(56, 84, 94, 255), new Color32(96, 24, 50, 255)),
            ["HeroKnight"] = (new Color32(158, 174, 188, 255), new Color32(96, 112, 130, 255), new Color32(110, 126, 142, 255)),
            ["HeroCrusader"] = (new Color32(158, 174, 188, 255), new Color32(96, 112, 130, 255), new Color32(212, 212, 212, 255)),
            ["HeroBerserker"] = (new Color32(112, 130, 146, 255), new Color32(74, 92, 108, 255), new Color32(66, 92, 112, 255)),
            ["HeroAxeKnight"] = (new Color32(112, 130, 146, 255), new Color32(74, 92, 108, 255), new Color32(66, 92, 112, 255)),
            ["HeroMercenary"] = (new Color32(112, 130, 148, 255), new Color32(78, 92, 110, 255), new Color32(86, 56, 34, 255)),
            ["HeroMercenaryLeather"] = (new Color32(186, 156, 110, 255), new Color32(142, 112, 76, 255), new Color32(86, 56, 34, 255)),
            ["HeroArchmage"] = (new Color32(246, 214, 196, 255), new Color32(222, 170, 148, 255), new Color32(52, 58, 150, 255)),
            ["HeroSorceress"] = (new Color32(246, 214, 196, 255), new Color32(222, 170, 148, 255), new Color32(92, 46, 140, 255)),
            ["HeroWizard"] = (new Color32(246, 214, 196, 255), new Color32(222, 170, 148, 255), new Color32(70, 58, 160, 255)),
            ["HeroSwordswoman"] = (new Color32(246, 214, 196, 255), new Color32(222, 170, 148, 255), new Color32(98, 118, 132, 255)),
            ["HeroPriestess"] = (new Color32(246, 214, 196, 255), new Color32(222, 170, 148, 255), new Color32(74, 112, 150, 255)),
            ["HeroRanger"] = (new Color32(112, 116, 114, 255), new Color32(76, 80, 80, 255), new Color32(150, 40, 30, 255)),
            ["KnightSamurai"] = (new Color32(240, 208, 190, 255), new Color32(200, 150, 130, 255), new Color32(84, 20, 26, 255)),
        };
        Color32 _hand, _handDark, _sleeve;
        PlayerController _p; Vector2 _dir, _base; float _angle = 45f, _bend, _sag = 5f, _sunk; Vector2 _float; bool _hasFloat, _hasFish; Vector2 _fish, _heading = Vector2.right;
        readonly List<(Vector2 at, float t)> _rings = new List<(Vector2, float)>();

        void Dot(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < N && y < N) _px[y * N + x] = c; }
        Vector2Int Pix(Vector2 world) => new Vector2Int(Ox + Mathf.RoundToInt((world.x - _base.x) * 16f), Oy + Mathf.RoundToInt((world.y - _base.y) * 16f));
        static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, float k) => Vector2.Lerp(Vector2.Lerp(a, b, k), Vector2.Lerp(b, c, k), k);
        void Ring(Vector2 at) => _rings.Add((at, Time.time));

        void Draw(bool now = false)
        {
            if (!now && Time.time - _drawn < 0.03f) return; _drawn = Time.time; System.Array.Clear(_px, 0, _px.Length);
            if (_hasFish)                                                        // the shadow under the water: a body, a tail that beats
            {
                var f = Pix(_fish); Vector2 h = _heading.normalized, s = new Vector2(-h.y, h.x); float beat = Mathf.Sin(Time.time * 9f);
                for (int i = -6; i <= 5; i++) { float w = i < -4 ? 2f : i < -2 ? 0.6f : i > 3 ? 1f : 2f; for (float j = -w; j <= w; j += 0.5f) { var q = h * i + s * (j + (i < -2 ? beat * (-i - 2) * 0.4f : 0f)); Dot(f.x + Mathf.RoundToInt(q.x), f.y + Mathf.RoundToInt(q.y * 0.7f), Dark); } }
            }
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                float k = (Time.time - _rings[i].t) / 0.9f; if (k >= 1f) { _rings.RemoveAt(i); continue; }
                var c = Pix(_rings[i].at); float r = 2f + k * 8f; var col = Foam; col.a = (byte)(210 * (1f - k));
                for (int a = 0; a < 40; a++) { if (k > 0.45f && a % 5 == 0) continue; float t = a * Mathf.PI / 20f; Dot(c.x + Mathf.RoundToInt(Mathf.Cos(t) * r), c.y + Mathf.RoundToInt(Mathf.Sin(t) * r * 0.5f), col); }
            }
            // the rod, held in both hands at the height of the chest and beside the body, never in front of the hips
            Vector2 fwd = _dir.y > 0.5f ? new Vector2(0.75f, 0.5f) : _dir.y < -0.5f ? new Vector2(-0.85f, -0.4f) : _dir, hand = _dir.y > 0.5f ? new Vector2(4, 8) : _dir.y < -0.5f ? new Vector2(-4, 7) : new Vector2(_dir.x * 4, 7); hand.y += Mathf.Clamp01((_angle - 60f) / 40f) * 3f;
            float an = _angle * Mathf.Deg2Rad; Vector2 way = (fwd * Mathf.Cos(an) + Vector2.up * Mathf.Sin(an)).normalized, h0 = new Vector2(Ox, Oy) + hand + ((Vector2)_p.transform.position - _base) * 16f, fl = Pix(_float);
            Vector2 mid = h0 + way * 12f, tip = h0 + way * 20f; if (_hasFloat) tip += ((Vector2)fl - tip).normalized * 9f * _bend;
            if (_hasFloat)
            {
                Vector2 top = new Vector2(fl.x, fl.y + 2), low = (tip + top) / 2f + Vector2.down * _sag; int n = Mathf.CeilToInt((top - tip).magnitude) + 4;
                for (int i = 0; i <= n; i++) { var q = Curve(tip, low, top, i / (float)n); Dot(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), Thread); }
            }
            for (int pass = 0; pass < 2; pass++) for (int i = -4; i <= 44; i++)
            {
                var q = i < 0 ? h0 + way * i * 0.5f : Curve(h0, mid, tip, i / 44f); int x = Mathf.RoundToInt(q.x), y = Mathf.RoundToInt(q.y);
                if (pass == 1) { Dot(x, y, i < 14 ? Grip : i < 30 ? Wood : Tip); continue; }
                Dot(x + 1, y, Ink); Dot(x - 1, y, Ink); Dot(x, y + 1, Ink); Dot(x, y - 1, Ink);
            }
            // his own arms and hands (the drawing of his body leaves them to the rod: Skins/(figure)Cana), one behind the other on the grip
            Vector2 chest = new Vector2(Ox, Oy) + ((Vector2)_p.transform.position - _base) * 16f + new Vector2(hand.x > 0 ? 1 : -1, 6);
            for (int n = 1; n >= 0; n--)
            {
                Vector2 q = h0 + way * (n * 3f), from = chest + new Vector2(n * (hand.x > 0 ? 2 : -2), n); int len = Mathf.CeilToInt((q - from).magnitude * 1.5f) + 1;
                for (int k = 0; k <= len; k++) { var a = Vector2.Lerp(from, q, k / (float)len); int ax = Mathf.RoundToInt(a.x), ay = Mathf.RoundToInt(a.y); Dot(ax, ay, _sleeve); if (n == 0) Dot(ax, ay - 1, Ink); }
                int x = Mathf.RoundToInt(q.x), y = Mathf.RoundToInt(q.y); Dot(x - 1, y - 1, Ink); Dot(x, y - 2, Ink); Dot(x + 1, y - 2, Ink); Dot(x + 2, y - 1, Ink); Dot(x, y, _hand); Dot(x + 1, y, _hand); Dot(x, y - 1, _handDark); Dot(x + 1, y - 1, _handDark);
            }
            if (_hasFloat)
            {
                int sink = Mathf.RoundToInt(_sunk); string[] a = { ".krk.", "krrrk", "krrrk", "kwwwk", ".kwk." };
                for (int y = 0; y < 5; y++) { int yy = 3 - y - sink; if (yy < -1) continue; for (int x = 0; x < 5; x++) { char c = a[y][x]; if (c != '.') Dot(Mathf.RoundToInt(fl.x) + x - 2, Mathf.RoundToInt(fl.y) + yy, c == 'k' ? Ink : c == 'r' ? Red : Pale); } }
            }
            _tex.SetPixels32(_px); _tex.Apply(false);
        }

        void Begin(PlayerController p, Vector2 dir, Vector2 at)
        {
            Active = true; _p = p; _dir = dir; _base = p.transform.position; p.Face(dir); p.Sheathe(true); if (!Arms.TryGetValue(KnightClass.Get(GameManager.State.Look)?.Skin ?? "", out var own)) own = Arms["HeroSwordswoman"]; _hand = own.hand; _handDark = own.dark; _sleeve = own.sleeve;
            _tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "pesca" }; _px = new Color32[N * N];
            _pic = Sprite.Create(_tex, new Rect(0, 0, N, N), new Vector2((float)Ox / N, (float)Oy / N), 16, 0, SpriteMeshType.FullRect);
            _sr = new GameObject("rod").AddComponent<SpriteRenderer>(); _sr.transform.SetParent(transform, false); _sr.transform.position = _base; _sr.sprite = _pic; _sr.sortingLayerID = p.BodyRenderer.sortingLayerID; _sr.sortingOrder = 41;
            StartCoroutine(Run(at));
        }
        void OnDestroy() { if (_p && _p.Sheathed) _p.Sheathe(); Active = false; Stage = ""; if (_pic) Destroy(_pic); if (_tex) Destroy(_tex); }

        bool Gone(int hp) => _p == null || _p.health.IsDead || _p.health.hp < hp || Vector2.Distance(_p.transform.position, _base) > 0.35f;
        static bool Pull => GameInput.Interact || GameInput.Attack;
        static string NameOf(string id) => (CraftDB.Get(id)?.name ?? id).ToUpperInvariant();

        IEnumerator Run(Vector2 at)
        {
            int hp = _p.health.hp; string id = null; bool quick = BiteDelay >= 0;
            // up and back, and forward: the float flies
            Stage = "lanza"; _p.AbilityLock(0.55f, "Interact"); _p.Face(_dir);
            for (float t = 0; t < 0.3f; t += Time.deltaTime) { _angle = Mathf.Lerp(45f, 110f, Mathf.SmoothStep(0, 1, t / 0.3f)); Draw(); yield return null; }
            Sfx.Play("swing_light", 0.6f); _hasFloat = true; Vector2 from = _base + new Vector2(_dir.x * -0.4f, 1.6f);
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                float k = t / 0.5f; _angle = Mathf.Lerp(110f, 18f, Mathf.Min(1f, k * 2.4f)); _sag = -3f; _float = Vector2.Lerp(from, at, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.1f; Draw(); yield return null;
                if (_p == null) { Destroy(gameObject); yield break; }
            }
            _float = at; Ring(at); Fx.Spawn(FxKind.Splash, at); Sfx.PlayAt("splash", at, 0.45f);
            // the wait: a shadow comes, noses it once or twice, and takes it
            Stage = "espera"; float bite = Time.time + (quick ? BiteDelay : Random.Range(2.6f, 6.5f) * WorldEvents.FishMul), start = Time.time, nibble = 99999f, dip = -9f; int nibbles = quick ? 0 : Random.Range(1, 3); if (!quick) nibble = bite - 0.6f * nibbles - 0.4f;
            Vector2 side = Quaternion.Euler(0, 0, Random.value < 0.5f ? 65f : -65f) * _dir; Vector2 far = at + side * 2f; if (!Water(far)) far = at + _dir * 1.2f; if (!Water(far)) far = at; float nextRing = Time.time + 1.2f;
            while (true)
            {
                if (Gone(hp)) { UIRoot.Toast("RECOGES EL SEDAL", 1.1f); break; }
                float left = bite - Time.time; _angle = Mathf.MoveTowards(_angle, 38f, Time.deltaTime * 90f); _sag = Mathf.MoveTowards(_sag, 6f, Time.deltaTime * 20f);
                _hasFish = left < 2.2f && far != at; if (_hasFish) { float k = Mathf.SmoothStep(0, 1, 1f - Mathf.Clamp01((left - 0.3f) / 1.9f)); var was = _fish; _fish = Vector2.Lerp(far, at + (far - at).normalized * 0.35f, k); _heading = at - far; }
                if (Time.time >= nibble && nibbles > 0) { nibbles--; nibble = Time.time + 0.6f; dip = Time.time; Ring(at); Sfx.PlayAt("wade", at, 0.25f); }
                _sunk = Time.time - dip < 0.16f ? 1f : Mathf.Sin((Time.time - start) * 2.4f) > 0.3f ? 0f : 0.6f;
                if (Time.time >= nextRing) { nextRing = Time.time + 1.7f; Ring(at); }
                Draw(); yield return null;
                if (Time.time - start > 0.4f && Pull && left > 0) { UIRoot.Toast(_hasFish ? "DEMASIADO PRONTO: SE ASUSTÓ" : "RECOGES EL SEDAL", 1.2f); Sfx.Play("cancel", 0.6f); break; }
                if (Time.time < bite) continue;
                // it takes it
                Stage = "pica"; _sunk = 4f; Ring(at); Fx.Spawn(FxKind.Splash, at); Sfx.PlayAt("splash", at, 0.9f); UIRoot.Popup(at + Vector2.up * 0.8f, "¡PICA!", new Color(1f, 0.9f, 0.4f)); if (TouchControls.Active) TouchControls.Vibrate(60);
                float t0 = Time.time; bool hooked = false;
                while (Time.time - t0 < 1.3f && !Gone(hp)) { _bend = 0.35f + Mathf.Sin(Time.time * 26f) * 0.12f; _sag = 0f; _sunk = 3f + Mathf.Sin(Time.time * 26f); if (Mathf.Repeat(Time.time - t0, 0.3f) < Time.deltaTime) Ring(at); Draw(); if (Pull) { hooked = true; break; } yield return null; }
                if (!hooked) { if (!Gone(hp)) { UIRoot.Toast("SE HA ESCAPADO", 1.4f); Sfx.Play("cancel", 0.6f); } break; }
                var wi = WorldInfo.Current; id = Homestead.FishFor(wi != null ? wi.RegionAt(_p.transform.position) : 'a', DayNight.IsNight, new System.Random(Random.Range(0, 1 << 30))); break;
            }
            if (id != null)
            {
                // he brings it in: the rod bends, the fish pulls to one side and the other
                Stage = "recoge"; _hasFish = true; float time = id == "pez_dorado" ? 2.2f : id == "trucha" ? 1f : 1.5f, splash = 0; Vector2 across = new Vector2(-_dir.y, _dir.x), near = at; for (float d = 0.6f; d < Far; d += 0.2f) if (Water(_base + _dir * d)) { near = _base + _dir * Mathf.Min(d + 0.3f, Vector2.Distance(at, _base)); break; }
                for (float t = 0; t < time; t += Time.deltaTime)
                {
                    if (Gone(hp)) { UIRoot.Toast("SE HA SOLTADO", 1.2f); id = null; break; }
                    float k = t / time, pull = Mathf.Sin(t * 7f); _float = Vector2.Lerp(at, near, k * k) + across * pull * 0.4f * (1f - k); _sunk = 3f; _fish = _float - _dir * 0.1f; _heading = across * Mathf.Cos(t * 7f) + _dir * 0.4f;
                    _angle = 58f + Mathf.Sin(t * 9f) * 8f; _bend = 0.7f + Mathf.Abs(pull) * 0.3f; _sag = 0f; if (t >= splash) { splash = t + 0.28f; Ring(_float); Fx.Spawn(FxKind.Splash, _float); Sfx.PlayAt("wade", _float, 0.5f); }
                    Draw(); yield return null;
                }
            }
            if (id != null)
            {
                // out of the water, through the air, into his hands
                Stage = "saca"; _hasFish = _hasFloat = false; _bend = 0f; Ring(_float); Fx.Spawn(FxKind.Splash, _float); Sfx.Play("splash", 0.9f); _p.AbilityLock(0.45f, "Interact"); _p.Face(_dir);
                var g = new GameObject("fish").AddComponent<SpriteRenderer>(); g.transform.SetParent(transform, false); g.sprite = GameAssets.I ? GameAssets.I.MatIcon(CraftDB.Get(id).icon) : null; g.sortingLayerID = _sr.sortingLayerID; g.sortingOrder = 42; Vector2 a = _float, b = _base + Vector2.up * 1.75f;
                for (float t = 0; t < 0.5f && _p; t += Time.deltaTime) { float k = t / 0.5f; _angle = Mathf.Lerp(58f, 105f, k); g.transform.position = Vector2.Lerp(a, b, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.9f; g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(k * 8f) * 45f); Draw(); yield return null; }
                if (_p)
                {
                    g.transform.position = b; g.transform.rotation = Quaternion.identity; _sr.enabled = false; Land(id); UIRoot.Popup(b + Vector2.up * 0.5f, NameOf(id), id == "pez_dorado" ? new Color(1f, 0.85f, 0.3f) : Color.white);
                    for (float t = 0; t < 0.8f && _p; t += Time.deltaTime) { g.transform.position = (Vector2)_p.transform.position + Vector2.up * 1.75f; yield return null; }
                }
            }
            else { Stage = "saca"; _hasFish = _hasFloat = false; _bend = 0; for (float t = 0; t < 0.18f && _p; t += Time.deltaTime) { _angle = Mathf.Lerp(38f, 75f, t / 0.18f); Draw(); yield return null; } }
            Destroy(gameObject);
        }

        void Land(string id)
        {
            var s = GameManager.State; s.fishCaught++; Album.Note("pez", id); Sfx.Play(id == "pez_dorado" ? "victory" : "pickup", 0.6f);
            Pickup.GrantOrDrop(id, 1, _p.transform.position); s.AddXpSafe(4 + (id == "pez_dorado" ? 30 : 0));
        }
    }
}
