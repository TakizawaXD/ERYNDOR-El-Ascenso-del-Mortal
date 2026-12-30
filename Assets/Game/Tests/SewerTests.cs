using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The sewers: plans that work in every world, liquids that run, a lever that raises the gate, a boss (2026-12-29).</summary>
    public class SewerTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        static List<SouthLands.PlaceInfo> All { get { SouthLands.Load(); return SouthLands.Places.Where(p => p.kind == "sewer").ToList(); } }
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        [Test]
        public void EveryPlan_Works()
        {
            var bad = new List<string>(); Assert.AreEqual(4, All.Count);
            foreach (var p in All)
            {
                var plans = new HashSet<string>();
                for (int seed = 1; seed <= 40; seed++) { S.worldSeed = seed * 7717; var (m, a, b) = SouthDungeon.Plan(p); if (!SouthDungeon.Reaches(m, a, b)) bad.Add($"{p.id} {seed}: no se llega al jefe"); if (SouthDungeon.SewerFault(p) is string f) bad.Add($"{p.id} {seed}: {f}"); plans.Add(string.Concat(m.Cast<char>())); }
                if (plans.Count < 36) bad.Add($"{p.id}: solo {plans.Count} planos en 40 mundos");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Inside_FlowsLeverGateBoss()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.4f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(10); var bad = new List<string>();
            foreach (var p in All)
            {
                WorldTests.Teleport(Hero, SouthLands.World(p.x, p.r) + Vector2.down * 3f); yield return new WaitForSeconds(1.2f); yield return WorldScreenshots.Shot("cloaca_" + p.id + "_boca");
                var place = GameObject.Find("South_" + p.id); var life = place.GetComponentInChildren<SouthDungeon.SewerLife>(); if (!life) { bad.Add(p.id + ": sin vida en el agua"); continue; }
                var plan = SouthDungeon.Plan(p); foreach (var e in place.GetComponentsInChildren<EnemyController>()) if (!e.name.Contains("Boss")) e.enabled = false;
                WorldTests.Teleport(Hero, SouthLands.World(p.inside.x + plan.entry.x + 5, p.inside.y + 51)); yield return new WaitForSeconds(0.8f); yield return WorldScreenshots.Shot("cloaca_" + p.id + "_entrada");
                var run = place.GetComponentsInChildren<SouthDungeon.Current>(); if (run.Length < 3) bad.Add($"{p.id}: {run.Length} canales"); var was = run.Select(r => r.Moved).ToArray();
                // a canal cell to look at, in the middle of the plan
                var wet = new List<Vector2Int>(); for (int y = 18; y < 48; y++) for (int x = 6; x < 70; x++) if (plan.map[y, x] == '~') wet.Add(new Vector2Int(x, y)); var see = wet.OrderBy(c => (c - new Vector2Int(38, 46)).sqrMagnitude).ElementAt(wet.Count / 3); int side = 0; while (plan.map[see.y, see.x + side] == '~' && side < 40) side++; var at = new Vector2Int(see.x + side, see.y); if (plan.map[at.y, at.x] != '.') at = new Vector2Int(see.x, see.y + 3);
                WorldTests.Teleport(Hero, SouthLands.World(p.inside.x + at.x, p.inside.y + at.y)); int born = life.Born; yield return new WaitForSeconds(2.2f); if (life.Born - born < (p.id == "Sewer_Roca" || p.id == "Sewer_Azul" ? 2 : 5)) bad.Add($"{p.id}: solo {life.Born - born} burbujas o chispas"); if (!run.Where((r, i) => (r.Moved - was[i]).sqrMagnitude > 0.01f).Any()) bad.Add(p.id + ": el agua no corre");
                for (int i = 0; i < 3; i++) { yield return WorldScreenshots.Shot($"cloaca_{p.id}_canal{i}"); yield return new WaitForSeconds(0.35f); }
                var (gate, lever) = SouthDungeon.VaultOf(p); WorldTests.Teleport(Hero, lever + Vector2.down * 0.9f); yield return new WaitForSeconds(0.5f); yield return WorldScreenshots.Shot("cloaca_" + p.id + "_palanca"); var spot = place.GetComponentsInChildren<Spot>().First(); var bars = place.GetComponentsInChildren<BoxCollider2D>().First(b => b.name == "verja"); if (!bars.enabled) bad.Add(p.id + ": la verja ya estaba abierta");
                WorldTests.Teleport(Hero, gate + Vector2.down * 2.2f); yield return new WaitForSeconds(0.4f); yield return WorldScreenshots.Shot("cloaca_" + p.id + "_verja"); spot.use(); yield return new WaitForSeconds(1.2f); if (bars.enabled) bad.Add(p.id + ": la palanca no abre"); if (spot.CanInteract) bad.Add(p.id + ": la palanca se puede volver a usar"); yield return WorldScreenshots.Shot("cloaca_" + p.id + "_abierta");
                if (!place.GetComponentsInChildren<CaveBoss>().Any()) bad.Add(p.id + ": sin jefe"); WorldTests.Teleport(Hero, SouthLands.World(p.inside.x + plan.boss.x, p.inside.y + plan.boss.y + 4)); yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot("cloaca_" + p.id + "_jefe"); Debug.Log($"CLOACA {p.id}: {run.Length} canales, {life.Born} nacidas, {Time.smoothDeltaTime * 1000f:0.0} ms");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
