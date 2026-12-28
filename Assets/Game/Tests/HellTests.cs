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
    /// <summary>The living Hell (2026-12-25): the map, the weather with its consequences, the shelters, the gear, the people, the giants, and the sea.</summary>
    public class HellTests
    {
        static PlayerController Hero => PlayerController.Current;
        Vector2 _gap;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1;
            _gap = HellDimension.EventGap; HellDimension.EventGap = new Vector2(9999, 9999); yield return null;
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            HellDimension.EventGap = _gap; SeaLife.Force = -1f; SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; Sfx.BossMusic(false); BossHud.Hide(); yield return null;
        }
        IEnumerator Down()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 30f, "load"); yield return new WaitForSeconds(0.6f); Hero.health.Init(9999);
            HellDimension.Enter(null); yield return WorldTests.Until(() => HellDimension.PlayerInside && !GameManager.Transitioning, 25f, "hell"); yield return new WaitForSeconds(1f); Hero.health.Init(9999); HellDimension.Finish();
        }
        /// <summary>A stretch of open dry ground, away from every roof.</summary>
        static Vector2 Open()
        {
            foreach (var at in HellDimension.StoneSpots) for (int r = 9; r < 20; r++) for (int k = 0; k < 16; k++) { float a = k * Mathf.PI / 8f; var q = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (!HellDimension.Covered(q, out _) && !HellDimension.InLava(q) && !HellDimension.InLava(q + Vector2.up) && Physics2D.OverlapCircle(q, 0.8f) == null && Vector2.Distance(q, HellDimension.Entry) > 16f) return q; }
            Assert.Fail("no open ground"); return default;
        }
        static void Quiet() { foreach (var e in EnemyController.Active.ToArray()) if (e && !e.isBoss) Object.Destroy(e.gameObject); }

        [Test]
        public void ArtAndSounds_AreAllThere()
        {
            foreach (var d in new[] { "fuego", "magma", "ceniza", "acido", "sangre", "hielo", "cristalito", "piedra", "brasa", "alma" }) { Assert.AreEqual(4, PackFx.Frames("HellFx/gota_" + d).Length, d); Assert.AreEqual(5, PackFx.Frames("HellFx/salpica_" + d).Length, d); }
            foreach (var d in new[] { "fuego", "magma", "ceniza", "acido", "sangre", "hielo", "chispa" }) Assert.AreEqual(8, PackFx.Frames("HellFx/charco_" + d).Length, d);
            foreach (var n in new[] { "niebla", "rayo", "desgarro", "torbellino", "ola_lava", "serpiente", "pedrusco", "esquirla", "refugio", "cueva", "cupula", "campana", "cadena", "volcan", "portal", "geiser", "fisura", "humo", "remolino", "ola", "tesoro", "alma" }) Assert.Greater(PackFx.Frames("HellFx/" + n).Length, 1, n);
            foreach (var n in new[] { "mercader", "herrero", "virgilia", "soldado", "jardinera", "sepulturero", "nino", "capitan" }) Assert.AreEqual(6, PackFx.Frames("HellFx/" + n).Length, n);
            foreach (var s in new[] { "discover", "magic", "stone_break", "hell_dragon", "hell_eruption", "hell_geyser", "hell_portal", "hell_rumble", "hell_thunder", "hell_pant", "hell_roof", "hell_plop", "hell_sizzle", "hell_wave", "sea_splash", "sea_wave" }) Assert.IsNotNull(Resources.Load<AudioClip>("WorldAudio/sfx_" + s), s);
            foreach (var d in HellDimension.Events) if (d.sky) Assert.IsNotNull(Resources.Load<AudioClip>("WorldAudio/amb_" + d.loop), d.name);
            foreach (var g in HellGear.All) { Assert.IsNotNull(CraftDB.Get(g.id), g.id); Assert.IsNotNull(HomeArt.Icon(g.id), g.id + " icon"); }
            foreach (var s in new[] { "HellLava", "HellGround", "HellRoof", "HellHaze", "WaterGround" }) { var sh = Resources.Load<Shader>(s); Assert.IsNotNull(sh, s); Assert.IsTrue(sh.isSupported, s); Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(sh), s); }
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Map_EveryRegion_BuildsAndIsDry()
        {
            yield return Down();
            foreach (var m in Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))   // nothing of the Earth may lie under Hell
            {
                if (m.GetUsedTilesCount() == 0) continue; m.CompressBounds(); var b = m.localBounds; Vector2 lo = m.transform.TransformPoint(b.min), hi = m.transform.TransformPoint(b.max);
                Assert.IsFalse(HellDimension.Bounds.Overlaps(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y)), m.transform.parent.name + "/" + m.name + " lies in Hell");
            } Assert.AreEqual(13, HellDimension.StoneSpots.Count); Assert.GreaterOrEqual(HellShelter.Spots.Count, 40); int i = 0;
            foreach (var at in HellDimension.StoneSpots) { var q = at + Vector2.down * 1.5f; Assert.IsFalse(HellDimension.InLava(q), "stone " + i); WorldTests.Teleport(Hero, q); Hero.health.Init(9999); yield return new WaitForSeconds(0.6f); Assert.IsTrue(HellDimension.PlayerInside); Assert.IsTrue(HellDimension.Known(HellDimension.Region), "region " + HellDimension.Region); i++; }
            Assert.AreEqual(13, "ABCDIJHEFKNMG".Count(HellDimension.Known)); Assert.Greater(HellPerson.All.Count, 0);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryPhenomenon_StartsPeaksAndEnds()
        {
            yield return Down(); var at = Open(); foreach (var d in HellDimension.Events)
            {
                SpawnDirector.Enabled = d.e == HellDimension.Event.Invasion || d.e == HellDimension.Event.LostSoul; Quiet(); WorldTests.Teleport(Hero, at); Hero.health.Init(9999); yield return null; Assert.IsTrue(HellDimension.Begin(d.e), "begins " + d.name); yield return null; Assert.AreEqual(d.e, HellDimension.Now); if (d.sky) { Assert.Less(HellDimension.Power, 0.4f, d.name + " gives a warning"); Assert.AreEqual("aviso", HellDimension.Stage); HellDimension.Peak(); }
                yield return new WaitForSeconds(2.2f); Hero.health.Init(9999); if (d.sky) { Assert.IsTrue(HellDimension.Raging, d.name + " rages"); if (d.rate > 3f) Assert.Greater(HellDimension.DropsAlive, 0, d.name + " falls"); }
                HellDimension.Finish(); yield return null; Assert.AreEqual(HellDimension.Event.None, HellDimension.Now, d.name + " ends");
            }
            
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Rain_HurtsInTheOpen_NotUnderARoof()
        {
            yield return Down(); foreach (var ev in new[] { HellDimension.Event.FireRain, HellDimension.Event.AcidRain })
            {
                var open = Open(); WorldTests.Teleport(Hero, open); yield return new WaitForSeconds(0.4f); Quiet(); HellDimension.Begin(ev); HellDimension.Peak(); Hero.health.Init(9999); yield return new WaitForSeconds(7f); Assert.Less(Hero.health.hp, 9999, ev + " hurts whoever stands in it"); Assert.Greater(HellDimension.Exposure, 0.2f);
                var roof = HellShelter.Spots.First(s => s.kind != "refugio"); WorldTests.Teleport(Hero, roof.at); yield return new WaitForSeconds(1.2f); Quiet(); Assert.IsTrue(HellDimension.Sheltered, "the cave covers"); yield return new WaitForSeconds(2.5f); foreach (var id in new[] { "corrosion", "asfixia", "congelacion", "electrocutado", "fiebre", "ponzona" }) StatusFx.Cure(Hero.health, id); Hero.health.Init(9999); yield return new WaitForSeconds(6f); Assert.AreEqual(9999, Hero.health.hp, "nothing gets in"); Assert.Less(HellDimension.Exposure, 0.1f); HellDimension.Finish(); yield return null;
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Temperature_RisesInTheWave_FallsInTheFrost()
        {
            yield return Down(); var at = Open(); WorldTests.Teleport(Hero, at); yield return null; HellDimension.Begin(HellDimension.Event.HeatWave); HellDimension.Peak(); yield return new WaitForSeconds(9f); Quiet(); Assert.Greater(HellDimension.Ambient, 80f); Assert.Greater(HellDimension.Heat, 0.03f); Assert.Greater(HellDimension.Body, 36.5f); Assert.Greater(HellDimension.ThirstMul, 1f);
            HellDimension.Finish(); yield return null; HellDimension.Begin(HellDimension.Event.IceStorm); HellDimension.Peak(); yield return new WaitForSeconds(14f); Assert.Less(HellDimension.Ambient, 0f); Assert.Greater(HellDimension.Chill, 0.01f); Assert.Greater(HellDimension.GroundCover.y, 0.1f, "frost lies on the ground");
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Gear_IsWornFromTheBag_OnePerPlace()
        {
            yield return Down(); var s = GameManager.State; foreach (var g in HellGear.All) s.Give(g.id, 1);
            Assert.IsTrue(HellGear.Toggle("eq_casco_magma")); Assert.AreEqual(0.5f, HellGear.Resist("fire"), 0.01f); HellGear.Toggle("eq_mascara_gas"); Assert.IsFalse(HellGear.Worn("eq_casco_magma"), "one on the head"); Assert.Greater(HellGear.Resist("gas"), 0.8f); HellGear.Toggle("eq_mascara_gas"); Assert.AreEqual(0f, HellGear.Resist("gas")); Assert.Greater(s.InBag("eq_mascara_gas"), 0, "it is not spent");
            WorldTests.Teleport(Hero, Open()); yield return null; int n = HellShelter.Count; s.Give("toldo", 1); Assert.IsTrue(Hero.UseItem("toldo")); yield return new WaitForSeconds(0.3f); Assert.Greater(HellShelter.Count, n); Assert.IsTrue(HellDimension.Sheltered);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator House_HidesTheHero_AndLetsHimOut()
        {
            yield return Down(); HellHouse h = null; foreach (var spot in HellDimension.StoneSpots) { WorldTests.Teleport(Hero, spot + Vector2.down); yield return new WaitForSeconds(0.5f); h = Object.FindAnyObjectByType<HellHouse>(); if (h) break; } Assert.IsNotNull(h, "a house"); Quiet(); yield return null;
            WorldTests.Teleport(Hero, (Vector2)h.transform.position + Vector2.down * 1.2f); yield return new WaitForSeconds(0.3f); Quiet(); yield return null; h.Interact(Hero); yield return new WaitForSeconds(0.8f); Assert.IsTrue(HellHouse.Inside); Assert.IsTrue(HellDimension.Sheltered);
            ((VirtualInput)GameInput.Source).move = Vector2.down; yield return new WaitForSeconds(0.5f); ((VirtualInput)GameInput.Source).move = Vector2.zero; Assert.IsFalse(HellHouse.Inside); Assert.IsTrue(Hero.GetComponentInChildren<SpriteRenderer>().enabled);
        }

        static readonly (string prefab, string[] moves)[] Bosses = { ("HellDragon", new[] { "breath", "fireballs", "meteors", "pass", "flight", "fissures", "cataclysm" }), ("HellTitan", new[] { "avalanche", "storm", "shards", "fault" }), ("HellGeneral", new[] { "axe", "leap", "charge", "fault", "banner", "whirl" }) };
        [UnityTest, Timeout(400000)]
        public IEnumerator Giants_EveryMoveEnds([Values(0, 1, 2)] int who)
        {
            yield return Down(); var g = Bosses[who]; var pf = GameAssets.I.EnemyPrefab(g.prefab); Assert.IsNotNull(pf, g.prefab); WorldTests.Teleport(Hero, Open()); yield return null; Quiet();
            var e = Object.Instantiate(pf, Hero.transform.position + Vector3.right * 4f, Quaternion.identity).GetComponent<EnemyController>(); e.isBoss = true; e.bossFlag = ""; e.activeAt = ActiveTime.Always; e.spawned = true; var b = e.GetComponent<BossBrain>(); yield return null; yield return null; e.health.Init(99999); b.cooldown = 9999f; e.Alert(); yield return null; Assert.IsTrue(b.IsGiant);
            foreach (var m in g.moves) { Assert.IsTrue(b.Force(m), m); yield return null; float end = Time.time + 24f; while (b.Busy && Time.time < end) { Hero.health.Init(9999); yield return null; } Assert.IsFalse(b.Busy, m + " never ends"); Assert.IsTrue(e.transform.Find("Sprite").GetComponent<SpriteRenderer>().enabled, m); Assert.IsTrue(e.GetComponent<Collider2D>().enabled, m); }
            e.health.Damage(new DamageInfo { amount = 9999999, source = Team.Player, sure = true }); yield return null; yield return null; Assert.IsTrue(e.health.IsDead);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Creatures_HideFromTheRain_AndComeBack()
        {
            yield return Down(); var at = Open(); WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(0.5f); Quiet(); yield return null; var e = Object.Instantiate(GameAssets.I.EnemyPrefab("ImpBlade"), at + Vector2.right * 7f, Quaternion.identity).GetComponent<EnemyController>(); e.spawned = true; e.activeAt = ActiveTime.Always; e.aggroRange = 0.1f; yield return null; e.health.Init(500);
            HellDimension.Begin(HellDimension.Event.AcidRain); HellDimension.Peak(); yield return new WaitForSeconds(4.5f); Assert.IsNotNull(e); var hide = e.GetComponent<HellHide>(); Assert.IsTrue(hide != null && hide.Under, "it goes to ground"); HellDimension.Finish(); yield return new WaitForSeconds(1f); Assert.IsNull(e.GetComponent<HellHide>()); Assert.IsTrue(e.GetComponentInChildren<SpriteRenderer>().enabled);
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Sea_IsAlive_AndTheStormBreaks()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null, 30f, "load"); yield return new WaitForSeconds(1f); Hero.health.Init(9999); Assert.IsNotNull(SeaLife.Current); Assert.AreEqual(1f, Shader.GetGlobalFloat("_WaterOn")); var wi = Object.FindAnyObjectByType<WorldInfo>(); Vector2? shore = null;
            char T(int x, int r) => r < 0 || r >= wi.terrainRows.Length || x < 0 || x >= wi.terrainRows[r].Length ? 'k' : wi.terrainRows[r][x];
            for (int r = wi.terrainRows.Length - 40; r > 40 && shore == null; r -= 3) for (int x = 20; x < 700; x += 3) if (T(x, r) == 'O' && WorldInfo.ShoreCell(T, x, r)) { shore = new Vector2(x + 0.5f, wi.height - 1 - r + 0.5f); break; }
            Assert.IsNotNull(shore, "a shore"); WorldTests.Teleport(Hero, shore.Value); yield return new WaitForSeconds(3f); yield return Scene("mar_calma"); SeaLife.Force = 1f; int waves = SeaLife.BigWaves; yield return new WaitForSeconds(9f); Assert.Greater(SeaLife.Storm, 0.8f); Assert.Greater(SeaLife.Current.Alive, 0, "waves"); yield return Scene("mar_tormenta"); Assert.Greater(SeaLife.BigWaves, waves, "a great wave"); var chest = SeaLife.Current.Wash(Hero.transform.position); Assert.IsNotNull(chest); int before = GameManager.State.InBag("perla_abisal"); chest.Interact(Hero); Assert.Greater(GameManager.State.InBag("perla_abisal"), before);
        }
        static IEnumerator Scene(string n) => WorldScreenshots.Shot(n);

        [UnityTest, Category("Screenshots"), Timeout(600000)]
        public IEnumerator Shots_OfTheLivingHell()
        {
            yield return Down(); int k = 0; foreach (var at in HellDimension.StoneSpots) { WorldTests.Teleport(Hero, at + Vector2.down * 1.5f); Hero.health.Init(9999); yield return new WaitForSeconds(1.2f); yield return Scene("infierno_region_" + HellDimension.Region); k++; }
            foreach (var kind in new[] { "refugio", "cueva", "cupula" }) { var sp = HellShelter.Spots.First(s => s.kind == kind); WorldTests.Teleport(Hero, sp.at); yield return new WaitForSeconds(0.6f); HellDimension.Begin(kind == "cupula" ? HellDimension.Event.AcidRain : kind == "cueva" ? HellDimension.Event.FireRain : HellDimension.Event.AshRain); HellDimension.Peak(); yield return new WaitForSeconds(3f); Hero.health.Init(9999); yield return Scene("clima_" + kind); HellDimension.Finish(); }
            var open = Open(); foreach (var ev in new[] { HellDimension.Event.FireRain, HellDimension.Event.MagmaRain, HellDimension.Event.AcidRain, HellDimension.Event.AshStorm, HellDimension.Event.Thunder, HellDimension.Event.Rift, HellDimension.Event.IceStorm, HellDimension.Event.BloodRain, HellDimension.Event.SoulTide, HellDimension.Event.Darkness, HellDimension.Event.CrystalRain, HellDimension.Event.PoisonFog })
            { WorldTests.Teleport(Hero, open); Quiet(); HellDimension.Begin(ev); HellDimension.Peak(); yield return new WaitForSeconds(4f); Hero.health.Init(9999); yield return Scene("clima_" + ev); HellDimension.Finish(); yield return null; }
            foreach (var id in new[] { "mercader", "herrero", "virgilia" }) { HellPerson p = null; foreach (var q in HellPerson.All) if (q && q.id == id) p = q; if (p == null) continue; WorldTests.Teleport(Hero, (Vector2)p.transform.position + Vector2.down * 1.6f); yield return new WaitForSeconds(1f); yield return Scene("gente_" + id); }
        }
    }
}
