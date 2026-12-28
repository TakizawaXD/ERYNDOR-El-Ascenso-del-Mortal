using UnityEngine;

namespace WoodsGame
{
    /// <summary>Pixel particles (2026-12-25): two shared particle systems for the whole game, one that glows (fire, souls,
    /// magic) and one that does not (blood, slime, dust, ice). Nothing is created per enemy: everybody emits from these.
    /// Obeys Options > Graphics > Particles.</summary>
    public class Motes : MonoBehaviour
    {
        static ParticleSystem _glow, _flat;

        static ParticleSystem Make(string name, Material mat)
        {
            var go = new GameObject(name); go.AddComponent<Motes>();
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 500; m.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            // shrinks in steps, like pixels going out
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.9f), new Keyframe(1f, 0.25f)));
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.06f; lim.limit = 0.6f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = 118; r.renderMode = ParticleSystemRenderMode.Billboard; r.alignment = ParticleSystemRenderSpace.World;
            return ps;
        }

        static ParticleSystem Glow
        {
            get
            {
                if (_glow == null)
                {
                    var a = GameAssets.I; if (a == null || a.matAdditive == null) return Flat;
                    _glow = Make("MotesGlow", new Material(a.matAdditive) { mainTexture = Texture2D.whiteTexture });
                }
                return _glow;
            }
        }

        static ParticleSystem Flat
        {
            get
            {
                if (_flat == null) _flat = Make("MotesFlat", new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture });
                return _flat;
            }
        }

        public static int Alive => (_glow ? _glow.particleCount : 0) + (_flat ? _flat.particleCount : 0);

        /// <summary>One particle. size in pixels of the game.</summary>
        public static void One(Vector2 at, Vector2 vel, Color c, float life, float size = 1f, bool glow = true)
        {
            var ps = glow ? Glow : Flat; if (ps == null) return;
            var e = new ParticleSystem.EmitParams { position = at, velocity = vel, startColor = c, startLifetime = life, startSize = size / 16f };
            ps.Emit(e, 1);
        }

        static int Count(int n) => Mathf.RoundToInt(n * GfxSettings.ParticleMul);

        /// <summary>A splash in every direction (lift: how much it goes up).</summary>
        public static void Burst(Vector2 at, Color c, int n, float speed = 2.5f, bool glow = true, float lift = 0.8f, float spread = 0.2f)
        {
            n = Count(n);
            for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitCircle * speed; v.y = v.y * 0.7f + lift * Random.value;
                One(at + Random.insideUnitCircle * spread, v, Shade(c), Random.Range(0.3f, 0.75f), Random.value < 0.3f ? 2f : 1f, glow);
            }
        }

        /// <summary>A fan thrown toward a side: the trail of a blow.</summary>
        public static void Fan(Vector2 at, Vector2 dir, Color c, int n, float speed = 4f, float arc = 70f, bool glow = true)
        {
            n = Count(n); if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
            for (int i = 0; i < n; i++)
                One(at + Random.insideUnitCircle * 0.15f, (Vector2)(Quaternion.Euler(0, 0, Random.Range(-arc, arc) * 0.5f) * dir.normalized) * speed * Random.Range(0.4f, 1f),
                    Shade(c), Random.Range(0.2f, 0.5f), Random.value < 0.35f ? 2f : 1f, glow);
        }

        /// <summary>Gathers toward a point: something is about to happen there.</summary>
        public static void Gather(Vector2 to, Color c, int n, float radius = 1.1f, float life = 0.4f)
        {
            n = Count(n);
            for (int i = 0; i < n; i++) { var o = Random.insideUnitCircle.normalized * radius * Random.Range(0.6f, 1f); One(to + o, -o / life, Shade(c), life, 1f, true); }
        }

        /// <summary>A ring on the ground.</summary>
        public static void Ring(Vector2 at, Color c, int n, float speed, bool glow = true)
        {
            n = Count(n);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f);
                One(at + d * 0.2f, d * speed, Shade(c), 0.45f, 2f, glow);
            }
        }

        static Color Shade(Color c)
        {
            float k = Random.Range(0.75f, 1.2f);
            return new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k), c.a);
        }
    }
}
