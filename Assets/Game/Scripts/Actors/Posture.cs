using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What a creature does that is not fighting: lying down, eating, digging into the ground and coming out (2026-12-26). Each one has its own drawings
    /// (Resources/Natural/&lt;type&gt;_descansa|come|excava, Tools/CharAnim/naturales.py), taken from its own body; while one plays it replaces the animator's picture. It only runs while one plays.</summary>
    public class Posture : MonoBehaviour
    {
        static Dictionary<string, (int w, float foot)> _all;
        static Dictionary<string, (int w, float foot)> All
        {
            get
            {
                if (_all != null) return _all; _all = new Dictionary<string, (int, float)>(); var t = Resources.Load<TextAsset>("Natural"); if (t == null) return _all;
                foreach (var line in t.text.Split('\n')) { var w = line.Trim().Split(' '); if (w.Length >= 3) _all[w[0]] = (int.Parse(w[1]), float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture)); } return _all;
            }
        }
        public static bool Knows(string type) => type != null && All.ContainsKey(type);

        EnemyController _e; SpriteRenderer _sr; Sprite[] _f; float _t0, _fps; bool _loop, _back, _flip; public string Current { get; private set; } = "";
        public float Seconds => _f == null ? 0f : _f.Length / _fps;
        public static Posture On(EnemyController e) { if (e == null || !Knows(e.typeId)) return null; var p = e.GetComponent<Posture>(); if (p == null) { p = e.gameObject.AddComponent<Posture>(); p._e = e; p._sr = e.BodySprite; p.enabled = false; } return p; }
        /// <summary>"emerge" is digging played backwards. False if it has no such drawing.</summary>
        public bool Play(string pose, float fps, bool loop = false)
        {
            var r = All[_e.typeId]; _back = pose == "emerge"; var f = StripArt.Get("Natural/" + _e.typeId + "_" + (_back ? "excava" : pose), r.w, r.foot); if (f.Length == 0 || _sr == null) return false; _f = f; _fps = fps; _loop = loop; _t0 = Time.time; enabled = true; Current = pose; return true;
        }
        public void Stop() { enabled = false; if (_f == null) return; _f = null; Current = ""; if (_flip && _sr) _sr.flipX = false; _flip = false; }
        void LateUpdate()
        {
            if (_f == null || _sr == null) { enabled = false; return; } if (_e.health.IsDead) { Stop(); return; }
            int i = Mathf.FloorToInt((Time.time - _t0) * _fps); if (_loop) i %= _f.Length; else if (i >= _f.Length) { Stop(); return; }
            _sr.sprite = _f[_back ? _f.Length - 1 - i : i]; _flip = _e.Side < 0; _sr.flipX = _flip;
        }
    }
}
