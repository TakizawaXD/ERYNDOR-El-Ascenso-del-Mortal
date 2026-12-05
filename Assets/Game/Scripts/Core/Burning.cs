using UnityEngine;

namespace WoodsGame
{
    /// <summary>Fire damage over time (2026-11-28, Hell): lava, fire jets, meteors and every blow of a hell creature set you
    /// alight. One tick of fire damage every 0.8 s while it lasts, an orange flicker, embers. A fire potion (poción
    /// ignífuga) halves the fire damage the player takes.</summary>
    public class Burning : MonoBehaviour
    {
        /// <summary>The player resists fire until this time (Time.time).</summary>
        public static float PlayerResistUntil;
        public static bool PlayerResists => Time.time < PlayerResistUntil;

        const float Tick = 0.8f;
        Health _h;
        SpriteRenderer _sr;
        float _until, _next;
        int _dmg;
        Color _base = Color.white;
        bool _fresh = true, _odd;

        public static bool IsBurning(Health h) => h != null && h.TryGetComponent<Burning>(out var b) && b.enabled;

        /// <summary>Sets h on fire for (at least) seconds, dmg per tick.</summary>
        public static void Apply(Health h, float seconds, int dmg = 1)
        {
            if (h == null || h.IsDead) return;
            if (h.team == Team.Player && GameManager.State != null && GameManager.State.Skill("antidote")) seconds *= 0.5f;   // skill: Sangre fría
            if (h.team == Team.Player && GameManager.State != null) seconds *= 1f - GameManager.State.StatusResist;   // Voluntad
            var b = h.GetComponent<Burning>();
            if (b == null) { b = h.gameObject.AddComponent<Burning>(); b._next = Time.time + Tick * 0.5f; }
            b._until = Mathf.Max(b._until, Time.time + seconds);
            b._dmg = Mathf.Max(b._dmg, Mathf.Max(1, dmg));
            if (!b.enabled || b._fresh) { b._base = b._sr ? b._sr.color : Color.white; b._fresh = false; }
            b.enabled = true;
        }

        /// <summary>The player's fire damage after the fire potion (halved, but never below 1).</summary>
        public static int Resist(int amount) => PlayerResists ? Mathf.Max(1, Mathf.CeilToInt(amount * 0.5f)) : amount;

        void Awake() { _h = GetComponent<Health>(); _sr = GetComponentInChildren<SpriteRenderer>(); }

        void Update()
        {
            if (_h == null || _h.IsDead || Time.time >= _until) { Stop(); return; }
            if (GameManager.Paused) return;
            if (_sr) _sr.color = Color.Lerp(_base, new Color(1f, 0.55f, 0.3f), 0.35f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 14f)));
            if (Time.time < _next) return;
            _next = Time.time + Tick;
            _odd = !_odd;
            if (_h.team == Team.Player && PlayerResists && _odd) return;      // the potion: half the ticks
            var info = new DamageInfo
            {
                amount = _h.team == Team.Player ? Resist(_dmg) : _dmg, element = Element.Fire, dot = true,
                source = _h.team == Team.Player ? Team.Enemy : Team.Player, direction = Vector2.zero,
            };
            if (_h.Damage(info))
            {
                UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.1f, info.amount.ToString(), new Color(1f, 0.55f, 0.2f));
                if (Random.value < 0.5f) Fx.Spawn(FxKind.Explosion, (Vector2)transform.position + Random.insideUnitCircle * 0.25f + Vector2.up * 0.5f, 120, 22f);
            }
        }

        void Stop()
        {
            if (_sr) _sr.color = _base;
            _dmg = 0;
            enabled = false;
        }
    }
}
