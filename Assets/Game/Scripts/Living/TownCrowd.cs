using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The town you are in is lived in (2026-12-25): neighbours going from door to door, children chasing each other, guards on
    /// their round, visitors, farmers in the fields, anglers on the piers; fewer in the rain, none in a storm, fear in a siege and a
    /// crowd at the feast. Each culture has its own trades. What the town built, lost or celebrates is there to be seen.</summary>
    public class TownCrowd : MonoBehaviour
    {
        class Body { public Walker w; public string job; public float wait; public Body mate; }
        readonly List<Body> _all = new List<Body>(); readonly List<Beast> _pets = new List<Beast>(); WorldSim.Town _t; Transform _root; string _look = ""; float _next, _smoke;
        readonly List<Vector2> _spots = new List<Vector2>(), _shore = new List<Vector2>(), _fields = new List<Vector2>(), _chimneys = new List<Vector2>(); Vector2 _plaza; Interior _room; readonly List<Walker> _guests = new List<Walker>();
        public static TownCrowd I { get; private set; } public int Count => _all.Count; public string Dressed => _look; public int Guests => _guests.Count;
        void Awake() { I = this; }

        void Update()
        {
            if (!WorldSim.Awake_) { Leave(); Empty(); return; }
            Rooms(); if (!WorldSim.Outside || GameManager.Paused) return;
            Smoke(); if (Time.time < _next) return; _next = Time.time + 0.6f;
            var t = WorldSim.Here; if (t != _t) { Leave(); if (t != null) Enter(t); } if (_t == null) return;
            Dress(); People();
        }

        // ------------------------------------------------------------ the place
        void Enter(WorldSim.Town t)
        {
            _t = t; _root = new GameObject("TownCrowd_" + t.id).transform; _look = ""; _spots.Clear(); _shore.Clear(); _fields.Clear(); _chimneys.Clear(); var wi = WorldInfo.Current; var b = t.Bounds;
            foreach (var i in Interior.All) if (b.Contains(i.outside) && Walker.Open(i.outside + Vector2.down * 0.5f)) _spots.Add(i.outside + Vector2.down * 0.5f);
            foreach (var v in Villager.All) if (v.Def != null && v.Def.town == t.place) { if (v.social != null) foreach (var p in v.social) if (Interior.At(p) == null && Walker.Open(p)) _spots.Add(p); }
            _plaza = t.Center; for (int k = 0; k < 60 && !(Walker.Open(_plaza, 0.4f) && Walker.Open(_plaza + Vector2.right * 2f) && Walker.Open(_plaza + Vector2.left * 2f)); k++) _plaza = t.Center + Random.insideUnitCircle * (2f + k * 0.2f);
            var rng = new System.Random(t.id.GetHashCode());
            for (int k = 0; k < 260; k++)
            {
                Vector2 p = new Vector2(Mathf.Lerp(b.xMin + 1, b.xMax - 1, (float)rng.NextDouble()), Mathf.Lerp(b.yMin + 1, b.yMax - 1, (float)rng.NextDouble()));
                if (!Walker.Open(p, 0.35f)) continue; bool sea = false; for (int d = 0; d < 4 && !sea; d++) sea = wi.InShallows(p + (Vector2)(Quaternion.Euler(0, 0, d * 90) * Vector2.right) * 1.4f);
                if (sea && !wi.InShallows(p)) { if (_shore.Count < 6) _shore.Add(p); } else if (_spots.Count < 26 && (p - _plaza).magnitude < 24f) _spots.Add(p);
            }
            if (t.culture == "campo") Fields(rng);
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sr.sprite == null || !b.Contains(sr.transform.position)) continue; var s = sr.bounds.size; string n = (sr.sprite.name + sr.name).ToLowerInvariant();
                if (s.x > 3f && s.x < 9f && s.y > 3f && (n.Contains("house") || n.Contains("casa") || n.Contains("farm") || n.Contains("manor") || n.Contains("hut") || n.Contains("inn"))) { _chimneys.Add(new Vector2(sr.bounds.center.x + s.x * 0.2f, sr.bounds.max.y - 0.35f)); if (_chimneys.Count >= 14) break; }
            }
        }
        void Leave() { if (_t == null) return; foreach (var q in _all) if (q.w) q.w.Return(); _all.Clear(); foreach (var p in _pets) if (p) Destroy(p.gameObject); _pets.Clear(); if (_root) Destroy(_root.gameObject); _t = null; _look = ""; }

        /// <summary>Three plots whose crops are as good or as bad as the harvest of the simulation.</summary>
        void Fields(System.Random rng)
        {
            var b = _t.Bounds; int made = 0; var wi = WorldInfo.Current;
            for (int k = 0; k < 400 && made < 3; k++)
            {
                Vector2 c = new Vector2(Mathf.Round(Mathf.Lerp(b.xMin + 4, b.xMax - 4, (float)rng.NextDouble())), Mathf.Round(Mathf.Lerp(b.yMin + 3, b.yMax - 3, (float)rng.NextDouble()))); if ((c - _plaza).magnitude < 6f || (c - _plaza).magnitude > 26f) continue;
                bool ok = true; for (int x = -3; x <= 3 && ok; x++) for (int y = -1; y <= 2 && ok; y++) ok = Walker.Open(c + new Vector2(x, y), 0.45f) && !Roads.Paved(c + new Vector2(x, y)) && !wi.InShallows(c + new Vector2(x, y)); foreach (var f in _fields) if ((f - c).magnitude < 9f) ok = false; if (!ok) continue;
                string crop = new[] { "trigo", "maiz", "calabaza", "tomate", "zanahoria" }[rng.Next(5)]; var st = _t.State; int stage = Mathf.Clamp((GameManager.State.day + made) % 4, 0, 3); if (st.crops < 0.45f) stage = Mathf.Min(stage, 1); var art = HomeArt.Frames($"cultivo_{crop}_anim_24x32"); if (art.Length < 4) return;
                for (int x = 0; x < 4; x++) for (int y = 0; y < 2; y++) { Vector2 p = c + new Vector2(-2.25f + x * 1.5f, y); Props.Put(_root, "Homestead/huerto", p, 0, false, -30); var g = new GameObject("crop"); g.transform.SetParent(_root, false); g.transform.position = p + Vector2.up * 0.12f; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = art[stage]; sr.spriteSortPoint = SpriteSortPoint.Pivot; sr.color = st.dry > 2f ? new Color(0.85f, 0.7f, 0.45f) : Color.white; }
                var sc = Props.Put(_root, "Living/espantapajaros", c + new Vector2(3.2f, 0.4f), 0, true); if (sc) { var cc = crop; bool ripe = stage == 3; Spot.Add(sc.gameObject, () => Harvest(cc, ripe), 2.1f); }
                _fields.Add(c + Vector2.down * 0.7f); made++;
            }
        }
        void Harvest(string crop, bool ripe)
        {
            var s = GameManager.State; string key = $"siega_{_t.id}_{s.day}"; var st = _t.State; if (s.Has(key)) { UIRoot.ShowDialog("Ya has echado una mano hoy. El espantapájaros lo aprueba, o eso parece."); return; }
            WorldUI.Choice("Los campos de " + _t.name, ripe ? "El cultivo está maduro y faltan manos." : st.dry > 2f ? "La tierra está seca. Un par de cubos harían mucho." : "Hay malas hierbas y bichos en las hojas.", new[] { ripe ? "Ayudar en la cosecha" : st.dry > 2f ? "Regar" : "Limpiar el campo", "Seguir camino" }, new System.Action[]
            { () => { WorldUI.CloseAll(); s.Set(key); st.stock[WorldSim.Grain] += 6; st.crops = Mathf.Min(1.3f, st.crops + 0.12f); st.dry = Mathf.Max(0, st.dry - 1.2f); Factions.Please(_t.faction, 2); PlayerController.Current.HoldStill(1.2f); Sfx.Play("gather"); if (ripe) Pickup.GrantOrDrop(crop, 2, PlayerController.Current.transform.position); s.AddXpSafe(8); UIRoot.Toast("EL PUEBLO TENDRÁ MÁS GRANO GRACIAS A TI", 2.2f); }, WorldUI.CloseAll });
        }

        /// <summary>What can be seen of how the town is doing: works, ruins, garlands.</summary>
        void Dress()
        {
            var s = _t.State; var f = Festivals.Now(_t.id); string look = $"{s.works}|{(s.harm > 25 ? 1 : 0)}|{(f != null ? f.name : s.state == "victoria" ? "victoria" : "")}"; if (look == _look) return; _look = look;
            var old = _root.Find("Dress"); if (old) Destroy(old.gameObject); var r = new GameObject("Dress").transform; r.SetParent(_root, false);
            Vector2 Free(Vector2 at, float rad) { for (int k = 0; k < 30; k++) { if (Walker.Open(at, rad) && Walker.Open(at + Vector2.up * 0.8f, rad)) return at; at = _plaza + Random.insideUnitCircle.normalized * (4f + k * 0.35f); } return Vector2.zero; }
            void Stall(int i, Vector2 at) { at = Free(at, 0.9f); if (at == Vector2.zero) return; var m = Props.Put(r, i % 2 == 0 ? "South/Art/market" : "South/Art/market_b", at, 0, true); if (m) { var st = m.gameObject.AddComponent<ShopStall>(); st.promptHeight = 2.4f; } }
            if (s.works >= 1) Stall(0, _plaza + new Vector2(-6f, 3f));
            if (s.works >= 2) for (int i = 0; i < 4; i++) { var at = Free(_plaza + new Vector2(i < 2 ? -5f : 5f, i % 2 == 0 ? 4f : -4f), 0.4f); if (at == Vector2.zero) continue; Props.Put(r, "South/Art/lamp", at, 0, true); LightGlow.Attach(Holder(r, at), new Vector2(0, 2f), 3.2f, new Color(1f, 0.85f, 0.5f), 0.7f); }
            if (s.works >= 3) { var at = Free(_plaza + new Vector2(7f, 4f), 0.8f); if (at != Vector2.zero) { Props.Put(r, "Homestead/mueble_kegs", at, 0, true); Props.Put(r, "Homestead/mueble_sacks", at + new Vector2(1.7f, -0.2f)); Props.Put(r, "Homestead/mueble_hay", at + new Vector2(-1.7f, -0.2f)); } }
            if (s.harm > 25) for (int i = 0; i < 5 && _spots.Count > 0; i++) { Vector2 at = _spots[(i * 5) % _spots.Count] + Random.insideUnitCircle; Props.Put(r, i % 2 == 0 ? "Living/cenizas" : "South/Nature/log", at); if (i < 2) { var h = Holder(r, at); h.gameObject.AddComponent<Smoulder>(); } }
            if (f != null || s.state == "victoria")
            {
                for (int i = 0; i < 4; i++) { var at = Free(_plaza + new Vector2((i % 2 == 0 ? -1 : 1) * 4.2f, i < 2 ? 3.4f : -3f), 0.3f); if (at != Vector2.zero) Props.Loop(r, "Living/banderines_anim_64x32", at, 4f); }
                for (int i = 0; i < 6; i++) { float a = i * 1.047f; Vector2 at = _plaza + new Vector2(Mathf.Cos(a) * 6.4f, Mathf.Sin(a) * 4.4f); if (!Walker.Open(at)) continue; Props.Put(r, "Living/farolillo_anim_8x16", at + Vector2.up * 1.6f, i % 3, false, 3); LightGlow.Attach(Holder(r, at), new Vector2(0, 2f), 2.8f, i % 3 == 0 ? new Color(1f, 0.7f, 0.35f) : i % 3 == 1 ? new Color(1f, 0.45f, 0.45f) : new Color(0.5f, 0.8f, 1f), 0.7f); }
                var fire = Free(_plaza + new Vector2(0, -4f), 0.6f); if (fire != Vector2.zero) Props.Fire(r, fire);
                if (f != null) { if (f.kind == "feria" || f.kind == "noche" || f.kind == "cosecha") { Stall(1, _plaza + new Vector2(5.5f, 3f)); Stall(0, _plaza + new Vector2(-5.5f, -2f)); } FestivalHost.Place(r, f, Free(_plaza + new Vector2(1.4f, 1.6f), 0.4f)); }
            }
        }
        static Transform Holder(Transform r, Vector2 at) { var g = new GameObject("at"); g.transform.SetParent(r, false); g.transform.position = at; return g.transform; }

        void Smoke()
        {
            if (_t == null || Time.time < _smoke || _chimneys.Count == 0) return; _smoke = Time.time + 0.28f; int h = DayNight.Hour; if (h > 9 && h < 17 && Seasons.Current != Season.Winter && _t.region != 'e' && Random.value < 0.65f) return;
            var at = _chimneys[Random.Range(0, _chimneys.Count)]; if (!Walker.OnScreen(at, 0.2f)) return; float g = Random.Range(0.55f, 0.75f); var ws = WeatherSystem.Current;
            for (int i = 0; i < 2; i++) Motes.One(at + Random.insideUnitCircle * 0.12f, new Vector2(0.18f + (ws != null ? ws.Wind * 0.14f : 0f), Random.Range(0.45f, 0.7f)), new Color(g, g, g + 0.03f, 0.5f), Random.Range(1.4f, 2.4f), Random.Range(2f, 3.5f), false);
        }

        // ------------------------------------------------------------ the people
        int Want()
        {
            int h = DayNight.Hour; var ws = WeatherSystem.Current; int n = h >= 7 && h < 19 ? 8 : h >= 19 && h < 23 ? 5 : 2; if (_t.culture == "capital") n += 3; if (_t.State.mood < 35) n -= 2;
            if (ws != null && WeatherSystem.Current.Raining) n = ws.Weather == WeatherSystem.Sky.Storm ? 2 : n / 2; if (_t.State.state == "asedio") n = 3; if (Festivals.Now(_t.id) != null || _t.State.state == "victoria") n = 12; return Mathf.Clamp(n, 2, 12);
        }
        string Job(int i)
        {
            int h = DayNight.Hour; if (_t.State.state == "asedio" || h >= 23 || h < 5) return "guardia"; if (Festivals.Now(_t.id) != null || _t.State.state == "victoria") return i % 4 == 3 ? "niño" : "fiesta"; if (h >= 19) return i % 3 == 0 ? "guardia" : "vecino";
            switch (i % 8) { case 0: return "guardia"; case 1: case 2: return "niño"; case 3: return _fields.Count > 0 ? "granjero" : _shore.Count > 0 && (_t.culture == "puerto" || Random.value < 0.4f) ? "pescador" : "porteador"; case 4: return _t.culture == "puerto" && _shore.Count > 0 ? "pescador" : _fields.Count > 0 ? "granjero" : "vecino"; case 5: return "visitante"; default: return "vecino"; }
        }
        static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            ["guardia"] = new[] { "Todo tranquilo. No lo digas muy alto.", "La muralla no se vigila sola.", "Si ves a alguien saltar la valla, no era yo." }, ["niño"] = new[] { "¡A que no me pillas!", "¡De mayor seré caballero! O panadero.", "¿Esa espada es de verdad?" },
            ["granjero"] = new[] { "La tierra devuelve lo que le das. Tarde, pero lo devuelve.", "Los cuervos ya se saben mi nombre.", "Rotar el cultivo, ese es el secreto." }, ["pescador"] = new[] { "Shhh. Está a punto de picar.", "Antes de la tormenta se pesca mejor. Después, ya no hay barco.", "El que se escapó era así de grande." },
            ["porteador"] = new[] { "Paso, paso, que pesa.", "Del almacén a la plaza y de la plaza al almacén.", "Mi espalda pide un aumento." }, ["visitante"] = new[] { "¿Dónde se come bien aquí?", "Vengo de lejos y los pies me lo recuerdan.", "Bonito sitio. ¿Siempre huele así?" },
            ["vecino"] = new[] { "Buenos días. O lo que sea esto.", "He dejado la olla al fuego, no me entretengas.", "Los de la casa de al lado han vuelto a discutir." }, ["fiesta"] = new[] { "¡Hoy no se trabaja!", "¡Otra ronda!", "¡Baila, hombre de hierro!" },
        };
        static readonly Dictionary<string, string> Own = new Dictionary<string, string> { ["selva"] = "Los árboles nos dejan vivir en sus ramas. A cambio, no gritamos.", ["setas"] = "De noche no hacen falta velas. Las setas brillan.", ["norte"] = "Aquí el frío no se combate. Se le ofrece un asiento.", ["puerto"] = "Cuando el viento cambia, cambian los precios.", ["mina"] = "Bajo tierra siempre es de noche. Uno se acostumbra.", ["capital"] = "En la capital, hasta las palomas tienen título.", ["campo"] = "Si el cielo está rojo al alba, guarda la paja." };

        void People()
        {
            int want = Want(); bool shelter = WeatherSystem.Current != null && WeatherSystem.Current.Weather == WeatherSystem.Sky.Storm;
            for (int i = _all.Count - 1; i >= 0; i--) { var q = _all[i]; bool extra = i >= want; if (extra && !Walker.OnScreen(q.w.transform.position)) { q.w.Return(); _all.RemoveAt(i); } }
            if (_all.Count < want && _spots.Count > 0)
            {
                Vector2 at = _spots[Random.Range(0, _spots.Count)]; if (!Walker.OnScreen(at) || Time.timeSinceLevelLoad < 3f || GameManager.Transitioning)
                {
                    string job = Job(_all.Count); string label = job == "niño" ? "Niño" : char.ToUpperInvariant(job[0]) + job.Substring(1); bool local = job != "guardia" && Random.value < (job == "niño" ? 0.85f : 0.6f);      // most wear the clothes of their crown, a visitor those of another
                    var w = (local ? Walker.RentFolk(job == "visitante" ? Realms.All[Random.Range(0, 6)].id : RealmUniform.OfTown(_t.id), Random.Range(0, 1000), at, label, job, job == "niño" ? new[] { "k", "k2", "k3" }[Random.Range(0, 3)] : null) : null) ?? Walker.Rent(job == "niño" ? Looks.Kid : job == "guardia" ? RealmUniform.Knight(_all.Count * 7 + _t.id.Length) : Looks.Any(false), at, label, job); if (w == null) return;
                    var l = Lines[job].ToList(); if (job != "guardia" && Own.TryGetValue(_t.culture, out var own)) l.Add(own); w.lines = l.ToArray(); if (job == "niño") { w.Size(0.94f); w.speed = 2.3f; w.promptHeight = 1.6f; } else if (job == "porteador") w.speed = 1.1f; if (job == "visitante") { var t = _t; w.talk = q => UIRoot.ShowDialog("VISITANTE: " + Rumors.Hear(t)); }
                    if (job == "guardia") { string realm = RealmUniform.OfTown(_t.id); w.Uniform(realm); GuardSoul.Enlist(w, realm, 7000 + System.Array.IndexOf(WorldSim.Towns, _t) * 40 + _all.Count, null, "Guardia de " + _t.name); }
                    if (job != "guardia") { w.fighter = false; w.coward = true; if (!local) w.Tint(Color.HSVToRGB(Random.value, 0.12f, 1f)); }
                    if (job == "porteador") { var c = Props.Put(w.transform, "Homestead/mueble_sacks", (Vector2)w.transform.position + new Vector2(0, 1.05f), 0, false, 2); if (c) c.gameObject.AddComponent<Carried>().w = w; }
                    _all.Add(new Body { w = w, job = job });
                }
            }
            Vector2 hero = PlayerController.Current.transform.position;
            foreach (var q in _all)
            {
                var w = q.w; if (!w.Arrived || Time.time < q.wait) { if (q.job == "pescador" && w.Arrived && Random.value < 0.02f) { w.Say(Random.value < 0.5f ? "¡Ha picado!" : "Nada..."); Motes.Ring((Vector2)w.transform.position + w.face * 1.6f, new Color(0.8f, 0.92f, 1f, 0.8f), 8, 0.7f, false); } continue; }
                Vector2 to; float wait = Random.Range(2f, 9f);
                if (shelter && q.job != "guardia") { to = _spots[0]; foreach (var p in _spots) if ((p - (Vector2)w.transform.position).sqrMagnitude < (to - (Vector2)w.transform.position).sqrMagnitude) to = p; wait = 8f; if (Random.value < 0.1f) w.Say("¡Qué manera de llover!"); }
                else switch (q.job)
                {
                    case "niño": { var mate = _all.Find(o => o != q && o.job == "niño"); to = mate != null && Random.value < 0.6f ? (Vector2)mate.w.transform.position : (Vector2)w.transform.position + Random.insideUnitCircle * 5f; wait = Random.Range(0.2f, 1.6f); if (Random.value < 0.05f) w.Say(Random.value < 0.5f ? "¡Tú la llevas!" : "¡Ja, ja!"); break; }
                    case "granjero": to = _fields[Random.Range(0, _fields.Count)] + new Vector2(Random.Range(-2.4f, 2.4f), 0); w.face = Vector2.up; w.Swing(); wait = Random.Range(5f, 11f); break;
                    case "pescador": { to = _shore[Mathf.Abs(w.GetHashCode()) % _shore.Count]; for (int d = 0; d < 4; d++) { Vector2 v = Quaternion.Euler(0, 0, d * 90) * Vector2.right; if (WorldInfo.Current.InShallows(to + v * 1.4f)) w.face = v; } wait = Random.Range(12f, 25f); break; }
                    case "fiesta": { float a = Random.value * 6.28f; to = _plaza + new Vector2(Mathf.Cos(a) * Random.Range(2f, 4.6f), Mathf.Sin(a) * Random.Range(1.4f, 3.2f)); w.face = _plaza - to; wait = Random.Range(1.5f, 5f); if (Random.value < 0.12f) w.Say(Lines["fiesta"][Random.Range(0, 3)]); break; }
                    default: to = _spots[Random.Range(0, _spots.Count)]; break;
                }
                // straight and clear, or through the plaza
                Vector2 me = w.transform.position; if (!Walker.ClearWay(me, to)) { for (int k = 0; k < 5; k++) { var p = _spots[Random.Range(0, _spots.Count)]; if ((p - me).magnitude < 11f && Walker.ClearWay(me, p)) { to = p; break; } } wait *= 0.4f; }
                if ((to - me).sqrMagnitude > 0.2f) w.Goal = to; q.wait = Time.time + wait;
                // two who meet stop to talk
                if (q.job == "vecino" && (me - hero).sqrMagnitude < 90f && Random.value < 0.25f) { var o = _all.Find(x => x != q && x.w.Arrived && x.job != "niño" && x.job != "guardia" && ((Vector2)x.w.transform.position - me).sqrMagnitude < 9f); if (o != null) { w.Goal = null; w.face = (Vector2)o.w.transform.position - me; o.w.face = -w.face; q.wait = o.wait = Time.time + 6f; StartCoroutine(Chat(w, o.w, FolkLife.Topic(_t))); } }
            }
            if (Festivals.Now(_t.id) != null && Random.value < 0.35f && ((_plaza - hero).sqrMagnitude < 200f)) for (int i = 0; i < 3; i++) Motes.One(_plaza + new Vector2(Random.Range(-5f, 5f), Random.Range(2f, 5f)), new Vector2(Random.Range(-0.3f, 0.3f), -0.7f), Color.HSVToRGB(Random.value, 0.6f, 1f), 3f, 1f, false);
            if (_pets.Count < 1 && _spots.Count > 0 && !DayNight.IsNight) { Vector2 at = _spots[Random.Range(0, _spots.Count)]; if (!Walker.OnScreen(at)) { var d = Beast.Make("perro", at, transform); if (d != null) { _pets.Add(d); Spot.Add(d.gameObject, () => { UIRoot.Popup((Vector2)d.transform.position + Vector2.up, "¡Guau!", new Color(1f, 0.85f, 0.6f)); d.leader = PlayerController.Current.transform; StartCoroutine(Off(d)); }, 1f, () => d.leader == null); } } }
        }
        static System.Collections.IEnumerator Off(Beast d) { yield return new WaitForSeconds(25f); if (d) d.leader = null; }
        public static System.Collections.IEnumerator Chat(Walker a, Walker b, (string, string) t) { a.Say(t.Item1, 2.8f); yield return new WaitForSeconds(3f); if (b && b.isActiveAndEnabled) b.Say(t.Item2, 2.8f); }

        // ------------------------------------------------------------ inside the houses
        /// <summary>An inn or a barracks has somebody in it when you go in; the evening fills the taverns.</summary>
        void Rooms()
        {
            var r = Interior.Current; if (r == _room) return; _room = r; Empty(); if (r == null || RealmCity.Contains(r.entry)) return; int h = DayNight.Hour; int n = r.template == "posada" ? h >= 18 || h < 1 ? 4 : 2 : r.template == "cuartel" ? 2 : r.template == "capilla" ? 2 : r.template == "herreria" ? 1 : 0; if (n > 0 && h >= 2 && h < 6 && r.template != "cuartel") n = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Vector2.zero; bool ok = false; for (int k = 0; k < 40 && !ok; k++) { at = new Vector2(Random.Range(r.bounds.xMin + 1.2f, r.bounds.xMax - 1.2f), Random.Range(r.bounds.yMin + 1f, r.bounds.yMax - 2f)); ok = (at - r.entry).magnitude > 2f && Walker.Open(at, 0.3f); } if (!ok) continue;
                bool f = r.template == "cuartel" || r.template == "posada" && i % 2 == 0; var w = Walker.Rent(Looks.Any(f), at, r.template == "posada" ? f ? "Aventurero" : "Parroquiano" : r.template == "cuartel" ? "Soldado" : r.template == "capilla" ? "Devoto" : "Aprendiz", "interior"); if (w == null) continue; w.coward = false; w.home = at; if (r.template == "cuartel") w.Uniform(RealmUniform.At(r.outside));
                w.face = Random.value < 0.5f ? Vector2.left : Vector2.right; w.lines = r.template == "posada" ? new[] { "Esta jarra la paga el que pierda.", "¿Oíste lo del camino? Yo tampoco. Por eso bebo.", "Dormí en una cueva. Aquí es peor, pero hay sopa." } : r.template == "cuartel" ? new[] { "Afilar, engrasar, repetir.", "Mañana me toca la muralla norte. Otra vez.", "Descanso. Es una orden." } : r.template == "capilla" ? new[] { "Rezo por los que están en el camino.", "Hoy he encendido tres velas. Una por ti." } : new[] { "El maestro dice que golpeo como si pidiera perdón.", "¿Ves esa abolladura? Es mía." };
                if (r.template == "posada") { w.talk = q => UIRoot.ShowDialog(q.who.ToUpperInvariant() + ": " + (Random.value < 0.6f ? Rumors.Hear(WorldSim.Nearest(r.outside)) : q.lines[Random.Range(0, q.lines.Length)])); }
                _guests.Add(w);
            }
            if (_guests.Count >= 2) StartCoroutine(Chat(_guests[0], _guests[1], FolkLife.Topic(WorldSim.Nearest(r.outside)))); HiddenPlaces.Nook(r);
        }
        void Empty() { foreach (var g in _guests) if (g) g.Return(); _guests.Clear(); }
    }

    /// <summary>A sack on somebody's shoulder: gone when the porter goes back to the pool.</summary>
    public class Carried : MonoBehaviour { public Walker w; void LateUpdate() { if (w == null || w.role != "porteador") Destroy(gameObject); } void OnDisable() { Destroy(gameObject); } }
    /// <summary>Something that still smokes.</summary>
    public class Smoulder : MonoBehaviour { float _t; void Update() { if (Time.time < _t) return; _t = Time.time + 0.18f; if (Walker.OnScreen(transform.position)) Motes.One((Vector2)transform.position + Random.insideUnitCircle * 0.3f, new Vector2(0.15f, 0.8f), new Color(0.3f, 0.28f, 0.28f, 0.7f), 1.6f, 3f, false); } }

    /// <summary>Whoever runs the feast: one activity for each kind, with a prize once a day.</summary>
    public static class FestivalHost
    {
        public static void Place(Transform root, Festivals.Fest f, Vector2 at)
        {
            if (at == Vector2.zero) return; var w = Walker.Rent(Looks.Any(false), at, "Maestro de fiesta", "anfitrion"); if (w == null) return; w.coward = false; w.lines = new[] { f.line, "¡Acércate! Hoy todos son del pueblo." }; w.talk = _ => Open(f); w.Tint(new Color(1f, 0.9f, 0.7f)); root.gameObject.AddComponent<HostTie>().w = w;
        }
        static string Key(Festivals.Fest f) => $"fiesta_{f.town}_{GameManager.State.day}";
        static readonly (string id, int pts)[] Fish = { ("pez_dorado", 10), ("pez_magma", 6), ("pez_hielo", 5), ("anguila", 4), ("salmon", 3), ("trucha", 2) };
        static readonly string[] Crops = { "calabaza", "maiz", "trigo", "tomate", "zanahoria" };

        static void Open(Festivals.Fest f)
        {
            var s = GameManager.State; bool done = s.Has(Key(f)); string what, act; System.Action go = null;
            switch (f.kind)
            {
                case "torneo": what = "Tres asaltos contra bestias capturadas. Si aguantas, la bolsa es tuya."; act = "Entrar al torneo"; go = () => { s.Set(Key(f)); Tourney.Begin(f); }; break;
                case "pesca": { var best = Fish.FirstOrDefault(x => s.InBag(x.id) > 0); what = "Enséñame tu mejor pez. Cuanto más raro, mejor bolsa."; act = best.id != null ? "Entregar " + CraftDB.Get(best.id).name.ToLowerInvariant() : "Aún no he pescado nada"; if (best.id != null) go = () => { s.Consume(best.id, 1, false); Prize(f, 25 + best.pts * 14, 40); }; break; }
                case "cosecha": { var c = Crops.FirstOrDefault(x => s.InBag(x) >= 5); what = "Trae cinco piezas de tu huerto y el pueblo comerá contigo."; act = c != null ? "Entregar 5 de " + CraftDB.Get(c).name.ToLowerInvariant() : "Aún no tengo cinco"; if (c != null) go = () => { s.Consume(c, 5, false); WorldSim.StateOf(f.town).stock[WorldSim.Grain] += 10; Prize(f, 70, 60); Pickup.GrantOrDrop("tarta_manzana", 2, PlayerController.Current.transform.position); }; break; }
                case "rito": what = "Enciende una vela y guarda silencio un momento. Quita lo que pesa."; act = "Participar en el rito"; go = () => { var p = PlayerController.Current; s.hp = s.maxHP; p.health.Init(s.maxHP, s.hp); p.RestoreStamina(); Fx.Spawn(FxKind.Heal, p.Body); Motes.Burst(p.Body, new Color(1f, 0.9f, 0.5f), 30, 2f); Factions.Please("orden", 5); Prize(f, 0, 80); }; break;
                default: what = "Hoy todos los precios bajan. Y prueba suerte: diez monedas, un dado, el doble o nada."; act = "Jugar a los dados (10)"; go = () => { if (s.coins < 10) { UIRoot.Toast("TE FALTAN MONEDAS", 1.5f); return; } s.Set(Key(f)); s.coins -= 10; if (Random.value < 0.5f) { s.coins += 20; Sfx.Play("coin"); UIRoot.Toast("¡GANAS! +20 MONEDAS", 2f); } else { Sfx.Play("error"); UIRoot.Toast("PIERDES. EL DADO NO TIENE AMIGOS", 2f); } }; break;
            }
            WorldUI.Choice(f.name, done ? f.line + " Tú ya has cumplido por hoy: disfruta." : f.line + "\n" + what, done ? new[] { "Comerciar", "Disfrutar" } : new[] { act, "Comerciar", "Disfrutar" },
                done ? new System.Action[] { () => WorldUI.OpenShop("exotic", ""), WorldUI.CloseAll } : new System.Action[] { () => { WorldUI.CloseAll(); go?.Invoke(); }, () => WorldUI.OpenShop("exotic", ""), WorldUI.CloseAll });
        }
        public static void Prize(Festivals.Fest f, int coins, int xp)
        {
            var s = GameManager.State; s.Set(Key(f)); coins += coins > 0 ? s.level * 3 : 0; s.coins += coins; Progression.AddXP(xp + s.level * 6); var t = WorldSim.Get(f.town); Factions.Please(t.faction, 4); t.State.mood = Mathf.Min(100, t.State.mood + 8);
            foreach (var d in NpcDB.All) if (d.town == t.place) s.Memory(d.id).Note("fiesta"); WorldSim.Tell(t.id, "fiesta", $"{s.DisplayName} deja huella en la {f.name}."); UIRoot.TitleCard(f.name.ToUpperInvariant(), coins > 0 ? $"+{coins} MONEDAS · EL PUEBLO TE APLAUDE" : "EL PUEBLO TE ACOGE COMO A UNO DE LOS SUYOS"); Sfx.Play("victory", 0.6f); GameManager.AutoSave();
        }
    }
    /// <summary>The host goes home when the garlands come down.</summary>
    public class HostTie : MonoBehaviour { public Walker w; void OnDestroy() { if (w) w.Return(); } }

    /// <summary>The tournament: three rounds in the square, guards looking on with their arms crossed.</summary>
    public class Tourney : MonoBehaviour
    {
        Festivals.Fest _f; int _round; readonly List<EnemyController> _foes = new List<EnemyController>(); float _wait; Vector2 _at;
        public static Tourney Current { get; private set; }
        public static void Begin(Festivals.Fest f) { var t = new GameObject("Tourney").AddComponent<Tourney>(); t._f = f; t._at = PlayerController.Current.transform.position; t._wait = Time.time + 2f; CastleGuard.Truce = true; Current = t; UIRoot.TitleCard("TORNEO", "PRIMER ASALTO"); }
        void Update()
        {
            var p = PlayerController.Current; if (p == null || p.health.IsDead || ((Vector2)p.transform.position - _at).magnitude > 24f) { UIRoot.Toast("EL TORNEO TERMINA PARA TI", 2.2f); Destroy(gameObject); return; }
            if (Time.time < _wait) return; _wait = Time.time + 0.5f; foreach (var e in _foes) if (e != null && !e.health.IsDead) return;
            if (_round == 3) { FestivalHost.Prize(_f, 140, 160); var it = ItemDB.RollFor(GameManager.State, Rarity.Rare, Rarity.Epic); if (it != null) Pickup.DropItem(it, (Vector2)p.transform.position + Vector2.up * 0.5f); Destroy(gameObject); return; }
            _round++; _foes.Clear(); string[] types = _f.town == "valgrimm" ? new[] { "WolfWarrior", "OrcFrost" } : new[] { "GoblinRider", "Minotaur" }; if (_round > 1) UIRoot.Toast($"ASALTO {_round} DE 3", 1.8f);
            for (int i = 0; i < _round + 1; i++) { Vector2 at = _at; for (int k = 0; k < 20; k++) { at = _at + Random.insideUnitCircle.normalized * Random.Range(4f, 7f); if (Walker.Open(at, 0.35f)) break; } var pf = GameAssets.I.EnemyPrefab(types[_round == 3 && i == 0 ? 1 : 0]); if (pf == null) continue; var e = Instantiate(pf, at, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.activeAt = ActiveTime.Always; e.Setup(_round == 3 && i == 0 ? EnemyRank.Elite : EnemyRank.Normal, GameManager.State.Threat, false); _foes.Add(e); }
        }
        void OnDestroy() { CastleGuard.Truce = false; if (Current == this) Current = null; foreach (var e in _foes) if (e != null && !e.health.IsDead) Destroy(e.gameObject); }
    }
}
