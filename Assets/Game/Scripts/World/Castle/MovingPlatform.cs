using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A floating slab that crosses a pit, back and forth, and carries whoever stands on it.</summary>
    public class MovingPlatform : MonoBehaviour
    {
        public static readonly List<MovingPlatform> All = new List<MovingPlatform>();
        public Vector2 a, b;
        public float speed = 1.6f, wait = 0.9f;
        public Vector2 half = new Vector2(1.5f, 0.9f);
        Vector2 _last;
        float _t, _hold;
        bool _forward = true;

        void OnEnable() { All.Add(this); _last = transform.position; }
        void OnDisable() => All.Remove(this);

        public bool Carries(Vector2 feet)
        {
            Vector2 d = feet - (Vector2)transform.position;
            return Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.y) <= half.y;
        }

        void FixedUpdate()
        {
            float len = Mathf.Max(0.5f, Vector2.Distance(a, b));
            if (_hold > 0f) _hold -= Time.fixedDeltaTime;
            else
            {
                _t += (_forward ? 1f : -1f) * Time.fixedDeltaTime * speed / len;
                if (_t >= 1f || _t <= 0f) { _t = Mathf.Clamp01(_t); _forward = !_forward; _hold = wait; }
            }
            Vector2 pos = Vector2.Lerp(a, b, _t);
            Vector2 delta = pos - _last;
            var p = PlayerController.Current;
            if (p != null && Carries(p.transform.position))                // the hero rides along
            {
                var rb = p.GetComponent<Rigidbody2D>();
                if (rb) rb.position += delta; else p.transform.position += (Vector3)delta;
            }
            transform.position = pos;
            _last = pos;
        }
    }
}
