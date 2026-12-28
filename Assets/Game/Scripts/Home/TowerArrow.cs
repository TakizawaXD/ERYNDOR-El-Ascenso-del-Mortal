using UnityEngine;

namespace WoodsGame
{
    /// <summary>An arrow from a tower or a guard: it flies over the walls and always finds its mark.</summary>
    public class TowerArrow : MonoBehaviour
    {
        EnemyController _foe; int _dmg; float _end;
        public void Init(EnemyController foe, int dmg) { _foe = foe; _dmg = dmg; _end = Time.time + 2f; Update(); }
        void Update()
        {
            if (_foe == null || _foe.health.IsDead || Time.time > _end) { Destroy(gameObject); return; }
            Vector2 at = transform.position, d = _foe.Body - at; float step = 13f * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (d.magnitude <= step + 0.15f)
            {
                _foe.health.Damage(new DamageInfo { amount = _dmg, direction = d.normalized, knockback = 1.5f, source = Team.Player, ranged = true, proc = true });
                Fx.Spawn(FxKind.Hit, _foe.Body); Destroy(gameObject); return;
            }
            transform.position = at + d.normalized * step;
        }
    }
}
