using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Every cave has its own boss (2026-12-05). The eight exploration caves used to end in a "guardian" that was a
    /// plain enemy with a name; now he is a real boss of that cave: his own name, the boss bar, far more life, two fury
    /// phases (he calls his kin at 60 % and 25 % of his life and turns faster and meaner at half), and when he falls he
    /// leaves a rich body (a purse of coins, his cave's trophies, healing, two good pieces of equipment, one of them likely
    /// legendary) plus a treasure chest. Beaten once, he stays beaten (flag boss_C*).
    /// GameBuilder turns the guardian of each cave (ENEMY ... "GUARDIÁN DE &lt;cave&gt;") into its boss with <see cref="Setup"/>.</summary>
    public class CaveBoss : MonoBehaviour
    {
        public struct Def
        {
            public string flag, name, cave;
            public int hp, dmgAdd;
            public float scale;
            public Color glow;
            public string[] minions;
            public (string id, int n)[] trophies;
        }

        static (string id, int n)[] T(params (string, int)[] t) => t;

        /// <summary>cave title (as in merge_world.py EXPLORE) -> its boss</summary>
        public static readonly Dictionary<string, Def> Bosses = new Dictionary<string, Def>
        {
            ["GUARIDA DE LOS LOBOS"] = new Def { flag = "boss_C1", name = "FENRAK, EL ALFA DE LA GUARIDA", hp = 46, dmgAdd = 2, scale = 1f,
                glow = new Color(0.85f, 0.9f, 1f), minions = new[] { "WolfWarrior", "Werewolf" }, trophies = T(("piel_lobo", 4), ("colmillo", 3)) },
            ["MINAS ABANDONADAS"] = new Def { flag = "boss_C2", name = "GROMMASH, CAPATAZ DE LAS MINAS", hp = 50, dmgAdd = 2, scale = 1f,
                glow = new Color(1f, 0.45f, 0.2f), minions = new[] { "GoblinAxe", "GoblinShaman" }, trophies = T(("hierro", 6), ("plata", 3), ("oreja_goblin", 3)) },
            ["GRUTA DEL LAGO SAGRADO"] = new Def { flag = "boss_C3", name = "EL CENTINELA DEL LAGO", hp = 55, dmgAdd = 2, scale = 1f,
                glow = new Color(0.4f, 1f, 0.9f), minions = new[] { "SlimeGreen", "EyeWatcher" }, trophies = T(("ectoplasma", 3), ("cristal", 3), ("limo", 4)) },
            ["CRIPTA REAL DE VALTHERION"] = new Def { flag = "boss_C4", name = "EL SENESCAL CAÍDO DE VALTHERION", hp = 58, dmgAdd = 3, scale = 1f,
                glow = new Color(0.45f, 1f, 0.95f), minions = new[] { "Skeleton", "SkeletonAxe" }, trophies = T(("filacteria", 2), ("hueso", 5), ("plata", 3)) },
            ["CAVERNA DE HIELO ETERNO"] = new Def { flag = "boss_C5", name = "EL MINOTAURO DE ESCARCHA", hp = 62, dmgAdd = 3, scale = 1f,
                glow = new Color(0.55f, 0.85f, 1f), minions = new[] { "OrcFrost", "WolfWarrior" }, trophies = T(("corazon_escarcha", 2), ("cristal", 5)) },
            ["TUMBAS BAJO LA ARENA"] = new Def { flag = "boss_C6", name = "ASTERIÓN, SEÑOR DE LAS TUMBAS", hp = 62, dmgAdd = 3, scale = 1f,
                glow = new Color(1f, 0.8f, 0.35f), minions = new[] { "Skeleton", "SkeletonAxe" }, trophies = T(("hueso", 6), ("pagina_prohibida", 2), ("obsidiana", 2)) },
            ["GRIETA DE MAGMA"] = new Def { flag = "boss_C7", name = "EL CORAZÓN DE MAGMA", hp = 70, dmgAdd = 3, scale = 1f,
                glow = new Color(1f, 0.45f, 0.1f), minions = new[] { "FireSlug", "FlameSkull" }, trophies = T(("nucleo", 3), ("obsidiana", 4), ("brasa", 5)) },
            ["CUEVA DE LOS CORSARIOS"] = new Def { flag = "boss_C8", name = "MORGRA, REINA DE LOS CORSARIOS", hp = 60, dmgAdd = 3, scale = 1f,
                glow = new Color(0.4f, 1f, 0.85f), minions = new[] { "OrcCorsair", "ImpCrossbow" }, trophies = T(("plata", 5), ("aceite_fuego", 2), ("bomba", 3)) },
            // the lords of the ten castles (Tools/GameGen/castles.py, 2026-12-05): far stronger than any cave boss
            ["CASTILLO DE ROCAGRÍS"] = new Def { flag = "boss_K0", name = "GORMAK, SEÑOR DE ROCAGRÍS", hp = 240, dmgAdd = 4, scale = 1.7f,
                glow = new Color(1f, 0.55f, 0.3f), minions = new[] { "Orc", "GoblinAxe" }, trophies = T(("hierro", 8), ("plata", 5), ("colmillo", 4)) },
            ["FORTALEZA DE LAS RAÍCES"] = new Def { flag = "boss_K1", name = "EL REY LOBO DE ELDORIA", hp = 250, dmgAdd = 4, scale = 1f,
                glow = new Color(0.7f, 1f, 0.5f), minions = new[] { "WolfWarrior", "Werewolf" }, trophies = T(("piel_lobo", 6), ("colmillo", 5), ("flor_luna", 3)) },
            ["BASTIÓN DE LOS PRIMORDIALES"] = new Def { flag = "boss_K2", name = "EL GUARDIÁN PRIMORDIAL", hp = 280, dmgAdd = 4, scale = 1f,
                glow = new Color(0.5f, 0.95f, 1f), minions = new[] { "Skeleton", "ShieldBrute" }, trophies = T(("filacteria", 3), ("plata", 6), ("cristal", 4)) },
            ["CASTILLO DE LA NOCHE ETERNA"] = new Def { flag = "boss_K3", name = "EL SEÑOR DE LA SANGRE ETERNA", hp = 290, dmgAdd = 5, scale = 1f,
                glow = new Color(1f, 0.2f, 0.25f), minions = new[] { "BloodMonster", "Bat" }, trophies = T(("sangre", 6), ("pagina_prohibida", 3), ("obsidiana", 3)) },
            ["LA CRIPTA DEL ESPECTRO FATUO"] = new Def { flag = "boss_K4", name = "EL ESPECTRO FATUO, AZOTE DE VALGRIMM", hp = 300, dmgAdd = 5, scale = 1f,
                glow = new Color(0.4f, 1f, 0.3f), minions = new[] { "Skeleton", "WolfWarrior" }, trophies = T(("ectoplasma", 6), ("corazon_escarcha", 3), ("cristal", 5)) },
            ["ALCÁZAR DE LAS ARENAS"] = new Def { flag = "boss_K5", name = "ASTERIÓN EL ETERNO", hp = 320, dmgAdd = 5, scale = 1f,
                glow = new Color(1f, 0.8f, 0.35f), minions = new[] { "Skeleton", "ImpTrident" }, trophies = T(("obsidiana", 5), ("hueso", 8), ("plata", 6)) },
            ["FORTALEZA DE CENIZA"] = new Def { flag = "boss_K6", name = "EL INFERNAL DE DRAKMOR", hp = 340, dmgAdd = 5, scale = 1f,
                glow = new Color(1f, 0.45f, 0.1f), minions = new[] { "FlameSkull", "ImpBlade" }, trophies = T(("nucleo", 4), ("brasa", 8), ("obsidiana", 5)) },
            ["TORRE NEGRA DEL BRUJO"] = new Def { flag = "boss_K7", name = "EL SEÑOR DEMONIO DE LA TORRE", hp = 360, dmgAdd = 6, scale = 1f,
                glow = new Color(0.75f, 0.35f, 1f), minions = new[] { "ImpChain", "HellWarlock" }, trophies = T(("pagina_prohibida", 4), ("nucleo", 3), ("plata", 8)) },
            ["CASTILLO REAL MALDITO"] = new Def { flag = "boss_K8", name = "EL REY CAÍDO DE VALTHERION", hp = 340, dmgAdd = 5, scale = 1f,
                glow = new Color(0.55f, 0.75f, 1f), minions = new[] { "Skeleton", "KnightFallen" }, trophies = T(("plata", 10), ("hierro", 8), ("filacteria", 2)) },
            ["FORTALEZA DE LOS AHOGADOS"] = new Def { flag = "boss_K9", name = "EL ALMIRANTE AHOGADO", hp = 320, dmgAdd = 5, scale = 1f,
                glow = new Color(0.4f, 1f, 0.9f), minions = new[] { "OrcCorsair", "Tentacle" }, trophies = T(("plata", 8), ("aceite_fuego", 3), ("bomba", 5)) },
        };

        public const string GuardianPrefix = "GUARDIÁN DE ";

        public string cave;
        [System.NonSerialized] EnemyController _e;
        bool _fury, _call1, _call2;
        readonly List<EnemyController> _kin = new List<EnemyController>();

        /// <summary>Editor (GameBuilder): turns the guardian of a cave into its boss. False when the cave has no boss defined.</summary>
        public static bool Setup(EnemyController e, string guardianName)
        {
            if (e == null || string.IsNullOrEmpty(guardianName) || !guardianName.StartsWith(GuardianPrefix)) return false;
            string cave = guardianName.Substring(GuardianPrefix.Length);
            if (!Bosses.TryGetValue(cave, out var d)) return false;
            e.isBoss = true; e.bossFlag = d.flag; e.displayName = d.name;
            e.maxHP = Mathf.Max(e.maxHP, d.hp);
            e.damage += d.dmgAdd; e.rangedDamage += d.dmgAdd;
            e.aggroRange = Mathf.Max(e.aggroRange, 8f);
            e.chaseSpeed *= 1.1f;
            e.attackCooldown *= 0.85f;
            e.heavyChance = Mathf.Max(e.heavyChance, 0.45f);
            e.knockbackResist = 0.95f;
            e.xpReward = Mathf.Max(e.xpReward * 8, 60);
            e.coins = 60; e.potionChance = 1f;
            e.activeAt = ActiveTime.Always;
            e.transform.localScale = Vector3.Scale(e.transform.localScale, new Vector3(d.scale, d.scale, 1f));
            e.gameObject.name = d.name;
            var cb = e.GetComponent<CaveBoss>() ?? e.gameObject.AddComponent<CaveBoss>();
            cb.cave = cave;
            return true;
        }

        void Awake()
        {
            _e = GetComponent<EnemyController>();
            if (_e) _e.extraLoot += AddReward;
        }

        void Start()
        {
            if (!_e || !_e.gameObject.activeInHierarchy) return;
            if (LordBrain.Has(_e.bossFlag) && GetComponent<LordBrain>() == null) gameObject.AddComponent<LordBrain>();
            if (Bosses.TryGetValue(cave ?? "", out var d))
                LightGlow.Attach(transform, new Vector2(0, 0.6f), 3f, d.glow, 0.8f, true);
        }

        void Update()
        {
            if (!_e || _e.health == null || _e.health.IsDead || !_e.Engaged) return;
            float f = _e.health.hp / (float)Mathf.Max(1, _e.maxHP);
            if (!_call1 && f <= 0.6f) { _call1 = true; CallKin(2); }
            if (!_fury && f <= 0.5f) Fury();
            if (!_call2 && f <= 0.25f) { _call2 = true; CallKin(3); }
        }

        void Fury()
        {
            _fury = true;
            _e.attackCooldown *= 0.72f; _e.chaseSpeed *= 1.2f; _e.heavyChance = Mathf.Min(0.8f, _e.heavyChance + 0.2f);
            _e.damage += 1;
            Fx.Spawn(FxKind.Explosion, _e.Body);
            CameraFollow.Shake(0.45f, 0.18f);
            Sfx.Play("boss_phase");
            UIRoot.Toast(_e.displayName + " SE ENFURECE", 2.5f);
        }

        void CallKin(int n)
        {
            if (!Bosses.TryGetValue(cave ?? "", out var d) || d.minions == null || GameAssets.I == null) return;
            _kin.RemoveAll(k => k == null || k.health.IsDead);
            if (_kin.Count >= 4) return;
            MonsterVoices.Roar(_e);
            for (int i = 0; i < n; i++)
            {
                var prefab = CaveForms.Prefab(d.minions[i % d.minions.Length]);
                if (prefab == null) continue;
                Vector2 at = (Vector2)transform.position + Random.insideUnitCircle.normalized * Random.Range(1.6f, 2.6f);
                var wi = WorldInfo.Current;
                if (wi != null && !wi.Walkable(at)) at = transform.position;
                var go = Instantiate(prefab, at, Quaternion.identity);
                var m = go.GetComponent<EnemyController>();
                if (m == null) { Destroy(go); continue; }
                m.spawned = true; m.noLoot = true; m.activeAt = ActiveTime.Always; m.aggroRange = 12f;
                Fx.Spawn(FxKind.Summon, at, -1, 4f);
                _kin.Add(m);
            }
        }

        /// <summary>The boss's reward, added to what EnemyController already rolled (a boss always leaves an epic piece).</summary>
        void AddReward(List<Corpse.Loot> l)
        {
            if (!Bosses.TryGetValue(cave ?? "", out var d)) return;
            var s = GameManager.State;
            int lvl = s != null ? Mathf.Max(1, s.level) : 1;
            l.Add(new Corpse.Loot { kind = PickupKind.Coin, id = "", n = 120 + 20 * lvl });
            if (d.trophies != null) foreach (var (id, n) in d.trophies) l.Add(new Corpse.Loot { kind = PickupKind.Material, id = id, n = n });
            l.Add(new Corpse.Loot { kind = PickupKind.Material, id = "medicina", n = 2 });
            l.Add(new Corpse.Loot { kind = PickupKind.Material, id = "elixir", n = 1 });
            var item = ItemDB.Roll(Random.value < 0.4f ? Rarity.Legendary : Rarity.Epic, Rarity.Legendary);
            if (item != null) l.Add(new Corpse.Loot { kind = PickupKind.Item, id = item.id, n = 1 });
            var relic = LordBrain.Has(d.flag) ? Ascension.Relic(s) : null;                       // new game +: the lords carry the relics
            if (relic != null) l.Add(new Corpse.Loot { kind = PickupKind.Item, id = relic.id, n = 1 });
            foreach (var k in _kin) if (k != null && !k.health.IsDead) k.health.Damage(new DamageInfo { amount = k.health.hp + 999, sure = true, source = Team.Player });   // his kin fall with him
        }

        void OnDestroy() { if (_e) _e.extraLoot -= AddReward; }
    }
}
