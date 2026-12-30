using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The games of the mushroom forest and the crystal plains: there is one of each, on clear ground, and each does what it says (2026-12-29).</summary>
    public class BiomePlayTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Go(BiomePlay.Site s, Vector2 d) { foreach (var e in EnemyController.Active.ToArray()) if (e) Object.Destroy(e.gameObject); WorldTests.Teleport(Hero, s.at + d); yield return WorldTests.Until(() => s.root != null, 6f, s.kind); yield return new WaitForSeconds(0.8f); }
        static Vector2 Me => Hero.transform.position;

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryGame_Works()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built && BiomePlay.All.Count > 0, 180f, "load"); yield return new WaitForSeconds(0.5f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); var bad = new List<string>(); var wi = WorldInfo.Current;
            Debug.Log("BIOMAS " + string.Join(", ", BiomePlay.All.GroupBy(s => s.kind).Select(g => g.Key + " " + g.Count()))); foreach (var s in BiomePlay.All) if (!wi.Walkable(s.at) || Roads.Paved(s.at)) bad.Add($"{s.kind} mal puesto en {s.at}");
            BiomePlay.Site One(string k) { var s = BiomePlay.All.FirstOrDefault(x => x.kind == k); if (s == null) bad.Add("no hay " + k); return s; }
            const float noon = 12 * 60; S.clock = noon;

            var st = One("salto"); if (st != null)
            {
                yield return Go(st, new Vector2(-1.5f, -5f)); yield return WorldScreenshots.Shot("bioma_salto"); var pads = st.root.GetComponentsInChildren<BouncePad>().OrderBy(p => p.transform.position.y).ToList(); WorldTests.Teleport(Hero, pads[0].transform.position); yield return new WaitForSeconds(0.35f); yield return WorldScreenshots.Shot("bioma_salto_aire"); yield return new WaitForSeconds(1f);
                Vector2 c = st.at + Vector2.up * 0.8f; if ((Me - c).magnitude > 2.8f) bad.Add("el trampolín no mete dentro del cerco " + (Me - c)); if (!Hero.GetComponent<Rigidbody2D>().simulated) bad.Add("el héroe se queda sin cuerpo"); yield return WorldScreenshots.Shot("bioma_salto_dentro"); st.root.GetComponentsInChildren<Spot>().First(x => x.name == "Cofre").use(); if (!st.Done) bad.Add("salto no se completa");
                WorldTests.Teleport(Hero, pads[1].transform.position); yield return new WaitForSeconds(1.5f); if ((Me - c).magnitude < 3.4f) bad.Add("no se puede salir del cerco " + (Me - c));
            }
            var cr = BiomePlay.All.FirstOrDefault(x => x.kind == "cruce"); if (cr != null) { yield return Go(cr, Vector2.zero); yield return new WaitForSeconds(1f); if ((Me - cr.to).magnitude > 2.6f || !wi.Walkable(Me)) bad.Add($"el cruce no cruza {Me} {cr.to}"); yield return WorldScreenshots.Shot("bioma_cruce"); }
            var bo = One("bombas"); if (bo != null)
            {
                yield return Go(bo, new Vector2(0, -4.2f)); yield return WorldScreenshots.Shot("bioma_bombas"); var foe = Castle.SpawnEnemy("GoblinAxe", bo.at + new Vector2(0.5f, 0.8f)); yield return null; int hp = foe.health.hp; bo.root.GetComponentInChildren<Breakable>().Break(); yield return new WaitForSeconds(0.9f); yield return WorldScreenshots.Shot("bioma_bombas_nube"); yield return new WaitForSeconds(2.2f);
                if (foe != null && !foe.health.IsDead && !Poison.IsPoisoned(foe.health) && foe.health.hp >= hp && !foe.Stunned) bad.Add("la nube no hace nada al enemigo"); if (bo.root.GetComponentsInChildren<BurstShroom>().Any(b => b.Up)) bad.Add("las setas no revientan en cadena"); if (!bo.Done) bad.Add("bombas no se completa"); if (foe) Object.Destroy(foe.gameObject);
            }
            var cl = One("claro"); if (cl != null)
            {
                yield return Go(cl, new Vector2(0, -4.6f)); var gate = cl.root.GetComponentInChildren<NightGate>(); if (gate.Open) bad.Add("las raíces abiertas de día"); yield return WorldScreenshots.Shot("bioma_claro_dia"); S.clock = 23 * 60; yield return new WaitForSeconds(2f);
                if (!gate.Open) bad.Add("las raíces no abren de noche"); yield return WorldScreenshots.Shot("bioma_claro_noche"); WorldTests.Teleport(Hero, cl.at + Vector2.up); yield return new WaitForSeconds(5f); yield return WorldScreenshots.Shot("bioma_claro_dentro"); cl.root.GetComponentsInChildren<Spot>().First(x => x.name == "Cofre").use(); if (!cl.Done) bad.Add("claro no se completa"); S.clock = noon;
            }
            var lu = One("luz"); if (lu != null)
            {
                yield return Go(lu, new Vector2(1.2f, -4.2f)); var pz = lu.root.GetComponent<LightPuzzle>(); if (pz.Solved) bad.Add("la luz ya viene resuelta"); yield return WorldScreenshots.Shot("bioma_luz"); pz.Solve(); if (!pz.Solved) bad.Add("la luz no tiene solución"); yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot("bioma_luz_hecha"); lu.root.GetComponentsInChildren<Spot>().First(x => x.name == "Cofre").use(); if (!lu.Done) bad.Add("luz no se completa");
            }
            var es = One("espejos"); if (es != null)
            {
                yield return Go(es, Vector2.zero); yield return WorldScreenshots.Shot("bioma_espejos"); var ms = es.root.GetComponentsInChildren<MirrorCrystal>(); var arrow = GameAssets.I.arrowPrefab; foreach (var e in EnemyController.Active.ToArray()) if (e && !e.isBoss && Vector2.Distance(e.transform.position, es.at) < 16f) Object.Destroy(e.gameObject);      /* with a foe near, a mirror sends the shot at it: that is its use */ void Fire(MirrorCrystal m) => Projectile.Fire(arrow, Me + Vector2.up * 0.5f, (Vector2)m.transform.position + Vector2.up * 0.7f - Me - Vector2.up * 0.5f, 11f, 1, Team.Player, Hero.transform);
                Fire(ms[0]); yield return new WaitForSeconds(0.55f); yield return WorldScreenshots.Shot("bioma_espejos_tiro"); yield return new WaitForSeconds(1.6f); int lit = ms.Count(m => m.Lit); if (lit < 2) bad.Add("la flecha no rebota: " + lit); for (int k = 0; k < 4 && !es.Done; k++) { var dark = ms.FirstOrDefault(m => !m.Lit); if (dark == null) break; Fire(dark); yield return new WaitForSeconds(0.9f); } if (!es.Done) bad.Add("espejos no se completa");
                var shot = Projectile.Fire(arrow, ms[0].transform.position + new Vector3(-2.5f, 0.7f), Vector2.right, 9f, 2, Team.Enemy, null); yield return new WaitForSeconds(0.35f); if (shot != null && shot.team != Team.Player) bad.Add("el tiro enemigo no se vuelve tuyo");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>The crystal creatures: complete, seen beside the hero, striking and dying.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator CrystalFolk_LiveStrikeAndDie()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built && BiomePlay.All.Count > 0, 180f, "load"); yield return new WaitForSeconds(0.5f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); S.clock = 12 * 60; var bad = new List<string>(); var es = BiomePlay.All.First(x => x.kind == "espejos"); WorldTests.Teleport(Hero, es.at); yield return new WaitForSeconds(2f);
            foreach (var k in SpawnDirector.Table['&'].day.Concat(SpawnDirector.Table['&'].night)) if (GameAssets.I.EnemyPrefab(k) == null) bad.Add(k + " sin prefab");
            var made = new List<EnemyController>(); int n = 0;
            foreach (var (type, name, c) in CaveForms.Crystal)
            {
                string id = type + CaveForms.CrisTail; var g = GameAssets.I.EnemyPrefab(id); if (g == null) { bad.Add(id + " sin prefab"); continue; }
                if (!EnemySkill.Has(id) || EnemySkill.CountOf(id) < 2) bad.Add(id + " sin habilidades"); if (CaveForms.Base(id) != type) bad.Add(id + " base"); if (!CraftDB.Drops(id, g.GetComponent<EnemyController>().kind).Any(d => d.id == "cristal")) bad.Add(id + " sin cristal");
                var from = GameAssets.I.EnemyPrefab(type).GetComponent<EnemyController>(); if (g.GetComponent<EnemyController>().damage > from.damage) bad.Add(id + " pega más");
                var e = Object.Instantiate(g, es.at + new Vector2(-3.6f + (n % 4) * 2.4f, n < 4 ? 1.6f : -1.8f), Quaternion.identity).GetComponent<EnemyController>(); n++; e.Setup(EnemyRank.Normal, 1, false); e.enabled = false; made.Add(e);
            }
            yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot("bioma_cristalinos"); foreach (var e in made) { e.enabled = true; e.Alert(); } yield return new WaitForSeconds(3f); yield return WorldScreenshots.Shot("bioma_cristalinos_lucha"); yield return new WaitForSeconds(2f);
            for (int k = 0; k < 24 && made.Any(e => e != null && !e.health.IsDead); k++) { foreach (var e in made) if (e != null) e.health.Damage(new DamageInfo { amount = 99999, sure = true, source = Team.Player, attacker = Hero.transform }); yield return new WaitForSeconds(0.5f); }      // bones rise once, a hidden slime must come out
            yield return new WaitForSeconds(2.5f); foreach (var e in made) if (e != null && !e.health.IsDead) bad.Add(e.typeId + " no muere");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
