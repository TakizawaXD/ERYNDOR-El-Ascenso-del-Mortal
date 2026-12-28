using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Open-world performance (2026-11-30). The one big map holds ~2,700 placed creatures and items (600 animals,
    /// 1,500 enemies, 300 potions and arrow bundles). Even "asleep", each one still ran its Update and FixedUpdate every
    /// frame. Far from the hero their script is now switched off completely, so Unity does not call it at all; a few
    /// hundred per frame are re-checked, so the whole list is covered several times a second, and they wake well before
    /// they come into view.
    /// Enemies are only switched off once they have put themselves to sleep (their own AI decides that, as before).</summary>
    public class CreatureSleep : MonoBehaviour
    {
        const int PerFrame = 400;                 // at most this many entries re-checked each frame
        const float Cycle = 0.22f;                // seconds to go through every entry once
        const float AnimalSleep = 24f, AnimalWake = 21f;
        const float PickupSleep = 22f, PickupWake = 19f;
        const float EnemyMargin = 5f;             // beyond the enemy's own sleep range (EnemyController.ActiveRange)

        static CreatureSleep _i;
        static readonly List<Behaviour> All = new List<Behaviour>();
        static readonly HashSet<Behaviour> Slept = new HashSet<Behaviour>();
        int _cursor;
        Vector2 _lastHero;

        public static void Add(Behaviour b)
        {
            if (b == null || !Application.isPlaying) return;
            if (_i == null)
            {
                var go = new GameObject("CreatureSleep");
                DontDestroyOnLoad(go);                    // survives map changes; dead entries are pruned as it goes
                _i = go.AddComponent<CreatureSleep>();
            }
            All.Add(b);
        }

        /// <summary>Wakes one right now (an enemy called to arms from afar).</summary>
        public static void Wake(Behaviour b)
        {
            if (b != null && Slept.Contains(b)) WakeUp(b);
        }

        void OnDestroy()
        {
            if (_i != this) return;
            _i = null; All.Clear(); Slept.Clear(); Resting.Clear(); Still.Clear();
        }

        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || All.Count == 0) return;
            Vector2 hero = p.transform.position;
            // a teleport (door, gate, fast travel): check everything at once so nothing is left frozen in view
            // the whole list every ~0.22 s whatever the frame rate (at 120 fps each frame checks half as many as at 60)
            int budget = (hero - _lastHero).sqrMagnitude > 100f ? All.Count
                       : Mathf.Min(All.Count, Mathf.Clamp(Mathf.CeilToInt(All.Count * Time.unscaledDeltaTime / Cycle), 40, PerFrame));
            _lastHero = hero;
            for (int n = 0; n < budget; n++)
            {
                if (_cursor >= All.Count) _cursor = 0;
                var b = All[_cursor];
                if (b == null) { Slept.Remove(b); if (!ReferenceEquals(b, null)) { Resting.Remove(b); Still.Remove(b); } All.RemoveAt(_cursor); continue; }
                _cursor++;
                if (!b.gameObject.activeInHierarchy) continue;          // dead / waiting to respawn / night: not ours
                float d = Vector2.Distance(hero, b.transform.position);
                bool ours = Slept.Contains(b);
                switch (b)
                {
                    case EnemyController e:
                        float range = EnemyController.ActiveRange * Mathf.Max(1f, e.Scale);
                        if (!ours && b.enabled && e.Dormant && d > range + EnemyMargin) Sleep(b);
                        else if (ours && d < range + EnemyMargin - 2f) WakeUp(b);
                        break;
                    case Animal a:
                        if (!ours && b.enabled && a.CanSleep && d > AnimalSleep) { a.Freeze(); Sleep(b); }
                        else if (ours && d < AnimalWake) WakeUp(b);
                        break;
                    case Pickup k:
                        if (!ours && b.enabled && k.Settled && d > PickupSleep) Sleep(b);
                        else if (ours && d < PickupWake) WakeUp(b);
                        break;
                }
            }
        }

        static void Sleep(Behaviour b) { b.enabled = false; Slept.Add(b); if (b is Pickup) return; Companions(b); if (b.TryGetComponent<Rigidbody2D>(out var rb) && rb.simulated) { rb.simulated = false; Still[b] = rb; } }
        static void WakeUp(Behaviour b)
        {
            Slept.Remove(b); b.enabled = true; if (Still.TryGetValue(b, out var rb)) { Still.Remove(b); if (rb) rb.simulated = true; }
            if (!Resting.TryGetValue(b, out var l)) return; Resting.Remove(b); foreach (var c in l) if (c != null) c.enabled = true;
        }

        // the rest of a sleeping enemy (2026-12-25): its aura, its lights, its ability and its hitbox kept running all over the map
        static readonly Dictionary<Behaviour, List<Behaviour>> Resting = new Dictionary<Behaviour, List<Behaviour>>();
        /// <summary>Bodies out of the physics while their owner sleeps (2026-12-26): two thousand of them were sorted and moved every step.</summary>
        static readonly Dictionary<Behaviour, Rigidbody2D> Still = new Dictionary<Behaviour, Rigidbody2D>();
        static readonly List<Behaviour> Found = new List<Behaviour>();
        static void Companions(Behaviour b)
        {
            b.GetComponentsInChildren(false, Found); List<Behaviour> l = null;
            foreach (var c in Found)
            {
                if (c == null || c == b || !c.enabled || !(c is EnemyAura || c is LightGlow || c is EnemySkill || c is HellBrain || c is WeaponHitboxController || c is EnemyBody || c is Posture || c is SkeletonRevive || c is FarmAnimal)) continue;
                c.enabled = false; (l ??= new List<Behaviour>()).Add(c); if (c is LightGlow && c.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
            }
            if (l != null) Resting[b] = l;
        }
    }
}
