#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>El Espectro Fatuo and the four Lich Kings (2026-12-26): sharp drawings, the ghost's own effects and his fight.</summary>
    public class EspectroTests
    {
        static PlayerController Hero => PlayerController.Current;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput();
            GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null;
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 30f, "load");
            yield return new WaitForSeconds(0.6f); Hero.health.Init(99999);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true;
            GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; Sfx.BossMusic(false); BossHud.Hide(); yield return null;
        }

        static GameObject Prefab(string n) => GameAssets.I.EnemyPrefab(n) ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{n}.prefab");

        static EnemyController Spawn(string n, Vector2 off)
        {
            var e = Object.Instantiate(Prefab(n), (Vector2)Hero.transform.position + off, Quaternion.identity).GetComponent<EnemyController>();
            e.activeAt = ActiveTime.Always; e.spawned = true; return e;
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator HisCrypt_IsGuardedByHisNewSelf()
        {
            var all = Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(e => e.bossFlag == "boss_K4").ToArray();
            Assert.AreEqual(1, all.Length); Assert.AreEqual(EspectroFx.TypeId, all[0].typeId); Assert.AreEqual("EL ESPECTRO FATUO, AZOTE DE VALGRIMM", all[0].displayName); Assert.GreaterOrEqual(all[0].maxHP, 300);
            foreach (var (f, n) in new[] { (EspectroFx.Bolt, 4), (EspectroFx.Slash, 3), (EspectroFx.Burst, 4), (EspectroFx.Whirl, 4), (EspectroFx.Column, 5) }) Assert.AreEqual(n, f.Length);
            Assert.Greater(CraftDB.Drops(EspectroFx.TypeId, EnemyKind.Demon).Length, 0); yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator HeFights_WithHisOwnFire([Values(0, 1, 2)] int phase)
        {
            var e = Spawn(EspectroFx.TypeId, Vector2.right * 4f); e.isBoss = true; e.bossFlag = "boss_K4"; e.displayName = "EL ESPECTRO FATUO"; yield return null; yield return null;
            var b = e.gameObject.AddComponent<LordBrain>(); e.health.Init(9000); e.maxHP = 9000; e.health.hp = phase == 0 ? 9000 : phase == 1 ? 5000 : 2000; e.Alert();
            bool vortex = false, slash = false, comet = false, pillar = false; Time.timeScale = 2f; float end = Time.time + 90f; int shots = 0; float next = 0;
            while (Time.time < end && !(vortex && slash && (phase == 1 ? pillar : comet) && (phase < 2 || pillar)))
            {
                Hero.health.Init(99999); e.Alert();
                foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                {
                    var s = sr.sprite; if (s == null) continue;
                    vortex |= EspectroFx.Whirl.Contains(s); slash |= EspectroFx.Slash.Contains(s); comet |= EspectroFx.Bolt.Contains(s); pillar |= EspectroFx.Column.Contains(s);
                }
                if ((vortex || pillar) && shots < 3 && Time.time > next) { next = Time.time + 1.2f; yield return WorldScreenshots.Shot($"espectro_fase{phase + 1}_{shots++}"); }
                yield return null;
            }
            Assert.IsTrue(vortex, "vortex"); Assert.IsTrue(slash, "slash"); Assert.IsTrue(phase == 1 || comet, "comet"); Assert.IsTrue(phase == 0 || pillar, "pillar"); Assert.Greater(b.Cast, 0);
            e.health.Damage(new DamageInfo { amount = 9999999, source = Team.Player, sure = true }); yield return new WaitForSeconds(0.5f); Assert.IsTrue(e.health.IsDead);
        }

        [UnityTest, Category("Screenshots"), Timeout(200000)]
        public IEnumerator Shot_OfTheFive()
        {
            var L = new[] { "LichSoul", "LichFrost", EspectroFx.TypeId, "LichEmber", "LichBlood" }; var es = new EnemyController[5];
            for (int i = 0; i < 5; i++) { es[i] = Spawn(L[i], new Vector2((i - 2) * 6.5f, i % 2 == 0 ? 1.5f : -5f)); es[i].enabled = false; var b = es[i].GetComponent<BossBrain>(); if (b) b.enabled = false; }
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if (!es.Contains(e)) e.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot("espectro_y_liches", 1920, 1080);
        }
    }
}
#endif
