using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The board of missions (2026-12-28): a new hero has none, the small ones come first, and they are taken by hand. And the people of the
    /// capitals, in the clothes of their land.</summary>
    public class BoardTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_board"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth() { SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); yield return new WaitForSeconds(2.5f); }
        static IEnumerator Shot(string n) => WorldScreenshots.Shot("tablero_" + n);
        static void Pick(string say) { var m = Object.FindObjectsByType<MenuList>(FindObjectsSortMode.None).First(x => x.isActiveAndEnabled); Assert.IsTrue(m.Choose(say), "no está: " + say); }

        [Test] public void NewHero_HasNoMissions_AndOldOnesKeepTheirs()
        {
            var s = PlayerState.NewCharacter("knight"); GameManager.State = s; Assert.IsEmpty(Quests.Visible(s).ToList()); Assert.IsNull(QuestGuide.Tracked(s)); var b = Quests.OnBoard(s); Assert.AreEqual(3, b.Count); Assert.IsTrue(b.All(q => q.starter), "lo sencillo primero");
            Assert.IsFalse(Quests.All.Any(q => q.id == "m0" || q.id == "inf_pacto" || (q.title + q.description).Contains("INVOCADOR")), "ninguna misión del Invocador"); Assert.AreEqual(3, Souls.Total);
            s.treesCut = 50; Quests.Refresh(); Assert.IsFalse(s.Has("quest_p0"), "nada se cumple sin aceptarlo"); Quests.Accept(b[0]); Assert.IsTrue(s.Has("quest_p0"), "ya estaba hecho: se cobra"); foreach (var q in b.Skip(1)) Quests.Accept(q);
            Assert.AreEqual(2, Quests.Visible(s).Count(q => !q.Rewarded(s))); Assert.IsFalse(Quests.OnBoard(s).Any(q => q.main)); s.Set("quest_p1"); s.Set("quest_p2"); Assert.IsTrue(Quests.OnBoard(s).Any(q => q.id == "m1"), "después, las grandes");
            var old = PlayerState.NewCharacter("knight"); old.flags.Remove("tablero"); old.Set("quest_s1"); GameManager.State = old; Assert.IsTrue(Quests.Visible(old).Any(q => q.id == "m1"), "una partida antigua conserva las suyas"); Assert.AreEqual(Quests.All.Count, Quests.All.Select(q => q.id).Distinct().Count());
        }

        [UnityTest, Timeout(300000)] public IEnumerator Board_IsNearTheStart_AndGivesMissions()
        {
            yield return Earth(); var at = QuestGuide.NearestBoard(); Assert.IsNotNull(at); float far = Vector2.Distance(at.Value, Hero.transform.position); Debug.Log($"[Tablero] a {far:0} pasos del comienzo, {JobBoard.Boards.Count} tableros"); yield return Shot("inicio"); Assert.Less(far, 40f);
            WorldTests.Teleport(Hero, at.Value + Vector2.down * 1.1f); yield return new WaitForSeconds(1.4f); yield return Shot("tablon"); var b = JobBoard.Boards.OrderBy(x => ((Vector2)x.transform.position - at.Value).sqrMagnitude).First(); b.Interact(Hero); yield return new WaitForSecondsRealtime(0.6f); yield return Shot("menu");
            Pick("Misiones (3)"); yield return new WaitForSecondsRealtime(0.6f); yield return Shot("lista"); Pick(UIRoot.Pretty("LEÑA PARA LA HOGUERA")); yield return new WaitForSecondsRealtime(0.6f); yield return Shot("papel"); Pick("Aceptar misión"); yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual("p0", QuestGuide.Tracked(S).id); Assert.IsFalse(WorldUI.TalkOpen); yield return Shot("aceptada"); int coins = S.coins; S.treesCut += 3; Quests.Refresh(); Assert.IsTrue(S.Has("quest_p0")); Assert.AreEqual(coins + 15, S.coins); b.Interact(Hero); yield return new WaitForSecondsRealtime(0.4f); Pick("Trabajo del día"); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("oficios");
        }

        [UnityTest, Timeout(400000)] public IEnumerator Capitals_WearTheirOwnClothes()
        {
            yield return Earth(); var bad = new List<string>();
            foreach (var d in Realms.All)
            {
                DayNight.SkipTo(10); RealmCity.Enter(d); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, "ciudad " + d.id); var c = RealmCity.I; Hero.health.Init(9999, 9999); var spot = c.posts.Where(p => p.room == "").OrderByDescending(p => c.posts.Count(q => q.room == "" && (q.at - p.at).sqrMagnitude < 90f)).First().at;
                WorldTests.Teleport(Hero, spot); yield return new WaitForSeconds(2.5f); var folk = Walker.Live.Where(w => w && w.Folk != null && ((Vector2)w.transform.position - spot).sqrMagnitude < 1600f).ToList(); int kinds = folk.Select(w => w.Folk).Distinct().Count(); Debug.Log($"[Capital] {d.id}: {c.posts.Count(p => p.room == "")} puestos en la calle, {folk.Count} vecinos cerca, {kinds} trajes, {Walker.Live.Count} en total");
                if (folk.Count < 6 || kinds < 3) bad.Add($"{d.id}: {folk.Count} vecinos, {kinds} trajes"); foreach (var w in folk) if (!w.Folk.StartsWith(d.id)) { if (!w.who.Contains("mbajad")) bad.Add(w.who + " viste " + w.Folk + " en " + d.id); } else if (!w.Body.sprite.texture.name.StartsWith("skin_Gente/" + d.id)) bad.Add(w.who + " dibujado con " + w.Body.sprite.texture.name + " " + w.Body.sprite.name);
                yield return WorldScreenshots.Shot("gente_" + d.id);
            }
            Assert.IsEmpty(bad, string.Join("; ", bad.Distinct().Take(12)));
        }
    }
}
