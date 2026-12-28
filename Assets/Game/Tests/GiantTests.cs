using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The three giants (2026-12-25): their drawings, every move of their fights, what opens them, and the new Hell.</summary>
    public class GiantTests
    {
        static readonly (string prefab, string kind, string[] moves)[] Giants =
        {
            ("OrcChieftain", "orco", new[] { "axe", "leap", "charge", "fault", "banner", "whirl" }),
            ("FrostColossus", "golem", new[] { "avalanche", "prison", "storm", "shards", "fault" }),
            ("HellDevil", "diablo", new[] { "tridents", "skulls", "fissures", "flight", "pact", "drag", "apocalypse" }),
        };
        static PlayerController Hero => PlayerController.Current;
        EnemyController _e; BossBrain _b;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput();
            GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true;
            GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; Sfx.BossMusic(false); BossHud.Hide(); yield return null;
        }

        static GameObject Prefab(string n) => GameAssets.I.EnemyPrefab(n) ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{n}.prefab");

        IEnumerator World()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 30f, "load");
            yield return new WaitForSeconds(0.6f); Hero.health.Init(9999);
        }

        IEnumerator Meet(string prefab)
        {
            if (_e) { Object.Destroy(_e.gameObject); yield return null; }
            _e = Object.Instantiate(Prefab(prefab), Hero.transform.position + Vector3.right * 4f, Quaternion.identity).GetComponent<EnemyController>(); _e.isBoss = true; _e.bossFlag = "";
            _e.activeAt = ActiveTime.Always; _e.spawned = true; _b = _e.GetComponent<BossBrain>(); yield return null; yield return null; _e.health.Init(99999); _b.cooldown = 9999f; _e.Alert(); yield return null;
        }

        [Test]
        public void TheirDrawings_AndEffects_Exist()
        {
            foreach (var (prefab, kind, _) in Giants)
            {
                var sr = Prefab(prefab).transform.Find("Sprite").GetComponent<SpriteRenderer>(); Assert.AreEqual(208f, sr.sprite.rect.height, prefab + " wears his own drawing"); Assert.AreEqual(1f, sr.transform.lossyScale.y, 0.01f);
                foreach (var p in new[] { "leap", "guard", "helpless", "rage", "roar", "strike" }) Assert.Greater(PackFx.Frames($"GiantFx/{kind}_pose_{p}").Length, 2, kind + " " + p);
            }
            foreach (var n in new[] { "orco_axe", "orco_banner", "orco_crack", "orco_dust", "orco_roar", "golem_spike", "golem_block", "golem_fall", "golem_shard", "golem_gust", "golem_shatter", "diablo_skull", "diablo_trident", "diablo_pillar", "diablo_fissure", "diablo_sigil_gold", "diablo_sigil_red", "diablo_shadow" })
                Assert.Greater(PackFx.Frames("GiantFx/" + n).Length, 3, n);
            foreach (var n in new[] { "steam", "ember", "lavafall", "vent", "crater", "spike" }) Assert.Greater(PackFx.Frames("HellFx/" + n).Length, 1, n);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EveryMove_Ends_AndLeavesHimWhole([Values(0, 1, 2)] int who)
        {
            var g = Giants[who]; yield return World(); yield return Meet(g.prefab); Assert.IsTrue(_b.IsGiant);
            foreach (var m in g.moves)
            {
                Assert.IsTrue(_b.Force(m), m); yield return null; Assert.AreEqual(m, _b.LastMove); float end = Time.time + 22f;
                while (_b.Busy && Time.time < end) { Hero.health.Init(9999); yield return null; }
                Assert.IsFalse(_b.Busy, m + " never ends"); Assert.IsFalse(_e.health.IsDead); var spr = _e.transform.Find("Sprite");
                Assert.IsTrue(spr.GetComponent<SpriteRenderer>().enabled, m + " leaves him unseen"); Assert.AreEqual(0f, spr.localPosition.y, 0.01f, m + " leaves him in the air"); Assert.IsTrue(_e.GetComponent<Collider2D>().enabled, m); Assert.IsFalse(_e.health.Invulnerable && !_b.Open && Time.time > end, m);
            }
            _e.health.Damage(new DamageInfo { amount = 9999999, source = Team.Player, sure = true }); yield return null; yield return null; Assert.IsTrue(_e.health.IsDead); Assert.IsNull(GameObject.Find("GiantFx_" + g.kind), "his magic goes with him");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Banner_ProtectsHim_UntilItFalls()
        {
            yield return World(); yield return Meet("OrcChieftain"); _b.Force("banner"); yield return WorldTests.Until(() => _b.Banner != null, 5f, "the banner stands"); Assert.AreEqual(0.5f, _b.Taken, 0.01f);
            _b.Banner.GetComponent<BossTotem>().Health.Damage(new DamageInfo { amount = 999999, source = Team.Player, sure = true }); yield return null; yield return null; Assert.IsTrue(_b.Banner == null); Assert.AreEqual(1f, _b.Taken, 0.01f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Blizzard_SparesWhoHidesBehindTheIce()
        {
            yield return World(); yield return Meet("FrostColossus"); _b.Force("storm"); yield return WorldTests.Until(() => _b.Ice.Count > 0, 6f, "a block to hide behind");
            var ice = _b.Ice[0].transform; Vector2 d = ((Vector2)ice.position + Vector2.up * 0.35f - (Vector2)_e.transform.position).normalized;
            for (int i = 0; i < 6; i++) { WorldTests.Teleport(Hero, (Vector2)ice.position + Vector2.up * 0.35f + d * 1.6f); yield return null; }
            Assert.IsTrue(_b.Sheltered(Hero), "behind the block you are safe"); WorldTests.Teleport(Hero, (Vector2)_e.transform.position - d * 4f); yield return null; Assert.IsFalse(_b.Sheltered(Hero), "in the open you are not");
            yield return WorldTests.Until(() => _b.Open, 12f, "his core lies open afterwards"); Assert.AreEqual(1.5f, _b.Taken, 0.01f);
        }

        [UnityTest, Category("Screenshots"), Timeout(300000)]
        public IEnumerator Capture_TheGiants()
        {
            yield return World();
            foreach (var (who, move, wait, file) in new[] { ("OrcChieftain", "banner", 1.3f, "gorgrak_estandarte"), ("OrcChieftain", "fault", 0.95f, "gorgrak_falla"), ("OrcChieftain", "axe", 0.8f, "gorgrak_hacha"),
                         ("FrostColossus", "storm", 3.4f, "coloso_ventisca"), ("FrostColossus", "fault", 1.0f, "coloso_puas") })
            { yield return Meet(who); _b.Force(move); yield return new WaitForSeconds(wait); yield return WorldScreenshots.Shot(file); }
        }

        [UnityTest, Category("Screenshots"), Timeout(400000)]
        public IEnumerator Hell_IsAnArchipelago_AndTheDevilFights()
        {
            yield return World(); HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 20f, "hell"); yield return new WaitForSeconds(3f); Hero.health.Init(9999);
            Assert.IsFalse(HellDimension.InLava(Hero.transform.position), "the gate is dry"); yield return WorldScreenshots.Shot("infierno_entrada");
            var names = HellDimension.StoneSpots; Assert.Greater(names.Count, 2);
            int n = 0; foreach (var at in names.Take(4)) { WorldTests.Teleport(Hero, at + Vector2.down * 1.5f); Assert.IsFalse(HellDimension.InLava(at + Vector2.down * 1.2f), "a stone of return on dry land"); Hero.health.Init(9999); yield return new WaitForSeconds(2.2f); yield return WorldScreenshots.Shot("infierno_" + ++n); }
            _e = HellDimension.Devil; Assert.IsNotNull(_e); _b = _e.GetComponent<BossBrain>(); Assert.IsTrue(_b != null && _e.typeId == "Devil"); WorldTests.Teleport(Hero, (Vector2)_e.transform.position + Vector2.down * 4f); Hero.health.Init(9999); yield return null; yield return null; Assert.IsTrue(_b.IsGiant); _b.cooldown = 9999f; _e.Alert(); yield return new WaitForSeconds(1.2f);
            foreach (var (move, wait, file) in new[] { ("fissures", 1.55f, "diablo_grietas"), ("pact", 1.0f, "diablo_pacto"), ("flight", 3.1f, "diablo_vuelo"), ("tridents", 1.5f, "diablo_tridentes") })
            { Hero.health.Init(9999); _b.Force(move); yield return new WaitForSeconds(wait); yield return WorldScreenshots.Shot(file); }
        }
    }
}
