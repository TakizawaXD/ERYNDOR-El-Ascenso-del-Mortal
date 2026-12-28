using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A nozzle in the floor that roars a column of fire every few seconds (it burns).</summary>
    public class FireJet : CastleTrap
    {
        public Sprite[] frames;              // off, rising, full, full, falling, ember
        LightGlow _glow;
        int _shown = -1;

        protected override void Awake() { base.Awake(); _glow = GetComponentInChildren<LightGlow>(); }

        void Update()
        {
            float ph = Phase;
            int f = ph < 0.6f ? 0 : ph < 0.66f ? 1 : ph < 0.72f ? 2 : ph < 0.88f ? 3 : ph < 0.94f ? 4 : 5;
            if (f != _shown)
            {
                if (f == 2) Sfx.PlayAt("fire_ignite", transform.position, 0.5f);
                _shown = f;
                if (frames != null && frames.Length > f) sr.sprite = frames[f];
                if (_glow) _glow.gameObject.SetActive(f >= 1 && f <= 4);
            }
            if (f >= 2 && f <= 4) HurtIn((Vector2)transform.position + Vector2.up * 1.2f, new Vector2(0.55f, 1.4f), Element.Fire, 3f);
        }
    }
}
