using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The caves far from people, and the guard of the six capitals: rounds on foot and on horseback, uniforms, tempers (2026-12-26).</summary>
    public class GuardTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth() { SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.4f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(10); }
        static IEnumerator Go(Vector2 at, float wait = 0.9f) { WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(wait); }

        static HashSet<Vector2Int> Reach(WorldInfo wi, Vector2 from)
        {
            var rocks = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name == "MountainBoulder").Select(x => (Vector2)x.position).ToList(); /* the boulders of a mountain stair are there to be broken */ var seen = new HashSet<Vector2Int>(); var q = new Queue<Vector2Int>(); var s = Vector2Int.FloorToInt(from); seen.Add(s); q.Enqueue(s);
            while (q.Count > 0) { var c = q.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + d; if (n.x > 725 || seen.Contains(n) || !wi.Walkable(new Vector2(n.x + 0.5f, n.y + 0.5f)) && !rocks.Any(k => (k - new Vector2(n.x + 0.5f, n.y + 0.5f)).sqrMagnitude < 5f)) continue; seen.Add(n); q.Enqueue(n); } }
            Debug.Log($"ALCANCE desde {from}: {seen.Count} casillas, {rocks.Count} rocas"); return seen;
        }

        const string RoadCells = "_pP#=H"; static bool OnRoad(WorldInfo w, Vector2 p) => RoadCells.IndexOf(w.Cell(Mathf.FloorToInt(p.x), w.height - 1 - Mathf.FloorToInt(p.y))) >= 0;
        /// <summary>A drawing of the ground in play, for looking into a failure.</summary>
        static void Draw(WorldInfo wi, string name, int x0, int x1, int y0, int y1, int step) { var b = new System.Text.StringBuilder(); for (int y = y1; y >= y0; y -= step) { b.Append(y).Append(' '); for (int x = x0; x <= x1; x += step) { char c = wi.Cell(x, wi.height - 1 - y); b.Append(wi.Walkable(new Vector2(x + 0.5f, y + 0.5f)) ? c : c == 'k' ? 'k' : '~'); } b.Append('\n'); } System.IO.File.WriteAllText("Logs/plano_" + name + ".txt", b.ToString()); }
        /// <summary>No cave in the middle of a road (2026-12-29): neither the mouths of the map nor the dens that raise themselves.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Caves_AreNotOnTheRoads()
        {
            yield return Earth(); var wi = WorldInfo.Current; var bad = new List<string>();
            var mouths = WorldPOI.All.Where(p => p.kind == "dungeon").Select(p => (p.poiName, at: (Vector2)p.transform.position)).ToList(); foreach (var p in SouthLands.Places.Where(p => p.kind != "castle")) if (!mouths.Any(m => m.poiName == p.name)) mouths.Add((p.name, SouthLands.World(p.x, p.r)));
            foreach (var m in mouths) { int n = 0; for (int x = -3; x <= 3; x++) for (int y = -1; y <= 3; y++) if (OnRoad(wi, m.at + new Vector2(x, y))) n++; if (n > 0) bad.Add($"{m.poiName} {m.at}: {n} casillas de camino"); }
            var fit = typeof(Dens).GetMethod("Fit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static); var rng = new System.Random(3); int dens = 0;
            for (int i = 0; i < 6000; i++) { var at = new Vector2(rng.Next(5, 715) + 0.5f, wi.height - 1 - rng.Next(5, 1100) + 0.5f); if (fit.Invoke(null, new object[] { wi, at }) == null) continue; dens++; for (int x = -4; x <= 4; x++) for (int y = -4; y <= 4; y++) if (OnRoad(wi, at + new Vector2(x, y))) { bad.Add("guarida en el camino " + at); x = 9; break; } }
            Debug.Log($"CAMINOS {mouths.Count} bocas, {dens} sitios de guarida"); Assert.Greater(dens, 50, "there must still be room for dens"); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Caves_AreFarFromTownsAndCapitals()
        {
            yield return Earth(); var wi = WorldInfo.Current; var bad = new List<string>(); var list = new List<string>();
            var rects = RealmLand.All.Select(l => (l.def.id, l.city)).Concat(WorldSim.Towns.Select(t => (t.id, t.Bounds))).ToList(); var land = Reach(wi, Hero.transform.position); land.UnionWith(Reach(wi, WorldSim.Get("aurora").Center + Vector2.down * 60f)); land.UnionWith(Reach(wi, RealmLand.Of(Realms.Get("mirasol")).gate + Vector2.down * 3f));
            var mouths = WorldPOI.All.Where(p => p.kind == "dungeon").Select(p => (p.poiName, at: (Vector2)p.transform.position)).ToList(); foreach (var p in SouthLands.Places.Where(p => p.kind != "castle")) if (!mouths.Any(m => m.poiName == p.name)) mouths.Add((p.name, SouthLands.World(p.x, p.r))); Assert.GreaterOrEqual(mouths.Count, 20, string.Join(", ", mouths.Select(m => m.poiName)));
            foreach (var m in mouths)
            {
                var near = rects.Select(r => (r.Item1, d: new Vector2(Mathf.Max(r.Item2.xMin - m.at.x, m.at.x - r.Item2.xMax, 0), Mathf.Max(r.Item2.yMin - m.at.y, m.at.y - r.Item2.yMax, 0)).magnitude)).OrderBy(x => x.d).First();
                list.Add($"{m.poiName} {m.at} {near.d:0} de {near.Item1}"); if (near.d < CaveSites.Clear - 1f) bad.Add(m.poiName + " a " + (int)near.d + " de " + near.Item1);
                if (!Enumerable.Range(1, 5).Any(k => land.Contains(Vector2Int.FloorToInt(m.at + Vector2.down * k)))) { var n = land.OrderBy(c => ((Vector2)c - m.at).sqrMagnitude).First(); var own = Reach(wi, m.at + Vector2.down * 2f); bad.Add($"{m.poiName}: no se llega andando (lo más cerca {n}, su propia tierra {own.Count} casillas, x {own.Min(c => c.x)}..{own.Max(c => c.x)}, y {own.Min(c => c.y)}..{own.Max(c => c.y)})"); }
            }
            Draw(wi, "grieta", 600, 719, 240, 372, 1); Draw(wi, "cienaga", 70, 115, 65, 90, 1); Debug.Log("CUEVAS " + string.Join(" | ", list));
            foreach (var id in "Dungeon_ReySepultado Dungeon_Escarcha Cave_Helada Cave_Minas Crypt_Real Crypt_Arena Cave_Raices Cave_Micelial Cave_Rocaroja Crypt_Bruma".Split(' '))
            {
                var g = MapGate.Find(id + ":IN"); var def = MapDB.Gate("World", id + ":IN"); if (def != null && (g == null || ((Vector2)g.transform.position - def.center).magnitude > 2f)) bad.Add(id + ": la puerta no está con su boca");
                Vector2 at = def != null ? def.arrival : SouthLands.World(SouthLands.Places.Find(p => p.id == id).x, SouthLands.Places.Find(p => p.id == id).r) + Vector2.down * 2f; if (def != null && !Walker.Open(at, 0.3f)) bad.Add(id + ": salida tapada"); yield return Go(at + Vector2.down, 1.2f); yield return WorldScreenshots.Shot("cueva_" + id);
            }
            var c = WorldPOI.All.FirstOrDefault(p => p.poiName.Contains("CIÉNAGA")); if (c) { yield return Go((Vector2)c.transform.position + Vector2.down * 2f, 1.2f); yield return WorldScreenshots.Shot("cueva_Cienaga"); }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [UnityTest, Timeout(300000)] public IEnumerator Guard_North() => Guard("valtherion", "noxheim", "valgrimm");
        [UnityTest, Timeout(300000)] public IEnumerator Guard_South() => Guard("aurelith", "mirasol", "ytzala");
        static IEnumerator Guard(params string[] ids)
        {
            yield return Earth(); var bad = new List<string>(); var pat = RealmPatrol.I; Assert.IsNotNull(pat);
            foreach (var id in ids)
            {
                yield return Go(RealmGate.SpotOf(Realms.Get(id)) + Vector2.down * 3f, 0.5f); float t = Time.time + 12f; while (Time.time < t && !pat.Count(id).ready) yield return null; if (!pat.Count(id).ready) { bad.Add(id + ": la guardia no llega"); continue; }
                yield return Go(RealmGate.SpotOf(Realms.Get(id)) + Vector2.down * 2f, 1.5f); yield return WorldScreenshots.Shot("guardia_" + id + "_puerta"); if (pat.Count(id).still < 2) bad.Add(id + ": puerta sin guardia " + pat.Count(id));
                foreach (bool horse in new[] { false, true })
                {
                    var r = pat.Rounds(id).Where(x => x.horse == horse).ToList(); if (r.Count == 0) { bad.Add($"{id}: sin ronda (caballo {horse})"); continue; } if (r[0].len < 120f) bad.Add($"{id}: ronda corta {r[0].len:0}");
                    yield return Go(r[0].at + Vector2.down * 2.4f, 1.6f); var n = pat.Count(id); if ((horse ? n.horse : n.foot) < 2) bad.Add($"{id}: ronda sin cuerpos {n}"); yield return WorldScreenshots.Shot($"guardia_{id}_{(horse ? "caballo" : "pie")}");
                    var men = pat.All.Where(w => w && w.role == "patrulla" && w.Mounted == horse && w.Near(20f)).ToList(); foreach (var w in men) { if (w.Realm != id) bad.Add($"{id}: uniforme de {w.Realm}"); if (w.Body.sharedMaterial != HeroLook.Material) bad.Add($"{id}: {w.LookName} sin uniforme"); if (w.soul == null) bad.Add(id + ": sin alma"); }
                    if (men.Count == 0) { bad.Add($"{id}: nadie cerca (caballo {horse})"); continue; }
                    var a = (Vector2)men[0].transform.position; yield return Go(a + new Vector2(0, -7f), 0.5f); string log = ""; for (int q = 0; q < 7; q++) { var w = men[0]; log += $" | {(Vector2)w.transform.position} ocupado {w.busy} atascado {w.Stuck} pelea {w.Fighting} meta {w.Goal} sigue {(w.follow ? w.follow.name : "-")} activo {w.isActiveAndEnabled}"; yield return new WaitForSeconds(1f); } Debug.Log($"RONDA {id} caballo {horse}{log}"); if (men[0].isActiveAndEnabled && ((Vector2)men[0].transform.position - a).magnitude < 3f) bad.Add($"{id}: la ronda no anda (caballo {horse}) {men[0].transform.position}");
                }
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Guards_FightTalkAndRemember()
        {
            yield return Earth(); var pat = RealmPatrol.I; var d = Realms.Get("valtherion"); yield return Go(RealmGate.SpotOf(d) + Vector2.down * 2f, 0.5f); yield return WorldTests.Until(() => pat.Count("valtherion").ready, 15f, "ronda"); yield return new WaitForSeconds(1.5f);
            var g = pat.All.First(w => w && w.Mounted); Assert.IsNotNull(g.soul); g.Interact(Hero); yield return new WaitForSecondsRealtime(1.2f); Assert.IsTrue(S.Has($"guardia_valtherion_{g.soul.seed}")); yield return WorldScreenshots.Shot("guardia_charla"); WorldUI.CloseAll(); yield return null;
            Assert.GreaterOrEqual(Enumerable.Range(0, 60).Select(k => { var w = Walker.Rent(RealmUniform.Knight(k), Hero.transform.position, "x", "x"); var id = GuardSoul.Enlist(w, "ytzala", k).temper.id; w.Return(); return id; }).Distinct().Count(), 8, "hay de todo en la guardia");
            var again = Walker.Rent(Looks.Get("HeroCrusader"), Hero.transform.position, "x", "x"); Assert.IsNull(again.soul); Assert.IsFalse(again.Mounted); Assert.AreNotEqual("valtherion", again.Realm); again.Return();
            var e = Object.Instantiate(GameAssets.I.EnemyPrefab("SlimeGreen"), (Vector2)g.transform.position + new Vector2(2.5f, -1f), Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.activeAt = ActiveTime.Always; e.Setup(EnemyRank.Normal, 1, false);
            yield return WorldTests.Until(() => e == null || e.health.IsDead, 25f, "la guardia acaba con el limo");
            // the knights of the towns wear the colours too
            foreach (var (npc, realm) in new[] { ("aurelio", "valtherion"), ("halvar", "valgrimm") }) { var v = Villager.All.Find(x => x.npcId == npc); if (v == null) continue; Assert.AreEqual(realm, RealmUniform.OfPeople(v.Def.town), npc); }
        }
    }
}
