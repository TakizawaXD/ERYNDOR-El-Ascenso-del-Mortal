using UnityEngine;

namespace WoodsGame
{
    /// <summary>The swing trail of the equipped weapon: white arc sheets rotated to the facing and tinted by rarity/element.</summary>
    public static class WeaponFx
    {
        public static void Swing(string fx, Vector2 at, Vector2 facing, float radius, ItemDef w) => Swing(fx, at, facing, radius, w, Element.None);

        /// <summary>The swing, tinted by the element the blow really carries (oils, class perks and skills included).</summary>
        public static void Swing(string fx, Vector2 at, Vector2 facing, float radius, ItemDef w, Element el)
        {
            var a = GameAssets.I;
            var frames = a ? a.WeaponFxFrames(fx) : null;
            if (frames == null || frames.Length == 0) return;
            var go = new GameObject("swing_" + fx);
            go.transform.position = at;
            float ang = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0, 0, ang);
            float s = Mathf.Clamp(radius / 0.75f, 0.7f, 1.6f);
            go.transform.localScale = new Vector3(s, s, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = 120;
            sr.color = el != Element.None ? ElementColor(el) : Tint(w);
            var an = go.AddComponent<SpriteAnim>();
            an.frames = frames; an.fps = fx == "greatsword" || fx == "impact" ? 16f : 22f;
        }

        // ------------------------------------------------------------ elements (2026-11-30)
        public static Color ElementColor(Element e)
        {
            switch (e)
            {
                case Element.Fire: return new Color(1f, 0.55f, 0.2f, 0.95f);
                case Element.Frost: return new Color(0.62f, 0.9f, 1f, 0.95f);
                case Element.Venom: return new Color(0.6f, 1f, 0.35f, 0.95f);
                case Element.Holy: return new Color(1f, 0.9f, 0.45f, 0.95f);
                default: return new Color(0.95f, 0.9f, 0.82f, 0.9f);
            }
        }

        /// <summary>What a shot of that element leaves when it hits: fire explodes, frost and venom splash, holy sparkles.</summary>
        public static FxKind ImpactOf(Element e) => e == Element.Fire ? FxKind.Explosion : e == Element.Frost || e == Element.Venom ? FxKind.Splash : e == Element.Holy ? FxKind.Sparkle : FxKind.Hit;

        /// <summary>A burst of the element where a blow lands: flames, ice shards, poison, golden runes.</summary>
        public static void ElementBurst(Vector2 at, Element e, float scale = 1f, bool burnTrees = true)
        {
            // v2.0: drawn sheets of their own (Tools/ArtGen2/fx2.py), a sound, and the ground suffers it
            string n = e == Element.Fire ? "fire" : e == Element.Frost ? "frost" : e == Element.Venom ? "venom" : e == Element.Holy ? "holy" : null;
            if (n == null) return;
            Play(n, at, Color.white, scale * 1.35f, 20f, 122);
            TerrainFx.Hit(at, e, scale, burnTrees);
        }

        static Material _trailMat;
        /// <summary>A short glowing streak behind a shot.</summary>
        public static void Trail(GameObject go, Color c, float width)
        {
            if (go == null || go.GetComponent<TrailRenderer>() != null) return;
            if (_trailMat == null) { var sh = Shader.Find("Sprites/Default"); if (sh == null) return; _trailMat = new Material(sh); }
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = _trailMat;
            tr.time = 0.18f; tr.minVertexDistance = 0.05f;
            tr.startWidth = width; tr.endWidth = 0f;
            var end = c; end.a = 0f;
            tr.startColor = c; tr.endColor = end;
            tr.sortingOrder = 117;
            tr.numCapVertices = 2;
        }

        static readonly System.Collections.Generic.List<(string fx, Vector2 at, float until)> _recent = new System.Collections.Generic.List<(string, Vector2, float)>();
        /// <summary>One clear effect instead of a pile (v2.0): the same one on the same spot waits its turn, and there are
        /// never more than fourteen at once.</summary>
        static bool Crowded(string fx, Vector2 at)
        {
            float now = Time.time;
            _recent.RemoveAll(r => r.until < now || r.until > now + 1f);
            if (_recent.Count >= 14) return true;
            foreach (var r in _recent) if (r.fx == fx && r.until - now > 0.18f && (r.at - at).sqrMagnitude < 0.36f) return true;
            _recent.Add((fx, at, now + 0.3f));
            return false;
        }

        /// <summary>One-shot effect sheet (Assets/Art/Effects/Weapons/fx_&lt;name&gt;_anim_32x32.png) at a point.</summary>
        public static GameObject Play(string fx, Vector2 at, Color color, float scale = 1f, float fps = 18f, int order = 119, float angle = 0f)
        {
            if (Crowded(fx, at)) return null;
            var a = GameAssets.I;
            var v2 = TerrainFx.Sheet(fx);
            var frames = v2 ?? (a ? a.WeaponFxFrames(fx) : null);
            if (frames == null || frames.Length == 0) return null;
            if (v2 != null) { if (fx == "shockwave" && scale >= 1.3f) TerrainFx.Crack(at, scale); scale *= 0.72f; fps *= 1.3f; }      // the new sheets are 48 px and longer
            var go = new GameObject("fx_" + fx);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, 0, angle);
            go.transform.localScale = new Vector3(scale, scale, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0]; sr.sortingOrder = order; sr.color = color;
            var an = go.AddComponent<SpriteAnim>();
            an.frames = frames; an.fps = fps;
            return go;
        }

        /// <summary>Ground shockwave + dust of the heavy weapons (hammer, heavy axe, greatsword slams).</summary>
        public static void Shockwave(Vector2 at, float radius, ItemDef w)
        {
            var c = w != null && w.element != Element.None ? Tint(w) : new Color(0.95f, 0.9f, 0.82f, 0.9f);
            Play("shockwave", at + Vector2.down * 0.35f, c, Mathf.Clamp(radius * 1.6f, 1f, 2.4f), 16f, 5);
            Fx.Spawn(FxKind.Dust, at + Vector2.down * 0.4f, 6);
        }

        /// <summary>Sparks of metal on metal (blocks, parries, ripostes).</summary>
        public static void Spark(Vector2 at, Color c) => Play("spark", at, c, 1f, 22f, 121);

        public static Color Tint(ItemDef w)
        {
            switch (w.element)
            {
                case Element.Fire: return new Color(1f, 0.62f, 0.3f, 0.95f);
                case Element.Frost: return new Color(0.6f, 0.88f, 1f, 0.95f);
                case Element.Venom: return new Color(0.65f, 1f, 0.4f, 0.95f);
                case Element.Holy: return new Color(1f, 0.9f, 0.5f, 0.95f);
            }
            var c = w.RarityColor; c.a = 0.85f;
            return w.rarity == Rarity.Common ? new Color(1, 1, 1, 0.8f) : c;
        }
    }
}
