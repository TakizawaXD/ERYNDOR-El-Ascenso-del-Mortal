using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The Mago's grimoire and the Samurai's bow (2026-12-27).</summary>
    public class SpellTests
    {
        VirtualInput _in; static PlayerController Hero => PlayerController.Current; static PlayerAbilities Magic => PlayerAbilities.Current; static PlayerState St => GameManager.State;

        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_spells"; SaveSystem.Delete(); SpawnDirector.Enabled = false; GameInput.Source = _in = new VirtualInput(); Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        IEnumerator Start(string cls, int level)
        {
            var st = PlayerState.NewCharacter(cls); WorldTests.Deterministic(st); st.level = level; GameManager.State = st; yield return WorldTests.LoadWorld();
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) e.enabled = false; Hero.health.SetInvulnerable(false); _in.move = Vector2.right; yield return null; yield return null; _in.move = Vector2.zero; yield return null;
        }

        static EnemyController Dummy(int n, Vector2 off)
        {
            var e = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.InstanceID).Where(x => x.kind == EnemyKind.Orc && !x.isBoss).Skip(n).First();
            WorldTests.WakeFrozen(e); if (!EnemyController.Active.Contains(e)) EnemyController.Active.Add(e); e.health.Init(9999); e.maxHP = 9999; WorldTests.Teleport(e, (Vector2)Hero.transform.position + off); return e;
        }
        IEnumerator Tap(string key) { _in.Press(key); yield return null; yield return null; yield return null; }

        [Test] public void Icons_AndUnlocks()
        {
            Assert.AreEqual(4, Spellbook.All.Count(s => s.boon)); Assert.AreEqual(6, Spellbook.All.Count(s => !s.boon)); Assert.AreEqual(10, Spellbook.All.Select(s => SkillArt.Motif(s.skill)).Distinct().Count(), "a picture each");
            foreach (var s in Spellbook.All) Assert.IsNotNull(SkillIcons.For(s.skill), s.key);
            var st = PlayerState.NewCharacter("mage"); st.level = 1; Assert.IsTrue(Spellbook.All.Any(s => s.boon && Spellbook.Known(st, s)), "a blessing from the start"); var first = Spellbook.Current(st).key; int n = 0; do n++; while (Spellbook.Turn(st, 1).key != first); Assert.AreEqual(Spellbook.All.Count(s => s.level <= 1), n);
            Assert.IsFalse(Spellbook.Known(PlayerState.NewCharacter("knight"), Spellbook.All[0]));
        }

        [UnityTest, Timeout(300000)] public IEnumerator EverySpell_Strikes()
        {
            yield return Start("mage", 20); Vector2 home = Hero.transform.position; var a = Dummy(0, Vector2.right * 2f); var b = Dummy(1, new Vector2(2.9f, 0.5f)); yield return new WaitForFixedUpdate(); string bad = "";
            foreach (var d in Spellbook.All.Where(s => !s.boon))
            {
                WorldTests.Teleport(Hero, home); WorldTests.Teleport(a, home + Vector2.right * 2f); WorldTests.Teleport(b, home + new Vector2(2.9f, 0.5f)); a.health.Init(9999); b.health.Init(9999); St.Mana = St.MaxMana; St.spell = d.key; Hero.Face(Vector2.right); yield return new WaitForFixedUpdate();
                int mana = St.Mana; yield return Tap("Special"); if (Magic.LastSpell != d.key) bad += d.key + " no sale; "; if (St.Mana >= mana) bad += d.key + " gratis; ";
                yield return new WaitForSeconds(d.key == "vortice" ? 1.1f : 0.4f); yield return WorldScreenshots.Shot("hechizo_" + d.key);
                float t0 = Time.time; while (a.health.hp == 9999 && Time.time - t0 < 2.5f) yield return null; if (a.health.hp == 9999) bad += d.key + " no hiere; "; yield return new WaitForSeconds(0.8f);
                if (d.key == "rayo" && b.health.hp == 9999) bad += "rayo no salta; ";
            }
            Assert.AreEqual("", bad);
        }

        [UnityTest, Timeout(300000)] public IEnumerator Boons_HelpTheMage_SideBySide()
        {
            yield return Start("mage", 20); float dmg = PlayerAbilities.DamageMul; int armor = PlayerAbilities.ArmorBonus;
            foreach (var d in Spellbook.All.Where(s => s.boon)) { St.Mana = St.MaxMana; St.spell = d.key; yield return Tap("Special"); yield return new WaitForSeconds(0.7f); Assert.IsTrue(PlayerAbilities.Boon(d.key), d.key); }
            Assert.AreEqual(4, Hero.GetComponentsInChildren<SpellMote>().Length, "a light each"); Assert.Greater(PlayerAbilities.DamageMul, dmg * 1.3f); Assert.Greater(PlayerAbilities.ArmorBonus, armor); Assert.Greater(PlayerAbilities.SpeedMul, 1.2f); yield return WorldScreenshots.Shot("hechizo_mejoras");
            var foe = Dummy(0, Vector2.right); yield return new WaitForFixedUpdate(); int hp = Hero.health.hp; void Blow() => Hero.health.Damage(new DamageInfo { amount = 2, direction = Vector2.left, source = Team.Enemy, attacker = foe.transform });
            Blow(); Assert.AreEqual(hp, Hero.health.hp, "the barrier"); int n = 0; while (Hero.health.hp == hp && n++ < 12) { yield return new WaitForSeconds(0.7f); Blow(); }
            Assert.Less(Hero.health.hp, hp, "it breaks"); for (int i = 0; i < 4 && foe.health.hp == 9999; i++) { yield return new WaitForSeconds(0.8f); Blow(); }
            Assert.Less(foe.health.hp, 9999, $"chilled back; hit by {PlayerController.LastHitBy}, skin {PlayerAbilities.BoonLeft("piel"):0.0} s, hp {Hero.health.hp}/{hp}, foe {foe.health.team} {foe.health.IsDead}");
        }

        [UnityTest] public IEnumerator Holding_TurnsThePage()
        {
            yield return Start("mage", 20); string first = Spellbook.Current(St).key; int mana = St.Mana; _in.specialHeld = true; _in.Press("Special"); yield return new WaitForSeconds(0.45f); _in.specialHeld = false; yield return null; yield return null;
            Assert.AreEqual(Spellbook.All[1].key, Spellbook.Current(St).key, first); Assert.AreEqual("", Magic.LastSpell, "holding does not cast"); Assert.GreaterOrEqual(St.Mana, mana);
        }

        [UnityTest] public IEnumerator Samurai_DefendsWithHisBow()
        {
            yield return Start("samurai", 5); var foe = Dummy(0, Vector2.right * 2.2f); yield return new WaitForFixedUpdate(); int arrows = St.arrows; Assert.GreaterOrEqual(arrows, 20); yield return Tap("Special");
            yield return WorldTests.Until(() => Projectile.Live.Any(p => p.arrow), 2f, "the arrow"); var sr = Projectile.Live.First(p => p.arrow).GetComponentInChildren<SpriteRenderer>(); Assert.AreEqual("samurai_arrow", sr.sprite.texture.name); yield return WorldScreenshots.Shot("samurai_arco");
            yield return WorldTests.Until(() => foe.health.hp < 9999, 2f, "it lands"); yield return new WaitForSeconds(0.2f); yield return WorldTests.Until(() => !Hero.Attacking, 2f, "done"); int n = St.arrows; yield return Tap("Special"); yield return WorldTests.Until(() => St.arrows < n, 1f, "again at once, no clumsy wait"); 
            foreach (var dir in new[] { Vector2.down, Vector2.up, Vector2.right }) { yield return new WaitForSeconds(1f); Hero.Face(dir); yield return null; yield return null; yield return WorldScreenshots.Shot("samurai_" + (dir.x > 0 ? "lado" : dir.y > 0 ? "espalda" : "frente")); }
        }
    }
}
