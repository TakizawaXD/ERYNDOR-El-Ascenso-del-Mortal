using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>The photographs of the web page (2026-12-28): the best of each part, several of each moment to choose from.
    /// Documentation/Screenshots/foto_*.png; Tools/web/fotos.py turns the chosen ones into webp.</summary>
    [Category("SiteShots")]
    public class WebShots
    {
        VirtualInput _in; static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_test_fotos"; SaveSystem.Delete(); GameInput.Source = _in = new VirtualInput(); SpawnDirector.Enabled = false; SeaLife.Force = 0.3f; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; SeaLife.Force = -1f; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }
        static IEnumerator Earth(string cls, int level) { var s = PlayerState.NewCharacter(cls); s.level = level; GameManager.State = s; SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); s.maxHP = s.hp = 900; Hero.health.Init(900, 900); yield return new WaitForSeconds(3f); }
        /// <summary>A photograph; without the HUD unless asked.</summary>
        static IEnumerator Photo(string n, bool hud = false, bool wide = false)
        {
            var off = new List<Canvas>(); if (!hud) foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; off.Add(c); } foreach (var pr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (pr.name == "prompt") pr.color = Color.clear; yield return WorldScreenshots.Shot("foto_" + n, wide ? 1920 : 1280, wide ? 1080 : 720); foreach (var c in off) if (c) c.enabled = true;
        }

        [UnityTest, Timeout(600000)] public IEnumerator Sea()
        {
            yield return Earth("samurai", 30); DayNight.SkipTo(17); var a = SeaPorts.Get("puerto"); var b = SeaPorts.Get("noxheim"); WorldTests.Teleport(Hero, a.at + a.dir * 1.2f); yield return new WaitForSeconds(1.5f); yield return Photo("puerto"); SeaVoyage.Begin(a, b, null); SeaVoyage.I.JumpTo(0.3f); yield return new WaitForSeconds(4f); yield return Photo("travesia"); yield return new WaitForSeconds(5f); yield return Photo("travesia_b"); var v = SeaVoyage.I;
            foreach (var k in new[] { "kraken", "serpiente", "tiburon", "ahogado", "medusa" })
            {
                v.Spawn(k, 4); yield return new WaitForSeconds(k == "kraken" ? 5f : 2.2f); for (int i = 0; i < 6; i++) { if (i % 2 == 1) { _in.Press("Attack"); yield return new WaitForSeconds(0.12f); } yield return Photo(k + "_" + i, i == 5); yield return new WaitForSeconds(k == "kraken" ? 0.9f : 0.62f); Hero.health.Init(900, 900); }
                for (int r = 0; r < 60 && v.Fighting; r++) { foreach (var f in v.Foes.ToArray()) if (f && !f.health.IsDead) f.health.Damage(new DamageInfo { amount = 99999, source = Team.Player, sure = true, direction = Vector2.up }); yield return new WaitForSeconds(0.2f); }
            }
        }

        [UnityTest, Timeout(600000)] public IEnumerator Capitals()
        {
            yield return Earth("blade", 25); foreach (var d in Realms.All) { S.realms.Clear(); foreach (int h in new[] { 11, 20 }) { DayNight.SkipTo(h); if (RealmCity.Here != d) { RealmCity.Enter(d); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, d.id); } var c = RealmCity.I; WorldTests.Teleport(Hero, c.Plaza + Vector2.down * 3.5f); yield return new WaitForSeconds(3.5f); yield return Photo("plaza_" + d.id + "_" + h); yield return new WaitForSeconds(2f); yield return Photo("plaza_" + d.id + "_" + h + "b"); } }
        }

        /// <summary>The capitals from further away, with their castle: day, dusk and night.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator Panoramas()
        {
            yield return Earth("blade", 25); foreach (var d in Realms.All)
            {
                S.realms.Clear(); DayNight.SkipTo(11); if (RealmCity.Here != d) { RealmCity.Enter(d); yield return WorldTests.Until(() => RealmCity.PlayerInside && !GameManager.Transitioning, 25f, d.id); } var c = RealmCity.I; var cam = Camera.main; float was = cam.orthographicSize;
                foreach (int h in new[] { 11, 18 }) { DayNight.SkipTo(h); foreach (var (n, off) in new[] { ("plaza", new Vector2(0, -1f)), ("castillo", new Vector2(0, 14f)) }) { WorldTests.Teleport(Hero, c.Plaza + off); yield return new WaitForSeconds(2f); cam.orthographicSize = was * 1.6f; yield return new WaitForSeconds(1.2f); yield return Photo($"vista_{d.id}_{n}_{h}", false, true); cam.orthographicSize = was; } }
            }
        }

        /// <summary>The small notices, as they are now: a level, a region, a mission, a toast.</summary>
        [UnityTest, Timeout(300000)] public IEnumerator Notices()
        {
            yield return Earth("knight", 5); yield return new WaitForSeconds(4f); int i = 0; foreach (var (a, b) in new[] { ("Nivel 6", "+6 puntos · tecla C"), ("Aurelith, la ciudad sagrada", ""), ("MISIÓN COMPLETADA: LEÑA PARA LA POSADA", "120 MONEDAS Y UNA POCIÓN") }) { UIRoot.TitleCard(a, b); yield return new WaitForSeconds(0.6f); yield return Photo("aviso_" + i++, true); yield return new WaitForSeconds(3f); } UIRoot.Toast("MAR EN CALMA · SEGUIMOS RUMBO", 3f); yield return new WaitForSeconds(0.6f); yield return Photo("aviso_" + i, true);
        }

        [UnityTest, Timeout(300000)] public IEnumerator Camp()
        {
            SceneManager.LoadScene("MainMenu"); yield return new WaitForSeconds(0.6f); yield return Photo("titulo", true); WorldTests.OpenClassSelect(); yield return WorldTests.Until(() => ClassSelect.Current != null, 3f, "camp"); var cs = ClassSelect.Current; yield return new WaitForSecondsRealtime(2f);
            foreach (var id in new[] { "knight", "samurai", "merc" }) { cs.Select(KnightClass.IndexOf(id)); yield return new WaitForSecondsRealtime(1.6f); yield return Photo("campamento_" + id, true); } cs.Show(ClassSelect.Page.Combos); yield return new WaitForSecondsRealtime(0.8f); yield return Photo("ficha_combos", true); cs.Select(KnightClass.IndexOf("mage")); cs.Show(ClassSelect.Page.Powers); yield return new WaitForSecondsRealtime(0.8f); yield return Photo("ficha_poderes", true); cs.Show(ClassSelect.Page.Sheet); yield return new WaitForSecondsRealtime(0.8f); yield return Photo("ficha_mago", true);
        }

        [UnityTest, Timeout(600000)] public IEnumerator Magic_Samurai() => Powers("samurai", Spellbook.BookOf);
        [UnityTest, Timeout(600000)] public IEnumerator Magic_Maga() => Powers("maga", Spellbook.BookOf);
        [UnityTest, Timeout(600000)] public IEnumerator Magic_Mago() => Powers("mage", Spellbook.BookOf);
        [UnityTest, Timeout(600000)] public IEnumerator Magic_Caballero() => Powers("knight", Spellbook.BookOf);
        /// <summary>In an open meadow, in spring, in the morning and from close up: in the village at dusk nothing could be seen.</summary>
        IEnumerator Powers(string cls, System.Func<PlayerState, SpellDef[]> of)
        {
            yield return Earth(cls, 30); S.worldSeed = 4; S.day = 1; S.clock = 600; var wi = WorldInfo.Current; Vector2 start = Hero.transform.position, home = start;
            for (float r = 30f; r < 90f && home == start; r += 3f) for (int k = 0; k < 24; k++) { var q = start + (Vector2)(Quaternion.Euler(0, 0, k * 15f) * Vector2.right) * r; bool ok = true; for (int i = 0; i < 15 && ok; i++) { var p = q + new Vector2(i % 5 - 1, i / 5 - 1) * 1.8f; ok = wi.Walkable(p) && Walker.Open(p, 0.4f); } if (ok) { home = q; break; } }
            WorldTests.Teleport(Hero, home); yield return new WaitForSeconds(4f); var cam = Camera.main; float was = cam.orthographicSize; Vector2[] off = { new Vector2(2f, 0.2f), new Vector2(3f, 1.3f), new Vector2(3.1f, -1.1f), new Vector2(4.1f, 0.3f) }; var foes = new List<EnemyController>(); int n = 0;
            foreach (var t in new[] { "Orc", "Goblin", "Skeleton", "Orc" }) { var pf = GameAssets.I.EnemyPrefab(t); if (pf == null) continue; var e = Object.Instantiate(pf, home + off[n], Quaternion.identity).GetComponent<EnemyController>(); n++; if (e) foes.Add(e); } yield return new WaitForSeconds(0.5f);
            foreach (var d in of(S))
            {
                for (int i = 0; i < foes.Count; i++) { if (!foes[i]) continue; WorldTests.WakeFrozen(foes[i]); foes[i].health.Init(9999); WorldTests.Teleport(foes[i], home + off[i]); }
                S.clock = 600; WorldTests.Teleport(Hero, home); Hero.health.Init(900, 900); Hero.RestoreStamina(); S.Mana = S.MaxMana; S.arrows = 30; S.spell = d.key; Hero.Face(Vector2.right); cam.orthographicSize = was * 0.72f; yield return new WaitForSeconds(0.1f); _in.Press("Special");
                for (int k = 1; k <= 3; k++) { yield return new WaitForSeconds(0.17f); yield return Photo(cls + "_" + d.key + "_" + k); } yield return new WaitForSeconds(2.2f);
            }
            cam.orthographicSize = was;
        }
    }
}
