using UnityEngine;

namespace WoodsGame
{
    /// <summary>A pool a lord leaves behind for nine seconds: it feeds him if he is near and hurts you if you step in it.</summary>
    public class LordPool : MonoBehaviour
    {
        EnemyController _lord; SpriteRenderer _sr; Color _c; float _end, _next;

        public void Init(EnemyController lord, Color c)
        {
            _lord = lord; _c = c; _end = Time.time + 9f; _next = Time.time + 1f;
            _sr = gameObject.AddComponent<SpriteRenderer>(); _sr.sprite = BossAssets.I ? BossAssets.I.telegraph : null; _sr.sortingOrder = -31;
            if (_sr.sprite) transform.localScale = Vector3.one * (2.6f / _sr.sprite.bounds.size.x);
        }

        void Update()
        {
            if (Time.time > _end || _lord == null || _lord.health.IsDead) { Destroy(gameObject); return; }
            _sr.color = new Color(_c.r, _c.g, _c.b, 0.55f + 0.2f * Mathf.Sin(Time.time * 5f));
            if (Time.time < _next) return;
            _next = Time.time + 0.7f;
            if (((Vector2)_lord.transform.position - (Vector2)transform.position).sqrMagnitude < 2.2f) { _lord.health.Heal(Mathf.Max(1, _lord.health.maxHP / 100)); Fx.Spawn(FxKind.Heal, _lord.Body); }
            var p = PlayerController.Current;
            if (p != null && ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < 1.5f)
                p.health.Damage(new DamageInfo { amount = Mathf.Max(1, _lord.damage / 2), source = Team.Enemy, element = Element.None });
        }
    }
}
