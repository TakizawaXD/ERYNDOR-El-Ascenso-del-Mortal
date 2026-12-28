using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>Playing with the mouse and on the phone (2026-12-27).</summary>
    public class ControlTests
    {
        VirtualInput _in; static PlayerController Hero => PlayerController.Current; static PlayerState St => GameManager.State;

        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_controls"; SaveSystem.Delete(); SpawnDirector.Enabled = false; GameInput.Source = _in = new VirtualInput(); Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { if (TouchControls.Instance) Object.Destroy(TouchControls.Instance.gameObject); yield return null; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        IEnumerator Start(string cls)
        {
            var st = PlayerState.NewCharacter(cls); WorldTests.Deterministic(st); st.level = 20; GameManager.State = st; yield return WorldTests.LoadWorld();
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) e.enabled = false; Hero.health.SetInvulnerable(false); _in.move = Vector2.right; yield return null; yield return null; _in.move = Vector2.zero; yield return new WaitForFixedUpdate();
        }
        static EnemyController Dummy(int n, Vector2 off)
        {
            var e = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.InstanceID).Where(x => x.kind == EnemyKind.Orc && !x.isBoss).Skip(n).First();
            WorldTests.WakeFrozen(e); if (!EnemyController.Active.Contains(e)) EnemyController.Active.Add(e); e.health.Init(9999); e.maxHP = 9999; WorldTests.Teleport(e, (Vector2)Hero.transform.position + off); return e;
        }
        IEnumerator Tap(string key) { _in.Press(key); yield return null; yield return null; }

        [UnityTest, Timeout(300000)] public IEnumerator Mouse_AimsStrikesAndChains()
        {
            yield return Start("knight"); Vector2 home = Hero.transform.position; var foe = Dummy(0, Vector2.left * 1f); _in.aim = foe.Body; yield return new WaitForSeconds(0.1f); Assert.AreEqual(Vector2.left, Hero.facing, "he looks at the pointer");
            Hero.Face(Vector2.right); yield return Tap("Attack"); yield return WorldTests.Until(() => foe.health.hp < 9999, 2f, "the blow behind him lands");
            // two clicks and a right click, at an enemy that has gone round to the other side
            yield return new WaitForSeconds(1.4f); Hero.RestoreStamina(); WorldTests.Teleport(Hero, home); WorldTests.Teleport(foe, home + Vector2.right); yield return new WaitForFixedUpdate(); _in.aim = foe.Body; int done = Hero.CombosDone; yield return Tap("Attack"); yield return new WaitForSeconds(0.12f); yield return Tap("Attack"); yield return WorldTests.Until(() => Hero.ComboStep == 1, 2f, "second"); yield return new WaitForSeconds(0.12f); yield return Tap("Heavy");
            yield return WorldTests.Until(() => Hero.CombosDone > done, 2f, "combo"); Assert.AreEqual("torbellino", Hero.LastCombo);
            // held: four blows on its own
            yield return new WaitForSeconds(1.5f); Hero.RestoreStamina(); done = Hero.CombosDone; WorldTests.Teleport(foe, (Vector2)Hero.transform.position + Vector2.right * 1.7f); _in.aim = foe.Body; float gap = Vector2.Distance(foe.Body, Hero.Body); _in.attackHeld = true; yield return WorldTests.Until(() => Hero.CombosDone > done, 5f, "the whole chain"); _in.attackHeld = false; Assert.AreEqual("cadena", Hero.LastCombo);
            Assert.AreEqual("I · I · D", MouseAim.Keys("J · J · K")); _in.aim = null; Assert.AreEqual("J · J · K", MouseAim.Keys("J · J · K"));
        }

        [UnityTest, Timeout(300000)] public IEnumerator Mouse_ArrowsFlyToThePointer()
        {
            yield return Start("ranger"); foreach (var a in new[] { 25f, 70f, 160f, -115f })
            {
                Vector2 d = Quaternion.Euler(0, 0, a) * Vector2.right; _in.aim = Hero.Body + d * 5f; St.arrows = 30; Hero.RestoreStamina(); foreach (var p in Projectile.Live.ToList()) if (p) Object.Destroy(p.gameObject); yield return null; yield return Tap("Attack");
                Projectile shot = null; yield return WorldTests.Until(() => (shot = Projectile.Live.FirstOrDefault(p => p && p.arrow)) != null, 2f, "arrow " + a); Vector2 from = shot.transform.position; yield return null; yield return null; yield return null; if (shot) Assert.Less(Vector2.Angle((Vector2)shot.transform.position - from, d), 8f, "towards " + a); yield return new WaitForSeconds(0.8f);
            }
        }

        [UnityTest, Timeout(300000)] public IEnumerator Phone_BlowsFindTheEnemy()
        {
            yield return Start("knight"); _in.assist = true; var foe = Dummy(0, Vector2.up * 1.2f); Hero.Face(Vector2.right); yield return Tap("Attack"); yield return WorldTests.Until(() => foe.health.hp < 9999, 2f, "he turns to it"); Assert.AreEqual(Vector2.up, Hero.facing);
            yield return new WaitForSeconds(1.2f); foe.health.Init(9999); var other = Dummy(1, Vector2.left * 1.2f); WorldTests.Teleport(foe, (Vector2)Hero.transform.position + Vector2.right * 1.2f); _in.move = Vector2.left * 0.4f; yield return null; yield return Tap("Attack"); yield return WorldTests.Until(() => other.health.hp < 9999, 2f, "the one he pushes towards"); _in.move = Vector2.zero; Assert.AreEqual(9999, foe.health.hp);
        }

        [UnityTest, Timeout(300000)] public IEnumerator Phone_DrawersShowWhatIsInside()
        {
            yield return Start("merc"); St.level = 12; St.attrPoints = 3; St.coins = 77; foreach (var (id, n) in new[] { ("venda", 3), ("madera", 9), ("piedra", 4), ("pocion_mana", 2) }) if (CraftDB.Get(id) != null) St.bag.Add(new ItemStack(id, n));
            new GameObject("TouchControls").AddComponent<TouchControls>(); yield return new WaitForSecondsRealtime(0.7f); var t = TouchControls.Instance; var d = t.Drawers; Assert.IsNotNull(d); Assert.IsTrue(d.isActiveAndEnabled); Assert.AreEqual("+3", d.Badge("sheet")); Assert.AreEqual("+" + St.SkillPoints, d.Badge("tree")); yield return WorldScreenshots.Shot("celular_botones");
            void Touch(string id) { var b = d.Button(id); var e = new PointerEventData(EventSystem.current) { pointerId = 1 }; b.OnPointerDown(e); b.OnPointerUp(e); }
            foreach (var (id, _) in TouchDrawers.All.Where(x => x.id != "summon"))
            {
                Touch(id); yield return new WaitForSecondsRealtime(0.4f); Assert.AreEqual(id, d.Open); Assert.IsFalse(WorldUI.PanelOpen, id + " only peeks"); Assert.IsFalse(GameManager.Paused); Assert.IsTrue(d.Things > 0 || d.Says.Split('|').Length > 1, id + " is empty"); yield return WorldScreenshots.Shot("celular_" + id);
            }
            Touch("bag"); yield return new WaitForSecondsRealtime(0.4f); Assert.IsTrue(d.Says.Contains("77")); Touch("bag"); yield return new WaitForSecondsRealtime(0.4f); Assert.IsTrue(WorldUI.PanelOpen, "the second tap opens it"); WorldUI.CloseAll(); yield return new WaitForSecondsRealtime(0.3f);
            // a thumb that slides from the blow to the heavy one plays both
            var btns = t.GetComponentsInChildren<TouchControls.Btn>(); var hit = btns.First(b => b.name == "Btn_attack"); var strong = btns.First(b => b.name == "Btn_heavy"); var ev = new PointerEventData(EventSystem.current) { pointerId = 2 }; int c0 = Hero.CombosDone; hit.OnPointerDown(ev); yield return new WaitForSeconds(0.2f); hit.OnPointerExit(ev); strong.OnPointerEnter(ev); yield return null; strong.OnPointerExit(ev); hit.OnPointerUp(ev); yield return WorldTests.Until(() => Hero.CombosDone > c0, 2f, "sliding"); Assert.AreEqual("rompeguardias", Hero.LastCombo);
        }
    }
}
