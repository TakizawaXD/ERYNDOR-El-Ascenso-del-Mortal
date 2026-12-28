using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Your soul (2026-12-05). When you fall, the coins you carried stay with your soul where you fell (since
    /// 2026-12-07 only the coins: the bag stays with you); you wake up at the last camp with empty pockets. Go back and beat your soul to get it
    /// all back: it is you, with your class, your life and your damage, but quicker, bolder and smarter (it blocks,
    /// sidesteps and counters; an archer's soul keeps its distance and shoots, a mage's teleports and casts).
    /// Fall again before beating it and that soul, with what it kept, is gone for good: a new one takes its place.
    /// What is in the camp storage and what you have equipped is never lost. The Mercenario never loses a coin.</summary>
    public static class HeroSoul
    {
        public const string TypeId = "HeroSoul";
        static readonly Color Ghost = new Color(0.6f, 0.85f, 1f, 0.82f);

        public static EnemyController Current { get; private set; }

        /// <summary>What happened to the previous soul in the last fall (for the game-over screen).</summary>
        public static bool LostPrevious { get; private set; }

        /// <summary>The hero fell at <paramref name="at"/> on <paramref name="map"/>: the soul takes what was carried.</summary>
        public static void Leave(PlayerState s, string map, Vector2 at)
        {
            LostPrevious = false;
            if (s == null) return;
            int coins = s.classId == "merc" ? 0 : s.coins;               // CODICIA: the Mercenario never loses a coin
            var bag = new List<ItemStack>();                              // only the coins (2026-12-07): your bag stays with you
            if (coins <= 0) return;                                       // nothing to keep: an older soul stays where it is
            LostPrevious = s.soul != null && s.soul.Exists;
            s.soul = new LostSoul
            {
                map = map, x = at.x, y = at.y, coins = coins, bag = bag,
                when = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            s.coins -= coins;
            if (Current) UnityEngine.Object.Destroy(Current.gameObject);
            Current = null;
        }

        /// <summary>One line for the game-over screen.</summary>
        public static string Describe(PlayerState s)
        {
            if (s == null || s.soul == null || !s.soul.Exists) return "No llevabas monedas encima. Conservas tu mochila.";
            var parts = new List<string>();
            if (s.soul.coins > 0) parts.Add(s.soul.coins + " monedas");
            int n = s.soul.Things;
            if (n > 0) parts.Add(n == 1 ? "1 objeto" : n + " objetos");
            string what = parts.Count > 0 ? string.Join(" y ", parts) : "tus cosas";
            return $"Tu alma guarda {what} donde caíste: véncela para recuperarlas. Tu mochila sigue contigo." +
                   (LostPrevious ? " Tu alma anterior se perdió con lo que guardaba." : "");
        }

        // ------------------------------------------------------------------ the soul in the world
        /// <summary>Called when a map loads: if your soul waits here, it appears where you fell.</summary>
        public static void SpawnIfHere(string map)
        {
            Current = null;
            var s = GameManager.State;
            if (s == null || s.soul == null || !s.soul.Exists || s.soul.map != map) return;
            var a = GameAssets.I;
            if (a == null) return;
            var prefab = a.EnemyPrefab("KnightFallen") ?? a.EnemyPrefab("SkeletonWarrior") ?? a.EnemyPrefab("Orc");
            if (prefab == null) { Debug.LogWarning("[HeroSoul] no enemy prefab to build the soul from"); return; }

            // built inside an inactive holder so the hero's animations are in place before the enemy wakes up (Awake)
            var holder = new GameObject("SoulHolder");
            holder.SetActive(false);
            var go = UnityEngine.Object.Instantiate(prefab, new Vector3(s.soul.x, s.soul.y, 0), Quaternion.identity, holder.transform);
            go.name = "Alma del héroe";
            var e = go.GetComponent<EnemyController>();
            if (e == null) { UnityEngine.Object.Destroy(holder); return; }
            e.UseAnimations(a.ClassController(s.classId)); HeroSkin.Wear(go.GetComponentInChildren<SpriteRenderer>(true), s.Look);
            Configure(e, s);
            LightGlow.Attach(go.transform, new Vector2(0, 0.5f), 2.4f, new Color(0.5f, 0.8f, 1f), 0.85f, true);
            go.transform.SetParent(null, true);
            UnityEngine.Object.Destroy(holder);
            e.health.Init(e.maxHP);
            e.health.Died += () => Defeated(e);
            Current = e;
            UIRoot.Toast("TU ALMA TE ESPERA DONDE CAÍSTE", 3f);
        }

        static void Configure(EnemyController e, PlayerState s)
        {
            bool archer = s.classId == "ranger", caster = s.classId == "mage" || s.classId == "paladin";
            e.typeId = TypeId;
            e.displayName = "ALMA DE " + (s.DisplayName ?? "HÉROE").ToUpperInvariant();
            e.kind = caster ? EnemyKind.Demon : EnemyKind.Orc;
            e.rank = EnemyRank.Champion;                     // its life bar on top of the screen (no Setup: no extra scaling)
            e.isBoss = false; e.spawned = true; e.fixedStats = true; e.noLoot = true;
            e.activeAt = ActiveTime.Always;
            // the same hero...
            e.maxHP = Mathf.Max(6, s.maxHP);
            e.damage = Mathf.Max(1, s.SwordDamage);
            // ...but quicker, bolder and smarter
            e.ai = archer ? AIProfile.Kiter : caster ? AIProfile.Caster : AIProfile.Duelist;
            e.walkSpeed = 2.6f; e.chaseSpeed = 4.2f;
            e.aggroRange = 9f; e.attackRange = 1.15f;
            e.attackCooldown = 0.55f; e.heavyChance = 0.45f; e.knockbackResist = 0.6f;
            e.ranged = archer || caster;
            e.shootsArrows = archer;
            e.rangedMin = archer ? 3f : 2.4f; e.rangedMax = archer ? 8.5f : 7.5f; e.rangedCooldown = archer ? 1.3f : 1.8f;
            e.rangedDamage = Mathf.Max(1, archer ? s.ArrowDamage : s.SwordDamage - 1);
            e.xpReward = 0; e.coins = 0; e.potionChance = 0; e.arrowChance = 0;
            e.tint = Ghost;
        }

        static void Defeated(EnemyController e)
        {
            var s = GameManager.State;
            if (s == null || s.soul == null || !s.soul.Exists) return;
            var soul = s.soul;
            s.soul = new LostSoul();
            var p = PlayerController.Current;
            if (soul.coins > 0) s.coins += soul.coins;
            foreach (var b in soul.bag) Pickup.Grant(PickupKind.Material, b.id, b.n, p);
            if (p) { Fx.Spawn(FxKind.Summon, p.Body, 120, 10f); Fx.Spawn(FxKind.Sparkle, p.Body); }
            Fx.Spawn(FxKind.Sparkle, e.Body);
            Sfx.Play("summon");
            UIRoot.TitleCard("RECUPERAS TU ALMA", soul.bag.Count > 0 ? $"{soul.coins} MONEDAS Y TU MOCHILA VUELVEN A TI" : $"{soul.coins} MONEDAS VUELVEN A TI");
            if (Current == e) Current = null;
            SaveSystem.Save(s);
        }
    }
}
