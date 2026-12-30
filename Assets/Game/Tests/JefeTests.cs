#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The 27 bosses redrawn one by one (2026-12-26): each with its own body, effects, voice and fight, and none of them heavy in memory.</summary>
    public class JefeTests
    {
        /// <summary>The giants are not in the roster list: they are taken from their file.</summary>
        static GameObject Of(string id) => GameAssets.I.EnemyPrefab(id) ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/" + id + ".prefab");
        static PlayerController Hero => PlayerController.Current;

        static IEnumerator Load()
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

        [Test]
        public void EachBoss_HasItsOwnBody_Light()
        {
            Assert.AreEqual(27, JefeDB.All.Length); var seen = new HashSet<string>();
            foreach (var r in JefeDB.All)
            {
                var p = GameAssets.I.EnemyPrefab(r.id); Assert.IsNotNull(p, r.id); var sr = p.GetComponentInChildren<SpriteRenderer>(); var look = p.GetComponent<JefeLook>(); Assert.AreEqual(r.id, look.id);
                Assert.AreEqual("Assets/Game/Jefes/" + r.id + ".png", AssetDatabase.GetAssetPath(sr.sprite)); Assert.AreEqual(2f / 3f, p.transform.localScale.x * sr.transform.localScale.x, 0.001f);
                foreach (var d in AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(p), true)) Assert.IsFalse(d.StartsWith("Assets/Art/Characters/Jefe"), r.id + " drags its sheets into memory: " + d);
                var body = Resources.Load<JefeRef>("Jefes/" + r.id).body; Assert.GreaterOrEqual(body.animationClips.Length, 24, r.id); var stub = (UnityEditor.Animations.AnimatorController)look.stub;
                CollectionAssert.AreEquivalent(((UnityEditor.Animations.AnimatorController)body).parameters.Select(x => x.name), stub.parameters.Select(x => x.name));
                foreach (var c in body.animationClips) foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(c)) foreach (var k in AnimationUtility.GetObjectReferenceCurve(c, b))
                {
                    var s = k.value as Sprite; Assert.IsNotNull(s, c.name + " has an empty frame"); string at = AssetDatabase.GetAssetPath(s); StringAssert.StartsWith($"Assets/Art/Characters/{r.id}/", at);
                    if (!seen.Add(at)) continue; var ti = (TextureImporter)AssetImporter.GetAtPath(at); ti.GetSourceTextureWidthAndHeight(out int w, out int h); Assert.AreEqual(w, s.texture.width, at + " was shrunk"); Assert.AreEqual(h, s.texture.height); Assert.AreEqual(FilterMode.Point, s.texture.filterMode);
                }
                Assert.AreEqual(6, JefeFx.Bolt(r.id).Length, r.id); Assert.AreEqual(8, JefeFx.Eruption(r.id).Length, r.id); Assert.AreEqual(5, JefeFx.Slash(r.id).Length, r.id); Assert.IsNotNull(Resources.Load<Texture2D>("JefeFx/" + r.id + "_part"));
                Assert.IsTrue(Sfx.Has("rugido_" + r.id), "roar of " + r.id); Assert.AreEqual(3, EnemySkill.CountOf(r.id), r.id); Assert.Greater(CraftDB.Drops(r.id, r.kind).Length, 0);
                foreach (var (m, _) in CraftDB.Drops(r.id, r.kind)) Assert.IsNotNull(CraftDB.Get(m), r.id + " drops " + m);
            }
        }

        [Test]
        public void EveryBody_IsAsBigAsItsDrawing()
        {
            foreach (var p in GameAssets.I.enemyPrefabs) { var e = p.GetComponent<EnemyController>(); if (e != null) Assert.IsTrue(EnemyBody.Knows(e.typeId), e.typeId + " has no measured body (python Tools/CharAnim/cuerpos.py)"); }
        }

        /// <summary>The sword finds the edge of the drawn body, and the blow of a giant finds the hero who stands before it.</summary>
        [UnityTest]
        public IEnumerator TheBlow_LandsWhereItIsSeen()
        {
            yield return Load(); Hero.health.Init(99999); Vector2 at = Hero.transform.position;
            foreach (var id in new[] { "JefeUrsula", "JefeReyBruma", "FrostColossus", "Orc", "RataGigante", "Bat", "TiranoAncestral", "LichSoul" })
            {
                foreach (var w in Walker.Live.ToArray()) if (w && w.fighter) w.gameObject.SetActive(false);      // the guards of the village would strike it first
                var g = Object.Instantiate(Of(id), at + Vector2.right * 6f, Quaternion.identity); var e = g.GetComponent<EnemyController>(); yield return null; yield return null; e.Freeze(20f); e.Face(Vector2.left); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                var b = g.GetComponent<EnemyBody>(); Assert.IsNotNull(b, id); var c = b.Shape.bounds; Assert.Greater(c.size.x, 0.3f, id);
                int hp = e.health.hp; Physics2D.SyncTransforms(); Combat.Hit(new Vector2(c.min.x - 0.1f, c.center.y), 0.3f, new DamageInfo { amount = 5, source = Team.Player, sure = true }, Hero.transform); Assert.Less(e.health.hp, hp, id + ": the sword went through its body");
                int h = e.health.hp; yield return new WaitForSeconds(0.4f); Combat.Hit(new Vector2(c.min.x - 1.2f, c.center.y), 0.3f, new DamageInfo { amount = 5, source = Team.Player, sure = true }, Hero.transform); Assert.AreEqual(h, e.health.hp, id + ": hit in the air");
                // now it strikes: the hero is at the edge of its range
                Object.DestroyImmediate(g); g = Object.Instantiate(Of(id), at + Vector2.right * 3f, Quaternion.identity); e = g.GetComponent<EnemyController>(); e.ranged = false; e.activeAt = ActiveTime.Always; string killer = ""; e.health.Died += () => killer = System.Environment.StackTrace; yield return null; yield return null; e.Alert();
                g.transform.position = at + Vector2.right * (e.StrikeRange * 0.9f); Hero.health.Init(99999); float t = Time.time; bool hit = false; while (Time.time - t < 9f && !(hit = Hero.health.hp < Hero.health.maxHP)) yield return null; Assert.IsTrue(hit, id + $" never reached the hero: at {(Vector2)e.transform.position - (Vector2)Hero.transform.position}, strikes at {e.StrikeRange}, locked {e.Locked}, last {e.LastMove}, active {e.activeAt}, night {DayNight.IsNight}, hp {e.health.hp}, dressed {e.GetComponentInChildren<BodyLook>()?.Loaded}, speed {Time.timeScale}, killed by {killer}"); Object.DestroyImmediate(g); Hero.transform.position = at; yield return null;
            }
        }

        [Test]
        public void EveryCreature_HasTheVoiceOfItsKind()
        {
            foreach (var p in GameAssets.I.enemyPrefabs)
            {
                var (v, pitch) = MonsterVoices.Of(p.GetComponent<EnemyController>().typeId); Assert.AreNotEqual("", v, p.name + " has no voice"); Assert.That(pitch, Is.InRange(0.5f, 1.5f));
                foreach (var act in new[] { "idle", "alert", "attack", "hurt", "die" }) Assert.IsTrue(Sfx.Has("vox_" + v + "_" + act), v + " " + act);
            }
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator TheyGuardTheirOwnPlaces_AndGrowl()
        {
            yield return Load(); foreach (var d in Object.FindObjectsByType<SouthDungeon>(FindObjectsInactive.Include, FindObjectsSortMode.None)) d.SendMessage("Build"); yield return null;   // they are dug when the hero comes near
            var all = Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var (flag, type) in new[] { ("C1", "JefeFenrak"), ("C2", "JefeGrommash"), ("C3", "JefeCentinela"), ("C4", "JefeSenescal"), ("C5", "JefeMinoEscarcha"), ("C6", "JefeAsterionTumbas"), ("C7", "JefeCorazonMagma"), ("C8", "JefeMorgra"),
                                                 ("K1", "JefeReyLobo"), ("K5", "JefeAsterionEterno"), ("K6", "JefeInfernal"), ("K7", "JefeDemonioTorre"), ("K8", "JefeReyCaido") })
            {
                var e = all.Single(x => x.bossFlag == "boss_" + flag); Assert.AreEqual(type, e.typeId); Assert.IsTrue(e.isBoss); Assert.AreEqual(4f / 3f, e.transform.localScale.y, 0.01f, type); Assert.IsFalse(e.GetComponent<JefeLook>().Loaded, type + " is far: it must not be loaded");
                Assert.AreNotEqual(e.typeId.Substring(4).ToUpperInvariant(), e.displayName, type + " has no title");
            }
            foreach (var l in Resources.Load<TextAsset>("Hell").text.Split('\n').Where(x => x.StartsWith("DBOSS") && !x.Contains(" none ") && !x.Contains(" DemonAsh "))) Assert.IsTrue(JefeDB.Is(l.Split(' ')[2]), l);
            Assert.AreEqual(9, all.Count(x => x.bossFlag.StartsWith("boss_S_") && JefeDB.Is(x.typeId)), "the nine of the south: " + string.Join(", ", all.Where(x => x.bossFlag.StartsWith("boss_S_")).Select(x => x.typeId)));
            var w = Object.Instantiate(GameAssets.I.EnemyPrefab("WolfWarrior"), Hero.transform.position + Vector3.right * 3f, Quaternion.identity).GetComponent<EnemyController>(); w.activeAt = ActiveTime.Always; w.spawned = true; yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(MonsterVoices.Growl(Hero.transform.position), "nobody growls");
        }

        /// <summary>Each one fights for real: its shot or its eruption, its slash, its roar... and dies.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator EachFights_WithItsOwnEffects([Values(0, 1, 2, 3)] int part)
        {
            yield return Load(); Time.timeScale = 1.6f;
            foreach (var x in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if (Vector2.Distance(x.transform.position, Hero.transform.position) < 40f) x.gameObject.SetActive(false);
            for (int n = part * 7; n < Mathf.Min(27, part * 7 + 7); n++)
            {
                var r = JefeDB.All[n]; Hero.health.Init(99999); var e = Object.Instantiate(GameAssets.I.EnemyPrefab(r.id), (Vector2)Hero.transform.position + Vector2.right * 4f, Quaternion.identity).GetComponent<EnemyController>();
                e.activeAt = ActiveTime.Always; e.spawned = true; e.displayName = r.id; yield return null; yield return null; Assert.IsTrue(e.GetComponent<JefeLook>().Loaded, r.id + " loads near the hero");
                e.maxHP = 9000; e.health.Init(9000); e.Alert(); bool shot = false, boom = false; float end = Time.time + 30f; bool taken = false;
                while (Time.time < end && !(shot && boom))
                {
                    if (Vector2.Distance(e.transform.position, Hero.transform.position) > 7f) e.transform.position = Hero.transform.position + Vector3.right * 4f;
                    Hero.health.Init(99999); e.Alert(); var sk = e.GetComponent<EnemySkill>(); if (sk) sk.ForceNext();
                    foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) { var s = sr.sprite; if (s == null) continue; shot |= JefeFx.Bolt(r.id).Contains(s); boom |= JefeFx.Eruption(r.id).Contains(s); }
                    if (boom && !taken) { taken = true; yield return new WaitForSeconds(0.12f); yield return WorldScreenshots.Shot("jefe_" + r.id); }
                    // half the table throws nothing: a howl or a rush has no shot
                    if (boom && r.ma != EnemySkill.Move.Volley && r.ma != EnemySkill.Move.Nova && r.mb != EnemySkill.Move.Volley && r.mb != EnemySkill.Move.Nova && !r.ranged) shot = true;
                    yield return null;
                }
                Assert.IsTrue(boom, r.id + ": no eruption"); Assert.IsTrue(shot, r.id + ": no shot of its own");
                float fall = Time.time + 5f; while (!e.health.IsDead && Time.time < fall) { e.health.Damage(new DamageInfo { amount = 9999999, source = Team.Player, sure = true }); yield return null; }   // a dodge or a dive protects it for a moment
                yield return new WaitForSeconds(0.4f); Assert.IsTrue(e.health.IsDead, r.id); Object.Destroy(e.gameObject); yield return null;
            }
        }

        [UnityTest, Category("Screenshots"), Timeout(300000)]
        public IEnumerator Shot_OfTheTwentySeven()
        {
            yield return Load(); foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
            for (int g = 0; g < 9; g++)
            {
                var L = new List<GameObject>();
                for (int i = 0; i < 3; i++) { var go = Object.Instantiate(GameAssets.I.EnemyPrefab(JefeDB.All[g * 3 + i].id), (Vector2)Hero.transform.position + new Vector2((i - 1) * 6.4f, -4.5f), Quaternion.identity); go.GetComponent<EnemyController>().enabled = false; L.Add(go); }
                yield return new WaitForSeconds(0.5f); yield return WorldScreenshots.Shot("jefes27_" + g); foreach (var go in L) Object.Destroy(go); yield return null;
            }
        }
    }
}
#endif
