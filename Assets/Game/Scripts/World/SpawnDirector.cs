using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Living world: spawns each region's own enemies around the player, different by day and by night.
    /// The more you kill the higher the threat level (PlayerState.Threat 1..10): more enemies at once, faster spawns,
    /// tougher stats and more "PODEROSO" elites; at night a "CAMPEÓN" can appear. Map residents of the day go to sleep at night.</summary>
    public class SpawnDirector : MonoBehaviour
    {
        public static SpawnDirector Current { get; private set; }
        public static bool Enabled = true;      // tests switch it off for deterministic fights

        /// <summary>region id -> (day types, night types). Type ids are prefab names (GameAssets.enemyPrefabs).</summary>
        public static readonly Dictionary<char, (string[] day, string[] night)> Table = new Dictionary<char, (string[], string[])>
        {
            // each biome its own creatures (2026-11-21, one big map); the night brings wraiths and fallen knights everywhere
            { 'a', (new[] { "Orc", "GoblinAxe", "GoblinRider", "SlimeGreen" },               new[] { "Skeleton", "KnightFallen", "Werewolf" }) },        // Valles de Valtherion
            { 'b', (new[] { "Werewolf", "WolfWarrior", "GoblinShaman", "GoblinAxe" },         new[] { "Werewolf", "Skeleton", "WolfWarrior" }) },         // Bosque Eterno
            { 'c', (new[] { "Skeleton", "SkeletonSpear", "EyeWatcher" },                      new[] { "Skeleton", "Reaper" }) },              // Aurelith
            { 'd', (new[] { "BloodMonster", "Tentacle", "Maw", "BloodToxic" },                new[] { "BloodMonster", "Skeleton", "ScytheCultist", "Bat" }) }, // Noxheim
            { 'V', (new[] { "BloodToxic", "SlimeGreen", "Tentacle", "Maw" },                  new[] { "BloodToxic", "SlimeGreen", "Skeleton", "Bat" }) },      // Pantano Venenoso
            { 'W', (new[] { "BloodToxic", "SlimeGreen", "Bat" },                              new[] { "BloodToxic", "SlimeGreen", "Bat" }) },                 // Ciénaga Hundida
            { 'e', (new[] { "OrcFrost", "WolfWarrior", "Minotaur" },              new[] { "OrcFrost", "Skeleton", "Werewolf" }) },            // Valgrimm
            { 'f', (new[] { "OrcDesert", "Minotaur", "DarkSpearman", "FireSlug" }, new[] { "FlameSkull", "Skeleton" }) },             // Desierto
            { 'g', (new[] { "FlameSkull", "LavaGolem", "FireSlug", "WolfWarrior" }, new[] { "FlameSkull", "WolfWarrior", "KnightFallen" }) },     // Drakmor
            { 'h', (new[] { "KnightFallen", "OrcBerserker", "EyeWatcher", "ScytheCultist", "DarkSpearman" },  new[] { "KnightFallen", "Skeleton", "Bat" }) },  // Torre Prohibida
            { 'i', (new string[0],                                                            new[] { "KnightFallen", "Skeleton" }) },                    // Reino (safe by day)
            { 'j', (new[] { "OrcCorsair", "GoblinViking", "GoblinShaman" },                    new[] { "OrcCorsair", "Skeleton", "SkeletonAxe" }) },       // Ruinas Eternas
            // the Southern Lands (2026-12-07)
            { 'P', (new[] { "GoblinRider", "GoblinAxe", "Orc", "WolfWarrior" },                new[] { "Werewolf", "Skeleton", "KnightFallen" }) },          // Llanuras Doradas
            { 'Y', (new[] { "GoblinShaman", "WolfWarrior", "Tentacle", "SlimeGreen" },         new[] { "Werewolf", "Bat", "Maw" }) },                        // Selva de Ytzal
            { 'M', (new[] { "SlimeGreen", "Maw", "EyeWatcher", "BloodToxic" },                  new[] { "WispWraith", "Bat", "Tentacle" }) },                 // Bosque de los Hongos
            { 'R', (new[] { "OrcDesert", "OrcBerserker", "FireSlug", "DarkSpearman" },          new[] { "FlameSkull", "Skeleton", "OrcBerserker" }) },       // Cañones Rojos
            { 'T', (new[] { "OrcFrost", "WolfWarrior", "Minotaur" },                            new[] { "SkeletonWarrior", "Reaper", "OrcFrost" }) },         // Tierras Altas de Brumagris
            { 'S', (new[] { "OrcCorsair", "GoblinViking", "SlimeGreen" },                       new[] { "OrcCorsair", "SkeletonAxe", "Tentacle" }) },          // Costa de Coral
            { '5', (new[] { "OrcFrost", "GoblinViking", "WolfWarrior" },                        new[] { "OrcFrost", "Werewolf", "SkeletonWarrior" }) },       // Fiordos de Escarcha
            { '6', (new[] { "OrcFrost", "Minotaur" },                                           new[] { "OrcFrost", "Reaper", "WispWraith" }) },               // Glaciar
            { '7', (new[] { "Skeleton", "SkeletonSpear", "EyeWatcher" },                        new[] { "SkeletonWarrior", "WispWraith" }) },                  // Bosque Petrificado
            { '8', (new[] { "OrcDesert", "DarkSpearman", "Minotaur" },                          new[] { "Skeleton", "FlameSkull" }) },                         // Salinas Blancas
            { '9', (new[] { "GoblinAxe", "GoblinShaman", "WolfWarrior" },                       new[] { "Werewolf", "Skeleton" }) },                           // Valle de los Cerezos
            { '0', (new[] { "WolfWarrior", "GoblinRider", "Orc" },                              new[] { "Werewolf", "Bat", "Skeleton" }) },                    // Bosque Otoñal
            { '!', (new[] { "Skeleton", "SkeletonAxe", "ScytheCultist" },                       new[] { "Reaper", "WispWraith", "KnightFallen", "Bat" }) },    // Páramo Embrujado
            { '$', (new[] { "BloodMonster", "ScytheCultist", "EyeWatcher" },                    new[] { "BloodMonster", "Reaper", "Maw" }) },                  // Tierra Corrupta
            { '%', (new[] { "SlimeGreen", "GoblinShaman" },                                     new[] { "WispWraith", "Bat" }) },                              // Claro Feérico
            { '&', (new[] { "SlimeGreenCris", "EyeWatcherCris", "MinotaurCris", "GoblinAxeCris", "WolfWarriorCris", "GoblinShamanCris" }, new[] { "SkeletonWarriorCris", "OrcBerserkerCris", "EyeWatcherCris", "WispWraith" }) },   // Llanuras de Cristal (CaveForms.Crystal)
            { '@', (new[] { "KnightFallen", "SkeletonSpear", "EyeWatcher" },                    new[] { "KnightFallen", "Reaper" }) },                         // Ruinas Celestes
            { '+', (new[] { "Tentacle", "SlimeGreen", "OrcCorsair", "BloodToxic" },             new[] { "Maw", "Tentacle", "Bat" }) },                         // Manglar Hundido
            { '^', (new[] { "GoblinViking", "SlimeGreen", "Orc" },                              new[] { "Tentacle", "Skeleton" }) },                           // Delta de las Crecidas
            { '*', (new[] { "GoblinRider", "Minotaur", "OrcDesert", "WolfWarrior" },            new[] { "Werewolf", "Skeleton" }) },                           // Sabana del Sol
            { '>', (new[] { "FireSlug", "LavaGolem", "FlameSkull", "DemonAxe" },                new[] { "FlameSkull", "DemonAxe", "LavaGolem" }) },            // Tierras Volcánicas
            { '<', (new[] { "OrcCorsair", "GoblinViking" },                                     new[] { "OrcCorsair", "SkeletonAxe" }) },                      // Archipiélago
            { ')', (new[] { "OrcDesert", "FireSlug", "DarkSpearman" },                          new[] { "FlameSkull", "Skeleton", "Minotaur" }) },             // Dunas del Oasis
            // the underground: the same creatures day and night
            { 'k', (new[] { "Skeleton", "SkeletonWarrior" },                                  new[] { "Skeleton", "SkeletonWarrior" }) },
            { 'l', (new[] { "Skeleton", "SkeletonSpear", "Bat" },                             new[] { "Skeleton", "SkeletonSpear", "Bat" }) },
            { 'm', (new[] { "SkeletonWarrior", "Reaper" },                                    new[] { "SkeletonWarrior", "Reaper" }) },
            { 'n', (new[] { "ScytheCultist", "Skeleton" },                                    new[] { "ScytheCultist", "Skeleton" }) },
            { 'q', (new[] { "Orc", "GoblinAxe", "OrcBerserker" },                             new[] { "Orc", "GoblinAxe", "OrcBerserker" }) },
            { 'r', (new[] { "OrcFrost", "SkeletonWarrior" },                                  new[] { "OrcFrost", "SkeletonWarrior" }) },
            { 's', (new[] { "Skeleton", "SkeletonAxe", "Reaper" },                            new[] { "Skeleton", "SkeletonAxe", "Reaper" }) },
            { 't', (new[] { "BloodMonster", "BloodToxic", "Bat" },                            new[] { "BloodMonster", "BloodToxic", "Bat" }) },
            { 'u', (new[] { "Werewolf", "WolfWarrior" }, new[] { "Werewolf", "WolfWarrior" }) },          // Guarida de los Lobos
            { 'v', (new[] { "GoblinAxe", "Bat" }, new[] { "GoblinAxe", "Bat" }) },                       // Minas Abandonadas
            { 'w', (new[] { "SlimeGreen", "EyeWatcher" }, new[] { "SlimeGreen", "EyeWatcher" }) },       // Gruta del Lago
            { 'x', (new[] { "Skeleton", "SkeletonSpear" }, new[] { "Skeleton", "SkeletonSpear" }) },     // Cripta Real
            { 'y', (new[] { "OrcFrost", "WolfWarrior" }, new[] { "OrcFrost", "WolfWarrior" }) },         // Caverna de Hielo
            { 'z', (new[] { "Skeleton", "SkeletonAxe" }, new[] { "Skeleton", "SkeletonAxe" }) },         // Tumbas bajo la Arena
            { 'A', (new[] { "FireSlug", "FlameSkull" }, new[] { "FireSlug", "FlameSkull" }) },           // Grieta de Magma
            { 'B', (new[] { "OrcCorsair", "GoblinViking" }, new[] { "OrcCorsair", "GoblinViking" }) },   // Cueva de los Corsarios
        };
        static SpawnDirector() { BeastDB.Settle(Table); }
        public static readonly HashSet<string> NightOnly = new HashSet<string> { "KnightFallen" };

        const float MinDist = 11f, MaxDist = 15f, DespawnDist = 28f;
        readonly List<EnemyController> _spawned = new List<EnemyController>();
        readonly List<EnemyController> _sleepingResidents = new List<EnemyController>();
        float _next;
        bool _championTonight;

        public int SpawnedCount { get { _spawned.RemoveAll(e => e == null); return _spawned.Count; } }
        // a quieter outside (2026-12-07): about half the roaming enemies of before, coming more slowly
        public static int Cap(int threat, bool night) => 1 + threat / 2 + (night ? 1 : 0);
        public static float Interval(int threat, bool night) => Mathf.Max(5f, 13f - threat * 0.5f - (night ? 2f : 0f));
        /// <summary>The share of the surface's map residents that stay (the rest are thinned out for good).</summary>
        public const float ResidentKeep = 0.6f;
        public static float EliteChance(int threat) => 0.04f + 0.015f * threat;

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; DayNight.PhaseChanged -= OnPhase; }
        void Start() { DayNight.PhaseChanged += OnPhase; OnPhase(DayNight.IsNight); _next = Time.time + 6f; StartCoroutine(Thin()); }

        /// <summary>Fewer creatures outside: a fixed share of the surface's residents (the same ones every time, chosen by
        /// where they stand) leave the map. Bosses, guardians and everything underground stay.</summary>
        System.Collections.IEnumerator Thin()
        {
            yield return null;
            var wi = WorldInfo.Current;
            if (wi == null || !wi.IsWorld) yield break;
            foreach (var e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.spawned || e.isBoss || e.ally || !string.IsNullOrEmpty(e.bossFlag)) continue;
                if (e.GetComponent<CaveBoss>() != null || wi.Underground(e.Home)) continue;
                int hx = Mathf.RoundToInt(e.Home.x * 7.31f), hy = Mathf.RoundToInt(e.Home.y * 3.17f);
                uint h = (uint)(hx * 73856093 ^ hy * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                if ((h % 1000) / 1000f >= ResidentKeep) Destroy(e.gameObject);
            }
        }

        void Update()
        {
            if (!Enabled || GameManager.Paused || GameManager.Ended || Interior.Current != null) return;
            var p = PlayerController.Current; var wi = WorldInfo.Current;
            if (p == null || wi == null || p.health.IsDead) return;
            // despawn far stragglers
            for (int i = _spawned.Count - 1; i >= 0; i--)
            {
                var e = _spawned[i];
                if (e == null) { _spawned.RemoveAt(i); continue; }
                if (!e.health.IsDead && !e.Engaged && Vector2.Distance(e.transform.position, p.transform.position) > DespawnDist)
                { Destroy(e.gameObject); _spawned.RemoveAt(i); }
            }
            // no roaming spawns underground (caves, dungeons) or in Hell: what lives there was placed there
            if (wi.Underground(p.transform.position)) return;
            if (LiveCoop.OtherSpawns) return;                  // co-op: a friend near already brings them
            if (Time.time < _next) return;
            var s = GameManager.State;
            bool night = DayNight.IsNight;
            _next = Time.time + Interval(s.Threat, night) * WorldEvents.SpawnTime * Random.Range(0.8f, 1.2f);
            if (SpawnedCount >= Cap(s.Threat, night) + WorldEvents.ExtraFoes(night)) return;
            TrySpawn(p, wi, s.Threat, night);
        }

        /// <summary>One spawn attempt near the player. Returns the enemy or null (no valid spot / peaceful region).</summary>
        public EnemyController TrySpawn(PlayerController p, WorldInfo wi, int threat, bool night, EnemyRank? force = null)
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 pos = (Vector2)p.transform.position + Random.insideUnitCircle.normalized * Random.Range(MinDist, MaxDist);
                char region = wi.RegionAt(pos);
                if (!Table.TryGetValue(region, out var t)) continue;
                var list = night ? t.night : t.day;
                if (wi.TownAt(pos) != null || wi.CaveAt(pos) != wi.CaveAt(p.transform.position)) continue;   // never in a town, never through rock
                if (list.Length == 0 || !wi.Walkable(pos) || RealmLand.Suburb(pos) || Physics2D.OverlapCircle(pos + Vector2.up * 0.25f, 0.45f) != null) continue;
                string type = list[Random.Range(0, list.Length)];
                var prefab = GameAssets.I ? GameAssets.I.EnemyPrefab(CaveForms.At(type, pos)) : null;
                if (prefab == null) continue;
                var go = Instantiate(prefab, pos, Quaternion.identity, transform);
                var e = go.GetComponent<EnemyController>();
                e.spawned = true;
                var rank = force ?? EnemyRank.Normal;
                if (force == null)
                {
                    if (night && !_championTonight && threat >= 3 && Random.value < 0.06f) { rank = EnemyRank.Champion; _championTonight = true; }
                    else if (Random.value < EliteChance(threat) + WorldEvents.EliteExtra) rank = EnemyRank.Elite;
                }
                e.Setup(rank, threat, night);
                if (force == null) { Farming.MaybeGolden(e); if (rank == EnemyRank.Normal) Mutation.Maybe(e, region, false); }
                _spawned.Add(e);
                if (rank == EnemyRank.Champion) UIRoot.Toast("UN CAMPEÓN ACECHA EN LA OSCURIDAD...", 3f);
                return e;
            }
            return null;
        }

        /// <summary>Every creature of a land, by day and by night (Dens).</summary>
        public static List<string> KindsOf(char region) { if (!Table.TryGetValue(region, out var t)) return null; var l = new List<string>(); foreach (var a in new[] { t.day, t.night }) if (a != null) foreach (var k in a) if (!l.Contains(k)) l.Add(k); return l; }

        /// <summary>One of its kind that was near enough to hear (BeastMind).</summary>
        public void Answer(EnemyController e)
        {
            var wi = WorldInfo.Current; var prefab = GameAssets.I ? GameAssets.I.EnemyPrefab(e.typeId) : null; if (prefab == null || wi == null) return;
            for (int i = 0; i < 12; i++)
            {
                Vector2 at = (Vector2)e.transform.position + Random.insideUnitCircle.normalized * 9f; if (!wi.Walkable(at) || wi.TownAt(at) != null || wi.CaveAt(at) != wi.CaveAt(e.transform.position) || Physics2D.OverlapCircle(at, 0.5f) != null) continue;
                var n = Instantiate(prefab, at, Quaternion.identity, transform).GetComponent<EnemyController>(); n.spawned = true; n.Setup(EnemyRank.Normal, GameManager.State.Threat, DayNight.IsNight); _spawned.Add(n); n.Alert(); var m = n.GetComponent<BeastMind>(); if (m) m.Called(); return;
            }
        }

        void OnPhase(bool night)
        {
            if (!night) _championTonight = false;
            var p = PlayerController.Current;
            Vector2 pp = p ? (Vector2)p.transform.position : new Vector2(-999, -999);
            // the sun burns the night creatures; the night ones fade away when far
            for (int i = _spawned.Count - 1; i >= 0; i--)
            {
                var e = _spawned[i];
                if (e == null) { _spawned.RemoveAt(i); continue; }
                bool nightType = NightOnly.Contains(e.typeId);
                if (!night && nightType) { e.Burn(); _spawned.RemoveAt(i); }
                else if (night != nightType && Vector2.Distance(e.transform.position, pp) > 14f) { Destroy(e.gameObject); _spawned.RemoveAt(i); }
            }
            // map residents: day creatures sleep at night (only out of sight)
            if (night)
            {
                foreach (var e in EnemyController.Active.ToArray())
                    if (!e.spawned && !e.isBoss && e.activeAt == ActiveTime.Day && !e.Engaged && Vector2.Distance(e.transform.position, pp) > 14f)
                    { e.gameObject.SetActive(false); _sleepingResidents.Add(e); }
            }
            else
            {
                foreach (var e in _sleepingResidents) if (e != null && !e.health.IsDead) e.gameObject.SetActive(true);
                _sleepingResidents.Clear();
            }
        }
    }
}
