using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The bestiary of the Earth (2026-12-25): every creature exists, acts, lives where it should and looks different (Documentation/Screenshots/bestia_*).</summary>
    [Category("Beasts")]
    public class BeastTests
    {
        VirtualInput _in; static readonly Vector2 Field = new Vector2(159.2f, 275.65f);
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); _in = new VirtualInput(); GameInput.Source = _in; GameManager.State = PlayerState.NewCharacter("knight"); GameManager.State.level = 40; SpawnDirector.Enabled = false; Time.timeScale = 1; WeatherSystem.AutoCycle = false;
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && PlayerController.Current != null && Roads.Ready, 150f, "world");
            GameManager.State.clock = 12 * 60; WorldTests.Teleport(PlayerController.Current, Field); PlayerController.Current.health.Init(99999); yield return new WaitForSeconds(1.5f);
        }
        [UnityTearDown]
        public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; WeatherSystem.AutoCycle = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        static EnemyController Make(string id, Vector2 at, EnemyRank rank = EnemyRank.Normal) { var e = Object.Instantiate(GameAssets.I.EnemyPrefab(id), at, Quaternion.identity).GetComponent<EnemyController>(); e.Setup(rank, 10, false); return e; }
        /// <summary>The hero on the open field, really there: loading the world puts it back in its village.</summary>
        static IEnumerator Stand()
        {
            for (int i = 0; i < 5; i++)
            {
                WorldTests.Teleport(PlayerController.Current, Field); PlayerController.Current.health.Init(99999); yield return new WaitForSeconds(0.4f);
                if (Vector2.Distance(PlayerController.Current.transform.position, Field) < 1.5f && Vector2.Distance(Camera.main.transform.position, Field) < 3f) yield break;
            }
            Assert.Fail($"the hero does not stay on the field: {PlayerController.Current.transform.position}, camera {Camera.main.transform.position}");
        }
        static void Clear() { foreach (var e in EnemyController.Active.ToArray()) if (e) Object.Destroy(e.gameObject); }

        [Test]
        public void EveryBeast_IsComplete_AndLivesWhereItShould()
        {
            Assert.GreaterOrEqual(BeastDB.All.Length, 40); var bad = new List<string>(); int[] low = { 0, 1, 8, 20, 30, 40, 60 };
            foreach (var r in BeastDB.All)
            {
                var g = GameAssets.I.EnemyPrefab(r.id); if (g == null) { bad.Add(r.id + " sin prefab"); continue; } if (!EnemySkill.Has(r.id)) bad.Add(r.id + " sin habilidad"); if (r.tier > 1 && EnemySkill.CountOf(r.id) < 2) bad.Add(r.id + " solo una");
                foreach (var (id, c) in CraftDB.Drops(r.id, r.kind)) if (CraftDB.Get(id) == null) bad.Add(r.id + " botin " + id); if (r.illness != "" && StatusFx.Get(r.illness) == null) bad.Add(r.id + " mal " + r.illness);
                foreach (char c in r.day + r.night) { if (!SpawnDirector.Table.TryGetValue(c, out var t) || !t.day.Contains(r.id) && !t.night.Contains(r.id)) bad.Add(r.id + " no sale en " + c); if (Nature.Lord(c) < low[r.tier]) bad.Add($"{r.id} tier {r.tier} en {c} fuerza {Nature.Lord(c)}"); }
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EveryBeast_StrikesAndDies()
        {
            var bad = new List<string>(); var hero = PlayerController.Current;
            foreach (var pack in BeastDB.All.Select((r, i) => (r, i)).GroupBy(x => x.i / 4))
            {
                WorldTests.Teleport(hero, Field); hero.health.Init(99999); var l = new List<(EnemyController e, Vector2 from)>(); int k = 0;
                foreach (var (r, _) in pack) { Vector2 at = Field + new Vector2(k % 2 == 0 ? -3.5f : 3.5f, k < 2 ? 1.2f : -1.2f); k++; if (r.ai == AIProfile.Ambusher) at = Vector2.Lerp(Field, at, 0.45f); var e = Make(r.id, at); l.Add((e, at)); }
                yield return null; foreach (var (e, _) in l) { e.Alert(); e.health.Init(99999); }
                float end = Time.time + 9f; var used = new HashSet<EnemyController>();
                while (Time.time < end && used.Count < l.Count) { foreach (var (e, _) in l) { var s = e.GetComponent<EnemySkill>(); if (s != null) { if (s.Used > 0) used.Add(e); else if (Random.value < 0.05f) s.ForceNext(); } } yield return null; }
                foreach (var (e, _) in l) { if (!used.Contains(e)) bad.Add(e.typeId + $" no usa su habilidad (a {Vector2.Distance(e.transform.position, hero.transform.position):0.0}, alcance {e.StrikeRange:0.0}, escondido {e.Hidden}, atento {e.Engaged}, quieto {e.Locked}, hace {e.GetComponent<Habits>()?.Now}, vida {e.health.hp}, activo {e.enabled})"); }
                for (float until = Time.time + 6f; Time.time < until && l.Any(x => x.e != null && !x.e.health.IsDead);) { foreach (var (e, _) in l) if (e != null && !e.health.IsDead) e.health.Damage(new DamageInfo { amount = 999999, source = Team.Player, sure = true }); yield return new WaitForSeconds(0.2f); }   // a raised guard only holds for a moment
                yield return new WaitForSeconds(0.4f); foreach (var (e, _) in l) if (e != null && !e.health.IsDead) bad.Add(e.typeId + " no muere"); Clear(); yield return null;
            }
            Debug.Log("BESTIA fallos: " + string.Join("; ", bad)); Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Mutations_ShowAndWork()
        {
            yield return Stand(); var hero = PlayerController.Current; var ids = new[] { "SapoVenenoso", "LoboColosal", "GuardianPetrificado", "MinotauroAcorazado", "DevoradorOseo", "Engendro", "BestiaObsidiana", "Abominable" };
            for (int i = 0; i < 8; i++) { var e = Make(ids[i], Field + new Vector2(-6f + i % 4 * 4f, i < 4 ? 2.4f : -1.4f)); int hp = e.maxHP; var m = Mutation.Make(e, (Mutation.Kind)i); Assert.Greater(e.maxHP, hp); StringAssert.EndsWith(Mutation.Names[i], e.displayName); Assert.IsNull(e.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(x => x.name == "Worn"), ids[i] + ": nothing stuck on the body"); e.enabled = false; }
            yield return new WaitForSeconds(0.8f); yield return WorldScreenshots.Shot("bestia_mutaciones"); Clear(); yield return null;
            var v = Make("SapoVenenoso", Field + Vector2.right * 2); Mutation.Make(v, Mutation.Kind.Corrupto); yield return null; v.health.Damage(new DamageInfo { amount = 999999, source = Team.Player, sure = true }); yield return new WaitForSeconds(0.3f); Assert.IsNotNull(Object.FindAnyObjectByType<GroundPool>(), "a corrupt one leaves a pool");
            var champ = Make("LoboColosal", Field + Vector2.up * 3, EnemyRank.Champion); yield return null; Assert.IsNotNull(champ.GetComponent<Mutation>(), "champions are mutants");
            var elite = Make("OrcoMasacrador", Field + Vector2.up * 3 + Vector2.left * 3, EnemyRank.Elite); yield return null; Assert.IsNull(elite.transform.Find("Worn"), "no crown of spikes");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Behaviours_Work()
        {
            var a = Make("LoboSarnoso", Field + new Vector2(4, 0)); var b = Make("LoboSarnoso", Field + new Vector2(11, 0)); yield return null; yield return null; Assert.IsNotNull(a.GetComponent<BeastMind>());
            a.health.Damage(new DamageInfo { amount = Mathf.CeilToInt(a.health.hp * 0.8f), source = Team.Player, sure = true }); yield return null; Assert.IsTrue(b.Engaged, "the pack answers the call"); Clear(); yield return null;
            var m = Make("OsoGuerra", Field + new Vector2(3, 0)); yield return null; m.Alert(); yield return new WaitForSeconds(0.5f); WorldTests.Teleport(PlayerController.Current, Field + new Vector2(-14, 0)); yield return new WaitForSeconds(1.5f); Assert.IsFalse(m.Engaged, "it does not leave its land");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Photos_ByTier()
        {
            for (int t = 1; t <= 6; t++)
            {
                var l = BeastDB.All.Where(r => r.tier == t).ToList();
                for (int p = 0; p * 8 < l.Count; p++)
                {
                    yield return Stand();
                    int i = 0; foreach (var r in l.Skip(p * 8).Take(8)) { var e = Make(r.id, Field + new Vector2(-6.6f + i % 4 * 4.4f, i < 4 ? 1.8f : -2.6f)); e.enabled = false; foreach (var s in e.GetComponentsInChildren<SpriteRenderer>()) s.enabled = true; i++; }
                    yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot($"bestia_{t}_{p}"); Clear(); yield return null;
                }
            }
        }
    }
}
