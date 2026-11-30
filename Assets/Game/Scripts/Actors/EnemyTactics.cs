using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Group tactics for the enemies (2026-11-28). Before this every enemy simply walked at the player and they all
    /// swung at once, like a crowd of zombies. Now:
    ///  * attack tokens: only a few melee enemies may engage at the same time (2-4, more as the threat grows, one more when
    ///    the player is badly hurt); the rest wait on a ring around the player, spread evenly and starting from the player's
    ///    BACK, feinting and dodging, and take turns. A token is handed back after each blow so the next one steps in.
    ///  * opportunists: a waiting enemy behind the player may cut in while the player is busy swinging at someone else.
    ///  * ranged enemies (spitters, casters, bombers) spread out on a wider ring so they shoot from different sides.
    /// Morale (leaders falling) and retreats when hurt live in EnemyController.</summary>
    public static class EnemyTactics
    {
        static readonly List<EnemyController> _holders = new List<EnemyController>();
        static readonly List<EnemyController> _ring = new List<EnemyController>();
        static int _ringFrame = -1;
        static float _backAngle, _backFrame = -1;

        /// <summary>How many enemies may fight the player in melee at once.</summary>
        public static int MaxAttackers
        {
            get
            {
                int m = 2 + (GameManager.State != null ? GameManager.State.Threat / 4 : 0);
                var p = PlayerController.Current;
                if (p != null && p.health.hp <= p.health.maxHP * 0.35f) m++;     // they smell blood
                return m;
            }
        }

        /// <summary>Enemies holding an attack token right now (tests, debugging).</summary>
        public static int Holders { get { Clean(); return _holders.Count; } }

        static void Clean() => _holders.RemoveAll(h => h == null || !h.isActiveAndEnabled || h.health.IsDead || h.Asleep || !h.Engaged || h.ally);

        /// <summary>Asks for a turn to attack. force: an opportunist may go one over the limit.</summary>
        public static bool Request(EnemyController e, bool force)
        {
            Clean();
            if (_holders.Contains(e)) return true;
            int max = MaxAttackers;
            if (_holders.Count < max || (force && _holders.Count < max + 1)) { _holders.Add(e); return true; }
            return false;
        }

        public static void Release(EnemyController e) => _holders.Remove(e);

        /// <summary>A point on the ring around the target for this enemy: slots spread evenly, the middle one behind the target.</summary>
        public static Vector2 RingPoint(EnemyController e, Actor target, float radius)
        {
            if (_ringFrame != Time.frameCount)
            {
                _ringFrame = Time.frameCount;
                _ring.Clear();
                foreach (var a in EnemyController.Active)
                    if (a != null && a.InRing && a.Engaged && !a.ally && !a.Asleep && !a.health.IsDead) _ring.Add(a);
                _ring.Sort((x, y) => x.TacticId.CompareTo(y.TacticId));
            }
            // the player's back, smoothed so the ring turns slowly when they turn around
            Vector2 back = target is PlayerController pc && pc.facing.sqrMagnitude > 0.01f ? -pc.facing : Vector2.down;
            float want = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            if (_backFrame < 0) _backAngle = want;
            else if (_backFrame != Time.frameCount) _backAngle = Mathf.LerpAngle(_backAngle, want, Time.deltaTime * 1.2f);
            _backFrame = Time.frameCount;

            int n = Mathf.Max(1, _ring.Count), i = Mathf.Max(0, _ring.IndexOf(e));
            float spread = Mathf.Min(360f / n, 70f);
            float ang = _backAngle + (i - (n - 1) / 2f) * spread + Mathf.Sin(Time.time * 0.5f + i * 1.7f) * 10f;
            return target.Body + (Vector2)(Quaternion.Euler(0, 0, ang) * Vector2.right) * radius;
        }
    }
}
