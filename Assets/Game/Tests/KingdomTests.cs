using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace WoodsGame.Tests
{
    /// <summary>The six kingdoms (2026-12-26): gates, capitals, every door and stair, the courts, their days, saving inside.</summary>
    public class KingdomTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth() { SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.4f); Safe(); }
        static void Safe() { S.maxHP = 9999; S.hp = 9999; Hero.health.Init(9999, 9999); }
        static IEnumerator In(string id, int hour = 10) { DayNight.SkipTo(hour); var d = Realms.Get(id); RealmCity.Enter(d); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, "ciudad " + id); yield return new WaitForSeconds(0.8f); Safe(); }
        static IEnumerator Room(string id) { GameManager.EnterInterior(RealmCity.I.rooms[id]); yield return WorldTests.Until(() => Interior.Current == RealmCity.I.rooms[id] && !GameManager.Transitioning, 10f, "sala " + id); yield return new WaitForSeconds(0.5f); }
        static IEnumerator Go(Vector2 at) { WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(0.9f); }
        static IEnumerator Shot(string n) => WorldScreenshots.Shot("reino_" + n);
        static bool Clear(Vector2 at) { foreach (var c in Physics2D.OverlapCircleAll(at + Vector2.up * 0.15f, 0.2f)) if (!c.isTrigger && c.GetComponentInParent<Actor>() == null && c.GetComponentInParent<RealmBar>() == null && (c.attachedRigidbody == null || c.attachedRigidbody.bodyType == RigidbodyType2D.Static)) return false; return true; }

        [UnityTest, Timeout(300000)] public IEnumerator Walk_North() => Walk("valtherion", "noxheim", "valgrimm");
        [UnityTest, Timeout(300000)] public IEnumerator Walk_South() => Walk("aurelith", "mirasol", "ytzala");
        /// <summary>The road of the world leads to the gate, and the hero walks in on his own feet, without any loading.</summary>
        static IEnumerator Walk(params string[] ids)
        {
            yield return Earth(); var wi = WorldInfo.Current; var bad = new List<string>(); var input = (VirtualInput)GameInput.Source;
            foreach (var id in ids)
            {
                var d = Realms.Get(id); var l = RealmLand.Of(d); int H = wi.height; Vector2Int C(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), H - 1 - Mathf.FloorToInt(p.y)); Vector2 P(Vector2Int c) => new Vector2(c.x + 0.5f, H - 1 - c.y + 0.4f);
                var s = C(l.gate + Vector2.down); var from = new Dictionary<Vector2Int, Vector2Int> { [s] = s }; var q = new Queue<Vector2Int>(); q.Enqueue(s); Vector2Int? end = null; bool Road(Vector2Int c) => "_=p".IndexOf(wi.Cell(c.x, c.y)) >= 0 && !RealmLand.InCity(c.x, c.y);
                while (q.Count > 0) { var c = q.Dequeue(); if (!RealmLand.Covers(c.x, c.y) && from.Count > 40) { end = c; break; } foreach (var v in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + v; if (!from.ContainsKey(n) && Road(n)) { from[n] = c; q.Enqueue(n); } } }
                if (end == null) { bad.Add(id + ": el camino no sale de su tierra (" + from.Count + " casillas)"); continue; }
                var way = new List<Vector2>(); for (var c = end.Value; c != s; c = from[c]) way.Add(P(c)); yield return Shot("tierra_" + id + "_cruce");
                for (int i = 0; i < way.Count; i++) { if (i % 16 == 0) { yield return Go(way[i]); if (i == 0 || i == way.Count / 32 * 16) yield return Shot("tierra_" + id + (i == 0 ? "_inicio" : "_camino")); } var hit = Physics2D.OverlapCircleAll(way[i] + Vector2.up * 0.15f, 0.2f).FirstOrDefault(c => !c.isTrigger && c.GetComponentInParent<Actor>() == null && (c.attachedRigidbody == null || c.attachedRigidbody.bodyType == RigidbodyType2D.Static)); if (hit) bad.Add($"{id}: choca en {way[i]} con {hit.name}"); }
                yield return Go(RealmGate.SpotOf(d)); yield return new WaitForSeconds(0.6f); if (RealmCity.I == null || RealmCity.I.def != d) bad.Add(id + ": la ciudad no está"); if (RealmCity.PlayerInside) bad.Add(id + ": ya dentro"); yield return Shot("tierra_" + id + "_puerta"); Safe();
                input.move = Vector2.up; float t = Time.time + 7f; while (Time.time < t && !(RealmCity.Here == d && Hero.transform.position.y > l.city.yMin + 5f)) { if (GameManager.Transitioning) bad.Add(id + ": hubo una carga"); yield return null; } input.move = Vector2.zero;
                if (RealmCity.Here != d) bad.Add($"{id}: no entra andando, se queda en {Hero.transform.position} (puerta {l.gate})"); if (!S.Has("reino_" + id)) bad.Add(id + ": no cuenta la visita"); yield return new WaitForSeconds(0.5f); yield return Shot("tierra_" + id + "_dentro");
                input.move = Vector2.down; t = Time.time + 7f; while (Time.time < t && RealmCity.PlayerInside) yield return null; yield return new WaitForSeconds(0.4f); input.move = Vector2.zero; if (RealmCity.PlayerInside) bad.Add(id + ": no sale andando");
                Debug.Log($"REINO tierra {id}: camino {way.Count}, piezas {RealmLand.Pieces}, region {wi.RegionAt(l.gate + Vector2.down * 2)}"); foreach (var side in new[] { new Vector2(l.city.xMin - 9f, l.city.center.y), new Vector2(l.city.center.x, l.city.yMax + 7f) }) { yield return Go(side); yield return Shot("tierra_" + id + (side.x < l.city.xMin ? "_oeste" : "_norte")); }
            }
            Assert.IsEmpty(bad, string.Join("; ", bad.Take(12)));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Sea_IsSailedBetweenTheContinents()
        {
            yield return Earth(); var bad = new List<string>(); var wi = WorldInfo.Current; SeaLife.Force = 0.2f; Assert.GreaterOrEqual(SeaRoutes.All.Count, 6);
            foreach (var r in SeaRoutes.All)
            {
                foreach (var at in new[] { r.a, r.b }) if (!wi.Walkable(at)) bad.Add(r.id + " desembarca en mal sitio " + at); foreach (var p in r.pts) if (wi.Cell(Mathf.FloorToInt(p.x), wi.height - 1 - Mathf.FloorToInt(p.y)) != 'O') { bad.Add(r.id + " cruza tierra en " + p); break; }
                yield return Go(r.a); yield return Shot("mar_" + r.id + "_muelle"); if (!Clear(r.a)) bad.Add(r.id + " muelle a tapado"); SeaRide.Begin(r, true, null); Assert.IsTrue(SeaRide.On); float half = r.length / 2f / 5.2f; yield return new WaitForSeconds(Mathf.Min(half, 9f)); yield return Shot("mar_" + r.id + "_travesia"); if (r.length > 80f) Time.timeScale = 5f;
                float t = Time.time + 90f; while (SeaRide.On && Time.time < t) yield return null; Time.timeScale = 1f; yield return null; if (SeaRide.On || Vector2.Distance(Hero.transform.position, r.b) > 1f) bad.Add(r.id + " no llega: " + Hero.transform.position); if (!Hero.GetComponent<Rigidbody2D>().simulated || Hero.health.Invulnerable && Time.time > t) bad.Add(r.id + " deja mal al héroe"); yield return Go(r.b); if (!Clear(r.b)) bad.Add(r.id + " muelle b tapado"); yield return Shot("mar_" + r.id + "_llegada");
            }
            SeaLife.Force = -1f; Debug.Log("REINO mar: " + string.Join(", ", SeaRoutes.All.Select(r => r.id + " " + (int)r.length))); Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Saves_WorkBeyondTheOldEdges()
        {
            yield return Earth(); foreach (var at in new[] { new Vector2(-61.5f, 262.5f), new Vector2(130f, 505f), new Vector2(560f, -290f) })
            {
                S.pinX = at.x; S.pinY = at.y; Assert.IsTrue(S.HasPin); GameManager.SetRestPoint(at, "World"); Assert.IsTrue(S.HasRest); Assert.AreEqual("World", GameManager.ResumeMap(S)); Assert.IsTrue(GameManager.ArrivalPoint("World", out var got, out _)); Assert.AreEqual(at, got);
            }
            S.pinX = S.pinY = S.saveX = S.saveY = -1; Assert.IsFalse(S.HasPin); Assert.IsFalse(S.HasRest);
        }

        static IEnumerator Tour(string id)
        {
            yield return Earth(); foreach (var r in new[] { id }) { S.realms.Clear(); Realms.Of(r).rank = 5; } yield return In(id); var c = RealmCity.I; var bad = new List<string>(); Assert.IsFalse(WorldInfo.PlayerUnderground); Assert.IsFalse(WorldSim.Outside); Assert.IsNotNull(RealmCity.MapTexture()); yield return Shot(id + "_entrada");
            void Check(string what, Vector2 at) { if (!RealmCity.Walkable(at) || !Clear(at)) bad.Add(what + " " + (at.x < 3000 ? at - c.Streets.min : at - RealmCity.OriginOf(c.def.Index))); }
            c.Stream(c.Plaza, true); foreach (var p in c.posts) Check("puesto " + p.kind, p.at); foreach (var kv in c.rooms) { Check("entrada " + kv.Key, kv.Value.entry); Check("fuera " + kv.Key, kv.Value.outside); if (Interior.At(kv.Value.entry) != kv.Value) bad.Add("sala " + kv.Key + " mal medida"); }
            foreach (var st in c.stairs) Check("escalera " + st.to, (Vector2)st.transform.position + Vector2.down * 1.2f);
            foreach (var k in "trono vestibulo comedor cocina biblioteca capilla consejo mapas audiencias armeria rey reina heredero1 heredero2 tesoro mago balcon mazmorra secreta militar comercio".Split(' ')) { if (c.Get(k) == null) bad.Add("falta la zona " + k); else if (c.SpotIn(k, 3) == null) bad.Add("sin sitio en " + k); }
            if (c.Path(c.Entry, c.Plaza) == null || c.Path(c.Plaza, c.CastleDoor + Vector2.down * 2f) == null) bad.Add("sin camino al castillo");
            yield return Go(c.Plaza + Vector2.down * 3f); yield return new WaitForSeconds(1f); Assert.Greater(RealmFolk.I.Bodies, 3, "hay gente en la plaza"); Assert.AreEqual("reino_" + id, Sfx.CurrentTrack, "la capital tiene su música"); yield return Shot(id + "_plaza"); yield return Go(c.CastleDoor + Vector2.down * 3f); yield return Shot(id + "_castillo");
            yield return Room("castillo"); foreach (var k in new[] { "trono", "comedor", "biblioteca", "consejo", "audiencias" }) { var a = c.Get(k).rect; yield return Go(c.SpotIn(k, 3).Value); if (k == "trono") { var u = c.uses.Find(x => x.kind == "audiencia"); yield return Go(u.at + Vector2.down * 1.2f); Assert.IsNotNull(RealmFolk.I.Post("monarca").w, "hay alguien en el trono"); yield return Shot(id + "_trono"); } else if (id == "valtherion" || id == "noxheim") yield return Shot(id + "_" + k); }
            var up = c.stairs.First(s => s.to == "alta"); up.Interact(Hero); yield return WorldTests.Until(() => Interior.Current == c.rooms["alta"] && !GameManager.Transitioning, 10f, "planta alta"); yield return Shot(id + "_alta"); var down = c.stairs.First(s => s.back && c.rooms["alta"].bounds.Contains(s.transform.position)); down.Interact(Hero); yield return WorldTests.Until(() => Interior.Current == c.rooms["castillo"] && !GameManager.Transitioning, 10f, "vuelta"); Assert.Less(Vector2.Distance(Hero.transform.position, up.transform.position), 2f);
            int seen = 0; foreach (var kv in c.rooms.Where(x => x.Key != "castillo" && x.Key != "alta" && x.Key != "mazmorra").GroupBy(x => x.Value.template).Select(g => g.First()).ToList()) { Interior.Current = kv.Value; yield return Go(kv.Value.entry); if (Interior.Current != kv.Value) bad.Add("no se queda en " + kv.Value.title); if (seen++ < 4 && id != "aurelith") yield return Shot(id + "_sala_" + kv.Value.template); }
            GameManager.ExitInterior(); yield return WorldTests.Until(() => Interior.Current == null && !GameManager.Transitioning, 10f, "a la calle"); Assert.IsTrue(RealmCity.PlayerInside); if (id == "ytzala" || id == "noxheim") { DayNight.SkipTo(21); yield return Go(c.Plaza); yield return new WaitForSeconds(2.2f); yield return Shot(id + "_noche"); }
            Debug.Log($"REINO {id}: sectores {c.SectorsAwake} trozos {c.ChunksLoaded} dibujos {RealmArt.Loaded} cuerpos {RealmFolk.I.Bodies}"); Assert.Less(c.SectorsAwake, 40); Assert.Less(c.ChunksLoaded, 30); Assert.IsEmpty(bad, string.Join("; ", bad));
        }
        [UnityTest, Timeout(300000)] public IEnumerator Tour_Valtherion() => Tour("valtherion");
        [UnityTest, Timeout(300000)] public IEnumerator Tour_Aurelith() => Tour("aurelith");
        [UnityTest, Timeout(300000)] public IEnumerator Tour_Noxheim() => Tour("noxheim");
        [UnityTest, Timeout(300000)] public IEnumerator Tour_Valgrimm() => Tour("valgrimm");
        [UnityTest, Timeout(300000)] public IEnumerator Tour_Mirasol() => Tour("mirasol");
        [UnityTest, Timeout(300000)] public IEnumerator Tour_Ytzala() => Tour("ytzala");

        [UnityTest, Timeout(300000)]
        public IEnumerator Map_ShowsTheWholeWorld_ToANewHero()
        {
            yield return Earth(); yield return new WaitForSeconds(1.5f); WorldUI.ToggleMap(); yield return new WaitForSecondsRealtime(1.2f); Assert.IsTrue(WorldUI.MapOpen); Assert.IsTrue(WorldUI.MapShowsWorld); var names = WorldUI.MapNames; string all = string.Join("|", names);
            foreach (var d in Realms.All) Assert.IsTrue(all.Contains("CAPITAL DE " + d.name.ToUpperInvariant()), "falta " + d.name); foreach (var k in CastleKeeps.All) Assert.IsTrue(all.Contains(k.name), "falta " + k.name);
            foreach (var k in SouthLands.Places) Assert.IsTrue(all.Contains(k.name), "falta " + k.name); foreach (var m in MapDB.Places) if (m.kind != "cave") Assert.IsTrue(all.Contains(m.title), "falta " + m.title); Debug.Log($"REINO mapa: {names.Count} marcas, {names.Count(n => n.StartsWith("CUEVA"))} cuevas, {names.Count(n => n.StartsWith("JEFE"))} jefes");
            foreach (var w in Object.FindObjectsByType<WorldLook>(FindObjectsSortMode.None)) w.enabled = false;   // the photo puts the menus under the camera: the season must not dye them
            yield return Shot("mapa_entero"); var at = RealmGate.ArrivalOf(Realms.Get("aurelith")); for (int i = 0; i < 3; i++) WorldUI.MapZoom(1, at); yield return new WaitForSecondsRealtime(1f); yield return Shot("mapa_x3"); for (int i = 0; i < 4; i++) WorldUI.MapZoom(1, at); yield return new WaitForSecondsRealtime(1f); yield return Shot("mapa_x12");
            at = RealmGate.ArrivalOf(Realms.Get("mirasol")); WorldUI.MapZoom(-1, at); yield return new WaitForSecondsRealtime(1f); yield return Shot("mapa_sur_x8"); WorldUI.CloseAll();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Soundtrack_PlaysForEveryLand_InStereo_AndLeavesMemory()
        {
            yield return Earth(); var bad = new List<string>(); int n = 0; var own = SpawnDirector.Table.Keys.Select(MusicDirector.Tierra).Where(x => x != null).ToList(); Assert.AreEqual(25, own.Count); Assert.AreEqual(25, own.Distinct().Count(), "every land its own piece"); foreach (var id in "region_a region_b region_c region_d region_e region_f region_g region_h region_i region_j region_k region_l region_m region_n region_o region_p castle city_valle city_ciudadela city_puerto int_casa int_posada int_capilla int_herreria camp menu combat combat_elite reino_valtherion reino_aurelith reino_noxheim reino_valgrimm reino_mirasol reino_ytzala".Split(' ').Concat(SpawnDirector.Table.Keys.Select(MusicDirector.Tierra).Where(x => x != null)))
            {
                MusicDirector.Force = id; float end = Time.unscaledTime + 4f; while (Time.unscaledTime < end && !(Sfx.CurrentTrack == id && Sfx.Director.CurrentVolume > 0.02f)) yield return null; if (Sfx.CurrentTrack != id || Sfx.Director.CurrentVolume <= 0.02f) { bad.Add(id + " no suena"); continue; }
                var day = Resources.Load<AudioClip>("Musica/music_" + id + "_loop"); if (day == null) { bad.Add(id + " sin pista"); continue; } if (day.channels != 2 || day.length < 60) bad.Add($"{id} {day.channels}c {day.length}s"); var night = Resources.Load<AudioClip>("Musica/music_" + id + "_night"); if (night != null) { n++; if (night.samples != day.samples) bad.Add($"{id} noche {night.samples} dia {day.samples}"); }
            }
            MusicDirector.Force = null; yield return new WaitForSeconds(3f); int loaded = Resources.FindObjectsOfTypeAll<AudioClip>().Count(c => c.name.StartsWith("music_reino")); Debug.Log($"REINO musica: noches {n}, reinos en memoria {loaded}"); Assert.AreEqual(19, n); Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        static void Pick(string say) { var m = Object.FindObjectsByType<MenuList>(FindObjectsSortMode.None).First(x => x.isActiveAndEnabled); Assert.IsTrue(m.Choose(say), "no está la opción «" + say + "»"); }

        [UnityTest, Timeout(300000)]
        public IEnumerator Throne_ErrandTitleSecretAndCrown()
        {
            yield return Earth(); yield return In("mirasol"); var c = RealmCity.I; var d = c.def; var r = Realms.Of(d.id); yield return Room("castillo"); yield return Go(c.uses.Find(x => x.kind == "audiencia").at + Vector2.down * 0.6f); Walker King() => RealmFolk.I.Post("monarca").w; Assert.IsNotNull(King());
            Assert.IsTrue(c.bars.All(b => b.Shut), $"rank {r.rank}: " + string.Join(", ", c.bars.Select(b => $"{b.room} pide {b.need}"))); King().Interact(Hero); yield return new WaitForSecondsRealtime(0.6f); yield return Shot("audiencia"); Pick("¿En qué puedo servir?"); yield return null; Pick("Contad conmigo"); yield return null; Assert.AreEqual("caza", r.errand); Assert.IsFalse(Court.ErrandDone(d)); Assert.IsTrue(Quests.Visible(S).Any(q => q.id == "rey_encargo_" + d.id), "el encargo no sale en las misiones: " + string.Join(", ", Quests.Visible(S).Select(q => q.id)));
            PlayerState.AddTo(S.huntKills, r.what, r.need); Assert.IsTrue(Court.ErrandDone(d)); int coins = S.coins; King().Interact(Hero); yield return null; Pick("El encargo está cumplido"); yield return null; Assert.Greater(S.coins, coins); Assert.AreEqual("", r.errand); Assert.Greater(r.favor, 12f); WorldUI.CloseAll();
            King().Interact(Hero); yield return null; Pick("Recibir los honores"); yield return new WaitForSeconds(4.5f); Assert.AreEqual(1, r.rank); r.favor = 55; r.rank = 3; yield return new WaitForSeconds(0.5f); Assert.IsFalse(c.bars.First(b => b.room == "consejo").Shut); Assert.IsTrue(c.bars.First(b => b.room == "tesoro").Shut);
            S.Set("reino_prueba_" + d.id); King().Interact(Hero); yield return null; Pick("Majestad, hay una conspiración"); yield return null; Pick("Aquí están las pruebas"); yield return null; Assert.IsTrue(S.Has("reino_trama_fin_" + d.id)); Assert.Less(r.houses.Min(), -30); WorldUI.CloseAll();
            r.crownDay = S.day; string old = Realms.RulerName(d); King().Interact(Hero); yield return null; Pick("Hablar de la sucesión"); yield return null; Pick("A " + d.heir1.name); yield return new WaitForSeconds(3f); yield return Shot("coronacion"); Assert.AreNotEqual(old, Realms.RulerName(d)); yield return WorldTests.Until(() => King() != null, 6f, "nuevo monarca"); StringAssert.Contains(d.heir1.name, King().who);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Days_FestivalParadeTournamentSiege_AndLife()
        {
            yield return Earth(); var d = Realms.Get("valgrimm"); int Day(string e, int slot) { for (int k = S.day; k < S.day + 9; k++) if (Court.EventOf(d, k, slot) == e) return k; Assert.Fail("nunca hay " + e); return 0; }
            Realms.Of(d.id).siegeDay = 999; Realms.Of(d.id).tick = 1; int go = Day("desfile", 0); S.day = go; Realms.Of(d.id).tick = go; yield return In(d.id, 9); var c = RealmCity.I; yield return Go(c.CastleDoor + Vector2.down * 6f); yield return WorldTests.Until(() => Court.Now == "desfile" && RealmFolk.Crowd.Count > 8, 12f, "desfile"); var first = RealmFolk.Crowd[6]; Vector2 was = first.transform.position; yield return new WaitForSeconds(9f); yield return Shot("desfile");
            if (Vector2.Distance(was, first.transform.position) <= 4f)
            {
                var path = c.Path(c.CastleDoor + Vector2.down * 2f, c.Plaza + Vector2.down * 2f); Debug.Log($"REINO desfile: now={Court.Now} yo={(Vector2)first.transform.position} quien={first.who} meta={first.Goal} ocupado={first.busy} pausa={GameManager.Paused} camino={(path == null ? "nulo" : string.Join(" ", path.Take(5)))}");
                foreach (var dir in new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right }) { var at = (Vector2)first.transform.position + dir * 0.5f; Debug.Log($"REINO desfile {dir}: libre={Walker.Open(at)} pisable={WorldInfo.Current.Walkable(at)} toca={string.Join(",", Physics2D.OverlapCircleAll(at + Vector2.up * 0.15f, 0.2f).Select(h => h.name + "/" + h.transform.root.name + "/" + h.isTrigger))}"); }
            }
            Assert.Greater(Vector2.Distance(was, first.transform.position), 4f, "el desfile avanza");
            S.day = Day("torneo", 1); Realms.Of(d.id).tick = S.day; S.clock = 15 * 60 + 5; yield return WorldTests.Until(() => Court.Now == "torneo" && RealmFolk.Crowd.Any(w => w.who.StartsWith("Maestro")), 12f, "torneo"); var host = RealmFolk.Crowd.First(w => w.who.StartsWith("Maestro")); yield return Go((Vector2)host.transform.position + Vector2.down); host.Interact(Hero); yield return null; Pick("Participar"); int won = 0; float end = Time.time + 60f;
            while (!S.Has("reino_torneo") && Time.time < end) { foreach (var e in EnemyController.Active.ToArray()) if (e && !e.health.IsDead && e.spawned) { e.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, attacker = Hero.transform }); won++; } yield return new WaitForSeconds(0.4f); } Assert.IsTrue(S.Has("reino_torneo"), "torneo ganado"); Assert.Greater(won, 5);
            var r = Realms.Of(d.id); S.day++; r.tick = S.day; r.siegeDay = S.day; S.clock = 15 * 60 + 2; yield return WorldTests.Until(() => Court.Siege, 12f, "asedio"); yield return Go(c.Entry + Vector2.up * 8f); yield return new WaitForSeconds(8f); yield return Shot("asedio"); Assert.Greater(EnemyController.Active.Count(e => e && e.spawned), 2); end = Time.time + 60f;
            while (Court.Siege && Time.time < end) { foreach (var e in EnemyController.Active.ToArray()) if (e && !e.health.IsDead && e.spawned) e.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, attacker = Hero.transform }); yield return new WaitForSeconds(0.4f); } Assert.IsTrue(S.Has("reino_asedio"), "asedio resistido"); Assert.Greater(r.siegeDay, S.day);
            while (Court.EventOf(d, S.day, 2) != "festival") S.day++; r.tick = S.day; S.clock = 20 * 60; yield return Go(c.Plaza); yield return WorldTests.Until(() => Court.Now == "festival" && RealmFolk.Crowd.Count > 5, 12f, "fiesta"); yield return new WaitForSeconds(2f); yield return Shot("fiesta");
            float un = r.unrest = 90; S.day += 1; yield return new WaitForSeconds(2.6f); Assert.Greater(r.crownDay, 0, "se habla de abdicar"); S.day += 6; yield return new WaitForSeconds(2.6f); Assert.AreNotEqual(0, r.reign);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Home_SleepSaveAndWakeInside()
        {
            yield return Earth(); yield return In("aurelith"); var c = RealmCity.I; var h = c.homes[0]; Realms.Of("aurelith").homes.Add(h.id); S.maxHP = 50; S.hp = 50; yield return Room(h.id); yield return Shot("casa_propia"); Vector2 at = Hero.transform.position; Assert.IsTrue(GameManager.AutoSave()); Assert.AreEqual(at.x, S.autoX, 0.5f);
            GameManager.Continue(); yield return WorldTests.Until(() => Hero != null && RealmCity.I != null && RealmCity.I != c && !GameManager.Transitioning, 60f, "carga dentro"); yield return new WaitForSeconds(1f); Assert.AreEqual("aurelith", RealmCity.Here.id); Assert.IsNotNull(Interior.Current); Assert.Less(Vector2.Distance(at, Hero.transform.position), 1.5f); Assert.Contains(h.id, Realms.Of("aurelith").homes);
            var old = JsonUtility.FromJson<PlayerState>("{\"level\":7,\"coins\":33}"); Assert.IsNotNull(old.realms); Assert.AreEqual(0, old.realms.Count);
        }
    }
}
