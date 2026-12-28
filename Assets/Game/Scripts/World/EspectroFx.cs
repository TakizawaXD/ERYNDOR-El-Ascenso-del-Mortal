using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The green ghost-fire of El Espectro Fatuo (2026-12-26), redrawn from the user's own sheet by Tools/CharAnim/espectro.py into
    /// Resources/EspectroFx: comets, slashes, the burst where they end, the vortex he steps through and the column that rises from a mark.</summary>
    public static class EspectroFx
    {
        public const string TypeId = "EspectroFatuo";
        public static readonly Color Glow = new Color(0.4f, 1f, 0.3f);
        static readonly Dictionary<string, Sprite[]> _cache = new Dictionary<string, Sprite[]>();

        /// <summary>One row of frames w pixels wide; the pixels stay whole (point filter).</summary>
        public static Sprite[] Frames(string file, int w, float ppu, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            if (_cache.TryGetValue(file, out var f) && (f.Length == 0 || f[0] != null)) return f;
            var tex = Resources.Load<Texture2D>("EspectroFx/" + file);
            if (tex == null) { Debug.LogWarning("[EspectroFx] missing Resources/EspectroFx/" + file); return _cache[file] = new Sprite[0]; }
            tex.filterMode = FilterMode.Point; f = new Sprite[tex.width / w];
            for (int i = 0; i < f.Length; i++) f[i] = Sprite.Create(tex, new Rect(i * w, 0, w, tex.height), new Vector2(pivotX, pivotY), ppu);
            return _cache[file] = f;
        }

        public static Sprite[] Bolt => Frames("bolt", 112, 48f, 0.7f);
        public static Sprite[] Slash => Frames("slash", 100, 40f);
        public static Sprite[] Burst => Frames("burst", 120, 48f);
        public static Sprite[] Whirl => Frames("vortex", 128, 32f);
        public static Sprite[] Column => Frames("pillar", 72, 32f, 0.5f, 0.06f);

        /// <summary>A comet (or a flying slash) that bursts in a ring of light where it ends.</summary>
        public static Projectile Comet(Vector2 from, Vector2 dir, float speed, int dmg, Transform owner, bool slash = false)
        {
            var a = GameAssets.I; if (a == null || a.fireballPrefab == null) return null;
            var pr = Projectile.Fire(a.fireballPrefab, from, dir, speed, dmg, Team.Enemy, owner); if (pr == null) return null;
            pr.element = Element.Venom; pr.life = 3.6f; var frames = slash ? new[] { Slash[0] } : Bolt; var sr = pr.GetComponentInChildren<SpriteRenderer>();
            if (frames.Length > 0 && sr)
            {
                sr.color = Color.white; sr.sprite = frames[0];
                var an = sr.GetComponent<SpriteAnim>() ?? pr.GetComponentInChildren<SpriteAnim>(); if (an == null) an = sr.gameObject.AddComponent<SpriteAnim>();
                an.frames = frames; an.fps = 12f; an.loop = true; an.destroyAtEnd = false;
            }
            pr.gameObject.AddComponent<End>(); LightGlow.Attach(pr.transform, Vector2.zero, 1.4f, Glow, 0.7f, true); return pr;
        }

        public static void Vortex(Vector2 at) { var w = Whirl; if (w.Length == 4) LichFx.Play(new[] { w[0], w[1], w[2], w[3], w[0], w[1] }, at + Vector2.up * 1.6f, 16f, 90); }
        public static void Pillar(Vector2 at) => LichFx.Play(Column, at, 13f, 110);

        class End : MonoBehaviour { void OnDestroy() { if (gameObject.scene.isLoaded && !GameManager.Transitioning) LichFx.Play(Burst, transform.position); } }
    }
}
