using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The dirt trails: they leave a road, stay on open ground far from caves and towns, and every kind of thing in them can be done (2026-12-29).</summary>
    public class TrailTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        static void Pick(int i) { var m = WorldUI.TalkMenu; ((System.Action[])typeof(MenuList).GetField("_actions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(m))[i](); }
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryTrail_HasThingsToDo()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built && Trails.All.Count > 0, 180f, "load"); yield return new WaitForSeconds(0.5f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(10); var wi = WorldInfo.Current; var bad = new List<string>();
            Assert.Greater(Trails.All.Count, 25, "muy pocos senderos"); var caves = SouthLands.Places.Select(p => SouthLands.World(p.x, p.r)).Concat(Object.FindObjectsByType<DungeonEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(d => (Vector2)d.transform.position)).ToList();
            foreach (var t in Trails.All)
            {
                if (!Roads.Paved(t.Start)) bad.Add(t.name + " no sale de un camino"); if (t.sites.Count < 3) bad.Add(t.name + " casi vacío"); foreach (var p in t.way) { if (!wi.Walkable(p)) bad.Add($"{t.name} pisa agua o roca en {p}"); foreach (var c in caves) if ((c - p).magnitude < 9f) bad.Add($"{t.name} choca con una cueva en {c}"); }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(20)));
            foreach (string kind in new[] { "carro", "herido", "cavar", "piedras", "dianas", "bayas", "campamento", "trampa", "santuario" })
            {
                var site = Trails.All.SelectMany(t => t.sites).FirstOrDefault(s => s.kind == kind && !s.Done); if (site == null) { bad.Add("ningún sendero tiene " + kind); continue; }
                foreach (var e in EnemyController.Active.ToArray()) if (e) Object.Destroy(e.gameObject); WorldTests.Teleport(Hero, site.at + Vector2.down * 1.8f); yield return WorldTests.Until(() => site.on.root != null, 6f, kind); yield return new WaitForSeconds(0.5f); yield return WorldScreenshots.Shot("sendero_" + kind);
                foreach (string guide in new[] { "Tierra", "mojon" }) if (site.on.root.transform.Find(guide)) bad.Add(kind + ": aún guía al jugador (" + guide + ")"); if (kind != "dianas" && site.on.sites.TrueForAll(z => z.kind != "dianas") && site.on.root.transform.Find("cartel")) bad.Add(kind + ": aún hay cartel");
                S.Take("medicina", 2); S.Take("madera", 3); S.coins += 50; int coins = S.coins; var root = site.on.root.transform; Spot Find(string n, int k = 0) => root.GetComponentsInChildren<Spot>().Where(x => x.name.Contains(n) && (x.transform.position - (Vector3)site.at).magnitude < 5f).OrderBy(x => (x.transform.position - (Vector3)site.at).sqrMagnitude).ElementAtOrDefault(k);
                IEnumerator Kill() { for (int k = 0; k < 12; k++) { yield return new WaitForSeconds(0.4f); foreach (var e in EnemyController.Active.ToArray()) if (e && !e.health.IsDead) e.health.Damage(new DamageInfo { amount = 99999, sure = true, element = Element.Holy, source = Team.Player, attacker = Hero.transform }); if (EnemyController.Active.All(e => !e || e.health.IsDead)) break; } yield return new WaitForSeconds(0.4f); }
                switch (kind)
                {
                    case "carro": Find("carro").use(); yield return null; Pick(1); yield return Kill(); Find("carro").use(); break;
                    case "herido": yield return WorldTests.Until(() => site.on.folk.Any(w => w && w.who == "Caminante herido"), 12f, "el herido"); { var one = site.on.folk.OrderBy(w => ((Vector2)w.transform.position - site.at).sqrMagnitude).First(); Debug.Log($"HERIDO {one.who} a {((Vector2)one.transform.position - site.at).magnitude:0.0}, gente {site.on.folk.Count}, medicina {S.InBag("medicina")}"); } site.on.folk.First(w => w && w.who == "Caminante herido").Interact(Hero); yield return null; Pick(0); break;
                    case "cavar": for (int k = 0; k < 3; k++) Find("cavar").use(); break;
                    case "piedras": Find("piedras").use(); yield return new WaitForSeconds(4f); var ks = root.GetComponentsInChildren<Spot>().Where(x => x.name == "piedras").OrderBy(x => x.transform.position.x).ToList(); if (!ks[0].CanInteract) bad.Add("las piedras no esperan respuesta"); S.Set(site.Key); break;
                    case "dianas": Find("cartel").use(); yield return new WaitForSeconds(0.3f); yield return WorldScreenshots.Shot("sendero_dianas_fuera"); foreach (var b in root.GetComponentsInChildren<Breakable>()) b.Break(); yield return new WaitForSeconds(0.3f); break;
                    case "bayas": for (int k = 0; k < 4; k++) root.GetComponentsInChildren<Spot>().First(x => x.name == "bayas" && x.CanInteract).use(); break;
                    case "campamento": Hero.health.Damage(new DamageInfo { amount = 50 }); Find("Descanso").use(); break;
                    case "trampa": Find("Cofre").use(); yield return Kill(); Find("Cofre").use(); break;
                    default: Find("altar").use(); yield return null; Pick(0); break;
                }
                yield return new WaitForSeconds(0.3f); WorldUI.CloseAll(); if (!site.Done) bad.Add(kind + " no se completa"); yield return WorldScreenshots.Shot("sendero_" + kind + "_hecho");
            }
            var any = Trails.All[0]; WorldTests.Teleport(Hero, any.way[any.way.Count / 2]); yield return new WaitForSeconds(0.9f); yield return WorldScreenshots.Shot("sendero_camino"); WorldTests.Teleport(Hero, any.Start); yield return new WaitForSeconds(0.9f); yield return WorldScreenshots.Shot("sendero_entrada"); Debug.Log($"SENDEROS {Trails.All.Count}: " + string.Join(", ", Trails.All.SelectMany(t => t.sites).GroupBy(s => s.kind).Select(g => g.Key + " " + g.Count())));
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
