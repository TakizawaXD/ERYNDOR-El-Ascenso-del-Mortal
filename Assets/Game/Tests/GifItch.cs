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
    /// <summary>Films short pieces of play for the itch.io page (2026-12-28): real fights, no bosses. The frames go to the scratch folder.</summary>
    [Category("SiteShots")]
    public class GifItch
    {
        VirtualInput _in; static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State; Vector2 _h;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_gif"; SaveSystem.Delete(); GameInput.Source = _in = new VirtualInput(); SpawnDirector.Enabled = false; SeaLife.Force = 0.2f; _h = HellDimension.EventGap; HellDimension.EventGap = new Vector2(9999, 9999); Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { Time.captureFramerate = 0; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; HellDimension.EventGap = _h; SpawnDirector.Enabled = true; SeaLife.Force = -1f; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth(string cls) { var s = PlayerState.NewCharacter(cls); s.level = 20; s.worldSeed = 4; s.day = 1; s.clock = 600; GameManager.State = s; SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); s.maxHP = s.hp = 900; Hero.health.Init(900, 900); s.worldSeed = 4; s.day = 1; s.clock = 600; yield return new WaitForSeconds(4f); }

        /// <summary>The camera of the film: 50 game frames a second, one of every three is kept (6 hundredths in the GIF).</summary>
        class Film : MonoBehaviour
        {
            RenderTexture _rt; Texture2D _tex; Camera _cam; string _dir; int _n, _k; Canvas[] _cv; RenderMode[] _modes; int[] _orders;
            float _size; static readonly System.Reflection.FieldInfo[] Quiet = new[] { "_toastUntil", "_titleUntil" }.Select(n => typeof(UIRoot).GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)).ToArray(); UIRoot _ui;
            public static Film Roll(string name, float zoom = 0.64f)
            {
                var f = new GameObject("Film").AddComponent<Film>(); f._dir = Path.Combine("G:/Temp/claude/s/321058835608/scratchpad/gif", name); if (Directory.Exists(f._dir)) Directory.Delete(f._dir, true); Directory.CreateDirectory(f._dir);
                f._cam = Camera.main; f._size = f._cam.orthographicSize; f._cam.orthographicSize = f._size * zoom; f._ui = Object.FindAnyObjectByType<UIRoot>(); f._rt = new RenderTexture(960, 540, 24); f._tex = new Texture2D(960, 540, TextureFormat.RGB24, false); f._cv = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray(); f._modes = f._cv.Select(c => c.renderMode).ToArray(); f._orders = f._cv.Select(c => c.sortingOrder).ToArray();
                foreach (var c in f._cv) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = f._cam; c.planeDistance = 1f; c.sortingOrder += 3000; } f._cam.targetTexture = f._rt; Time.captureFramerate = 50; f.StartCoroutine(f.Run()); return f;
            }
            IEnumerator Run()
            {
                for (int i = 0; i < 25; i++) { if (_ui) foreach (var q in Quiet) q?.SetValue(_ui, 0f); yield return null; }
                while (true) { yield return null; if (_ui) foreach (var q in Quiet) q?.SetValue(_ui, 0f); if (_k++ % 3 != 0) continue; _cam.Render(); var was = RenderTexture.active; RenderTexture.active = _rt; _tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); RenderTexture.active = was; File.WriteAllBytes(Path.Combine(_dir, $"{_n++:000}.png"), _tex.EncodeToPNG()); }
            }
            public void Cut() { StopAllCoroutines(); Assert.Greater(_n, 60, "sin fotogramas"); Time.captureFramerate = 0; if (_cam) { _cam.targetTexture = null; _cam.orthographicSize = _size; } for (int i = 0; i < _cv.Length; i++) if (_cv[i]) { _cv[i].renderMode = _modes[i]; _cv[i].sortingOrder = _orders[i]; } Destroy(_rt); Destroy(_tex); Debug.Log("[Gif] " + _dir + " " + _n); Destroy(gameObject); }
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

        [UnityTest, Timeout(600000)] public IEnumerator A_Combate()
        {
            yield return Earth("samurai"); WorldTests.Teleport(Hero, Meadow()); yield return new WaitForSeconds(4f); S.clock = 600; var foes = Foes(Hero.transform.position, "Orc", "GoblinRider", "Skeleton", "SkeletonAxe", "Orc"); var f = Film.Roll("combate"); yield return Fight(foes, 9f); f.Cut();
        }

        [UnityTest, Timeout(600000)] public IEnumerator B_Magia()
        {
            yield return Earth("maga"); Vector2 home = Meadow(); WorldTests.Teleport(Hero, home); yield return new WaitForSeconds(4f); S.clock = 600; var foes = Foes(home, "Orc", "SkeletonAxe", "Skeleton", "Orc"); var f = Film.Roll("magia"); float t0 = Time.time;
            foreach (var d in Spellbook.BookOf(S).Where(x => !x.boon)) { if (Time.time - t0 > 11f) break; var e = Near(foes.Where(x => x && !x.health.IsDead)); if (e == null) { foes = Foes(Hero.transform.position, "Orc", "SkeletonAxe", "Skeleton", "Orc"); e = foes[0]; } S.Mana = S.MaxMana; S.spell = d.key; Hero.Face(((Vector2)(e.transform.position - Hero.transform.position)).normalized); yield return null; _in.Press("Special"); yield return new WaitForSeconds(1.0f); _in.move = -((Vector2)(e.transform.position - Hero.transform.position)).normalized; yield return new WaitForSeconds(0.4f); _in.move = Vector2.zero; yield return null; }
            f.Cut();
        }

        [UnityTest, Timeout(600000)] public IEnumerator C_Barco()
        {
            yield return Earth("blade"); DayNight.SkipTo(16); SeaVoyage.Begin(SeaPorts.Get("puerto"), SeaPorts.Get("noxheim"), null); var v = SeaVoyage.I; v.JumpTo(0.3f); yield return new WaitForSeconds(3f); v.Spawn("ahogado", 4); yield return new WaitForSeconds(1.2f); v.Spawn("tiburon", 2); yield return new WaitForSeconds(0.4f); var f = Film.Roll("barco", 0.8f); float t0 = Time.time, next = 0;
            while (Time.time - t0 < 9f)
            {
                var e = v.Foes.Where(x => x && !x.health.IsDead).OrderBy(x => Vector2.Distance(x.transform.position, Hero.transform.position)).FirstOrDefault(); Hero.RestoreStamina(); if (e == null) { _in.move = Vector2.zero; yield return null; continue; } Vector2 d = (Vector2)e.GetComponent<Collider2D>().bounds.center - (Vector2)Hero.transform.position;
                if (d.magnitude > 1f) _in.move = d.normalized; else { _in.move = Vector2.zero; Hero.Face(d.normalized); } if (d.magnitude < 1.3f && Time.time > next) { _in.Press("Attack"); next = Time.time + 0.34f; } yield return null;
            }
            _in.move = Vector2.zero; f.Cut();
        }

        [UnityTest, Timeout(600000)] public IEnumerator D_Ciudad()
        {
            yield return Earth("crusader"); S.realms.Clear(); DayNight.SkipTo(11); var r = Realms.All.First(x => x.id == "aurelith"); RealmCity.Enter(r); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, "city"); WorldTests.Teleport(Hero, RealmCity.I.Plaza + new Vector2(-3f, -2.6f)); yield return new WaitForSeconds(5f); var f = Film.Roll("ciudad", 0.85f); float t0 = Time.time, turn = 0; Vector2 was = Hero.transform.position; while (Time.time - t0 < 6.5f) { if (Time.time > turn) { bool stuck = Vector2.Distance(was, Hero.transform.position) < 0.15f && Time.time - t0 > 0.3f; _in.move = stuck ? (_in.move == Vector2.right ? Vector2.down : Vector2.right) : Vector2.right; was = Hero.transform.position; turn = Time.time + 0.3f; } yield return null; } _in.move = Vector2.zero; f.Cut();
        }

        [UnityTest, Timeout(600000)] public IEnumerator E_Infierno()
        {
            yield return Earth("dark"); HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 25f, "hell"); yield return new WaitForSeconds(1f); HellDimension.Finish(); WorldTests.Teleport(Hero, HellDimension.StoneSpots.First() + Vector2.down * 3f); yield return new WaitForSeconds(3f); Hero.health.Init(900, 900); var foes = Foes(Hero.transform.position, "DemonAxe", "FlameSkull", "ScytheCultist", "Skeleton", "FlameSkull"); var f = Film.Roll("infierno"); yield return Fight(foes, 9f); f.Cut();
        }
    }
}
