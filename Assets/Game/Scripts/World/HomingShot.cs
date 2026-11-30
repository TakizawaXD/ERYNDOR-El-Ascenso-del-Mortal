using UnityEngine;

namespace WoodsGame
{
    /// <summary>A boss shot that turns toward the player for a while (the dungeon masters' hunting orbs, 2026-11-30).</summary>
    public class HomingShot : MonoBehaviour
    {
        public float turn = 140f, seconds = 2.4f, speed = 4f;
        Rigidbody2D _rb;
        float _t;

        void Awake() { _rb = GetComponent<Rigidbody2D>(); }

        void FixedUpdate()
        {
            _t += Time.fixedDeltaTime;
            var p = PlayerController.Current;
            if (_rb == null || p == null || _t > seconds) return;
            Vector2 v = _rb.linearVelocity, want = (p.Body - (Vector2)transform.position).normalized;
            if (v.sqrMagnitude < 0.01f) return;
            float ang = Vector2.SignedAngle(v, want);
            float step = Mathf.Clamp(ang, -turn * Time.fixedDeltaTime, turn * Time.fixedDeltaTime);
            v = Quaternion.Euler(0, 0, step) * v.normalized * speed;
            _rb.linearVelocity = v;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        }
    }
}
