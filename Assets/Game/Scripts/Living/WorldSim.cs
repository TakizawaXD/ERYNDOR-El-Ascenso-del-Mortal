using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The world that goes on without you (2026-12-25). A light simulation by the hour: ten settlements make, eat and
    /// trade nine goods; caravans carry them along the real roads; the weather of each region ruins or blesses the harvest;
    /// ten factions grow, quarrel and raid. It never touches the scene: RoadLife, TownCrowd, FolkLife and the shops read it and
    /// show the part that is near the hero. Everything is saved (PlayerState.life) and catches up when time jumps.</summary>
    public class WorldSim : MonoBehaviour
    {
        // ------------------------------------------------------------ goods
        public const int Grain = 0, Fish = 1, Meat = 2, Wood = 3, Iron = 4, Cloth = 5, Herbs = 6, Tools = 7, Luxury = 8, GoodN = 9;
        public static readonly string[] Goods = { "grano", "pescado", "carne", "madera", "hierro", "telas", "hierbas", "herramientas", "especias" };
        public const float Full = 40f;                                   // what a town likes to have of each

        /// <summary>The good a material belongs to (-1: it does not follow the market).</summary>
        public static int GoodOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            if (id.StartsWith("semilla_") && id != CraftDB.Seed) return Grain;
            if (id.StartsWith("madera")) return Wood;
            if (id.StartsWith("pez_")) return Fish;
            switch (id)
            {
                case "trigo": case "maiz": case "pan": case "racion": case "calabaza": case "zanahoria": case "tomate": case "manzana": return Grain;
                case "trucha": case "salmon": case "anguila": return Fish;
                case "carne": case "cuero": case "piel_lobo": case "leche": case "huevo": return Meat;
                case "lena": return Wood;
                case "hierro": case "plata": case "piedra": return Iron;
                case "tela": case "lana": return Cloth;
                case "hierba": case "raiz": case "seta_roja": case "seta_azul": case "flor_luna": case "flor_cerezo": case "manzanilla": case "hoja_ambar": case "muerdago": return Herbs;
                case "frasco": case "combustible": case "cana": return Tools;
                case "aceite": case "cristal": case "ceniza": return Luxury;
            }
            return -1;
        }

        // ------------------------------------------------------------ the settlements
        public class Town
        {
            public string id, place, name, faction, culture; public char region; public float[] make; public string[] road;
            public bool South => place.StartsWith("S_");
            Vector2 _c; bool _has;
            public Vector2 Center
            {
                get
                {
                    if (_has) return _c;
                    if (South) { var t = SouthLands.Towns.Find(k => "S_" + k.id == place); if (t == null) return Vector2.zero; _c = SouthLands.World(t.cx, t.cy); }
                    else { var p = MapDB.Place(place); if (p == null) return Vector2.zero; _c = p.Center; }
                    _has = true; return _c;
                }
            }
            public Rect Bounds
            {
                get
                {
                    if (!South) { var p = MapDB.Place(place); return p != null ? p.Bounds : new Rect(-9999, -9999, 0, 0); }
                    var t = SouthLands.Towns.Find(k => "S_" + k.id == place); if (t == null) return new Rect(-9999, -9999, 0, 0);
                    Vector2 a = SouthLands.World(t.x0, t.r1), b = SouthLands.World(t.x1, t.r0); return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
                }
            }
            public TownState State => WorldSim.StateOf(id);
        }

        static Town T(string id, string place, string name, char region, string faction, string culture, string road, params float[] make) =>
            new Town { id = id, place = place, name = name, region = region, faction = faction, culture = culture, road = road.Split(' '), make = make };

        // what each makes in a day:                                                          gra  pes  car  mad  hie  tel  hie  her  esp
        public static readonly Town[] Towns =
        {
            T("valle", "City_Valle", "Aldea del Valle", 'a', "corona", "campo", "ciudadela puerto",      18,   2,  10,  16,   3,   6,  12,   8,   2),
            T("ciudadela", "City_Ciudadela", "Ciudadela de Valtherion", 'i', "corona", "capital", "valle valgrimm", 6, 1, 6, 5, 6, 14, 4, 18, 8),
            T("puerto", "City_Puerto", "Puerto de las Ruinas", 'j', "gremio", "puerto", "valle coral",    3,  20,   4,   7,   4,   8,   3,   6,  16),
            T("valgrimm", "City_Invernalia", "Fortaleza de Valgrimm", 'e', "norte", "norte", "ciudadela",  2,   8,  16,  12,  16,   5,   2,   9,   2),
            T("aurora", "S_aurora", "Ciudad de Aurora", 'P', "liga", "capital", "mirasol brotaluz ytzala", 5,  3,   6,   6,   6,  16,   5,  14,   8),
            T("mirasol", "S_mirasol", "Mirasol", 'P', "liga", "campo", "aurora rocaroja",                 32,   2,  14,   6,   1,  10,   7,   4,   2),
            T("ytzala", "S_ytzala", "Ytzalá", 'Y', "liga", "selva", "aurora brotaluz",                     5,   6,   7,  18,   1,   6,  20,   4,   7),
            T("brotaluz", "S_brotaluz", "Brotaluz", 'M', "liga", "setas", "aurora ytzala",                 6,   3,   4,   8,   2,   6,  18,   5,  12),
            T("rocaroja", "S_rocaroja", "Rocaroja", 'R', "gremio", "mina", "mirasol coral",                 3,   1,   6,   3,  28,   4,   3,  14,   4),
            T("coral", "S_coral", "Puerto Coral", 'S', "liga", "puerto", "rocaroja puerto",                3,  28,   3,   6,   2,   6,   4,   6,  12),
        };
        static readonly float[] Eat = { 9, 8, 8, 9, 7, 8, 8, 9, 7 };          // what each eats in a day

        public static Town Get(string id) { foreach (var t in Towns) if (t.id == id) return t; return null; }
        public static string NameOf(string id) => Get(id)?.name ?? "los caminos";

        /// <summary>The settlement at a point of the map (a room counts as the town its door is in).</summary>
        public static Town At(Vector2 p)
        {
            var room = Interior.At(p); if (room != null) p = room.outside;
            foreach (var t in Towns) if (t.Bounds.Contains(p)) return t;
            return null;
        }
        public static Town Here { get { var p = PlayerController.Current; return p == null ? null : At(p.transform.position); } }
        public static Town Nearest(Vector2 p)
        {
            Town best = null; float bd = float.MaxValue;
            foreach (var t in Towns) { float d = (t.Center - p).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
            return best;
        }

        // ------------------------------------------------------------ state
        static PlayerState S => GameManager.State;
        public static WorldLife Life
        {
            get { var s = S; if (s == null) return null; if (s.life == null) s.life = new WorldLife(); if (s.life.towns.Count < Towns.Length) Found(s.life); return s.life; }
        }
        public static float Now => S == null ? 0 : S.day * 24f + S.clock / 60f;
        public static event Action<NewsItem> Told;
        public static event Action<IncidentState> Began, Ended;

        static void Found(WorldLife l)
        {
            foreach (var t in Towns)
            {
                if (l.towns.Exists(q => q.id == t.id)) continue;
                var s = new TownState { id = t.id, stock = new float[GoodN] };
                for (int g = 0; g < GoodN; g++) s.stock[g] = Full;             // the market opens at its usual prices
                s.wealth = t.culture == "capital" ? 70 : 45; s.safety = t.culture == "capital" ? 85 : t.id == "valgrimm" ? 80 : 55;
                l.towns.Add(s);
            }
            Factions.Found(l);
        }

        public static TownState StateOf(string id)
        {
            var l = Life; if (l == null) return null;
            foreach (var t in l.towns) if (t.id == id) { if (t.stock == null || t.stock.Length != GoodN) t.stock = new float[GoodN]; return t; }
            return null;
        }

        /// <summary>Repeatable dice of this world: the same game goes the same way until the hero steps in.</summary>
        static float Dice()
        {
            var l = Life; l.rolls++;
            uint h = (uint)(WorldEvents.Seed * 73856093 ^ l.rolls * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; h *= 0x27d4eb2d; h ^= h >> 13;
            return (h % 100000) / 100000f;
        }
        static T1 One<T1>(IList<T1> l) => l[Mathf.Min(l.Count - 1, (int)(Dice() * l.Count))];

        // ------------------------------------------------------------ prices
        /// <summary>How dear a good is in a town: 1 is the usual, up to 2.4 when there is none, 0.65 when it overflows.</summary>
        public static float PriceOf(Town t, int good)
        {
            var s = t?.State; if (s == null || good < 0) return 1f;
            float k = Mathf.Clamp(Mathf.Pow(Full / Mathf.Max(4f, s.stock[good]), 0.55f), 0.65f, 2.4f);
            if (s.state == "fiesta") k *= 0.85f;
            if (s.state == "asedio") k *= 1.25f;
            float st = Factions.Standing(t.faction); k *= 1f - Mathf.Clamp(st, -30f, 60f) * 0.0025f;       // friends pay a little less
            return Mathf.Abs(k - 1f) < 0.06f ? 1f : k;
        }
        public static float PriceHere(string mat) => PriceOf(Here, GoodOf(mat));
        public static float SmithHere { get { var t = Here; return t == null ? 1f : Mathf.Lerp(1f, (PriceOf(t, Iron) + PriceOf(t, Tools)) * 0.5f, 0.7f); } }
        /// <summary>Units left on the shelves of the town you are in (-1: this does not run out).</summary>
        public static int LeftHere(string mat) { var t = Here; int g = GoodOf(mat); return t == null || g < 0 ? -1 : Mathf.Max(0, Mathf.FloorToInt(t.State.stock[g] / 2f)); }
        public static void Bought(string mat, int n) { var t = Here; int g = GoodOf(mat); if (t != null && g >= 0) t.State.stock[g] = Mathf.Max(0, t.State.stock[g] - n); }
        public static void Sold(string mat, int n) { var t = Here; int g = GoodOf(mat); if (t != null && g >= 0) t.State.stock[g] = Mathf.Min(Full * 2.5f, t.State.stock[g] + n); }
        public static string PriceWord(float k) => k >= 1.7f ? "muy caro" : k >= 1.2f ? "caro" : k <= 0.75f ? "muy barato" : k <= 0.92f ? "barato" : "a su precio";

        // ------------------------------------------------------------ news
        public static void Tell(string town, string kind, string text)
        {
            var l = Life; if (l == null) return;
            var n = new NewsItem { at = l.hour, town = town ?? "", kind = kind, text = text };
            l.news.Insert(0, n); if (l.news.Count > 60) l.news.RemoveRange(60, l.news.Count - 60);
            Told?.Invoke(n);
        }

        // ------------------------------------------------------------ the clock
        float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Fresh; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Fresh; if (FindAnyObjectByType<WorldSim>() == null) Make();
        }
        /// <summary>A new map: whoever was drawn went away with the old one, so everything that draws starts from nothing (the state is in the save).</summary>
        static void Fresh(UnityEngine.SceneManagement.Scene _, UnityEngine.SceneManagement.LoadSceneMode mode)
        { if (mode != UnityEngine.SceneManagement.LoadSceneMode.Single) return; foreach (var w in FindObjectsByType<WorldSim>(FindObjectsInactive.Include)) DestroyImmediate(w.gameObject); Make(); }
        static void Make()
        {
            var go = new GameObject("WorldSim"); DontDestroyOnLoad(go);
            go.AddComponent<WorldSim>(); go.AddComponent<Roads>(); go.AddComponent<RoadLife>(); go.AddComponent<IncidentLife>(); go.AddComponent<TownCrowd>(); go.AddComponent<RealmPatrol>();
            go.AddComponent<FolkLife>(); go.AddComponent<Wilds>(); go.AddComponent<Herd>(); go.AddComponent<HiddenPlaces>(); go.AddComponent<LivingGround>();
        }

        /// <summary>Is there a world to live in right now?</summary>
        public static bool Awake_ { get { var wi = WorldInfo.Current; return S != null && wi != null && wi.IsWorld && LevelInfo.Current != null && PlayerController.Current != null; } }
        /// <summary>The hero is in the open, on Earth: the only time anything has to be drawn.</summary>
        public static bool Outside => Awake_ && Interior.Current == null && !WorldInfo.PlayerUnderground && !Beyond.Inside && !RealmCity.PlayerInside && !GameManager.Ended;

        void Update()
        {
            if (Time.time < _next || !Awake_ || GameManager.Paused) return;
            _next = Time.time + 1f; CatchUp(6);
        }

        /// <summary>Simulates the hours gone by, a few at a time; after a long absence the first ones are skipped.</summary>
        public static void CatchUp(int most)
        {
            var l = Life; if (l == null) return;
            float now = Mathf.Floor(Now);
            if (l.hour < 0 || l.hour > now + 1) { l.hour = now; Tell("valle", "paz", "Los caminos despiertan. Las caravanas vuelven a rodar entre los pueblos."); return; }
            if (now - l.hour > 24 * 6) l.hour = now - 24 * 6;
            for (int i = 0; i < most && l.hour < now; i++) Hour(l);
        }

        /// <summary>One hour everywhere.</summary>
        static void Hour(WorldLife l)
        {
            l.hour += 1f; int h = Mathf.RoundToInt(l.hour) % 24; int day = Mathf.RoundToInt(l.hour) / 24;
            foreach (var t in Towns) TownHour(l, t, StateOf(t.id), day, h);
            foreach (var p in l.parties.ToArray()) PartyHour(l, p);
            l.parties.RemoveAll(p => p.done);
            foreach (var i in l.incidents.ToArray()) if (l.hour >= i.until && !i.busy) Expire(l, i);
            if (h % 4 == 1) foreach (var t in Towns) Trade(l, t);
            if (h == 7 || h == 15) Happen(l, day);
            if (h == 5) { Factions.Day(l, Dice); Festivals.Day(l, day); }
        }

        static void TownHour(WorldLife l, Town t, TownState s, int day, int h)
        {
            var sky = RegionSky.At(t.region, day, h >= 6 && h < 18 ? 0 : 1);
            var sn = RegionSky.SeasonOf(day);
            // the fields: rain feeds them, storms and snow break them, a drought burns them
            float want = sn == Season.Winter ? 0.45f : sn == Season.Summer ? 1.15f : 1f;
            if (sky == RegionSky.Kind.Rain) { want += 0.15f; s.dry = 0; }
            else if (sky == RegionSky.Kind.Storm) { s.crops -= 0.035f; s.dry = 0; }
            else if (sky == RegionSky.Kind.Heat) s.dry += 1f / 12f; else s.dry += 1f / 48f;
            if (s.dry > 2f) want -= 0.45f;
            s.crops = Mathf.Clamp(Mathf.MoveTowards(s.crops, want, 0.012f), 0.15f, 1.3f);
            if (h == 12 && s.dry > 2f && s.dry < 2.1f) Tell(t.id, "sequia", $"Sequía en {t.name}: los campos se agrietan y el grano escasea.");
            float work = 1f - s.harm / 130f; if (s.state == "asedio") work *= 0.35f; if (s.state == "fiesta") work *= 0.6f;
            bool sea = sky != RegionSky.Kind.Storm;
            for (int g = 0; g < GoodN; g++)
            {
                float m = t.make[g];
                if (g == Grain || g == Herbs || g == Cloth) m *= s.crops; else if (g == Fish && !sea) m *= 0.1f;
                float had = s.stock[g];
                s.stock[g] = Mathf.Clamp(had + (m * work * (1f + s.works * 0.08f) - Eat[g] * (t.culture == "capital" ? 1.15f : 0.85f)) / 24f, 0f, Full * 2.5f);
                if (had >= 7f && s.stock[g] < 7f) Tell(t.id, "escasez", $"Escasea {Goods[g]} en {t.name}. Los precios se disparan.");
            }
            // how people feel: hunger, fear and feasts
            float food = Mathf.Min(1f, (s.stock[Grain] + s.stock[Fish] + s.stock[Meat]) / (Full * 1.8f));
            float goal = 20f + food * 45f + s.safety * 0.25f - s.harm * 0.3f + (s.state == "fiesta" || s.state == "victoria" ? 25f : s.state == "asedio" || s.state == "luto" ? -30f : 0f);
            s.mood = Mathf.MoveTowards(s.mood, Mathf.Clamp(goal, 0, 100), 1.6f);
            s.harm = Mathf.MoveTowards(s.harm, 0, 0.45f);                                       // it is rebuilt little by little
            s.safety = Mathf.MoveTowards(s.safety, t.culture == "capital" ? 85 : 60, 0.25f);
            s.wealth = Mathf.Clamp(s.wealth + (work - 0.55f) * 0.09f + (s.mood - 50f) * 0.001f, 0, 100);
            if (s.state != "" && l.hour >= s.stateUntil) { if (s.state == "victoria") Tell(t.id, "paz", $"{t.name} vuelve a sus faenas tras la celebración."); s.state = ""; }
            if (h == 10 && s.wealth > 75 && s.harm < 5 && s.works < 3 && Dice() < 0.35f)
            {
                s.works++; s.wealth -= 30;
                Tell(t.id, "obra", $"{t.name} estrena {(s.works == 1 ? "puestos nuevos en su mercado" : s.works == 2 ? "faroles en la plaza" : "un almacén para el invierno")}.");
            }
        }

        // ------------------------------------------------------------ trade
        static void Trade(WorldLife l, Town t)
        {
            var s = t.State; if (s.state == "asedio" || l.parties.Count >= 14) return;
            int need = -1; float low = 26f;
            for (int g = 0; g < GoodN; g++)
            {
                float coming = 0; foreach (var p in l.parties) if (p.to == t.id && p.good == g) coming += p.n;
                if (s.stock[g] + coming < low) { low = s.stock[g] + coming; need = g; }
            }
            if (need < 0) return;
            // whoever has the most to spare, near or far; the roads join them town by town
            Town from = null; float best = 34f;
            foreach (var o in Towns) if (o != t && o.State.state != "asedio" && Roads.Hops(o.id, t.id) is int hops && hops > 0) { float v = o.State.stock[need] - hops * 5f; if (v > best) { best = v; from = o; } }
            if (from == null) return;
            int n = Mathf.RoundToInt(Mathf.Min(16f, from.State.stock[need] - 24f)); if (n < 6) return;
            from.State.stock[need] -= n;
            Send(l, "caravana", from.id, t.id, need, n, from.State.safety > 60 ? 2 : 1);
        }

        public static PartyState Send(WorldLife l, string kind, string from, string to, int good, int n, int guards)
        {
            var p = new PartyState { id = l.next++, kind = kind, from = from, to = to, good = good, n = n, guards = guards, left = l.hour, eta = l.hour + Mathf.Max(2f, Roads.Hours(from, to)) };
            // the worse the road, the likelier somebody waits for it
            float danger = 0.1f + Factions.Threat(from, to) * 0.35f - guards * 0.05f;
            p.risk = kind == "caravana" && Dice() < danger; l.parties.Add(p); return p;
        }

        static void PartyHour(WorldLife l, PartyState p)
        {
            if (l.hour >= p.eta)
            {
                var t = StateOf(p.to); if (t != null && p.good >= 0) t.stock[p.good] = Mathf.Min(Full * 2.5f, t.stock[p.good] + p.n);
                if (t != null) t.wealth = Mathf.Min(100, t.wealth + 0.6f);
                p.done = true;
                if (p.kind == "refuerzos") { t.safety = Mathf.Min(100, t.safety + 15); Tell(p.to, "tropas", $"Llegan soldados de refuerzo a {NameOf(p.to)}."); }
                else if (p.kind == "caravana" && p.n >= 12) Tell(p.to, "comercio", $"Una caravana de {NameOf(p.from)} descarga {Goods[p.good]} en {NameOf(p.to)}.");
                return;
            }
            if (!p.risk || l.hour < Mathf.Lerp(p.left, p.eta, 0.45f)) return;
            // ambushed: the hero has a few hours to reach it
            p.risk = false; p.done = true;
            Vector2 at = Roads.PointOf(p.from, p.to, 0.5f); string who = Factions.RaiderOf(at);
            var i = Begin(l, "caravana", p.to, at, 9f, who); if (i == null) { p.done = false; return; }
            i.good = p.good; i.n = p.n; i.other = p.from;
            Tell(p.to, "ataque", $"{Factions.Name(who)} asaltan la caravana de {Goods[p.good]} que iba de {NameOf(p.from)} a {NameOf(p.to)}. Aún puede salvarse.");
        }

        // ------------------------------------------------------------ incidents
        public static IncidentState Begin(WorldLife l, string kind, string town, Vector2 at, float hours, string faction = "")
        {
            if (at == Vector2.zero || l.incidents.Count >= 9) return null;
            var i = new IncidentState { id = l.next++, kind = kind, town = town, faction = faction, x = at.x, y = at.y, born = l.hour, until = l.hour + hours };
            l.incidents.Add(i); Began?.Invoke(i); return i;
        }

        static readonly string[] Lost = { "Aldo", "Teresa", "Mirko", "Olalla", "Bruno", "Inés", "Dario", "Vera", "Yago", "Nerea" };
        static readonly string[] Beasts = { "vaca", "oveja", "gallina" };

        /// <summary>Twice a day something begins somewhere: most of it far from the hero, who may never know.</summary>
        static void Happen(WorldLife l, int day)
        {
            int times = 1 + (Dice() < 0.55f ? 1 : 0);
            for (int k = 0; k < times; k++)
            {
                var t = One(Towns); var s = t.State; if (s.state == "asedio") continue;
                // half of what happens, happens around the hero
                if (Dice() < 0.5f && PlayerController.Current != null && Outside) { t = Nearest(PlayerController.Current.transform.position); s = t.State; if (s.state == "asedio") continue; }
                Vector2 at = Roads.Around(t, 26f, 62f, Dice); if (at == Vector2.zero) continue;
                float r = Dice(); var sky = RegionSky.At(t.region, day, 0);
                if (sky == RegionSky.Kind.Fog && r < 0.35f) r = 0.05f;                       // the fog loses people
                if (r < 0.18f)
                {
                    var i = Begin(l, "perdido", t.id, at, 14f); if (i == null) return; i.other = One(Lost);
                    Tell(t.id, "ayuda", $"{i.other} salió de {t.name} y no ha vuelto. " + (sky == RegionSky.Kind.Fog ? "La niebla se traga los caminos." : "Su familia pregunta por los caminos."));
                }
                else if (r < 0.32f)
                {
                    string f = Factions.RaiderOf(at); var i = Begin(l, "aventurero", t.id, at, 12f, f); if (i == null) return; i.other = One(Lost);
                    Tell(t.id, "ayuda", $"{i.other}, del gremio de aventureros, lleva un día sin dar señales cerca de {t.name}.");
                }
                else if (r < 0.46f)
                {
                    var i = Begin(l, "animal", t.id, at, 12f); if (i == null) return; i.other = One(Beasts);
                    Tell(t.id, "ayuda", $"Se ha escapado una {i.other} de los corrales de {t.name}.");
                }
                else if (r < 0.6f)
                {
                    var i = Begin(l, "fiera", t.id, at, 16f); if (i == null) return;
                    Tell(t.id, "ayuda", $"Una fiera ronda los corrales de {t.name}. Los cazadores buscan ayuda.");
                }
                else if (r < 0.7f) { if (Begin(l, "mercader", t.id, at, 10f) != null) Tell(t.id, "comercio", $"Un mercader errante ha acampado cerca de {t.name}."); }
                else if (r < 0.8f) { if (Begin(l, "mercenarios", t.id, at, 14f) != null) Tell(t.id, "tropas", $"Una compañía de mercenarios descansa cerca de {t.name}. Se alquilan."); }
                else if (r < 0.9f)
                {
                    var i = Begin(l, "enfermo", t.id, t.Center, 16f); if (i == null) return; i.good = Herbs; i.n = 4;
                    Tell(t.id, "ayuda", $"Hay fiebre en {t.name} y faltan hierbas. Quien traiga 4 hierbas curativas será bien recibido.");
                }
                else Camp(l, t, at, Factions.RaiderOf(at));
            }
        }

        /// <summary>An enemy camp near a town: if nobody burns it down in a day and a half, it marches.</summary>
        public static bool Camp(WorldLife l, Town t, Vector2 at, string who)
        {
            foreach (var q in l.incidents) if (q.kind == "campamento" && q.town == t.id) return false;
            var i = Begin(l, "campamento", t.id, at, 34f, who); if (i == null) return false;
            t.State.safety -= 8; Tell(t.id, "guerra", $"{Factions.Name(who)} levantan un campamento cerca de {t.name}. Si nadie lo impide, atacarán.");
            return true;
        }

        /// <summary>Its time is up and the hero was not there: it ends on its own, well or badly.</summary>
        static void Expire(WorldLife l, IncidentState i)
        {
            var t = Get(i.town); var s = t.State; float luck = Dice();
            l.incidents.Remove(i);
            switch (i.kind)
            {
                case "caravana":
                    if (luck < s.safety / 220f) { s.stock[i.good] += i.n * 0.6f; Tell(t.id, "comercio", $"La guardia de {t.name} recupera parte de la caravana asaltada."); }
                    else { s.safety -= 5; s.mood -= 6; s.ignored++; Factions.Grow(i.faction, 4); Tell(t.id, "escasez", $"La caravana de {Goods[i.good]} se da por perdida. {t.name} lo notará en los precios."); }
                    break;
                case "perdido":
                    if (luck < 0.6f) Tell(t.id, "paz", $"{i.other} aparece en {t.name}, con frío y con hambre, pero vive.");
                    else { s.mood -= 5; s.ignored++; Tell(t.id, "luto", $"Encuentran la capa de {i.other} junto al camino. {t.name} enciende velas."); }
                    break;
                case "aventurero":
                    if (luck < 0.4f) Tell(t.id, "paz", $"{i.other} vuelve a {t.name} con una cicatriz y una historia.");
                    else { s.ignored++; Factions.Grow("aventureros", -3); Tell(t.id, "luto", $"El gremio borra a {i.other} de su tablón. Nadie llegó a tiempo."); }
                    break;
                case "animal": Tell(t.id, "vida", luck < 0.5f ? $"La {i.other} perdida vuelve sola a {t.name}." : $"Los lobos se llevaron a la {i.other} de {t.name}."); break;
                case "fiera":
                    if (luck < 0.45f) Tell(t.id, "vida", $"Los cazadores de {t.name} abaten a la fiera.");
                    else { s.stock[Meat] = Mathf.Max(0, s.stock[Meat] - 12); s.ignored++; Tell(t.id, "escasez", $"La fiera entra en los corrales de {t.name}. Faltará carne."); }
                    break;
                case "enfermo":
                    if (luck < 0.5f) Tell(t.id, "paz", $"Pasa la fiebre en {t.name}.");
                    else { s.mood -= 12; s.wealth -= 6; s.ignored++; Tell(t.id, "luto", $"La fiebre deja camas vacías en {t.name}."); }
                    break;
                case "campamento": March(l, t, i); return;
                case "asedio": Siege(l, t, i, luck); return;
            }
            Ended?.Invoke(i);
        }

        static void March(WorldLife l, Town t, IncidentState camp)
        {
            var s = t.State; s.state = "asedio"; s.stateUntil = l.hour + 8; Ended?.Invoke(camp);
            var i = Begin(l, "asedio", t.id, Roads.Around(t, 14f, 26f, Dice) is Vector2 a && a != Vector2.zero ? a : new Vector2(camp.x, camp.y), 8f, camp.faction);
            Tell(t.id, "guerra", $"{Factions.Name(camp.faction)} marchan sobre {t.name}. La guardia pide ayuda.");
            var ally = Factions.AllyOf(t.faction);
            foreach (var o in Towns) if (o != t && (o.faction == t.faction || o.faction == ally) && o.State.safety > 65) { Send(l, "refuerzos", o.id, t.id, -1, 0, 4); break; }
        }

        static void Siege(WorldLife l, Town t, IncidentState i, float luck)
        {
            var s = t.State; float hold = s.safety / 100f + (Factions.Of(t.faction).power - Factions.Of(i.faction).power) / 200f;
            if (luck < hold)
            {
                s.state = "victoria"; s.stateUntil = l.hour + 14; s.harm = Mathf.Min(100, s.harm + 12); Factions.Grow(i.faction, -10);
                Tell(t.id, "victoria", $"{t.name} resiste el ataque de {Factions.Name(i.faction).ToLowerInvariant()} sin ayuda de nadie.");
            }
            else
            {
                s.state = "luto"; s.stateUntil = l.hour + 30; s.harm = Mathf.Min(100, s.harm + 55); s.safety -= 20; s.ignored++; s.wealth -= 15;
                for (int g = 0; g < GoodN; g++) s.stock[g] *= 0.55f;
                Factions.Grow(i.faction, 8); Factions.Grow(t.faction, -6);
                Tell(t.id, "guerra", $"{t.name} ha sido saqueada. Tardará días en levantarse.");
            }
            Ended?.Invoke(i);
        }

        /// <summary>The hero settled it. Pays, and the town remembers.</summary>
        public static void Win(IncidentState i, int coins, int xp)
        {
            var l = Life; if (l == null || !l.incidents.Remove(i)) return;
            i.won = true; var t = Get(i.town); var s = t.State; s.helped++; s.mood = Mathf.Min(100, s.mood + 10); s.safety = Mathf.Min(100, s.safety + 8);
            Factions.Please(t.faction, 6);
            if (!string.IsNullOrEmpty(i.faction)) { Factions.Grow(i.faction, -8); Factions.Please(i.faction, -5); }
            string who = S.DisplayName;
            switch (i.kind)
            {
                case "caravana": s.stock[i.good] = Mathf.Min(Full * 2.5f, s.stock[i.good] + i.n); Factions.Please("gremio", 5); Tell(t.id, "victoria", $"{who} salva la caravana de {Goods[i.good]}. {t.name} respira."); break;
                case "perdido": Tell(t.id, "victoria", $"{who} trae de vuelta a {i.other} a {t.name}."); break;
                case "aventurero": Factions.Please("aventureros", 8); Tell(t.id, "victoria", $"{who} rescata a {i.other}, del gremio de aventureros."); break;
                case "animal": Tell(t.id, "victoria", $"{who} devuelve la {i.other} perdida de {t.name}."); break;
                case "fiera": s.stock[Meat] += 8; Tell(t.id, "victoria", $"{who} abate a la fiera de {t.name}."); break;
                case "enfermo": s.stock[Herbs] += i.n * 2; Tell(t.id, "victoria", $"Las hierbas de {who} bajan la fiebre en {t.name}."); break;
                case "campamento": Tell(t.id, "victoria", $"{who} arrasa el campamento de {Factions.Name(i.faction).ToLowerInvariant()} junto a {t.name}. No habrá ataque."); break;
                case "asedio":
                    s.state = "victoria"; s.stateUntil = l.hour + 16; Factions.Grow(i.faction, -10); Factions.Please(t.faction, 10);
                    Tell(t.id, "victoria", $"{t.name} celebra: {who} rompió el ataque de {Factions.Name(i.faction).ToLowerInvariant()}."); break;
            }
            // everybody who lives there knows what you did
            foreach (var d in NpcDB.All) if (d.town == t.place) { var m = S.Memory(d.id); m.affinity++; m.Note("ayudo_pueblo"); }
            coins += S.level * 3; S.coins += coins; Progression.AddXP(xp + S.level * 8);
            UIRoot.Toast($"{t.name.ToUpperInvariant()} NO LO OLVIDARÁ · +{coins} MONEDAS", 3f); Sfx.Play("victory", 0.6f);
            Ended?.Invoke(i); GameManager.AutoSave();
        }

        /// <summary>For tests: lets n hours pass in the simulation only.</summary>
        public static void Run(int n) { var l = Life; if (l.hour < 0) l.hour = Mathf.Floor(Now); for (int i = 0; i < n; i++) Hour(l); }
    }

    /// <summary>The weather of each region, half day by half day, decided by the seed and the season: the forecast reads it, the
    /// harvests suffer it and WeatherSystem follows it where the hero stands.</summary>
    public static class RegionSky
    {
        public enum Kind { Clear, Cloudy, Rain, Storm, Snow, Heat, Fog }
        public static readonly string[] Names = { "despejado", "nublado", "lluvia", "tormenta", "nieve", "calor", "niebla" };

        public static Season SeasonOf(int day) => Seasons.Of(Mathf.Max(1, day) + WorldEvents.Seed % 4 * Seasons.DaysEach);
        static bool Cold(char r) => r == 'e' || r == 'T' || r == '5' || r == '6';
        static bool Dry(char r) => r == 'f' || r == 'R' || r == '8' || r == '*' || r == ')' || r == 'g' || r == '>';
        static bool Damp(char r) => r == 'd' || r == 'V' || r == 'Y' || r == 'M' || r == '+' || r == '^' || r == 'S' || r == 'j' || r == '<';

        public static Kind At(char region, int day, int half)
        {
            uint h = (uint)(WorldEvents.Seed * 7919 ^ day * 104729 ^ (half + 1) * 31337 ^ region * 15485863); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; h *= 0x27d4eb2d; h ^= h >> 13;
            float r = (h % 10000) / 10000f; var sn = SeasonOf(day);
            float rain = sn == Season.Spring ? 0.32f : sn == Season.Summer ? 0.14f : sn == Season.Autumn ? 0.3f : 0.26f;
            if (Damp(region)) rain += 0.14f; if (Dry(region)) rain *= 0.35f;
            float storm = rain * 0.3f, fog = (sn == Season.Autumn ? 0.16f : 0.07f) + (Damp(region) ? 0.05f : 0f), heat = half == 0 && !Cold(region) ? (sn == Season.Summer ? 0.3f : 0.02f) + (Dry(region) ? 0.25f : 0f) : 0f;
            if (r < storm) return Kind.Storm;
            if (r < rain) return Cold(region) || sn == Season.Winter && !Dry(region) ? Kind.Snow : Kind.Rain;
            if (r < rain + fog) return Kind.Fog;
            if (r < rain + fog + heat) return Kind.Heat;
            return r < 0.8f ? Kind.Clear : Kind.Cloudy;
        }

        public static Kind Now(char region) => GameManager.State == null ? Kind.Clear : At(region, GameManager.State.day, DayNight.IsNight ? 1 : 0);

        /// <summary>What WeatherSystem should bring next where the hero is (null: whatever it likes).</summary>
        public static WeatherSystem.Sky? Hint(char region)
        {
            if (Random.value < 0.25f) return null;                              // the forecast is a forecast
            switch (Now(region))
            {
                case Kind.Rain: case Kind.Snow: return Random.value < 0.3f ? WeatherSystem.Sky.Drizzle : WeatherSystem.Sky.Rain;
                case Kind.Storm: return Random.value < 0.6f ? WeatherSystem.Sky.Storm : WeatherSystem.Sky.Rain;
                case Kind.Fog: return WeatherSystem.Sky.Fog;
                case Kind.Heat: return WeatherSystem.Sky.Clear;
                case Kind.Cloudy: return Random.value < 0.5f ? WeatherSystem.Sky.Cloudy : WeatherSystem.Sky.Windy;
                default: return WeatherSystem.Sky.Clear;
            }
        }
    }
}
