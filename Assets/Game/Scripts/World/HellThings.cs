using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>A stone that floats over the ground, slowly.</summary>
    public class Hover : MonoBehaviour
    {
        public float ph, high = 0.18f; Vector3 _at; void Start() { _at = transform.position; PerfCuller.Register(this); }
        void Update() => transform.position = _at + new Vector3(0, Mathf.Round((0.35f + Mathf.Sin(Time.time * 1.1f + ph) * high) * 16f) / 16f, 0);
    }

    /// <summary>A plant of Hell: it opens when you come near and shakes off embers.</summary>
    public class HellPlant : MonoBehaviour
    {
        public Sprite[] f; SpriteRenderer _sr; float _k; bool _was; void Start() { _sr = GetComponent<SpriteRenderer>(); PerfCuller.Register(this); }
        void Update()
        {
            var p = PlayerController.Current; if (p == null || f == null || f.Length == 0) return; bool near = ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < 5f;
            if (near && !_was) Motes.Burst((Vector2)transform.position + Vector2.up * 0.6f, new Color(1f, 0.5f, 0.3f), 5, 1.2f); _was = near;
            _k = Mathf.MoveTowards(_k, near ? f.Length - 1 : 0, Time.deltaTime * 9f); _sr.sprite = f[Mathf.RoundToInt(_k)];
        }
    }

    /// <summary>A soul that wanders among the graves and slips away from you.</summary>
    public class AmbientSoul : MonoBehaviour
    {
        public float ph; public bool drifting; float _t; Vector2 _home, _off; SpriteRenderer _sr;
        /// <summary>drifting: one of the soul tide: it goes north, and the hero can catch it.</summary>
        public static AmbientSoul Spawn(Transform root, Vector2 at, bool drifting)
        {
            var g = PackFx.Play("HellFx/alma", at, new Color(1f, 1f, 1f, 0f), 1f, 7f, 7); if (g == null) return null; g.transform.SetParent(root, true); var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; var s = g.AddComponent<AmbientSoul>(); s.ph = Random.value * 9f; s.drifting = drifting; return s;
        }
        void Start() { _home = transform.position; _sr = GetComponent<SpriteRenderer>(); if (!drifting) PerfCuller.Register(this); }
        void Update()
        {
            var p = PlayerController.Current; if (p == null) return; Vector2 at = transform.position, d = at - (Vector2)p.transform.position; float t = Time.time * 0.4f + ph;
            if (drifting)
            {
                _t += Time.deltaTime; at += new Vector2(Mathf.Sin(t * 2f) * 0.7f - 0.5f, 0.75f) * Time.deltaTime; transform.position = at; _sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(_t, 11f - _t)) * 0.9f); if (_t > 11f) { Destroy(gameObject); return; }
                if (_t > 0.6f && d.magnitude < 1f) { Motes.Gather(p.Body, new Color(0.6f, 1f, 0.95f), 14, 1.4f, 0.4f); Sfx.Play("heal", 0.4f); if (Random.value < 0.35f) Pickup.GrantOrDrop("alma_perdida", 1, at); else p.health.Heal(1 + GameManager.State.level / 20); Destroy(gameObject); } return;
            }
            _off = Vector2.Lerp(_off, d.sqrMagnitude < 9f ? d.normalized * 3f : Vector2.zero, Time.deltaTime * 1.5f); Vector2 to = _home + _off + new Vector2(Mathf.Sin(t) * 1.6f, Mathf.Sin(t * 1.7f) * 0.7f + 0.6f);
            _sr.flipX = to.x < at.x; transform.position = to; _sr.color = new Color(1, 1, 1, Mathf.Lerp(0.3f, 0.85f, 0.5f + 0.5f * Mathf.Sin(t * 2.3f)) * Mathf.Clamp01(d.magnitude / 2.5f));
        }
    }

    /// <summary>A lever that puts a broken bridge back, once and for ever.</summary>
    public class HellLever : Interactable
    {
        public string flag; public List<Vector2Int> bridge = new List<Vector2Int>();
        void Start() => Show();
        public override bool CanInteract => !GameManager.State.Has(flag);
        void Show() { var f = PackFx.Frames("HellFx/palanca"); if (f.Length > 1) GetComponent<SpriteRenderer>().sprite = f[GameManager.State.Has(flag) ? 1 : 0]; }
        public override void Interact(PlayerController p)
        {
            if (!GameManager.State.Set(flag)) return; Show(); Sfx.Play("gate", 0.8f); CameraFollow.Shake(0.5f, 0.07f); UIRoot.TitleCard("EL PUENTE SE LEVANTA", "LAS PIEDRAS RECUERDAN SU SITIO"); HellDimension.Rebuild(this); GameManager.AutoSave();
        }
    }

    /// <summary>A cage with a soul in it.</summary>
    public class HellCage : Interactable
    {
        public string flag; float _near;
        public static int Open(PlayerState s) { int n = 0; foreach (var f in s.flags) if (f.StartsWith("hell_cage_")) n++; return n; }
        public override void Interact(PlayerController p)
        {
            if (!GameManager.State.Set(flag)) return; Vector2 at = transform.position; Destroy(GetComponent<SpriteAnim>()); var f = PackFx.Frames("HellFx/jaula_abierta"); if (f.Length > 0) GetComponent<SpriteRenderer>().sprite = f[0];
            Sfx.Play("chest", 0.8f); PackFx.Play("HellFx/alma", at + Vector2.up, Color.white, 1.4f, 7f, 95); Motes.Burst(at + Vector2.up, new Color(0.5f, 1f, 0.95f), 18, 2.4f); HellDimension.Souls_(1, at); Progression.AddXP(30 + GameManager.State.level * 3);
            UIRoot.Toast($"UN ALMA LIBRE · {Open(GameManager.State)} DE 12", 2.4f); Quests.Refresh(); GameManager.AutoSave(); Destroy(this);
        }
    }

    /// <summary>An altar where eight souls and some of your blood buy something that lasts. Each altar answers once.</summary>
    public class HellSacrifice : Interactable
    {
        public const int Price = 8; public string flag;
        public override void Interact(PlayerController p)
        {
            var s = GameManager.State; if (s.Has(flag)) { UIRoot.ShowDialog("EL ALTAR YA HA COMIDO. LA SANGRE SECA DIBUJA TU NOMBRE."); return; }
            WorldUI.Choice("Altar de sacrificio", $"Pide {Price} almas perdidas y un tercio de tu sangre. Lo que da, lo da para siempre. Llevas {s.InBag("alma_perdida")}.",
                new[] { "Un corazón más", "Un punto de habilidad", "Marcharse" }, new Action[] { () => Pay(p, 0), () => Pay(p, 1), WorldUI.CloseAll }, HomeArt.Icon("alma_perdida"));
        }
        public bool Pay(PlayerController p, int what)
        {
            var s = GameManager.State; WorldUI.CloseAll(); if (s.Has(flag)) return false; if (!s.Consume("alma_perdida", Price, false)) { Sfx.Play("error", 0.6f); UIRoot.Toast($"NECESITAS {Price} ALMAS PERDIDAS", 2f); return false; }
            s.Set(flag); if (what == 0) { s.altarHearts++; s.RecalcHP(false); } else s.altarPoints++; s.hp = Mathf.Max(1, s.hp - s.maxHP / 3); p.health.Init(s.maxHP, s.hp);
            Vector2 at = transform.position; Motes.Gather(at + Vector2.up * 1.5f, new Color(1f, 0.3f, 0.3f), 24, 2.4f, 0.9f); TerrainFx.Crack(at + Vector2.down, 1f); CameraFollow.Shake(0.8f, 0.1f); Sfx.Play("boss_phase", 0.8f);
            UIRoot.TitleCard(what == 0 ? "TU CORAZÓN PESA MÁS" : "SABES ALGO QUE NO APRENDISTE", what == 0 ? "+2 DE VIDA MÁXIMA" : "+1 PUNTO DE HABILIDAD"); GameManager.AutoSave(); return true;
        }
    }

    /// <summary>A portal between Hell and the Earth. It sleeps until you feed it three souls from the side of Hell; its twin waits near a
    /// town of the Earth. Four of them: a quick way in and out.</summary>
    public class HellRift : Interactable
    {
        public const int Price = 3; public char region; public bool earth, wanderer; SpriteRenderer _sr; Sprite[] _on, _off; LightGlow _glow; float _t; bool _used;
        static readonly Dictionary<char, HellRift> Twins = new Dictionary<char, HellRift>(); static readonly Dictionary<char, string> Where = new Dictionary<char, string>();
        public static string Flag(char r) => "hell_rift_" + r; public bool Awake_ => wanderer || GameManager.State != null && GameManager.State.Has(Flag(region));
        public static HellRift Twin(char r) => Twins.TryGetValue(r, out var t) && t ? t : null; public static IEnumerable<HellRift> Earthly { get { foreach (var t in Twins.Values) if (t) yield return t; } }
        public static bool AwakeAt(Vector2 at) { foreach (char r in "DFKM") { var h = HellDimension.Rift(r); if (h && ((Vector2)h.transform.position - at).sqrMagnitude < 4f) return h.Awake_; } return false; }
        public static string TownOf(char r) => Where.TryGetValue(r, out var n) ? n : "LA TIERRA";

        public static HellRift Spawn(Transform root, char region, Vector2 at, bool earth)
        {
            var go = new GameObject((earth ? "EarthRift_" : "HellRift_") + region); go.transform.SetParent(root, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(3.2f, 0.7f); bc.offset = new Vector2(0, 0.5f); var r = go.AddComponent<HellRift>(); r.region = region; r.earth = earth; r.promptHeight = 3.6f; r._sr = sr; r._on = PackFx.Frames("HellFx/portal"); r._off = PackFx.Frames("HellFx/portal_dormido");
            r._glow = LightGlow.Attach(go.transform, new Vector2(0, 1.8f), 4f, new Color(1f, 0.4f, 0.2f), 0.2f, true); r.Look(); return r;
        }
        public static HellRift Wanderer(Transform root, Vector2 at) { var r = Spawn(root, '?', at, false); r.wanderer = true; r.name = "WanderingRift"; return r; }

        /// <summary>The four twins of the Earth, each in the outskirts of a town.</summary>
        public static void PlaceEarth(WorldInfo wi)
        {
            Twins.Clear(); Where.Clear(); if (wi == null || !wi.IsWorld) return; var towns = new List<MapDB.PlaceDef>(); foreach (var t in MapDB.Places) if (t.kind == "town") towns.Add(t); if (towns.Count == 0) return;
            towns.Sort((a, b) => a.Center.x.CompareTo(b.Center.x)); var root = new GameObject("HellRifts").transform; Physics2D.SyncTransforms(); int k = 0;
            foreach (char r in "DFKM")
            {
                var t = towns[Mathf.Min(towns.Count - 1, (k++ * 2 + 1) * towns.Count / 8)]; bool put = false;
                for (int i = 0; i < 420 && !put; i++)
                {
                    float a = i * 2.4f + k, d = 15f + i * 0.045f; Vector2 at = t.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; bool ok = wi.TownAt(at) == null || i > 300;
                    for (float x = -2.4f; x <= 2.4f && ok; x += 0.8f) for (float y = -2f; y <= 1.6f && ok; y += 0.9f) { var q = at + new Vector2(x, y); if (!wi.Walkable(q) || Fishing.Water(q)) ok = false; }
                    if (!ok || Physics2D.OverlapBox(at + new Vector2(0, 0.4f), new Vector2(5f, 3.6f), 0) != null) continue; put = true; Twins[r] = Spawn(root, r, at, true); Where[r] = t.title;
                }
                if (!put) Debug.LogWarning("[HellRift] no room near " + t.id);
            }
        }

        void Look() { var f = Awake_ ? _on : _off; if (f != null && f.Length > 0) _sr.sprite = f[(int)(_t * 9f) % f.Length]; if (_glow) _glow.strength = Awake_ ? 0.85f : 0.2f; }
        protected override void Update()
        {
            base.Update(); _t += Time.deltaTime; if (!FramePacing.Every(3)) return; Look();
            if (Awake_ && Random.value < 0.25f && _sr.isVisible) Motes.One((Vector2)transform.position + new Vector2(Random.Range(-1f, 1f), Random.Range(0.3f, 3f)), Vector2.up * 0.8f, new Color(1f, 0.55f, 0.25f), 0.8f, 1.4f);
        }

        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            if (wanderer) { Wander(p); return; }
            if (!Awake_)
            {
                if (earth) { UIRoot.ShowDialog("UN ARCO DE PIEDRA NEGRA, TIBIO AL TACTO. NO SE ABRE DESDE ESTE LADO: ALGUIEN TIENE QUE DESPERTARLO EN EL INFIERNO."); return; }
                WorldUI.Choice("Portal dormido", $"Tres cuencos vacíos ante el arco. Si despierta, unirá este lugar con {TownOf(region)}, en la Tierra. Llevas {s.InBag("alma_perdida")} almas.", new[] { $"Ofrecer {Price} almas perdidas", "Dejarlo dormir" }, new Action[] { () => Wake(), WorldUI.CloseAll }, HomeArt.Icon("alma_perdida")); return;
            }
            if (earth) { HellDimension.EnterAt(region); return; }
            var twin = Twin(region); if (twin == null) { UIRoot.Toast("AL OTRO LADO NO HAY NADA", 2f); return; }
            WorldUI.Choice("Portal", $"Al otro lado huele a hierba. Cruza a {UIRoot.Pretty(TownOf(region))}; el arco seguirá abierto para volver.", new[] { "Cruzar a la Tierra", "Quedarse" }, new Action[] { () => { WorldUI.CloseAll(); HellDimension.Leave((Vector2)twin.transform.position + Vector2.down * 1.5f, TownOf(region)); }, WorldUI.CloseAll });
        }
        public bool Wake()
        {
            var s = GameManager.State; WorldUI.CloseAll(); if (Awake_) return true; if (!s.Consume("alma_perdida", Price, false)) { Sfx.Play("error", 0.6f); UIRoot.Toast($"NECESITAS {Price} ALMAS PERDIDAS", 2f); return false; }
            s.Set(Flag(region)); Look(); Motes.Gather((Vector2)transform.position + Vector2.up * 1.8f, new Color(1f, 0.5f, 0.2f), 30, 3f, 0.8f); CameraFollow.Shake(0.8f, 0.09f); Sfx.Play("hell_portal", 1f); UIRoot.TitleCard("EL PORTAL DESPIERTA", "AHORA UNE EL INFIERNO CON " + TownOf(region)); Quests.Refresh(); GameManager.AutoSave(); return true;
        }
        /// <summary>The wandering portal: a hidden room nobody found, or a prize with a guard.</summary>
        void Wander(PlayerController p)
        {
            if (_used) return; _used = true; var to = HellDimension.Unopened(); if (to != null) { GameManager.Travel(to.Value + Vector2.down, Vector2.up, () => UIRoot.TitleCard("UN LUGAR SIN PUERTAS", "PARA SALIR, ROMPE EL MURO")); return; }
            Chest.SpawnTreasure((Vector2)transform.position + Vector2.down * 1.5f); UIRoot.TitleCard("EL PORTAL ESCUPE UN COFRE", "Y SE CIERRA"); Destroy(gameObject, 0.4f);
        }
    }

    /// <summary>A bell of Hell: nobody rings it; it tolls when something is coming.</summary>
    public class HellBell : MonoBehaviour
    {
        static readonly System.Collections.Generic.List<HellBell> All = new System.Collections.Generic.List<HellBell>(); public Sprite[] f; float _ring; SpriteRenderer _sr; void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this); void Awake() => _sr = GetComponent<SpriteRenderer>();
        public static void Toll() { var p = PlayerController.Current; if (p == null) return; float best = 40f; foreach (var b in All) { b._ring = 5f; best = Mathf.Min(best, Vector2.Distance(b.transform.position, p.transform.position)); } Sfx.Play("bell", Mathf.Lerp(0.8f, 0.25f, best / 40f)); }
        void Update() { if (f == null || f.Length < 4) return; _ring = Mathf.Max(0f, _ring - Time.deltaTime); int[] seq = { 0, 1, 2, 1, 0, 3, 3, 0 }; _sr.sprite = _ring > 0f ? f[seq[(int)(Time.time * 9f) % seq.Length] % f.Length] : f[0]; }
    }

    /// <summary>The great volcano: smoke all the time, and with its mood faster fire, sparks and rocks thrown to the sky.</summary>
    public class VolcanoLife : MonoBehaviour
    {
        public SpriteAnim anim; public LightGlow glow; public Vector2 mouth; float _smoke, _rock; void Start() { PerfCuller.Register(this); }
        void Update()
        {
            int m = HellDimension.VolcanoState; if (anim) anim.fps = 4f + m * 3f; if (glow) glow.strength = 0.6f + 0.12f * m + 0.12f * Mathf.Sin(Time.time * (1.4f + m)); Vector2 at = (Vector2)transform.position + mouth;
            if (Time.time > _smoke) { _smoke = Time.time + 1.1f - m * 0.26f; var g = PackFx.Play("HellFx/humo", at + new Vector2(Random.Range(-0.8f, 0.8f), 0.6f), new Color(1f, 1f, 1f, 0.85f), 0.9f + Random.value * (0.5f + m * 0.3f), 2.6f + Random.value * 1.6f, 8); if (g) g.AddComponent<SmokeRise>().v = new Vector2(Random.Range(0.1f, 0.9f), 1f + Random.value * 0.7f + m * 0.3f); }
            if (m > 0 && Time.time > _rock) { _rock = Time.time + Random.Range(2.4f, 5f) / m; for (int i = 0; i < 1 + m; i++) { var g = PackFx.Play("HellFx/bomba", at, Color.white, 0.6f + Random.value * 0.5f, 12f, 9); if (g == null) break; var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; g.AddComponent<ThrownEmber>().v = new Vector2(Random.Range(-4f, 4f), Random.Range(5f, 8f + m)); } Motes.Burst(at, new Color(1f, 0.6f, 0.2f), 8 + m * 6, 3f + m); if (m > 1) Sfx.PlayAt("bomb", at, 0.3f); }
        }
    }
    public class SmokeRise : MonoBehaviour { public Vector2 v; float _t; SpriteRenderer _s; void Awake() => _s = GetComponent<SpriteRenderer>(); void Update() { _t += Time.deltaTime; v.x += Mathf.Sin(_t * 1.3f + v.y * 5f) * 0.3f * Time.deltaTime; transform.position += (Vector3)(v * Time.deltaTime); transform.localScale *= 1f + 0.22f * Time.deltaTime; } }
    public class ThrownEmber : MonoBehaviour { public Vector2 v; float _t; void Update() { _t += Time.deltaTime; v.y -= 9f * Time.deltaTime; transform.position += (Vector3)(v * Time.deltaTime); if (Random.value < 0.25f) Motes.One(transform.position, -v * 0.1f, new Color(1f, 0.6f, 0.25f), 0.4f, 0.1f, true); if (_t > 1.9f) { Motes.Burst(transform.position, new Color(1f, 0.5f, 0.2f), 6, 2f); Destroy(gameObject); } } }
    /// <summary>Something that hangs: chains, cages, signs of iron. The wind of the storms makes it swing more, and the hero brushing past.</summary>
    public class Swinging : MonoBehaviour { public float ph, reach = 3f; void Start() => PerfCuller.Register(this); void Update() { var p = PlayerController.Current; float push = p && Vector2.Distance(p.transform.position, transform.position) < 1.2f ? 6f : 0f; transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * (1.1f + ph * 0.05f) + ph) * (reach + push + 7f * HellDimension.Power)); } }
}
