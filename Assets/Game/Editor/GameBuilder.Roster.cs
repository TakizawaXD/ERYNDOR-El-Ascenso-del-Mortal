// The new character roster (2026-11-20): 33 monsters and 9 heroes cut from the two sheets in Assets/Scripts and animated
// by Tools/CharAnim/roster.py. Monsters become regional enemies (stats + AI profile here, regions in RosterDB.Spawns);
// heroes live in the towns as Adventurers with a job (guard, healer, sage, ranger, patrol).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    public static partial class GameBuilder
    {
        // id, name, kind, ai, hp, damage, chase speed, aggro, ranged, xp
        static readonly (string id, string name, EnemyKind kind, AIProfile ai, int hp, int dmg, float speed, float aggro, bool ranged, int xp)[] RosterEnemies =
        {
            ("Werewolf",        "HOMBRE LOBO",          EnemyKind.Orc,          AIProfile.Brute,      16, 3, 3.0f, 6.5f, false, 9),
            ("WolfWarrior",     "LOBO GUERRERO",        EnemyKind.Orc,          AIProfile.Pack,       10, 2, 2.8f, 6f,   false, 6),
            ("SlimeGreen",      "LIMO VERDE",           EnemyKind.BloodMonster, AIProfile.Ambusher,    6, 1, 2.0f, 4f,   false, 3),
            ("GoblinAxe",       "GOBLIN",               EnemyKind.Orc,          AIProfile.Pack,        6, 1, 2.7f, 5.5f, false, 3),
            ("GoblinViking",    "GOBLIN VIKINGO",       EnemyKind.Orc,          AIProfile.Brute,      11, 2, 2.1f, 5.5f, false, 6),
            ("GoblinShaman",    "CHAMÁN GOBLIN",        EnemyKind.Demon,        AIProfile.Caster,      8, 2, 2.0f, 7f,   true,  7),
            ("GoblinRider",     "JINETE GOBLIN",        EnemyKind.Orc,          AIProfile.Charger,    12, 3, 3.2f, 7f,   false, 8),
            ("Bat",             "MURCIÉLAGO",           EnemyKind.Demon,        AIProfile.Skirmisher,  4, 1, 3.4f, 6f,   false, 2),
            ("Skeleton",        "ESQUELETO",            EnemyKind.Demon,        AIProfile.Pack,        7, 2, 2.3f, 6f,   false, 4),
            ("SkeletonSpear",   "ESQUELETO LANCERO",    EnemyKind.Demon,        AIProfile.Duelist,    11, 3, 2.3f, 6f,   false, 8),
            ("SkeletonWarrior", "ESQUELETO GUERRERO",   EnemyKind.Demon,        AIProfile.Brute,      12, 3, 2.0f, 6f,   false, 8),
            ("SkeletonAxe",     "ESQUELETO ARQUERO",    EnemyKind.Demon,        AIProfile.Kiter,       9, 2, 2.4f, 8.5f, true,  7),
            ("Reaper",          "LA PARCA",             EnemyKind.Demon,        AIProfile.Wraith,     14, 4, 2.6f, 8f,   false, 12),
            ("ImpBlade",        "DIABLILLO",            EnemyKind.Demon,        AIProfile.Skirmisher,  6, 2, 3.0f, 6f,   false, 4),
            ("ImpCrossbow",     "DIABLILLO BALLESTERO", EnemyKind.Demon,        AIProfile.Kiter,       6, 2, 2.4f, 7.5f, true,  5),
            ("ImpTrident",      "DIABLILLO ALADO",      EnemyKind.Demon,        AIProfile.Skirmisher,  7, 2, 3.2f, 7f,   false, 5),
            ("DemonAxe",        "VERDUGO DEMONÍACO",    EnemyKind.Demon,        AIProfile.Brute,      18, 4, 2.0f, 6f,   false, 11),
            ("Hellhound",       "CAN INFERNAL",         EnemyKind.Demon,        AIProfile.Charger,    12, 3, 3.6f, 7.5f, false, 9),
            ("DemonGreat",      "GRAN DEMONIO ALADO",   EnemyKind.Demon,        AIProfile.Caster,     22, 4, 2.2f, 8f,   true,  16),
            ("ScytheCultist",   "SEGADOR",              EnemyKind.Demon,        AIProfile.Duelist,    13, 3, 2.5f, 6.5f, false, 9),
            ("ImpChain",        "DIABLILLO DE CADENAS", EnemyKind.Demon,        AIProfile.Pack,        8, 2, 2.9f, 6.5f, false, 5),
            ("FireSlug",        "BABOSA DE FUEGO",      EnemyKind.BloodMonster, AIProfile.Bomber,      9, 2, 1.4f, 6f,   true,  6),
            ("FlameSkull",      "CALAVERA ÍGNEA",       EnemyKind.Demon,        AIProfile.Kiter,       7, 2, 2.6f, 8f,   true,  7),
            ("HellBat",         "MURCIÉLAGO INFERNAL",  EnemyKind.Demon,        AIProfile.Skirmisher,  6, 2, 3.6f, 7f,   false, 4),
            ("Tentacle",        "TENTÁCULO",            EnemyKind.BloodMonster, AIProfile.Ambusher,   10, 2, 1.8f, 4.5f, false, 6),
            ("Maw",             "FAUCES",               EnemyKind.BloodMonster, AIProfile.Skirmisher,  8, 3, 3.0f, 6f,   false, 6),
            ("Minotaur",        "MINOTAURO",            EnemyKind.Orc,          AIProfile.Charger,    24, 4, 2.6f, 7f,   false, 14),
            ("EyeWatcher",      "OJO VIGÍA",            EnemyKind.Demon,        AIProfile.Kiter,       9, 2, 1.8f, 9f,   true,  7),
            ("DarkSpearman",    "LANCERO OSCURO",       EnemyKind.Demon,        AIProfile.Duelist,    14, 3, 2.3f, 6.5f, false, 9),
            ("ShieldBrute",     "BRUTO DEL ESCUDO",     EnemyKind.Demon,        AIProfile.Brute,      22, 3, 1.7f, 5.5f, false, 11),
            ("ImpSwarm",        "ENJAMBRE DE DIABLILLOS", EnemyKind.Demon,      AIProfile.Pack,       14, 2, 2.6f, 6.5f, false, 9),
            ("LavaGolem",       "GÓLEM DE LAVA",        EnemyKind.Demon,        AIProfile.Brute,      30, 5, 1.5f, 6f,   false, 18),
            ("DemonQueen",      "REINA DEMONIO",        EnemyKind.Demon,        AIProfile.Caster,     20, 3, 2.0f, 8f,   true,  16),
            // Hell (2026-11-28, Tiny RPG Character Asset Pack 02 via Tools/CharAnim/tinypack2.py)
            ("HellKnightSpear", "CABALLERO NEGRO",      EnemyKind.Demon,        AIProfile.Duelist,    22, 4, 2.4f, 7f,   false, 14),
            ("HellKnightShield","CABALLERO DEL ESCUDO NEGRO", EnemyKind.Demon,  AIProfile.Brute,      30, 4, 1.8f, 6.5f, false, 16),
            ("HellBlood",       "SANGRE INFERNAL",      EnemyKind.BloodMonster, AIProfile.Ambusher,   14, 3, 2.2f, 5f,   false, 8),
            ("HellBloodFlyer",  "FAUCES ALADAS",        EnemyKind.BloodMonster, AIProfile.Skirmisher, 12, 3, 3.4f, 7f,   false, 8),
            ("HellEye",         "OJO DEL ABISMO",       EnemyKind.Demon,        AIProfile.Kiter,      14, 3, 1.8f, 9f,   true,  10),
            ("LavaSlime",       "LIMO DE LAVA",         EnemyKind.Demon,        AIProfile.Bomber,     16, 3, 1.6f, 6f,   true,  9),
            ("HellMinotaur",    "MINOTAURO INFERNAL",   EnemyKind.Demon,        AIProfile.Charger,    34, 5, 2.8f, 7.5f, false, 20),
            ("HellWarlock",     "BRUJO INFERNAL",       EnemyKind.Demon,        AIProfile.Caster,     18, 3, 2.0f, 8.5f, true,  14),
            ("HellDragon",      "IGNARATH",             EnemyKind.Demon,        AIProfile.Brute,      60, 5, 1.9f, 9f,   true,  80),
            ("HellTitan",       "EL TITÁN DE MAGMA",    EnemyKind.Demon,        AIProfile.Brute,      60, 5, 1.5f, 9f,   false, 80),
            ("HellGeneral",     "EL GENERAL CAÍDO",     EnemyKind.Demon,        AIProfile.Brute,      60, 5, 2.2f, 9f,   false, 80),
            ("HellDevil",       "EL DIABLO",            EnemyKind.Demon,        AIProfile.Brute,      60, 5, 2.2f, 9f,   true,  80),
            // 2026-12-25: the demons in their warrior form (Tools/CharAnim/guerreros.py): two abilities each and a last fury
            ("ImpBladeWar",     "DIABLILLO DE GUERRA",  EnemyKind.Demon,        AIProfile.Skirmisher, 16, 4, 3.2f, 7.5f, false, 14),
            ("ImpTridentWar",   "LANCERO ALADO",        EnemyKind.Demon,        AIProfile.Duelist,    18, 4, 3.2f, 8f,   false, 15),
            ("ImpCrossbowWar",  "CAZADOR INFERNAL",     EnemyKind.Demon,        AIProfile.Kiter,      16, 4, 2.6f, 9f,   true,  15),
            ("DemonWar",        "SEGADORA DE GUERRA",   EnemyKind.Demon,        AIProfile.Duelist,    24, 5, 2.7f, 8f,   false, 20),
            ("DemonAxeWar",     "VERDUGO MAYOR",        EnemyKind.Demon,        AIProfile.Brute,      38, 6, 2.2f, 7.5f, false, 26),
            ("DemonQueenWar",   "REINA GUERRERA",       EnemyKind.Demon,        AIProfile.Caster,     32, 5, 2.2f, 9f,   true,  28),
            ("DemonGreatWar",   "SEÑOR DE LA GUERRA",   EnemyKind.Demon,        AIProfile.Brute,      42, 6, 2.5f, 8.5f, false, 34),
            ("HellWarlockWar",  "BRUJO DE GUERRA",      EnemyKind.Demon,        AIProfile.Caster,     28, 5, 2.1f, 9f,   true,  25),
            // 2026-12-05: the horned wraith with green fire hands (Tools/CharAnim/wispwraith.py): blinks in a green pillar,
            // throws ghost-fire that poisons, and cuts with a crescent of it up close
            ("WispWraith",      "ESPECTRO FATUO",       EnemyKind.Demon,        AIProfile.Caster,     16, 3, 2.3f, 8.5f, true,  13),
        };

        static readonly Dictionary<string, Color> RosterGlow = new Dictionary<string, Color>
        {
            { "Reaper", new Color(0.5f, 0.9f, 1f) }, { "FlameSkull", new Color(1f, 0.5f, 0.15f) }, { "LavaGolem", new Color(1f, 0.45f, 0.1f) },
            { "DemonQueen", new Color(1f, 0.8f, 0.3f) }, { "EyeWatcher", new Color(0.8f, 0.5f, 1f) }, { "Werewolf", new Color(1f, 0.85f, 0.3f) },
            { "Hellhound", new Color(1f, 0.4f, 0.1f) }, { "FireSlug", new Color(1f, 0.55f, 0.15f) }, { "DemonGreat", new Color(1f, 0.35f, 0.15f) },
            { "GoblinShaman", new Color(0.6f, 1f, 0.3f) }, { "SkeletonSpear", new Color(0.5f, 0.9f, 1f) },
            { "LavaSlime", new Color(1f, 0.5f, 0.15f) }, { "HellWarlock", new Color(1f, 0.3f, 0.2f) }, { "HellEye", new Color(1f, 0.3f, 0.3f) },
            { "HellDevil", new Color(1f, 0.25f, 0.1f) }, { "WispWraith", new Color(0.4f, 1f, 0.3f) }, { "HellMinotaur", new Color(1f, 0.45f, 0.15f) },
            { "ImpBladeWar", new Color(1f, 0.5f, 0.15f) }, { "ImpTridentWar", new Color(1f, 0.5f, 0.15f) }, { "ImpCrossbowWar", new Color(0.6f, 1f, 0.3f) }, { "DemonWar", new Color(0.75f, 0.4f, 1f) },
            { "DemonAxeWar", new Color(1f, 0.45f, 0.12f) }, { "DemonQueenWar", new Color(0.45f, 0.8f, 1f) }, { "DemonGreatWar", new Color(1f, 0.4f, 0.12f) }, { "HellWarlockWar", new Color(0.6f, 1f, 0.3f) },
        };

        /// <summary>Called from BuildRpgAssets: prefabs of the new monsters, added to GameAssets.enemyPrefabs.</summary>
        static IEnumerable<GameObject> RosterEnemyPrefabs()
        {
            foreach (var r in RosterEnemies)
            {
                if (!System.IO.File.Exists($"{ProjectRoot}/{Chars}/{r.id}/{r.id}_animations.json"))
                { Debug.LogError($"[GameBuilder] roster art missing for {r.id} (python Tools/CharAnim/roster.py)"); continue; }
                yield return ActorPrefab(r.id, r.id, true, 1, go =>
                {
                    var e = go.AddComponent<EnemyController>();
                    e.kind = r.kind; e.typeId = r.id; e.ai = r.ai; e.displayName = r.name;
                    e.maxHP = r.hp; e.damage = r.dmg; e.walkSpeed = r.speed * 0.6f; e.chaseSpeed = r.speed; e.aggroRange = r.aggro;
                    e.attackRange = r.ai == AIProfile.Charger || r.ai == AIProfile.Brute ? 1.1f : 1.0f;
                    e.attackCooldown = r.ai == AIProfile.Brute ? 1.4f : 1.1f; e.heavyChance = r.ai == AIProfile.Brute ? 0.5f : 0.3f;
                    e.knockbackResist = r.hp >= 20 ? 0.6f : 0f;
                    e.ranged = r.ranged; e.rangedMin = 2.5f; e.rangedMax = 7.5f; e.rangedCooldown = 3f; e.rangedDamage = Mathf.Max(1, r.dmg - 1);
                    e.xpReward = r.xp; e.coins = 1 + r.xp / 3; e.potionChance = 0.15f; e.arrowChance = 0.2f;
                    if (RosterDB.NightOnly.Contains(r.id)) e.activeAt = ActiveTime.Night;
                    if (r.hp >= 20) { var col = go.GetComponent<CircleCollider2D>(); col.radius = 0.4f; }
                    if (r.id == "HellDragon") { GiantLook(go, "dragon", new Color(1f, 0.45f, 0.12f), new[] { "Hellhound", "HellBat" }); return; }
                    if (r.id == "HellTitan") { GiantLook(go, "titan", new Color(1f, 0.5f, 0.15f), new[] { "LavaSlime" }); return; }
                    if (r.id == "HellGeneral") { GiantLook(go, "general", new Color(0.95f, 0.3f, 0.25f), new[] { "HellKnightSpear" }); return; }
                    if (r.id == "HellDevil") { GiantLook(go, "diablo", new Color(1f, 0.35f, 0.12f), new[] { "DemonAsh", "HellBat" }); return; }
                    if (RosterGlow.TryGetValue(r.id, out var c))
                    {
                        var a = go.AddComponent<EnemyAura>(); a.color = c; a.motes = 4; a.eyeHeight = 0.9f; a.groundRadius = 0.8f;
                    }
                });
            }
            var lord = EspectroPrefab(); if (lord) yield return lord;
            foreach (var g in JefePrefabs()) yield return g;
        }

        public const string JefePortraits = "Assets/Game/Jefes/";
        /// <summary>The 27 bosses redrawn one by one (2026-12-26, JefeDB, Tools/CharAnim/jefes27*.py). The prefab carries a portrait and an
        /// empty animator; Resources/Jefes/(id) points to the real one, which JefeLook puts on when the hero comes near.</summary>
        static IEnumerable<GameObject> JefePrefabs()
        {
            const string refs = "Assets/Game/Resources/Jefes"; if (!AssetDatabase.IsValidFolder(refs)) AssetDatabase.CreateFolder("Assets/Game/Resources", "Jefes");
            var stub = JefeStub(); if (stub == null) { Debug.LogError("[GameBuilder] roster art missing for the great bosses (python Tools/CharAnim/jefes27.py --exporta)"); yield break; }
            foreach (var r in JefeDB.All)
            {
                var body = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{Anims}/{r.id}/{r.id}.controller"); var face = AssetDatabase.LoadAssetAtPath<Sprite>(JefePortraits + r.id + ".png");
                if (body == null || face == null) { Debug.LogError($"[GameBuilder] roster art missing for {r.id} (python Tools/CharAnim/jefes27.py --exporta)"); continue; }
                string at = $"{refs}/{r.id}.asset"; var link = AssetDatabase.LoadAssetAtPath<JefeRef>(at); if (link == null) { link = ScriptableObject.CreateInstance<JefeRef>(); AssetDatabase.CreateAsset(link, at); }
                link.body = body; EditorUtility.SetDirty(link);
                var made = ActorPrefab(r.id, r.id, true, BigSize, go =>
                {
                    var spr = go.transform.Find("Sprite"); spr.localScale = new Vector3(0.5f, 0.5f, 1); spr.GetComponent<SpriteRenderer>().sprite = face; spr.GetComponent<Animator>().runtimeAnimatorController = stub;
                    go.transform.Find("Shadow").localScale = new Vector3(2.4f, 1.7f, 1); var col = go.GetComponent<CircleCollider2D>(); col.radius = 0.55f; col.offset = new Vector2(0, 0.3f);
                    var e = go.AddComponent<EnemyController>(); bool slow = r.ai == AIProfile.Brute; e.kind = r.kind; e.typeId = r.id; e.ai = r.ai; e.isBoss = true; e.displayName = r.id.Substring(4).ToUpperInvariant(); e.bodyHeight = 1.3f;
                    e.maxHP = r.hp; e.damage = r.dmg; e.walkSpeed = r.speed * 0.6f; e.chaseSpeed = r.speed; e.aggroRange = 8f; e.attackRange = 1.6f; e.attackCooldown = slow ? 1.5f : 1.2f; e.heavyChance = slow ? 0.5f : 0.35f; e.knockbackResist = 0.95f;
                    e.ranged = r.ranged; e.rangedMin = 3f; e.rangedMax = 8f; e.rangedCooldown = 3f; e.rangedDamage = Mathf.Max(1, r.dmg - 1); e.xpReward = r.xp; e.coins = 20; e.potionChance = 1f; e.arrowChance = 0.2f;
                    var a = go.AddComponent<EnemyAura>(); a.color = r.c; a.motes = 6; a.eyeHeight = 2f; a.groundRadius = 1.4f;
                    var l = go.AddComponent<JefeLook>(); l.id = r.id; l.stub = stub;
                });
                // a new controller puts back the sprite it found first (the whole sheet): the portrait goes in last, on the saved prefab
                var worn = made.transform.Find("Sprite").GetComponent<SpriteRenderer>();
                if (worn.sprite != face) { var so = new SerializedObject(worn); so.FindProperty("m_Sprite").objectReferenceValue = face; so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SavePrefabAsset(made); }
                yield return made;
            }
        }

        /// <summary>An animator with the parameters of the others and one empty state.</summary>
        static RuntimeAnimatorController JefeStub()
        {
            string at = JefePortraits + "JefeVacio.controller"; var from = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>($"{Anims}/{JefeDB.All[0].id}/{JefeDB.All[0].id}.controller"); if (from == null) return null;
            AssetDatabase.DeleteAsset(at); var c = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(at);
            foreach (var p in from.parameters) c.AddParameter(new AnimatorControllerParameter { name = p.name, type = p.type, defaultBool = p.defaultBool, defaultFloat = p.defaultFloat, defaultInt = p.defaultInt });
            c.layers[0].stateMachine.AddState("Idle"); EditorUtility.SetDirty(c); return c;
        }

        /// <summary>El Espectro Fatuo, Azote de Valgrimm (2026-12-26): the user's own drawing (Tools/CharAnim/espectro.py), one art pixel per
        /// game pixel like the Lich Kings. The lord of his crypt (CaveBoss, LordBrain); the small WispWraith stays a common ghost.</summary>
        static GameObject EspectroPrefab()
        {
            const string id = EspectroFx.TypeId;
            if (!System.IO.File.Exists($"{ProjectRoot}/{Chars}/{id}/{id}_animations.json")) { Debug.LogError("[GameBuilder] roster art missing for EspectroFatuo (python Tools/CharAnim/espectro.py)"); return null; }
            return ActorPrefab(id, id, true, BigSize, go =>
            {
                go.transform.Find("Sprite").localScale = new Vector3(0.5f, 0.5f, 1); go.transform.Find("Shadow").localScale = new Vector3(1.6f, 1.2f, 1);
                var col = go.GetComponent<CircleCollider2D>(); col.radius = 0.42f; col.offset = new Vector2(0, 0.2f);
                var e = go.AddComponent<EnemyController>(); e.kind = EnemyKind.Demon; e.typeId = id; e.ai = AIProfile.Caster; e.displayName = "EL ESPECTRO FATUO"; e.bodyHeight = 1.2f;
                e.maxHP = 60; e.damage = 3; e.walkSpeed = 1.4f; e.chaseSpeed = 2.3f; e.aggroRange = 8.5f; e.attackRange = 1.5f; e.attackCooldown = 1.3f; e.heavyChance = 0.35f; e.knockbackResist = 0.9f;
                e.ranged = true; e.rangedMin = 2.5f; e.rangedMax = 8f; e.rangedCooldown = 3f; e.rangedDamage = 2; e.xpReward = 13; e.coins = 20; e.potionChance = 1f; e.arrowChance = 0.2f;
                var a = go.AddComponent<EnemyAura>(); a.color = EspectroFx.Glow; a.motes = 7; a.eyeHeight = 1.55f; a.groundRadius = 1.5f;
            });
        }

        /// <summary>The six lords of the Void: bodies of Tools/CharAnim/vacio.py, fights of BossBrain.Vacio, data of VoidLords.</summary>
        static IEnumerable<GameObject> VoidLordPrefabs()
        {
            foreach (var l in VoidLords.All)
            {
                if (!System.IO.File.Exists($"{ProjectRoot}/{Chars}/{l.type}/{l.type}_animations.json")) { Debug.LogError($"[GameBuilder] void lord art missing for {l.type} (python Tools/CharAnim/vacio.py)"); continue; }
                yield return ActorPrefab(l.type, l.type, true, 1, go =>
                {
                    var e = go.AddComponent<EnemyController>(); e.kind = EnemyKind.Demon; e.typeId = l.type; e.ai = AIProfile.Brute; e.displayName = l.name; e.maxHP = 190; e.damage = 6; e.walkSpeed = 1.5f; e.chaseSpeed = l.r == 'A' ? 3.1f : l.r == 'B' ? 1.3f : 2.3f; e.aggroRange = 9.5f;
                    e.attackCooldown = 1.5f; e.heavyChance = 0.5f; e.xpReward = 300; e.coins = 350; GiantLook(go, l.pattern, l.fx, l.minions); go.transform.localScale = Vector3.one * l.size;
                });
            }
        }

        /// <summary>The Earth's bestiary (BeastDB): one prefab for each row whose art exists.</summary>
        static IEnumerable<GameObject> BeastPrefabs()
        {
            foreach (var r in BeastDB.All)
            {
                if (!System.IO.File.Exists($"{ProjectRoot}/{Chars}/{r.id}/{r.id}_animations.json")) { Debug.LogError($"[GameBuilder] beast art missing for {r.id} (python Tools/CharAnim/bestias.py)"); continue; }
                yield return ActorPrefab(r.id, r.id, true, 1, go =>
                {
                    var e = go.AddComponent<EnemyController>(); bool slow = r.ai == AIProfile.Brute;
                    e.kind = r.kind; e.typeId = r.id; e.ai = r.ai; e.displayName = r.name; e.maxHP = r.hp; e.damage = r.dmg; e.walkSpeed = r.speed * 0.6f; e.chaseSpeed = r.speed; e.aggroRange = r.aggro;
                    e.attackRange = r.reach; e.attackCooldown = slow ? 1.5f : 1.15f; e.heavyChance = slow ? 0.5f : 0.3f; e.knockbackResist = r.tier >= 5 ? 0.9f : r.hp >= 40 ? 0.75f : r.hp >= 20 ? 0.5f : 0f;
                    e.ranged = r.ranged; e.rangedMin = 2.5f; e.rangedMax = 7.5f; e.rangedCooldown = 3f; e.rangedDamage = Mathf.Max(1, r.dmg - 1);
                    e.xpReward = r.xp; e.coins = 1 + r.xp / 3; e.potionChance = 0.15f; e.arrowChance = 0.2f; if (r.day == "" && r.night != "") e.activeAt = ActiveTime.Night;
                    go.GetComponent<CircleCollider2D>().radius = r.tier >= 5 ? 0.62f : r.hp >= 40 ? 0.5f : r.hp >= 20 ? 0.4f : 0.3f;
                    if (r.glow.a > 0f) { var a = go.AddComponent<EnemyAura>(); a.color = r.glow; a.motes = r.tier >= 4 ? 4 : 2; a.eyeHeight = 0.9f; a.groundRadius = 0.6f + 0.12f * r.tier; }
                });
            }
        }

        /// <summary>The cave forms: the same creature with its own art, tougher, faster and better sighted (CaveForms).</summary>
        static List<GameObject> CaveFormPrefabs(List<GameObject> made)
        {
            var l = new List<GameObject>();
            foreach (var (type, name, c) in CaveForms.All)
            {
                var from = made.Find(p => p != null && p.name == type); string id = type + CaveForms.Tail;
                if (from == null || !System.IO.File.Exists($"{ProjectRoot}/{Chars}/{id}/{id}_animations.json")) { Debug.LogError($"[GameBuilder] cave form without base or art: {id} (python Tools/CharAnim/cavernas.py)"); continue; }
                l.Add(ActorPrefab(id, id, true, 1, go =>
                {
                    var e = go.AddComponent<EnemyController>(); EditorUtility.CopySerialized(from.GetComponent<EnemyController>(), e);
                    e.typeId = id; e.displayName = name; e.maxHP = Mathf.CeilToInt(e.maxHP * 1.7f); e.damage += 1; e.rangedDamage += 1; e.walkSpeed *= 1.1f; e.chaseSpeed *= 1.12f; e.aggroRange += 1.5f; e.attackCooldown *= 0.85f; e.rangedCooldown *= 0.85f;
                    e.knockbackResist = Mathf.Max(e.knockbackResist, 0.35f); e.xpReward = Mathf.CeilToInt(e.xpReward * 1.8f); e.coins = Mathf.CeilToInt(e.coins * 1.5f); e.activeAt = ActiveTime.Always;
                    var a = go.AddComponent<EnemyAura>(); a.color = c; a.motes = 5; a.eyeHeight = 0.9f; a.groundRadius = 0.9f; go.AddComponent<CaveForm>();
                }));
            }
            l.AddRange(CrystalPrefabs(made)); return l;
        }

        /// <summary>The creatures of the crystal plains (CaveForms.Crystal): a little sturdier than the common ones, never harder hitting.</summary>
        static List<GameObject> CrystalPrefabs(List<GameObject> made)
        {
            var l = new List<GameObject>();
            foreach (var (type, name, c) in CaveForms.Crystal)
            {
                var from = made.Find(p => p != null && p.name == type); string id = type + CaveForms.CrisTail;
                if (from == null || !System.IO.File.Exists($"{ProjectRoot}/{Chars}/{id}/{id}_animations.json")) { Debug.LogError($"[GameBuilder] crystal form without base or art: {id} (python Tools/CharAnim/cristalinos.py)"); continue; }
                l.Add(ActorPrefab(id, id, true, 1, go =>
                {
                    var e = go.AddComponent<EnemyController>(); EditorUtility.CopySerialized(from.GetComponent<EnemyController>(), e);
                    e.typeId = id; e.displayName = name; e.maxHP = Mathf.CeilToInt(e.maxHP * 1.25f); e.xpReward = Mathf.CeilToInt(e.xpReward * 1.3f); e.activeAt = ActiveTime.Always;
                    var body = from.GetComponent<CircleCollider2D>(); var mine = go.GetComponent<CircleCollider2D>(); mine.radius = body.radius; mine.offset = body.offset;
                    var a = go.AddComponent<EnemyAura>(); a.color = c; a.motes = 2; a.eyeHeight = 0.9f; a.groundRadius = 0.7f;
                }));
            }
            return l;
        }

        /// <summary>Only the new crystal creatures, without building the world again: -executeMethod WoodsGame.EditorTools.GameBuilder.AddCrystal</summary>
        public static void AddCrystal()
        {
            WoodsArt.EditorTools.CharacterAnimationBuilder.BuildMissing(); var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset"); var all = new List<GameObject>(a.enemyPrefabs);
            all.RemoveAll(p => p == null || CaveForms.IsCrystal(p.name)); var l = CrystalPrefabs(all);
            foreach (var p in l) { string path = AssetDatabase.GetAssetPath(p); var g = PrefabUtility.LoadPrefabContents(path); foreach (var sr in g.GetComponentsInChildren<SpriteRenderer>(true)) sr.spriteSortPoint = SpriteSortPoint.Pivot; PrefabUtility.SaveAsPrefabAsset(g, path); PrefabUtility.UnloadPrefabContents(g); }
            all.AddRange(l); a.enemyPrefabs = all.ToArray(); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets(); Debug.Log($"[GameBuilder] CRISTAL {l.Count} prefabs, {all.Count} en total");
        }

        static GameObject HeroPrefab(string id)
        {
            return ActorPrefab(id, id, true, 1, go =>
            {
                Object.DestroyImmediate(go.GetComponent<Health>());
                var rb = go.GetComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
                var ad = go.AddComponent<Adventurer>(); ad.heroId = id;
            });
        }

        /// <summary>Which hero stands where (map id -> heroes). Spots are picked on open ground near the map centre.</summary>
        static readonly Dictionary<string, string[]> HeroPosts = new Dictionary<string, string[]>
        {
            { "City_Valle", new[] { "HeroSwordswoman", "HeroPriestess", "HeroRanger" } },
            { "City_Ciudadela", new[] { "HeroKnight", "HeroCrusader", "HeroAxeKnight", "HeroWizard", "HeroRider" } },
            { "City_Puerto", new[] { "HeroSoldier" } },
        };

        static void PlaceAdventurers(string id, LevelData d, Transform world, RectInt? area = null)
        {
            if (!HeroPosts.TryGetValue(id, out var heroes)) return;
            var root = new GameObject("Adventurers").transform; root.SetParent(world, false);
            var rng = new System.Random(id.GetHashCode());
            int cx = area.HasValue ? (area.Value.xMin + area.Value.xMax) / 2 : d.w / 2, crow = area.HasValue ? (area.Value.yMin + area.Value.yMax) / 2 : d.h / 2, placed = 0;
            foreach (var h in heroes)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{h}.prefab") == null && HeroPrefab(h) == null) continue;
                for (int tries = 0; tries < 400; tries++)
                {
                    int x = cx + rng.Next(-14, 15), row = crow + rng.Next(-10, 11);
                    if (!Walkable(d, x, row) || !Walkable(d, x + 1, row) || !Walkable(d, x - 1, row) || !Walkable(d, x, row + 1) || !Walkable(d, x, row - 1)) continue;
                    if (d.E(x, row) != ' ') continue;
                    Spawn(h, root, new Vector3(x + 0.5f, d.h - 1 - row + 0.3f, 0));
                    placed++;
                    break;
                }
            }
            Debug.Log($"[GameBuilder] {id}: {placed} adventurers");
        }

        /// <summary>Hero prefabs are (re)made every build.</summary>
        static void BuildHeroPrefabs() { foreach (var h in RosterDB.Heroes) HeroPrefab(h.id); }
    }
}
