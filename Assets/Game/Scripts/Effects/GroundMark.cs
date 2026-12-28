using UnityEngine;

namespace WoodsGame
{
    /// <summary>A mark on the ground (scorch, ice, acid, cracks) that fades away (TerrainFx). Acid and ice slow or hurt foes on it.</summary>
    public class GroundMark : MonoBehaviour
    {
        public string kind; SpriteRenderer _sr; float _until, _next;
        static readonly Collider2D[] Buf = new Collider2D[12];

        public void Set(string k, Sprite s, Vector2 at, float size, float life)
        {
            kind = k;
            if (_sr == null) { _sr = gameObject.AddComponent<SpriteRenderer>(); _sr.sortingOrder = -41; }
            _sr.sprite = s; _sr.flipX = Random.value < 0.5f; transform.position = at; transform.localScale = Vector3.one * size * 0.75f;
            _until = Time.time + life; _sr.color = new Color(1, 1, 1, 0.8f); enabled = true; _sr.enabled = true;
        }
        public void Renew(float life) => _until = Time.time + life;

        void Update()
        {
            float left = _until - Time.time;
            if (left <= 0) { _sr.enabled = false; enabled = false; return; }
            if (left < 4f) _sr.color = new Color(1, 1, 1, 0.8f * left / 4f);
            if (kind != "acid" || Time.time < _next) return;
            _next = Time.time + 1f;
            int n = Physics2D.OverlapCircle(transform.position, 0.8f * transform.localScale.x, ContactFilter2D.noFilter, Buf);
            for (int i = 0; i < n; i++)
            {
                var h = Buf[i] != null ? Buf[i].GetComponentInParent<Health>() : null;
                if (h != null && h.team == Team.Enemy && !h.IsDead) h.Damage(new DamageInfo { amount = 1, source = Team.Player, element = Element.Venom, dot = true, proc = true });
            }
        }
    }
}
