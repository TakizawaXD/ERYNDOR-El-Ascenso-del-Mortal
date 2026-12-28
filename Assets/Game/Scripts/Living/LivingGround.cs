using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The ground remembers the weather (2026-12-25): rain leaves puddles and mud that slow you on dirt roads, the sun dries
    /// them, and dry roads raise dust.</summary>
    public static class Living
    {
        /// <summary>0..1: how soaked the ground is.</summary>
        public static float Wet;
        static bool Dirt(Vector2 at) { string g = Sfx.Surface(at); return g == "dirt" || g == "mud"; }
        public static bool Dusty(Vector2 at) => Wet < 0.15f && Interior.Current == null && (Sfx.Surface(at) == "dirt" || Sfx.Surface(at) == "sand");
        public static bool Muddy(Vector2 at) => Wet > 0.45f && Dirt(at);
    }

    public class LivingGround : MonoBehaviour
    {
        const int Max = 10; readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>(); float _next, _step, _told;
        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.25f;
            var ws = WeatherSystem.Current; bool rain = ws != null && ws.Raining && ws.Kind == WeatherSystem.Precip.Rain && !GameManager.Paused;
            if (!GameManager.Paused) Living.Wet = Mathf.MoveTowards(Living.Wet, rain ? ws.Weather == WeatherSystem.Sky.Drizzle ? 0.5f : 1f : 0f, 0.25f * (rain ? 1f / 25f : Seasons.Current == Season.Summer ? 1f / 60f : 1f / 110f));
            if (!WorldSim.Outside) { PlayerController.WadeMud = 1f; foreach (var s in _pool) s.enabled = false; return; }
            var p = PlayerController.Current; Vector2 me = p.transform.position; bool mud = Living.Muddy(me);
            PlayerController.WadeMud = mud && !Mount.Riding ? Mathf.Lerp(1f, 0.82f, Living.Wet) : 1f;
            if (mud && Time.time > _told) { _told = Time.time + 900f; UIRoot.Toast("EL CAMINO ES BARRO: SE ANDA MÁS DESPACIO", 2.2f); }
            if (Time.time > _step) { _step = Time.time + 1f; Puddles(me); }
        }

        /// <summary>The same cells always hold water, so a puddle is where you left it.</summary>
        void Puddles(Vector2 me)
        {
            int n = 0;
            if (Living.Wet > 0.3f)
            {
                var art = SouthLands.Art("Living/charco_anim_32x16"); if (art == null || art.Length == 0) return; const int c = 4; int cx = Mathf.FloorToInt(me.x / c), cy = Mathf.FloorToInt(me.y / c);
                for (int y = -3; y <= 3 && n < Max; y++) for (int x = -5; x <= 5 && n < Max; x++)
                {
                    int gx = cx + x, gy = cy + y, h = (gx * 73856093 ^ gy * 19349663) & 0x7fffffff; if (h % 5 != 0) continue; Vector2 at = new Vector2(gx * c + h / 5 % c + 0.5f, gy * c + h / 40 % c + 0.5f);
                    string g = Sfx.Surface(at); if (g != "dirt" && g != "grass" && g != "mud" || !Walker.Open(at)) continue;
                    if (n >= _pool.Count) { var o = new GameObject("puddle"); o.transform.SetParent(transform, false); var q = o.AddComponent<SpriteRenderer>(); q.sortingOrder = -45; _pool.Add(q); }
                    var sr = _pool[n++]; sr.enabled = true; sr.sprite = art[h / 7 % art.Length]; sr.transform.position = at; sr.color = new Color(1, 1, 1, Mathf.InverseLerp(0.3f, 0.7f, Living.Wet) * 0.8f);
                }
            }
            for (; n < _pool.Count; n++) _pool[n].enabled = false;
        }
        void OnDestroy() { PlayerController.WadeMud = 1f; }
    }
}
