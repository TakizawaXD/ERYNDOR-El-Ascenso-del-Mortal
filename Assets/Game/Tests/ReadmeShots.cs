using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace WoodsGame.Tests
{
    /// <summary>The pictures of the README (2026-12-26): real play, with the quest tray folded and no notices in the way.
    /// Run by name: -testFilter ReadmeShots. They are saved as Documentation/Screenshots/readme_*.png.</summary>
    [Category("Screenshots")]
    public class ReadmeShots
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State; bool _tray;
        [UnitySetUp] public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); S.worldSeed = 4; S.day = 1; SpawnDirector.Enabled = false; Time.timeScale = 1; _tray = Hud.TrayOpen; Hud.TrayOpen = false;
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.5f);
            S.level = 24; S.coins = 1840; S.maxHP = 96; S.hp = 88; Hero.health.Init(96, 88); Hero.health.SetInvulnerable(true);
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            Hud.TrayOpen = _tray; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null;
        }
        static IEnumerator Go(Vector2 at, float wait = 3.2f) { WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(wait); }
        static IEnumerator Shot(string n)
        {
            var ui = Object.FindAnyObjectByType<UIRoot>(); if (ui) foreach (var f in new[] { "_toast", "_title", "_subtitle" }) if (typeof(UIRoot).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui) is Text t && t) t.text = "";
            yield return WorldScreenshots.Shot("readme_" + n);
        }
        static IEnumerator City(string id, int hour) { DayNight.SkipTo(hour); Realms.Of(id).rank = 5; RealmCity.Enter(Realms.Get(id)); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, id); yield return new WaitForSeconds(1f); }

        static IEnumerator Kingdoms(params string[] ids)
        {
            foreach (var id in ids)
            {
                var l = RealmLand.Of(Realms.Get(id)); DayNight.SkipTo(11); yield return Go(l.gate + Vector2.down * 3f, 4f); yield return Shot(id + "_puerta");
                yield return City(id, id == "noxheim" ? 20 : 11); var c = RealmCity.I; yield return Go(c.Plaza + Vector2.down * 1.5f, 5f); yield return Shot(id + "_plaza"); yield return Go(c.CastleDoor + Vector2.down * 2f, 4f); yield return Shot(id + "_castillo");
                GameManager.EnterInterior(c.rooms["castillo"]); yield return WorldTests.Until(() => Interior.Current == c.rooms["castillo"] && !GameManager.Transitioning, 10f, "castillo"); var u = c.uses.Find(x => x.kind == "audiencia"); yield return Go(u.at + Vector2.down * 1.4f, 3.5f); yield return Shot(id + "_trono");
                GameManager.ExitInterior(); yield return WorldTests.Until(() => Interior.Current == null && !GameManager.Transitioning, 10f, "calle");
            }
        }
        [UnityTest, Timeout(300000)] public IEnumerator Kingdoms_North() => Kingdoms("valtherion", "aurelith", "noxheim");
        [UnityTest, Timeout(300000)] public IEnumerator Kingdoms_South() => Kingdoms("valgrimm", "mirasol", "ytzala");

        [UnityTest, Timeout(300000)] public IEnumerator World_FightSeaAndMap()
        {
            var wi = WorldInfo.Current; DayNight.SkipTo(10); yield return new WaitForSeconds(4f); yield return Shot("aldea");
            Vector2 home = Hero.transform.position, at = home; for (float r = 30f; r < 90f && at == home; r += 3f) for (int k = 0; k < 24; k++) { var q = home + (Vector2)(Quaternion.Euler(0, 0, k * 15f) * Vector2.right) * r; bool ok = true; for (int i = 0; i < 9 && ok; i++) { var p = q + new Vector2(i % 3 - 1, i / 3 - 1) * 2.4f; ok = wi.Walkable(p) && Walker.Open(p, 0.4f); } if (ok) { at = q; break; } }
            yield return Go(at, 4f); int n = 0; foreach (var t in new[] { "Orc", "Goblin", "Orc", "Skeleton" }) { var pf = GameAssets.I.EnemyPrefab(t); if (pf == null) continue; var a = n++ * 90f + 25f; Object.Instantiate(pf, at + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * 2.6f, Quaternion.identity); }
            var input = (VirtualInput)GameInput.Source; for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(0.55f); input.Press("Attack"); yield return null; yield return null; yield return new WaitForSeconds(0.12f); if (i >= 1) yield return Shot("combate_" + i); }
            foreach (var e in EnemyController.Active.ToArray()) if (e) Object.Destroy(e.gameObject);
            var route = SeaRoutes.All.First(x => x.id == "faro_sur"); yield return Go(route.a, 2f); SeaRide.Begin(route, true, null); yield return new WaitForSeconds(5f); yield return Shot("barco_salida"); yield return new WaitForSeconds(4f); yield return Shot("barco"); float end = Time.time + 60f; Time.timeScale = 4f; while (SeaRide.On && Time.time < end) yield return null; Time.timeScale = 1f; yield return new WaitForSeconds(3f); yield return Shot("costa");
            WorldUI.ToggleMap(); yield return new WaitForSecondsRealtime(1.2f); foreach (var w in Object.FindObjectsByType<WorldLook>(FindObjectsSortMode.None)) w.enabled = false; yield return Shot("mapa"); WorldUI.MapZoom(1, RealmGate.ArrivalOf(Realms.Get("aurelith"))); WorldUI.MapZoom(1, RealmGate.ArrivalOf(Realms.Get("aurelith"))); yield return new WaitForSecondsRealtime(1f); yield return Shot("mapa_cerca"); WorldUI.CloseAll();
        }

        [UnityTest, Timeout(300000)] public IEnumerator Hell_AndVoid()
        {
            HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 25f, "infierno"); Hero.health.SetInvulnerable(true); yield return new WaitForSeconds(4f); yield return Shot("infierno");
            foreach (var r in "BEH") { var rift = HellDimension.Rift(r); if (rift == null) continue; yield return Go((Vector2)rift.transform.position + Vector2.down * 3f, 1f); yield return WorldTests.Until(() => !GameManager.Transitioning, 25f, "círculo"); yield return new WaitForSeconds(4f); yield return Shot("infierno_" + r); }
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.6f); Hero.health.SetInvulnerable(true); VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "vacío"); yield return new WaitForSeconds(4f); yield return Shot("vacio");
            foreach (var (id, p) in VoidDimension.Stones.Where((_, i) => i % 3 == 0)) { yield return Go(p + Vector2.down * 1.5f, 4f); yield return Shot("vacio_" + id); }
        }
    }
}
