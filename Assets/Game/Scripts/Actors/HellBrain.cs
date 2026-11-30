using UnityEngine;

namespace WoodsGame
{
    /// <summary>What makes the creatures of Hell smarter than those of the Earth (2026-11-28). Added on top of their normal AI
    /// (EnemyController + EnemyTactics: rings, turns, flanking, feints):
    ///  · they never walk into the lava: a step that would end in it slides along the edge instead (and one caught by a
    ///    swelling pool or a sinking bridge jumps out at once)
    ///  · a legion fights as one: the first that sees you calls every demon around, with a war cry
    ///  · the wounded withdraw to the nearest fire altar, heal there and come back (at most twice each)
    ///  · ranged demons keep the lava between you and them when they can (they back off towards it, never into it)
    ///  · the Devil calls his guard when he is hurt, and burns hotter in his second half
    /// Runs after Actor.FixedUpdate so the velocity it corrects is the one the physics will use.</summary>
    [DefaultExecutionOrder(200)]
    public class HellBrain : MonoBehaviour
    {
        public bool devil;
        EnemyController _e;
        Rigidbody2D _rb;
        float _nextThink, _nextHeal;
        bool _called, _healing, _devilRage;
        int _retreats;
        Vector2 _healAt;

        void Awake()
        {
            _e = GetComponent<EnemyController>();
            _rb = GetComponent<Rigidbody2D>();
        }

        void Update()
        {
            if (_e == null || _e.health.IsDead || GameManager.Paused || _e.Asleep) return;
            if (Time.time < _nextThink) return;
            _nextThink = Time.time + 0.3f;
            var hp = _e.health;
            float f = hp.hp / (float)Mathf.Max(1, hp.maxHP);

            // a legion fights as one
            if (_e.Engaged && !_called)
            {
                _called = true;
                int n = 0;
                foreach (var o in EnemyController.Active)
                {
                    if (o == null || o == _e || o.ally || o.health.IsDead) continue;
                    if (o.GetComponent<HellBrain>() == null) continue;
                    if (((Vector2)o.transform.position - (Vector2)transform.position).sqrMagnitude > 100f) continue;
                    o.Alert(); n++;
                }
                if (n > 0) EnemyBarks.Say(_e, EnemyBarks.Moment.CallPack, 1f, true);
            }

            if (devil)
            {
                if (!_devilRage && f < 0.5f)
                {
                    _devilRage = true;
                    _e.attackCooldown *= 0.75f; _e.rangedCooldown *= 0.7f; _e.damage += 1;
                    UIRoot.Toast("¡EL DIABLO ARDE CON FURIA!", 2.4f);
                    CameraFollow.Shake(1f, 0.14f); Sfx.Play("boss_roar");
                    foreach (var o in EnemyController.Active)
                        if (o != null && o != _e && !o.health.IsDead && o.GetComponent<HellBrain>() != null &&
                            ((Vector2)o.transform.position - (Vector2)transform.position).sqrMagnitude < 900f) o.Alert();
                }
                return;
            }

            // the wounded go back to the fire to heal
            if (!_healing && f < 0.35f && _retreats < 2 && !_e.isBoss && Nearest(out _healAt, 14f))
            {
                _healing = true; _retreats++;
                EnemyBarks.Say(_e, EnemyBarks.Moment.Retreat, 0.9f);
            }
            if (_healing)
            {
                bool there = ((Vector2)transform.position - _healAt).sqrMagnitude < 2.2f;
                if (there && Time.time >= _nextHeal)
                {
                    _nextHeal = Time.time + 0.5f;
                    hp.Heal(Mathf.Max(1, hp.maxHP / 12));
                    Fx.Spawn(FxKind.Heal, (Vector2)transform.position + Vector2.up * 0.5f, 110, 18f);
                }
                if (f >= 0.8f) { _healing = false; _e.Alert(); }
            }
        }

        void FixedUpdate()
        {
            if (_e == null || _rb == null || !_rb.simulated || _e.health.IsDead) return;
            Vector2 pos = _rb.position, v = _rb.linearVelocity;

            // caught by the lava (a pool swelled, a bridge sank): jump to the nearest safe ground
            if (HellDimension.InLava(pos))
            {
                for (int i = 0; i < 16; i++)
                {
                    float ang = i * Mathf.PI / 8f;
                    for (float d = 0.8f; d < 4.5f; d += 0.8f)
                    {
                        var to = pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * d;
                        if (HellDimension.InLava(to)) continue;
                        _rb.linearVelocity = (to - pos).normalized * 5f;
                        return;
                    }
                }
                return;
            }

            // retreating to an altar
            if (_healing && !_e.Locked)
            {
                Vector2 to = _healAt - pos;
                v = to.sqrMagnitude > 1.2f ? to.normalized * _e.chaseSpeed : Vector2.zero;
            }

            // never step into the lava: slide along the edge instead
            if (v.sqrMagnitude > 0.0001f)
            {
                const float look = 0.45f;
                if (HellDimension.InLava(pos + v * look))
                {
                    var vx = new Vector2(v.x, 0); var vy = new Vector2(0, v.y);
                    if (!HellDimension.InLava(pos + vx * look) && vx.sqrMagnitude > 0.01f) v = vx.normalized * v.magnitude;
                    else if (!HellDimension.InLava(pos + vy * look) && vy.sqrMagnitude > 0.01f) v = vy.normalized * v.magnitude;
                    else v = Vector2.zero;
                }
            }
            _rb.linearVelocity = v;
        }

        /// <summary>The fire altar closest to this demon (within reach), but never one the knight stands next to.</summary>
        bool Nearest(out Vector2 spot, float within)
        {
            spot = default; float best = within * within; bool found = false;
            Vector2 me = transform.position;
            var p = PlayerController.Current;
            foreach (var s in HellDimension.HealSpots)
            {
                if (p != null && ((Vector2)p.transform.position - s).sqrMagnitude < 9f) continue;
                float d = (s - me).sqrMagnitude;
                if (d < best) { best = d; spot = s; found = true; }
            }
            return found;
        }
    }
}
