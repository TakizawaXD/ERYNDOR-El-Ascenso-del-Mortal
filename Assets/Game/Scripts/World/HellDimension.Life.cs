using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The second Hell (2026-12-25): a world of 300 × 220 cells in four circles, with weather, events and regions that change.
    ///  · loaded by nearness: the painted ground in pieces (Resources/HellGround) and what stands on it in sectors of 22 cells
    ///  · a volcano that breathes: Volcano goes from 0 (asleep) to 1 (eruption) and with it the quakes, geysers, bombs and the light
    ///  · the high flame and the low flame are its day and its night (the Earth's own clock)
    ///  · an event every couple of minutes: eruption, rain of ash, storm of fire, the ground that opens, a night of souls, an
    ///    invasion in three waves, a caravan, a lost soul, a passing portal
    ///  · heat: in the burning regions a bar rises; a stone of return, an altar of souls or a fireproof potion cool you
    ///  · a region calms down when its giant falls</summary>
    public partial class HellDimension
    {
        // ------------------------------------------------------------ nearness
        const int Sec = 22; const float Wake = 24f, Doze = 40f, ChunkWorld = 32f;
        class Sector { public Transform root; public Rect rect; public readonly List<Action> build = new List<Action>(); public int next; }
        readonly Dictionary<int, Sector> _sectors = new Dictionary<int, Sector>();
        readonly Dictionary<Vector2Int, SpriteRenderer> _chunks = new Dictionary<Vector2Int, SpriteRenderer>();
        Transform _into, _groundRoot; float _nextStream;
        public static int SectorsAwake { get { int n = 0; if (_root) foreach (var s in _root._sectors.Values) if (s.root && s.root.gameObject.activeSelf) n++; return n; } }
        public static int ChunksLoaded => _root ? _root._chunks.Count : 0;

        static float Gap(Rect r, Vector2 p) => Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), Mathf.Max(r.yMin - p.y, p.y - r.yMax));

        /// <summary>Something that will be made when the hero comes near.</summary>
        void Later(Vector2 at, Action make)
        {
            int i = Mathf.FloorToInt((at.x - Origin.x) / Sec), j = Mathf.FloorToInt((at.y - Origin.y) / Sec), k = j * 1000 + i;
            if (!_sectors.TryGetValue(k, out var s)) _sectors[k] = s = new Sector { rect = new Rect(Origin.x + i * Sec, Origin.y + j * Sec, Sec, Sec) };
            s.build.Add(make);
        }

        void Stream(Vector2 p, bool now)
        {
            int budget = now ? int.MaxValue : 14;
            foreach (var s in _sectors.Values)
            {
                float d = Gap(s.rect, p);
                if (d > Doze) { if (s.root && s.root.gameObject.activeSelf) s.root.gameObject.SetActive(false); continue; }
                if (d > Wake) continue;
                if (s.root == null) { s.root = new GameObject("Sector").transform; s.root.SetParent(transform, false); }
                if (!s.root.gameObject.activeSelf) s.root.gameObject.SetActive(true);
                if (s.next >= s.build.Count || budget <= 0) continue;
                _into = s.root;
                try { while (s.next < s.build.Count && budget-- > 0) s.build[s.next++](); } finally { _into = null; }
            }
            if (!now && Time.time < _nextStream) return;
            _nextStream = Time.time + 0.25f;
            int ci = Mathf.FloorToInt((p.x - Origin.x) / ChunkWorld), cj = Mathf.FloorToInt((Origin.y + _h - p.y) / ChunkWorld); bool one = false;
            for (int j = cj - 1; j <= cj + 1; j++)
                for (int i = ci - 1; i <= ci + 1; i++)
                {
                    var k = new Vector2Int(i, j); if (_chunks.ContainsKey(k) || i < 0 || j < 0 || one && !now) continue;
                    if (Gap(ChunkRect(k), p) > Wake) continue;
                    var sp = Resources.Load<Sprite>($"HellGround/hell_ground_{i}_{j}"); if (sp == null) continue;
                    var sr = Sprite("chunk", sp, ChunkRect(k).min, -100); sr.transform.SetParent(_groundRoot, true); if (_groundMat != null) sr.sharedMaterial = _groundMat; _chunks[k] = sr; one = true;
                }
            List<Vector2Int> gone = null;
            foreach (var kv in _chunks) if (Gap(ChunkRect(kv.Key), p) > Doze) (gone ??= new List<Vector2Int>()).Add(kv.Key);
            if (gone != null) foreach (var k in gone) { var sr = _chunks[k]; _chunks.Remove(k); if (sr == null) continue; var tex = sr.sprite ? sr.sprite.texture : null; Destroy(sr.gameObject); if (tex) Resources.UnloadAsset(tex); }
        }
        Rect ChunkRect(Vector2Int k) => new Rect(Origin.x + k.x * ChunkWorld, Origin.y + _h - (k.y + 1) * ChunkWorld, ChunkWorld, ChunkWorld);

        // ------------------------------------------------------------ regions
        static readonly Dictionary<char, int> Circle = new Dictionary<char, int>
        { ['A'] = 1, ['B'] = 1, ['C'] = 1, ['D'] = 2, ['I'] = 2, ['J'] = 2, ['H'] = 3, ['E'] = 3, ['F'] = 3, ['K'] = 4, ['N'] = 4, ['M'] = 4, ['G'] = 4, ['X'] = 1, ['Y'] = 2, ['V'] = 2, ['W'] = 2, ['Z'] = 3, ['U'] = 3, ['Q'] = 4 };
        static readonly string[] CircleNames = { "", "PRIMER CÍRCULO", "SEGUNDO CÍRCULO", "TERCER CÍRCULO", "EL FONDO DEL ABISMO" };
        static readonly int[] CircleLevel = { 45, 48, 52, 56, 62 };
        /// <summary>How deep a point of Hell is: the strength of its lords (Nature).</summary>
        public static int LevelAt(Vector2 p) => _root != null && Circle.TryGetValue(_root.RegionAt(p), out var c) ? CircleLevel[c] : CircleLevel[0];
        public static int LevelOf(char r) => Circle.TryGetValue(r, out var c) ? CircleLevel[c] : CircleLevel[0];
        public static char Region => _root != null ? _root._curRegion : '\0';
        public static char RegionOf(Vector2 p) => _root != null ? _root.RegionAt(p) : '\0';
        public static string RegionName(char r) => _root != null && _root._regionNames.TryGetValue(r, out var n) ? n : "";
        public static bool Known(char r) => GameManager.State != null && GameManager.State.Has("hell_reg_" + r);
        /// <summary>The giant of this region has fallen: it is a calmer place.</summary>
        public static bool Calm(char r) => GameManager.State != null && GameManager.State.Has("boss_H_" + r);
        static readonly HashSet<char> Burning_ = new HashSet<char> { 'K', 'E', 'N' };

        void Discover(char r, Vector2 at)
        {
            if (!_regionNames.TryGetValue(r, out var name)) return;
            var s = GameManager.State; bool first = s.Set("hell_reg_" + r); int me = s.level;
            UIRoot.TitleCard(name, Calm(r) ? "SU SEÑOR HA CAÍDO: LA REGIÓN RESPIRA" : CircleNames[Circle.TryGetValue(r, out var c) ? c : 0]);
            if (first) { Sfx.Play("discover", 0.7f); Progression.AddXP(40 + me * 6); Quests.Refresh(); GameManager.AutoSave(); }
        }

        // ------------------------------------------------------------ the breath of the volcano
        public static float Volcano { get; private set; }
        /// <summary>1 with the high flame (day), 0 with the low flame (night).</summary>
        public static float Flame { get; private set; } = 1f;
        /// <summary>0 cool .. 1 you burn.</summary>
        public static float Heat { get; private set; }
        float _boost, _nextBite, _lowSaid = -1f; 

        void Breathe(PlayerController p, Vector2 pp)
        {
            _boost = Mathf.MoveTowards(_boost, Now == Event.Eruption ? Power : 0f, Time.deltaTime * 0.25f);
            float calm = Calm('K') ? 0.45f : 1f; Volcano = Mathf.Clamp01((0.3f + 0.28f * Mathf.Sin(Time.time * 0.021f) + 0.14f * Mathf.Sin(Time.time * 0.057f)) * calm + _boost);
            float flame = 1f - DayNight.Darkness(DayNight.Clock); Flame = Mathf.MoveTowards(Flame, flame, Time.deltaTime * 0.2f); float low = Flame < 0.4f ? 1f : 0f;
            if (_lowSaid >= 0f && low != _lowSaid && !DevilEngaged) UIRoot.Toast(low > 0f ? "LA LLAMA BAJA: SALEN LOS ESPECTROS" : "LA LLAMA ALTA VUELVE A ARDER", 2.6f); _lowSaid = low;
            Temperature(p, pp); VolcanoMood();
        }
        public static void Cool(float by) => Heat = Mathf.Clamp01(Heat - by);
        static readonly string[] Moods = { "DORMIDO", "ACTIVO", "INESTABLE", "EN ERUPCIÓN" };
        /// <summary>0 asleep, 1 awake, 2 unstable, 3 erupting.</summary>
        public static int VolcanoState => Now == Event.Eruption && Power > 0.3f ? 3 : Volcano > 0.62f ? 2 : Volcano > 0.3f ? 1 : 0;
        public static string VolcanoName => Moods[VolcanoState]; int _mood = -1;
        void VolcanoMood() { int m = VolcanoState; if (m == _mood) return; if (_mood >= 0 && m > _mood && (_curRegion == 'K' || m == 3)) { UIRoot.Toast("MONTE IGNARATH: " + Moods[m], 2.2f); Sfx.Play("hell_rumble", 0.4f + 0.2f * m); CameraFollow.Shake(0.4f + 0.3f * m, 0.04f + 0.03f * m); } _mood = m; }

        Color SkyNow(Color region)
        {
            var c = Calm(_curRegion) ? Color.Lerp(region, new Color(1f, 0.96f, 0.95f), 0.5f) : region;
            c *= Mathf.Lerp(0.7f, 1f, Flame); c = Color.Lerp(c, new Color(1f, 0.66f, 0.5f), Volcano * 0.35f); if (Current != null && Current.sky) c = Color.Lerp(c, c * Current.tint * 1.12f, Power);
            c *= 1f - Gloom * (NearFlame(PlayerController.Current ? (Vector2)PlayerController.Current.transform.position : default) ? 0.45f : 0.85f); c = Color.Lerp(c, new Color(1f, 0.95f, 1f), _flash * 0.85f); c.a = 1f; return c;
        }

        static int Pain(int n) => n + (GameManager.State != null ? GameManager.State.level / 12 : 0);
        bool Rock(Vector2 at) { var c = Cell(at); return T(c.x, c.y) == 'c'; }
        /// <summary>Dry ground to stand on, with a little room.</summary>
        public static bool Dry(Vector2 at)
        {
            if (_root == null || !Contains(at)) return false;
            for (int i = 0; i < 5; i++) { var q = at + (i == 0 ? Vector2.zero : new Vector2(i < 3 ? (i == 1 ? 0.7f : -0.7f) : 0, i > 2 ? (i == 3 ? 0.7f : -0.7f) : 0)); if (_root.Rock(q) || InLava(q)) return false; }
            return true;
        }
        public static Vector2? DryNear(Vector2 around, float near, float far)
        {
            for (int i = 0; i < 70; i++) { Vector2 at = around + Random.insideUnitCircle.normalized * Random.Range(near, far); if (Dry(at) && RegionOf(at) != '#' && (DungeonAt(at) == null) == (DungeonAt(around) == null) && !Physics2D.OverlapCircle(at, 0.7f)) return at; }
            return null;
        }

        /// <summary>A warned blow of the land: the mark blinks, then the drawing falls or bursts and hurts whoever stayed (creatures too).</summary>
        IEnumerator Blow(Vector2 at, float r, float delay, int dmg, string fx, string sound, float scale = 1f, bool falls = false, string leaves = null)
        {
            var mark = Sprite("LandMark", _circle, at, -93); float s = r * 2f / (_circle.rect.width / _circle.pixelsPerUnit); mark.transform.localScale = new Vector3(s, s * 0.6f, 1); GameObject bomb = null;
            if (falls) { bomb = PackFx.Play("HellFx/bomba", at + new Vector2(5f, 14f), Color.white, scale * 1.4f, 14f, DayNightLighting.OverlayOrder + 2); if (bomb) { var an = bomb.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; } }
            for (float t = 0; t < delay; t += Time.deltaTime)
            {
                float k = t / delay; mark.color = new Color(1f, 0.3f, 0.1f, 0.12f + 0.38f * k * Mathf.PingPong(t * 7f, 1f) + 0.1f);
                if (bomb) bomb.transform.position = at + new Vector2(5f, 14f) * (1f - k * k); yield return null;
            }
            Destroy(mark.gameObject); if (bomb) Destroy(bomb);
            if (falls) { PackFx.Play("GiantFx/dragon_meteor", at + Vector2.down * 0.3f, Color.white, scale * 0.8f, 16f, 91); CameraFollow.Shake(0.22f, 0.07f); } else PackFx.Play(fx, at, Color.white, scale, 12f, 40);
            WoodsGame.Motes.Burst(at, new Color(1f, 0.55f, 0.2f), 14, 3f); Sfx.PlayAt(sound, at, 0.7f);
            var p = PlayerController.Current; if (p && Vector2.Distance(p.Body, at) < r + 0.25f) Hurt(p.health, Pain(dmg), 3f);
            foreach (var e in new List<EnemyController>(EnemyController.Active)) if (e != null && !e.isBoss && !e.health.IsDead && ((Vector2)e.transform.position - at).sqrMagnitude < r * r) e.health.Damage(new DamageInfo { amount = Pain(dmg) * 2, knockback = 4f, direction = ((Vector2)e.transform.position - at).normalized, source = Team.Player });
            if (leaves != null) Pickup.DropMat(leaves, at, 1);
        }

        // ------------------------------------------------------------ events (the table and the weather: HellDimension.Weather.cs)
        public static Event Now { get; private set; }
        public static EventDef Current { get; private set; }
        public static Vector2? EventPlace { get; private set; }
        float _nextEvent, _endEvent, _tick; int _wave; readonly List<EnemyController> _foes = new List<EnemyController>(); GameObject _guest;

        /// <summary>Starts an event now (the schedule, tests and captures).</summary>
        public static bool Begin(Event e) => _root != null && _root.BeginEvent(e);
        bool BeginEvent(Event e)
        {
            StopEvent(false); var p = PlayerController.Current; if (p == null || e == Event.None) return false; Vector2 me = p.transform.position;
            if (e == Event.Caravan || e == Event.LostSoul || e == Event.Portal)
            {
                var at = DryNear(me, 6f, 12f) ?? DryNear(me, 3f, 16f); if (at == null) return false; EventPlace = at;
                if (e == Event.Caravan) _guest = HellPerson.Spawn(transform, "mercader", at.Value, true).gameObject;
                else if (e == Event.Portal) _guest = HellRift.Wanderer(transform, at.Value).gameObject;
                else { _guest = HellPerson.Soul(transform, at.Value).gameObject; for (int i = 0; i < 4; i++) Foe(at.Value, 1.5f, 4f, i == 0 ? EnemyRank.Elite : EnemyRank.Normal); }
            }
            Now = e; foreach (var d in Events) if (d.e == e) Current = d; _began = Time.time; Power = 0f; _recent.Add(e); if (_recent.Count > 5) _recent.RemoveAt(0); _endEvent = Time.time + Current.seconds; _tick = Time.time + 2f; _wave = 0;
            UIRoot.TitleCard(Current.name, Current.line); if (Current.sky) StartCoroutine(Omens(me)); Sfx.Play(e == Event.Eruption ? "hell_eruption" : e == Event.Caravan || e == Event.LostSoul || e == Event.Portal ? "discover" : "hell_rumble", 0.9f);
            if (e == Event.Eruption) { CameraFollow.Shake(2.2f, 0.1f); StartCoroutine(Column()); } else if (e == Event.Cracks) CameraFollow.Shake(1.5f, 0.08f);
            return true;
        }
        /// <summary>The warning: bells, the lamps of the shelters, and where the nearest roof is.</summary>
        IEnumerator Omens(Vector2 me)
        {
            HellBell.Toll(); yield return new WaitForSeconds(3.2f); if (Current == null || !Current.sky || DungeonAt(me) != null) yield break; var p = PlayerController.Current; var roof = p ? NearestRoof(p.transform.position) : null;
            if (roof != null && !Sheltered && (!string.IsNullOrEmpty(Current.hurt) || Harsh || Current.rate > 0f)) UIRoot.Toast(roof, 4f);
        }
        void StopEvent(bool say)
        {
            if (Now != Event.None && say) { if (Current.sky) Aftermath(Current, PlayerController.Current ? (Vector2)PlayerController.Current.transform.position : Entry); else UIRoot.Toast("TERMINA: " + Current.name, 2f); }
            Now = Event.None; Current = null; EventPlace = null; _foes.Clear(); if (_guest) Destroy(_guest); _guest = null; _nextEvent = Time.time + Random.Range(EventGap.x, EventGap.y);
        }
        /// <summary>A soul of the event was saved or its danger beaten.</summary>
        void WinEvent(string what, int souls, int coins)
        {
            var s = GameManager.State; coins += s.level * 5; s.coins += coins; Progression.AddXP(150 + s.level * 14); s.eventsWon++; Souls_(souls, PlayerController.Current.transform.position); s.Set("hell_ev_" + Now);
            UIRoot.TitleCard(what, $"+{coins} MONEDAS · {souls} ALMAS · EXPERIENCIA"); Sfx.Play("victory", 0.7f); StopEvent(false); Quests.Refresh(); GameManager.AutoSave();
        }
        public static void Souls_(int n, Vector2 at) { if (n > 0) Pickup.GrantOrDrop("alma_perdida", n, at); }

        static readonly string[] Weak = { "ImpBlade", "Hellhound", "HellBat", "DemonAsh" }, Strong = { "HellKnightSpear", "DemonAxeWar", "HellWarlockWar", "HellMinotaur", "ImpBladeWar", "DemonGreatWar" }, Ghosts = { "WispWraith", "DemonWraith" };
        EnemyController Foe(Vector2 around, float near, float far, EnemyRank rank, string[] table = null)
        {
            if (!SpawnDirector.Enabled) return null; var at = DryNear(around, near, far); if (at == null) return null; var a = GameAssets.I; int c = Circle.TryGetValue(_curRegion, out var q) ? q : 1; table ??= Random.value < 0.25f + c * 0.13f ? Strong : Weak; GameObject pf = null;
            for (int i = 0; i < 6 && pf == null; i++) pf = a.EnemyPrefab(table[Random.Range(0, table.Length)]); if (pf == null) return null;
            var e = Instantiate(pf, at.Value, Quaternion.identity, transform).GetComponent<EnemyController>(); e.spawned = true; e.Setup(rank, 9, true); e.activeAt = ActiveTime.Always; e.aggroRange *= 1.6f; e.gameObject.AddComponent<HellBrain>(); Fx.Spawn(FxKind.Summon, at.Value); _foes.Add(e); return e;
        }
        int Alive() { int n = 0; foreach (var e in _foes) if (e != null && !e.health.IsDead) n++; return n; }

        void TickEvents(PlayerController p, Vector2 pp, bool safe)
        {
            bool quiet = DevilEngaged || DungeonAt(pp) != null || BossNear(pp);
            Weather(p, pp, quiet);
            if (Now == Event.None) { if (!quiet && SpawnDirector.Enabled && Time.time > _nextEvent) BeginEvent(Pick()); return; }
            if (Time.time > _endEvent) { StopEvent(true); return; }
            if (quiet || Time.time < _tick) return; _tick = Time.time + 1f;
            switch (Now)
            {
                case Event.SoulNight: _tick = Time.time + 5f; if (Alive() < 5) for (int i = 0; i < 2; i++) { var g = Foe(pp, 5f, 9f, EnemyRank.Normal, Ghosts); if (g) g.gameObject.AddComponent<SoulCarrier>(); } break;
                case Event.Invasion:
                    if (Alive() > 0) break; if (_wave == 3) { WinEvent("INVASIÓN RECHAZADA", 6, 200); break; }
                    _wave++; for (int i = 0; i < 3 + _wave * 2; i++) Foe(pp, 6f, 11f, _wave == 3 && i == 0 ? EnemyRank.Champion : Random.value < 0.2f ? EnemyRank.Elite : EnemyRank.Normal);
                    if (Alive() == 0) { _wave--; break; } UIRoot.Toast($"OLEADA {_wave} DE 3", 2f); Sfx.Play("boss_roar", 0.5f); break;
                case Event.LostSoul: if (_guest && Alive() == 0 && Vector2.Distance(pp, _guest.transform.position) < 5f) WinEvent("EL ALMA ESTÁ A SALVO", 4, 80); break;
            }
        }
        bool BossNear(Vector2 pp) { foreach (var b in _giants) if (b != null && !b.health.IsDead && b.Engaged && ((Vector2)b.transform.position - pp).sqrMagnitude < 400f) return true; return false; }

        /// <summary>The column of smoke of an eruption, over the crater.</summary>
        IEnumerator Column()
        {
            for (float t = 0; Now == Event.Eruption && t < 60f; t += 0.35f)
            {
                var p = PlayerController.Current; if (_volcanoAt != Vector2.zero && p && Vector2.Distance(p.transform.position, _volcanoAt) < 30f)
                { var g = PackFx.Play("HellFx/humo", _volcanoAt + new Vector2(Random.Range(-1.4f, 1.4f), 12f + Random.value * 3f), Color.white, 1.5f + Random.value, 4f, DayNightLighting.OverlayOrder + 1); if (g) g.AddComponent<Drift>().v = new Vector2(0.5f, 1.6f); }
                yield return new WaitForSeconds(0.35f);
            }
        }
        class Drift : MonoBehaviour { public Vector2 v; void Update() => transform.position += (Vector3)(v * Time.deltaTime); }

        // ------------------------------------------------------------ giants of the open land
        readonly List<EnemyController> _giants = new List<EnemyController>(); Vector2 _volcanoAt; readonly Dictionary<char, Vector2> _lairs = new Dictionary<char, Vector2>();
        public static IReadOnlyList<EnemyController> Giants => _root ? _root._giants : new List<EnemyController>();
        public static int GiantsDown { get { int n = 0; foreach (var r in "KEM") if (Calm(r)) n++; return n; } }
        /// <summary>Where the giant of a region lives.</summary>
        public static Vector2? Lair(char r) => _root != null && _root._lairs.TryGetValue(r, out var v) ? v : (Vector2?)null;

        void SpawnGiant(GameAssets a, char region, string type, Vector2 at, string title)
        {
            _lairs[region] = at; string flag = "boss_H_" + region; if (GameManager.State.Has(flag)) return;
            var pf = a.EnemyPrefab(type); if (pf == null) { Debug.LogWarning("[Hell] missing giant " + type); return; }
            var go = Instantiate(pf, at, Quaternion.identity, transform); go.name = title; var e = go.GetComponent<EnemyController>();
            e.isBoss = true; e.bossFlag = flag; e.displayName = title; e.typeId = type; e.maxHP = 150; e.damage = 5; e.rangedDamage = 4; e.aggroRange = 9f; e.xpReward = 180; e.coins = 220; e.knockbackResist = 0.95f; e.activeAt = ActiveTime.Always; e.potionChance = 1f;
            e.health.invulnerableAfterHit = 0.15f; e.health.Init(e.maxHP); go.AddComponent<HellBrain>().devil = true; _giants.Add(e);
        }

        /// <summary>The secret master: the first of all summoners, behind the door the three giants kept shut.</summary>
        void SpawnFirst(GameAssets a, Vector2 at, string title)
        {
            if (GameManager.State.Has("boss_HQ")) return; var pf = a.EnemyPrefab("Summoner") ?? a.summonerPrefab; if (pf == null) { Debug.LogWarning("[Hell] missing the Summoner's prefab"); return; }
            var go = Instantiate(pf, at, Quaternion.identity, transform); go.name = title; var e = go.GetComponent<EnemyController>(); if (e == null) { Destroy(go); return; }
            e.isBoss = true; e.bossFlag = "boss_HQ"; e.displayName = title; e.maxHP = 190; e.damage = 5; e.rangedDamage = 5; e.aggroRange = 10f; e.xpReward = 260; e.coins = 400; e.activeAt = ActiveTime.Always; e.health.Init(e.maxHP);
            go.transform.localScale *= 1.12f; foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>()) if (sr.name == "Sprite" || sr.gameObject == go) sr.color = new Color(1f, 0.78f, 0.5f); _giants.Add(e);
        }

        // ------------------------------------------------------------ map
        static Texture2D _map, _mapFog; static string _mapKey;
        /// <summary>The painted map with what you have not seen in the dark (Rect: what it covers).</summary>
        public static Texture2D MapTexture()
        {
            if (_map == null) _map = Resources.Load<Texture2D>("HellGround/map"); if (_map == null || _root == null) return _map;
            string key = ""; foreach (var r in Circle.Keys) if (Known(r)) key += r; if (_mapFog != null && key == _mapKey) return _mapFog;
            Color32[] px; try { px = _map.GetPixels32(); } catch { return _map; }
            int w = _map.width, h = _map.height; if (_mapFog == null) _mapFog = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; _mapKey = key; var h_ = _root;
            for (int y = 0; y < h; y++)
            {
                var row = h_._reg[Mathf.Clamp(h_._h - 1 - y * h_._h / h, 0, h_._h - 1)];
                for (int x = 0; x < w; x++) { char r = row[Mathf.Min(row.Length - 1, x * h_._w / w)]; if (r != '#' && key.IndexOf(r) >= 0) continue; int i = y * w + x; var c = px[i]; byte g = (byte)((c.r + c.g + c.b) / 12 + 14); px[i] = ((x + y) & 1) == 0 ? new Color32((byte)(g + 8), g, (byte)(g + 4), 255) : new Color32(g, (byte)(g - 6), g, 255); }
            }
            _mapFog.SetPixels32(px); _mapFog.Apply(); return _mapFog;
        }
        public static Rect OpenMap => new Rect(Origin.x, Origin.y, _overW, H);
        public struct Place { public string kind, name; public Vector2 at; public char region; }
        readonly List<Place> _places = new List<Place>();
        public static IReadOnlyList<Place> Places => _root ? _root._places : new List<Place>();
        public static IEnumerable<(string id, Vector2 at)> Stones { get { if (_root) foreach (var kv in _root._waystones) yield return (kv.Key, kv.Value); } }
        public static IEnumerable<(string id, string name, Vector2 at)> Dungeons { get { if (_root) foreach (var d in _root._dungeons.Values) yield return (d.id, d.name, d.entrance); } }
        void Mark(string kind, string name, Vector2 at) => _places.Add(new Place { kind = kind, name = name, at = at, region = RegionAt(at) });
    }

    /// <summary>A spectre with a soul inside: it lets it go when it falls.</summary>
    public class SoulCarrier : MonoBehaviour
    {
        EnemyController _e; bool _done; void Start() => _e = GetComponent<EnemyController>();
        void Update() { if (_done || _e == null || !_e.health.IsDead) return; _done = true; Pickup.DropMat("alma_perdida", transform.position, 1); }
    }
}
