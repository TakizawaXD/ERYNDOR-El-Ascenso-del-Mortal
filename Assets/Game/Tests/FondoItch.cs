using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>Photographs for the background of the itch.io page (2026-12-28): what matters is at the sides, the page covers the middle.</summary>
    [Category("SiteShots")]
    public class FondoItch
    {
        static PlayerController Hero => PlayerController.Current; Vector2 _h, _v;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_fotos"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); SpawnDirector.Enabled = false; Time.timeScale = 1; _h = HellDimension.EventGap; _v = VoidDimension.EventGap; HellDimension.EventGap = VoidDimension.EventGap = new Vector2(9999, 9999); yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; HellDimension.EventGap = _h; VoidDimension.EventGap = _v; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth() { var s = PlayerState.NewCharacter("knight"); s.level = 20; s.worldSeed = 4; s.day = 1; GameManager.State = s; SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); s.maxHP = s.hp = 9999; Hero.health.Init(9999, 9999); s.worldSeed = 4; s.day = 1; s.clock = 600; yield return new WaitForSeconds(3f); }
        static IEnumerator Photo(string n, Vector2 at, params string[] foes)
        {
            WorldTests.Teleport(Hero, at); Hero.health.Init(9999, 9999); yield return new WaitForSeconds(2f); var cam = Camera.main; float was = cam.orthographicSize; cam.orthographicSize = was * 1.6f; float half = cam.orthographicSize * 16f / 9f; Vector2 c = cam.transform.position; var made = new List<GameObject>(); int i = 0;
            foreach (var f in foes) { var pf = GameAssets.I.EnemyPrefab(f); if (pf == null) { Debug.Log("[Fondo] no hay " + f); continue; } float side = i % 2 == 0 ? -1 : 1; made.Add(Object.Instantiate(pf, c + new Vector2(side * half * (0.6f + 0.13f * (i / 2 % 3)), cam.orthographicSize * (0.55f - 0.42f * (i / 2 % 4))), Quaternion.identity)); i++; }
            yield return new WaitForSeconds(0.7f); var off = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(x => x.isRootCanvas && x.enabled && x.renderMode != RenderMode.WorldSpace).ToArray(); foreach (var x in off) x.enabled = false;
            yield return WorldScreenshots.Shot("foto_fondo_" + n, 1920, 1080); foreach (var x in off) if (x) x.enabled = true; foreach (var g in made) if (g) Object.Destroy(g); cam.orthographicSize = was; Debug.Log("[Fondo] " + n + " " + at);
        }
        [UnityTest, Timeout(600000)] public IEnumerator Tierra()
        {
            yield return Earth(); Vector2 s = Hero.transform.position; yield return Photo("aldea", s); var wi = WorldInfo.Current; int n = 0;
            foreach (float r in new[] { 45f, 70f, 100f, 140f }) for (int k = 0; k < 12 && n < 8; k++) { var q = s + (Vector2)(Quaternion.Euler(0, 0, k * 30f + r) * Vector2.right) * r; if (!wi.Walkable(q) || !Walker.Open(q, 0.4f)) continue; if (k % 3 != n % 3) continue; yield return Photo("bosque_" + n++, q, "Orc", "Skeleton", "GoblinRider", "OrcBerserker", "SkeletonAxe", "Werewolf", "Minotaur", "GoblinShaman"); }
        }
        [UnityTest, Timeout(600000)] public IEnumerator Infierno()
        {
            yield return Earth(); HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 25f, "hell"); yield return new WaitForSeconds(1f); HellDimension.Finish(); int n = 0;
            foreach (var at in HellDimension.StoneSpots.Take(7)) yield return Photo("infierno_" + n++, at + Vector2.down * 1.5f, "DemonAxe", "LavaGolem", "FlameSkull", "Reaper", "Minotaur", "ScytheCultist");
        }
        [UnityTest, Timeout(600000)] public IEnumerator Vacio()
        {
            yield return Earth(); VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "void"); yield return new WaitForSeconds(1f); VoidDimension.Finish(); int n = 0;
            foreach (var (_, at) in VoidDimension.Stones.Take(7)) yield return Photo("vacio_" + n++, at + Vector2.down * 1.5f);
        }
    }
}
