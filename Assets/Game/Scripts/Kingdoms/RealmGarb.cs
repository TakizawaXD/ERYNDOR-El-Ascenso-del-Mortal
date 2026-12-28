using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WoodsGame
{
    /// <summary>What each kingdom puts on its knights besides the colour (2026-12-26), out of its flag: the lion's blue mane on a golden band, the
    /// sun, the horns of the moon and a torn cape, the wolf's pelt, the sunflower with its scarf, the feathers and the jaguar's skin. One
    /// crest and one cape (Tools/reinos/adornos.py), which follow the head of any knight through every animation: where the head is in
    /// each drawing is written in Resources/Reinos/cabezas.txt. A drawing without a line there (rolling, lying down) goes bare.</summary>
    public class RealmGarb : MonoBehaviour
    {
        struct Head { public Vector2 at; public bool left; }
        static Dictionary<string, Head> _heads; static readonly Dictionary<Sprite, Head?> _of = new Dictionary<Sprite, Head?>(); static readonly Dictionary<string, Sprite[]> _art = new Dictionary<string, Sprite[]>();
        SpriteRenderer _sr, _cape, _crest; Sprite[] _fr; Sprite _was; Vector3 _at; float _wind; bool _on;

        static Head? HeadOf(Sprite s)
        {
            if (s == null) return null; if (_of.TryGetValue(s, out var h)) return h;
            if (_heads == null)
            {
                _heads = new Dictionary<string, Head>(); var t = Resources.Load<TextAsset>("Reinos/cabezas"); if (t != null) foreach (var l in t.text.Split('\n')) { var p = l.Trim().Split(' '); if (p.Length == 4) _heads[p[0]] = new Head { at = new Vector2(int.Parse(p[1]), int.Parse(p[2])), left = p[3] == "-1" }; }
            }
            Head? r = _heads.TryGetValue(s.name, out var k) ? k : (Head?)null; _of[s] = r; return r;
        }
        /// <summary>Cape, cape in the wind, crest: 32x32 each, held by the crown of the head.</summary>
        public static Sprite[] Art(string realm)
        {
            if (_art.TryGetValue(realm, out var s) && (s.Length == 0 || s[0])) return s; var t = RealmArt.Picture(realm + "/adorno"); if (t == null) return _art[realm] = new Sprite[0];
            s = new Sprite[3]; for (int i = 0; i < 3; i++) s[i] = Sprite.Create(t, new Rect(i * 32, 0, 32, 32), new Vector2(0.5f, 18f / 32f), 16f, 0, SpriteMeshType.FullRect); return _art[realm] = s;
        }
        /// <summary>Crest of this drawing for a flat picture (the talk box): where it goes, in pixels from the feet, and whether it looks left.</summary>
        public static bool Crest(Sprite body, string realm, out Sprite crest, out Vector2 at, out bool left)
        {
            crest = null; at = default; left = false; var h = HeadOf(body); if (h == null || realm == null) return false; var a = Art(realm); if (a.Length < 3) return false; crest = a[2]; at = h.Value.at; left = h.Value.left; return true;
        }

        /// <summary>Puts the garb of a kingdom on a knight's drawing (null: takes it off). The whole body sorts as one piece.</summary>
        public static void Put(SpriteRenderer sr, string realm)
        {
            var g = sr.GetComponent<RealmGarb>(); if (realm == null) { if (g) g.Off(); return; } var art = Art(realm); if (art.Length < 3) return; if (g == null) g = sr.gameObject.AddComponent<RealmGarb>();
            g._sr = sr; g._fr = art; if (g._cape == null) { g._cape = g.Piece("Adorno_capa", -1); g._crest = g.Piece("Adorno_casco", 1); } g._crest.sprite = art[2]; g._was = null; g._on = true; g.enabled = true; g.LateUpdate();
        }
        SpriteRenderer Piece(string n, int over) { var o = new GameObject(n); o.transform.SetParent(transform, false); var s = o.AddComponent<SpriteRenderer>(); s.sortingLayerID = _sr.sortingLayerID; s.sortingOrder = _sr.sortingOrder + over; return s; }
        void Off() { _on = false; if (_cape) _cape.enabled = _crest.enabled = false; enabled = false; }

        void LateUpdate()
        {
            if (!_on || _sr == null) return; Vector3 p = _sr.transform.position; bool moving = (p - _at).sqrMagnitude > 1e-7f; _at = p; if (moving) _wind += Time.deltaTime * 5f; _cape.sprite = _fr[moving && (int)_wind % 2 == 0 ? 1 : 0];
            if (_cape.color != _sr.color) _cape.color = _crest.color = _sr.color; var s = _sr.sprite; if (s == _was && _cape.enabled == _sr.enabled) return; _was = s; var h = HeadOf(s); bool on = h != null && _sr.enabled; _cape.enabled = _crest.enabled = on; if (!on) return;
            var at = (Vector3)(h.Value.at / 16f); _cape.transform.localPosition = at; _crest.transform.localPosition = at; _cape.flipX = _crest.flipX = h.Value.left;
        }

        /// <summary>For somebody who is not a Walker: a sorting group on the root, so that cape and crest never mix with the neighbours.</summary>
        public static void Bind(GameObject root, SpriteRenderer sr) { var g = root.GetComponent<SortingGroup>(); if (g == null) g = root.AddComponent<SortingGroup>(); g.sortingLayerID = sr.sortingLayerID; g.sortingOrder = sr.sortingOrder; }
    }
}
