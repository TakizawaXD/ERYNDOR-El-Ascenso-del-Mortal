using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>Films the shots of the trailer (2026-12-28), each one lying down (1920x1080) and standing up (1080x1920). No bosses.</summary>
    [Category("SiteShots")]
    public partial class VideoTrailer
    {
        VirtualInput _in; static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State; Vector2 _h, _v;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_video"; SaveSystem.Delete(); GameInput.Source = _in = new VirtualInput(); SpawnDirector.Enabled = false; SeaLife.Force = 0.2f; _h = HellDimension.EventGap; _v = VoidDimension.EventGap; HellDimension.EventGap = VoidDimension.EventGap = new Vector2(9999, 9999); Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { Time.captureFramerate = 0; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; HellDimension.EventGap = _h; VoidDimension.EventGap = _v; SpawnDirector.Enabled = true; SeaLife.Force = -1f; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth(string cls) { var s = PlayerState.NewCharacter(cls); s.level = 20; s.worldSeed = 4; s.day = 1; s.clock = 600; GameManager.State = s; SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); s.maxHP = s.hp = 900; Hero.health.Init(900, 900); s.worldSeed = 4; s.day = 1; s.clock = 600; yield return new WaitForSeconds(4f); }

        class Film : MonoBehaviour
        {
            RenderTexture _rt; Texture2D _tex; Camera _cam; string _dir; int _n, _w, _h; float _size; readonly List<Canvas> _off = new List<Canvas>();
            public static Film Roll(string name, bool tall, float zoom)
            {
                var f = new GameObject("Film").AddComponent<Film>(); f._w = tall ? 1080 : 1920; f._h = tall ? 1920 : 1080; f._dir = Path.Combine("G:/ERYNDOR_video/tomas", name + (tall ? "_v" : "_h")); if (Directory.Exists(f._dir)) Directory.Delete(f._dir, true); Directory.CreateDirectory(f._dir);
                f._cam = Camera.main; f._size = f._cam.orthographicSize; f._cam.orthographicSize = f._size * zoom * (tall ? 1.45f : 1f); f._rt = new RenderTexture(f._w, f._h, 24); f._tex = new Texture2D(f._w, f._h, TextureFormat.RGB24, false); f.Hide(); f._cam.targetTexture = f._rt; Time.captureFramerate = 30; f.StartCoroutine(f.Run()); return f;
            }
            void Hide() { foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; _off.Add(c); } foreach (var p in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (p.name == "prompt") p.color = Color.clear; }
            IEnumerator Run()
            {
                for (int i = 0; i < 12; i++) yield return null;
                while (true) { yield return null; if (_n % 6 == 0) Hide(); _cam.Render(); var was = RenderTexture.active; RenderTexture.active = _rt; _tex.ReadPixels(new Rect(0, 0, _w, _h), 0, 0); RenderTexture.active = was; File.WriteAllBytes(Path.Combine(_dir, $"{_n++:000}.jpg"), _tex.EncodeToJPG(94)); }
            }
            public void Cut() { StopAllCoroutines(); Time.captureFramerate = 0; if (_cam) { _cam.targetTexture = null; _cam.orthographicSize = _size; } foreach (var c in _off) if (c) c.enabled = true; Destroy(_rt); Destroy(_tex); Debug.Log("[Video] " + _dir + " " + _n); Destroy(gameObject); }
        }
        static readonly bool[] Both = { false, true };
        static void Clean() { foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if (e.name.EndsWith("(Clone)") && Vector2.Distance(e.transform.position, Hero.transform.position) < 25f) Object.Destroy(e.gameObject); }
        /// <summary>Walks one way and goes round what is in the way.</summary>
        IEnumerator Stroll(Vector2 way, float seconds)
        {
            float t0 = Time.time, turn = 0; Vector2 was = Hero.transform.position; var side = new Vector2(way.y, -way.x); bool aside = false; while (Time.time - t0 < seconds) { if (Time.time > turn) { bool stuck = Vector2.Distance(was, Hero.transform.position) < 0.12f && Time.time - t0 > 0.3f; aside = stuck && !aside; _in.move = aside ? side : way; was = Hero.transform.position; turn = Time.time + 0.3f; } yield return null; } _in.move = Vector2.zero;
        }

        static Vector2 Meadow()
        {
            var wi = WorldInfo.Current; Vector2 start = Hero.transform.position;
            for (float r = 30f; r < 90f; r += 3f) for (int k = 0; k < 24; k++) { var q = start + (Vector2)(Quaternion.Euler(0, 0, k * 15f) * Vector2.right) * r; bool ok = true; for (int i = 0; i < 15 && ok; i++) { var p = q + new Vector2(i % 5 - 2, i / 5 - 1) * 1.8f; ok = wi.Walkable(p) && Walker.Open(p, 0.4f); } if (ok) return q; }
            return start;
        }
        static List<EnemyController> Foes(Vector2 at, params string[] ids)
        {
            var l = new List<EnemyController>(); for (int i = 0; i < ids.Length; i++) { var pf = GameAssets.I.EnemyPrefab(ids[i]); if (pf == null) { Debug.Log("[Gif] no hay " + ids[i]); continue; } float a = (i * 360f / ids.Length + 20f) * Mathf.Deg2Rad; var e = Object.Instantiate(pf, at + new Vector2(Mathf.Cos(a) * 3.4f, Mathf.Sin(a) * 1.9f), Quaternion.identity).GetComponent<EnemyController>(); if (e) { WorldTests.WakeFrozen(e); l.Add(e); } } return l;
        }
        static T Near<T>(IEnumerable<T> l) where T : Component => l.Where(e => e).OrderBy(e => Vector2.Distance(e.transform.position, Hero.transform.position)).FirstOrDefault();

        /// <summary>Plays as a person would: goes for the nearest, chains blows, rolls away now and then.</summary>
        IEnumerator Fight(List<EnemyController> foes, float seconds, float reach = 1.05f)
        {
            float t0 = Time.time, next = 0; int n = 0; const string keys = "JJJKJJKR";
            while (Time.time - t0 < seconds)
            {
                var e = Near(foes.Where(x => x && !x.health.IsDead)); if (e == null) { _in.move = Vector2.right; yield return null; continue; }
                Vector2 d = e.transform.position - Hero.transform.position; Hero.RestoreStamina();
                if (d.magnitude > reach) _in.move = d.normalized; else { _in.move = Vector2.zero; if (!Hero.Attacking || Time.time > next) Hero.Face(d.normalized); }
                if (d.magnitude < reach + 0.25f && Time.time > next) { char k = keys[n++ % keys.Length]; if (k == 'R') { _in.move = new Vector2(-d.y, d.x).normalized; yield return null; _in.Press("Roll"); next = Time.time + 0.55f; } else { _in.Press(k == 'J' ? "Attack" : "Heavy"); next = Time.time + 0.34f; } }
                yield return null;
            }
            _in.move = Vector2.zero;
        }

        [UnityTest, Timeout(900000)] public IEnumerator A_Valle()
        {
            yield return Earth("knight"); Vector2 s = Hero.transform.position; DayNight.SkipTo(9); foreach (bool v in Both) { WorldTests.Teleport(Hero, s); yield return new WaitForSeconds(2.5f); var f = Film.Roll("valle", v, 0.85f); yield return new WaitForSeconds(1f); yield return Stroll(Vector2.right, 5f); f.Cut(); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator B_Combate()
        {
            yield return Earth("samurai"); Vector2 m = Meadow(); foreach (bool v in Both) { WorldTests.Teleport(Hero, m); yield return new WaitForSeconds(3f); Clean(); S.clock = 600; Hero.health.Init(900, 900); var foes = Foes(m, "Orc", "GoblinRider", "Skeleton", "SkeletonAxe", "Orc", "OrcBerserker"); var f = Film.Roll("combate", v, 0.58f); yield return Fight(foes, 8f); f.Cut(); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator C_Caballero()
        {
            yield return Earth("royal"); Vector2 m = Meadow(); foreach (bool v in Both) { WorldTests.Teleport(Hero, m); yield return new WaitForSeconds(3f); Clean(); DayNight.SkipTo(18); Hero.health.Init(900, 900); var foes = Foes(m, "Werewolf", "Skeleton", "GoblinShaman", "SkeletonAxe", "Orc"); var f = Film.Roll("caballero", v, 0.58f); yield return Fight(foes, 6f); f.Cut(); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator D_Magia()
        {
            yield return Earth("maga"); Vector2 m = Meadow(); foreach (bool v in Both)
            {
                WorldTests.Teleport(Hero, m); yield return new WaitForSeconds(3f); Clean(); S.clock = 600; Hero.health.Init(900, 900); var foes = Foes(m, "Orc", "SkeletonAxe", "Skeleton", "Orc"); var f = Film.Roll("magia", v, 0.6f);
                foreach (var d in Spellbook.BookOf(S).Where(x => !x.boon)) { var e = Near(foes.Where(x => x && !x.health.IsDead)); if (e == null) { foes = Foes(Hero.transform.position, "Orc", "SkeletonAxe", "Skeleton", "Orc"); e = foes[0]; } S.Mana = S.MaxMana; S.spell = d.key; Hero.Face(((Vector2)(e.transform.position - Hero.transform.position)).normalized); yield return null; _in.Press("Special"); yield return new WaitForSeconds(1.5f); }
                f.Cut();
            }
        }
        [UnityTest, Timeout(900000)] public IEnumerator E_Barco()
        {
            yield return Earth("blade"); DayNight.SkipTo(16); SeaVoyage.Begin(SeaPorts.Get("puerto"), SeaPorts.Get("noxheim"), null); var v = SeaVoyage.I; v.JumpTo(0.3f); yield return new WaitForSeconds(3f);
            foreach (bool tall in Both)
            {
                var f = Film.Roll("rumbo", tall, 1.05f); yield return new WaitForSeconds(3.5f); f.Cut(); v.Spawn("ahogado", 3); yield return new WaitForSeconds(1.2f); v.Spawn("tiburon", 3); yield return new WaitForSeconds(0.2f); f = Film.Roll("barco", tall, tall ? 0.62f : 0.66f); float t0 = Time.time, next = 0;
                while (Time.time - t0 < 8f) { var e = v.Foes.Where(x => x && !x.health.IsDead).OrderBy(x => Vector2.Distance(x.transform.position, Hero.transform.position)).FirstOrDefault(); Hero.RestoreStamina(); if (e == null) { _in.move = Vector2.zero; yield return null; continue; } Vector2 d = (Vector2)e.GetComponent<Collider2D>().bounds.center - (Vector2)Hero.transform.position; if (d.magnitude > 1f) _in.move = d.normalized; else { _in.move = Vector2.zero; Hero.Face(d.normalized); } if (d.magnitude < 1.3f && Time.time > next) { _in.Press("Attack"); next = Time.time + 0.34f; } yield return null; }
                _in.move = Vector2.zero; f.Cut(); Hero.health.Init(900, 900); for (int r = 0; r < 60 && v.Fighting; r++) { foreach (var x in v.Foes.ToArray()) if (x && !x.health.IsDead) x.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, sure = true, direction = Vector2.up }); yield return new WaitForSeconds(0.2f); } yield return new WaitForSeconds(2f);
            }
        }
        [UnityTest, Timeout(900000)] public IEnumerator F_Reinos()
        {
            yield return Earth("crusader"); foreach (var (id, h) in new[] { ("valtherion", 11), ("aurelith", 11), ("noxheim", 21), ("valgrimm", 12), ("mirasol", 16), ("ytzala", 10) })
            {
                var r = Realms.All.First(x => x.id == id); S.realms.Clear(); DayNight.SkipTo(h); RealmCity.Enter(r); yield return WorldTests.Until(() => RealmCity.PlayerInside && RealmCity.Here == r && !GameManager.Transitioning, 25f, id); foreach (bool v in Both) { WorldTests.Teleport(Hero, RealmCity.I.Plaza + new Vector2(0, 9f)); yield return new WaitForSeconds(3f); var f = Film.Roll("reino_" + id, v, 1.3f); yield return Stroll(Vector2.up, 3.2f); f.Cut(); }
            }
        }
        [UnityTest, Timeout(900000)] public IEnumerator G_Infierno()
        {
            yield return Earth("dark"); HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 25f, "hell"); yield return new WaitForSeconds(1f); HellDimension.Finish(); var st = HellDimension.StoneSpots.ToArray();
            foreach (bool v in Both) { WorldTests.Teleport(Hero, st[4] + Vector2.down * 1f); yield return new WaitForSeconds(3f); var f = Film.Roll("infierno", v, 1.25f); yield return Stroll(Vector2.down, 3.5f); f.Cut(); WorldTests.Teleport(Hero, st[0] + Vector2.down * 3f); yield return new WaitForSeconds(3f); Clean(); Hero.health.Init(900, 900); var foes = Foes(Hero.transform.position, "DemonAxe", "FlameSkull", "ScytheCultist", "DemonAxe", "FlameSkull"); f = Film.Roll("demonios", v, 0.62f); yield return Fight(foes, 7f); f.Cut(); }
        }
        [UnityTest, Timeout(900000)] public IEnumerator H_Vacio()
        {
            yield return Earth("mage"); VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "void"); yield return new WaitForSeconds(1f); VoidDimension.Finish(); int n = 0; foreach (var (_, at) in VoidDimension.Stones.Skip(1).Take(5).Where((x, i) => i % 2 == 0).ToArray()) { foreach (bool v in Both) { WorldTests.Teleport(Hero, at + Vector2.down * 1.5f); yield return new WaitForSeconds(2.5f); var f = Film.Roll("vacio_" + n, v, 1.1f); yield return Stroll(Vector2.right, 3f); f.Cut(); } n++; }
        }
    }
}
