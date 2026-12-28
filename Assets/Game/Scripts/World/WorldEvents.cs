using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>World events and the signs of each world (v2.0), so that no two games are alike.
    /// Every game has a seed (PlayerState.worldSeed): it picks the two signs the world was born under (lasting rules), the
    /// season it starts in and what happens each day and each night. Events with a place are marked on the map.</summary>
    public class WorldEvents : MonoBehaviour
    {
        public enum Kind { None, BloodMoon, StarFall, Meteors, Horde, Caravan, Champion, Eclipse, GhostFog, GoldenHarvest, Storm }

        public class Def { public Kind kind; public string name, line; public bool night, day; public float minutes; public Color tint; }
        static readonly Def[] Defs =
        {
            new Def { kind = Kind.BloodMoon, name = "LUNA DE SANGRE", line = "Los monstruos se multiplican, y su botín vale el doble", night = true, minutes = 9, tint = new Color(1f, 0.55f, 0.55f, 0.75f) },
            new Def { kind = Kind.StarFall, name = "LLUVIA DE ESTRELLAS", line = "Caen fragmentos de plata del cielo: búscalos", night = true, minutes = 6, tint = new Color(0.85f, 0.9f, 1.15f, 0.6f) },
            new Def { kind = Kind.Meteors, name = "LLUVIA DE METEOROS", line = "¡Corre! Arrasan el suelo, pero traen hierro y obsidiana", day = true, night = true, minutes = 4, tint = new Color(1.1f, 0.85f, 0.7f, 0.6f) },
            new Def { kind = Kind.Horde, name = "LA HORDA", line = "Un ejército viene a por ti: resiste sus tres oleadas", day = true, night = true, minutes = 8, tint = new Color(1f, 0.9f, 0.85f, 0.35f) },
            new Def { kind = Kind.Caravan, name = "CARAVANA ASALTADA", line = "Mira el mapa: rescátala antes de que sea tarde", day = true, minutes = 12, tint = new Color(1, 1, 1, 0) },
            new Def { kind = Kind.Champion, name = "UN CAMPEÓN ERRANTE", line = "Una bestia de leyenda ronda cerca. Está en el mapa", day = true, night = true, minutes = 12, tint = new Color(1, 1, 1, 0) },
            new Def { kind = Kind.Eclipse, name = "ECLIPSE", line = "El sol se apaga y despiertan los monstruos de élite", day = true, minutes = 6, tint = new Color(0.45f, 0.42f, 0.62f, 0.9f) },
            new Def { kind = Kind.GhostFog, name = "NIEBLA DE LOS PERDIDOS", line = "Los muertos caminan en la niebla. Dejan ectoplasma", night = true, minutes = 8, tint = new Color(0.78f, 1f, 0.92f, 0.6f) },
            new Def { kind = Kind.GoldenHarvest, name = "COSECHA DORADA", line = "La tierra bendice los huertos: todo crece el triple", day = true, minutes = 12, tint = new Color(1.08f, 1.02f, 0.82f, 0.6f) },
            new Def { kind = Kind.Storm, name = "TORMENTA ARCANA", line = "Los rayos buscan los árboles: aléjate del bosque", day = true, night = true, minutes = 6, tint = new Color(0.8f, 0.78f, 1.05f, 0.6f) },
        };

        /// <summary>The signs a world is born under: two of them for the whole game.</summary>
        public static readonly (string name, string text)[] Signs =
        {
            ("TIERRA FÉRTIL", "los huertos crecen la mitad más rápido"), ("SANGRE ANTIGUA", "enemigos con +20% de vida y +25% de experiencia"),
            ("EDAD DE ORO", "+25% de monedas"), ("CIELO ROTO", "los eventos ocurren mucho más a menudo"),
            ("PAZ FRÁGIL", "menos monstruos en los caminos, pero más campeones"), ("NOCHES LARGAS", "de noche acechan muchos más monstruos"),
            ("AGUAS VIVAS", "la pesca pica mucho antes"), ("TIERRA DE REYES", "los jefes tienen +15% de vida y dan el doble de experiencia"),
        };

        static PlayerState S => GameManager.State;
        public static int Seed
        {
            get
            {
                if (S == null) return 1;
                if (S.worldSeed == 0) S.worldSeed = Random.Range(1, 999999);
                return S.worldSeed;
            }
        }
        public static int SignA => Seed % Signs.Length;
        public static int SignB => (SignA + 1 + Seed / 13 % (Signs.Length - 1)) % Signs.Length;
        public static bool Sign(int i) => S != null && S.worldSeed != 0 && (SignA == i || SignB == i);

        public static float CropMul => (Sign(0) ? 1.5f : 1f) * (Now == Kind.GoldenHarvest ? 3f : 1f);
        public static float FoeLife(bool boss) => boss ? (Sign(7) ? 1.15f : 1f) : (Sign(1) ? 1.2f : 1f);
        public static float FoeXp(bool boss) => boss ? (Sign(7) ? 2f : 1f) : (Sign(1) ? 1.25f : 1f);
        public static float CoinMul => (Sign(2) ? 1.25f : 1f) * (Now == Kind.BloodMoon ? 2f : 1f);
        public static float FishMul => Sign(6) ? 0.6f : 1f;
        public static int ExtraFoes(bool night) => (Now == Kind.BloodMoon ? 6 : Now == Kind.GhostFog || Now == Kind.Eclipse ? 3 : 0) + (night && Sign(5) ? 3 : 0) - (Sign(4) ? 1 : 0);
        public static float SpawnTime => Now == Kind.BloodMoon ? 0.35f : Now == Kind.Eclipse || Now == Kind.GhostFog ? 0.6f : 1f;
        public static float EliteExtra => (Now == Kind.Eclipse ? 0.4f : 0f) + (Sign(4) ? 0.05f : 0f);

        public static Kind Now { get; private set; }
        public static Def Current { get; private set; }
        public static Color Tint => Current != null ? Current.tint : new Color(1, 1, 1, 0);
        /// <summary>Where the event is, when it has a place.</summary>
        public static Vector2? Place { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<WorldEvents>() != null) return;
            var go = new GameObject("WorldEvents"); DontDestroyOnLoad(go); go.AddComponent<WorldEvents>();
        }

        /// <summary>What this half day brings in this world (the same every time for the same seed).</summary>
        public static Kind Planned(int seed, int day, bool night, bool restless = false)
        {
            if (day <= 1 && !night) return Kind.None;                              // the first day is quiet
            var r = new System.Random(seed * 7919 + day * 104729 + (night ? 31 : 0));
            if (r.NextDouble() > (restless ? 0.95 : 0.62)) return Kind.None;
            var can = new List<Kind>();
            foreach (var d in Defs) if (night ? d.night : d.day) can.Add(d.kind);
            return can[r.Next(can.Count)];
        }

        PlayerState _state; string _slot = ""; float _startAt, _endAt, _tick; int _wave; bool _told;
        readonly List<EnemyController> _foes = new List<EnemyController>();
        readonly List<GameObject> _props = new List<GameObject>();

        void Update()
        {
            var p = PlayerController.Current; var wi = WorldInfo.Current;
            if (S == null || p == null || wi == null || LevelInfo.Current == null) { if (Now != Kind.None) Stop(false); _slot = ""; return; }
            if (S != _state) { Stop(false); _state = S; _slot = ""; _told = S.signsTold; }
            if (GameManager.Paused || GameManager.Ended || !wi.IsWorld) return;
            int seed = Seed;
            if (!_told && Time.timeSinceLevelLoad > 9f && Interior.Current == null)
            {
                _told = S.signsTold = true;
                UIRoot.TitleCard($"{Signs[SignA].name} Y {Signs[SignB].name}", "ESTE MUNDO NACIÓ BAJO DOS SIGNOS (MÍRALOS EN EL DIARIO)");
            }
            string slot = S.day + (DayNight.IsNight ? "n" : "d") + seed;
            if (slot != _slot) { _slot = slot; _startAt = Time.time + Random.Range(40f, 150f); }
            bool quiet = !SpawnDirector.Enabled || Interior.Current != null || WorldInfo.PlayerUnderground || Beyond.Inside || RealmCity.PlayerInside || BossArena.Fighting != null || CastleKeeps.Near(p.transform.position) != null;
            if (Now == Kind.None)
            {
                if (quiet || Time.time < _startAt || S.lastEvent == slot) return;
                var k = Planned(seed, S.day, DayNight.IsNight, Sign(3));
                S.lastEvent = slot;
                if (k != Kind.None) Begin(k);
                return;
            }
            if (Time.time > _endAt) { Stop(true); return; }
            if (!quiet && Time.time > _tick) Tick(p, wi);
        }

        /// <summary>Starts an event now (tests and the schedule).</summary>
        public void Begin(Kind k)
        {
            Stop(false);
            var p = PlayerController.Current; if (p == null) return;
            foreach (var d in Defs) if (d.kind == k) Current = d;
            Now = k; _wave = 0; _endAt = Time.time + Current.minutes * 60f; _tick = Time.time + 4f;
            if (k == Kind.Caravan || k == Kind.Champion)
            {
                var at = Spot(p.transform.position, 26f, 46f); if (at == null) { Now = Kind.None; Current = null; return; }
                Place = at; if (k == Kind.Caravan) Wagon(at.Value);
            }
            if (k == Kind.GhostFog && WeatherSystem.Current) WeatherSystem.Current.SetSky(WeatherSystem.Sky.Fog);
            if (k == Kind.Storm && WeatherSystem.Current) WeatherSystem.Current.SetSky(WeatherSystem.Sky.Storm);
            UIRoot.TitleCard(Current.name, Current.line.ToUpperInvariant());
            Sfx.Play(k == Kind.GoldenHarvest || k == Kind.StarFall ? "discover" : "boss_phase", 0.6f);
        }

        void Stop(bool say)
        {
            if (Now != Kind.None && say) UIRoot.Toast("TERMINA: " + Current.name, 2.4f);
            Now = Kind.None; Current = null; Place = null; _foes.Clear();
            foreach (var g in _props) if (g) Destroy(g, say ? 30f : 0f);
            _props.Clear();
        }

        void Win(string what, int coins, int xp, string mat, int n)
        {
            coins += S.level * 4; S.coins += coins; Progression.AddXP(xp + S.level * 12);
            S.eventsWon++;
            Pickup.GrantOrDrop(mat, n, PlayerController.Current.transform.position);
            UIRoot.TitleCard(what, $"+{coins} MONEDAS · EXPERIENCIA · {CraftDB.Get(mat).name.ToUpperInvariant()} X{n}");
            Sfx.Play("victory", 0.7f); Stop(false); GameManager.AutoSave();
        }

        static Vector2? Spot(Vector2 around, float near, float far)
        {
            var wi = WorldInfo.Current;
            for (int i = 0; i < 60; i++)
            {
                Vector2 at = around + Random.insideUnitCircle.normalized * Random.Range(near, far);
                if (at.x < 4 || at.x > wi.surfaceWidth - 4 || !wi.Walkable(at) || !wi.Walkable(at + Vector2.up) || !wi.Walkable(at + Vector2.right) || !wi.Walkable(at + Vector2.left)) continue;
                if (wi.TownAt(at) != null || CastleKeeps.Near(at) != null || Physics2D.OverlapCircle(at, 1.3f) != null) continue;
                return at;
            }
            return null;
        }

        EnemyController Foe(Vector2 around, float near, float far, EnemyRank rank)
        {
            var wi = WorldInfo.Current; var at = Spot(around, near, far); if (at == null) return null;
            if (!SpawnDirector.Table.TryGetValue(wi.RegionAt(at.Value), out var t)) return null;
            var list = DayNight.IsNight || t.day.Length == 0 ? t.night : t.day; if (list.Length == 0) return null;
            var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(list[Random.Range(0, list.Length)]) : null; if (pf == null) return null;
            var e = Instantiate(pf, at.Value, Quaternion.identity).GetComponent<EnemyController>();
            e.spawned = true; e.Setup(rank, S.Threat, DayNight.IsNight); _foes.Add(e);
            return e;
        }

        int Alive() { int n = 0; foreach (var e in _foes) if (e != null && !e.health.IsDead) n++; return n; }

        void Tick(PlayerController p, WorldInfo wi)
        {
            _tick = Time.time + 1f;
            Vector2 me = p.transform.position;
            switch (Now)
            {
                case Kind.Meteors:
                    _tick = Time.time + Random.Range(1.6f, 3.6f);
                    if (wi.TownAt(me) == null) StartCoroutine(Meteor(me + Random.insideUnitCircle * 5.5f, true)); break;
                case Kind.StarFall:
                    _tick = Time.time + Random.Range(9f, 16f); StartCoroutine(Meteor(me + Random.insideUnitCircle * 6f, false)); break;
                case Kind.Storm:
                    _tick = Time.time + Random.Range(3f, 7f);
                    if (wi.TownAt(me) == null) TerrainFx.Lightning(me + Random.insideUnitCircle.normalized * Random.Range(2.5f, 7f), 2 + S.level / 8, Team.Enemy); break;
                case Kind.Horde:
                    if (Alive() > 0 || wi.TownAt(me) != null) break;
                    if (_wave == 3) { Win("HAS ROTO LA HORDA", 60, 120, "hierro", 4); break; }
                    _wave++; int n = 3 + _wave + S.Threat / 3;
                    for (int i = 0; i < n; i++) Foe(me, 9f, 13f, _wave == 3 && i == 0 ? EnemyRank.Champion : Random.value < 0.15f ? EnemyRank.Elite : EnemyRank.Normal);
                    if (Alive() == 0) { _wave--; _tick = Time.time + 5f; break; }
                    UIRoot.Toast($"OLEADA {_wave} DE 3", 2f); Sfx.Play("boss_roar", 0.4f); break;
                case Kind.Caravan:
                case Kind.Champion:
                    if (Place == null || Vector2.Distance(me, Place.Value) > 15f && _wave == 0) break;
                    if (_wave == 0)
                    {
                        if (Now == Kind.Caravan) for (int i = 0; i < 5; i++) Foe(Place.Value, 2f, 5f, i == 0 ? EnemyRank.Elite : EnemyRank.Normal);
                        else { var c = Foe(Place.Value, 0f, 3f, EnemyRank.Champion); if (c != null) { c.transform.localScale *= 1.35f; c.health.Init(Mathf.RoundToInt(c.health.maxHP * 1.6f)); } }
                        if (Alive() > 0) { _wave = 1; UIRoot.Toast(Now == Kind.Caravan ? "¡SALVA LA CARAVANA!" : "¡AHÍ ESTÁ EL CAMPEÓN!", 2f); }
                    }
                    else if (Alive() == 0) Win(Now == Kind.Caravan ? "CARAVANA A SALVO" : "EL CAMPEÓN HA CAÍDO", Now == Kind.Caravan ? 90 : 70, 110, Now == Kind.Caravan ? "tela" : "plata", Now == Kind.Caravan ? 6 : 3);
                    break;
                case Kind.GhostFog: if (Random.value < 0.012f) Pickup.DropMat("ectoplasma", me + Random.insideUnitCircle * 4f, 1); break;
            }
        }

        void Wagon(Vector2 at)
        {
            var root = new GameObject("Caravan"); root.transform.position = at; _props.Add(root);
            foreach (var (n, o) in new[] { ("Homestead/mueble_crate", new Vector2(0, 0)), ("Homestead/mueble_sacks", new Vector2(1.6f, 0.4f)), ("Homestead/mueble_barrel", new Vector2(-1.4f, 0.3f)) })
            {
                var sp = SouthLands.Art(n); if (sp.Length > 0) CastleKeeps.Put(root.transform, sp[0], at + o, new Vector2(0.9f, 0.5f), 0.25f);
            }
            LightGlow.Attach(root.transform, new Vector2(0, 0.6f), 3.5f, new Color(1f, 0.7f, 0.35f), 0.8f, true);
        }

        /// <summary>A stone from the sky: its shadow warns first; meteors hurt, burn and leave ore, stars only leave silver.</summary>
        System.Collections.IEnumerator Meteor(Vector2 at, bool harm)
        {
            var wi = WorldInfo.Current; if (!wi.Walkable(at)) yield break;
            var go = new GameObject("FallingStar"); var sr = go.AddComponent<SpriteRenderer>();
            var art = TerrainFx.Art(harm ? "fire_anim_48x48" : "holy_anim_48x48"); if (art.Length == 0) { Destroy(go); yield break; }
            sr.sortingOrder = DayNightLighting.OverlayOrder + 3;
            var sh = new GameObject("Shadow").AddComponent<SpriteRenderer>(); sh.sprite = MapIcons.Get(MapIcons.Icon.Dot); sh.color = new Color(0, 0, 0, 0.45f); sh.sortingOrder = -40; sh.transform.position = at;
            const float T = 1.25f;
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float k = t / T; sr.sprite = art[(int)(t * 14f) % Mathf.Max(1, art.Length / 2)];
                go.transform.position = at + new Vector2(4f, 11f) * (1f - k * k); go.transform.localScale = Vector3.one * 0.7f;
                sh.transform.localScale = new Vector3(4f, 2.2f, 1f) * (0.4f + k * 0.8f);
                yield return null;
            }
            Destroy(go); Destroy(sh.gameObject);
            if (harm)
            {
                WeaponFx.ElementBurst(at, Element.Fire, 1.3f); TerrainFx.Crack(at, 1f); CameraFollow.Shake(0.25f, 0.1f);
                foreach (var c in Physics2D.OverlapCircleAll(at, 1.3f))
                {
                    var h = c.GetComponentInParent<Health>(); if (h == null || h.IsDead) continue;
                    h.Damage(new DamageInfo { amount = 3 + S.level / 6, direction = ((Vector2)h.transform.position - at).normalized, knockback = 4f, source = h.GetComponent<PlayerController>() ? Team.Enemy : Team.Player });
                }
                if (Random.value < 0.6f) Pickup.DropMat(Random.value < 0.7f ? "hierro" : "obsidiana", at, 1);
            }
            else { Sfx.PlayAt("discover", at, 0.4f); Fx.Spawn(FxKind.Sparkle, at); Pickup.DropMat("plata", at, 1); }
        }
    }
}
