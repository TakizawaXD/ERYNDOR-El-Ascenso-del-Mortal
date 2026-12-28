using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A roof in Hell (2026-12-25). "refugio": hides on bones (acid gets through); "cueva": an overhang of rock; "cupula": an
    /// obsidian dome that stops everything. The hero walks under it and the roof turns to glass so that he sees the storm outside.</summary>
    public class HellShelter : MonoBehaviour
    {
        public struct Spot { public Vector2 at; public string kind; }
        /// <summary>Every roof of the map, built or not (the warnings and the map use it).</summary>
        public static readonly List<Spot> Spots = new List<Spot>();
        static readonly List<HellShelter> All = new List<HellShelter>();
        public string kind = "refugio"; public SpriteRenderer roof; public Vector2 half = new Vector2(1.9f, 1.15f); LightGlow _lamp; float _until = -1f;
        public static int Count => All.Count;

        public static HellShelter Spawn(Transform root, string kind, Vector2 at, float seconds = -1f)
        {
            var go = new GameObject("HellShelter_" + kind); go.transform.SetParent(root, false); go.transform.position = at; var s = go.AddComponent<HellShelter>(); s.kind = kind; if (seconds > 0f) s._until = Time.time + seconds; if (kind == "cueva") s.half = new Vector2(2.1f, 1.2f);
            var f = PackFx.Frames("HellFx/" + kind); SpriteRenderer Part(string n, int i, int order, bool sort) { var g = new GameObject(n); g.transform.SetParent(go.transform, false); var sr = g.AddComponent<SpriteRenderer>(); if (f.Length > i) sr.sprite = f[i]; sr.sortingOrder = order; if (sort) sr.spriteSortPoint = SpriteSortPoint.Pivot; return sr; }
            Part("floor", 0, -91, false); s.roof = Part("roof", 1, 60, false); s._lamp = LightGlow.Attach(go.transform, new Vector2(0, 1.2f), 3.4f, kind == "cupula" ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.75f, 0.45f), 0.6f, true);
            foreach (float x in new[] { -1f, 1f }) { var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(0.4f, 0.35f); b.offset = new Vector2(x * (s.half.x + 0.25f), 0.9f); } if (kind != "refugio") { var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(s.half.x * 2f, 0.35f); b.offset = new Vector2(0, s.half.y + 0.35f); }
            if (seconds > 0f) Motes.Burst(at + Vector2.up, new Color(1f, 0.85f, 0.6f), 18, 2.5f); return s;
        }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);
        bool Holds(Vector2 p) { Vector2 d = p - (Vector2)transform.position; return Mathf.Abs(d.x) < half.x && d.y > -0.75f && d.y < half.y + 0.35f; }
        /// <summary>The roof over a point of the ground.</summary>
        public static HellShelter Over(Vector2 p) { foreach (var s in All) if (s && s.Holds(p)) return s; return null; }
        /// <summary>The roof whose drawing covers a point: what falls there breaks on it.</summary>
        public static HellShelter Roof(Vector2 p) { foreach (var s in All) { if (!s) continue; Vector2 d = p - (Vector2)s.transform.position; if (Mathf.Abs(d.x) < s.half.x + 0.7f && d.y > -0.75f && d.y < s.half.y + 2.6f) return s; } return null; }
        public float Top(Vector2 p) => transform.position.y + 2.5f - Mathf.Abs(p.x - transform.position.x) * 0.35f;
        public static Vector2? Near(Vector2 p, float within) { float best = within * within; Vector2? at = null; foreach (var s in Spots) { float d = (s.at - p).sqrMagnitude; if (d < best) { best = d; at = s.at; } } return at; }
        void Update()
        {
            var p = PlayerController.Current; if (p == null) return; float a = Holds(p.transform.position) ? 0.32f : 1f; if (roof) { var c = roof.color; c.a = Mathf.MoveTowards(c.a, a, Time.deltaTime * 3.5f); roof.color = c; }
            if (_lamp) _lamp.strength = HellDimension.Power > 0.05f ? 0.75f + 0.25f * Mathf.Sin(Time.time * 3f) : 0.5f; if (_until > 0f && Time.time > _until) { Motes.Burst((Vector2)transform.position + Vector2.up, new Color(0.7f, 0.5f, 0.4f), 16, 2f); Destroy(gameObject); }
        }
    }

    /// <summary>An abandoned house: the hero goes in, the door closes and he watches the street through the window. Any step takes him out.</summary>
    public class HellHouse : Interactable
    {
        public static bool Inside => _in != null; static HellHouse _in; float _since; readonly List<Renderer> _hid = new List<Renderer>(); LightGlow _light;
        void Awake() { promptHeight = 1.2f; _light = LightGlow.Attach(transform, new Vector2(0, 1.2f), 2.6f, new Color(1f, 0.7f, 0.35f), 0f, true); }
        public override bool CanInteract => _in == null;
        public override void Interact(PlayerController p)
        {
            foreach (var e in EnemyController.Active) if (e != null && !e.health.IsDead && !e.ally && e.Engaged && ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude < 36f) { UIRoot.Toast("TE ESTÁN SIGUIENDO: NO PUEDES ENCERRARTE AHORA", 1.8f); Sfx.Play("error", 0.6f); return; }
            _in = this; _since = Time.time; Sfx.Play("gate", 0.5f); UIRoot.Toast("A SALVO DENTRO · MUÉVETE PARA SALIR", 2f); p.health.SetInvulnerable(true); foreach (var r in p.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; _hid.Add(r); } if (_light) _light.strength = 0.9f;
        }
        protected override void Update()
        {
            base.Update(); if (_in != this) return; var p = PlayerController.Current; if (p == null) { _in = null; return; }
            var rb = p.GetComponent<Rigidbody2D>(); if (rb) { rb.linearVelocity = Vector2.zero; rb.position = (Vector2)transform.position + Vector2.down * 0.3f; }
            if (Time.time - _since > 0.6f && (GameInput.Move.sqrMagnitude > 0.2f || GameInput.Roll || GameInput.Attack) || p.health.IsDead || GameManager.Transitioning) Out(p);
        }
        void Out(PlayerController p) { _in = null; foreach (var r in _hid) if (r) r.enabled = true; _hid.Clear(); if (p) { p.health.SetInvulnerable(false); var rb = p.GetComponent<Rigidbody2D>(); if (rb) { Vector2 door = (Vector2)transform.position + Vector2.down * 0.9f; rb.position = door; p.transform.position = door; } } if (_light) _light.strength = 0f; Sfx.Play("gate", 0.4f); }
        protected override void OnDisable() { base.OnDisable(); if (_in == this) Out(PlayerController.Current); }
    }

    /// <summary>What is worn against Hell: pieces Ferrán forges and Malacoda sells. They are kept in the bag and put on or taken off
    /// by using them; one of each place (head, back, feet, neck, arm, belt). Saved as flags wear_&lt;id&gt;.</summary>
    public static class HellGear
    {
        public class Piece { public string id, slot, what; public (string kind, float k)[] resist; }
        static Piece P(string id, string slot, string what, params (string, float)[] r) => new Piece { id = id, slot = slot, what = what, resist = r };
        public static readonly Piece[] All =
        {
            P("eq_casco_magma", "CABEZA", "FUEGO Y MAGMA -50 %, CRISTAL -40 %", ("fire", 0.5f), ("magma", 0.5f), ("crystal", 0.4f)), P("eq_mascara_gas", "CABEZA", "GASES -85 %, CENIZA -70 %", ("gas", 0.85f), ("ash", 0.7f)),
            P("eq_capa_ceniza", "ESPALDA", "CENIZA -40 %, FRÍO -40 %, ÁCIDO -35 %", ("ash", 0.4f), ("ice", 0.4f), ("acid", 0.35f)), P("eq_botas_volcan", "PIES", "CHARCOS Y SUELO ARDIENTE -75 %, CALOR -15 %", ("floor", 0.75f), ("heat", 0.15f)),
            P("eq_amuleto", "CUELLO", "TODOS LOS CLIMAS -20 %", ("fire", 0.2f), ("magma", 0.2f), ("acid", 0.2f), ("ash", 0.2f), ("gas", 0.2f), ("ice", 0.2f), ("crystal", 0.2f), ("blood", 0.6f), ("dark", 0.6f), ("shock", 0.2f), ("heat", 0.1f)),
            P("eq_escudo_termico", "BRAZO", "ÁCIDO -40 %, RAYOS -50 %, FUEGO -20 %", ("acid", 0.4f), ("shock", 0.5f), ("fire", 0.2f), ("magma", 0.2f)), P("eq_orbe_frio", "CINTO", "CALOR -55 %", ("heat", 0.55f)),
        };
        public static Piece Get(string id) { foreach (var p in All) if (p.id == id) return p; return null; }
        public static bool Worn(string id) => GameManager.State != null && GameManager.State.Has("wear_" + id);
        /// <summary>0..0.85: how much of something the worn pieces stop (the Titan's armour helps against heat and fire).</summary>
        public static float Resist(string kind)
        {
            var s = GameManager.State; if (s == null || string.IsNullOrEmpty(kind)) return 0f; float pass = 1f; foreach (var p in All) if (Worn(p.id)) foreach (var r in p.resist) if (r.kind == kind) pass *= 1f - r.k;
            if (s.armor == "inf_armadura" && (kind == "heat" || kind == "fire" || kind == "magma")) pass *= 0.6f; return Mathf.Min(0.85f, 1f - pass);
        }
        /// <summary>Puts a piece on (taking off the one in its place) or takes it off.</summary>
        public static bool Toggle(string id)
        {
            var p = Get(id); var s = GameManager.State; if (p == null || s == null) return false; string name = UIRoot.Pretty(CraftDB.Get(id)?.name ?? id).ToUpperInvariant();
            if (Worn(id)) { s.flags.Remove("wear_" + id); UIRoot.Toast("TE QUITAS: " + name, 1.6f); }
            else { foreach (var o in All) if (o.slot == p.slot) s.flags.Remove("wear_" + o.id); s.Set("wear_" + id); UIRoot.Toast($"{p.slot}: {name} · {p.what}", 2.6f); }
            Sfx.Play("equip", 0.7f); Quests.Refresh(); return true;
        }
    }

    /// <summary>Keeps the pane of hot air before the camera.</summary>
    public class HellPane : MonoBehaviour
    {
        SpriteRenderer _sr; void Awake() => _sr = GetComponent<SpriteRenderer>();
        void LateUpdate() { var c = Camera.main; bool on = c != null && HellDimension.PlayerInside && HellDimension.Ambient > 50f; if (_sr.enabled != on) _sr.enabled = on; if (!on) return; var b = _sr.sprite.bounds.size; float h = c.orthographicSize * 2f + 0.5f; transform.position = new Vector3(c.transform.position.x, c.transform.position.y, 0); transform.localScale = new Vector3((h * c.aspect + 0.5f) / b.x, h / b.y, 1); }
    }
}
