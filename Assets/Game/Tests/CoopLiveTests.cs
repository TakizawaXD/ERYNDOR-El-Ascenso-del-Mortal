using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>Co-op over a real WebSocket, against a local relay that speaks the server's protocol (Tools/online/relevo.py,
    /// ws://127.0.0.1:47811). Without the relay these tests are skipped.</summary>
    public class CoopLiveTests
    {
        const string Room = "TEST-22";
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        LiveSocket _bot; string _key; readonly List<CoopMsg> _got = new List<CoopMsg>(); CoopMsg _say; float _next;

        [UnitySetUp] public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; LiveSocket.TestUrl = "ws://127.0.0.1:47811/"; _got.Clear(); _say = null;
            bool up = false; try { using (var c = new System.Net.Sockets.TcpClient()) up = c.ConnectAsync("127.0.0.1", 47811).Wait(1500); } catch { }
            if (!up) Assert.Ignore("sin servidor local: python Tools/online/relevo.py");
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(0.5f);
            S.maxHP = S.hp = 500; Hero.health.Init(500, 500);
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            LiveCoop.I.Leave(); _bot?.Close(); _bot = null; yield return new WaitForSecondsRealtime(0.5f); LiveSocket.TestUrl = ""; SpawnDirector.Enabled = true; WeatherSystem.AutoCycle = true;
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; GameInput.Source = new KeyboardInput();
        }

        /// <summary>The other player: lives in this test, speaks through its own socket.</summary>
        void Bot() { if (_bot == null) return; _bot.Poll(m => { if (m.k != _key) _got.Add(m); }); if (_say != null && Time.unscaledTime >= _next && _bot.Joined) { _next = Time.unscaledTime + 0.125f; _bot.Send(_say); _say.q = null; _say.z = null; } }
        IEnumerator Until(Func<bool> ok, float secs, string what) { float t = Time.realtimeSinceStartup + secs; while (!ok()) { Bot(); if (Time.realtimeSinceStartup > t) Assert.Fail("no llega: " + what + " · error: " + (_bot != null ? _bot.Error : "") + " / " + LiveCoop.I.Problem); yield return null; } }
        IEnumerator For(float secs) { float t = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < t) { Bot(); yield return null; } }
        CoopMsg Me(Vector2 at, bool host) => new CoopMsg { k = _key, pv = LiveCoop.Protocol, host = host, play = true, open = true, n = "Lyra", c = "ranger", w = "dagger", b = "bow_long", l = 12, x = LiveCoop.C(at.x), y = LiveCoop.C(at.y), fy = -1, hp = 40, mh = 50 };
        static Vector2 Free(float r) { var wi = WorldInfo.Current; for (int i = 0; i < 48; i++) { Vector2 q = (Vector2)Hero.transform.position + (Vector2)(Quaternion.Euler(0, 0, i * 30f) * Vector2.right) * (r + i / 12 * 0.5f); if (wi.Walkable(q) && Walker.Open(q, 0.3f)) return q; } return (Vector2)Hero.transform.position + Vector2.right * r; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Host_SeesTheFriend_AndTheyFightTogether()
        {
            string err = null; bool? opened = null; LiveCoop.I.CreateRoom(Room, false, (k, m) => { opened = k; err = m; });
            yield return Until(() => opened.HasValue, 15f, "abrir la sala"); Assert.IsTrue(opened.Value, err); Assert.IsTrue(Coop.Online);
            _key = "1bot"; _bot = new LiveSocket("mundo:" + Room, ""); yield return Until(() => _bot.Joined, 10f, "entra el amigo");
            _bot.Send(new CoopMsg { k = _key, g = 1, pv = 99 }); yield return Until(() => _got.Any(m => m.g == 4 && m.to == _key), 5f, "aviso de versión distinta");
            _bot.Send(new CoopMsg { k = _key, g = 1, pv = LiveCoop.Protocol }); yield return Until(() => _got.Any(m => m.g == 2 && m.to == _key), 5f, "bienvenida");
            Vector2 a = Free(2f); _say = Me(a, false); yield return Until(() => RemoteHero.All.Count == 1, 5f, "se ve al amigo"); var h = RemoteHero.All[0];
            Assert.IsNotNull(h.BodySprite.sprite); Assert.AreEqual(2, Account.WorldPlayers); yield return Until(() => _got.Any(m => m.g == 0 && m.play && m.c == "knight" && m.ck >= 0 && m.sea == (int)Seasons.Current), 6f, "él me ve a mí y la hora");
            Vector2 b = a + Vector2.down * 1f; _say.x = LiveCoop.C(b.x); _say.y = LiveCoop.C(b.y); _say.v = 100; yield return For(1.2f); Assert.Less(Vector2.Distance(h.transform.position, b), 0.15f, "camina hasta su sitio");
            _say.v = 0; yield return WorldScreenshots.Shot("online_amigo");

            // a creature of mine: he sees it, hits it, it hits him, and he hears it die
            var pf = GameAssets.I.EnemyPrefab("Orc"); var e = UnityEngine.Object.Instantiate(pf, Free(3f), Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; yield return For(0.5f); e.health.Init(60); e.HoldStill(30f);
            yield return Until(() => _got.Any(m => m.e != null && m.e.Any(f => f.t == e.typeId)), 5f, "ve a la criatura"); string id = _got.Last(m => m.e != null && m.e.Any(f => f.t == e.typeId)).e.First(f => f.t == e.typeId).i;
            _say.q = new[] { new CoopHit { i = id, a = 12, dx = 100, kb = 200 }, new CoopHit { i = id, a = 9, dx = 100 } }; yield return Until(() => e.health.hp <= 39, 4f, "sus dos golpes me llegan (" + e.health.hp + ")");
            yield return Until(() => h.health.Damage(new DamageInfo { amount = 7, source = Team.Enemy, attacker = e.transform, direction = Vector2.left }), 3f, "se le puede golpear (medio segundo de respiro)"); yield return Until(() => _got.Any(m => m.q != null && m.q.Any(q => q.i == "P" + _key && q.a == 7)), 4f, "el golpe a él le llega a él");
            int xp = S.xp + S.level * 100000; _say.q = Enumerable.Range(0, 6).Select(_ => new CoopHit { i = id, a = 30, dx = 100 }).ToArray(); yield return Until(() => _got.Any(m => m.z != null && m.z.Contains(id)), 5f, "la muerte se anuncia"); Assert.Greater(S.xp + S.level * 100000, xp, "yo también gano experiencia");

            int before = _got.Count; float sent = Time.realtimeSinceStartup; yield return For(4f); float hz = (_got.Count - before) / (Time.realtimeSinceStartup - sent); Debug.Log($"REINO online: {hz:0.0} mensajes por segundo con un amigo cerca, {JsonUtility.ToJson(_got.Last()).Length} letras"); Assert.Greater(hz, 4f); Assert.Less(hz, 10f);
            _say = null; _bot.Send(new CoopMsg { k = _key, g = 5 }); yield return Until(() => LiveCoop.I.MateCount == 0, 5f, "se va"); yield return null; Assert.AreEqual(0, RemoteHero.All.Count);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Guest_ArrivesBesideTheHost_AndHitsHisCreatures()
        {
            Vector2 start = Hero.transform.position, at = WorldInfo.Current.Walkable(Free(6f)) ? Free(6f) : start; _key = "0"; _bot = new LiveSocket("mundo:" + Room, ""); yield return Until(() => _bot.Joined, 10f, "la sala");
            bool? ok = null; string err = ""; LiveCoop.I.JoinRoom(Room, (k, m) => { ok = k; err = m; }); yield return Until(() => _got.Any(m => m.g == 1), 6f, "pide entrar"); string him = _got.Last(m => m.g == 1).k;
            _bot.Send(new CoopMsg { k = _key, g = 2, host = true, to = him, pv = LiveCoop.Protocol }); yield return Until(() => ok.HasValue, 5f, "entra"); Assert.IsTrue(ok.Value, err);
            S.clock = 600f; _say = Me(at, true); _say.ck = 700; _say.sky = (int)WeatherSystem.Sky.Fog; var mine = Seasons.Current; _say.sea = ((int)mine + 2) % 4; yield return Until(() => Mathf.Abs(S.clock - 700f) < 5f, 5f, "la hora del anfitrión"); Assert.AreEqual(WeatherSystem.Sky.Fog, WeatherSystem.Current.Weather); Assert.AreEqual(_say.sea, (int)Seasons.Current, "la estación del anfitrión");
            yield return Until(() => Vector2.Distance(Hero.transform.position, at) < 3f && !GameManager.Transitioning, 12f, "aparece a su lado"); Assert.IsTrue(LiveCoop.OtherSpawns, "las criaturas las trae él");

            Vector2 c = Free(1.2f); var foe = new CoopFoe { i = "0#1", t = "Orc", x = LiveCoop.C(c.x), y = LiveCoop.C(c.y), fy = -1, h = 40, m = 40, s = 100 }; _say.e = new[] { foe }; EnemyController Seen() => EnemyController.Active.FirstOrDefault(x => x != null && x.net != null && x.net.id == "0#1");
            yield return Until(() => Seen() != null, 5f, "veo su criatura"); var e = Seen(); yield return For(0.6f); Assert.Less(Vector2.Distance(e.transform.position, c), 0.2f); yield return WorldScreenshots.Shot("online_criatura");
            yield return Until(() => e.health.Damage(new DamageInfo { amount = 500, source = Team.Player, attacker = Hero.transform, sure = true, proc = true }), 3f, "puedo golpearla (un guardia pudo darle justo antes)"); Assert.IsFalse(e.health.IsDead, "solo muere cuando lo dice su dueño"); yield return Until(() => _got.Any(m => m.q != null && m.q.Any(q => q.i == "0#1" && q.a > 0)), 4f, "mi golpe le llega");
            int hp = Hero.health.hp; _say.q = new[] { new CoopHit { i = "P" + him, a = 30, dx = 100, by = "0#1", me = false } }; yield return Until(() => Hero.health.hp < hp, 4f, "su criatura me hiere"); Assert.Greater(Hero.health.hp, 0);
            int xp = S.xp + S.level * 100000; _say.e = null; _say.z = new[] { "0#1" }; yield return Until(() => e == null || e.health.IsDead, 5f, "cae"); Assert.Greater(S.xp + S.level * 100000, xp, "mi parte de la experiencia");

            // a resident that both have: while he moves it, mine obeys; when he stops, it wakes up again
            var r = UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x => !x.spawned && !x.isBoss && x.net == null && !x.health.IsDead && x.ai != AIProfile.Ambusher && WorldInfo.Current.Walkable(x.transform.position)).OrderBy(x => Vector2.Distance(x.transform.position, Hero.transform.position)).First();
            WorldTests.Teleport(Hero, (Vector2)r.transform.position + Vector2.right * 5f); yield return For(0.8f); Vector2 q0 = r.Home + Vector2.up * 1f; _say.x = LiveCoop.C(q0.x); _say.y = LiveCoop.C(q0.y);
            _say.e = new[] { new CoopFoe { i = "R" + r.typeId + "|" + Mathf.RoundToInt(r.Home.x * 4f) + "|" + Mathf.RoundToInt(r.Home.y * 4f), t = r.typeId, x = LiveCoop.C(q0.x), y = LiveCoop.C(q0.y), h = 5, m = 9, s = 100 } };
            yield return Until(() => r.net != null, 8f, "el residente obedece"); yield return For(0.8f); Assert.Less(Vector2.Distance(r.transform.position, q0), 0.3f); Assert.AreEqual(5, r.health.hp); _say.e = null; yield return Until(() => r.net == null, 5f, "vuelve a ser suyo"); yield return For(0.5f); Assert.IsTrue(r != null && r.isActiveAndEnabled);

            _bot.Send(new CoopMsg { k = _key, g = 5, host = true }); yield return Until(() => !LiveCoop.Live, 5f, "se cierra"); Assert.IsFalse(Coop.InRoom); Assert.AreEqual(mine, Seasons.Current, "vuelve la suya"); Assert.AreEqual(0, RemoteHero.All.Count(x => x != null && x.isActiveAndEnabled)); Assert.IsTrue(WeatherSystem.AutoCycle);
        }
    }
}
