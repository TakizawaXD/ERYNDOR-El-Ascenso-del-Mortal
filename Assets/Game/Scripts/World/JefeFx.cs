using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What each of the 27 bosses throws, raises, cuts and sheds: its own drawings (Resources/JefeFx, Tools/CharAnim/jefes27_fx.py).
    /// Every shot, mark and blow of a creature with a JefeLook goes through here, whoever ordered it (EnemySkill, LordBrain, BossBrain, EnemyController).</summary>
    public static class JefeFx
    {
        static readonly Dictionary<string, Sprite[]> _cache = new Dictionary<string, Sprite[]>();
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();

        /// <summary>A strip of square frames.</summary>
        public static Sprite[] Frames(string id, string what, float ppu, float pivotY = 0.5f)
        {
            string file = id + "_" + what; if (_cache.TryGetValue(file, out var f) && (f.Length == 0 || f[0] != null)) return f;
            var tex = Resources.Load<Texture2D>("JefeFx/" + file); if (tex == null) { Debug.LogWarning("[JefeFx] missing Resources/JefeFx/" + file); return _cache[file] = new Sprite[0]; }
            tex.filterMode = FilterMode.Point; int h = tex.height; f = new Sprite[tex.width / h];
            for (int i = 0; i < f.Length; i++) f[i] = Sprite.Create(tex, new Rect(i * h, 0, h, h), new Vector2(0.5f, pivotY), ppu, 0, SpriteMeshType.FullRect);
            return _cache[file] = f;
        }
        public static Sprite[] Bolt(string id) => Frames(id, "bolt", 32f);
        public static Sprite[] Eruption(string id) => Frames(id, "boom", 32f, 14f / 128f);
        public static Sprite[] Slash(string id) => Frames(id, "slash", 24f);

        public static JefeLook Of(Transform owner) => owner ? owner.GetComponent<JefeLook>() : null;

        /// <summary>Any shot of a boss wears its own projectile (called by Projectile.Fire).</summary>
        public static void Dress(Projectile p, Transform owner) { var l = Of(owner); if (l != null && p != null) p.gameObject.AddComponent<JefeShot>().id = l.id; }

        /// <summary>The eruption of a boss where one of its marks bursts. False if the owner is not one of them.</summary>
        public static bool Erupt(Transform owner, Vector2 at)
        {
            var l = Of(owner); if (l == null) return false; Rise(l.id, at); return true;
        }
        public static void Rise(string id, Vector2 at)
        {
            LichFx.Play(Eruption(id), at + Vector2.down * 0.15f, 13f, 60); var r = JefeDB.Get(id); if (r != null) { Shed(id, at + Vector2.up * 0.4f, 8, 3f); Motes.Ring(at, r.c, 10, 2.5f); }
        }

        public static void Cut(JefeLook l, Vector2 at, Vector2 dir, bool heavy)
        {
            var f = Slash(l.id); if (f.Length == 0) return;
            var go = new GameObject("JefeSlash"); go.transform.position = at; go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? 0 : dir.y > 0 ? 90 : -90);
            float k = heavy ? 1.25f : 1f; go.transform.localScale = new Vector3(dir.x < -0.1f ? -k : k, k, 1f);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[0]; sr.sortingOrder = 100; var an = go.AddComponent<SpriteAnim>(); an.frames = f; an.fps = heavy ? 15f : 19f; an.loop = false; an.destroyAtEnd = true;
            Shed(l.id, at, heavy ? 12 : 6, 4f);
        }

        // ------------------------------------------------------------ particles drawn with its own shape
        static Material Mat(string id)
        {
            if (_mats.TryGetValue(id, out var m) && m) return m; var tex = Resources.Load<Texture2D>("JefeFx/" + id + "_part"); if (tex) tex.filterMode = FilterMode.Point;
            return _mats[id] = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }
        public static ParticleSystem Cloud(string id, Transform parent)
        {
            var go = new GameObject("JefeParticles"); go.transform.SetParent(parent, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Shape; m.maxParticles = 90; m.startSpeed = 0f; m.startSize = 7f / 24f;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var ts = ps.textureSheetAnimation; ts.enabled = true; ts.numTilesX = 4; ts.numTilesY = 1; ts.animation = ParticleSystemAnimationType.WholeSheet; ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f); ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            var co = ps.colorOverLifetime; co.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) }); co.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mat(id); r.sortingOrder = 112; r.renderMode = ParticleSystemRenderMode.Billboard; r.alignment = ParticleSystemRenderSpace.World; return ps;
        }
        static readonly Dictionary<string, ParticleSystem> _loose = new Dictionary<string, ParticleSystem>();
        /// <summary>A handful of its particles thrown from a point.</summary>
        public static void Shed(string id, Vector2 at, int n, float speed)
        {
            n = Mathf.RoundToInt(n * GfxSettings.ParticleMul); if (n <= 0) return;
            if (!_loose.TryGetValue(id, out var ps) || !ps) _loose[id] = ps = Cloud(id, null);
            for (int i = 0; i < n; i++) { var v = Random.insideUnitCircle * speed; v.y = Mathf.Abs(v.y) * 0.9f + 0.4f; One(ps, at + Random.insideUnitCircle * 0.3f, v, Random.Range(0.4f, 0.8f)); }
        }
        public static void One(ParticleSystem ps, Vector2 at, Vector2 v, float life) => ps.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startLifetime = life, startColor = Color.white }, 1);
    }

    /// <summary>The projectile of a boss: dressed one instant later than it is fired, so whoever paints it afterwards does not win.</summary>
    public class JefeShot : MonoBehaviour
    {
        public string id; SpriteRenderer _sr; float _next;
        void Start()
        {
            var f = JefeFx.Bolt(id); _sr = GetComponentInChildren<SpriteRenderer>(); var row = JefeDB.Get(id); if (f.Length == 0 || !_sr) { enabled = false; return; }
            foreach (var t in GetComponentsInChildren<MoteTrail>()) Destroy(t);
            _sr.sprite = f[0]; _sr.color = Color.white; var an = _sr.GetComponent<SpriteAnim>() ?? GetComponentInChildren<SpriteAnim>(); if (an == null) an = _sr.gameObject.AddComponent<SpriteAnim>(); an.frames = f; an.fps = 12f; an.loop = true; an.destroyAtEnd = false;
            var v = GetComponent<Projectile>().Velocity; if (v.sqrMagnitude > 0.01f) { transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); _sr.flipY = v.x < -0.1f; }
            if (row != null) LightGlow.Attach(transform, Vector2.zero, 1.3f, row.c, 0.6f, true);
        }
        void Update() { if (Time.time < _next || GameManager.Paused) return; _next = Time.time + 0.12f; JefeFx.Shed(id, transform.position, 1, 0.5f); }
        void OnDestroy() { if (gameObject.scene.isLoaded && !GameManager.Transitioning) JefeFx.Shed(id, transform.position, 9, 3.2f); }
    }
}
