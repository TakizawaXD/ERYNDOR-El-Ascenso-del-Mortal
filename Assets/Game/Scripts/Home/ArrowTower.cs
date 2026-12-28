using UnityEngine;

namespace WoodsGame
{
    /// <summary>A watchtower of your base: shoots the nearest enemy, over your own walls.</summary>
    public class ArrowTower : MonoBehaviour
    {
        float _next;
        void Update()
        {
            if (Time.time < _next || GameManager.Paused) return;
            _next = Time.time + (Shoot((Vector2)transform.position + Vector2.up * 2.6f, 10f, 1f) ? 1.5f : 0.4f);
        }

        public static bool Shoot(Vector2 from, float range, float power)
        {
            EnemyController foe = null; float best = range * range;
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.ally || e.health == null || e.health.IsDead || e.Hidden) continue;
                float d = ((Vector2)e.transform.position - from).sqrMagnitude; if (d < best) { best = d; foe = e; }
            }
            if (foe == null) return false;
            var a = GameAssets.I; var sr = a && a.arrowPrefab ? a.arrowPrefab.GetComponentInChildren<SpriteRenderer>() : null;
            var go = new GameObject("TowerArrow"); go.transform.position = from; var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = 70; if (sr) r.sprite = sr.sprite;
            go.AddComponent<TowerArrow>().Init(foe, Mathf.RoundToInt((3 + GameManager.State.level * 0.9f) * power));
            Sfx.PlayAt("swing_light", from, 0.35f); return true;
        }
    }
}
