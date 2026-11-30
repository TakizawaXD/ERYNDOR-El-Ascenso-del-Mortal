using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>Frames for the game's web page (2026-11-30): the features added since the last site update - Hell, a dungeon
    /// master, the active skills with their elements, the skill tree, the hero customisation, the class smith, the mana bar.
    /// Real in-game frames at 1280x720 into Documentation/Screenshots/site_*.png (WorldScreenshots.Shot).</summary>
    [Category("SiteShots")]
    public class SiteScreenshots
    {
        VirtualInput _in;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_SITESHOTS"; SaveSystem.Delete();
            _in = new VirtualInput(); GameInput.Source = _in;
            SpawnDirector.Enabled = false;
            Time.timeScale = 1;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true;
            GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1;
            yield return null;
        }

        static PlayerState Hero(string cls, string name, int level, params string[] skills)
        {
            var s = PlayerState.NewCharacter(cls, name);
            s.level = level; s.coins = 2400; s.Set("world_v3");
            foreach (var f in new[] { "boss_I", "boss_K", "boss_Q", "boss_F", "boss_R", "boss_L1", "boss_L2" }) s.Set(f);
            foreach (var id in skills) s.Learn(id);
            s.RecalcHP(true);
            return s;
        }

        static IEnumerator Shot(string name) => WorldScreenshots.Shot(name);

        static IEnumerator World(PlayerState s)
        {
            GameManager.State = s;
            SceneManager.LoadScene("World");
            yield return new WaitForSeconds(1.2f);
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if (e) e.enabled = false;
        }

        static void Face(Vector2 d) { var p = PlayerController.Current; if (p) p.Face(d); }

        [UnityTest]
        public IEnumerator Capture_Site()
        {
            // ---- the Mago: fire, frost and the arcane storm, with his mana bar
            yield return World(Hero("mage", "Lyra", 24, "mage_bola", "mage_bola_wide", "mage_nova", "mage_teleport", "mage_meteoro", "mage_tormenta",
                                    "mage_p1", "mage_p1", "mage_f1", "mage_f2", "mage_p2", "mage_h1"));
            var p = PlayerController.Current;
            var s = GameManager.State;
            s.abilitySlots = new System.Collections.Generic.List<string> { "mage_bola", "mage_nova", "mage_meteoro" };
            WorldTests.Teleport(p, new Vector2(0.50f * 240, 160 - 0.52f * 160));                 // by the lake
            yield return new WaitForSeconds(1.0f);
            var dummies = new[] { new Vector2(3.5f, 0.4f), new Vector2(4.2f, -1.2f), new Vector2(-3.2f, 1.6f), new Vector2(2.6f, 2.2f) }
                .Select(o => SpawnFrozen("Orc", (Vector2)p.transform.position + o)).ToArray();
            Face(Vector2.right);
            yield return new WaitForSeconds(0.3f);
            PlayerAbilities.Current.Cast(0);                                    // Bola de fuego amplia
            yield return new WaitForSeconds(0.22f);
            yield return Shot("site_01_mage_fireball");
            yield return new WaitForSeconds(1.2f);
            PlayerAbilities.Current.Cast(1);                                    // Nova de escarcha
            yield return new WaitForSeconds(0.12f);
            yield return Shot("site_02_mage_frost_nova");
            yield return new WaitForSeconds(1.2f);
            PlayerAbilities.Current.Cast(2);                                    // Meteoro
            yield return new WaitForSeconds(0.6f);
            yield return Shot("site_03_mage_meteor");
            yield return new WaitForSeconds(1.2f);

            // ---- the skill tree of the Mago
            WorldUI.ToggleSkills(); yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("site_04_skill_tree");
            WorldUI.CloseAll();

            // ---- the royal smith: only staffs for the Mago, weakest to strongest
            WorldUI.OpenTrade(WorldUI.TradeMode.Buy, "tordo"); yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("site_05_class_smith");
            WorldUI.CloseAll();
            foreach (var d in dummies) if (d) Object.Destroy(d.gameObject);

            // ---- the Caballero: a burning charge and a whirlwind in the middle of a pack
            yield return World(Hero("knight", "Aldric", 22, "knight_carga", "knight_carga_fire", "knight_torbellino", "knight_torbellino_wide",
                                    "knight_grito", "knight_p1", "knight_p1", "knight_f1", "knight_p2"));
            p = PlayerController.Current; s = GameManager.State;
            s.abilitySlots = new System.Collections.Generic.List<string> { "knight_carga", "knight_torbellino", "knight_grito" };
            WorldTests.Teleport(p, new Vector2(0.84f * 240, 160 - 0.76f * 160));                 // the crimson swamp
            yield return new WaitForSeconds(1.0f);
            var pack = Enumerable.Range(0, 5).Select(i => SpawnFrozen("BloodMonster", (Vector2)p.transform.position + (Vector2)(Quaternion.Euler(0, 0, i * 72f) * Vector2.right) * 1.4f)).ToArray();
            PlayerAbilities.Current.Cast(2);                                    // Grito de guerra
            yield return new WaitForSeconds(0.5f);
            PlayerAbilities.Current.Cast(1);                                    // Torbellino amplio
            yield return new WaitForSeconds(0.3f);
            yield return Shot("site_06_knight_whirlwind");
            yield return new WaitForSeconds(1.0f);
            foreach (var e in pack) if (e) Object.Destroy(e.gameObject);

            // ---- hero customisation
            WorldUI.OpenCustomize(); yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("site_07_customize");
            WorldUI.CloseAll();

            // ---- a dungeon treasure
            var chest = Chest.SpawnTreasure((Vector2)p.transform.position + Vector2.right * 1.6f);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("site_08_dungeon_treasure");
            if (chest) Object.Destroy(chest.gameObject);

            // ---- Hell, and a dungeon master fighting with its own pattern
            HellDimension.Enter(null);
            yield return new WaitForSeconds(3.0f);
            p = PlayerController.Current;
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if (e && !e.isBoss) e.enabled = false;
            yield return Shot("site_09_hell");
            var bossPrefab = new[] { "LichEmber", "LichFrost", "LichSoul", "LichInferno" }.Select(id => GameAssets.I.EnemyPrefab(id)).FirstOrDefault(x => x != null);
            if (bossPrefab != null)
            {
                var boss = Object.Instantiate(bossPrefab, (Vector2)p.transform.position + new Vector2(0, 4.5f), Quaternion.identity).GetComponent<EnemyController>();
                boss.spawned = true; boss.activeAt = ActiveTime.Always;
                Face(Vector2.up);
                yield return new WaitForSeconds(2.0f);
                var brain = boss.GetComponent<BossBrain>();
                if (brain) brain.ForceMove();
                yield return new WaitForSeconds(0.9f);
                p.health.SetInvulnerable(true);
                yield return Shot("site_10_dungeon_boss");
                yield return new WaitForSeconds(1.6f);
                if (brain) brain.ForceMove();
                yield return new WaitForSeconds(1.0f);
                yield return Shot("site_11_dungeon_boss_2");
                Object.Destroy(boss.gameObject);
            }
            Assert.Pass("site frames written to Documentation/Screenshots");
        }

        static EnemyController SpawnFrozen(string type, Vector2 at)
        {
            var prefab = GameAssets.I.EnemyPrefab(type);
            if (prefab == null) return null;
            var e = Object.Instantiate(prefab, at, Quaternion.identity).GetComponent<EnemyController>();
            e.spawned = true; e.Setup(EnemyRank.Normal, 3, false);
            e.enabled = false;
            WorldTests.WakeFrozen(e);
            return e;
        }
    }

#if UNITY_EDITOR
    /// <summary>Runs the SiteShots test in the open Editor when Temp/run_site_shots exists (so the frames can be taken
    /// without the Test Runner window); writes Temp/site_shots_done.txt with the result.</summary>
    [UnityEditor.InitializeOnLoad]
    static class SiteShotsTrigger
    {
        static SiteShotsTrigger() { UnityEditor.EditorApplication.update += Poll; }

        static string TempFile(string n) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", n));

        static void Poll()
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.EditorApplication.isCompiling) return;
            string f = TempFile("run_site_shots");
            if (!File.Exists(f)) return;
            File.Delete(f);
            var api = ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>();
            api.RegisterCallbacks(new Done());
            api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter
            {
                testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode,
                categoryNames = new[] { "SiteShots" },
            }));
        }

        class Done : UnityEditor.TestTools.TestRunner.Api.ICallbacks
        {
            public void RunStarted(UnityEditor.TestTools.TestRunner.Api.ITestAdaptor t) { }
            public void RunFinished(UnityEditor.TestTools.TestRunner.Api.ITestResultAdaptor r)
                => File.WriteAllText(TempFile("site_shots_done.txt"), r.TestStatus + "\n" + r.Message + "\n" + r.Output);
            public void TestStarted(UnityEditor.TestTools.TestRunner.Api.ITestAdaptor t) { }
            public void TestFinished(UnityEditor.TestTools.TestRunner.Api.ITestResultAdaptor r) { }
        }
    }
#endif
}
