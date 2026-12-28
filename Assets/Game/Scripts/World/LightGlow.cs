using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>An additive glow sprite that fades in with the dark.</summary>
    public class LightGlow : MonoBehaviour
    {
        static readonly List<LightGlow> All = new List<LightGlow>();
        static float _intensity;
        public Color color = new Color(1f, 0.7f, 0.35f);
        public float strength = 0.8f;
        public float flicker = 0.08f;
        [HideInInspector] public float extra = 1f;
        public bool alwaysOn;          // interiors: fireplaces glow even at noon
        SpriteRenderer _sr;
        float _seed;

        public static LightGlow Attach(Transform parent, Vector2 offset, float radius, Color color, float strength, bool alwaysOn = false)
        {
            var a = GameAssets.I;
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = a ? a.lightSprite : null;
            if (a && a.matAdditive) sr.sharedMaterial = a.matAdditive;
            sr.sortingOrder = DayNightLighting.OverlayOrder + 1;
            float s = sr.sprite ? radius * 2f / (sr.sprite.rect.width / sr.sprite.pixelsPerUnit) : radius;
            go.transform.localScale = new Vector3(s / Mathf.Max(0.01f, parent.lossyScale.x), s / Mathf.Max(0.01f, parent.lossyScale.y), 1);
            var g = go.AddComponent<LightGlow>();
            g.color = color; g.strength = strength; g.alwaysOn = alwaysOn; g.Apply();      // its own colour from the first frame (it stayed orange until the light changed)
            return g;
        }

        void Awake() { _sr = GetComponent<SpriteRenderer>(); _seed = Random.value * 10f; }
        void Start() { PerfCuller.Register(this); }
        int _at = -1;                  // place in All: leaving the list costs nothing however long it is
        void OnEnable() { _at = All.Count; All.Add(this); Apply(); }
        void OnDisable()
        {
            if (_at < 0 || _at >= All.Count || All[_at] != this) { All.Remove(this); return; }
            int last = All.Count - 1; var g = All[last]; All[_at] = g; g._at = _at; All.RemoveAt(last); _at = -1;
        }

        public static void SetIntensity(float v)
        {
            if (Mathf.Abs(v - _intensity) < 0.001f && !FramePacing.Every(4)) return;
            _intensity = v;
            // only glows on screen need their flicker: an enabled glow out of view keeps its colour until it comes back
            for (int i = 0; i < All.Count; i++) { var g = All[i]; if (!g._sr || !g._sr.enabled || g._sr.isVisible) g.Apply(); }
        }

        /// <summary>Overall strength of every glow (lights were too strong in caves and dark places).</summary>
        public const float Global = 0.7f;

        void Apply()
        {
            if (_sr == null) return;
            // "always on" lights (fireplaces, torches, braziers, enemy eyes) keep a floor indoors and underground; out in the
            // daylight they fade almost away, so street torches no longer leave white blots on the walls at noon
            bool sheltered = Interior.Current != null || WorldInfo.PlayerUnderground;
            float k = alwaysOn ? Mathf.Max(sheltered ? 0.45f : 0.1f, _intensity) : _intensity;
            k *= Global * GfxSettings.LightMul;
            float f = 1f + Mathf.Sin(Time.time * 9f + _seed) * flicker + Mathf.Sin(Time.time * 23f + _seed * 3f) * flicker * 0.5f;
            float a = Mathf.Clamp01(k * strength * f * extra);
            _sr.enabled = a > 0.02f;
            _sr.color = new Color(color.r, color.g, color.b, a);
        }
    }
}
