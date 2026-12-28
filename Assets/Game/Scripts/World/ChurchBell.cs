using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The bell of a chapel (2026-12-07): at twelve noon it rings twelve times, heard only near the church
    /// (Sfx.PlayAt fades it with distance). On the chapels of the old world (GameBuilder.BuildInteriors) and the south
    /// (SouthLands).</summary>
    public class ChurchBell : MonoBehaviour
    {
        public const int Hour = 12, Strokes = 12;
        public const float Gap = 2.1f, Heard = 26f;
        public Vector2 bellOffset = new Vector2(0, 4.5f);       // the belfry above the foot

        int _lastHour = -1;
        bool _ringing;

        void Update()
        {
            int h = DayNight.Hour;
            if (h == _lastHour) return;
            bool struck = _lastHour >= 0 && h == Hour;           // the moment the clock passes twelve, not when you arrive later
            _lastHour = h;
            if (!struck || _ringing) return;
            var p = PlayerController.Current;
            if (p == null || Vector2.Distance(p.transform.position, transform.position) > Heard) return;
            StartCoroutine(Ring());
        }

        IEnumerator Ring()
        {
            _ringing = true;
            Vector2 at = (Vector2)transform.position + bellOffset;
            for (int i = 0; i < Strokes; i++)
            {
                var p = PlayerController.Current;          // a bell carries far: its own fade, out to Heard
                float d = p ? Vector2.Distance(p.transform.position, at) : 0f;
                Sfx.Play("bell", 0.9f * Mathf.Clamp01(1f - (d - 6f) / (Heard - 6f)));
                if (i == 0) UIRoot.Toast("LAS CAMPANAS DE LA IGLESIA DAN LAS DOCE", 2.4f);
                yield return new WaitForSeconds(Gap);
            }
            _ringing = false;
        }
    }
}
