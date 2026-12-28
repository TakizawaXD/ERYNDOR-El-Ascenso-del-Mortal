using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The body of an enemy as it is drawn (2026-12-26): what you see is what you hit. Resources/Cuerpos.txt holds the silhouette of each
    /// one measured on its sheets (Tools/CharAnim/cuerpos.py), without thin horns, tails, spears or banners. The sword and the arrows find this body (a
    /// trigger); the circle at the feet only stops people from walking through it. It also says how far its own blow reaches.</summary>
    public class EnemyBody : MonoBehaviour
    {
        struct Row { public float x, half, low, tall, feet, reach, top; }
        static Dictionary<string, Row> _all;
        static Dictionary<string, Row> All
        {
            get
            {
                if (_all != null) return _all; _all = new Dictionary<string, Row>(); var t = Resources.Load<TextAsset>("Cuerpos"); if (t == null) return _all;
                foreach (var line in t.text.Split('\n'))
                {
                    var w = line.Trim().Split(' '); if (w.Length < 8 || line[0] == '#') continue; float F(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture);
                    _all[w[0]] = new Row { x = F(1), half = F(2), low = F(3), tall = F(4), feet = F(5), reach = F(6), top = F(7) };
                }
                return _all;
            }
        }
        public static bool Knows(string type) => type != null && All.ContainsKey(type);
        /// <summary>Its row: its type, or the drawing it wears (the lords of Hell change their type).</summary>
        static string Key(EnemyController e)
        {
            if (Knows(e.typeId)) return e.typeId; if (Knows("Hell" + e.typeId)) return "Hell" + e.typeId; var sp = e.BodySprite ? e.BodySprite.sprite : null; if (sp == null) return null;
            string n = sp.name.Split('_')[0]; return Knows(n) ? n : null;
        }

        EnemyController _e; CapsuleCollider2D _body; Transform _spr; float _x; int _side;
        /// <summary>Half the width of the body and how far the blow gets, in world units (they follow its size).</summary>
        public float Half => _half * _e.Scale;
        public float Reach => _reach * _e.Scale;
        float _half, _reach;
        public CapsuleCollider2D Shape => _body;

        public static EnemyBody Attach(EnemyController e)
        {
            if (e == null || e.BodySprite == null || Key(e) == null) return null; var b = e.GetComponent<EnemyBody>(); if (b == null) b = e.gameObject.AddComponent<EnemyBody>(); b.Measure(e); return b;
        }

        void Measure(EnemyController e)
        {
            _e = e; var r = All[Key(e)]; _spr = e.BodySprite.transform; float k = Mathf.Abs(_spr.localScale.y) / 16f;            // 16 pixels to the unit
            if (_body == null) { var go = new GameObject("Cuerpo"); go.layer = gameObject.layer; go.transform.SetParent(transform, false); _body = go.AddComponent<CapsuleCollider2D>(); _body.isTrigger = true; }
            float low = Mathf.Max(0f, r.low * k), top = Mathf.Max(low + 0.35f, (r.low + r.tall) * k); _half = Mathf.Max(0.2f, r.half * k); _x = r.x * k;
            _body.size = new Vector2(_half * 2f, top - low); _body.direction = _half * 2f > top - low ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical; _body.offset = new Vector2(0f, (low + top) / 2f);
            // the drawn weapon, but never a blow from the other side of the room, and never shorter than its own belly
            _reach = Mathf.Clamp(r.reach * k * 0.9f, _half + 0.45f, _half + 2.4f);
            var feet = GetComponent<CircleCollider2D>(); float s = Mathf.Max(0.2f, e.Scale);
            if (feet) { feet.radius = Mathf.Clamp(r.feet * k * s * 0.62f, 0.2f, e.isBoss ? 0.95f : 0.55f) / s; feet.offset = new Vector2(0f, feet.radius * 0.75f); }
            // low creatures: the shots go to their body, not over it
            if (!e.isBoss) e.bodyHeight = Mathf.Clamp((low + top) / 2f, 0.22f, e.bodyHeight);
            _side = 0; Turn();
        }

        void LateUpdate() { if (_e != null && _e.Side != _side) Turn(); }
        void Turn() { _side = _e.Side; _body.transform.localPosition = new Vector3(_x * _side + _spr.localPosition.x, 0f, 0f); }
    }
}
