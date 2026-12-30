using System.Collections;using System.Linq;using NUnit.Framework;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.TestTools;
namespace WoodsGame.Tests
{
    public class ArteShots
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); yield return null; }
        static IEnumerator Go(Vector2 at, float w = 1.2f) { WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(w); }
        static IEnumerator Shot(string n) => WorldScreenshots.Shot("arte_" + n);
        [UnityTest, Timeout(400000)]
        public IEnumerator Todo()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(11);
            foreach (var id in "Dungeon_Orco Cave_Lobos Cave_Helada".Split(' ')) { yield return Go(MapDB.Gate("World", id + ":IN").arrival + Vector2.down); yield return Shot("cueva_" + id); }
            Vector2 open = Heart('P', 0);
            foreach (var d in Mount.All) { yield return Go(open, 0.4f); if (Mount.Riding) Mount.Current.Dismount(); S.mounts.Clear(); S.mounts.Add(d.id); S.mount = d.id; Mount.Toggle(Hero); yield return new WaitForSeconds(0.6f); yield return Shot("montura_" + d.id); }
            if (Mount.Riding) Mount.Current.Dismount(); float x = -7f; foreach (var k in new[] { "conejo", "zorro", "perro", "lobo", "caballo", "ciervo" }) { Beast.Make(k, (Vector2)Hero.transform.position + new Vector2(x, 2.5f), null); x += 2.6f; } yield return new WaitForSeconds(0.2f); yield return Shot("animales");
            int i = 0; foreach (var t in new[] { "tuneles", "manada", "osario", "nido" }) { var th = Dens.All[t]; var d = Dens.Build(th, open + new Vector2(0, -1)); Hero.transform.position = open + new Vector2(1.5f, -3.4f); yield return new WaitForSeconds(0.5f); yield return Shot("guarida_" + t); Object.Destroy(d.root); i++; yield return null; }
            var l = RealmLand.All.First(); yield return Go(l.gate + Vector2.down * 5f, 2f); yield return Shot("reino_puerta");
            foreach (var j in new[] { "JefeReyLobo", "JefeGrommash", "JefeInfernal", "JefeFenrak" }) { yield return Go(open, 0.3f); var p = GameAssets.I.EnemyPrefab(j); if (p == null) { Debug.LogWarning("sin " + j); continue; } var e = Object.Instantiate(p, (Vector3)(open + new Vector2(3.5f, 1f)), Quaternion.identity); yield return new WaitForSeconds(0.9f); yield return Shot("jefe_" + j); Object.Destroy(e); yield return null; }
        }
        /// <summary>The middle of a region: the open point with the most of it around.</summary>
        static Vector2 Heart(char g, int k) { var w = WorldInfo.Current; var rng = new System.Random(5 + k); Vector2 best = default; int bn = -1; for (int i = 0; i < 40000; i++) { var q = new Vector2(rng.Next(5, 715) + 0.5f, w.height - 1 - rng.Next(5, 1100) + 0.5f); if (w.RegionAt(q) != g || !w.Walkable(q)) continue; int n = 0; for (int x = -12; x <= 12; x += 3) for (int y = -9; y <= 9; y += 3) if (w.RegionAt(q + new Vector2(x, y)) == g && (g == 'V' ? w.Cell(Mathf.FloorToInt(q.x + x), w.height - 1 - Mathf.FloorToInt(q.y + y)) == 'b' : w.Walkable(q + new Vector2(x, y)))) n++; if (n > bn) { bn = n; best = q; } } return best; }
        [UnityTest, Timeout(400000)]
        public IEnumerator Vacio()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(11);
            foreach (var j in new[] { "SkeletonAxe", "ImpCrossbow", "SkeletonAxeCave" })
            {
                yield return Go(Heart('P', 1), 0.4f); var p = GameAssets.I.EnemyPrefab(j); if (p == null) { Debug.LogWarning("sin " + j); continue; } var e = Object.Instantiate(p, (Vector2)Hero.transform.position + Vector2.right * 4f, Quaternion.identity).GetComponent<EnemyController>();
                yield return new WaitForSeconds(0.3f); e.Alert(); yield return WorldTests.Until(() => Projectile.Live.Count > 0, 12f, "shot"); yield return new WaitForSeconds(0.12f); yield return Shot("flecha_" + j); Object.Destroy(e.gameObject); yield return new WaitForSeconds(0.5f); while (Projectile.Live.Count > 0) { Object.Destroy(Projectile.Live[0].gameObject); yield return null; }
            }
            var gap = VoidDimension.EventGap; VoidDimension.EventGap = new Vector2(9999, 9999); VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "void"); yield return new WaitForSeconds(1f); int n = 0; foreach (var (_, at) in VoidDimension.Stones.Take(5)) { yield return Go(at + Vector2.down * 1.5f, 2f); yield return Shot("vacio_" + n++); } VoidDimension.EventGap = gap;
        }
        [UnityTest, Timeout(400000)]
        public IEnumerator Biomas()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999);
            foreach (var g in "VM&") for (int k = 0; k < 2; k++)
            {
                DayNight.SkipTo(11); yield return Go(Heart(g, k), 3f); string n = (g == 'V' ? "pantano" : g == 'M' ? "hongos" : "cristal") + k; yield return Shot("bioma_" + n); if (g != 'V') { Debug.Log($"BIOMA {n} piezas {Object.FindObjectsByType<LivePiece>(FindObjectsSortMode.None).Length} bichos {LiveFolk.Count}"); if (k == 0) Assert.Greater(LiveFolk.Count, 0, "no folk"); }
                var ms = new System.Collections.Generic.List<float>(); for (int i = 0; i < 120; i++) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000f); } ms.Sort(); Debug.Log($"BIOMA {n} ms medio {ms.Average():0.0} p95 {ms[113]:0.0}");
                DayNight.SkipTo(23); yield return new WaitForSeconds(1.5f); yield return Shot("bioma_" + n + "_noche");
            }
        }
    }
}
