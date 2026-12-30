using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Every kind of creature makes a place its own (user, 2026-12-26: "no reutilizar cuevas genéricas"): webs, cocoons and eggs; damp caverns of glowing mushrooms; burrows;
    /// ice, slag, nests, ossuaries, camps... Sixteen themes, each with its ground, its centrepiece, its things, its light, something to break or to search, and two or three of its own living in it.
    /// The land is divided in squares; a few hold a den, always the same ones in the same place. They are set up when you come near and put away when you leave.</summary>
    public class Dens : MonoBehaviour
    {
        public const int Side = 26; const float Near = 24f, Far = 36f;
        public class Theme { public string id, name; public string[] kinds; public Color light; public LiveGround.Kind? ground; public string mat = ""; public string say = ""; public bool wet; }
        static Theme T(string id, string name, Color light, LiveGround.Kind? ground, string mat, string say, params string[] kinds) => new Theme { id = id, name = name, light = light, ground = ground, mat = mat, say = say, kinds = kinds };
        public static readonly Dictionary<string, Theme> All = new Dictionary<string, Theme>();
        static Dens()
        {
            void A(Theme t) => All[t.id] = t;
            A(T("aranas", "NIDO DE TEJEDORAS", new Color(0.7f, 0.75f, 1f), LiveGround.Kind.Web, "tela", "Algo envuelto en seda todavía se mueve.", "TejedoraTumbas")); A(T("cristal", "GEODA HABITADA", new Color(0.7f, 0.6f, 1f), LiveGround.Kind.Web, "cristal", "Los hilos cortan como vidrio.", "AranaCristal"));
            A(T("hongos", "CAVERNA DE ESPORAS", new Color(0.45f, 1f, 0.75f), LiveGround.Kind.Spores, "seta_roja", "Huele dulce. No respires hondo.", "Micelio")); A(T("tuneles", "MADRIGUERA", new Color(1f, 0.8f, 0.5f), LiveGround.Kind.Hole, "hierro", "La tierra está recién removida.", "GusanoArena", "RataGigante", "EscorpionTitan", "Bat"));
            A(T("hielo", "GUARIDA HELADA", new Color(0.55f, 0.85f, 1f), LiveGround.Kind.Ice, "cristal", "Hay presas congeladas de pie.", "AcechadorGlacial", "Abominable", "SierpeEscarcha", "MamutHelado", "OrcFrost")); A(T("igneo", "FOSO DE BRASAS", new Color(1f, 0.5f, 0.15f), LiveGround.Kind.Fire, "ceniza", "La piedra está caliente bajo las botas.", "BestiaObsidiana", "BerserkerMagma", "VerdugoBrasas", "LavaGolem", "FlameSkull"));
            A(T("manada", "CUBIL DE LA MANADA", new Color(0.95f, 0.85f, 0.6f), null, "cuero", "Huesos roídos, y pelo en las zarzas.", "LoboSarnoso", "Werewolf", "WolfWarrior", "Carronera", "PanteraSombra", "OsoGuerra")); A(T("nido", "NIDAL", new Color(1f, 0.9f, 0.5f), null, "huevo", "Los huevos están tibios.", "AvispaDorada", "RaptorRojo", "MantisCerezo", "Escarabajo", "Basilisco"));
            A(T("osario", "OSARIO", new Color(0.55f, 1f, 0.6f), null, "hueso", "Las tumbas se abrieron desde dentro.", "Skeleton", "SkeletonWarrior", "DevoradorOseo", "Descompuesto", "CaballeroMaldito")); A(T("campamento", "CAMPAMENTO DE GUERRA", new Color(1f, 0.65f, 0.3f), null, "cuero", "La olla sigue al fuego.", "GoblinAxe", "Orc", "GoblinShaman", "OrcCorsair", "OrcDesert", "GoblinViking"));
            A(T("sangre", "CÁMARA DE CARNE", new Color(1f, 0.2f, 0.25f), LiveGround.Kind.Venom, "sangre", "Las paredes laten.", "BloodMonster", "Engendro", "AberracionSangre", "Maw", "BloodToxic")); A(T("ruinas", "SANTUARIO CAÍDO", new Color(0.8f, 0.9f, 1f), null, "piedra", "Las estatuas te siguen con la cabeza.", "GuardianPetrificado", "Minotaur", "ShieldBrute", "EyeWatcher", "CentinelaCeleste"));
            A(T("pantano", "CIÉNAGA", new Color(0.6f, 1f, 0.4f), LiveGround.Kind.Venom, "raiz", "Burbujas. Y luego, ninguna.", "SapoVenenoso", "ReptilPantano", "SlimeGreen", "Tentacle", "CangrejoAcorazado")); A(T("infernal", "ALTAR DE DIABLILLOS", new Color(1f, 0.35f, 0.15f), LiveGround.Kind.Fire, "ceniza", "El círculo aún está caliente.", "ImpBlade", "ImpSwarm", "ImpTrident", "Hellhound", "DemonAsh"));
        }
        /// <summary>What makes its home in each land (the rest has none: towns, sea, castles, the Void). Below the ground what is damp, dug or dead; Hell has its own.</summary>
        static string[] Of(WorldInfo w, Vector2 at)
        {
            if (Beyond.Contains(at)) return HellDimension.Contains(at) ? HellThemes : null; char r = w.RegionAt(at); bool under = w.Underground(at); if (under && LairLook.ThemeOf(r) != "" && (r >= 'k' && r <= 'p' || r >= 'C' && r <= 'L')) return null; if (r == '\0') return null;
            string th = under ? LairLook.ThemeOf(r) : "";
            switch (th) { case "hielo": return new[] { "hielo", "cristal" }; case "sangre": return new[] { "sangre" }; case "magma": return new[] { "igneo" }; case "lobos": return new[] { "manada", "tuneles" }; case "minas": return new[] { "tuneles", "cristal", "aranas" }; case "lago": case "marea": return new[] { "hongos", "pantano" }; case "almas": return new[] { "osario", "aranas" }; case "arena": return new[] { "tuneles", "nido" }; case "guerra": return new[] { "campamento", "osario" }; }
            if (under) return new[] { "aranas", "hongos", "tuneles", "osario", "cristal" };
            var kin = SpawnDirector.KindsOf(r); if (kin == null || kin.Count == 0) return null; var l = new List<string>(); foreach (var k in kin) { string h = SpeciesDB.Of(k).home; if (h != "" && All.ContainsKey(h) && !l.Contains(h)) l.Add(h); } return l.Count == 0 ? null : l.ToArray();
        }
        static readonly string[] HellThemes = { "infernal", "igneo", "sangre" };

        public class Den { public Theme theme; public Vector2 at; public GameObject root; public readonly List<EnemyController> kin = new List<EnemyController>(); public float cleared = -999f; public bool told, lived; }
        static Dens _i; readonly Dictionary<Vector2Int, Den> _dens = new Dictionary<Vector2Int, Den>(); WorldInfo _world; float _next, _air;
        public static IEnumerable<Den> Known { get { if (_i) foreach (var d in _i._dens.Values) if (d != null) yield return d; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (_i) return; var go = new GameObject("Dens"); DontDestroyOnLoad(go); _i = go.AddComponent<Dens>(); }

        void Update()
        {
            var p = PlayerController.Current; var w = WorldInfo.Current; if (p == null || w == null || !w.IsWorld || GameManager.Paused) return; Vector2 at = p.transform.position; if (w != _world) { _world = w; _dens.Clear(); }
            if (Time.time > _air) { _air = Time.time + 0.18f / Mathf.Max(0.35f, GfxSettings.ParticleMul); foreach (var d in _dens.Values) if (d != null && d.root && d.root.activeSelf && (d.at - at).sqrMagnitude < 144f) Air(d); }
            if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.4f; if (Interior.Current != null) return;
            foreach (var d in _dens.Values)
            {
                if (d == null || d.root == null) continue; float q = (d.at - at).magnitude; if (d.root.activeSelf ? q > Far : q < Near) { bool on = !d.root.activeSelf; d.root.SetActive(on); if (on) People(d); else Empty(d); }
                if (!d.told && q < 5f) { d.told = true; UIRoot.Toast(d.theme.say); }
                if (d.lived && d.root.activeSelf && Time.time - d.cleared > 1f) { d.kin.RemoveAll(e => e == null || e.health.IsDead); if (d.kin.Count == 0) { d.lived = false; d.cleared = Time.time; } }
            }
            Vector2Int c = Vector2Int.FloorToInt(at / Side); for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { var q = c + new Vector2Int(x, y); if (_dens.ContainsKey(q)) continue; var made = Make(w, q); _dens[q] = made; if (made != null) return; }
        }

        /// <summary>The den of a square, or null: one square in four has one, if there is an open place for it off the roads and away from people.</summary>
        Den Make(WorldInfo w, Vector2Int q)
        {
            var old = Random.state; Random.InitState(q.x * 15731 + q.y * 789221 + 1376); Den d = null;
            try { if (Random.value < 0.27f) for (int k = 0; k < 14 && d == null; k++) { var at = new Vector2(q.x * Side + Random.Range(5, Side - 5) + 0.5f, q.y * Side + Random.Range(5, Side - 5) + 0.5f); var th = Fit(w, at); if (th != null) d = Build(th, at); } }
            finally { Random.state = old; }
            if (d != null) People(d); return d;
        }
        static Theme Fit(WorldInfo w, Vector2 at)
        {
            var ids = Of(w, at); if (ids == null || w.TownAt(at) != null || RealmCity.Contains(at) || !w.Walkable(at) || w.InShallows(at) || Trails.On(at) || Trails.On(at + Vector2.up * 4f) || Trails.On(at + Vector2.down * 4f) || Trails.On(at + Vector2.left * 4f) || Trails.On(at + Vector2.right * 4f)) return null; float need = w.Underground(at) ? 2f : 4f; if (!w.Underground(at)) for (int i = -6; i <= 6; i++) for (int j = -6; j <= 6; j++) if (Road(w, at + new Vector2(i, j))) return null;      // never in the way: its whole ground, and a step more, off the road
            for (int i = 0; i < 12; i++) { var c = at + (Vector2)(Quaternion.Euler(0, 0, i * 30) * Vector2.right) * need; if (!w.Walkable(c) || Road(w, c) || w.InShallows(c)) return null; } if (w.TownAt(at + Vector2.right * 9f) != null || w.TownAt(at + Vector2.left * 9f) != null || w.TownAt(at + Vector2.up * 9f) != null || w.TownAt(at + Vector2.down * 9f) != null) return null;
            int n = Physics2D.OverlapCircle(at, 1.9f, ContactFilter2D.noFilter, Buf); for (int i = 0; i < n; i++) if (Buf[i] != null && (!Buf[i].isTrigger || Buf[i].GetComponentInParent<Interactable>() != null) && Buf[i].GetComponentInParent<Actor>() == null) return null; return All[ids[Random.Range(0, ids.Length)]];
        }
        static readonly Collider2D[] Buf = new Collider2D[24];
        static bool Road(WorldInfo w, Vector2 at) => "_pP#=H".IndexOf(w.Cell(Mathf.FloorToInt(at.x), w.height - 1 - Mathf.FloorToInt(at.y))) >= 0 && !w.Underground(at);

        /// <summary>Raises it: ground, centre, things around, light. Also for the tests and the captures.</summary>
        public static Den Build(Theme th, Vector2 at)
        {
            var root = new GameObject("Den_" + th.id); root.transform.position = at; var d = new Den { theme = th, at = at, root = root };
            var floor = Piece(root.transform, th.id + "_suelo", 128, 64, at, -40); if (floor) floor.flipX = Random.value < 0.5f;
            var mid = Piece(root.transform, th.id + "_centro", 80, 8, at + Vector2.up * 0.9f, 0); if (mid != null) { mid.spriteSortPoint = SpriteSortPoint.Pivot; var b = mid.gameObject.AddComponent<BoxCollider2D>(); b.size = new Vector2(2.6f, 0.8f); b.offset = new Vector2(0f, 0.4f); LightGlow.Attach(mid.transform, new Vector2(0, 1.1f), 4.4f, th.light, 0.7f, true); }
            int n = 7; float a0 = Random.value * 360f; for (int i = 0; i < n; i++)
            {
                Vector2 q = at + (Vector2)(Quaternion.Euler(0, 0, a0 + i * 360f / n) * Vector2.right) * Random.Range(2.1f, 3.4f); var w = WorldInfo.Current; if (w != null && w.IsWorld && !w.Walkable(q)) continue; var sr = Piece(root.transform, th.id + "_cosa", 32, 4, q, 0, i); if (sr == null) continue; sr.spriteSortPoint = SpriteSortPoint.Pivot;
                if (i % 7 == 0) Search(d, sr.gameObject); else Fragile(d, sr.gameObject, i);
                if (i % 3 == 1) LightGlow.Attach(sr.transform, new Vector2(0, 0.5f), 1.7f, th.light, 0.45f, true);
            }
            return d;
        }
        static SpriteRenderer Piece(Transform root, string art, int w, float foot, Vector2 at, int order, int pick = -1)
        {
            var f = StripArt.Get("Guaridas/" + art, w, foot); if (f.Length == 0) return null; var go = new GameObject(art); go.transform.SetParent(root, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[pick < 0 ? Random.Range(0, f.Length) : pick % f.Length]; sr.sortingOrder = order; return sr;
        }
        /// <summary>Something you can open: a cocoon, a hollow trunk, a pot. Once.</summary>
        static void Search(Den d, GameObject g)
        {
            Spot.Add(g, () => { if (g == null) return; Angry(d); Pickup.GrantOrDrop(d.theme.mat, 2, g.transform.position); if (Random.value < 0.5f) for (int i = 0; i < 3; i++) Pickup.Drop(GameAssets.I.coinPrefab, g.transform.position); Motes.Burst(g.transform.position, d.theme.light, 14, 2.5f); Sfx.PlayAt("break", g.transform.position, 0.7f); Destroy(g); }, 0.9f);
        }
        /// <summary>What breaks answers: eggs and mushrooms burst, webs fall, and the owners hear it.</summary>
        static void Fragile(Den d, GameObject g, int i)
        {
            var c = g.AddComponent<CircleCollider2D>(); c.radius = 0.42f; c.offset = Vector2.up * 0.35f; c.isTrigger = i % 2 == 0; var b = g.AddComponent<Breakable>(); b.coinChance = 0.15f; b.potionChance = 0.03f; b.matDrop = d.theme.mat; b.matChance = 0.35f;
            b.OnBreak = () => { Angry(d); if (d.theme.ground.HasValue && d.theme.ground != LiveGround.Kind.Hole) LiveGround.Put(d.theme.ground.Value, g.transform.position, 0.9f, 7f, 1); Motes.Burst(g.transform.position, d.theme.light, 10, 2.4f); };
        }
        static void Angry(Den d) { foreach (var e in d.kin) if (e != null && !e.health.IsDead) { e.Alert(); e.Frenzy(8f); } }

        /// <summary>Two or three of the kinds that live like this; a cleared den stays empty for eight minutes.</summary>
        static void People(Den d)
        {
            if (Time.time - d.cleared < 480f || d.kin.Exists(e => e != null && !e.health.IsDead) || GameAssets.I == null) return; d.kin.Clear(); var w = WorldInfo.Current; char r = w ? w.RegionAt(d.at) : '\0'; bool under = w != null && w.Underground(d.at); var kin = under || Beyond.Contains(d.at) ? null : SpawnDirector.KindsOf(r); var from = new List<string>();
            foreach (var k in d.theme.kinds) if (GameAssets.I.EnemyPrefab(k) != null && (kin == null || kin.Contains(k))) from.Add(k); if (kin != null && from.Count == 0) foreach (var k in kin) if (SpeciesDB.Of(k).home == d.theme.id) from.Add(k); if (from.Count == 0) return;
            string one = from[Random.Range(0, from.Count)]; if (under && GameAssets.I.EnemyPrefab(one + "Cave") != null) one += "Cave"; int n = BeastDB.Is(one) && BeastDB.Get(one).tier >= 3 ? 1 : Random.Range(2, 4);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = d.at + (Vector2)(Quaternion.Euler(0, 0, i * 120f + 40f) * Vector2.down) * 2.2f; if (w != null && w.IsWorld && !w.Walkable(at)) continue; var e = Instantiate(GameAssets.I.EnemyPrefab(one), at, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; d.kin.Add(e); var h = Habits.On(e); if (h != null) { h.den = d.at + Vector2.down * 1.5f; h.hasDen = true; }
            }
            d.lived = d.kin.Count > 0; if (d.theme.ground.HasValue && d.theme.ground != LiveGround.Kind.Fire) for (int i = 0; i < 2; i++) LiveGround.Put(d.theme.ground.Value, d.at + Random.insideUnitCircle.normalized * 2.6f, 1f, 40f);
        }
        static void Empty(Den d) { foreach (var e in d.kin) if (e != null && !e.Engaged) Destroy(e.gameObject); d.kin.RemoveAll(e => e == null || !e.Engaged); }

        static void Air(Den d)
        {
            Vector2 q = d.at + Random.insideUnitCircle * 3.4f; Color c = d.theme.light;
            switch (d.theme.id)
            {
                case "hongos": case "pantano": case "osario": Motes.One(q, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.15f, 0.4f)), c, 1.8f, 1f); break;
                case "hielo": case "cristal": Motes.One(q + Vector2.up * 2f, new Vector2(0.1f, -0.4f), c, 1.6f, 1f); break;
                case "igneo": case "infernal": case "campamento": Motes.One(d.at + new Vector2(Random.Range(-1f, 1f), 1f), new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.6f, 1.3f)), c, 1.1f, 1f); break;
                case "tuneles": if (Random.value < 0.3f) Motes.One(q, new Vector2(0f, 0.3f), new Color(0.66f, 0.55f, 0.4f), 0.6f, 2f, false); break;
                case "sangre": Motes.One(q + Vector2.up, new Vector2(0f, -0.7f), c, 0.6f, 1f, false); break;
                default: if (Random.value < 0.4f) Motes.One(q, new Vector2(Random.Range(-0.3f, 0.3f), 0.1f), new Color(c.r, c.g, c.b, 0.5f), 1.5f, 1f, false); break;
            }
        }
    }
}
