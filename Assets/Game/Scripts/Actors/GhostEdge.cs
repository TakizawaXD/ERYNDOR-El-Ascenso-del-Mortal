using UnityEngine;

namespace WoodsGame
{
    /// <summary>Keeps a ghost's dark outline on the same frame, facing and fade as its body (EnemyController.GhostOutline).</summary>
    public class GhostEdge : MonoBehaviour
    {
        public SpriteRenderer src;
        SpriteRenderer _me;

        void Awake() { _me = GetComponent<SpriteRenderer>(); }

        void LateUpdate()
        {
            if (!src) { Destroy(gameObject); return; }
            _me.sprite = src.sprite; _me.flipX = src.flipX; _me.enabled = src.enabled;
            _me.sortingOrder = src.sortingOrder - 1;
            var c = _me.color; c.a = 0.55f * Mathf.Clamp01(src.color.a * 1.3f); _me.color = c;
        }
    }
}
