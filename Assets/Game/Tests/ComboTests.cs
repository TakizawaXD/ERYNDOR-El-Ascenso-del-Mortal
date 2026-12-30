using System.Collections.Generic;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The nine button combos (2026-12-27): their drawings, their keys, what each one does, and looting a body with E.</summary>
    public class ComboTests
    {
        VirtualInput _in;
        static PlayerController Hero => PlayerController.Current;

        [UnitySetUp] public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = _in = new VirtualInput(); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null;
        }

        IEnumerator Start(string cls, string weapon = null)
        {
            var st = PlayerState.NewCharacter(cls); WorldTests.Deterministic(st); if (weapon != null) st.weapon = weapon; GameManager.State = st;
            yield return WorldTests.LoadWorld(); foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) e.enabled = false;
            Hero.health.SetInvulnerable(false); _in.move = Vector2.right; yield return null; yield return null; _in.move = Vector2.zero; yield return null;
        }

        static EnemyController Dummy(Vector2 off, EnemyKind kind = EnemyKind.Orc)
        {
            var e = UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None).First(x => x.kind == kind && !x.isBoss && Vector2.Distance(x.transform.position, Hero.transform.position) > 3f);
            WorldTests.WakeFrozen(e); if (!EnemyController.Active.Contains(e)) EnemyController.Active.Add(e); e.health.Init(9999); e.maxHP = 9999; WorldTests.Teleport(e, (Vector2)Hero.transform.position + off); return e;
        }

        IEnumerator Tap(string key) { _in.Press(key); yield return null; yield return null; }

        /// <summary>Presses the keys as a person would: each one while the blow before it is still under way.</summary>
        string _trace = ""; IEnumerator Keys(string seq)
        {
            _trace = "";
            foreach (char k in seq)
            {
                _trace += $"\n{k} {Time.time:0.00}  {Hero.ComboState}"; if (k == 'R') { yield return Tap("Roll"); yield return new WaitForSeconds(0.2f); continue; }
                string move = Hero.LastMove; int step = Hero.ComboStep; yield return Tap(k == 'J' ? "Attack" : "Heavy");
                float t0 = Time.time; yield return WorldTests.Until(() => Hero.Pose != null && Hero.Pose.Playing || Time.time - t0 > 1.4f || (Hero.Attacking && Time.time - t0 > 0.1f && (Hero.LastMove != move || Hero.ComboStep != step)), 3f, "key " + k); yield return new WaitForSeconds(0.1f);
            }
        }

        [UnityTest] public IEnumerator Drawings_ExistForEveryHeroAndWeapon()
        {
            foreach (var k in KnightClass.All)
                foreach (var w in ItemDB.All.Where(i => i.slot == ItemSlot.Weapon && k.CanUse(i)))
                    foreach (var c in ComboDB.All) foreach (var d in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                    {
                        var f = ComboArt.Frames(k.Skin, WeaponTypes.SetFor(w), c, d, 1f, out bool flip); Assert.IsNotNull(f, k.id + " " + w.id + " " + c.id);
                        Assert.AreEqual(c.frames, f.Length); Assert.IsTrue(f.All(s => s != null)); if (d == Vector2.left) Assert.IsTrue(flip);
                    }
            foreach (var c in ComboDB.All) { var go = ComboArt.Effect(c, Vector2.zero, Vector2.right); Assert.IsNotNull(go, c.id); UnityEngine.Object.Destroy(go); }
            yield return null;
        }

        static readonly (string keys, string id)[] Sequences = { ("JJJJ", "cadena"), ("JK", "rompeguardias"), ("JJK", "torbellino"), ("JJJK", "ejecucion"), ("KK", "terremoto"), ("RJ", "embestida"), ("RK", "verdugo"), ("JJRJJ", "danza") };

        IEnumerator AllSequences(string cls, string weapon)
        {
            yield return Start(cls, weapon); Vector2 home = Hero.transform.position; var foe = Dummy(Vector2.right * 0.9f); string bad = ""; int struck = 0; Hero.health.Damaged += _ => struck++; var again = new HashSet<string>(); var left = new List<(string keys, string id)>(Sequences);
            for (int q = 0; q < left.Count; q++)
            {
                yield return new WaitForSeconds(1.3f); WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + Vector2.right * 0.95f); Hero.RestoreStamina(); GameManager.State.Mana = GameManager.State.MaxMana; GameManager.State.arrows = 30;
                _in.move = Vector2.right; yield return null; yield return null; _in.move = Vector2.zero; yield return new WaitForFixedUpdate();
                var (keys, id) = left[q]; int blows = struck; float busy = Time.time; string was = Hero.Locked ? $" (ocupado, vida {Hero.health.hp}, {Hero.ComboState})" : ""; yield return WorldTests.Until(() => !Hero.Locked && !Hero.Attacking, 5f, keys + ": free"); if (was != "") Debug.Log($"[Combo] {keys} esperó {Time.time - busy:0.00} s{was}"); int done = Hero.CombosDone, hp = foe.health.hp; yield return Keys(keys);
                if (id == "embestida" || id == "verdugo" || id == "danza") WorldTests.Teleport(foe, Hero.transform.position + (Vector3)Hero.facing * 0.9f);
                float t0 = Time.time; while (Hero.CombosDone == done && Time.time - t0 < 1.5f) { if (Time.frameCount % 4 == 0) _trace += $"\n  {Time.time:0.00}  {Hero.ComboState}"; yield return null; } if (Hero.CombosDone == done || Hero.LastCombo != id) Debug.Log("[Combo] " + keys + _trace); yield return new WaitForSeconds(0.5f);
                if ((Hero.CombosDone == done || Hero.LastCombo != id) && struck > blows && again.Add(keys)) { Debug.Log($"[Combo] {keys}: {struck - blows} golpes recibidos lo cortaron; otra vez"); left.Add((keys, id)); continue; }   // being hit breaks a combo: that is the game, not a lost key
                if (Hero.CombosDone == done || Hero.LastCombo != id) bad += $"{keys}: '{(Hero.CombosDone == done ? "nada" : Hero.LastCombo)}' en vez de {id}; "; else if (foe.health.hp >= hp) bad += $"{keys}: {id} no hizo daño; ";
            }
            Assert.AreEqual("", bad, cls + " " + weapon);
        }

        [UnityTest] public IEnumerator Keys_Sword() => AllSequences("knight", "sword_long");
        [UnityTest] public IEnumerator Keys_HeavyHero() => AllSequences("dark", null);
        [UnityTest] public IEnumerator Keys_Dagger() => AllSequences("samurai", "dagger");
        [UnityTest] public IEnumerator Keys_Mage() => AllSequences("mage", null);
        [UnityTest] public IEnumerator Keys_Ranger() => AllSequences("ranger", null);

        [UnityTest] public IEnumerator Punish_AfterAParry()
        {
            yield return Start("royal"); var foe = Dummy(Vector2.right * 0.9f); foe.Stun(3f); yield return new WaitForFixedUpdate();
            yield return Tap("Attack"); yield return new WaitForSeconds(0.15f); Assert.AreEqual("CriticalAttack", Hero.LastMove); yield return Tap("Heavy");
            yield return WorldTests.Until(() => Hero.LastCombo == "castigo", 2f, "castigo"); int hp = foe.health.hp; yield return new WaitForSeconds(0.4f); Assert.Less(foe.health.hp, 9999); Assert.LessOrEqual(foe.health.hp, hp);
        }

        [UnityTest] public IEnumerator APauseKeepsTheChain_AndALongOneLosesIt()
        {
            yield return Start("knight"); yield return Tap("Attack"); yield return WorldTests.Until(() => !Hero.Attacking, 2f, "first blow"); yield return new WaitForSeconds(0.2f);
            yield return Tap("Attack"); Assert.AreEqual(1, Hero.ComboStep, "goes on"); yield return WorldTests.Until(() => !Hero.Attacking, 2f, "second blow"); yield return new WaitForSeconds(0.7f);
            yield return Tap("Attack"); Assert.AreEqual(0, Hero.ComboStep, "starts again");
        }

        [UnityTest] public IEnumerator Whirl_HitsBehind_Execution_HitsOne()
        {
            yield return Start("knight"); Hero.health.SetInvulnerable(true); var a = Dummy(Vector2.right * 0.9f); var b = Dummy(Vector2.left * 0.95f); yield return new WaitForFixedUpdate();
            yield return Keys("JJK"); yield return WorldTests.Until(() => Hero.LastCombo == "torbellino", 2f, "torbellino"); yield return new WaitForSeconds(0.45f); Assert.Less(b.health.hp, 9999, "the one behind");
            yield return new WaitForSeconds(0.8f); Hero.RestoreStamina(); WorldTests.Teleport(a, (Vector2)Hero.transform.position + Vector2.right * 0.8f); WorldTests.Teleport(b, (Vector2)Hero.transform.position + new Vector2(1.2f, 0.25f)); yield return new WaitForFixedUpdate();
            string who = ""; System.Action<DamageInfo> tell(string n) => i => who += $"\n{n} {Time.time:0.00} {i.amount} {Hero.ComboState} " + string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Skip(2).Take(5).Select(x => x.GetMethod().DeclaringType?.Name + "." + x.GetMethod().Name)); a.health.Damaged += tell("a"); b.health.Damaged += tell("b");
            yield return Keys("JJJ"); int ha = 0, hb = 0; yield return Tap("Heavy"); yield return WorldTests.Until(() => Hero.Pose.Playing && Hero.Pose.Combo.id == "ejecucion", 2f, "ejecucion"); ha = a.health.hp; hb = b.health.hp;
            yield return WorldTests.Until(() => Hero.LastCombo == "ejecucion", 2f, "blow"); yield return new WaitForSeconds(0.3f); Assert.IsTrue((a.health.hp < ha) != (b.health.hp < hb), $"exactly one: {ha - a.health.hp} a {(Vector2)(a.transform.position - Hero.transform.position)}, {hb - b.health.hp} a {(Vector2)(b.transform.position - Hero.transform.position)}, mira {Hero.facing}{who}"); int d = ha - a.health.hp + hb - b.health.hp; Assert.AreEqual(Mathf.RoundToInt(GameManager.State.SwordDamage * 2.6f), d, 1);
        }

        [UnityTest] public IEnumerator BeingHurt_EndsTheCombo_AndTheFigureComesBack()
        {
            yield return Start("royal"); _in.move = Vector2.left; yield return null; yield return null; _in.move = Vector2.zero; yield return Keys("JK");
            yield return WorldTests.Until(() => Hero.Pose != null && Hero.Pose.Playing, 2f, "pose"); yield return null; Assert.IsTrue(Hero.BodyRenderer.flipX, "mirrored to the left");
            Hero.health.Damage(new DamageInfo { amount = 1, source = Team.Enemy, sure = true, direction = Vector2.right }); yield return null; yield return null;
            Assert.IsFalse(Hero.Pose.Playing); Assert.IsFalse(Hero.BodyRenderer.flipX); yield return new WaitForSeconds(1f); Assert.IsFalse(Hero.Attacking); Assert.IsFalse(Hero.Locked);
            string s = Hero.BodyRenderer.sprite.texture.name; Assert.IsFalse(s.StartsWith("combos_"), s);
        }

        [UnityTest] public IEnumerator Corpse_IsLootedWithTheKey()
        {
            yield return Start("knight"); var orc = Dummy(Vector2.right * 0.9f); orc.health.Damage(new DamageInfo { sure = true, amount = 99999, source = Team.Player });
            Corpse body = null; yield return WorldTests.Until(() => (body = UnityEngine.Object.FindObjectsByType<Corpse>(FindObjectsSortMode.None).FirstOrDefault()) != null, 5f, "body");
            yield return new WaitForSeconds(0.2f); WorldTests.Teleport(Hero, (Vector2)body.transform.position + Vector2.left * 0.7f); yield return new WaitForFixedUpdate();
            Assert.AreSame(body, Interactable.Nearest((Vector2)body.transform.position, 1.1f), "E finds it"); yield return Tap("Interact"); Assert.IsTrue(WorldUI.LootOpen, "E opens the loot list");
        }

        [UnityTest] public IEnumerator Keys_Mercenary() => AllSequences("merc", null);

        /// <summary>The Mercenario has his own figure in every animation; the guards keep the soldier's.</summary>
        [UnityTest] public IEnumerator Mercenary_IsNoKnight()
        {
            var idle = GameAssets.I.ClassIdle("merc"); Assert.IsTrue(idle.Length > 0 && idle.All(s => s.texture.name == "skin_HeroMercenary"), "class select"); Assert.IsFalse(GameAssets.I.ClassIdle("royal")[0].texture.name.StartsWith("skin_"));
            var missing = GameAssets.I.ClassController("merc").animationClips.Where(c => c != null).Select(c => c.name).Distinct().Count(); Assert.Greater(missing, 20);
            yield return Start("merc"); yield return Shot("merc_quieto"); string bad = "";
            foreach (var key in new[] { "", "Attack", "Heavy", "Roll", "Parry", "Special" })
            {
                if (key != "") _in.Press(key); for (float t = 0; t < 0.9f; t += Time.deltaTime) { yield return null; string n = Hero.BodyRenderer.sprite.texture.name; if (n != "skin_HeroMercenary" && !n.StartsWith("combos_")) bad = key + ": " + n; }
            }
            Assert.AreEqual("", bad); foreach (var g in HeroLook.For("HeroMercenary")) Assert.Greater(g.colors.Length, 0);
        }

        /// <summary>The two long combos of every class, with the keys of their parts one after another.</summary>
        IEnumerator LongOnes(string cls)
        {
            yield return Start(cls); Vector2 home = Hero.transform.position; var foe = Dummy(Vector2.right * 0.9f); string bad = ""; int struck = 0; Hero.health.Damaged += _ => struck++; Hero.health.SetInvulnerable(true);      // a blow received breaks the chain, and here it is the keys that are tested
            foreach (var l in ComboDB.LongOf(cls))
            {
                yield return new WaitForSeconds(1.4f); WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + Vector2.right * 0.95f); Hero.RestoreStamina(); GameManager.State.Mana = GameManager.State.MaxMana; GameManager.State.arrows = 30;
                _in.move = Vector2.right; yield return null; yield return null; _in.move = Vector2.zero; yield return new WaitForFixedUpdate(); int longs = Hero.LongDone;
                foreach (var part in l.parts)
                {
                    int done = Hero.CombosDone; string keys = ComboDB.Get(part).keys.Replace("ESPACIO", "R").Replace(" · ", "");
                    if (part == "castigo") { foe.Stun(4f); yield return new WaitForFixedUpdate(); keys = "JK"; }        // the parry has already worked
                    yield return Keys(keys); WorldTests.Teleport(foe, Hero.transform.position + (Vector3)Hero.facing * 0.9f);
                    float t0 = Time.time; while (Hero.CombosDone == done && Time.time - t0 < 3.5f) { if (Time.frameCount % 8 == 0) _trace += $"\n  {Time.time:0.00}  {Hero.ComboState}"; yield return null; } if (Hero.LastCombo != part || Hero.CombosDone == done) Debug.Log($"[Largo] {cls} {l.name} {part} ({keys}) golpes={struck} hechos={Hero.CombosDone - done}{_trace}"); if (Hero.LastCombo != part) bad += $"{l.name}: '{Hero.LastCombo}' en vez de {part}; "; yield return new WaitForSeconds(0.12f);
                }
                if (Hero.LongDone != longs + 1 || Hero.LastLong != l.name) bad += l.name + " no se completa; "; else yield return Shot("largo_" + cls + "_" + l.parts.Length);
            }
            Assert.AreEqual("", bad, cls);
        }
        [UnityTest, Timeout(300000)] public IEnumerator Long_Knight() => LongOnes("knight");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Royal() => LongOnes("royal");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Crusader() => LongOnes("crusader");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Dark() => LongOnes("dark");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Merc() => LongOnes("merc");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Mage() => LongOnes("mage");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Blade() => LongOnes("blade");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Paladin() => LongOnes("paladin");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Ranger() => LongOnes("ranger");
        [UnityTest, Timeout(300000)] public IEnumerator Long_Samurai() => LongOnes("samurai");

        [Test] public void EveryClass_HasTwoLongCombos_OfSimpleOnes()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var k in KnightClass.All) { var l = ComboDB.LongOf(k.id); Assert.AreEqual(2, l.Length, k.id); foreach (var c in l) { Assert.IsTrue(names.Add(c.name), c.name + " repeated"); Assert.IsTrue(c.parts.Length >= 2 && c.parts.All(p => ComboDB.Get(p) != null), c.name); } }
        }

        [UnityTest] public IEnumerator Sheet_ShowsInPause()
        {
            yield return Start("dark"); GameManager.SetPaused(true); yield return null; ComboSheet.Show((RectTransform)UnityEngine.Object.FindAnyObjectByType<UIRoot>().GetComponentInChildren<Canvas>().transform); yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(ComboSheet.IsOpen); yield return Shot("hoja_combos"); ComboSheet.Hide(); GameManager.SetPaused(false);
        }

        /// <summary>Pictures of each combo in the game (Logs/combos), to look at.</summary>
        [UnityTest, Timeout(420000)] public IEnumerator Shots()
        {
            foreach (var cls in new[] { "merc", "samurai", "ranger", "mage" })
            {
                yield return Start(cls); Vector2 home = Hero.transform.position; var foe = Dummy(Vector2.right * 1.1f);
                foreach (var (keys, id) in Sequences)
                {
                    yield return new WaitForSeconds(1.2f); WorldTests.Teleport(Hero, home); Hero.RestoreStamina(); GameManager.State.Mana = GameManager.State.MaxMana; GameManager.State.arrows = 30; _in.move = Vector2.right; yield return null; yield return null; _in.move = Vector2.zero; WorldTests.Teleport(foe, home + Vector2.right * 1.1f);
                    int done = Hero.CombosDone; yield return Keys(keys); WorldTests.Teleport(foe, Hero.transform.position + (Vector3)Hero.facing * 1.1f); float t0 = Time.time; while (Hero.CombosDone == done && Time.time - t0 < 1.5f) yield return null; yield return new WaitForSeconds(0.07f); yield return Shot(cls + "_" + id);
                }
            }
        }

        static IEnumerator Shot(string name)
        {
            yield return WorldScreenshots.Shot("combo_" + name);
        }
    }
}
