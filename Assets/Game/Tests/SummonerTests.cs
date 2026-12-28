using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The fight of El Invocador (2026-12-25): his size and drawings, the ten rites, the shield and its opening.</summary>
    public class SummonerTests
    {
        static PlayerController Hero => PlayerController.Current;
        EnemyController _e; SummonerBoss _boss;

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

        IEnumerator Fight()
        {
            SceneManager.LoadScene("World");
            yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 30f, "load");
            yield return new WaitForSeconds(0.6f); Hero.health.Init(9999);
            _e = Object.Instantiate(GameAssets.I.EnemyPrefab("Summoner"), Hero.transform.position + Vector3.right * 4f, Quaternion.identity).GetComponent<EnemyController>();
            _e.activeAt = ActiveTime.Always; _e.spawned = true; _boss = _e.GetComponent<SummonerBoss>(); yield return null; yield return null; _e.Alert();
            yield return WorldTests.Until(() => _boss.MinionsAlive > 0, 12f, "he raises his servants");
            foreach (var m in _boss.Minions) m.health.Init(9999);
        }

        [Test]
        public void HisDrawings_AndEffects_Exist()
        {
            foreach (var n in new[] { "skull", "burst", "circle", "hands", "shield", "shieldbreak", "soulfall", "pillar", "page", "ghost", "chain", "lock", "altar", "pose_teleport", "pose_guard", "pose_helpless", "pose_rage", "pose_revive" })
                Assert.Greater(PackFx.Frames("SummonerFx/" + n).Length, 1, n);
            var sr = GameAssets.I.EnemyPrefab("Summoner").transform.Find("Sprite").GetComponent<SpriteRenderer>();
            Assert.AreEqual(144f, sr.sprite.rect.height, "his own 144 px drawing"); Assert.AreEqual(1f, sr.transform.localScale.y, 0.01f, "one pixel is one pixel of the game");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryRite_IsCast_AndLeavesNothingBehind()
        {
            yield return Fight(); var r = _boss.Rites;
            foreach (SummonerRites.Rite rite in System.Enum.GetValues(typeof(SummonerRites.Rite)))
            {
                int done = r.Done; r.Force(rite); Assert.AreEqual(rite.ToString(), r.Last);
                float end = Time.time + 14f; while (r.Done == done && Time.time < end) { Hero.health.Init(9999); yield return null; }
                Assert.Greater(r.Done, done, rite + " never ends"); Assert.IsFalse(_e.health.IsDead);
            }
            r.Clear(false); yield return null; yield return null;
            Assert.IsNull(GameObject.Find("RequiemNight")); Assert.IsNull(GameObject.Find("SoulRing")); Assert.IsFalse(SoulTether.Holding, "the chains let go");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shield_Breaks_WhenHisServantsFall_AndFuryComes()
        {
            yield return Fight(); int hp = _e.health.hp;
            _e.health.Damage(new DamageInfo { amount = 5, source = Team.Player, sure = true }); Assert.AreEqual(hp, _e.health.hp, "immune while they stand");
            foreach (var m in _boss.Minions.ToArray()) m.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, sure = true });
            yield return WorldTests.Until(() => _boss.Exposed, 6f, "exposed"); yield return null;
            Assert.IsFalse(_e.shielded); Assert.AreEqual("helpless", _e.GetComponent<SummonerPose>().Current);
            yield return new WaitForSeconds(0.5f); _e.health.Damage(new DamageInfo { amount = Mathf.CeilToInt(_e.health.maxHP * 0.45f), source = Team.Player, sure = true });
            yield return WorldTests.Until(() => _boss.Rites.Phase == 2, 6f, "phase two"); yield return WorldTests.Until(() => _boss.MinionsAlive > 0, 12f, "they rise again"); Assert.IsTrue(_e.shielded);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Sacrifice_TurnsAgainstHim_IfYouKillTheServantFirst()
        {
            yield return Fight(); int hp = _e.health.hp; var target = _boss.Minions.OrderByDescending(m => m.health.hp).First();
            _boss.Rites.Force(SummonerRites.Rite.Sacrifice); yield return new WaitForSeconds(0.5f);
            target.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, sure = true }); yield return new WaitForSeconds(0.4f);
            Assert.Less(_e.health.hp, hp, "the rite burns him"); Assert.IsTrue(_e.shielded, "and his shield holds");
        }

        [UnityTest, Category("Screenshots"), Timeout(200000)]
        public IEnumerator Capture_TheFight()
        {
            yield return Fight(); var r = _boss.Rites;
            foreach (var (rite, wait, file) in new[] { (SummonerRites.Rite.Hands, 1.2f, "invocador_manos"), (SummonerRites.Rite.Pages, 0.9f, "invocador_paginas"), (SummonerRites.Rite.Ring, 1f, "invocador_anillo"),
                         (SummonerRites.Rite.Rain, 1.5f, "invocador_lluvia"), (SummonerRites.Rite.Chains, 1.6f, "invocador_cadenas"), (SummonerRites.Rite.Echoes, 1.3f, "invocador_ecos"), (SummonerRites.Rite.Requiem, 3f, "invocador_requiem") })
            {
                r.Clear(false); yield return null; Hero.health.Init(9999); r.Force(rite); yield return new WaitForSeconds(wait); yield return WorldScreenshots.Shot(file);
            }
        }
    }
}
