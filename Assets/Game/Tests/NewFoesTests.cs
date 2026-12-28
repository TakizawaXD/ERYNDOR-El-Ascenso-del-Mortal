using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The enemies drawn from the packs in "Nuevos sprites" (2026-12-25): all of them, with their ability and particles.</summary>
    public class NewFoesTests
    {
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
            GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null;
        }

        [Test]
        public void EveryEnemy_HasAnAbility_AndItsEffectsExist()
        {
            foreach (var p in GameAssets.I.enemyPrefabs)
            {
                string id = p.GetComponent<EnemyController>().typeId;
                Assert.IsTrue(EnemySkill.Has(id), id + " has no ability nor particles");
            }
            foreach (var fx in new[] { "skullpillar", "eyebeam", "firebeam", "spikes", "soulbomb", "circle", "light", "heal", "firepillar", "crystal", "fireball", "cannonball", "arrow_bone", "arrow_demon" })
                Assert.Greater(PackFx.Frames(fx).Length, 0, "PackFx/" + fx);
        }

#if UNITY_EDITOR
        [Test]
        public void EveryEnemy_WearsTheNewArt()
        {
            foreach (var p in GameAssets.I.enemyPrefabs.Concat(new[] { "OrcChieftain", "BloodMother", "DemonLord", "FrostColossus", "LichSoul", "LichFrost", "LichEmber", "LichBlood", "LichPlague" }
                .Select(n => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{n}.prefab"))))
            {
                Assert.IsNotNull(p); if (JefeDB.Is(p.name)) continue;                                      // the 27 load theirs apart: JefeTests
                var sr = p.GetComponentInChildren<SpriteRenderer>(); Assert.IsNotNull(sr.sprite, p.name + " has no drawing");
                string path = UnityEditor.AssetDatabase.GetAssetPath(sr.sprite); var parts = path.Split('/'); string who = parts[3];
                string man = System.IO.File.ReadAllText($"Assets/Art/Characters/{who}/{who}_animations.json");
                bool king = who == "LichSoul" || who == "LichFrost" || who == "LichEmber" || who == "LichBlood";      // the detailed Lich Kings came back (2026-12-26)
                StringAssert.Contains(king ? "Lich King" : "Nuevos sprites", man, p.name + " still wears old art: " + path);
                if (king || who == EspectroFx.TypeId)
                {
                    // sharp: the texture keeps the size of its png and one art pixel is one game pixel
                    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path); ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                    Assert.AreEqual(w, sr.sprite.texture.width, p.name + " sheet was shrunk"); Assert.AreEqual(h, sr.sprite.texture.height); Assert.AreEqual(FilterMode.Point, sr.sprite.texture.filterMode);
                    Assert.AreEqual(2f / 3f, p.transform.localScale.x * sr.transform.localScale.x, 0.001f, p.name + " pixel size"); Assert.AreEqual(16f, sr.sprite.pixelsPerUnit); Assert.AreEqual(king ? 224f : 208f, sr.sprite.rect.width);
                }
                var ctrl = p.GetComponentInChildren<Animator>().runtimeAnimatorController; Assert.IsNotNull(ctrl, p.name + " animator");
                Assert.GreaterOrEqual(ctrl.animationClips.Length, who == EspectroFx.TypeId ? 22 : 24, p.name + " clips");
                foreach (var c in ctrl.animationClips)
                    foreach (var b in UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(c))
                        foreach (var k in UnityEditor.AnimationUtility.GetObjectReferenceCurve(c, b)) Assert.IsNotNull(k.value, c.name + " has an empty frame");
            }
        }
#endif

        static readonly string[] War = { "ImpBladeWar", "ImpTridentWar", "ImpCrossbowWar", "DemonWar", "DemonAxeWar", "DemonQueenWar", "DemonGreatWar", "HellWarlockWar" };

        [Test]
        public void Warriors_AreStrongerThanTheDemonTheyComeFrom()
        {
            foreach (var id in War)
            {
                var w = GameAssets.I.EnemyPrefab(id); Assert.IsNotNull(w, id); var a = w.GetComponent<EnemyController>(); var b = GameAssets.I.EnemyPrefab(id.Substring(0, id.Length - 3)).GetComponent<EnemyController>();
                Assert.Greater(a.maxHP, b.maxHP, id); Assert.GreaterOrEqual(a.damage, b.damage, id); Assert.AreEqual(3, EnemySkill.CountOf(id), id + " abilities"); Assert.Greater(CraftDB.Drops(id, EnemyKind.Demon).Length, 0, id + " loot");
            }
            Assert.IsTrue(War.All(id => Resources.Load<TextAsset>("Hell").text.Contains("ENEMY " + id + " ")), "a warrior is missing in Hell");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Warriors_FallIntoFury_WhenHalfDead()
        {
            SceneManager.LoadScene(MapDB.StartMap); yield return null; yield return null; var p = PlayerController.Current; p.health.Init(9999);
            foreach (var id in War)
            {
                var e = Object.Instantiate(GameAssets.I.EnemyPrefab(id), p.transform.position + Vector3.right * 3f, Quaternion.identity).GetComponent<EnemyController>(); yield return null; yield return null;
                var s = e.GetComponent<EnemySkill>(); Assert.IsNotNull(s, id); Assert.IsFalse(s.Furious, id); e.health.Damage(new DamageInfo { amount = e.health.maxHP / 2 + 1, source = p.health.team, attacker = p.transform });
                yield return null; Assert.IsTrue(e.health.IsDead || s.Furious, id + " has no fury"); Object.Destroy(e.gameObject); yield return null;
            }
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EveryAbility_CanBeUsed()
        {
            SceneManager.LoadScene("World");
            yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && PlayerController.Current != null, 30f, "load");
            yield return new WaitForSeconds(1f);
            var hero = PlayerController.Current; var done = new System.Collections.Generic.HashSet<EnemySkill.Move>(); bool particles = false;
            foreach (var prefab in GameAssets.I.enemyPrefabs)
            {
                string id = prefab.GetComponent<EnemyController>().typeId; var mv = EnemySkill.MoveOf(id);
                if (mv == EnemySkill.Move.None || mv == EnemySkill.Move.Heal || !done.Add(mv)) continue;
                hero.health.Init(9999);
                float d = mv == EnemySkill.Move.Slam || mv == EnemySkill.Move.Whirl ? 1.2f : 2.4f;
                var e = Object.Instantiate(prefab, hero.transform.position + Vector3.right * d, Quaternion.identity).GetComponent<EnemyController>();
                e.activeAt = ActiveTime.Always; e.fixedStats = true; e.spawned = true;
                yield return null; yield return null;
                e.health.Init(9999); e.Alert(); var s = e.GetComponent<EnemySkill>(); Assert.IsNotNull(s, id);
                float end = Time.time + 12f;
                while (s.Used == 0 && Time.time < end) { s.ForceNext(); hero.health.Init(9999); if (Motes.Alive > 0) particles = true; yield return null; }
                Assert.Greater(s.Used, 0, id + " never used " + EnemySkill.NameOf(id));
                yield return new WaitForSeconds(2.2f);
                Assert.IsFalse(e.shielded, id + " stays immune"); Assert.IsFalse(e.Locked && s.Used == 1 && Time.time > end, id + " stuck");
                Object.Destroy(e.gameObject);
            }
            Assert.GreaterOrEqual(done.Count, 11); Assert.IsTrue(particles || GfxSettings.ParticleMul <= 0f, "no particles");
        }
    }
}
