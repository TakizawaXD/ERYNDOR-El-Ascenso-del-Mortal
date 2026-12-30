#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>Each species is itself (2026-12-26): its own three abilities, ground that changes, a life of its own when nobody bothers it, and a home that looks like it.</summary>
    public class SpeciesTests
    {
        static PlayerController Hero => PlayerController.Current;
        static IEnumerator Load()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null;
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 30f, "load"); yield return new WaitForSeconds(0.6f); Hero.health.Init(999999);
            foreach (var x in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if (Vector2.Distance(x.transform.position, Hero.transform.position) < 40f) x.gameObject.SetActive(false);
        }
        [UnityTearDown]
        public IEnumerator TearDown() { LiveGround.Clear(); SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static EnemyController Spawn(string id, Vector2 at) { var p = GameAssets.I.EnemyPrefab(id); Assert.IsNotNull(p, id); var e = Object.Instantiate(p, at, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.activeAt = ActiveTime.Always; return e; }
        /// <summary>A clear piece of land, away from towns.</summary>
        static Vector2 Meadow()
        {
            var w = WorldInfo.Current; Vector2 c = Hero.transform.position;
            for (int r = 6; r < 90; r += 3) for (int a = 0; a < 360; a += 20) { var q = c + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * r; bool ok = w.TownAt(q) == null && !w.Underground(q); for (int y = -5; ok && y <= 5; y++) for (int x = -8; ok && x <= 8; x++) ok = w.Walkable(q + new Vector2(x, y)) && !w.InShallows(q + new Vector2(x, y)); if (ok && Physics2D.OverlapBoxAll(q, new Vector2(12, 7), 0).Count(k => !k.isTrigger && k.GetComponentInParent<Actor>() == null) < 2) return q; }
            Assert.Fail("no meadow"); return c;
        }
        static void Shot(string name)
        {
            var cam = Camera.main; var rt = new RenderTexture(1280, 720, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); cam.targetTexture = old; RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("Documentation/Screenshots"); System.IO.File.WriteAllBytes("Documentation/Screenshots/" + name + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); Object.DestroyImmediate(rt);
        }

        [Test]
        public void NoTwoKinds_FightTheSame()
        {
            var seen = new Dictionary<string, string>(); var bad = new List<string>();
            foreach (var p in GameAssets.I.enemyPrefabs)
            {
                var e = p.GetComponent<EnemyController>(); string id = e.typeId; if (!EnemySkill.Has(id) || p.GetComponent<BossBrain>() != null) continue; var kit = EnemySkill.KitOf(id); if (kit.Length == 0) continue;
                if (kit.Distinct().Count() != 3) bad.Add($"{id} has {kit.Length}: {string.Join(",", kit)}"); string k = string.Join(",", kit); if (e.isBoss) continue; if (seen.TryGetValue(k, out var other) && other != id) bad.Add($"{id} = {other}: {k}"); seen[k] = id;
                foreach (var n in EnemySkill.NamesOf(id)) Assert.LessOrEqual(n.Length, 30, n);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad)); Assert.Greater(seen.Count, 140);
        }

        [Test]
        public void EveryKind_RestsAndEats_WithItsOwnBody()
        {
            var bad = new List<string>();
            foreach (var p in GameAssets.I.enemyPrefabs)
            {
                var e = p.GetComponent<EnemyController>(); string id = e.typeId; if (e.isBoss || id.StartsWith("Hero")) continue; if (!Posture.Knows(id)) { bad.Add(id); continue; }
                if (SpeciesDB.Of(id).home == "") bad.Add(id + " has no home"); if (Resources.Load<Texture2D>("Natural/" + id + "_descansa") == null || Resources.Load<Texture2D>("Natural/" + id + "_come") == null) bad.Add(id + " lacks a drawing");
                if (EnemySkill.KitOf(id).Contains(EnemySkill.Move.Burrow) && Resources.Load<Texture2D>("Natural/" + id + "_excava") == null) bad.Add(id + " cannot dig");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
            foreach (var t in Dens.All.Keys) foreach (var k in new[] { "_suelo", "_centro", "_cosa" }) { var x = Resources.Load<Texture2D>("Guaridas/" + t + k); Assert.IsNotNull(x, t + k); Assert.AreEqual(FilterMode.Point, x.filterMode); }
            foreach (var t in Dens.All.Values) { Assert.IsNotNull(CraftDB.Get(t.mat), t.id + " " + t.mat); foreach (var k in t.kinds) Assert.IsNotNull(GameAssets.I.EnemyPrefab(k), k); }
        }

        /// <summary>The twenty-four new abilities, each by a creature that has it: it happens, leaves what it must, and the creature is whole afterwards.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator EachAbility_Happens([Values(0, 1, 2, 3)] int part)
        {
            yield return Load(); Vector2 at = Meadow(); var all = new (EnemySkill.Move m, string id, LiveGround.Kind? leaves)[]
            {
                (EnemySkill.Move.Burrow, "GusanoArena", LiveGround.Kind.Hole), (EnemySkill.Move.Web, "TejedoraTumbas", LiveGround.Kind.Web), (EnemySkill.Move.Spores, "Micelio", LiveGround.Kind.Spores), (EnemySkill.Move.Gore, "Minotaur", null), (EnemySkill.Move.Grab, "CangrejoAcorazado", null), (EnemySkill.Move.Freeze, "SierpeEscarcha", LiveGround.Kind.Ice),
                (EnemySkill.Move.Icicles, "OrcFrostCave", null), (EnemySkill.Move.Trail, "Hellhound", LiveGround.Kind.Fire), (EnemySkill.Move.Burst, "LavaGolem", LiveGround.Kind.Fire), (EnemySkill.Move.Climb, "PanteraSombra", null), (EnemySkill.Move.Dive, "AvispaDorada", null), (EnemySkill.Move.Pull, "SapoVenenoso", null),
                (EnemySkill.Move.Shade, "Reaper", null), (EnemySkill.Move.Brood, "Basilisco", null), (EnemySkill.Move.Screech, "Bat", null), (EnemySkill.Move.Roll, "Escarabajo", null), (EnemySkill.Move.Tail, "TiranoAncestral", null), (EnemySkill.Move.Inhale, "MilBocas", null),
                (EnemySkill.Move.Rift, "GuardianAntiguo", null), (EnemySkill.Move.Feast, "LoboSarnoso", null), (EnemySkill.Move.Split, "SlimeGreen", null), (EnemySkill.Move.Throw, "GoblinAxe", null), (EnemySkill.Move.Lob, "Orc", null), (EnemySkill.Move.Leech, "BloodMonster", null),
            };
            var bad = new List<string>();
            foreach (var (m, id, leaves) in all.Where((_, i) => i % 4 == part))
            {
                LiveGround.Clear(); Hero.transform.position = at; Hero.GetComponent<Rigidbody2D>().position = at; Hero.health.Init(999999); yield return new WaitForSeconds(0.3f); int foes = EnemyController.Active.Count; float d = m == EnemySkill.Move.Tail || m == EnemySkill.Move.Grab || m == EnemySkill.Move.Burst || m == EnemySkill.Move.Screech ? 1.6f : 3.6f;
                var e = Spawn(id, at + Vector2.right * d); yield return null; yield return null; var s = e.GetComponent<EnemySkill>(); if (m == EnemySkill.Move.Feast) { var c = Spawn("Orc", at + Vector2.right * 5f); yield return null; Corpse.Leave(c, c.BodySprite, "Orco", null); Object.Destroy(c.gameObject); e.health.hp = e.health.maxHP / 2; }
                if (e.Hidden) e.health.Damage(new DamageInfo { amount = 1, source = Team.Player, sure = true });   // the ones that lie in wait: a blow brings them out
                e.Alert(); float t0 = Time.time; bool did = false, left = false; int hp0 = e.health.hp;
                while (Time.time - t0 < 14f && !did) { if (s.Last != m || s.Used == 0) { if (!e.Locked) { s.Prepare(m); if (m == EnemySkill.Move.Pull || m == EnemySkill.Move.Dive || m == EnemySkill.Move.Shade || m == EnemySkill.Move.Feast || m == EnemySkill.Move.Gore) if (((Vector2)e.transform.position - (Vector2)Hero.transform.position).magnitude < e.StrikeRange + 1.2f) e.PlaceAt((Vector2)Hero.transform.position + Vector2.right * (e.StrikeRange + 1.8f)); } } else did = true; yield return null; }
                if (!did) { bad.Add($"{id} never did {m} (last {s.Last}, used {s.Used})"); Object.Destroy(e.gameObject); continue; }
                float cap = Time.time + 0.9f; bool shot = false; t0 = Time.time; while (Time.time - t0 < 5f && e != null) { if (leaves.HasValue && LiveGround.CountOf(leaves.Value) > 0) left = true; if (!shot && Time.time > cap) { shot = true; Shot("especie_" + m); } if (Time.time - t0 > 1f && !e.Locked) break; yield return null; }
                yield return new WaitForSeconds(0.5f); if (leaves.HasValue && !left) bad.Add($"{m} left no {leaves}"); if (e != null && (!e.BodySprite.enabled || e.health.Invulnerable && !e.Locked)) bad.Add($"{id} is not whole after {m}");
                if (m == EnemySkill.Move.Brood || m == EnemySkill.Move.Split) { t0 = Time.time; while (Time.time - t0 < 4f && !EnemyController.Active.Any(x => x.young)) yield return null; if (!EnemyController.Active.Any(x => x.young)) bad.Add(id + " had no young"); }
                if (m == EnemySkill.Move.Feast && e != null && e.health.hp <= hp0) bad.Add("Feast did not heal"); foreach (var x in EnemyController.Active.ToArray()) if (x.spawned) Object.Destroy(x.gameObject); yield return null;
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGround_Answers()
        {
            yield return Load(); Vector2 at = Meadow(); Hero.PlaceAt(at); yield return null;
            Assert.IsNotNull(LiveGround.Put(LiveGround.Kind.Ice, at, 1.4f, 20f)); yield return new WaitForSeconds(0.2f); Assert.Less(LiveGround.Grip, 0.5f, "ice does not slip"); TerrainFx.Hit(at, Element.Fire, 1f, false); yield return null; yield return null; Assert.AreEqual(0, LiveGround.CountOf(LiveGround.Kind.Ice), "fire did not melt it"); Assert.AreEqual(1f, LiveGround.Grip);
            LiveGround.Put(LiveGround.Kind.Web, at, 1.4f, 20f); yield return new WaitForSeconds(0.2f); Assert.Less(LiveGround.Pace, 0.6f, "webs do not hold"); Assert.Less(PlayerController.Wading, 0.6f); var o = Spawn("Orc", at + Vector2.right * 0.5f); LiveGround.Put(LiveGround.Kind.Fire, at, 1f, 6f, 2); yield return null; yield return null; Assert.AreEqual(0, LiveGround.CountOf(LiveGround.Kind.Web), "fire did not burn it");
            Hero.health.Init(999999); int hp = Hero.health.hp, orc = o.health.hp; yield return new WaitForSeconds(1.8f); Assert.Less(Hero.health.hp, hp, "fire does not burn the hero"); LiveGround.Put(LiveGround.Kind.Ice, at, 1f, 3f); Assert.AreEqual(0, LiveGround.CountOf(LiveGround.Kind.Fire), "ice did not put it out"); Object.Destroy(o.gameObject); LiveGround.Clear();
            LiveGround.Put(LiveGround.Kind.Venom, at, 1.4f, 20f); yield return new WaitForSeconds(1.3f); Assert.IsTrue(Hero.GetComponent<Poison>() != null, "venom does not poison"); for (int i = 0; i < 90; i++) LiveGround.Put(LiveGround.Kind.Hole, at + new Vector2(i % 12 - 6, i / 12 - 3) * 0.6f, 0.1f, 9f); Assert.LessOrEqual(LiveGround.Count, LiveGround.Max); LiveGround.Clear();
            // shallows freeze over
            var w = WorldInfo.Current; Vector2? sh = null; for (int y = 0; y < w.height && sh == null; y++) for (int x = 0; x < w.surfaceWidth && sh == null; x++) { var q = new Vector2(x + 0.5f, y + 0.5f); char c = w.Cell(x, w.height - 1 - y); if (c == 'w') sh = q; }
            Assert.IsNotNull(sh); Assert.AreEqual(1, ShoreWade.MediumAt(w, sh.Value)); LiveGround.Put(LiveGround.Kind.Ice, sh.Value, 1f, 5f); Assert.AreEqual(0, ShoreWade.MediumAt(w, sh.Value), "the water did not freeze");
            var crate = new GameObject("crate"); crate.transform.position = at; crate.AddComponent<BoxCollider2D>(); crate.AddComponent<Breakable>(); Physics2D.SyncTransforms(); Assert.GreaterOrEqual(LiveGround.Smash(at, 1f), 1);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheyLive_WhenNobodyBothersThem()
        {
            yield return Load(); Vector2 at = Meadow(); Hero.PlaceAt(at + Vector2.left * 8f); yield return null; var wolf = Spawn("LoboSarnoso", at); wolf.aggroRange = 1f; yield return null; yield return null; var h = wolf.GetComponent<Habits>(); Assert.IsNotNull(h);
            h.Do(Habits.Doing.Rest, 5f); yield return new WaitForSeconds(0.5f); Assert.AreEqual("descansa", wolf.GetComponent<Posture>().Current); StringAssert.DoesNotContain("Idle", wolf.BodySprite.sprite.texture.name);
            var orc = Spawn("Orc", at + Vector2.right * 2f); yield return null; Corpse.Leave(orc, orc.BodySprite, "Orco", null); Object.Destroy(orc.gameObject); h.Do(Habits.Doing.Eat, 7f); yield return new WaitForSeconds(3f); Assert.AreEqual(Habits.Doing.Eat, h.Now); Assert.AreEqual("come", wolf.GetComponent<Posture>().Current);
            var prey = Object.FindObjectsByType<Animal>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(a => !a.friendly && a.species != "cat" && a.species != "dog"); var g = Object.Instantiate(prey.gameObject, at + Vector2.up * 3f, Quaternion.identity); g.SetActive(true); yield return null; var ph = g.GetComponent<Health>(); float t = Time.time; h.Do(Habits.Doing.Hunt, 14f); while (Time.time - t < 40f && ph != null && ph.hp >= ph.maxHP) { if (h.Now != Habits.Doing.Hunt) { g.transform.position = wolf.transform.position + Vector3.up * 3f; h.Do(Habits.Doing.Hunt, 14f); } yield return null; }      /* the prey may run out of sight: it tries again */ Assert.IsTrue(ph == null || ph.hp < ph.maxHP, "the wolf caught nothing: " + h.Now);
            var worm = Spawn("GusanoArena", at + Vector2.right * 4f); yield return null; yield return null; var wh = worm.GetComponent<Habits>(); wh.Do(Habits.Doing.Buried, 30f); yield return new WaitForSeconds(1.6f); Assert.IsFalse(worm.BodySprite.enabled, $"it is not under the ground: {wh.Now} a {Vector2.Distance(Hero.transform.position, worm.transform.position):0.0}, atenta {worm.Engaged}, pose {worm.GetComponent<Posture>()?.Current}"); Hero.PlaceAt((Vector2)worm.transform.position + Vector2.left * 1.8f); yield return new WaitForSeconds(0.8f); Assert.IsTrue(worm.BodySprite.enabled, "it did not come out"); Assert.IsTrue(worm.Engaged); Assert.IsFalse(worm.health.Invulnerable);
            foreach (var x in EnemyController.Active.ToArray()) if (x.spawned) Object.Destroy(x.gameObject); yield return null; Assert.IsNull(wolf ? wolf : null);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator EachDen_IsAHome()
        {
            yield return Load(); Vector2 at = Meadow(); Hero.PlaceAt(at + Vector2.down * 3.6f); Hero.health.Init(999999); yield return new WaitForSeconds(1f);
            foreach (var t in Dens.All.Values)
            {
                var d = Dens.Build(t, at); Assert.GreaterOrEqual(d.root.transform.childCount, 7, t.id); Assert.AreEqual(1, d.root.GetComponentsInChildren<Spot>().Length, t.id + " nothing to search"); yield return new WaitForSeconds(0.4f); Shot("guarida_" + t.id);
                var b = d.root.GetComponentsInChildren<Breakable>(); Assert.Greater(b.Length, 3); b[0].Break(); d.root.GetComponentInChildren<Spot>().Interact(Hero); yield return null; Object.Destroy(d.root); LiveGround.Clear(); yield return null;
            }
            // and the world has them: walk over the map
            var w = WorldInfo.Current; var seen = new HashSet<string>(); int n = 0; for (int y = 20; y < w.height - 10; y += 26) for (int x = 13; x < w.surfaceWidth; x += 52) { Hero.PlaceAt(new Vector2(x, y)); Hero.health.Init(999999); yield return new WaitForSecondsRealtime(0.45f); }
            foreach (var d in Dens.Known) { n++; seen.Add(d.theme.id); Assert.IsNull(w.TownAt(d.at), "a den in a town"); Assert.IsFalse(RealmCity.Contains(d.at)); } Debug.Log($"REINO guaridas {n}: {string.Join(" ", seen)}"); Assert.Greater(n, 5); Assert.Greater(seen.Count, 3);
        }
    }
}
#endif
