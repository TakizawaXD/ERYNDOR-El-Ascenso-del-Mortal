using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The own projectiles of El Lich Pestilente (2026-12-05), cut from the Lich King pack's FX that the game never
    /// used (Tools/CharAnim/lichpack.py writes them to Resources/LichFx): the PLAGUE SKULL (violet and green, poisons), the
    /// FIRE SKULL (burns), their bursts on impact, and the summoning circle used for the MIASMA pools that poison whoever
    /// stands in them.</summary>
    public static class LichFx
    {
        public enum Kind { Plague, Ember, Wisp }
        const float BoltPPU = 34f, BigPPU = 30f;

        static readonly Dictionary<string, Sprite[]> _cache = new Dictionary<string, Sprite[]>();

        public static Sprite[] Frames(string file, int w, int h, float ppu)
        {
            if (_cache.TryGetValue(file, out var f)) return f;
            var tex = Resources.Load<Texture2D>("LichFx/" + file);
            if (tex == null) { Debug.LogWarning("[LichFx] missing Resources/LichFx/" + file); return _cache[file] = new Sprite[0]; }
            tex.filterMode = FilterMode.Point;
            int n = tex.width / w;
            f = new Sprite[n];
            for (int i = 0; i < n; i++) f[i] = Sprite.Create(tex, new Rect(i * w, tex.height - h, w, h), new Vector2(0.62f, 0.5f), ppu);
            return _cache[file] = f;
        }

        // Wisp: the green ghost-fire of El Espectro Fatuo (Tools/CharAnim/wispwraith.py), with no circle of its own
        static string Key(Kind k) => k == Kind.Plague ? "plague" : k == Kind.Wisp ? "wisp" : "ember";
        // the wisp's frames are HD (twice the pixels): same size on screen, twice the pixels per unit
        public static Sprite[] Bolt(Kind k) => k == Kind.Wisp ? Frames("wisp_bolt", 102, 66, BoltPPU * 2) : Frames(Key(k) + "_bolt", 51, 33, BoltPPU);
        public static Sprite[] Impact(Kind k) => k == Kind.Wisp ? Frames("wisp_impact", 116, 116, BoltPPU * 2) : Frames(Key(k) + "_impact", 58, 58, BoltPPU);
        public static Sprite[] Circle(Kind k) => Frames(Key(k == Kind.Wisp ? Kind.Plague : k) + "_circle", 128, 80, BigPPU);
        public static Color Glow(Kind k) => k == Kind.Ember ? new Color(1f, 0.55f, 0.15f) : k == Kind.Wisp ? new Color(0.4f, 1f, 0.3f) : new Color(0.62f, 1f, 0.25f);

        /// <summary>Fires one skull. Plague skulls poison, fire skulls burn (the element does it, see Health.Damage).</summary>
        public static Projectile Shoot(Kind k, Vector2 from, Vector2 dir, float speed, int dmg, Team team, Transform owner)
        {
            var a = GameAssets.I;
            if (a == null || a.fireballPrefab == null) return null;
            var pr = Projectile.Fire(a.fireballPrefab, from, dir, speed, dmg, team, owner);
            if (pr == null) return null;
            pr.element = k == Kind.Ember ? Element.Fire : Element.Venom;          // green fire poisons
            pr.life = 3.6f;
            var frames = Bolt(k);
            var sr = pr.GetComponentInChildren<SpriteRenderer>();
            if (frames.Length > 0 && sr)
            {
                sr.color = Color.white;
                sr.sprite = frames[0];
                var anim = sr.GetComponent<SpriteAnim>() ?? pr.GetComponentInChildren<SpriteAnim>();
                if (anim == null) anim = sr.gameObject.AddComponent<SpriteAnim>();
                anim.frames = frames; anim.fps = 12f; anim.loop = true; anim.destroyAtEnd = false;
            }
            pr.gameObject.AddComponent<SkullImpact>().kind = k;
            LightGlow.Attach(pr.transform, Vector2.zero, 1.2f, Glow(k), 0.7f, true);
            return pr;
        }

        /// <summary>A one-shot animation (impact burst).</summary>
        public static void Play(Sprite[] frames, Vector2 at, float fps = 14f, int order = 120)
        {
            if (frames == null || frames.Length == 0) return;
            var go = new GameObject("LichFx");
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0]; sr.sortingOrder = order;
            var an = go.AddComponent<SpriteAnim>();
            an.frames = frames; an.fps = fps; an.loop = false; an.destroyAtEnd = true;
        }

        /// <summary>The skull bursts where it ends (hit, wall or timeout).</summary>
        class SkullImpact : MonoBehaviour
        {
            public Kind kind;
            void OnDestroy()
            {
                if (!gameObject.scene.isLoaded || GameManager.Transitioning) return;
                Play(Impact(kind), transform.position);
            }
        }
    }

    /// <summary>A pool of miasma (the plague summoning circle on the floor): a short warning, then it poisons whoever stands
    /// in it every half second (the player only), and fades. Fire pools burn instead.</summary>
    public class MiasmaPool : MonoBehaviour
    {
        LichFx.Kind _kind;
        float _born, _armAt, _until, _next, _radius;
        Transform _owner;
        int _dmg;
        SpriteRenderer _sr;
        Sprite[] _frames;

        public static MiasmaPool Spawn(LichFx.Kind kind, Vector2 at, float radius, float warn, float seconds, int dmg, Transform owner)
        {
            var go = new GameObject("Miasma");
            go.transform.position = at;
            var m = go.AddComponent<MiasmaPool>();
            m._kind = kind; m._born = Time.time; m._armAt = Time.time + warn; m._until = m._armAt + seconds;
            m._radius = radius; m._dmg = Mathf.Max(1, dmg); m._owner = owner;
            m._sr = go.AddComponent<SpriteRenderer>();
            m._frames = LichFx.Circle(kind);
            if (m._frames.Length > 0) m._sr.sprite = m._frames[0];
            m._sr.sortingOrder = -11;                                     // on the floor, over the blood
            float s = radius / 1.9f;
            go.transform.localScale = new Vector3(s, s, 1f);
            m._sr.color = new Color(1f, 1f, 1f, 0.45f);
            return m;
        }

        void Update()
        {
            float now = Time.time;
            if (_frames != null && _frames.Length > 0)
            {
                // the circle draws itself during the warning, then loops its last flames
                int n = _frames.Length;
                int i = now < _armAt ? Mathf.Clamp(Mathf.FloorToInt((now - _born) / Mathf.Max(0.05f, _armAt - _born) * (n / 2)), 0, n / 2 - 1)
                                     : n / 2 + Mathf.FloorToInt((now - _armAt) * 10f) % (n - n / 2);
                _sr.sprite = _frames[i];
            }
            float a = now < _armAt ? 0.45f : Mathf.Clamp01((_until - now) / 0.6f) * 0.95f;
            _sr.color = new Color(1f, 1f, 1f, a);
            if (now >= _until) { Destroy(gameObject); return; }
            if (now < _armAt || now < _next || GameManager.Paused) return;
            var p = PlayerController.Current;
            if (p == null || p.health.IsDead) return;
            Vector2 d = (Vector2)p.transform.position - (Vector2)transform.position;
            d.y *= 1.6f;                                                    // the circle is flat on the floor
            if (d.magnitude > _radius) return;
            _next = now + 0.5f;
            if (_kind != LichFx.Kind.Ember) Poison.Apply(p.health, 4f, _dmg);
            else Burning.Apply(p.health, 2.5f, _dmg);
        }
    }
}
