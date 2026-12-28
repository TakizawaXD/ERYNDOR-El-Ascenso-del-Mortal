using UnityEngine;

namespace WoodsGame
{
    /// <summary>Sharpened stakes: they wound the enemies that walk over them, never you.</summary>
    public class Stakes : MonoBehaviour
    {
        float _next;
        void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.5f; Vector2 me = transform.position;
            var all = EnemyController.Active;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue; var e = all[i];
                if (e == null || e.ally || e.health.IsDead) continue;
                Vector2 d = (Vector2)e.transform.position - me; if (Mathf.Abs(d.x) > 1.2f || Mathf.Abs(d.y - 0.3f) > 0.8f) continue;
                e.health.Damage(new DamageInfo { amount = 2 + GameManager.State.level / 3, direction = d.normalized, knockback = 3f, source = Team.Player, proc = true });
            }
        }
    }
}
