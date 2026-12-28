using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>What stands in the Void: lamps, ruins, graves of worlds, ores, chests, rifts and stones (art: Tools/ArtGen2/void_art.py).</summary>
    public partial class VoidDimension
    {
        static readonly Dictionary<string, (float w, float h)> Solid = new Dictionary<string, (float, float)>
        {
            ["arbol"] = (1.1f, 0.5f), ["arbol2"] = (1.1f, 0.5f), ["arbol_ojo"] = (1.2f, 0.5f), ["farol"] = (0.4f, 0.3f), ["espejo"] = (1.2f, 0.35f), ["campana"] = (1.6f, 0.4f), ["cristal"] = (1.2f, 0.45f), ["monolito"] = (1.1f, 0.45f), ["puerta_rota"] = (0f, 0f),
            ["columna"] = (0.9f, 0.45f), ["barco"] = (3.4f, 0.8f), ["mano"] = (1.3f, 0.5f), ["mundo"] = (2.4f, 0.8f), ["lapida"] = (0.8f, 0.35f), ["lapida2"] = (0.8f, 0.35f), ["lapida3"] = (0.8f, 0.35f), ["reloj"] = (1.4f, 0.5f), ["casa_rota"] = (2.8f, 0.9f), ["costillas"] = (0f, 0f),
            ["torre"] = (2.2f, 0.9f), ["muralla"] = (2.8f, 0.7f), ["estatua"] = (1.2f, 0.5f), ["jaula"] = (1f, 0.4f),
        };
        static readonly Dictionary<string, (Color c, float r, float y)> Glows = new Dictionary<string, (Color, float, float)>
        {
            ["farol"] = (new Color(0.78f, 0.86f, 1f), 4.4f, 1.9f), ["cristal"] = (Violet, 2.6f, 0.9f), ["cristalito"] = (Violet, 1.3f, 0.3f), ["hongo"] = (new Color(0.4f, 1f, 0.85f), 1.4f, 0.3f), ["arbol_ojo"] = (Blood, 2f, 1.8f), ["espejo"] = (Spectral, 2f, 1f),
            ["monolito"] = (Abyssal, 2f, 1f), ["grieta"] = (Violet, 2.2f, 0f), ["mundo"] = (Abyssal, 3.4f, 1.4f), ["reloj"] = (Spectral, 1.8f, 1f), ["torre"] = (Blood, 2.8f, 2f),
        };

        void Prop(string kind, Vector2 at)
        {
            bool air = kind == "roca_flotante" || kind == "deriva" || kind == "deriva_grande" || kind == "burbuja", flat = kind == "grieta" || kind == "raiz" || kind == "piedrita" || kind == "huesos", far = kind == "silueta";
            var sr = Anim(kind, at, far ? -98 : flat ? -92 : kind.StartsWith("deriva") ? -97 : 0, 6f, !flat && !far); if (sr.sprite == null) { Destroy(sr.gameObject); return; } sr.name = kind; int seed = Mathf.Abs(Mathf.RoundToInt(at.x * 7 + at.y * 13)); if (seed % 2 == 0 && kind != "farol" && kind != "reloj") sr.flipX = true;
            if (Solid.TryGetValue(kind, out var s) && s.w > 0f) Box(sr, s.w, s.h);
            if (Glows.TryGetValue(kind, out var g)) LightGlow.Attach(sr.transform, new Vector2(0, g.y), g.r, g.c, kind == "farol" ? 0.95f : 0.55f, true);
            if (kind == "cristalito" || kind == "hongo") { var bk = sr.gameObject.AddComponent<Breakable>(); bk.hits = 1; bk.coinChance = 0.08f; bk.potionChance = 0.03f; bk.matDrop = kind == "hongo" ? "esencia_vacio" : "cristal_oscuridad"; bk.matChance = 0.28f; }
            var how = air ? VoidThing.How.Float : far || kind == "ojos" ? VoidThing.How.Vanish : kind.StartsWith("arbol") ? VoidThing.How.Bend : kind == "campana" ? VoidThing.How.Ring : kind == "monolito" || kind == "estatua" || kind == "espejo" || kind == "puerta_rota" || kind == "columna" ? VoidThing.How.React : VoidThing.How.None;
            if (how != VoidThing.How.None) { var v = sr.gameObject.AddComponent<VoidThing>(); v.how = how; v.wide = kind.StartsWith("deriva") ? 2.4f : 0f; }
        }

        void Ore(string id, Vector2 at)
        {
            int kind = Array.IndexOf(CraftDB.GatherKinds, id); if (kind < 0) { Debug.LogWarning("[Void] no gather kind " + id); return; }
            var f = PackFx.Frames("VoidFx/ore_" + id); var sr = Sprite("VoidOre", f.Length > 0 ? f[0] : null, at, 0, true); Box(sr, 1f, 0.4f); var g = sr.gameObject.AddComponent<Gatherable>(); g.kind = kind; g.ready = sr.sprite; g.picked = f.Length > 1 ? f[1] : null; g.promptHeight = 1.7f;
            LightGlow.Attach(sr.transform, new Vector2(0, 0.6f), 1.8f, id == "residuo_entidad" ? Blood : id == "mineral_abismal" ? Abyssal : id == "fragmento_realidad" ? Spectral : Violet, 0.55f, true);
        }

        void AddChest(GameAssets a, Vector2 at)
        {
            if (a.hellChest == null || a.hellChest.Length == 0) return; var sr = Sprite("Chest", a.hellChest[0], at, 0, true); sr.color = new Color(0.72f, 0.66f, 1f); Box(sr, 0.85f, 0.55f);
            var ch = sr.gameObject.AddComponent<Chest>(); ch.frames = a.hellChest; ch.coins = 60; ch.potions = 1; LightGlow.Attach(sr.transform, new Vector2(0, 0.4f), 1.8f, Violet, 0.6f, true);
        }

        void Stone(string id, Vector2 at)
        {
            _stones[id] = at; var sr = Anim("piedra", at, 0, 6f, true); sr.name = "VoidStone_" + id; Box(sr, 1.1f, 0.45f); var g = LightGlow.Attach(sr.transform, new Vector2(0, 1f), 4f, Spectral, 0.8f, true); var w = sr.gameObject.AddComponent<VoidWaystone>(); w.id = id; w.glow = g; w.promptHeight = 2.4f;
        }

        void Rift(string id, Vector2 a, Vector2 b)
        {
            VoidRift One(Vector2 at, Vector2 to) { var sr = Anim("fisura", at, 0, 9f, true); sr.name = "VoidRift_" + id; LightGlow.Attach(sr.transform, new Vector2(0, 1.2f), 3f, Violet, 0.8f, true); var r = sr.gameObject.AddComponent<VoidRift>(); r.id = id; r.to = to + Vector2.down * 0.9f; r.promptHeight = 2.8f; _rifts.Add(r); return r; }
            One(a, b); One(b, a);
        }
        /// <summary>Pulls the hero that way for a while (gravity, the whirlpool, the gravedigger).</summary>
        public static void Pull(Vector2 v, float seconds) { if (_root) { _root._pull = v; _root._pullUntil = Time.time + seconds; } }
    }

    /// <summary>The scenery that notices you.</summary>
    public class VoidThing : MonoBehaviour
    {
        public enum How { None, Float, Vanish, Bend, Ring, React }
        public How how; public float wide; SpriteRenderer _sr; Vector3 _at; float _ph, _next, _k;
        void Start() { _sr = GetComponent<SpriteRenderer>(); _at = transform.position; _ph = _at.x * 1.7f + _at.y; }
        void Update()
        {
            if (_sr == null || !_sr.isVisible && how != How.Vanish) return; var p = PlayerController.Current; if (p == null) return; float d = Vector2.Distance(p.transform.position, _at), t = Time.time;
            switch (how)
            {
                case How.Float: transform.position = _at + new Vector3(Mathf.Sin(t * 0.13f + _ph) * wide, Mathf.Sin(t * 0.8f + _ph) * 0.22f + Mathf.Cos(t * 0.11f + _ph) * wide * 0.5f, 0); break;
                case How.Vanish: _k = Mathf.MoveTowards(_k, d < 5.5f ? 0f : 0.85f, Time.deltaTime * (d < 5.5f ? 2.2f : 0.35f)); _sr.color = new Color(1f, 1f, 1f, _k * (0.8f + 0.2f * Mathf.Sin(t * 1.3f + _ph))); break;
                case How.Bend: float near = Mathf.Clamp01(1f - d / 5f); transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.7f + _ph) * 1.6f + near * 4f * Mathf.Sign(p.transform.position.x - _at.x) * -1f); transform.localScale = new Vector3(1f + 0.025f * Mathf.Sin(t * 0.9f + _ph), 1f + 0.035f * Mathf.Sin(t * 0.6f + _ph), 1f); break;
                case How.Ring: if (d < 2.4f && t > _next) { _next = t + 14f; Sfx.PlayAt("bell", _at, 0.6f); Motes.Ring((Vector2)_at + Vector2.up * 1.6f, new Color(0.6f, 0.75f, 1f), 26, 5f); CameraFollow.Shake(0.3f, 0.04f); } break;
                case How.React: _k = Mathf.MoveTowards(_k, d < 3.6f ? 1f : 0f, Time.deltaTime * 1.4f); _sr.color = Color.Lerp(new Color(0.82f, 0.8f, 0.9f), Color.white, _k); if (_k > 0.6f && t > _next) { _next = t + 0.28f; Motes.One((Vector2)_at + new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.1f, 1.4f)), Vector2.up * 0.9f, new Color(0.7f, 0.6f, 1f), 0.8f, 1f); } break;
            }
        }
    }
}
