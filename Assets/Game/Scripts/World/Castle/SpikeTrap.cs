using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Spikes: holes, a click, the tips show, and they shoot up for a moment.</summary>
    public class SpikeTrap : CastleTrap
    {
        public Sprite[] frames;              // holes, tips, half, up
        int _shown = -1;

        void Update()
        {
            float ph = Phase;
            int f = ph < 0.55f ? 0 : ph < 0.68f ? 1 : ph < 0.72f ? 2 : ph < 0.9f ? 3 : 2;
            if (f != _shown)
            {
                if (f == 3 && _shown != 3) Sfx.PlayAt("wpn_whiff", transform.position, 0.35f);
                _shown = f;
                if (frames != null && frames.Length > f) sr.sprite = frames[f];
            }
            if (f >= 2) HurtIn(transform.position, new Vector2(0.5f, 0.45f));
        }
    }
}
