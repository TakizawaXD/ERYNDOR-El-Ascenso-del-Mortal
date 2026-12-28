using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace WoodsGame.Tests
{
    /// <summary>The Void (2026-12-25): its map, its sky, its bridges and rifts, the seal, the clan, the six lords, the people and the way back.</summary>
    public class VoidTests
    {
        static PlayerController Hero => PlayerController.Current;
        Vector2 _gap;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1;
            _gap = VoidDimension.EventGap; VoidDimension.EventGap = new Vector2(9999, 9999); VoidDimension.LampUntil = 0; yield return null;
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            VoidDimension.EventGap = _gap; VoidDimension.LampUntil = 0; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; Sfx.BossMusic(false); BossHud.Hide(); yield return null;
        }
        static IEnumerator Earth() { SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 60f, "load"); yield return new WaitForSeconds(0.6f); Hero.health.Init(99999); }
        static IEnumerator Down()
        {
            yield return Earth(); VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "void"); yield return new WaitForSeconds(0.8f); Hero.health.Init(99999); VoidDimension.Finish(); Calm();
        }
        /// <summary>The next phenomenon only when the test asks.</summary>
        static void Calm() { VoidDimension.Begin(VoidDimension.Event.BlackAsh); VoidDimension.Finish(); }
        static void Quiet() { foreach (var e in EnemyController.Active.ToArray()) if (e && !e.isBoss) Object.Destroy(e.gameObject); }
        static Vector2 Open(bool dark = true)
        {
            foreach (var (_, at) in VoidDimension.Stones) for (int r = 6; r < 22; r++) for (int k = 0; k < 16; k++)
                    { float a = k * Mathf.PI / 8f; var q = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (Vector2.Distance(q, VoidDimension.Entry) > 12f && VoidDimension.Free(q, 1.4f) && (!dark || !VoidDimension.InLight(q))) return q; }
            Assert.Fail("no open ground"); return default;
        }
        static IEnumerator Go(Vector2 at) { WorldTests.Teleport(Hero, at); Hero.health.Init(99999); for (int i = 0; i < 40; i++) yield return null; }

        [Test]
        public void ArtAndSounds_AreAllThere()
        {
            var bad = new List<string>();
            foreach (var n in ("abismo portal puente puente_fantasma sello fisura piedra eco esfera estallido columna_vacio puas_vacio sombra_cruza gota_fragmento gota_meteoro arbol arbol2 arbol_ojo barco burbuja cadena campana casa_rota columna costillas cristal cristalito deriva deriva_grande espejo estandarte estatua farol grieta hierba hongo huesos jaula lapida lapida2 lapida3 mano monolito mundo muralla ojos piedrita puerta_rota raiz reloj roca_flotante silueta torre estrella sombrero nadie_antes relojera ultimo_preso").Split(' ')) if (PackFx.Frames("VoidFx/" + n).Length == 0) bad.Add("VoidFx/" + n);
            var txt = Resources.Load<TextAsset>("Void"); Assert.IsNotNull(txt); foreach (var l in txt.text.Replace("\r", "").Split('\n')) { var p = l.Split(' '); if (p[0] == "PROP" && PackFx.Frames("VoidFx/" + p[1]).Length == 0) bad.Add("prop " + p[1]); if (p[0] == "ORE" && (PackFx.Frames("VoidFx/ore_" + p[1]).Length < 2 || Array.IndexOf(CraftDB.GatherKinds, p[1]) < 0)) bad.Add("ore " + p[1]); if (p[0] == "ENEMY" && GameAssets.I.EnemyPrefab(p[1]) == null) bad.Add("enemy " + p[1]); }
            foreach (var s in "portal rift omen boss bolt shard whisper hum".Split(' ')) if (Resources.Load<AudioClip>("WorldAudio/sfx_void_" + s) == null) bad.Add("sfx " + s);
            foreach (var d in VoidDimension.Events) if (Resources.Load<AudioClip>("WorldAudio/amb_" + d.loop) == null) bad.Add("amb " + d.loop);
            foreach (var m in "residuo_entidad mineral_abismal esencia_vacio cristal_oscuridad fragmento_realidad nucleo_dimensional farol_bolsillo elixir_vacio ancla_vacio".Split(' ')) { if (CraftDB.Get(m) == null) bad.Add("mat " + m); if (Resources.Load<Texture2D>("Icons2/" + m) == null) bad.Add("icon " + m); }
            foreach (var l in VoidLords.All) { if (GameAssets.I.EnemyPrefab(l.type) == null) bad.Add("lord " + l.type); if (ItemDB.Get(l.weapon) == null) bad.Add("weapon " + l.weapon); if (Resources.Load<Texture2D>("Icons2/" + l.weapon) == null) bad.Add("icon " + l.weapon); foreach (var m in l.minions) if (GameAssets.I.EnemyPrefab(m) == null) bad.Add("minion " + m); }
            for (int j = 0; j < 6; j++) for (int i = 0; i < 8; i++) if (Resources.Load<Sprite>($"VoidGround/void_ground_{i}_{j}") == null) bad.Add($"ground {i},{j}");
            Assert.IsEmpty(bad, string.Join("; ", bad.Distinct()));
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Map_EveryRegion_IsBuiltAndWalkable()
        {
            yield return Down(); Assert.IsFalse(VoidDimension.NoFloor(VoidDimension.Entry)); Assert.IsFalse(HellDimension.Bounds.Overlaps(VoidDimension.Bounds), "Hell and the Void do not touch");
            foreach (var m in Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (m.GetUsedTilesCount() == 0) continue; m.CompressBounds(); var b = m.localBounds; Vector2 lo = m.transform.TransformPoint(b.min), hi = m.transform.TransformPoint(b.max); Assert.IsFalse(VoidDimension.Bounds.Overlaps(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y)), m.name + " lies in the Void"); }
            var stones = VoidDimension.Stones.ToList(); Assert.GreaterOrEqual(stones.Count, 8);
            foreach (var (id, at) in stones) { var q = at + Vector2.down * 1.2f; Assert.IsFalse(VoidDimension.NoFloor(q), "stone " + id); yield return Go(q); yield return new WaitForSeconds(0.5f); Assert.Less(Vector2.Distance(Hero.transform.position, q), 2f, "not pushed out of " + id); Assert.IsTrue(VoidDimension.Known(id[0]), "region " + id); Assert.Greater(VoidDimension.ChunksLoaded, 0); }
            Assert.AreEqual(8, VoidDimension.KnownCount); foreach (char r in "BACFMN") { Assert.IsNotNull(VoidDimension.Lair(r), "lair " + r); Assert.IsFalse(VoidDimension.NoFloor(VoidDimension.Lair(r).Value), "lair " + r); }
            Assert.AreEqual(3, VoidPerson.All.Count); Assert.IsNotNull(VoidDimension.MapTexture()); Assert.Less(VoidDimension.SectorsAwake, 40, "far sectors sleep");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EveryPhenomenon_StartsPeaksAndEnds()
        {
            yield return Down(); var at = Open(); foreach (var d in VoidDimension.Events)
            {
                yield return Go(at); Quiet(); VoidDimension.Begin(d.e); yield return null; Assert.AreEqual(d.e, VoidDimension.Now); Assert.Less(VoidDimension.Power, 0.3f, d.name + " gives a warning"); VoidDimension.Peak(); yield return new WaitForSeconds(2.4f); Hero.health.Init(99999);
                Assert.Greater(VoidDimension.Power, 0.9f, d.name); Assert.IsNotNull(VoidDimension.Loop); VoidDimension.Finish(); yield return null; Assert.AreEqual(VoidDimension.Event.None, VoidDimension.Now); Assert.IsTrue(GameManager.State.Has("void_ev_" + d.e), d.name);
            }
           
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator TheDark_EatsYou_AndALampSavesYou()
        {
            yield return Down(); yield return Go(Open()); Quiet(); VoidDimension.Begin(VoidDimension.Event.BlackAsh); VoidDimension.Peak(); yield return new WaitForSeconds(4f); Assert.IsFalse(VoidDimension.Lit); Assert.Greater(VoidDimension.Exposure, 0.25f);
            GameManager.State.Give("farol_bolsillo", 1); Assert.IsTrue(Hero.UseItem("farol_bolsillo"), "the lamp is lit"); float was = VoidDimension.Exposure; yield return new WaitForSeconds(1f); Assert.IsTrue(VoidDimension.Lit); Assert.Less(VoidDimension.Exposure, was);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Bridges_AppearWithTheSky_AndStayIfWalked()
        {
            yield return Down(); Assert.Greater(VoidDimension.BridgesTotal, 0); Assert.AreEqual(0, VoidDimension.BridgesOpen); VoidDimension.Begin(VoidDimension.Event.Fragments); VoidDimension.Peak(); yield return null; yield return null; Assert.AreEqual(VoidDimension.BridgesTotal, VoidDimension.BridgesOpen);
            var tiles = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(s => s.name == "Bridge" && s.transform.parent.name == "Void").ToList(); Assert.IsNotEmpty(tiles); Vector2 on = tiles[tiles.Count / 2].transform.position; yield return Go(on); Assert.IsFalse(VoidDimension.NoFloor(on)); Assert.IsTrue(GameManager.State.flags.Any(f => f.StartsWith("void_bridge_"))); VoidDimension.Finish(); yield return null; yield return null; Assert.AreEqual(1, VoidDimension.BridgesOpen, "only the one that was walked");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Rifts_JoinFarPlaces_BothWays()
        {
            yield return Down(); Assert.AreEqual(6, VoidDimension.Rifts.Count); foreach (var r in VoidDimension.Rifts.ToArray())
            { Assert.IsFalse(VoidDimension.NoFloor(r.to), "rift " + r.id); r.Interact(Hero); yield return WorldTests.Until(() => !GameManager.Transitioning && Vector2.Distance(Hero.transform.position, r.to) < 2f, 15f, "through " + r.id); Hero.health.Init(99999); }
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Seal_BreaksWithTheFourthGuardian()
        {
            yield return Down(); Assert.IsFalse(VoidDimension.SealOpen); foreach (char c in "BAC") GameManager.State.Set(VoidDimension.BossPrefix + c); VoidDimension.BreakSeal(); yield return null; Assert.IsFalse(VoidDimension.SealOpen);
            var at = VoidDimension.Lair('F').Value; yield return Go(at + Vector2.down * 5f); yield return WorldTests.Until(() => VoidDimension.Boss('F') != null, 6f, "the jailer"); var b = VoidDimension.Boss('F'); int bag = GameManager.State.InBag("nucleo_dimensional"); yield return null;
            for (int i = 0; i < 60 && b != null && !b.health.IsDead; i++) { Hero.health.Init(99999); b.health.Damage(new DamageInfo { amount = 9999999, source = Team.Player, sure = true }); yield return new WaitForSeconds(0.2f); }
            yield return WorldTests.Until(() => VoidDimension.SealOpen, 20f, "the seal"); Assert.IsTrue(VoidDimension.Down('F')); Assert.IsTrue(GameManager.State.Owns("vac_lanza"), "its spear"); Assert.Greater(GameManager.State.InBag("nucleo_dimensional"), bag);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Lords_EveryMoveEnds([Values(0, 1, 2, 3, 4, 5)] int who)
        {
            yield return Down(); var l = VoidLords.All[who]; var at = VoidDimension.Lair(l.r).Value; yield return Go(at + Vector2.down * 4.5f); yield return WorldTests.Until(() => VoidDimension.Boss(l.r) != null, 6f, l.name); yield return new WaitForSeconds(0.5f);
            var e = VoidDimension.Boss(l.r); var b = e.GetComponent<BossBrain>(); Assert.IsNotNull(b); Quiet(); e.health.Init(9999999); b.cooldown = 9999f; e.Alert(); yield return null; Assert.IsTrue(b.IsGiant); var spr = e.transform.Find("Sprite").GetComponent<SpriteRenderer>(); float end = Time.time + 24f; while (b.Busy && Time.time < end) { Hero.health.Init(99999); yield return null; }
            foreach (var m in BossBrain.VoidMovesOf(l.pattern.Substring(6)))
            {
                Assert.IsTrue(b.Force(m), m); yield return null; end = Time.time + 26f; float shot = Time.time + 1.4f; bool done = false; while (b.Busy && Time.time < end) { Hero.health.Init(99999); if (!done && Time.time > shot) { done = true; yield return WorldScreenshots.Shot($"vacio_{l.pattern.Substring(6)}_{m}"); } yield return null; }
                Assert.IsFalse(b.Busy, m + " never ends"); Assert.IsTrue(spr.enabled, m + " leaves it unseen"); Assert.IsTrue(e.GetComponent<Collider2D>().enabled, m + " collider"); Assert.IsFalse(VoidDimension.NoFloor(e.transform.position), m + " leaves it over the abyss"); Assert.IsFalse(VoidDimension.NoFloor(Hero.transform.position), m + " throws the hero into the abyss"); Quiet(); yield return Go(at + Vector2.down * 4.5f);
            }
            for (int i = 0; i < 60 && e != null && !e.health.IsDead; i++) { e.health.Damage(new DamageInfo { amount = 99999999, source = Team.Player, sure = true }); yield return new WaitForSeconds(0.2f); } Assert.IsTrue(e == null || e.health.IsDead, "it can die"); yield return new WaitForSeconds(1.5f); Assert.IsTrue(VoidDimension.Down(l.r));
           
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Echoes_Trade_AndForge_Work()
        {
            yield return Down(); var s = GameManager.State; int xp = s.level * 100000 + s.xp; yield return Go(VoidDimension.Stones.First().at + Vector2.down * 1.2f); yield return new WaitForSeconds(0.5f);
            var echo = Object.FindAnyObjectByType<VoidEcho>(); if (echo == null) foreach (var (_, at) in VoidDimension.Stones) { yield return Go(at + Vector2.down * 1.2f); yield return new WaitForSeconds(0.6f); echo = Object.FindAnyObjectByType<VoidEcho>(); if (echo) break; }
            Assert.IsNotNull(echo); echo.Interact(Hero); yield return null; Assert.AreEqual(1, VoidEcho.Read(s)); Assert.Greater(s.level * 100000 + s.xp, xp); WorldUI.CloseAll(); yield return null;
            var x = VoidPerson.Stock[0]; Assert.IsFalse(VoidPerson.Buy(x), "nothing for nothing"); foreach (var m in x.price) s.Give(m.id, m.n); int had = s.InBag(x.give); Assert.IsTrue(VoidPerson.Buy(x)); Assert.AreEqual(had + x.n, s.InBag(x.give)); foreach (var m in x.price) Assert.AreEqual(0, s.InBag(m.id), "paid " + m.id);
            Assert.IsFalse(VoidPerson.Make("vac_espada")); s.coins = 5000; foreach (var m in VoidLords.Cost) s.Give(m.id, m.n); Assert.IsTrue(VoidPerson.Make("vac_espada")); Assert.IsTrue(s.Owns("vac_espada")); Assert.AreEqual(5000 - VoidLords.Coins, s.coins); foreach (var p in VoidPerson.All.ToArray()) { p.Interact(Hero); yield return null; WorldUI.CloseAll(); yield return null; }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SavedAtAStone_YouComeBackToIt_AndCanLeave()
        {
            yield return Down(); var (id, at) = VoidDimension.Stones.First(z => z.id[0] == 'B'); yield return Go(at + Vector2.down * 1.2f); var w = Object.FindObjectsByType<VoidWaystone>(FindObjectsSortMode.None).First(q => q.id == id); w.Interact(Hero); yield return null; w.Rest(); yield return null;
            var back = SaveSystem.Load(); Assert.IsNotNull(back, "saved"); Assert.IsTrue(VoidDimension.ResumesHere(back)); GameManager.Continue(); yield return null; yield return WorldTests.Until(() => Hero != null && VoidDimension.PlayerInside && !GameManager.Transitioning, 60f, "back in the Void"); Assert.Less(Vector2.Distance(Hero.transform.position, at), 4f);
            yield return new WaitForSeconds(1f); VoidDimension.Exit(); yield return WorldTests.Until(() => !VoidDimension.PlayerInside && !GameManager.Transitioning, 20f, "out"); Assert.IsFalse(GameManager.State.Has(VoidDimension.InsideFlag)); Assert.IsFalse(Beyond.Inside); Assert.IsTrue(WorldInfo.Current.Walkable(Hero.transform.position), "on firm ground");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Gate_StandsBesideHell_AndOpensAtFifty()
        {
            yield return Earth(); yield return WorldTests.Until(() => VoidGate.Current != null, 20f, "the monument"); Assert.IsNotNull(HellGate.Current, "the gate of Hell is still there"); Vector2 g = VoidGate.Current.transform.position, front = g + Vector2.down * 1.8f; float d = Vector2.Distance(g, HellGate.Current.transform.position); Assert.Greater(d, 3f); Assert.Less(d, 27f); Assert.IsTrue(WorldInfo.Current.Walkable(front), "you can stand before it"); Debug.Log($"VACIO portal {g} infierno {(Vector2)HellGate.Current.transform.position}");
            var s = GameManager.State; Assert.IsFalse(VoidGate.CanOpen(s)); s.level = 49; Assert.IsFalse(VoidGate.CanOpen(s)); s.level = 50; Assert.IsTrue(VoidGate.CanOpen(s)); s.level = 1; s.Set(Souls.DevilFlag); Assert.IsTrue(VoidGate.CanOpen(s)); Quiet(); yield return Go(front); yield return new WaitForSeconds(1.5f); yield return WorldScreenshots.Shot("vacio_portal");
            VoidDimension.Enter(VoidGate.Current); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "in"); VoidDimension.Exit(); yield return WorldTests.Until(() => !VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "out"); Assert.Less(Vector2.Distance(Hero.transform.position, front), 2f, "back to the same gate");
        }

        /// <summary>An ordinary hero of that level (points shared out, a forged weapon) against everything that lives here.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Fights_AreFair([Values(50, 64, 78)] int level)
        {
            yield return Earth(); var s = GameManager.State; s.level = level; int pts = (level - 1) * s.Class.pointsPerLevel; s.str += pts * 3 / 10; s.vit += pts * 3 / 10; s.def += pts / 5; s.agi += pts / 10; s.dex += pts / 10; s.inventory.Add("inf_espada"); s.Equip("inf_espada"); Assert.AreEqual("inf_espada", s.weapon); for (int i = 0; i < 5; i++) s.Upgrade(s.weapon); s.RecalcHP(true); int life = s.maxHP;
            VoidDimension.Enter(null); yield return WorldTests.Until(() => VoidDimension.PlayerInside && !GameManager.Transitioning, 25f, "void"); VoidDimension.Finish(); Calm(); var seen = new System.Collections.Generic.HashSet<string>(); var bad = new System.Collections.Generic.List<string>();
            Debug.Log($"JUSTO nivel {level}: vida {life}, golpe {Balance.TypicalBlow}, armadura {s.Armor}");
            foreach (var at in VoidDimension.Stones.Select(z => z.at + Vector2.down * 1.2f).Concat(VoidLords.All.Select(l => VoidDimension.Lair(l.r).Value + Vector2.down * 5f)).ToArray())
            {
                yield return Go(at); yield return new WaitForSeconds(0.6f); foreach (var e in EnemyController.Active.ToArray())
                {
                    if (!e || e.ally || !VoidDimension.Contains(e.transform.position) || !seen.Add(e.typeId + e.rank)) continue; float hit = Mathf.Max(1, Mathf.Max(e.damage, e.rangedDamage) - s.Armor); var d = new DamageInfo { amount = (int)hit, source = Team.Enemy, attacker = e.transform }; hit = Balance.Bite(d, (int)hit, life);
                    float blows = e.maxHP / (float)Mathf.Min(Balance.TypicalBlow, Mathf.Max(1, Mathf.FloorToInt(e.maxHP * Balance.Share(e)))), fall = life / hit; Debug.Log($"JUSTO {level} {(e.isBoss ? "JEFE" : e.rank.ToString())} {e.displayName} nv{e.Level} vida {e.maxHP} golpes {blows:0.0} | pega {e.damage}/{e.rangedDamage} caes en {fall:0.0}");
                    if (fall < 3f || blows > (e.isBoss ? 160f : e.rank == EnemyRank.Normal ? 20f : 45f)) bad.Add($"{e.displayName} golpes {blows:0} caes {fall:0.0}");
                }
            }
            Assert.Greater(seen.Count, 10); Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        [Test]
        public void Hints_TellTheWay_AsTheHeroAdvances()
        {
            var s = PlayerState.NewCharacter("knight"); foreach (var id in "ilmaro clara ramiro galen elvira nico marta bartolo hassan ingrid halvar aurelio".Split(' ')) { Assert.IsNotNull(NpcDB.Get(id), id); Assert.IsTrue(PathHints.KnowsHell(id)); StringAssert.Contains("Monte Ceniza", PathHints.ToHell(s, id)); }
            StringAssert.Contains("Tienes 0", PathHints.ToHell(s, "ilmaro")); s.Set("boss_K"); s.Set("boss_Q"); StringAssert.Contains("Coloso", PathHints.ToHell(s, "nico")); StringAssert.Contains("ya no tiene sello", PathHints.ToHell(s, "nico")); s.Set("boss_F"); StringAssert.Contains("ofrécelas", PathHints.ToHell(s, "nico")); s.Set(Souls.HellOpenFlag); StringAssert.Contains("abierta", PathHints.ToHell(s, "nico"));
            foreach (var id in "mercader herrero virgilia soldado jardinera sepulturero nino capitan".Split(' ')) { s = PlayerState.NewCharacter("knight"); Assert.IsTrue(PathHints.Warns(id), id); StringAssert.Contains("nivel 50", PathHints.NotToAbyss(s, id)); s.level = 50; StringAssert.Contains("ya está abierto", PathHints.NotToAbyss(s, id)); s.Set(VoidDimension.EnteredFlag); StringAssert.Contains("faroles", PathHints.NotToAbyss(s, id)); }
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Frame_IsLight()
        {
            yield return Down(); float worst = 0; string where = ""; foreach (var (id, at) in VoidDimension.Stones) { yield return Go(at + Vector2.down * 1.2f); yield return new WaitForSeconds(0.6f); int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 1.5f) { n++; yield return null; } float ms = 1500f / Mathf.Max(1, n); if (ms > worst) { worst = ms; where = id; } }
            Debug.Log($"VACIO peor fotograma medio {worst:0.0} ms en {where}"); Assert.Less(worst, 33f);
        }

        [UnityTest, Category("Screenshots"), Timeout(600000)]
        public IEnumerator Shots_OfTheVoid()
        {
            yield return Down(); foreach (var (id, at) in VoidDimension.Stones) { yield return Go(at + Vector2.down * 1.5f); yield return new WaitForSeconds(3.2f); yield return WorldScreenshots.Shot("vacio_region_" + id); }
            var open = Open(); foreach (var d in VoidDimension.Events) { yield return Go(open); Quiet(); VoidDimension.Begin(d.e); VoidDimension.Peak(); yield return new WaitForSeconds(3.4f); Hero.health.Init(99999); yield return WorldScreenshots.Shot("vacio_cielo_" + d.e); VoidDimension.Finish(); yield return null; }
            foreach (var p in VoidPerson.All.ToArray()) { yield return Go((Vector2)p.transform.position + Vector2.down * 1.6f); yield return new WaitForSeconds(1f); yield return WorldScreenshots.Shot("vacio_gente_" + p.id); }
            foreach (var l in VoidLords.All) { yield return Go(VoidDimension.Lair(l.r).Value + Vector2.down * 4f); yield return new WaitForSeconds(0.7f); yield return WorldScreenshots.Shot("vacio_senor_" + l.r); }
        }
    }
}
