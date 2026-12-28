using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The sea of the Earth (2026-12-25). The shader (Woods/WaterGround) paints depth, currents, swell and foam; this one
    /// decides how rough it is (the wind and the weather) and puts on it what lives there: waves that break on the coast,
    /// whirlpools, boats that pass, fish that leap, and what the storms wash ashore. In a storm the great waves reach
    /// the shallows and throw back whoever stands there: the water draws back first.</summary>
    public class SeaLife : MonoBehaviour
    {
        public static SeaLife Current { get; private set; }
        /// <summary>0 calm .. 1 storm.</summary>
        public static float Swell { get; private set; } = 0.25f;
        public static float Storm { get; private set; }
        /// <summary>Tests: a fixed sea (below 0: the weather decides).</summary>
        public static float Force = -1f;
        /// <summary>How much of the sea there is around the hero (0..1), for the ambience.</summary>
        public static float Near { get; private set; }
        static readonly int StateId = Shader.PropertyToID("_SeaState");
        WorldInfo _wi; float _nextLook, _nextWave, _nextWhirl, _nextBoat, _nextFish, _nextBig; readonly List<Vector2> _coast = new List<Vector2>(), _open = new List<Vector2>(); readonly List<GameObject> _live = new List<GameObject>(); bool _stormy; SeaChest _chest; public static int BigWaves;
        public int Alive { get { _live.RemoveAll(g => g == null); return _live.Count; } }

        public static void Ensure(WorldInfo wi)
        {
            if (wi == null || !wi.IsWorld || Current != null) return; var g = new GameObject("SeaLife"); g.transform.SetParent(wi.transform, false); Current = g.AddComponent<SeaLife>(); Current._wi = wi;
        }
        void OnDestroy() { if (Current == this) { Current = null; Near = 0f; } }
        bool Sea(Vector2 p) { int x = Mathf.FloorToInt(p.x), row = _wi.height - 1 - Mathf.FloorToInt(p.y); return _wi.Cell(x, row) == 'O'; }
        bool Clear(Vector2 p, int r) { for (int a = -r; a <= r; a += 2) for (int b = -r; b <= r; b += 2) if (!Sea(p + new Vector2(a, b))) return false; return true; }
        Vector2 ToLand(Vector2 p) { Vector2 v = Vector2.zero; for (int k = 0; k < 16; k++) { float a = k * Mathf.PI / 8f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); for (float r = 2f; r <= 8f; r += 2f) if (!Sea(p + d * r)) { v += d / r; break; } } return v.sqrMagnitude > 0.001f ? v.normalized : Vector2.zero; }

        void Update()
        {
            var cam = Camera.main; var p = PlayerController.Current; if (cam == null || p == null || _wi == null || _wi.terrainRows == null) return; var w = WeatherSystem.Current;
            float want = Force >= 0f ? Force : w == null ? 0.25f : w.Weather == WeatherSystem.Sky.Storm ? 1f : w.Weather == WeatherSystem.Sky.Windy ? 0.62f : w.Weather == WeatherSystem.Sky.Rain ? 0.5f : w.Weather == WeatherSystem.Sky.Fog ? 0.12f : 0.26f + 0.08f * Mathf.Sin(Time.time * 0.02f);
            Swell = Mathf.MoveTowards(Swell, want, Time.deltaTime * (Force >= 0f ? 2f : 0.05f)); Storm = Mathf.InverseLerp(0.7f, 1f, Swell); Shader.SetGlobalVector(StateId, new Vector4(Swell, 1f, Mathf.Clamp01(Swell * 1.2f - 0.1f), Storm));
            if (Storm > 0.6f) _stormy = true; Vector2 pp = p.transform.position; bool here = !Beyond.Inside;
            if (Time.time > _nextLook) { _nextLook = Time.time + 1.2f; Look(cam); Near = here ? Mathf.Clamp01((_open.Count + _coast.Count) / 40f) : 0f; }
            if (!here || GameManager.Paused || _open.Count + _coast.Count == 0) return;
            if (Time.time > _nextWave && _coast.Count > 0) { _nextWave = Time.time + Mathf.Lerp(1.7f, 0.45f, Swell); Wave(_coast[Random.Range(0, _coast.Count)], false); }
            if (Storm > 0.4f && !SeaVoyage.On && Time.time > _nextBig && _wi.InShallows(pp)) { _nextBig = Time.time + Random.Range(4f, 7f); StartCoroutine(Big(p)); }
            if (Time.time > _nextWhirl && _open.Count > 0) { _nextWhirl = Time.time + Random.Range(14f, 26f) * (1.2f - Swell * 0.7f); var at = _open[Random.Range(0, _open.Count)]; if (Clear(at, 4)) { var g = Loop("HellFx/remolino", at, 7f, -94); if (g) { g.AddComponent<SeaDrift>().Set(Vector2.zero, 16f, false); if ((at - pp).sqrMagnitude < 200f) Sfx.PlayAt("sea_splash", at, 0.4f); } } }
            if (Time.time > _nextBoat && _open.Count > 0) { _nextBoat = Time.time + Random.Range(30f, 60f); if (Storm < 0.3f) Boat(); }
            if (Time.time > _nextFish && _open.Count > 0) { _nextFish = Time.time + Random.Range(3f, 8f); var at = _open[Random.Range(0, _open.Count)]; var g = new GameObject("fish"); g.transform.SetParent(transform, false); g.AddComponent<SeaFish>().at = at; _live.Add(g); }
            if (_stormy && Storm < 0.2f) { _stormy = false; Wash(pp); }
        }

        /// <summary>Cells of sea on the screen and a little beyond: the coast and the open water.</summary>
        void Look(Camera cam)
        {
            _coast.Clear(); _open.Clear(); float h = cam.orthographicSize + 4f, w = h * cam.aspect + 2f; Vector2 c = cam.transform.position;
            for (float y = -h; y <= h; y += 2f) for (float x = -w; x <= w; x += 2f) { var at = new Vector2(Mathf.Floor(c.x + x) + 0.5f, Mathf.Floor(c.y + y) + 0.5f); if (!Sea(at)) continue; bool edge = false; for (int k = 0; k < 4 && !edge; k++) { var d = k == 0 ? Vector2.up : k == 1 ? Vector2.down : k == 2 ? Vector2.left : Vector2.right; if (!Sea(at + d * 3f)) edge = true; } (edge ? _coast : _open).Add(at); }
        }
        GameObject Loop(string sheet, Vector2 at, float fps, int order) { if (Alive > 34) return null; var g = PackFx.Play(sheet, at, new Color(1f, 1f, 1f, 0f), 1f, fps, order); if (g == null) return null; var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; g.transform.SetParent(transform, true); _live.Add(g); return g; }
        void Wave(Vector2 at, bool big)
        {
            var to = ToLand(at); if (to == Vector2.zero) return; var g = Loop("HellFx/ola", at - to * 2.6f, 8f, -93); if (g == null) return; float s = big ? 1.9f : Mathf.Lerp(0.6f, 1.25f, Swell) * Random.Range(0.75f, 1.15f); g.transform.localScale = new Vector3(s, s, 1);
            g.AddComponent<SeaDrift>().Set(to * (big ? 3.6f : Mathf.Lerp(0.9f, 1.9f, Swell)), big ? 1.6f : 2.9f, true);
        }
        System.Collections.IEnumerator Big(PlayerController p)
        {
            Vector2 at = p.transform.position, to = Vector2.zero; float near = 99f; for (int k = 0; k < 16; k++) { float a = k * Mathf.PI / 8f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); for (float r = 1f; r <= 7f; r += 1f) if (Sea(at + d * r)) { if (r < near) { near = r; to = -d; } break; } } if (near > 90f) yield break;
            UIRoot.Popup(at + Vector2.up * 2f, "EL MAR SE RETIRA…", new Color(0.7f, 0.92f, 1f)); Sfx.PlayAt("sea_wave", at, 0.8f); for (float t = 0; t < 1.3f; t += Time.deltaTime) { if (Random.value < 0.4f) Motes.One(at + Random.insideUnitCircle * 2f, -to * 2f, new Color(0.8f, 0.95f, 1f, 0.8f), 0.5f, 0.1f, false); yield return null; }
            for (int i = -1; i <= 1; i++) Wave(at - to * 1.5f + new Vector2(-to.y, to.x) * (i * 2.4f), true); BigWaves++; CameraFollow.Shake(0.3f, 0.07f); yield return new WaitForSeconds(0.55f);
            if (p == null || !_wi.InShallows(p.transform.position) || (at - (Vector2)p.transform.position).sqrMagnitude > 16f) yield break; Motes.Burst(p.Body, new Color(0.85f, 0.96f, 1f), 26, 4f); p.health.Damage(new DamageInfo { amount = 1 + GameManager.State.level / 20, source = Team.Enemy, direction = to, knockback = 11f, heavy = true, ranged = true }); StatusFx.Apply(p.health, "hipotermia", 3f, true);
        }
        void Boat()
        {
            var art = SouthLands.Art("South/Structures/boat"); if (art == null || art.Length == 0) return; for (int i = 0; i < 12; i++) { var at = _open[Random.Range(0, _open.Count)]; if (!Clear(at, 6)) continue; var root = new GameObject("SailingBoat"); root.transform.SetParent(transform, false); root.transform.position = at; var g = new GameObject("hull"); g.transform.SetParent(root.transform, false); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = art[0]; sr.sortingOrder = -60; g.AddComponent<Bob>(); bool left = Random.value < 0.5f; sr.flipX = left; root.AddComponent<SeaBoat>().Set(this, left ? -0.9f : 0.9f, sr); _live.Add(root); return; }
        }
        static SeaLife _one; void OnEnable() => _one = this;
        /// <summary>Is there sea at this point?</summary>
        public static bool Wet(Vector2 p) => _one != null && _one._wi != null && _one._wi.terrainRows != null && _one.Sea(p);
        public bool Room(Vector2 at) => Clear(at, 2);
        /// <summary>What the storm leaves on the coast: a chest in the shallows nearest to the hero.</summary>
        public SeaChest Wash(Vector2 pp)
        {
            if (_chest != null) return _chest; for (int r = 3; r < 26; r++) for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12f; Vector2 at = pp + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; at = new Vector2(Mathf.Floor(at.x) + 0.5f, Mathf.Floor(at.y) + 0.5f); int row = _wi.height - 1 - Mathf.FloorToInt(at.y); if (!_wi.InShallows(at) || !WorldInfo.ShoreCell(Cell, Mathf.FloorToInt(at.x), row)) continue; var g = Loop("HellFx/tesoro", at, 5f, 0); if (g == null) return null; g.GetComponent<SpriteRenderer>().color = Color.white; _chest = g.AddComponent<SeaChest>(); LightGlow.Attach(g.transform, Vector2.up * 0.4f, 1.8f, new Color(1f, 0.9f, 0.5f), 0.6f, true); UIRoot.Toast("LA TORMENTA HA TRAÍDO ALGO A LA ORILLA", 2.6f); return _chest; }
            return null;
        }
        char Cell(int x, int row) => _wi.Cell(x, row) is char c && c != '\0' ? c : 'O';
    }

    /// <summary>Something on the water that moves, fades in and out, and ends in foam if it was a wave.</summary>
    public class SeaDrift : MonoBehaviour
    {
        Vector2 _v; float _life, _t; bool _breaks; SpriteRenderer _sr; public void Set(Vector2 v, float life, bool breaks) { _v = v; _life = life; _breaks = breaks; _sr = GetComponent<SpriteRenderer>(); }
        void Update()
        {
            if (_sr == null) return; _t += Time.deltaTime; if (_breaks && _t < _life - 0.45f && !SeaLife.Wet((Vector2)transform.position + _v.normalized * 0.6f)) _t = _life - 0.45f;      // it dies on the sand
            transform.position += (Vector3)(_v * Time.deltaTime); _sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(_t * 2.2f, (_life - _t) * 1.8f)));
            if (_t < _life) return; if (_breaks) for (int i = 0; i < 5; i++) Motes.One((Vector2)transform.position + new Vector2(Random.Range(-0.9f, 0.9f), 0.1f), _v * 0.3f + Vector2.up * Random.Range(0.5f, 1.4f), new Color(0.88f, 0.97f, 1f, 0.9f), 0.45f, 0.09f, false); Destroy(gameObject);
        }
    }
    /// <summary>A fishing boat that goes by and leaves a wake; it turns when it runs out of sea.</summary>
    public class SeaBoat : MonoBehaviour
    {
        SeaLife _sea; float _v, _t, _wake; SpriteRenderer _sr; public void Set(SeaLife s, float v, SpriteRenderer sr) { _sea = s; _v = v; _sr = sr; _sr.color = new Color(1, 1, 1, 0); }
        void Update()
        {
            _t += Time.deltaTime; Vector2 at = transform.position; if (!_sea.Room(at + new Vector2(Mathf.Sign(_v) * 5f, 0))) { _v = -_v; _sr.flipX = _v < 0; if (!_sea.Room(at + new Vector2(Mathf.Sign(_v) * 5f, 0))) _t = Mathf.Max(_t, 68f); } transform.position = at + new Vector2(_v * (1f + SeaLife.Swell) * Time.deltaTime, 0);
            _sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(_t, (70f - _t) * 0.5f))); if (_t > 70f) { Destroy(gameObject); return; } if (Time.time > _wake) { _wake = Time.time + 0.16f; Motes.One(at + new Vector2(-Mathf.Sign(_v) * 1.4f, -0.3f + Random.Range(-0.2f, 0.2f)), new Vector2(-_v * 0.5f, Random.Range(-0.25f, 0.25f)), new Color(0.85f, 0.95f, 1f, 0.8f), 1.1f, 0.1f, false); }
        }
    }
    /// <summary>A fish leaps: an arc of silver and two rings.</summary>
    public class SeaFish : MonoBehaviour
    {
        public Vector2 at; float _t; bool _in; Vector2 _v; void Start() { _v = new Vector2(Random.value < 0.5f ? -1.6f : 1.6f, 3.2f); Motes.Ring(at, new Color(0.85f, 0.96f, 1f), 8, 0.8f); }
        void Update() { _t += Time.deltaTime; Vector2 q = at + new Vector2(_v.x * _t, _v.y * _t - 4.6f * _t * _t); Motes.One(q, Vector2.zero, new Color(0.75f, 0.86f, 0.95f, 1f), 0.09f, 0.16f, false); if (_t < 0.7f) return; Motes.Ring(q, new Color(0.85f, 0.96f, 1f), 10, 1f); Destroy(gameObject); }
    }
    /// <summary>The chest that the storm brought: a pearl, coins, sometimes iron.</summary>
    public class SeaChest : Interactable
    {
        void Awake() => promptHeight = 1.1f;
        public override void Interact(PlayerController p) { var at = (Vector2)transform.position; Pickup.GrantOrDrop("perla_abisal", 1, at); if (Random.value < 0.5f) Pickup.GrantOrDrop("hierro", 2, at); GameManager.State.coins += 40 + GameManager.State.level * 4; GameManager.State.Set("sea_treasure"); Sfx.Play("coin", 0.9f); Motes.Burst(at + Vector2.up * 0.4f, new Color(1f, 0.92f, 0.6f), 22, 3f); UIRoot.Toast("TESORO DEL MAR", 2f); Destroy(gameObject); }
    }
}
