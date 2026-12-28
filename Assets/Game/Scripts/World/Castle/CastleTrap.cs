using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The traps of the ten castles (2026-12-05, Tools/GameGen/castles.py): spikes that rise from holes in the
    /// floor, fire jets, saw blades running along a corridor, pits crossed on a moving platform. Their damage is "neutral":
    /// since 2026-12-06 they hurt the enemies that step on them too, so you can lure a pack into the spikes. Each one sleeps
    /// off screen (PerfCuller).</summary>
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

        float _enemyHitAt;

        /// <summary>Hurts the hero, and every enemy, whose feet are within the box (centre, half size), at most twice a second.</summary>
        protected void HurtIn(Vector2 centre, Vector2 half, Element element = Element.None, float knock = 4f)
        {
            if (Time.time >= _enemyHitAt)
            {
                bool any = false;
                var list = EnemyController.Active;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var e = list[i];
                    if (e == null || e.health == null || e.health.IsDead) continue;
                    Vector2 ed = (Vector2)e.transform.position - centre;
                    if (Mathf.Abs(ed.x) > half.x || Mathf.Abs(ed.y) > half.y) continue;
                    any = true;
                    e.health.Damage(new DamageInfo { amount = Mathf.Max(damage * 2, Mathf.CeilToInt(e.health.maxHP * 0.12f)),
                                                     direction = ed.sqrMagnitude > 0.001f ? ed.normalized : Vector2.down, knockback = knock,
                                                     source = Team.Neutral, element = element });
                }
                if (any) _enemyHitAt = Time.time + 0.5f;
            }
            var p = Hero;
            if (p == null || p.health == null || Time.time < _hitAt) return;
            Vector2 d = (Vector2)p.transform.position - centre;
            if (Mathf.Abs(d.x) > half.x || Mathf.Abs(d.y) > half.y) return;
            _hitAt = Time.time + 0.5f;
            // traps bite hard (2026-12-07): a share of the hero's life, so they matter at every level
            int dmg = Mathf.Max(damage * 3, Mathf.CeilToInt(p.health.maxHP * 0.11f));
            p.health.Damage(new DamageInfo { amount = dmg, direction = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.down, knockback = knock,
                                              source = Team.Neutral, element = element });
        }
    }
}
