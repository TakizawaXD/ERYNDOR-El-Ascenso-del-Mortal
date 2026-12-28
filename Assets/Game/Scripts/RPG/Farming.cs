using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The hunting loop (2026-12-07): reasons to go out and fight one more pack.
    ///  * RACHA: kills close together build a streak (11 s to keep it alive). Every kill in it is worth more experience,
    ///    more coins and more materials (up to x1.9). At 6, 15, 30, 60 and 100 the streak pays a hunter's chest, and every
    ///    fifth kill gives a little life back.
    ///  * MAESTRÍA: every kind of enemy has a hunting mastery (10 / 50 / 150 / 400 kills): +4% damage against it and more
    ///    loot from it per rank, for good.
    ///  * BOTÍN DE BIOMA: every land has its own material, dropped by what lives there.
    ///  * ENEMIGOS DORADOS: now and then a roaming enemy comes out golden: tough, and it bursts into coins and a piece of
    ///    rare (or better) equipment.
    ///  * DESAFÍOS DIARIOS: three challenges a day (hunt, elites, a streak, chests); each one pays, and all three pay a
    ///    daily chest.
    ///  * Equipment of epic and legendary rarity falls with a pillar of light and a fanfare.
    /// Everything that lasts is in PlayerState (huntKills, bestStreak, daily, dailyDay), so it is saved with the game.</summary>
    public static class Farming
    {
        static PlayerState S => GameManager.State;

        // ------------------------------------------------------------------ the streak
        public const float StreakWindow = 11f;
        public static int Streak { get; private set; }
        static float _lastKill;
        public static float Mult => 1f + Mathf.Min(Streak, 30) * 0.03f;
        /// <summary>0..1: how much of the streak's time is left.</summary>
        public static float StreakLeft => Streak > 0 ? Mathf.Clamp01(1f - (Time.time - _lastKill) / StreakWindow) : 0f;
        static readonly int[] StreakChests = { 6, 15, 30, 60, 100 };

        /// <summary>Called every frame by the HUD: the streak dies when no kill comes in time.</summary>
        public static void Tick()
        {
            if (Streak == 0 || Time.time - _lastKill <= StreakWindow) return;
            if (Streak >= 5) UIRoot.Toast($"RACHA TERMINADA: {Streak} BAJAS", 2f);
            Streak = 0;
        }

        // ------------------------------------------------------------------ mastery
        static readonly int[] MasteryAt = { 10, 50, 150, 400 };
        static readonly string[] Roman = { "", "I", "II", "III", "IV" };
        static readonly Dictionary<string, string> _names = new Dictionary<string, string>();

        public static int MasteryRank(string typeId)
        {
            if (S == null || string.IsNullOrEmpty(typeId)) return 0;
            int n = PlayerState.CountIn(S.huntKills, CaveForms.Base(typeId)), r = 0;
            foreach (var t in MasteryAt) if (n >= t) r++;
            return r;
        }

        /// <summary>Damage factor of the hero's blows against this enemy (its mastery rank).</summary>
        public static float DamageMul(Health h)
        {
            if (h == null || !h.TryGetComponent<EnemyController>(out var e)) return 1f;
            return 1f + 0.04f * MasteryRank(e.typeId);
        }

        static string BaseName(EnemyController e)
        {
            string n = e.displayName ?? e.typeId;
            n = n.Replace("CAMPEÓN: ", "").Replace(" PODEROSO", "").Replace("DORADO: ", "");
            foreach (var v in Veteran.Names) n = n.Replace(" " + v, ""); foreach (var v in Mutation.Names) n = n.Replace(" " + v, "");
            return n;
        }

        // ------------------------------------------------------------------ biome loot
        static string BiomeMat(char region, out float chance)
        {
            chance = 0.2f;
            switch (region)
            {
                case '5': case '&': return "cristal";
                case '6': chance = 0.06f; return "corazon_escarcha";
                case '7': case ')': return "piedra";
                case '8': case '@': return "plata";
                case '9': return "flor_luna";
                case '0': case '^': return "madera";
                case '!': return "ectoplasma";
                case '$': return "sangre";
                case '%': return "seta_azul";
                case '+': return "limo";
                case '*': return "piel_lobo";
                case '>': chance = 0.15f; return "obsidiana";
                case '<': case 'S': return "tela";
                case 'P': return "hierba";
                case 'Y': return "raiz";
                case 'M': return "seta_roja";
                case 'R': return "hierro";
                case 'T': return "cristal";
                case 'V': case 'W': case 'd': return "limo";
                case 'e': return "cristal";
                case 'f': return "hierro";
                case 'g': return "ceniza";
                case 'h': return "ectoplasma";
                case 'b': return "piel_lobo";
                default: chance = 0.1f; return "hierba";
            }
        }

        // ------------------------------------------------------------------ a kill
        public static void OnKill(EnemyController e)
        {
            var s = S;
            if (s == null || e == null || e.ally || e.summoner != null || e.noLoot) return;
            Vector2 at = e.Body;
            // the streak
            Streak = Time.time - _lastKill <= StreakWindow ? Streak + 1 : 1;
            _lastKill = Time.time;
            if (Streak > s.bestStreak) s.bestStreak = Streak;
            float m = Mult;
            if (Streak >= 3) UIRoot.Popup(at + Vector2.up * 1.4f, $"RACHA {Streak}", new Color(1f, 0.6f, 0.25f));
            var hero = PlayerController.Current; if (Streak % 5 == 0 && hero != null && !hero.health.IsDead && hero.health.hp < hero.health.maxHP) { hero.Heal(Mathf.Max(1, Mathf.RoundToInt(s.maxHP * 0.08f))); Fx.Spawn(FxKind.Heal, hero.Body); }
            int extraXp = Mathf.RoundToInt(Progression.XpFor(e) * (m - 1f));
            if (extraXp > 0) Progression.AddXP(extraXp);
            int extraCoins = Mathf.Min(10, Mathf.RoundToInt(e.coins * (m - 1f)));
            var a = GameAssets.I;
            for (int i = 0; i < extraCoins && a != null; i++) Pickup.Drop(a.coinPrefab, at);
            foreach (var c in StreakChests)
                if (Streak == c) StreakChest(at, System.Array.IndexOf(StreakChests, c));
            // mastery
            if (!string.IsNullOrEmpty(e.typeId))
            {
                _names[e.typeId] = BaseName(e);
                int before = MasteryRank(e.typeId);
                PlayerState.AddTo(s.huntKills, CaveForms.Base(e.typeId), 1); if (CaveForms.Is(e.typeId)) PlayerState.AddTo(s.huntKills, e.typeId, 1);      // the mastery is of the creature; the album has a card for each form
                int after = MasteryRank(e.typeId);
                if (after > before)
                {
                    UIRoot.TitleCard($"MAESTRÍA DE CAZA: {BaseName(e)} {Roman[after]}", $"+{after * 4}% DE DAÑO Y MÁS BOTÍN CONTRA ELLOS");
                    Sfx.Jingle("levelup");
                }
            }
            // the land's own material (more in a streak, more with mastery, more from the strong)
            string mat = BiomeMat(WorldInfo.Current != null ? WorldInfo.Current.RegionAt(at) : '\0', out float chance);
            chance *= m * (1f + 0.1f * MasteryRank(e.typeId)) * (e.rank == EnemyRank.Champion ? 4f : e.rank == EnemyRank.Elite ? 2f : 1f);
            if (Random.value < chance) Pickup.DropMat(mat, at, 1 + (Random.value < chance - 1f ? 1 : 0));
            // a golden one
            if (e.TryGetComponent<GoldenFoe>(out _)) GoldenLoot(at);
            Daily(s);
        }

        static void StreakChest(Vector2 at, int tier, bool daily = false)
        {
            var s = S;
            UIRoot.TitleCard(daily ? "¡TRES DESAFÍOS EN UN DÍA!" : $"¡RACHA DE {StreakChests[tier]}!", "UN COFRE DE CAZADOR APARECE A TUS PIES");
            Sfx.Jingle("levelup");
            var p = PlayerController.Current;
            Vector2 spot = p != null ? (Vector2)p.transform.position + new Vector2(1.2f, 0f) : at;
            var chestArt = SouthLands.Art("South/Props/chest_anim_16x16");
            if (chestArt != null && chestArt.Length > 0)
            {
                var cg = new GameObject("HunterChest"); cg.transform.position = spot;
                var csr = cg.AddComponent<SpriteRenderer>(); csr.sprite = chestArt[0]; csr.spriteSortPoint = SpriteSortPoint.Pivot;
                var bc = cg.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.85f, 0.55f); bc.offset = new Vector2(0, 0.3f);
                var chest = cg.AddComponent<Chest>(); chest.frames = chestArt; chest.coins = 20 + tier * 25 + s.Threat * 4; chest.potions = 1 + tier;
                LightGlow.Attach(cg.transform, new Vector2(0, 0.4f), 1.8f, new Color(1f, 0.8f, 0.35f), 0.7f, true);
            }
            if (tier >= 1)
            {
                var item = ItemDB.RollFor(s, ItemDB.RollRarity(s.Threat + 2 + tier * 2, Rarity.Rare), Rarity.Legendary);
                if (item != null) Pickup.DropItem(item, spot + Vector2.down * 0.6f);
            }
        }

        static void GoldenLoot(Vector2 at)
        {
            var s = S; var a = GameAssets.I;
            UIRoot.TitleCard("¡ENEMIGO DORADO DERROTADO!", "LLUEVE ORO");
            Sfx.Jingle("levelup");
            int gold = 30 + s.Threat * 6;
            for (int i = 0; i < Mathf.Min(gold, 24) && a != null; i++) Pickup.Drop(a.coinPrefab, at);
            s.coins += Mathf.Max(0, gold - 24);
            var item = ItemDB.RollFor(s, ItemDB.RollRarity(s.Threat + 5, Rarity.Rare), Rarity.Legendary);
            if (item != null) Pickup.DropItem(item, at + Vector2.down * 0.4f);
        }

        /// <summary>The roaming enemies: about one in forty comes out golden.</summary>
        public static void MaybeGolden(EnemyController e)
        {
            if (e == null || e.isBoss || Random.value > 0.025f) return;
            e.gameObject.AddComponent<GoldenFoe>();
        }

        // ------------------------------------------------------------------ daily challenges
        // stored as "kind|n|base|done"; kinds: kills, elites, streak, chests
        static readonly string[] Kinds = { "kills", "elites", "streak", "chests" };

        static int Counter(PlayerState s, string kind) => kind switch
        {
            "kills" => s.kills, "elites" => s.eliteKills + s.champions, "chests" => s.chestsOpened, "streak" => s.bestStreakToday, _ => 0,
        };

        static void Roll(PlayerState s)
        {
            if (s.dailyDay == s.day && s.daily.Count == 3) return;
            s.dailyDay = s.day; s.daily.Clear(); s.bestStreakToday = 0;
            var rng = new System.Random(s.day * 7919 + s.level);
            var pick = new List<string>(Kinds);
            for (int i = 0; i < 3; i++)
            {
                string k = pick[rng.Next(pick.Count)]; pick.Remove(k);
                int n = k switch { "kills" => 12 + s.Threat * 3, "elites" => 1 + s.Threat / 4, "streak" => 6 + s.Threat / 2, _ => 2 };
                s.daily.Add($"{k}|{n}|{(k == "streak" ? 0 : Counter(s, k))}|0");
            }
        }

        static (string kind, int n, int b, bool done) Parse(string d)
        {
            var p = d.Split('|');
            return (p[0], int.Parse(p[1]), int.Parse(p[2]), p[3] == "1");
        }

        public static int Progress(PlayerState s, string d)
        {
            var c = Parse(d);
            return Mathf.Clamp(Counter(s, c.kind) - c.b, 0, c.n);
        }

        static string Title(string kind, int n) => kind switch
        {
            "kills" => $"Caza {n} enemigos", "elites" => $"Derrota {n} enemigos poderosos", "streak" => $"Logra una racha de {n}", _ => $"Abre {n} cofres",
        };

        /// <summary>Checks the challenges after anything that may advance them; pays the finished ones.</summary>
        public static void Daily(PlayerState s)
        {
            if (s == null) return;
            Roll(s);
            if (Streak > s.bestStreakToday) s.bestStreakToday = Streak;
            int done = 0;
            for (int i = 0; i < s.daily.Count; i++)
            {
                var c = Parse(s.daily[i]);
                if (c.done) { done++; continue; }
                if (Counter(s, c.kind) - c.b < c.n) continue;
                s.daily[i] = $"{c.kind}|{c.n}|{c.b}|1"; done++;
                int coins = 40 + s.Threat * 15, xp = 30 + s.level * 6;
                s.coins += coins; Progression.AddXP(xp);
                UIRoot.TitleCard("DESAFÍO DIARIO COMPLETADO", $"{Title(c.kind, c.n).ToUpperInvariant()} · +{coins} MONEDAS · +{xp} XP");
                Sfx.Jingle("levelup");
                var p = PlayerController.Current;
                if (p != null)
                {
                    var item = ItemDB.RollFor(s, ItemDB.RollRarity(s.Threat + 2, Rarity.Rare), Rarity.Epic);
                    if (item != null) Pickup.DropItem(item, (Vector2)p.transform.position + Vector2.right);
                    if (done == 3) StreakChest(p.transform.position, 2, true);       // all three: the daily chest
                }
            }
        }

        /// <summary>Lines for the HUD's goal list: the open challenges of today.</summary>
        public static void Goals(PlayerState s, List<(string text, Color col)> lines, int max)
        {
            if (s == null) return;
            Roll(s);
            foreach (var d in s.daily)
            {
                if (lines.Count >= max) break;
                var c = Parse(d);
                if (c.done) continue;
                lines.Add(($"Diario: {Title(c.kind, c.n)} {Progress(s, d)}/{c.n}", new Color32(0xff, 0xb0, 0x60, 0xff)));
            }
        }
    }

    /// <summary>A golden enemy: twice as tough, gilded and glowing; worth a fortune (Farming).</summary>
    public class GoldenFoe : MonoBehaviour
    {
        SpriteRenderer[] _srs; EnemyController _e; float _last; bool _wild;
        /// <summary>It bleeds coins, and half dead it goes wild and slips away in a flash of gold.</summary>
        void Bleed(DamageInfo d)
        {
            if (!_e || _e.health.IsDead || Time.time < _last) return; _last = Time.time + 0.5f; if (GameAssets.I) Pickup.Drop(GameAssets.I.coinPrefab, transform.position); Motes.Burst(_e.Body, new Color(1f, 0.85f, 0.3f), 10, 3f);
            if (_wild || _e.health.hp * 2 > _e.health.maxHP) return; _wild = true; _e.Frenzy(20f); var wi = WorldInfo.Current; Vector2 me = transform.position;
            for (int i = 0; i < 12; i++) { Vector2 to = me + Random.insideUnitCircle.normalized * 4f; if (wi != null && !wi.Walkable(to) || !Walker.Open(to)) continue; Motes.Ring(me, new Color(1f, 0.85f, 0.3f), 24, 5f); transform.position = to; Motes.Ring(to, new Color(1f, 0.85f, 0.3f), 24, 5f); break; }
        }
        void Start()
        {
            var e = GetComponent<EnemyController>();
            if (e != null)
            {
                e.displayName = "DORADO: " + e.displayName;
                e.health.Init(e.health.maxHP * 2);
                e.coins *= 3; _e = e; e.health.Damaged += Bleed;
            }
            _srs = GetComponentsInChildren<SpriteRenderer>();
            LightGlow.Attach(transform, new Vector2(0, 0.8f), 2.4f, new Color(1f, 0.85f, 0.3f), 0.8f, true);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.8f, "¡ENEMIGO DORADO!", new Color(1f, 0.85f, 0.3f));
        }

        void LateUpdate()
        {
            float k = 0.75f + 0.25f * Mathf.Sin(Time.time * 5f);
            foreach (var sr in _srs) if (sr) { var c = sr.color; sr.color = new Color(1f, 0.82f * k + 0.18f, 0.35f * k, c.a); }
        }
    }

    /// <summary>A pillar of light over equipment of epic or legendary rarity, so it is never missed.</summary>
    public class LootBeam : MonoBehaviour
    {
        SpriteRenderer _sr;
        static Sprite _beam;
        Color _c;

        public static void Attach(Transform t, Color c, bool legendary)
        {
            if (_beam == null)
            {
                var tex = new Texture2D(4, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[4 * 32];
                for (int y = 0; y < 32; y++) for (int x = 0; x < 4; x++)
                    px[y * 4 + x] = new Color32(255, 255, 255, (byte)(255 * (1f - y / 31f) * (x == 0 || x == 3 ? 0.45f : 1f)));
                tex.SetPixels32(px); tex.Apply();
                _beam = Sprite.Create(tex, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0f), 8f);
            }
            var go = new GameObject("LootBeam");
            go.transform.SetParent(t, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = new Vector3(legendary ? 1.6f : 1.2f, legendary ? 2.2f : 1.6f, 1f);
            var b = go.AddComponent<LootBeam>();
            b._sr = go.AddComponent<SpriteRenderer>(); b._sr.sprite = _beam; b._sr.sortingOrder = 220; b._c = c;
            UIRoot.Popup((Vector2)t.position + Vector2.up * 1.2f, legendary ? "¡LEGENDARIO!" : "¡ÉPICO!", c);
            Sfx.Jingle("levelup");
        }

        void Update()
        {
            float k = 0.45f + 0.25f * Mathf.Sin(Time.time * 3f);
            _sr.color = new Color(_c.r, _c.g, _c.b, k);
        }
    }
}
