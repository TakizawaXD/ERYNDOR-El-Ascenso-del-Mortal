using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What a thinking enemy knows of the fight (2026-12-25): where the hero is going, whether the guard is up, whether the hero is
    /// spent or busy, and which arrows are coming. Worked out once a frame at most and shared by all of them.</summary>
    public static class EnemyWits
    {
        static int _frame = -1; static Vector2 _last, _vel; static PlayerController _p; static float _at;
        /// <summary>The hero's own speed, smoothed: shots and leaps go to where he will be.</summary>
        public static Vector2 HeroVelocity { get { Look(); return _vel; } }
        static void Look()
        {
            if (_frame == Time.frameCount) return; _frame = Time.frameCount; var p = PlayerController.Current; if (p == null) { _p = null; _vel = Vector2.zero; return; }
            Vector2 at = p.transform.position; float dt = Time.time - _at; if (p != _p || dt > 0.5f || (at - _last).sqrMagnitude > 9f) _vel = Vector2.zero; else if (dt > 0.0001f) _vel = Vector2.Lerp(_vel, Vector2.ClampMagnitude((at - _last) / dt, 6f), Mathf.Clamp01(dt * 9f)); _p = p; _last = at; _at = Time.time;
        }
        /// <summary>From here, at that speed, where to aim so that it meets the target.</summary>
        public static Vector2 Lead(Vector2 from, Actor target, float speed)
        {
            Vector2 to = target.Body; if (!(target is PlayerController)) return (to - from).normalized; float t = Mathf.Min(0.75f, (to - from).magnitude / Mathf.Max(1f, speed)); return (to + HeroVelocity * t * 0.8f - from).normalized;
        }
        public static bool GuardUp(Actor p, Vector2 me) => p is PlayerController h && h.Blocking && Vector2.Dot(h.facing, (me - h.Body).normalized) > 0.25f;
        /// <summary>Out of breath, or swinging at somebody else: the moment to go in.</summary>
        public static bool OpenTo(Actor p, Vector2 me) => p is PlayerController h && (h.Stamina < h.MaxStamina * 0.15f || Time.time - PlayerController.LastSwing < 0.4f && Vector2.Dot(h.facing, (me - h.Body).normalized) < 0f);
        /// <summary>Nothing solid of the map between the two.</summary>
        public static bool Sees(Vector2 a, Vector2 b)
        {
            var w = WorldInfo.Current; if (w == null || !w.IsWorld) return true; Vector2 d = b - a; int n = Mathf.CeilToInt(d.magnitude / 0.6f); for (int i = 1; i < n; i++) if (!w.Walkable(a + d * (i / (float)n))) return false; return true;
        }
        /// <summary>A shot of the hero is about to hit this body: which way to step out of it.</summary>
        public static bool Incoming(Vector2 body, float radius, out Vector2 side)
        {
            side = default; foreach (var s in Projectile.Live)
            {
                if (s == null || s.team != Team.Player) continue; Vector2 v = s.Velocity, d = body - (Vector2)s.transform.position; float sp = v.magnitude; if (sp < 1f || d.sqrMagnitude > 16f) continue;
                v /= sp; float along = Vector2.Dot(d, v); if (along < 0.4f) continue; Vector2 off = d - v * along; if (off.magnitude > radius) continue; side = off.sqrMagnitude > 0.01f ? off.normalized : Vector2.Perpendicular(v); return true;
            }
            return false;
        }
    }
}
