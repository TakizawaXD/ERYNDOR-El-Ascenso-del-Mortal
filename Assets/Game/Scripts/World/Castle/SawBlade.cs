using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A saw blade on a rail: back and forth between A and B, spinning.</summary>
    public class SawBlade : CastleTrap
    {
        public Vector2 a, b;
        public float speed = 2.6f;
        public Sprite[] frames;
        float _t;

        void Update()
        {
            float len = Mathf.Max(0.5f, Vector2.Distance(a, b));
            _t += Time.deltaTime * speed / len;
            float k = Mathf.PingPong(_t, 1f);
            transform.position = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k));
            if (frames != null && frames.Length > 0) sr.sprite = frames[(int)(Time.time * 14f) % frames.Length];
            HurtIn((Vector2)transform.position + Vector2.up * 0.35f, new Vector2(0.75f, 0.6f), Element.None, 6f);
        }
    }
}
