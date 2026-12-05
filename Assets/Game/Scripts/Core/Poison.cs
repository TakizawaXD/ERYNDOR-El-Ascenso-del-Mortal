using UnityEngine;

namespace WoodsGame
{
    /// <summary>Poison (2026-12-05, El Lich Pestilente): venom blows, plague bolts and miasma clouds poison you. One tick
    /// every second while it lasts (it stacks a little stronger with every new dose, up to 3 per tick), a sickly green
    /// flicker and bubbles. It never kills on its own: it leaves you at 1 life. Any healing (venda, ungüento, medicina,
    /// elixir) cures it at once.</summary>
    public class Poison : MonoBehaviour
    {
        const float Tick = 1f;
        Health _h;
        SpriteRenderer _sr;
        float _until, _next;
        int _dmg;
        Color _base = Color.white;
        bool _fresh = true;

        public static bool IsPoisoned(Health h) => h != null && h.TryGetComponent<Poison>(out var p) && p.enabled;

        /// <summary>Poisons h for (at least) seconds; a new dose while poisoned makes it one point stronger (max 3).</summary>
        public static void Apply(Health h, float seconds, int dmg = 1)
        {
            if (h == null || h.IsDead) return;
            if (h.team == Team.Player && GameManager.State != null && GameManager.State.Skill("antidote")) seconds *= 0.5f;   // skill: Sangre fría
            if (h.team == Team.Player && GameManager.State != null) seconds *= 1f - GameManager.State.StatusResist;   // Voluntad
            var p = h.GetComponent<Poison>();
            if (p == null) { p = h.gameObject.AddComponent<Poison>(); p._next = Time.time + Tick; }
            bool was = p.enabled && p._dmg > 0;
            p._until = Mathf.Max(p._until, Time.time + seconds);
            p._dmg = Mathf.Clamp(was ? p._dmg + 1 : Mathf.Max(1, dmg), 1, 3);
            if (!p.enabled || p._fresh) { p._base = p._sr ? p._sr.color : Color.white; p._fresh = false; }
            if (!was && h.team == Team.Player) UIRoot.Popup((Vector2)h.transform.position + Vector2.up * 1.3f, "ENVENENADO", new Color(0.55f, 1f, 0.35f));
            p.enabled = true;
        }

        public static void Cure(Health h)
        {
            if (h != null && h.TryGetComponent<Poison>(out var p) && p.enabled)
            {
                p.Stop();
                if (h.team == Team.Player) UIRoot.Popup((Vector2)h.transform.position + Vector2.up * 1.3f, "VENENO CURADO", new Color(0.7f, 1f, 0.6f));
            }
        }

        void Awake() { _h = GetComponent<Health>(); _sr = GetComponentInChildren<SpriteRenderer>(); }

        void Update()
        {
            if (_h == null || _h.IsDead || Time.time >= _until) { Stop(); return; }
            if (GameManager.Paused) return;
            if (_sr) _sr.color = Color.Lerp(_base, new Color(0.5f, 1f, 0.35f), 0.3f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 6f)));
            if (Time.time < _next) return;
            _next = Time.time + Tick;
            int amount = Mathf.Min(_dmg, _h.hp - 1);                       // never the killing blow
            if (amount <= 0) return;
            var info = new DamageInfo
            {
                amount = amount, element = Element.Venom, dot = true,
                source = _h.team == Team.Player ? Team.Enemy : Team.Player, direction = Vector2.zero,
            };
            if (_h.Damage(info))
            {
                UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.1f, amount.ToString(), new Color(0.55f, 1f, 0.35f));
                if (Random.value < 0.6f) Fx.Spawn(FxKind.Splash, (Vector2)transform.position + Random.insideUnitCircle * 0.25f + Vector2.up * 0.5f, 120, 14f);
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
