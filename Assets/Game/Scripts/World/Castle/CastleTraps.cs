using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The traps of the ten castles (2026-12-05, Tools/GameGen/castles.py): spikes that rise from holes in the
    /// floor, fire jets, saw blades running along a corridor, pits crossed on a moving platform. They hurt the hero only
    /// (their damage is "neutral": the enemies of the castle know where to step). Each one sleeps off screen (PerfCuller).</summary>
    public abstract class CastleTrap : MonoBehaviour
    {
        public float period = 2.6f, offset;
        public int damage = 2;
        protected SpriteRenderer sr;
        float _hitAt;

        protected virtual void Awake() { sr = GetComponent<SpriteRenderer>(); }
        protected virtual void OnEnable() => PerfCuller.Register(this);

        /// <summary>Phase 0..1 of the cycle (all traps of a castle share the clock: their rhythm can be learnt).</summary>
        protected float Phase => Mathf.Repeat((Time.time + offset) / period, 1f);

        protected static PlayerController Hero => PlayerController.Current;

        /// <summary>Hurts the hero when its feet are within the box (centre, half size), at most twice a second.</summary>
        protected void HurtIn(Vector2 centre, Vector2 half, Element element = Element.None, float knock = 4f)
        {
            var p = Hero;
            if (p == null || p.health == null || Time.time < _hitAt) return;
            Vector2 d = (Vector2)p.transform.position - centre;
            if (Mathf.Abs(d.x) > half.x || Mathf.Abs(d.y) > half.y) return;
            _hitAt = Time.time + 0.5f;
            p.health.Damage(new DamageInfo { amount = damage, direction = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.down, knockback = knock,
                                              source = Team.Neutral, element = element });
        }
    }

    /// <summary>Spikes: holes, a click, the tips show, and they shoot up for a moment.</summary>
    public class SpikeTrap : CastleTrap
    {
        public Sprite[] frames;              // holes, tips, half, up
        int _shown = -1;

        void Update()
        {
            float ph = Phase;
            int f = ph < 0.55f ? 0 : ph < 0.68f ? 1 : ph < 0.72f ? 2 : ph < 0.9f ? 3 : 2;
            if (f != _shown)
            {
                if (f == 3 && _shown != 3) Sfx.PlayAt("wpn_whiff", transform.position, 0.35f);
                _shown = f;
                if (frames != null && frames.Length > f) sr.sprite = frames[f];
            }
            if (f == 3) HurtIn(transform.position, new Vector2(0.5f, 0.45f));
        }
    }

    /// <summary>A nozzle in the floor that roars a column of fire every few seconds (it burns).</summary>
    public class FireJet : CastleTrap
    {
        public Sprite[] frames;              // off, rising, full, full, falling, ember
        LightGlow _glow;
        int _shown = -1;

        protected override void Awake() { base.Awake(); _glow = GetComponentInChildren<LightGlow>(); }

        void Update()
        {
            float ph = Phase;
            int f = ph < 0.6f ? 0 : ph < 0.66f ? 1 : ph < 0.72f ? 2 : ph < 0.88f ? 3 : ph < 0.94f ? 4 : 5;
            if (f != _shown)
            {
                if (f == 2) Sfx.PlayAt("fire_ignite", transform.position, 0.5f);
                _shown = f;
                if (frames != null && frames.Length > f) sr.sprite = frames[f];
                if (_glow) _glow.gameObject.SetActive(f >= 1 && f <= 4);
            }
            if (f >= 2 && f <= 4) HurtIn((Vector2)transform.position + Vector2.up * 1.2f, new Vector2(0.55f, 1.4f), Element.Fire, 3f);
        }
    }

    /// <summary>A saw blade on a rail: back and forth between A and B, spinning.</summary>
    public class SawBlade : CastleTrap
    {
        public Vector2 a, b;
        public float speed = 2.6f;
        public Sprite[] frames;
        float _t;

        void Update()
        {
            float len = Mathf.Max(0.5f, Vector2.Distance(a, b));
            _t += Time.deltaTime * speed / len;
            float k = Mathf.PingPong(_t, 1f);
            transform.position = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k));
            if (frames != null && frames.Length > 0) sr.sprite = frames[(int)(Time.time * 14f) % frames.Length];
            HurtIn((Vector2)transform.position + Vector2.up * 0.35f, new Vector2(0.75f, 0.6f), Element.None, 6f);
        }
    }

    /// <summary>A floating slab that crosses a pit, back and forth, and carries whoever stands on it.</summary>
    public class MovingPlatform : MonoBehaviour
    {
        public static readonly List<MovingPlatform> All = new List<MovingPlatform>();
        public Vector2 a, b;
        public float speed = 1.6f, wait = 0.9f;
        public Vector2 half = new Vector2(1.5f, 0.9f);
        Vector2 _last;
        float _t, _hold;
        bool _forward = true;

        void OnEnable() { All.Add(this); _last = transform.position; }
        void OnDisable() => All.Remove(this);

        public bool Carries(Vector2 feet)
        {
            Vector2 d = feet - (Vector2)transform.position;
            return Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.y) <= half.y;
        }

        void FixedUpdate()
        {
            float len = Mathf.Max(0.5f, Vector2.Distance(a, b));
            if (_hold > 0f) _hold -= Time.fixedDeltaTime;
            else
            {
                _t += (_forward ? 1f : -1f) * Time.fixedDeltaTime * speed / len;
                if (_t >= 1f || _t <= 0f) { _t = Mathf.Clamp01(_t); _forward = !_forward; _hold = wait; }
            }
            Vector2 pos = Vector2.Lerp(a, b, _t);
            Vector2 delta = pos - _last;
            var p = PlayerController.Current;
            if (p != null && Carries(p.transform.position))                // the hero rides along
            {
                var rb = p.GetComponent<Rigidbody2D>();
                if (rb) rb.position += delta; else p.transform.position += (Vector3)delta;
            }
            transform.position = pos;
            _last = pos;
        }
    }

    /// <summary>A pit: step into it (off the platform) and you fall, lose life and come back where you last stood firm.</summary>
    public class PitTrap : MonoBehaviour
    {
        public Rect area;                    // world units
        public int damage = 2;
        Vector2 _safe;
        bool _haveSafe;
        float _cool;

        void OnEnable() => PerfCuller.Register(this);

        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || p.health == null || p.health.IsDead) return;
            Vector2 feet = p.transform.position;
            var near = new Rect(area.x - 4f, area.y - 4f, area.width + 8f, area.height + 8f);
            if (!near.Contains(feet)) return;
            bool overPit = area.Contains(feet);
            bool onPlatform = false;
            foreach (var m in MovingPlatform.All) if (m.Carries(feet)) { onPlatform = true; break; }
            if (!overPit || onPlatform) { if (!overPit) { _safe = feet; _haveSafe = true; } return; }
            if (Time.time < _cool) return;
            _cool = Time.time + 1f;
            Fx.Spawn(FxKind.Dust, feet);
            Sfx.Play("quake", 0.4f);
            UIRoot.Popup(feet + Vector2.up, "¡CAÍDA!", new Color(1f, 0.5f, 0.4f));
            p.health.Damage(new DamageInfo { amount = damage, direction = Vector2.zero, knockback = 0f, source = Team.Neutral });
            Vector2 back = _haveSafe ? _safe : new Vector2(area.xMin - 1f, area.center.y);
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb) { rb.position = back; rb.linearVelocity = Vector2.zero; }
            p.transform.position = back;
            CameraFollow.Shake(0.2f, 0.08f);
        }
    }
}
