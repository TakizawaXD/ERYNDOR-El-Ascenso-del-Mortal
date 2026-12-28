using UnityEngine;

namespace WoodsGame
{
    /// <summary>A burning tree: flames on it for a while, a few leaps to its neighbours (fewer each time, so a fire always dies
    /// out), then it is left a charred stump that grows back like any felled tree. Rain puts it out before that.</summary>
    public class TreeFire : MonoBehaviour
    {
        public int gen;
        float _end, _next; Transform _fx; SpriteRenderer _sr; Color _was; Choppable _tree; bool _saved;
        static readonly Collider2D[] Buf = new Collider2D[12];

        void Start()
        {
            TerrainFx.Fires++;
            _tree = GetComponent<Choppable>(); _sr = GetComponent<SpriteRenderer>(); _was = _sr ? _sr.color : Color.white;
            _end = Time.time + Random.Range(7f, 12f); _next = Time.time + 1.5f;
            _fx = new GameObject("flames").transform; _fx.SetParent(transform, false); _fx.position = transform.position;
            float h = _sr && _sr.sprite ? _sr.sprite.bounds.size.y * transform.lossyScale.y : 2f, w = _sr && _sr.sprite ? _sr.sprite.bounds.size.x * transform.lossyScale.x : 1f;
            var fr = TerrainFx.Art("flame_anim_20x30");
            for (int i = 0; i < 4 && fr.Length > 0; i++)
            {
                var g = new GameObject("flame"); g.transform.SetParent(_fx, false);
                g.transform.position = transform.position + new Vector3(Random.Range(-0.3f, 0.3f) * w, h * (0.18f + 0.2f * i), 0); g.transform.localScale = Vector3.one * Random.Range(0.8f, 1.25f);
                var s = g.AddComponent<SpriteRenderer>(); s.sprite = fr[i % fr.Length]; s.sortingLayerID = _sr ? _sr.sortingLayerID : 0; s.sortingOrder = (_sr ? _sr.sortingOrder : 0) + 1;
                g.AddComponent<FrameLoop>().Init(fr, 9f + i);
            }
            LightGlow.Attach(_fx, new Vector2(0, h * 0.4f), 3.2f, new Color(1f, 0.55f, 0.2f), 0.9f, true);
            TerrainFx.Sound("blaze", transform.position, 0.5f);
        }

        void OnDestroy() { TerrainFx.Fires = Mathf.Max(0, TerrainFx.Fires - 1); if (_fx) Destroy(_fx.gameObject); if (_saved && _sr) _sr.color = _was; }

        void Update()
        {
            var w = WeatherSystem.Current;
            if (w != null && w.Raining && w.Intensity > 0.4f && w.Kind != WeatherSystem.Precip.Ash) _end -= Time.deltaTime * 3f;
            if (_sr && (_tree == null || !_tree.Down)) _sr.color = Color.Lerp(_sr.color, new Color(0.42f, 0.33f, 0.3f, 1f), Time.deltaTime * 0.25f);
            if (Time.time >= _next)
            {
                _next = Time.time + 1.5f;
                if (Random.value < 0.34f * Mathf.Pow(0.62f, gen)) TerrainFx.Ignite((Vector2)transform.position + Random.insideUnitCircle * 1.8f, 1.5f, gen + 1);
                int n = Physics2D.OverlapCircle((Vector2)transform.position + Vector2.up * 0.3f, 1.05f, ContactFilter2D.noFilter, Buf);
                for (int i = 0; i < n; i++) { var h = Buf[i] != null ? Buf[i].GetComponentInParent<Health>() : null; if (h != null && !h.IsDead) Burning.Apply(h, 1.6f, 1); }
            }
            if (Time.time < _end) return;
            if (w != null && w.Raining && w.Intensity > 0.4f) _saved = true;                    // the rain saved it
            else if (_tree != null) { if (_sr) _sr.color = _was; _tree.BurnDown(); }
            Destroy(this);
        }
    }
}
