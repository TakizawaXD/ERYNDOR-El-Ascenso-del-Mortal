using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Night darkening + warm lights in the built-in 2D renderer: a camera-sized quad with a multiply shader tints
    /// the world by the ambient colour, then additive radial glows (campfires, torches, windows, the player's lantern) are drawn on top.</summary>
    [RequireComponent(typeof(Camera))]
    public class DayNightLighting : MonoBehaviour
    {
        public const int OverlayOrder = 1000;
        SpriteRenderer _overlay, _sunGlow;
        Camera _cam;
        LightGlow _lantern;
        static Sprite _white;

        void Start()
        {
            _cam = GetComponent<Camera>();
            var a = GameAssets.I;
            var go = new GameObject("NightOverlay");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0, 9f);
            _overlay = go.AddComponent<SpriteRenderer>();
            _overlay.sprite = White;
            _overlay.sortingOrder = OverlayOrder;
            if (a && a.matMultiply) _overlay.sharedMaterial = a.matMultiply;
            // sunrise / sunset: a warm light that falls from the top of the screen, as if the low sun lit the sky
            var sg = new GameObject("SunsetGlow");
            sg.transform.SetParent(transform, false);
            sg.transform.localPosition = new Vector3(0, 0, 9f);
            _sunGlow = sg.AddComponent<SpriteRenderer>();
            _sunGlow.sprite = SkyGradient;
            _sunGlow.sortingOrder = OverlayOrder + 1;
            if (a && a.matAdditive) _sunGlow.sharedMaterial = a.matAdditive;
            _sunGlow.enabled = false;
            if (GetComponent<ZoneAtmosphere>() == null) gameObject.AddComponent<ZoneAtmosphere>();   // region light, fog and particles
            // the player's lantern: small, so the night stays dark but you always see yourself
            var p = PlayerController.Current;
            if (p != null) _lantern = LightGlow.Attach(p.transform, new Vector2(0, 0.6f), 3.0f, new Color(1f, 0.78f, 0.5f), 0.45f);
        }

        public static Sprite White
        {
            get
            {
                if (_white) return _white;
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px); t.Apply();
                return _white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            }
        }

        static Sprite _sky;
        /// <summary>A tall soft gradient: opaque at the top, gone by the middle of the screen.</summary>
        static Sprite SkyGradient
        {
            get
            {
                if (_sky) return _sky;
                const int H = 64;
                var t = new Texture2D(1, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[H];
                for (int y = 0; y < H; y++)
                {
                    float k = Mathf.Clamp01((y / (float)(H - 1) - 0.35f) / 0.65f);       // 0 below 35 % height, 1 at the top
                    k = k * k;
                    px[y] = new Color32(255, 255, 255, (byte)(255 * k));
                }
                t.SetPixels32(px); t.Apply();
                return _sky = Sprite.Create(t, new Rect(0, 0, 1, H), new Vector2(0.5f, 0.5f), 1);
            }
        }

        void LateUpdate()
        {
            if (_cam == null || _overlay == null) return;
            float h = _cam.orthographicSize * 2f + 2f;
            _overlay.transform.localScale = new Vector3(h * _cam.aspect + 2f, h, 1);
            bool inside = Interior.Current != null;
            bool nada = !inside && VoidDimension.PlayerInside;           // the Void: each region its darkness, bent by its sky (VoidDimension.Live)
            bool hell = !inside && Beyond.Inside;           // Hell: a red sky that breathes like a furnace
            bool cave = !inside && !hell && WorldInfo.PlayerUnderground; // underground: always deep dark, torches and your lantern
            bool castle = !inside && !hell && DungeonAtmosphere.Inside;  // 2026-12-06: the castles are lit, in a cold, sickly light
            float flick = 0.96f + 0.04f * Mathf.PerlinNoise(Time.time * 1.7f, 2.3f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 0.9f);
            Color amb = inside ? new Color(1f, 0.93f, 0.84f) : castle ? new Color(0.62f, 0.6f, 0.7f) * flick : nada ? VoidDimension.Tint * (0.97f + 0.05f * pulse) : hell ? HellDimension.Tint * (0.94f + 0.12f * pulse)          // each region of Hell has its own sky
                      : cave && SouthDungeon.InSewer ? new Color(0.68f, 0.68f, 0.74f) * flick : cave ? new Color(0.36f, 0.34f, 0.44f) * ZoneAtmosphere.Tint
                      : DayNight.Ambient(DayNight.Clock) * ZoneAtmosphere.Tint;
            amb.a = 1f;
            _overlay.color = amb;
            _overlay.enabled = amb != Color.white;
            if (_sunGlow)
            {
                float glow = inside || hell || cave ? 0f : DayNight.SunsetGlow(DayNight.Clock);
                var ws = WeatherSystem.Current;
                if (ws != null) glow *= 1f - 0.7f * ws.Overcast;                 // clouds and rain hide the sunset
                _sunGlow.enabled = glow > 0.01f;
                if (_sunGlow.enabled)
                {
                    float hh = _cam.orthographicSize * 2f + 2f;
                    _sunGlow.transform.localScale = new Vector3(hh * _cam.aspect + 2f, hh / 64f, 1);
                    bool evening = DayNight.Clock > 12 * 60;
                    var col = evening ? new Color(1f, 0.45f, 0.18f) : new Color(1f, 0.55f, 0.45f);   // orange sunset, pink dawn
                    _sunGlow.color = new Color(col.r * glow * 0.32f, col.g * glow * 0.32f, col.b * glow * 0.32f, 1f);
                }
            }
            float dark = inside ? 0.35f : castle ? 0.9f : nada ? 0.8f : hell ? 0.62f : cave ? 0.75f : Mathf.Max(DayNight.Darkness(DayNight.Clock), ZoneAtmosphere.Gloom);   // caves: was 0.95, glows washed out
            LightGlow.SetIntensity(dark);
            if (_lantern) _lantern.extra = inside ? 0f : 1f;
        }
    }
}
