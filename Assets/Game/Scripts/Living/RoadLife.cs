using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The roads have people on them (2026-12-25). The caravans and reinforcements of WorldSim are drawn where they really
    /// are when the hero is near; between them come pilgrims, patrols, hunters and pedlars who cross and go on their way.
    /// Everything comes from the Walker pool and leaves it out of sight.</summary>
    public class RoadLife : MonoBehaviour
    {
        const float Show = 30f, Hide = 38f;
        class Convoy
        {
            public PartyState p; public Transform cart; public SpriteRenderer cartSr, horse; public Sprite[] cartFr, horseFr; public readonly List<Walker> folk = new List<Walker>();
            public float anim, side = 1; public Vector2 was;
        }
        readonly List<Convoy> _convoys = new List<Convoy>();
        class Passer { public Walker w; public Vector2 end; public string a, b; public float k, dir, len; }
        readonly List<Passer> _passers = new List<Passer>();
        float _next, _nextPasser;
        public static RoadLife I { get; private set; }
        public int Convoys => _convoys.Count; public int Passers => _passers.Count;
        void Awake() { I = this; }

        void Update()
        {
            if (!WorldSim.Outside || !Roads.Ready) { if (_convoys.Count + _passers.Count > 0 && (!WorldSim.Awake_ || Time.time > _next + 6f)) Clear(); return; }
            foreach (var c in _convoys) Drive(c);
            if (Time.time < _next || GameManager.Paused) return; _next = Time.time + 0.5f;
            Vector2 hero = PlayerController.Current.transform.position; var l = WorldSim.Life;
            foreach (var p in l.parties)
            {
                if (_convoys.Exists(c => c.p == p)) continue; Vector2 at = Roads.PointOf(p.from, p.to, K(p));
                if (at != Vector2.zero && (at - hero).sqrMagnitude < Show * Show && !Beyond.Contains(at)) Raise(p, at);
            }
            for (int i = _convoys.Count - 1; i >= 0; i--)
            {
                var c = _convoys[i]; if (l.parties.Contains(c.p) && ((Vector2)c.cart.position - hero).sqrMagnitude < Hide * Hide) continue;
                Drop(c); _convoys.RemoveAt(i);
            }
            Walkers(hero);
        }

        static float K(PartyState p) => Mathf.InverseLerp(p.left, p.eta, WorldSim.Now);

        void Raise(PartyState p, Vector2 at)
        {
            var c = new Convoy { p = p, was = at }; c.cart = new GameObject("Convoy").transform; c.cart.position = at; bool troops = p.kind == "refuerzos";
            if (!troops)
            {
                string cloth = WorldSim.Get(p.from).faction == "corona" ? "azul" : WorldSim.Get(p.from).faction == "norte" ? "rojo" : "gremio";
                c.cartFr = SouthLands.Art($"Living/carro_{cloth}_anim_48x40"); c.horseFr = SouthLands.Art("Living/caballo_anim_48x40");
                c.cartSr = Child(c.cart, "Cart"); c.horse = Child(c.cart, "Horse"); if (c.cartFr.Length > 0) c.cartSr.sprite = c.cartFr[0];
                LightGlow.Attach(c.cart, new Vector2(0, 1.4f), 3f, new Color(1f, 0.75f, 0.4f), 0.6f);
                Spot.Add(c.cart.gameObject, () => Meet(c), 2.4f, () => c.p != null && !c.p.done);
            }
            int guards = troops ? 4 : 1 + p.guards;
            for (int i = 0; i < guards; i++)
            {
                bool g = troops || i > 0; var w = Walker.Rent(Looks.Any(g), at + Off(i, Vector2.right), g ? "Escolta" : "Mercader", "caravana"); if (w == null) continue;
                w.ghost = true; w.lines = g ? Talk.Escort : Talk.Merchant; if (!g) w.talk = _ => Meet(c); w.speed = 1.6f; if (g) w.Uniform(RealmUniform.OfTown(p.from)); c.folk.Add(w);
            }
            _convoys.Add(c);
        }
        static SpriteRenderer Child(Transform t, string n) { var g = new GameObject(n); g.transform.SetParent(t, false); var s = g.AddComponent<SpriteRenderer>(); s.spriteSortPoint = SpriteSortPoint.Pivot; return s; }
        static Vector2 Off(int i, Vector2 dir) { var n = new Vector2(-dir.y, dir.x); return i == 0 ? dir * 1.2f + n * 0.95f : -dir * (0.6f + i * 0.9f) + n * (i % 2 == 0 ? 1f : -1f) * 0.9f; }

        void Drive(Convoy c)
        {
            Vector2 at = Roads.PointOf(c.p.from, c.p.to, K(c.p), out var dir); if (at == Vector2.zero) return;
            c.cart.position = at; bool moving = (at - c.was).sqrMagnitude > 1e-7f; c.was = at; if (Mathf.Abs(dir.x) > 0.25f) c.side = Mathf.Sign(dir.x);
            c.anim += Time.deltaTime * (moving ? 6f : 1.2f);
            if (c.cartSr != null)
            {
                if (c.cartFr.Length > 1) c.cartSr.sprite = c.cartFr[(int)(c.anim * 0.8f) % 2]; c.cartSr.flipX = c.side < 0;
                if (c.horseFr.Length > 5) c.horse.sprite = c.horseFr[moving ? 2 + (int)(c.anim * 1.3f) % 4 : (int)c.anim % 2]; c.horse.flipX = c.side < 0; c.horse.transform.localPosition = new Vector3(c.side * 2.3f, -0.02f, 0);
                if (moving && Random.value < Time.deltaTime * 3f && Living.Dusty(at)) Motes.One(at + new Vector2(-c.side * 1.2f, 0.1f), new Vector2(-c.side * 0.3f, 0.25f), new Color(0.72f, 0.62f, 0.46f, 0.6f), 0.8f, 2f, false);
            }
            for (int i = 0; i < c.folk.Count; i++) { var w = c.folk[i]; if (!w.Afraid) w.Goal = at + Off(i, c.cartSr != null ? new Vector2(c.side, 0) : dir); }
        }

        void Drop(Convoy c) { foreach (var w in c.folk) w.Return(); if (c.cart) Destroy(c.cart.gameObject); }

        /// <summary>Stopping a caravan: buy, ask, or walk with it for a wage.</summary>
        static void Meet(Convoy c)
        {
            var p = c.p; var s = GameManager.State; string good = p.good >= 0 ? WorldSim.Goods[p.good] : "soldados";
            string pay = "escolta_" + p.id; bool with = s.Has(pay);
            WorldUI.Choice("Caravana", $"Llevamos {p.n} cargas de {good} de {WorldSim.NameOf(p.from)} a {WorldSim.NameOf(p.to)}." + (with ? " Sigue cerca y cobrarás al llegar." : ""),
                new[] { "Comerciar", with ? "¿Falta mucho?" : "Os acompaño", "¿Qué se cuenta?", "Buen viaje" }, new System.Action[]
                {
                    () => WorldUI.OpenShop("exotic", ""),
                    () => { WorldUI.CloseAll(); if (!with) { s.Set(pay); Escort.Begin(p); UIRoot.Toast("ACOMPAÑAS A LA CARAVANA: NO TE ALEJES", 2.6f); } else UIRoot.Toast($"QUEDAN {Mathf.CeilToInt(Mathf.Max(0, (p.eta - WorldSim.Now) * 60f / DayNight.GameMinutesPerSecond / 60f))} MINUTOS DE CAMINO", 2.4f); },
                    () => { WorldUI.CloseAll(); UIRoot.ShowDialog("MERCADER: " + Rumors.Hear(WorldSim.Get(p.from))); },
                    WorldUI.CloseAll,
                });
        }

        // ------------------------------------------------------------ those who cross
        void Walkers(Vector2 hero)
        {
            for (int i = _passers.Count - 1; i >= 0; i--)
            {
                var q = _passers[i]; var w = q.w; float d = ((Vector2)w.transform.position - hero).magnitude;
                if (d > Hide || q.k <= 0.02f || q.k >= 0.98f || WorldSim.At(w.transform.position) != null && !Walker.OnScreen(w.transform.position)) { w.Return(); _passers.RemoveAt(i); continue; }
                if (w.Arrived && !w.Near(2.4f) || w.Stuck) { q.k += q.dir * 5f / q.len; Vector2 to = Roads.PointOf(q.a, q.b, q.k) + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-0.5f, 0.5f)); w.Goal = to; }
            }
            int cap = DayNight.IsNight ? 1 : 3; var ws = WeatherSystem.Current; if (ws != null && ws.Intensity > 0.5f) cap = 1;
            if (_passers.Count >= cap || Time.time < _nextPasser || WorldSim.Here != null) return;
            _nextPasser = Time.time + Random.Range(9f, 24f);
            if (!Closest(hero, out var a, out var b, out float k, out float len)) return;
            float dir = Random.value < 0.5f ? 1 : -1, off = Random.Range(19f, 25f) / len; float from = k - dir * off; if (from < 0.03f || from > 0.97f) return;
            Vector2 at = Roads.PointOf(a, b, from); if (at == Vector2.zero || Walker.OnScreen(at) || WorldSim.At(at) != null || CastleKeeps.Near(at) != null) return;
            var kind = Talk.Kinds[DayNight.IsNight ? 1 : Random.Range(0, Talk.Kinds.Length)]; int n = kind.n;
            for (int i = 0; i < n; i++)
            {
                var w = Walker.Rent(Looks.Any(kind.fighter), at + Random.insideUnitCircle * 0.8f, kind.name, kind.role); if (w == null) return; w.ghost = false; w.speed = Random.Range(1.2f, 1.6f); w.lines = kind.lines; var here = WorldSim.Nearest(at);
                if (!kind.fighter || i == 0) w.talk = q => { UIRoot.ShowDialog(q.who.ToUpperInvariant() + ": " + (Random.value < 0.6f ? Rumors.Hear(here) : kind.lines[Random.Range(0, kind.lines.Length)])); };
                if (kind.name == "Patrulla") { string realm = RealmUniform.At(at); w.Uniform(realm); GuardSoul.Enlist(w, realm, 9000 + Random.Range(0, 24), null, "Patrulla de los caminos"); }
                _passers.Add(new Passer { w = w, a = a, b = b, k = from, dir = dir, len = len });
            }
        }

        static float _closeT = -9; static Vector2 _closeP; static (string a, string b, float k, float len, float d) _close;
        /// <summary>The road nearest to a point (within 14 units).</summary>
        public static bool Closest(Vector2 p, out string a, out string b, out float k, out float len)
        {
            if (Time.time - _closeT > 3f || (p - _closeP).sqrMagnitude > 9f)
            {
                _closeT = Time.time; _closeP = p; _close = (null, null, 0, 1, 9999f);
                foreach (var (ra, rb, rl) in Roads.Legs()) { float step = Mathf.Max(4f, rl / 220f); for (float s = 0; s <= rl; s += step) { float d = (Roads.PointOf(ra, rb, s / rl) - p).sqrMagnitude; if (d < _close.d) _close = (ra, rb, s / rl, rl, d); } }
            }
            a = _close.a; b = _close.b; k = _close.k; len = _close.len; return a != null && _close.d < 14f * 14f;
        }

        public void Clear() { foreach (var c in _convoys) Drop(c); _convoys.Clear(); foreach (var q in _passers) q.w.Return(); _passers.Clear(); }
    }

    /// <summary>Walking with a caravan: paid on arrival if you were there most of the way.</summary>
    public class Escort : MonoBehaviour
    {
        PartyState _p; float _near, _all, _tick;
        public static void Begin(PartyState p) { var e = new GameObject("Escort").AddComponent<Escort>(); DontDestroyOnLoad(e.gameObject); e._p = p; p.risk = false; }
        void Update()
        {
            if (Time.time < _tick) return; _tick = Time.time + 1f; var l = WorldSim.Life; var pl = PlayerController.Current; if (l == null || pl == null) { Destroy(gameObject); return; }
            if (!l.parties.Contains(_p))
            {
                if (_all > 0 && _near / _all > 0.6f) { int c = 30 + _p.n * 3 + GameManager.State.level * 3; GameManager.State.coins += c; Factions.Please("gremio", 6); Progression.AddXP(40 + GameManager.State.level * 6); WorldSim.Tell(_p.to, "comercio", $"{GameManager.State.DisplayName} escolta una caravana hasta {WorldSim.NameOf(_p.to)}."); UIRoot.TitleCard("CARAVANA A SALVO", $"+{c} MONEDAS · EL GREMIO LO RECORDARÁ"); Sfx.Play("victory", 0.6f); }
                else UIRoot.Toast("LA CARAVANA LLEGÓ SIN TI", 2.2f);
                Destroy(gameObject); return;
            }
            _all++; if (((Vector2)pl.transform.position - Roads.PointOf(_p.from, _p.to, Mathf.InverseLerp(_p.left, _p.eta, WorldSim.Now))).magnitude < 16f) _near++;
        }
    }

    /// <summary>What people on the road are like and what they say.</summary>
    public static class Talk
    {
        public class Kind { public string name, role; public bool fighter; public int n = 1; public string[] lines; }
        public static readonly string[] Escort = { "Ojos abiertos. El que avisa cobra.", "Si oyes un silbido, agáchate.", "Llevo seis viajes sin perder un carro. Toco madera.", "No te pongas delante del caballo. Muerde." };
        public static readonly string[] Merchant = { "Compro donde sobra y vendo donde falta. No hay más ciencia.", "Este invierno el grano valdrá más que la plata.", "La rueda izquierda chirría desde el puente. Ya no la oigo." };
        public static readonly Kind[] Kinds =
        {
            new Kind { name = "Peregrino", role = "viajero", lines = new[] { "Voy de altar en altar. Ya no recuerdo qué pedía.", "Descansar es una forma de rezar.", "Mis pies conocen el camino mejor que yo." } },
            new Kind { name = "Patrulla", role = "patrulla", fighter = true, n = 2, lines = new[] { "Circula. Y si ves humo donde no hay casas, avisa.", "Dos días de ronda y ni una sopa caliente.", "Este tramo está limpio. De momento." } },
            new Kind { name = "Buhonero", role = "viajero", lines = new[] { "Agujas, botones, y un secreto si me caes bien.", "En el último pueblo me pagaron con huevos.", "Quien vende en la lluvia vende doble." } },
            new Kind { name = "Leñador", role = "viajero", lines = new[] { "El bosque está raro. Los pájaros callan antes de tiempo.", "Madera seca, espalda rota.", "Al roble viejo no lo toco. Una vez me habló." } },
            new Kind { name = "Aventurero", role = "patrulla", fighter = true, lines = new[] { "¿Tú también vas a por el tesoro? Digo... ¿qué tesoro?", "El gremio paga tarde, pero paga.", "Si encuentras una bota de mi talla, es de mi compañero." } },
            new Kind { name = "Campesina", role = "viajero", lines = new[] { "Voy a ver a mi hermana. Tuvo otro niño. Otro.", "Si no llueve esta semana, comeremos nabos.", "Los huevos los llevo delante y los sustos detrás." } },
            new Kind { name = "Cazador", role = "patrulla", fighter = true, lines = new[] { "Sigue las huellas. Las hondas llevan prisa.", "Los ciervos beben al alba. Yo también.", "Un lobo solo no da miedo. Lo que da miedo es por qué está solo." } },
        };
    }

    /// <summary>News travel by word of mouth: a rumour is something that is really happening, and it puts its place on your map.</summary>
    public static class Rumors
    {
        public static string Hear(WorldSim.Town near)
        {
            var l = WorldSim.Life; var s = GameManager.State; if (l == null) return "No hay novedades.";
            Vector2 me = PlayerController.Current != null ? (Vector2)PlayerController.Current.transform.position : near.Center;
            IncidentState best = null; float bd = 260f * 260f;
            foreach (var i in l.incidents) { if (i.known) continue; float d = (new Vector2(i.x, i.y) - me).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            if (best != null && Random.value < 0.7f) { best.known = true; UIRoot.Toast("ANOTADO EN TU MAPA", 1.8f); return IncidentLife.Hint(best) + " Te lo marco en el mapa."; }
            if (Random.value < 0.12f) { var down = PathHints.Rumor(s); if (down != null) return down; }
            if (Random.value < 0.3f) { var h = HiddenPlaces.Clue(me); if (h != null) return h; }
            foreach (var (day, f) in Festivals.Next(s.day, 3)) if (Random.value < 0.35f) return (day == s.day ? "Hoy" : day == s.day + 1 ? "Mañana" : "Pasado mañana") + $" es la {f.name} en {WorldSim.NameOf(f.town)}. {f.line}";
            if (Random.value < 0.4f)
            {
                WorldSim.Town dear = null, cheap = null; int g = Random.Range(0, WorldSim.GoodN);
                foreach (var t in WorldSim.Towns) { if (dear == null || WorldSim.PriceOf(t, g) > WorldSim.PriceOf(dear, g)) dear = t; if (cheap == null || WorldSim.PriceOf(t, g) < WorldSim.PriceOf(cheap, g)) cheap = t; }
                if (WorldSim.PriceOf(dear, g) > 1.15f) return $"En {dear.name} pagan bien: el género de {WorldSim.Goods[g]} está {WorldSim.PriceWord(WorldSim.PriceOf(dear, g))}. En {cheap.name}, en cambio, sobra.";
            }
            foreach (var n in l.news) if (l.hour - n.at < 60 && Random.value < 0.3f) return "¿No lo sabes? " + n.text;
            return "Poca cosa. Y cuando no pasa nada, algo se está preparando.";
        }
    }
}
