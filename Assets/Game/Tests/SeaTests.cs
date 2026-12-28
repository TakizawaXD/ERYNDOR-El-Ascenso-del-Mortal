using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The long crossings to the capitals (2026-12-28): harbours one can reach, courses over water, the deck, and what comes out of the sea.</summary>
    public class SeaTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State; static SeaVoyage V => SeaVoyage.I;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_sea"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; SeaLife.Force = 0.2f; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; SeaLife.Force = -1f; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth() { SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(11); yield return new WaitForSeconds(1.5f); }
        static IEnumerator Shot(string n) => WorldScreenshots.Shot("mar_" + n);

        [UnityTest, Timeout(300000)] public IEnumerator Ports_AndCourses_AreGood()
        {
            yield return Earth(); var bad = new List<string>(); var wi = WorldInfo.Current; Assert.AreEqual(7, SeaPorts.All.Count); char At(Vector2 p) => wi.Cell(Mathf.FloorToInt(p.x), wi.height - 1 - Mathf.FloorToInt(p.y));
            foreach (var p in SeaPorts.All)
            {
                if (!wi.Walkable(p.at)) bad.Add(p.id + " desembarca en mal sitio " + p.at + " " + At(p.at)); foreach (var q in SeaPorts.All) { if (q == p) continue; var w = SeaPorts.Way(p, q); if (w == null) { bad.Add(p.id + ">" + q.id + " sin rumbo"); continue; } if (Vector2.Distance(w[0], p.Berth) > 0.1f || Vector2.Distance(w[w.Count - 1], q.Berth) > 0.1f) bad.Add("extremos " + p.id + q.id); int dry = w.Count(x => At(x) != 'O'); if (dry > 0) Debug.Log($"[Mar] {p.id}>{q.id} roza {w.First(x => At(x) != 'O')} '{(int)At(w.First(x => At(x) != 'O'))}'"); if (dry > 1) bad.Add($"{p.id}>{q.id}: {dry} puntos en tierra, " + w.First(x => At(x) != 'O')); if (SeaVoyage.Seconds(SeaPorts.Length(w)) < 70f) bad.Add("corta " + p.id + q.id); }
                WorldTests.Teleport(Hero, p.at); yield return new WaitForSeconds(1.2f); foreach (var c in Physics2D.OverlapCircleAll(p.at + Vector2.up * 0.15f, 0.2f)) if (!c.isTrigger && c.GetComponentInParent<Actor>() == null) bad.Add(p.id + " tapado por " + c.name); yield return Shot("puerto_" + p.id);
            }
            Assert.IsEmpty(bad, string.Join("; ", bad.Take(12)));
        }

        [UnityTest, Timeout(400000)] public IEnumerator Voyage_FightsAndArrives()
        {
            yield return Earth(); var a = SeaPorts.Get("puerto"); var b = SeaPorts.Get("noxheim"); WorldTests.Teleport(Hero, a.at); yield return new WaitForSeconds(1f); SeaPorts.Menu(a, null); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("capitan"); WorldUI.CloseAll(); int coins = S.coins; SeaVoyage.Begin(a, b, null); Assert.IsTrue(SeaVoyage.On); var input = (VirtualInput)GameInput.Source; yield return new WaitForSeconds(4f); yield return Shot("rumbo");
            float x = V.HeroAt.x; input.move = Vector2.right; yield return new WaitForSeconds(0.5f); input.move = Vector2.zero; Assert.Greater(Mathf.Abs(V.HeroAt.x - x), 0.5f, "se anda por cubierta"); input.move = Vector2.down; yield return new WaitForSeconds(1f); input.move = Vector2.zero; Assert.GreaterOrEqual(V.HeroAt.y, SeaVoyage.Y0 - 0.1f, "no se cae al agua");
            foreach (var k in new[] { "medusa", "tiburon", "ahogado", "serpiente", "kraken" })
            {
                Hero.transform.position = V.transform.position + new Vector3(V.Mirror ? -1.6f : 1.6f, 3.5f, 0); V.Spawn(k, 3); float hp = Hero.health.hp; yield return new WaitForSeconds(k == "kraken" ? 4.5f : 2.2f); yield return Shot(k + "_1"); yield return new WaitForSeconds(1.2f); yield return Shot(k + "_2"); if (k != "tiburon") Assert.IsNotEmpty(V.Foes, k); yield return new WaitForSeconds(4f); yield return Shot(k + "_3"); Debug.Log($"[Mar] {k}: {V.Foes.Count} vivos, vida {string.Join(",", V.Foes.Select(f => f.health.maxHP))}, daño al héroe {hp - Hero.health.hp}, casco {V.Hull}");
                Assert.Less(Hero.health.hp, hp, k + " no hace daño a quien se queda quieto"); Hero.health.Init(9999, 9999);
                // the hero's own sword reaches them
                var f0 = V.Foes.First(f => f.kind != "kraken" || k != "kraken" || V.Foes.Count == 1); int was = f0.health.hp; Vector2 near = SeaVoyage.Inside((Vector2)(f0.GetComponent<Collider2D>().bounds.center - V.transform.position) - Vector2.right * 0.7f); Hero.transform.position = V.transform.position + (Vector3)near; Hero.Face(Vector2.right); yield return null; for (int i = 0; i < 14 && f0 && f0.health.hp >= was; i++) { if (f0) Hero.Face(((Vector2)f0.GetComponent<Collider2D>().bounds.center - (Vector2)Hero.transform.position).normalized); input.Press("Attack"); yield return new WaitForSeconds(0.45f); } Debug.Log($"[Mar] espada contra {k}: " + (f0 ? was - f0.health.hp : was)); Assert.IsTrue(!f0 || f0.health.hp < was, "la espada no alcanza a " + k);
                // the deck guns, with E, on every kind
                { int shots = SeaGun.Hits; var gun = Object.FindObjectsByType<SeaGun>(FindObjectsSortMode.None).OrderBy(g => Vector2.Distance(g.transform.position, Hero.transform.position)).First(); yield return new WaitForSeconds(SeaGun.Load); if (V.Foes.Count > 0) { for (int i = 0; i < 12 && SeaGun.Hits == shots && V.Foes.Count > 0; i++) { Hero.transform.position = gun.transform.position + Vector3.up * 0.15f; Hero.Face(Vector2.down); yield return null; input.Press("Interact"); yield return new WaitForSeconds(0.25f); if (i == 0) yield return Shot(k + "_canon"); yield return new WaitForSeconds(0.25f); } Assert.Greater(SeaGun.Hits, shots, "el cañón no dispara a " + k); } }
                for (int r = 0; r < 60 && V.Fighting; r++) { foreach (var f in V.Foes.ToArray()) if (f && !f.health.IsDead) f.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, sure = true, direction = Vector2.up }); yield return new WaitForSeconds(0.2f); } Assert.IsFalse(V.Fighting, k + " no termina"); Hero.health.Init(9999, 9999);
            }
            Assert.Greater(S.coins, coins); V.JumpTo(0.985f); yield return WorldTests.Until(() => !SeaVoyage.On, 40f, "no llega"); yield return new WaitForSeconds(1f); Assert.Less(Vector2.Distance(Hero.transform.position, b.at), 1.2f); Assert.AreEqual(0, (int)Hero.GetComponent<Rigidbody2D>().excludeLayers); yield return Shot("llegada");
            SeaVoyage.Begin(b, a, null); yield return new WaitForSeconds(1f); S.coins = 100; V.Gnaw(200f); yield return WorldTests.Until(() => !SeaVoyage.On, 20f, "naufragio"); yield return new WaitForSeconds(0.8f); Assert.Less(Vector2.Distance(Hero.transform.position, b.at), 1.2f, "vuelve a la orilla de la que salió"); Assert.AreEqual(90, S.coins);
        }
    
        /// <summary>Aboard the shield and the roll work as on land.</summary>
        [UnityTest, Timeout(300000)] public IEnumerator Deck_ShieldAndRollWork()
        {
            yield return Earth(); var input = (VirtualInput)GameInput.Source; SeaVoyage.Begin(SeaPorts.Get("puerto"), SeaPorts.Get("noxheim"), null); yield return new WaitForSeconds(1.5f); float x = V.HeroAt.x; input.move = Vector2.right; yield return null; input.Press("Roll"); yield return null; yield return null; Assert.IsTrue(Hero.health.Invulnerable, "rodando no le tocan"); yield return new WaitForSeconds(0.6f); input.move = Vector2.zero; Assert.Greater(Mathf.Abs(V.HeroAt.x - x), 1f, "la voltereta avanza en cubierta");
            yield return new WaitForSeconds(0.8f); DamageInfo Blow() => new DamageInfo { amount = 60, source = Team.Enemy, direction = Vector2.left, attacker = V.Deck, knockback = 2f }; float hp = Hero.health.hp; Hero.Face(Vector2.right); Hero.health.Damage(Blow()); float bare = hp - Hero.health.hp; yield return new WaitForSeconds(1.6f); V.Deck.localPosition = Vector3.right * 6f; Hero.Face(Vector2.right); input.block = true; yield return new WaitForSeconds(0.7f); hp = Hero.health.hp; Hero.health.Damage(Blow()); float shielded = hp - Hero.health.hp; input.block = false; V.Deck.localPosition = Vector3.zero; Debug.Log($"[Mar] sin escudo {bare}, con escudo {shielded}"); Assert.Less(shielded, bare, "el escudo protege a bordo");
        }
    }
}
