using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The law of the capitals (2026-12-29): the weapon away, three warnings, the blow, the knights, karma, the closed gate, the fine and the king.</summary>
    public class LawTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { CityLaw.Watch = false; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Shot(string n) => WorldScreenshots.Shot("ley_" + n);
        static IEnumerator In(Realms.Def d) { DayNight.SkipTo(10); RealmCity.Enter(d); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning && RealmCity.I != null, 25f, "ciudad"); }
        static Walker Near() => RealmCity.I.posts.Where(p => p.w && p.w.gameObject.activeSelf && !p.w.Down && p.w.GetComponentInChildren<GuardBody>()).Select(p => p.w).Concat(CityLaw.I.Knights.Where(w => w && !w.Down)).OrderBy(w => (w.transform.position - Hero.transform.position).sqrMagnitude).FirstOrDefault();
        static void Tough() { if (Hero && !Hero.health.IsDead && Hero.health.hp < 100000) Hero.health.Init(200000, 200000); }
        static IEnumerator Until(System.Func<bool> ok, float secs, string what) => WorldTests.Until(() => { Tough(); return ok(); }, secs, what);
        static void Hit(Walker w, int n) { w.GetComponentInChildren<GuardBody>().health.Damage(new DamageInfo { amount = n, source = Team.Player, attacker = Hero.transform }); }

        [UnityTest, Timeout(400000)]
        public IEnumerator Weapons_AreCarriedOnTheBack()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.5f);
            S.maxHP = 2000; S.hp = 2000; Hero.health.Init(2000, 2000); S.coins = 5000; var d = Realms.Get("valtherion"); var r = Realms.Of(d.id); CityLaw.Watch = true;
            // in with the weapon out: a warning, nothing worse, and once it is away they leave you alone
            yield return In(d); yield return new WaitForSeconds(1.2f); S.maxHP = 2000; S.hp = 2000; Hero.health.Init(2000, 2000); yield return Shot("1_aviso"); Assert.IsFalse(CityLaw.I.Hunting); Assert.AreEqual(0, r.drawn);
            Hero.Sheathe(); Assert.IsTrue(Hero.Sheathed, "no la guarda"); yield return new WaitForSeconds(11f); Assert.AreEqual(0, r.drawn, "avisa con el arma guardada"); yield return Shot("2_guardada");
            // drawn three times: one blow, and only one
            int hp = Hero.health.hp; for (int i = 1; i <= 3; i++) { Hero.Unsheathe(); yield return new WaitForSeconds(0.3f); if (i < 3) { Assert.AreEqual(i, r.drawn, "aviso"); Assert.IsNull(CityLaw.I.Sent); Hero.Sheathe(); yield return new WaitForSeconds(0.3f); } }
            Assert.IsNotNull(CityLaw.I.Sent, "no viene nadie"); yield return WorldTests.Until(() => CityLaw.I.Blows == 1, 14f, "el golpe"); yield return Shot("3_golpe"); Assert.Less(Hero.health.hp, hp); Hero.Sheathe(); hp = Hero.health.hp; yield return new WaitForSeconds(4f); Assert.AreEqual(hp, Hero.health.hp, "sigue pegando"); Assert.IsFalse(r.banned);
            // a hand raised against a guard: the first is a warning, the second brings the knights
            yield return WorldTests.Until(() => Near() != null, 10f, "un guardia cerca"); var g = Near(); Hit(g, 5); Assert.IsFalse(CityLaw.I.Hunting); yield return new WaitForSeconds(0.4f); Hit(g, 5); Assert.IsTrue(CityLaw.I.Hunting); Assert.IsTrue(r.banned); hp = Hero.health.hp;
            yield return WorldTests.Until(() => Hero.health.hp < hp, 14f, "no atacan"); yield return Shot("4_caballeros"); Hero.health.Init(200000, 200000); Assert.AreEqual(0, S.karma);
            var k = Near(); Assert.IsNotNull(k); for (int i = 0; i < 5 && !k.Down; i++) { Hit(k, 9999); yield return new WaitForSeconds(0.4f); } Assert.IsTrue(k.Down, "no cae"); Assert.AreEqual(10, S.karma); Assert.AreEqual(1, r.killed); foreach (var o in Realms.All) if (o != d) Assert.IsTrue(Realms.Of(o.id).wary, o.id + " no lo sabe"); yield return Shot("5_karma");
            // out, and the gate stays shut until the fine is paid
            RealmCity.Leave(); yield return WorldTests.Until(() => !RealmCity.PlayerInside && !GameManager.Transitioning, 15f, "salir"); yield return new WaitForSeconds(0.5f); Assert.IsFalse(CityLaw.I.Hunting); Assert.IsTrue(CityLaw.Closed(d));
            yield return In(d); yield return WorldTests.Until(() => !RealmCity.PlayerInside && !GameManager.Transitioning && WorldUI.PanelOpen, 15f, "la puerta cerrada"); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("6_multa");
            int coins = S.coins, fine = CityLaw.Fine(d); S.coins = 3; Assert.IsFalse(CityLaw.Pay(d)); Assert.IsTrue(CityLaw.Closed(d)); S.coins = coins; Assert.IsTrue(CityLaw.Pay(d)); Assert.AreEqual(coins - fine, S.coins); Assert.IsFalse(CityLaw.Closed(d)); Assert.IsTrue(r.banned, "aún falta el rey");
            // the crown
            Hero.Sheathe(); yield return In(d); yield return new WaitForSeconds(1f); Assert.IsTrue(RealmCity.PlayerInside); GameManager.EnterInterior(RealmCity.I.rooms["castillo"]); yield return WorldTests.Until(() => Interior.Current == RealmCity.I.rooms["castillo"] && !GameManager.Transitioning, 10f, "castillo");
            var post = RealmCity.I.posts.Find(p => p.kind == "monarca"); WorldTests.Teleport(Hero, post.at + Vector2.down * 1.6f); yield return WorldTests.Until(() => post.w && post.w.gameObject.activeSelf, 10f, "el rey"); yield return new WaitForSeconds(0.6f); post.w.Interact(Hero); yield return new WaitForSecondsRealtime(1.5f); yield return Shot("7_rey"); Assert.IsTrue(WorldUI.PanelOpen);
            var menu = Object.FindObjectsByType<MenuList>(FindObjectsSortMode.None).First(x => x.isActiveAndEnabled); Assert.IsTrue(menu.Choose("Me equivoqué. No volverá a pasar")); yield return new WaitForSecondsRealtime(0.5f); Assert.IsFalse(r.banned, "el rey no perdona"); Assert.AreEqual(0, S.karma); foreach (var o in Realms.All) Assert.IsFalse(Realms.Of(o.id).wary); WorldUI.CloseAll();
            // what lasts is in the save
            r.banned = true; S.karma = 30; var copy = JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(S)); Assert.AreEqual(30, copy.karma); Assert.IsTrue(copy.realms.Find(x => x.id == d.id).banned);
        }

        /// <summary>A squad that fights with a plan (2026-12-29): healer, bows, shields; whoever stays to face it dies.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator TheSquad_IsAMassacre()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.5f);
            var d = Realms.Get("valtherion"); CityLaw.Watch = true; Hero.Sheathe(); yield return In(d); S.maxHP = 200000; S.hp = 200000; Hero.health.Init(200000, 200000); WorldTests.Teleport(Hero, RealmCity.I.Plaza + Vector2.down * 4f); yield return new WaitForSeconds(6f); yield return WorldTests.Until(() => Near() != null, 15f, "un guardia cerca");
            // hitting the people is a crime too
            GuardBody folk = null; yield return WorldTests.Until(() => { folk = Object.FindObjectsByType<GuardBody>(FindObjectsSortMode.None).FirstOrDefault(b => !b.guard); return folk != null || Time.frameCount % 60 == 0 && Move(); }, 25f, "un vecino cerca"); int had = folk.health.hp; var info = new DamageInfo { amount = 50, source = Team.Player, attacker = Hero.transform };
            folk.health.Damage(info); Assert.IsFalse(CityLaw.I.Hunting); yield return new WaitForSeconds(0.4f); folk.health.Damage(info); Assert.IsTrue(CityLaw.I.Hunting, "pegar a la gente no trae a la guardia"); Assert.AreEqual(had, folk.health.hp, "se hiere a un vecino");
            var q = CityLaw.I.Squad; yield return Until(() => q.Count(CitySquad.Role.Healer) >= 1 && q.Count(CitySquad.Role.Archer) >= 1 && q.Count(CitySquad.Role.Wall) >= 1 && q.Count(CitySquad.Role.Flank) >= 1, 25f, "el escuadrón"); for (float w = Time.time + 1.5f; Time.time < w;) { Tough(); yield return null; } yield return Shot("8_escuadron");
            // she mends the one who is worst
            var hurt = q.Men.First(m => m.role <= CitySquad.Role.Flank); hurt.body.hp = Mathf.Max(1, hurt.body.maxHP / 4); float t = Time.time + 14f; bool shot = false; while (q.Healed == 0 && Time.time < t) { Tough(); if (!shot && q.Men.Any(m => m.pray > 0)) { shot = true; yield return new WaitForSeconds(0.4f); yield return Shot("9_sanadora"); } yield return null; } Assert.Greater(q.Healed, 0, "la sanadora no cura"); yield return Until(() => q.Shots > 0, 15f, "las arqueras no tiran");
            var plans = new System.Collections.Generic.HashSet<CitySquad.Plan>(); t = Time.time + 16f; while (Time.time < t) { plans.Add(q.Now); Tough(); yield return null; } Assert.GreaterOrEqual(plans.Count, 3, "no cambian de plan"); yield return Shot("10_carga");
            // and an ordinary life does not last
            S.maxHP = 120; S.hp = 120; Hero.health.Init(120, 120); float from = Time.time; yield return WorldTests.Until(() => Hero.health.IsDead, 30f, "nadie le mata"); Debug.Log($"[Ley] cae en {Time.time - from:0.0} s; golpes {q.Strikes}, flechas {q.Shots}, curas {q.Healed}"); yield return new WaitForSeconds(0.5f); Assert.IsFalse(CityLaw.I.Hunting);
            bool Move() { var n = RealmCity.I.posts.Where(x => x.kind is "vecino" or "mercader" or "nino" && x.w && x.w.gameObject.activeSelf).OrderBy(x => (x.w.transform.position - Hero.transform.position).sqrMagnitude).FirstOrDefault(); if (n != null) WorldTests.Teleport(Hero, (Vector2)n.w.transform.position + Vector2.down * 1.5f); return false; }
        }

        /// <summary>Every crown looks the part, and so does its court.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryCrown_LooksThePart()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.5f); Hero.Sheathe();
            foreach (var d in Realms.All)
            {
                foreach (var k in new[] { "monarca", "consorte", "heredero", "princesa", "tesorero", "diplomatico", "espia", "chambelan", "mago", "sumo" }) Assert.IsNotNull(Resources.Load<TextAsset>("Skins/Gente/" + Court.Dress(d, k)), d.id + " " + k); foreach (var k in new[] { "h1r", "h2r", "reyd" }) Assert.IsNotNull(Resources.Load<TextAsset>("Skins/Gente/" + d.id + "_" + k));
                yield return In(d); GameManager.EnterInterior(RealmCity.I.rooms["castillo"]); yield return WorldTests.Until(() => Interior.Current == RealmCity.I.rooms["castillo"] && !GameManager.Transitioning, 15f, "castillo");
                var post = RealmCity.I.posts.Find(p => p.kind == "monarca"); WorldTests.Teleport(Hero, post.at + Vector2.down * 2f); yield return WorldTests.Until(() => post.w && post.w.gameObject.activeSelf, 10f, "la corona"); yield return new WaitForSeconds(0.8f); Assert.AreEqual(d.id + "_rey", post.w.Folk); StringAssert.EndsWith(d.id + "_rey", post.w.Body.sprite.texture.name, "el rey no lleva su figura"); { foreach (var q in RealmCity.I.posts) if (q.w && q.w.gameObject.activeSelf) { var a = q.w.GetComponentInChildren<Animator>(); Assert.Greater(a.parameterCount, 0, q.kind + " sin animaciones"); Assert.IsNotEmpty(a.GetCurrentAnimatorClipInfo(0), q.kind + " no se anima"); } } yield return Shot("corte_" + d.id);
                post.w.Interact(Hero); yield return new WaitForSecondsRealtime(1.5f); yield return Shot("rey_" + d.id); WorldUI.CloseAll(); yield return null; RealmCity.Leave(); yield return WorldTests.Until(() => !RealmCity.PlayerInside && !GameManager.Transitioning, 15f, "salir");
            }
        }
    }
}
