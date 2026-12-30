using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The extra shots of the long standing-up video (2026-12-28): everything the game has, one chapter after another. No bosses.</summary>
    public partial class VideoTrailer
    {
        static IEnumerator Go(Vector2 at, float wait = 2.6f) { WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(wait); }
        IEnumerator Walked(string name, float zoom, Vector2 way, float secs) { Hero.health.Init(900, 900); var f = Film.Roll(name, true, zoom); yield return Stroll(way, secs); f.Cut(); }

        [UnityTest, Timeout(900000)] public IEnumerator La_Monturas()
        {
            yield return Earth("ranger"); Vector2 m = Meadow(); S.level = 40;
            foreach (var d in Mount.All) { S.mounts.Add(d.id); S.mount = d.id; S.clock = d.id == "ciervo" ? 1260 : 600; yield return Go(m + Vector2.left * 3f); Mount.Toggle(Hero); yield return null; yield return Walked("montura_" + d.id, 0.7f, Vector2.right, 2.6f); if (Mount.Riding) Mount.Toggle(Hero); yield return null; }
            S.clock = 600; foreach (var id in new[] { "zorro", "dragoncito", "hada", "perro" }) { if (!S.pets.Contains(id)) S.pets.Add(id); S.pet = id; yield return Go(m + Vector2.left * 3f, 3.5f); yield return Walked("mascota_" + id, 0.5f, Vector2.right, 2.4f); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator Lb_Estaciones()
        {
            yield return Earth("knight"); Vector2 s = Hero.transform.position, m = Meadow(); WeatherSystem.AutoCycle = false;
            foreach (int day in new[] { 1, 3, 5, 7 }) { S.day = day; S.clock = 600; yield return Go(m + new Vector2(-3f, 6f), 4f); yield return Go(m + Vector2.left * 3f, 2.5f); yield return Walked("estacion_" + Seasons.Current, 0.85f, Vector2.right, 2.6f); }
            S.day = 1; S.clock = 600; yield return Go(s, 3f); WeatherSystem.Current.SetSky(WeatherSystem.Sky.Storm, 0f); yield return new WaitForSeconds(1.5f); yield return Walked("tormenta", 0.85f, Vector2.right, 3.5f);
            WeatherSystem.Current.SetSky(WeatherSystem.Sky.Clear, 0f); DayNight.SkipTo(22); yield return Go(s, 3f); yield return Walked("noche", 0.85f, Vector2.right, 3.5f); WeatherSystem.AutoCycle = true;
        }
        [UnityTest, Timeout(900000)] public IEnumerator Lc_Base()
        {
            yield return Earth("dark"); var at = V2Tests.Meadow(Hero); if (at == Vector2.zero) { Debug.Log("[Video] sin prado"); yield break; } S.level = 12; yield return Go(at + new Vector2(0, -1f), 1f); S.clock = 600;
            void Put(string id, float x, float y) { var pc = System.Array.Find(BuildMode.Pieces, q => q.id == id); if (pc == null) { Debug.Log("[Video] no hay pieza " + id); return; } S.bag.Clear(); foreach (var (mat, n) in pc.cost) S.Give(mat, n); if (!V2Tests.BuildAt(id, at + new Vector2(x, y))) Debug.Log("[Video] no se pudo " + id + " " + x + "," + y); }
            string floor = BuildMode.Pieces.First(q => q.id.StartsWith("suelo")).id, wall = BuildMode.Pieces.First(q => q.id.StartsWith("pared")).id; var f = Film.Roll("base", true, 0.95f); yield return new WaitForSeconds(0.6f); IEnumerator P(string id, float x, float y) { Put(id, x, y); yield return new WaitForSeconds(0.13f); }
            for (int y = 0; y <= 2; y += 2) for (int x = -2; x <= 2; x += 2) yield return P(floor, x, y); for (int x = -2; x <= 2; x += 2) yield return P(wall, x, 4); yield return P("mueble_bed_single", -2f, 2.4f); yield return P("baul", 2f, 2.5f); yield return P("huerto", 4.6f, -1f); yield return P("huerto", 4.6f, 1.2f); foreach (var b in Object.FindObjectsByType<BuiltSpot>(FindObjectsSortMode.None)) if (b.data.kind == "huerto") { b.data.data = "trigo"; b.data.t = Homestead.Now - 5000; }
            yield return P("torre_flechas", -5f, 1f); yield return P("campana", -4f, -2.4f); for (int i = 0; i < 5; i++) { if (i != 2) yield return P("empalizada", -4 + i * 2, -5f); yield return P("empalizada", -4 + i * 2, 6f); } yield return P("torre_flechas", 6.4f, 3.4f); yield return new WaitForSeconds(1.8f); f.Cut();
            S.clock = 1200; Siege.I.Begin(); yield return new WaitForSeconds(5.5f); Hero.health.Init(900, 900); f = Film.Roll("asedio", true, 0.75f); yield return Fight(EnemyController.Active.Where(e => e && e.spawned && !e.isBoss).ToList(), 6f); f.Cut();
        }
        [UnityTest, Timeout(900000)] public IEnumerator Ld_Pesca()
        {
            yield return Earth("merc"); var wi = WorldInfo.Current; Vector2 s = Hero.transform.position, spot = s, dir = Vector2.zero;
            for (float r = 4f; r < 140f && dir == Vector2.zero; r += 2f) for (int k = 0; k < 36 && dir == Vector2.zero; k++) { var q = s + (Vector2)(Quaternion.Euler(0, 0, k * 10f) * Vector2.right) * r; if (!wi.Walkable(q) || !Walker.Open(q, 0.4f)) continue; foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.down }) if (Fishing.Water(q + d * 1.4f) && Fishing.Water(q + d * 3f) && Fishing.Water(q + d * 4f)) { spot = q; dir = d; break; } }
            S.clock = 1080; yield return Go(spot, 3f); Hero.Face(dir); Fishing.BiteDelay = 1.6f; var f = Film.Roll("pesca", true, 0.6f); yield return new WaitForSeconds(0.6f); Hero.Face(dir); Debug.Log("[Video] pesca " + Fishing.TryStart(Hero)); yield return new WaitForSeconds(2.2f); _in.Press("Attack"); yield return new WaitForSeconds(2f); f.Cut(); Fishing.BiteDelay = -1f;
            var m = Meadow(); S.clock = 600; yield return Go(m, 3f); Hero.Face(Vector2.right); var ch = Chest.SpawnTreasure(m + Vector2.right * 1.3f); f = Film.Roll("cofre", true, 0.45f); yield return new WaitForSeconds(0.9f); if (ch) ch.Interact(Hero); yield return new WaitForSeconds(1.8f); f.Cut();
            var v = SeaPorts.Get("puerto"); S.clock = 1020; yield return Go(v.at + v.dir * 1.2f, 3f); f = Film.Roll("puerto", true, 1.15f); yield return new WaitForSeconds(3f); f.Cut();
        }
        [UnityTest, Timeout(900000)] public IEnumerator Le_Castillos()
        {
            yield return Earth("royal"); foreach (var s in CastleKeeps.All.Where(x => "bdghj".IndexOf(x.biome) >= 0)) { S.clock = s.biome == 'd' ? 1290 : 1020; yield return Go(s.Gate + new Vector2(0, -6f), 3.2f); yield return Walked("castillo_" + s.biome, 1.35f, Vector2.up, 2.8f); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator Lf_Cuevas()
        {
            yield return Earth("crusader"); Debug.Log("[Video] puertas " + string.Join(" ", MapGate.All.Select(g => g.id))); int n = 0;
            foreach (var g in MapGate.All.Where(g => g && g.id != null && g.id.StartsWith("Cave") && !g.id.EndsWith(":IN")).Concat(MapGate.All.Where(g => g && g.id != null && g.id.StartsWith("Crypt") && !g.id.EndsWith(":IN"))).Take(4).ToArray())
            {
                yield return Go(g.arrival, 3f); yield return Walked("cueva_" + n, 0.85f, Vector2.up, 3f); Clean(); var foes = Foes(Hero.transform.position, "Skeleton", "SkeletonAxe", "Bat", "Skeleton"); var f = Film.Roll("cuevapelea_" + n, true, 0.6f); yield return Fight(foes, 3.5f); f.Cut(); Clean(); n++;
            }
        }
        [UnityTest, Timeout(900000)] public IEnumerator Lg_Corte()
        {
            yield return Earth("paladin"); var d = Realms.Get("valtherion"); DayNight.SkipTo(11); RealmCity.Enter(d); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, "ciudad"); yield return Go(RealmCity.I.Plaza + Vector2.down * 5f, 4f); yield return Walked("plaza", 0.85f, Vector2.up, 3f);
            var c = RealmCity.I; GameManager.EnterInterior(c.rooms["castillo"]); yield return WorldTests.Until(() => Interior.Current == c.rooms["castillo"] && !GameManager.Transitioning, 10f, "castillo"); var u = c.uses.Find(x => x.kind == "audiencia"); yield return Go(u.at + Vector2.down * 6f, 3f); yield return Walked("trono", 0.95f, Vector2.up, 3f); GameManager.ExitInterior(); yield return WorldTests.Until(() => Interior.Current == null && !GameManager.Transitioning, 10f, "calle");
            GameManager.EnterInterior(c.rooms[c.homes[0].id]); yield return WorldTests.Until(() => Interior.Current == c.rooms[c.homes[0].id] && !GameManager.Transitioning, 10f, "casa"); yield return new WaitForSeconds(1f); yield return Walked("casa", 0.7f, Vector2.up, 2f); GameManager.ExitInterior(); yield return WorldTests.Until(() => Interior.Current == null && !GameManager.Transitioning, 10f, "calle");
            var e = Realms.Get("valgrimm"); Realms.Of(e.id).siegeDay = 999; for (int k = 0; k < 20 && Court.EventOf(e, S.day, 2) != "festival"; k++) S.day++; Realms.Of(e.id).tick = S.day; S.clock = 20 * 60; RealmCity.Enter(e); yield return WorldTests.Until(() => RealmCity.PlayerInside && RealmCity.Here == e && !GameManager.Transitioning, 25f, "ciudad"); yield return Go(RealmCity.I.Plaza + Vector2.down * 3f, 8f); Debug.Log("[Video] fiesta " + Court.Now); yield return Walked("fiesta", 0.85f, Vector2.up, 3f);
        }
        [UnityTest, Timeout(900000)] public IEnumerator Lh_Sur()
        {
            yield return Earth("samurai"); var wi = WorldInfo.Current; const string want = "9065MY&@*R)%0+>!"; var found = new Dictionary<char, List<Vector2>>();
            for (int r = 4; r < 620; r += 5) for (int x = 4; x < 700; x += 5) { char g = SouthLands.TerrainRegion(x, r); if (want.IndexOf(g) < 0) continue; var p = SouthLands.World(x, r); bool ok = true; for (int i = -2; i <= 6 && ok; i++) ok = wi.Walkable(p + Vector2.right * i) && SouthLands.TerrainRegion(x + i, r) == g; if (!ok) continue; if (!found.ContainsKey(g)) found[g] = new List<Vector2>(); found[g].Add(p); }
            foreach (char g in want.Distinct()) { if (!found.TryGetValue(g, out var l)) { Debug.Log("[Video] sin sitio en " + g); continue; } var mid = new Vector2(l.Average(q => q.x), l.Average(q => q.y)); var at = l.OrderBy(q => (q - mid).sqrMagnitude).First(); S.clock = g == '!' || g == '%' ? 1200 : 600; yield return Go(at, 3.2f); Clean(); yield return Walked("sur_" + ((int)g), 1f, Vector2.right, 2.4f); }
        }
        IEnumerator Clase(string cls, params string[] foes) { yield return Earth(cls); Vector2 m = Meadow(); S.arrows = 60; yield return Go(m, 3f); Clean(); S.clock = 600; Hero.health.Init(900, 900); var l = Foes(m, foes); var f = Film.Roll("clase_" + cls, true, 0.52f); yield return Fight(l, 4.5f); f.Cut(); }
        [UnityTest, Timeout(900000)] public IEnumerator Li_Hacha() => Clase("dark", "Orc", "SkeletonAxe", "Skeleton", "Orc");
        [UnityTest, Timeout(900000)] public IEnumerator Lj_Espadachina() => Clase("blade", "GoblinRider", "Skeleton", "Orc", "Skeleton");
        [UnityTest, Timeout(900000)] public IEnumerator Lk_Arquera() => Clase("ranger", "Orc", "GoblinShaman", "Skeleton", "Orc");
        [UnityTest, Timeout(900000)] public IEnumerator Ll_Tecnicas()
        {
            foreach (var (cls, n) in new[] { ("mage", 7), ("knight", 7), ("paladin", 5) })
            {
                yield return Earth(cls); Vector2 m = Meadow(); S.level = 30; yield return Go(m, 3f); Clean(); S.clock = 600; var foes = Foes(m, "Orc", "SkeletonAxe", "Skeleton", "Orc"); foreach (var e in foes) e.health.Init(300); var f = Film.Roll("tecnicas_" + cls, true, 0.6f);
                foreach (var d in Spellbook.BookOf(S).Where(x => !x.boon).Take(n)) { var e = Near(foes.Where(x => x && !x.health.IsDead)); if (e == null) { foes = Foes(Hero.transform.position, "Orc", "SkeletonAxe", "Skeleton", "Orc"); e = foes[0]; } Hero.health.Init(900, 900); Hero.RestoreStamina(); S.Mana = S.MaxMana; S.spell = d.key; Hero.Face(((Vector2)(e.transform.position - Hero.transform.position)).normalized); yield return null; _in.Press("Special"); yield return new WaitForSeconds(1.4f); }
                f.Cut();
            }
        }
        /// <summary>Four heroes in one world, as it looks on line: the figures are the real ones of the other players, moved from here.</summary>
        [UnityTest, Timeout(900000)] public IEnumerator Lm_Amigos()
        {
            yield return Earth("knight"); Vector2 m = Meadow(); yield return Go(m, 3f); Clean(); S.clock = 600; var off = new[] { new Vector2(-1.7f, 0.9f), new Vector2(-1.9f, -1f), new Vector2(1.8f, -1.2f) }; var cls = new[] { "samurai", "maga", "ranger" }; var hs = new List<RemoteHero>(); var ms = new List<LiveCoop.Mate>();
            for (int i = 0; i < 3; i++) { var k = KnightClass.Get(cls[i]); var mate = new LiveCoop.Mate { key = "v" + i, name = "", cls = cls[i], weapon = k.startWeapon, at = m + off[i], hp = 50, maxHp = 50, play = true }; var h = RemoteHero.Make(mate); if (h) { hs.Add(h); ms.Add(mate); } }
            var an = Hero.GetComponentInChildren<Animator>(); var past = new List<(Vector2 p, int v, int a, int r, Vector2 f)>(); float next = 0; bool on = true;
            IEnumerator Drive() { while (on) { if (Time.time >= next) { next = Time.time + 0.1f; var st = an.GetCurrentAnimatorStateInfo(0); past.Add((Hero.transform.position, _in.move.sqrMagnitude > 0.1f ? 100 : 0, st.shortNameHash, (int)(st.normalizedTime % 1f * 100), Hero.facing)); for (int i = 0; i < hs.Count; i++) { var q = past[Mathf.Max(0, past.Count - 1 - (2 + i * 2))]; ms[i].at = q.p + off[i]; hs[i].Got(new CoopMsg { hp = 50, mh = 50, v = q.v, a = q.a, r = q.r, fx = Mathf.RoundToInt(q.f.x), fy = Mathf.RoundToInt(q.f.y) }); } } yield return null; } }
            Hero.StartCoroutine(Drive()); yield return new WaitForSeconds(0.5f); var f = Film.Roll("amigos", true, 0.65f); yield return Stroll(Vector2.right, 2.5f); var foes = Foes((Vector2)Hero.transform.position, "Orc", "Skeleton", "SkeletonAxe", "OrcBerserker", "GoblinRider"); yield return Fight(foes, 5f); f.Cut(); on = false; foreach (var h in hs) if (h) Object.Destroy(h.gameObject);
        }
        [UnityTest, Timeout(900000)] public IEnumerator Ln_Infierno()
        {
            yield return Earth("samurai"); HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 25f, "hell"); yield return new WaitForSeconds(1f); HellDimension.Finish(); var st = HellDimension.StoneSpots.ToArray(); for (int i = 0; i < st.Length; i++) { if (i == 4) continue; yield return Go(st[i] + Vector2.down * 1.2f, 2.8f); Clean(); yield return Walked("infierno_" + i, 1.15f, i % 2 == 0 ? Vector2.right : Vector2.left, 2.4f); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator Lo_Vacio()
        {
            yield return Earth("maga"); VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "void"); yield return new WaitForSeconds(1f); VoidDimension.Finish(); int n = 0; foreach (var (id, at) in VoidDimension.Stones.ToArray()) { yield return Go(at + Vector2.down * 1.5f, 2.6f); yield return Walked("vaciob_" + n, 1.1f, Vector2.left, 2.2f); Debug.Log("[Video] vacio " + n + " " + id); n++; }
        }
    }
}
