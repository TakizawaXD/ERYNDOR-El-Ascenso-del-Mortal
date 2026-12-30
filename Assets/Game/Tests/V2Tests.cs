using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>v2.0: the fortresses, checked in the real world (and photographed).</summary>
    [Category("V2")]
    public class V2Tests
    {
        VirtualInput _in;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete();
            _in = new VirtualInput(); GameInput.Source = _in;
            GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false;
            Time.timeScale = 1;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true;
            GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1;
            yield return null;
        }

        static readonly Collider2D[] Buf = new Collider2D[16];
        static bool Free(Vector2 at)
        {
            int n = Physics2D.OverlapCircle(at, 0.28f, ContactFilter2D.noFilter, Buf);
            for (int i = 0; i < n; i++)
                if (Buf[i] != null && !Buf[i].isTrigger && Buf[i].GetComponentInParent<Actor>() == null) return false;
            return true;
        }

        /// <summary>Can you walk from a to b (half-cell steps) without leaving the box?</summary>
        static bool Path(Vector2 a, Vector2 b, Rect box)
        {
            var seen = new HashSet<Vector2Int>(); var q = new Queue<Vector2Int>();
            q.Enqueue(Vector2Int.zero); seen.Add(Vector2Int.zero);
            while (q.Count > 0)
            {
                var c = q.Dequeue(); Vector2 at = a + (Vector2)c * 0.5f;
                if ((at - b).sqrMagnitude < 0.6f) return true;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = c + d; Vector2 w = a + (Vector2)n * 0.5f;
                    if (seen.Contains(n) || !box.Contains(w)) continue;
                    seen.Add(n);
                    if (Free(w)) q.Enqueue(n);
                }
            }
            return false;
        }

        /// <summary>Every stairs and cave exit is walked into on foot: nothing solid may stand in the way.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator Exits_CanBeWalkedThrough()
        {
            yield return World(); yield return new WaitForSeconds(1f);
            var p = PlayerController.Current; var bad = new List<string>(); int n = 0;
            foreach (var g in MapGate.All.ToArray())
            {
                if (g.id.EndsWith(":IN") || g.toMap != "World") continue;
                var to = MapGate.Find(g.toGate); if (to == null) { bad.Add(g.id + " leads nowhere"); continue; }
                foreach (var e in EnemyController.Active.ToArray()) if (e != null) e.gameObject.SetActive(false);
                p.health.Init(9999, 9999); WorldTests.Teleport(p, g.arrival); yield return new WaitForSeconds(0.15f);
                MapGate.BlockUntil = 0; bool gone = false; Vector2 last = p.transform.position;
                for (float t = Time.time + 4f; Time.time < t && !gone;)
                {
                    last = p.transform.position; Vector2 d = (Vector2)g.transform.position - last;
                    _in.move = Mathf.Abs(d.x) > 0.25f ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y));
                    yield return null; gone = GameManager.Transitioning;
                }
                _in.move = Vector2.zero;
                if (!gone) { bad.Add($"{g.id}: stuck at {last}, the gate is at {(Vector2)g.transform.position}"); continue; }
                for (float t = Time.time + 5f; Time.time < t && GameManager.Transitioning;) yield return null;
                if (Vector2.Distance(p.transform.position, to.arrival) > 3f) bad.Add($"{g.id}: came out at {p.transform.position}, not {to.arrival}");
                n++;
            }
            Debug.Log($"V2 exits: {n} walked through"); Assert.Greater(n, 70); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>Stand on the spikes, the fire and the saws: they take life, whatever the armour.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Traps_Hurt()
        {
            yield return World(); yield return new WaitForSeconds(1f);
            var p = PlayerController.Current; var bad = new List<string>();
            var all = Object.FindObjectsByType<CastleTrap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var old = all.Where(t => t.name.StartsWith("spike_anim")).ToList(); if (old.Count != 3) bad.Add("catacomb spikes: " + old.Count);
            var pick = old.Concat(all.OfType<SpikeTrap>().Where(t => t.name == "SpikeTrap").Where((t, i) => i % 700 == 0)).Concat(all.OfType<FireJet>().Take(2)).Concat(all.OfType<SawBlade>().Take(2)).ToList();
            foreach (var t in pick)
            {
                p.health.Init(100, 100); bool hurt = false;
                for (float end = Time.time + 9f; Time.time < end && !hurt;)
                {
                    foreach (var e in EnemyController.Active.ToArray()) if (e != null) e.gameObject.SetActive(false);
                    WorldTests.Teleport(p, (Vector2)t.transform.position + (t is SpikeTrap ? Vector2.zero : Vector2.up * 0.4f));
                    yield return null; hurt = p.health.hp < 95;
                }
                Debug.Log($"V2 trap {t.name} at {t.transform.position}: {100 - p.health.hp}"); if (!hurt) bad.Add($"{t.name} at {t.transform.position} does nothing");
            }
            if (old.Count > 0) { WorldTests.Teleport(p, (Vector2)old[0].transform.position + Vector2.right * 1.2f); yield return new WaitForSeconds(1f); yield return WorldScreenshots.Shot("v2_trap_spikes"); }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>Arrows, burning ones too, stop at the trees and leave them and the bushes as they were; crates still break.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Arrows_SpareTheWoods()
        {
            yield return World(); yield return new WaitForSeconds(1f);
            var p = PlayerController.Current; var a = GameAssets.I; var bad = new List<string>();
            var trees = Object.FindObjectsByType<Choppable>(FindObjectsSortMode.None).Where(c => c.kind == Choppable.Kind.Tree && !c.Down && WorldInfo.Current.TownAt(c.transform.position) == null)
                .OrderBy(c => (c.transform.position - p.transform.position).sqrMagnitude).Skip(20).Take(6).ToList();
            foreach (var t in trees)
            {
                Vector2 c = t.GetComponent<Collider2D>().bounds.center; WorldTests.Teleport(p, c + Vector2.left * 2.5f); yield return new WaitForSeconds(0.3f);
                for (int i = 0; i < 6; i++)
                {
                    var ar = Projectile.Fire(a.arrowPrefab, c + Vector2.left * 1.1f, Vector2.right, 12f, 50, Team.Player, p.transform); ar.element = i % 2 == 0 ? Element.Fire : Element.None;
                    yield return new WaitForSeconds(0.25f);
                }
                if (t == null || t.Down) bad.Add("an arrow felled " + c); else if (t.GetComponent<TreeFire>() != null) bad.Add("an arrow lit " + c);
            }
            if (Object.FindObjectsByType<TreeFire>(FindObjectsSortMode.None).Length > 0) bad.Add("a wood is burning");
            var all = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None);
            foreach (var plant in new[] { true, false })
            {
                var b = all.First(x => x != null && x.hits == 1 && x.GetComponent<Collider2D>() != null && (plant ? x.Plant : x.name == "Crate" || x.name == "Barrel"));
                Vector2 c = b.GetComponent<Collider2D>().bounds.center; WorldTests.Teleport(p, c + Vector2.down * 3f); yield return new WaitForSeconds(0.3f);
                Projectile.Fire(a.arrowPrefab, c + Vector2.left * 0.8f, Vector2.right, 12f, 50, Team.Player, p.transform); yield return new WaitForSeconds(0.3f);
                bool gone = b == null || b.Broken; if (gone == plant) bad.Add(plant ? "an arrow broke a plant" : "an arrow no longer breaks a crate");
            }
            if (GameObject.Find("GuideArrow") != null || GameObject.Find("GuideBeacon") != null) bad.Add("the yellow arrow is still there");
            Assert.AreEqual(6, trees.Count); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Castles_AreFortressesYouCrossOnFoot()
        {
            SceneManager.LoadScene("World");
            yield return new WaitForSeconds(2f);
            var p = PlayerController.Current; p.health.Init(9999, 9999);
            var bad = new List<string>();
            Assert.IsEmpty(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("CastleGate_")), "the old flat gatehouses are gone");
            foreach (var s in CastleKeeps.All)
            {
                WorldTests.Teleport(p, s.Gate + new Vector2(0, -7f));
                yield return new WaitForSeconds(1.2f);
                var gate = MapGate.Find($"Castle_{s.biome}:IN");
                if (gate == null || Vector2.Distance(gate.transform.position, s.Door) > 1.5f) bad.Add(s.biome + ": door not at the keep");
                var box = new Rect(s.Area.x - 4, s.Area.y - 6, s.Area.width + 8, s.Area.height + 6);
                Vector2 start = s.Gate + new Vector2(0, -5f), end = s.Door + new Vector2(0, -1f);
                if (!Path(start, s.Gate + new Vector2(0, 18.5f), box)) bad.Add(s.biome + ": no way through the passages");
                if (Path(start, end, box)) bad.Add(s.biome + ": the inner gate is not shut");
                // what the trial asks can be reached on foot
                var trial = Object.FindObjectsByType<CastleTrial>(FindObjectsSortMode.None).First(t => t.transform.parent.name == "Keep_" + s.biome);
                foreach (Transform n in trial.transform)
                    if ((n.GetComponent<TrialNode>() || n.GetComponent<Breakable>()) && !Path(start, (Vector2)n.position + new Vector2(0, -0.9f), box)) bad.Add(s.biome + ": out of reach " + n.name + " " + ((Vector2)n.position - s.Gate));
                int trees = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(t => s.Area.Contains(t.transform.position) && (t.GetComponent<Choppable>() || CastleKeeps.Scenery(t.transform)));
                if (trees > 0) bad.Add(s.biome + ": " + trees + " trees, plants or rocks inside");
                int foes = Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(e => s.Area.Contains(e.transform.position));
                if (foes < 25) bad.Add($"{s.biome}: only {foes} soldiers");
                var wi = WorldInfo.Current;
                int stuck = 0; yield return new WaitForSecondsRealtime(4.2f);
                for (float x = -16; x <= 16; x += 2) for (float y = -3; y <= 36; y += 2) if (!wi.Walkable(s.Gate + new Vector2(x, y))) stuck++;
                Debug.Log($"V2 castle {s.biome}: {foes} soldiers, {stuck} unwalkable cells, town {(wi.TownAt(s.Gate) != null)}");
                var cam = Camera.main; float size = cam.orthographicSize; var follow = cam.GetComponent<CameraFollow>();
                yield return WorldScreenshots.Shot("v2_castle_" + s.biome + "_gate");
                Time.timeScale = 0;
                if (follow) follow.enabled = false;
                var pp = cam.GetComponents<MonoBehaviour>().Where(m => m != null && m.enabled && m.GetType().Name.Contains("PixelPerfect")).ToArray();
                foreach (var m in pp) m.enabled = false;
                cam.orthographicSize = 26f; cam.transform.position = new Vector3(s.Gate.x, s.Gate.y + 22f, cam.transform.position.z);
                yield return WorldScreenshots.Shot("v2_castle_" + s.biome);
                // the trial done, the way to the keep is open
                Time.timeScale = 1; typeof(CastleTrial).GetMethod("Open", Priv).Invoke(trial, null); yield return new WaitForSeconds(0.7f);
                if (!CastleTrial.Passed(s.biome) || !Path(start, end, box)) bad.Add(s.biome + ": no way to the keep after the trial");
                cam.orthographicSize = size; foreach (var m in pp) m.enabled = true; if (follow) follow.enabled = true;
                Time.timeScale = 1;
            }
            _in.Press("Map"); yield return null; yield return null; yield return new WaitForSecondsRealtime(0.5f);
            yield return WorldScreenshots.Shot("v2_map");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        static readonly System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        /// <summary>Builds with the real rules (cost, room, save) at a place.</summary>
        internal static bool BuildAt(string id, Vector2 at)
        {
            var bm = BuildMode.I; var t = typeof(BuildMode); int n = GameManager.State.built.Count;
            t.GetField("_sel", Priv).SetValue(bm, System.Array.FindIndex(BuildMode.Pieces, x => x.id == id)); t.GetField("_at", Priv).SetValue(bm, at);
            t.GetMethod("Build", Priv).Invoke(bm, null);
            return GameManager.State.built.Count > n;
        }

        static IEnumerator World()
        {
            SceneManager.LoadScene("World"); yield return new WaitForSeconds(2f);
            PlayerController.Current.health.Init(9999, 9999); GameManager.State.signsTold = true;
        }

        /// <summary>Open country, with the trees felled as a settler would.</summary>
        internal static Vector2 Meadow(PlayerController p)
        {
            var wi = WorldInfo.Current;
            for (int i = 0; i < 4000; i++)
            {
                var c = new Vector2(Mathf.Round(p.transform.position.x + Mathf.Cos(i * 2.4f) * (6 + i * 0.03f)), Mathf.Round(p.transform.position.y + Mathf.Sin(i * 2.4f) * (6 + i * 0.03f)));
                bool ok = true;
                for (int x = -7; x <= 7 && ok; x++) for (int y = -7; y <= 8 && ok; y++) { var w = c + new Vector2(x, y); ok = wi.Walkable(w) && !Fishing.Water(w) && wi.TownAt(w) == null && CastleKeeps.Near(w) == null; }
                if (!ok) continue;
                var land = new List<GameObject>();
                foreach (var h in Physics2D.OverlapBoxAll(c, new Vector2(16, 17), 0))
                {
                    if (h.GetComponentInParent<Actor>() != null) continue;
                    if (h.GetComponentInParent<Choppable>() == null && !CastleKeeps.Scenery(h.transform)) { if (!h.isTrigger) { ok = false; break; } continue; }
                    land.Add(h.gameObject);
                }
                if (!ok) continue;
                foreach (var g in land) g.SetActive(false);
                return c;
            }
            return Vector2.zero;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Base_IsBuiltFarmedSavedAndStillThere()
        {
            yield return World();
            var p = PlayerController.Current; var wi = WorldInfo.Current; var s = GameManager.State;
            // the bag has a limit; a chest is what adds room
            s.bag.Clear(); s.stash.Clear(); int given = 0;
            foreach (var m in CraftDB.Mats) if (s.Take(m.id, 1) > 0) given++;
            Assert.AreEqual(PlayerState.BagSlots, given, "the bag takes only its slots");
            Assert.AreEqual(0, s.StoreSlots, "no chest, no storage");
            s.bag.Clear();
            Vector2 at = Meadow(p);
            Assert.AreNotEqual(Vector2.zero, at, "a clear meadow");
            WorldTests.Teleport(p, at + new Vector2(0, -4f)); yield return new WaitForSeconds(0.6f);
            var fail = new List<string>();
            void Put(string id, float x, float y)
            {
                var pc = System.Array.Find(BuildMode.Pieces, q => q.id == id); if (pc == null) { fail.Add("no piece " + id); return; }
                foreach (var (mat, n) in pc.cost) s.Give(mat, n);
                if (!BuildAt(id, at + new Vector2(x, y))) fail.Add("could not build " + id + " at " + x + "," + y);
            }
            string floor = BuildMode.Pieces.First(q => q.id.StartsWith("suelo")).id, wall = BuildMode.Pieces.First(q => q.id.StartsWith("pared")).id;
            for (int x = -2; x <= 2; x += 2) for (int y = 0; y <= 2; y += 2) Put(floor, x, y);
            for (int x = -2; x <= 2; x += 2) Put(wall, x, 4);
            Put("baul", 2f, 2.5f); Put("huerto", 4f, -1f);
            Assert.IsEmpty(fail, string.Join("\n", fail));
            Assert.AreEqual(PlayerState.ChestSlots, s.StoreSlots, "one chest, sixteen slots");
            // sow, wait, harvest
            var plot = Object.FindObjectsByType<BuiltSpot>(FindObjectsSortMode.None).First(b => b.data.kind == "huerto");
            plot.data.data = "trigo"; plot.data.t = Homestead.Now - 5000; Assert.AreEqual(3, Homestead.Stage(plot.data), "ripe"); yield return new WaitForSeconds(2.3f);
            yield return WorldScreenshots.Shot("v2_base");
            int wheat = s.InBag("trigo"); typeof(BuiltSpot).GetMethod("Farm", Priv).Invoke(plot, null); yield return new WaitForSeconds(0.3f);
            Assert.Greater(s.InBag("trigo"), wheat, "the harvest is in the bag"); Assert.AreEqual(1, s.harvests);
            int built = s.built.Count;
            // leave without saving anything else: everything is on disk
            var disk = SaveSystem.Load(); Assert.IsNotNull(disk, "saved"); Assert.AreEqual(built, disk.built.Count, "every piece on disk");
            GameManager.State = disk; yield return World();
            Assert.AreEqual(built, Object.FindObjectsByType<BuiltSpot>(FindObjectsSortMode.None).Length, "the base stands after loading");
        }

        /// <summary>Each trial, done the way a player would: use, break, defeat, run.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Trials_CanBeWon()
        {
            yield return World(); var p = PlayerController.Current; var bad = new List<string>();
            foreach (var s in CastleKeeps.All)
            {
                WorldTests.Teleport(p, s.Gate + new Vector2(0, 17f)); yield return new WaitForSeconds(1f);
                var t = Object.FindObjectsByType<CastleTrial>(FindObjectsSortMode.None).First(x => x.transform.parent.name == "Keep_" + s.biome);
                var nodes = t.GetComponentsInChildren<TrialNode>().Where(n => n.name != "ask").ToList();
                if (s.biome == 'c') { var order = (int[])typeof(CastleTrial).GetField("_order", Priv).GetValue(t); nodes = order.Select(i => nodes.First(n => n.index == i)).ToList(); }
                foreach (var n in nodes) { if (CastleTrial.Passed(s.biome)) bad.Add(s.biome + ": open too soon"); n.Interact(p); yield return null; }
                foreach (var b in t.GetComponentsInChildren<Breakable>()) for (int i = 0; i < 9 && b && !b.Broken; i++) { b.Break(); yield return new WaitForSeconds(0.22f); }
                if (s.biome == 'f') { yield return new WaitForSeconds(0.5f); WorldTests.Teleport(p, s.Gate + new Vector2(0, 22f)); }
                for (float w = 0; w < 24f && !CastleTrial.Passed(s.biome); w += 0.5f)
                {
                    if (s.biome == 'a' || s.biome == 'i') foreach (var e in EnemyController.Active.ToArray()) if (e != null && s.Area.Contains(e.transform.position)) e.health.Damage(new DamageInfo { sure = true, amount = 999999, source = Team.Player, element = Element.Holy });
                    yield return new WaitForSeconds(0.5f);
                }
                if (!CastleTrial.Passed(s.biome)) bad.Add(s.biome + ": the trial cannot be won");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>The ten lords have their own fight; two of them are fought through the three phases.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Lords_FightInThreePhases()
        {
            yield return World(); var p = PlayerController.Current; var bad = new List<string>(); p.health.SetInvulnerable(true);
            Vector2 at = Meadow(p); WorldTests.Teleport(p, at + Vector2.down * 3f); yield return new WaitForSeconds(0.6f);
            for (int k = 0; k < 10; k++)
            {
                string flag = "boss_K" + k; if (!LordBrain.Has(flag)) { bad.Add(flag + " has no fight"); continue; }
                WorldTests.Teleport(p, at + Vector2.down * 3f);
                var e = Object.Instantiate(GameAssets.I.EnemyPrefab("Orc"), at, Quaternion.identity).GetComponent<EnemyController>();
                e.spawned = true; e.isBoss = true; e.bossFlag = flag; e.displayName = flag; e.aggroRange = 30f; e.Setup(EnemyRank.Champion, 1, false); e.health.Init(3000); e.name = "Lord" + k;
                var l = e.gameObject.AddComponent<LordBrain>();
                yield return null; yield return null; int life = e.maxHP = 3000; e.health.Init(life);
                for (int ph = 0; ph < 3; ph++)
                {
                    e.health.hp = ph == 0 ? life : ph == 1 ? life / 2 : life / 5; int cast = l.Cast;
                    for (float t = 0; t < 9f && (l.Phase < ph || l.Cast < cast + 1); t += 0.25f) yield return new WaitForSeconds(0.25f);
                    if (l.Phase != ph) bad.Add($"{flag}: phase {l.Phase}, not {ph} (engaged {e.Engaged})"); else if (l.Cast < cast + 1) bad.Add($"{flag}: no attack in phase {ph}");
                    if (ph == 2) { yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot("v2_lord_" + k); }
                }
                if (e != null) Object.Destroy(e.gameObject);
                yield return new WaitForSeconds(0.2f);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>A base with beds draws people, they work, and it holds a siege with towers and stakes.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Settlers_And_Siege()
        {
            yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>(); s.level = 10;
            Vector2 at = Meadow(p); Assert.AreNotEqual(Vector2.zero, at); WorldTests.Teleport(p, at); yield return new WaitForSeconds(0.6f);
            void Put(string id, float x, float y)
            {
                var pc = System.Array.Find(BuildMode.Pieces, q => q.id == id); if (pc == null) { bad.Add("no piece " + id); return; }
                foreach (var (mat, n) in pc.cost) { s.bag.Clear(); } foreach (var (mat, n) in pc.cost) s.Give(mat, n);
                if (!BuildAt(id, at + new Vector2(x, y))) bad.Add("could not build " + id + " at " + x + "," + y);
            }
            for (int i = 0; i < 5; i++) { Put("empalizada", -4 + i * 2, 5f); if (i != 2) Put("empalizada", -4 + i * 2, -5f); }
            Put("torre_flechas", -4f, 1f); Put("torre_flechas", 4f, 1f); Put("estacas", 0f, -5.4f); Put("campana", 2f, -2f); Put("baul", -2f, 3f); Put("mueble_bed_single", 1f, 3f); Put("mueble_bed_single", 3f, 3f);
            if (!HomeBase.Exists) bad.Add("twelve pieces are not a base"); if (HomeBase.Beds != 2) bad.Add("beds " + HomeBase.Beds);
            foreach (var t in Settlers.Trades) foreach (var (mat, n) in t.daily) if (CraftDB.Get(mat) == null || CraftDB.Get(mat).id != mat) bad.Add(t.id + " makes " + mat + ", which does not exist");
            // somebody comes, stays and works
            for (int d = 0; d < 2; d++) { s.day++; s.settlerDay = s.day - 1; Settlers.Morning(s); if (s.guest == "") { bad.Add("nobody came on day " + s.day); break; } if (d == 0) { yield return new WaitForSeconds(2.5f); if (Settlers.All.Count == 0) bad.Add("the guest is not there"); } Settlers.Accept(s.guest); }
            if (s.guest != "") bad.Add("a guest without a bed"); s.stash.Clear(); s.settlerDay = s.day; s.day++; Settlers.Morning(s);
            if (!s.stash.Exists(i => i.id == "lena")) bad.Add("the woodcutter left nothing: " + string.Join(",", s.settlers));
            yield return new WaitForSeconds(2.5f); if (Settlers.All.Count != 2) bad.Add("neighbours in sight: " + Settlers.All.Count);
            yield return WorldScreenshots.Shot("v2_settlers");
            // the siege
            int coins = s.coins, built = s.built.Count; Siege.I.Begin(); yield return new WaitForSeconds(6f);
            if (!Siege.On) bad.Add("no siege"); yield return WorldScreenshots.Shot("v2_siege");
            int hurt = 0; for (float t = 0; t < 14f; t += 0.5f) { hurt = Mathf.Max(hurt, EnemyController.Active.Count(e => e != null && e.health.hp < e.health.maxHP)); yield return new WaitForSeconds(0.5f); }
            if (hurt == 0) bad.Add("the towers hurt nobody");
            for (float t = 0; t < 60f && Siege.On; t += 0.5f)
            {
                foreach (var e in EnemyController.Active.ToArray()) if (e != null && ((Vector2)e.transform.position - at).sqrMagnitude < 900f) e.health.Damage(new DamageInfo { sure = true, amount = 999999, source = Team.Player, element = Element.Holy });
                yield return new WaitForSeconds(0.5f);
            }
            if (Siege.On || s.siegesWon != 1 || s.coins <= coins) bad.Add($"siege not won: wave {Siege.I.Wave}, won {s.siegesWon}"); if (s.built.Count != built) bad.Add("something was destroyed");
            var disk = SaveSystem.Load(); if (disk == null || disk.settlers.Count != 2 || disk.siegesWon != 1) bad.Add("neighbours or sieges not saved");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Mounts_RunAndLetYouDown()
        {
            yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>();
            Vector2 at = Meadow(p); WorldTests.Teleport(p, at + Vector2.left * 4f); yield return new WaitForSeconds(0.6f);
            Mount.Toggle(p); if (Mount.Riding) bad.Add("riding without a mount");
            foreach (var d in Mount.All)
            {
                if (SouthLands.Art("Pets/" + d.id + "_mount_anim_48x40").Length != 6) { bad.Add(d.id + ": frames"); continue; }
                s.mounts.Add(d.id); s.mount = d.id; WorldTests.Teleport(p, at + Vector2.left * 5f); yield return new WaitForSeconds(0.3f);
                float body = p.BodyRenderer.transform.localPosition.y; Mount.Toggle(p); yield return null; if (!Mount.Riding) { bad.Add("cannot ride " + d.id); continue; }
                float x = p.transform.position.x; _in.move = Vector2.right; yield return new WaitForSeconds(0.9f);
                float ran = p.transform.position.x - x; yield return WorldScreenshots.Shot("v2_mount_" + d.id); _in.move = Vector2.zero;
                if (ran < d.speed * 0.6f) bad.Add($"{d.id} ran only {ran:0.0}");
                if (!Mount.Riding) bad.Add(d.id + " threw you"); else Mount.Toggle(p);
                yield return null; yield return null; if (Mount.Riding || Mathf.Abs(p.BodyRenderer.transform.localPosition.y - body) > 0.02f) bad.Add(d.id + ": not back on your feet");
            }
            // a blow sets you on foot
            Mount.Toggle(p); yield return null; p.health.SetInvulnerable(false); p.health.Damage(new DamageInfo { amount = 1, source = Team.Enemy }); yield return null; yield return null;
            if (Mount.Riding) bad.Add("still riding after a blow");
            Mount.Toggle(p); yield return new WaitForSeconds(0.7f); if (!Mount.Riding) Mount.Toggle(p); yield return null; _in.Press("Attack"); yield return null; yield return null; yield return null; if (Mount.Riding) bad.Add("fighting from the saddle");
            Mount.OpenShop(); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_mountshop"); WorldUI.CloseAll();
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>Each game has its own dungeons, and in all of them you can walk to the lair.</summary>
        [Test]
        public void Dungeons_ChangeWithEachWorld()
        {
            var bad = new List<string>(); SouthLands.Load(); Assert.Greater(SouthLands.Places.Count, 0);
            foreach (var p in SouthLands.Places)
            {
                var plans = new HashSet<string>();
                for (int seed = 1; seed <= 25; seed++)
                {
                    GameManager.State.worldSeed = seed * 7717; var (m, a, b) = SouthDungeon.Plan(p);
                    if (!SouthDungeon.Reaches(m, a, b)) bad.Add($"{p.id} seed {seed}: no way to the lair"); if (p.kind == "sewer" && SouthDungeon.SewerFault(p) is string f) bad.Add($"{p.id} seed {seed}: {f}");
                    plans.Add(string.Concat(m.Cast<char>()));
                    if (seed == 1) { GameManager.State.worldSeed = 5; SouthDungeon.Plan(p); GameManager.State.worldSeed = 7717; if (!plans.Contains(string.Concat(SouthDungeon.Plan(p).map.Cast<char>()))) bad.Add(p.id + ": the same world changes"); }
                }
                if (plans.Count < 24) bad.Add($"{p.id}: only {plans.Count} plans in 25 worlds");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>The empty throne, the epilogue, and the story again with the same hero and base; the album fills.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Endings_NewGamePlus_Album()
        {
            GameManager.State.worldSeed = 4242; yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>();
            // a dungeon from inside
            var pl = SouthLands.Places.First(x => x.kind != "castle"); var plan = SouthDungeon.Plan(pl); var lair = SouthLands.World(pl.inside.x + plan.boss.x, pl.inside.y + plan.boss.y + 4);
            WorldTests.Teleport(p, lair); yield return new WaitForSeconds(2.5f); yield return WorldScreenshots.Shot("v2_dungeon");
            if (!WorldInfo.Current.Walkable(lair)) bad.Add("the terrain does not match the plan");
            // the choices follow the deeds
            int Open() => Endings.All.Count(d => d.open(s));
            if (Open() != 2) bad.Add("endings open to a stranger: " + Open());
            for (int i = 0; i < 10; i++) s.Set("quest_c" + i); s.settlers.AddRange(new[] { "lenador|Iria", "minero|Goyo", "cocinero|Alba" }); for (int i = 0; i < 5; i++) s.npcs.Add(new NpcMemory { id = "t" + i, quest = 2 });
            if (Open() != 5) bad.Add("endings open to a hero: " + Open());
            s.Set(Souls.DevilFlag); s.Set("trial_a"); s.Set("chest_1_2"); s.level = 30; s.coins = 777; s.built.Add(new BuiltThing { kind = "baul", x = 1, y = 1 });
            if (!Endings.Pending(s)) bad.Add("the ending is not pending"); bool done = false; Endings.Offer(() => done = true);
            yield return new WaitForSecondsRealtime(2.5f); yield return WorldScreenshots.Shot("v2_ending_choice");
            if (WorldUI.TalkOptions != 5) bad.Add("options at the throne: " + WorldUI.TalkOptions);
            typeof(Endings).GetMethod("Close", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { Endings.Get("hogar") });
            yield return new WaitForSecondsRealtime(6f); yield return WorldScreenshots.Shot("v2_ending");
            for (int i = 0; i < 3; i++) { WorldUI.TalkMenu.Confirm(); yield return new WaitForSecondsRealtime(0.4f); }
            if (!done) bad.Add("the epilogue does not end"); if (s.ending != "hogar" || Endings.Pending(s)) bad.Add("the ending was not kept");
            GameManager.Victory(); yield return new WaitForSecondsRealtime(0.5f); yield return WorldScreenshots.Shot("v2_victory"); GameManager.KeepExploring();
            // the album
            foreach (var f in Homestead.Fish) Album.Note("pez", f); if (!s.Has("album_0")) bad.Add("a full page pays nothing"); PlayerState.AddTo(s.huntKills, "Orc", 12);
            for (int i = 0; i < Album.Pages.Length; i++) { if (Album.Page(i).Count == 0) bad.Add("empty page " + i); foreach (var c in Album.Page(i)) if (c.art == null) bad.Add("no picture: " + c.id); }
            WorldUI.OpenAlbum(0); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_album_fish"); WorldUI.OpenAlbum(2); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_album_foes"); WorldUI.OpenAlbum(4); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_album_ends"); WorldUI.CloseAll();
            // the story again
            int seed = s.worldSeed, built = s.built.Count, coins = s.coins; if (Ascension.Relic(s) != null) bad.Add("a relic in the first story");
            GameManager.NewGamePlus(); yield return new WaitForSeconds(3f); s = GameManager.State; p = PlayerController.Current;
            if (s.cycle != 1 || s.level != 30 || s.coins != coins || s.built.Count != built || s.settlers.Count != 3) bad.Add($"lost on the way: cycle {s.cycle}, level {s.level}, coins {s.coins}/{coins}, built {s.built.Count}, people {s.settlers.Count}");
            if (s.Has(Souls.DevilFlag) || s.Has("trial_a") || s.Has("chest_1_2") || s.Has("quest_c9")) bad.Add("the story did not start again"); if (s.worldSeed == seed || s.ending != "" || !s.endings.Contains("hogar")) bad.Add("seed or endings");
            if (Ascension.Relic(s) == null || !s.Class.CanUse(Ascension.Relic(s))) bad.Add("no relic for this hero"); for (int i = 0; i < 400; i++) if (Ascension.IsRelic(ItemDB.RollFor(s, Rarity.Common, Rarity.Legendary)?.id)) { bad.Add("a relic in a chest"); break; }
            if (!PlayerPrefs.HasKey(SaveSystem.Key + "_antes")) bad.Add("no copy of the finished game"); PlayerPrefs.DeleteKey(SaveSystem.Key + "_antes");
            var disk = SaveSystem.Load(); if (disk == null || disk.cycle != 1) bad.Add("the new story is not saved");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>Creatures grow with the hero and never past him (2026-12-26); from level 1 to 100 nobody falls at one blow, armour never makes you untouchable, and veterans show their trait.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Foes_GrowWithTheHero()
        {
            yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>(); var at = Meadow(p); WorldTests.Teleport(p, at); p.health.SetInvulnerable(true); var born = new Dictionary<string, (int, int)>();
            foreach (int lvl in new[] { 1, 10, 30, 60, 99 })
            {
                s.level = lvl; s.str = 5 + lvl; s.def = 3 + lvl; s.vit = 4 + lvl; s.dex = 3 + lvl; if (lvl >= 30) { s.weapon = "plus_sword"; s.armor = "plus_armor"; } s.RecalcHP(true); p.health.Init(s.maxHP);
                foreach (var type in new[] { "ImpSwarm", "Orc", "Skeleton" })
                {
                    var prefab = GameAssets.I.EnemyPrefab(type); if (prefab == null) { bad.Add("no prefab " + type); continue; }
                    var e = Object.Instantiate(prefab, at + Vector2.right * 6f, Quaternion.identity).GetComponent<EnemyController>(); yield return null; yield return null;
                    e.health.invulnerableAfterHit = 0; e.health.beforeDeath = null; e.enabled = false; yield return new WaitForSeconds(0.3f);
                    if (e.Level > lvl) bad.Add($"{type} is level {e.Level}, above the hero's {lvl}"); if (e.maxHP > Balance.LifeCap(false, EnemyRank.Normal) || e.damage > Balance.BlowCap(false, EnemyRank.Normal)) bad.Add($"{type} is harder than the hero at {lvl}: {e.maxHP}, {e.damage}"); if (born.TryGetValue(type, out var was) && e.maxHP < was.Item1 * 0.7f) bad.Add($"{type} does not grow: {was.Item1} -> {e.maxHP} at {lvl}"); if (!e.GetComponent<Veteran>()) born[type] = (e.maxHP, e.damage);
                    int blow = s.SwordDamage, hits = 0; e.health.Damage(new DamageInfo { amount = blow * 20, crit = true, source = Team.Player, proc = true }); if (e.health.IsDead) bad.Add($"{type} dies at one blow at level {lvl}");
                    e.health.Init(e.maxHP); while (!e.health.IsDead && hits < 60) { yield return null; if (e.health.Damage(new DamageInfo { amount = blow, source = Team.Player, proc = true })) hits++; }
                    Debug.Log($"V2 level {lvl}: {type} life {e.maxHP}, blow {blow}, falls in {hits}; hero {s.maxHP}, bites {Balance.Bite(new DamageInfo { source = Team.Enemy, attacker = e.transform }, 1, s.maxHP)}");
                    if (hits < 2 || hits > 12) bad.Add($"{type} at level {lvl}: {hits} blows"); if (e) Object.Destroy(e.gameObject);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                var e = Object.Instantiate(GameAssets.I.EnemyPrefab("Orc"), at + new Vector2(-4f + i * 2f, 2.2f), Quaternion.identity).GetComponent<EnemyController>(); int life = e.maxHP; Veteran.Make(e, (Veteran.Trait)i); e.enabled = false;
                if (!e.displayName.EndsWith(Veteran.Names[i])) bad.Add("no name for " + Veteran.Names[i]);
            }
            yield return new WaitForSeconds(0.6f); yield return WorldScreenshots.Shot("v2_veterans");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>No land has a level (2026-12-26): the same creature is as strong in the first valley as beside the volcano, and none is harder than the hero, new or grown.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Lands_HaveNoLevel()
        {
            yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>(); p.health.SetInvulnerable(true); var wi = WorldInfo.Current; var seen = new Dictionary<string, (int, int)>(); var log = new List<string>();
            var spots = new Dictionary<char, Vector2>(); for (int i = 0; i < 40000 && spots.Count < 9; i++) { var at = new Vector2(Random.Range(0f, 720f), Random.Range(-640f, 480f)); char r = wi.RegionAt(at); if ("abdefghRT>".IndexOf(r) >= 0 && !spots.ContainsKey(r) && wi.Walkable(at)) spots[r] = at; }
            Assert.GreaterOrEqual(spots.Count, 6);
            foreach (int level in new[] { 3, 25 }) foreach (var kv in spots) foreach (var type in new[] { "Orc", "Minotaur", "LavaGolem", "TitanCarne" })
            {
                s.level = level; string key = type + " " + level; var e = Object.Instantiate(GameAssets.I.EnemyPrefab(type), kv.Value, Quaternion.identity).GetComponent<EnemyController>(); e.enabled = true; yield return null; yield return null;
                if (e && (e.Level > level || e.maxHP > Balance.LifeCap(false, EnemyRank.Normal) || e.damage > Balance.BlowCap(false, EnemyRank.Normal))) bad.Add($"{key} is harder than the hero: {e.Level}, {e.maxHP}, {e.damage}");
                if (e && !e.GetComponent<Veteran>()) { if (!seen.TryGetValue(key, out var was)) { seen[key] = (e.maxHP, e.damage); log.Add($"{key}: fuerza {e.Level} vida {e.maxHP} golpe {e.damage} exp {e.xpReward} (golpe del heroe {Balance.TypicalBlow}, vida {s.maxHP})"); } else if (e.damage != was.Item2 || Mathf.Abs(e.maxHP - was.Item1) > was.Item1 * 0.2f + 1) bad.Add($"{key} in {kv.Key}: {was} -> {e.maxHP}, {e.damage}"); }
                if (e) Object.Destroy(e.gameObject);
            }
            Debug.Log("[Fuerza] " + string.Join("; ", log));
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>A doctor in every town; falling ill, getting worse, being cured; the eight errands and their recipes.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Doctors_Illness_Remedies()
        {
            yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>(); yield return new WaitForSeconds(1.5f);
            var towns = MapDB.Places.Where(t => t.kind == "town").ToList(); foreach (var t in towns) if (!Doctor.All.Exists(d => d.town == t.id)) bad.Add("no doctor in " + t.id); Debug.Log($"V2 doctors {Doctor.All.Count} in {towns.Count} towns");
            int n = 0; foreach (var d in Doctor.All.ToArray()) if (n < 4) { WorldTests.Teleport(p, (Vector2)d.transform.position + Vector2.down * 1.2f); yield return new WaitForSeconds(1.2f); yield return WorldScreenshots.Shot("v2_doctor_" + n++); }
            s.level = 20; s.coins = 5000; float speed = StatusFx.SpeedMul, heal = StatusFx.HealMul;
            foreach (var d in Illness.All)
            {
                if (HomeArt.Icon(d.remedy) == null) bad.Add("no icon " + d.remedy); if (!Illness.Catch(d.id, true) || !Illness.Has(d.id)) bad.Add("cannot catch " + d.id);
                if (StatusFx.Shown().Count == 0) bad.Add("not shown: " + d.id); s.Give(d.remedy, 1); Illness.Take(d.remedy); if (Illness.Any) bad.Add("not cured: " + d.id);
            }
            Illness.Catch("insolacion", true); float first = StatusFx.SpeedMul; if (first >= speed) bad.Add("sunstroke does nothing"); s.day += 1; s.clock += 10; float later = StatusFx.SpeedMul; if (later >= first) bad.Add("it does not get worse"); yield return new WaitForSeconds(0.5f); if (!Illness.Any) bad.Add("gone too soon");
            var doc = Doctor.All[0]; WorldTests.Teleport(p, (Vector2)doc.transform.position + Vector2.down * 1.2f); doc.Interact(p); yield return new WaitForSecondsRealtime(3f); yield return WorldScreenshots.Shot("v2_doctor_talk"); int coins = s.coins; WorldUI.TalkMenu.Confirm(); if (Illness.Any || s.coins >= coins) bad.Add("the doctor does not cure");
            // the errands
            for (int i = 0; i < Doctors.Jobs.Length; i++)
            {
                var j = Doctors.Jobs[i]; if (Doctors.Knows(j.recipe)) bad.Add("known too soon: " + j.recipe); Doctors.Accept(doc.town); if (Doctors.Finish(doc.town)) bad.Add("paid for nothing: " + j.title);
                s.kills += j.kills; s.eliteKills += j.elites; if (j.bring != null) foreach (var (id, k) in j.bring) { s.bag.RemoveAll(x => x.id == id); s.Give(id, k); }
                if (!Doctors.Finish(j.letter ? Doctor.All[1].town : doc.town)) bad.Add("cannot finish " + j.title); if (!Doctors.Knows(j.recipe) || CraftDB.RecipeFor(j.recipe) == null) bad.Add("no recipe " + j.recipe); if (!s.Has("quest_h" + i)) bad.Add("no reward " + j.title);
            }
            WorldUI.CloseAll(); s.docDay = -1; doc.Interact(p); yield return null; if (WorldUI.TalkOptions < 4) bad.Add("nothing to do at the doctor after the errands"); WorldUI.CloseAll();
            var disk = JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(s)); if (disk.docStep != 8) bad.Add("errands not saved");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>The same meadow through the year.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Seasons_ChangeTheLand()
        {
            GameManager.State.worldSeed = 4; yield return World(); var p = PlayerController.Current; var s = GameManager.State; var bad = new List<string>(); var at = Meadow(p); s.clock = 600;
            for (int i = 0; i < 4; i++)
            {
                s.day = 1 + i * Seasons.DaysEach; s.clock = 600; WorldTests.Teleport(p, at + new Vector2(3f, 0)); yield return new WaitForSeconds(4.5f); WorldTests.Teleport(p, at); yield return new WaitForSeconds(1.5f);
                if ((int)Seasons.Current != i) bad.Add($"day {s.day} is {Seasons.Current}"); if (HomeArt.One("planta_" + Seasons.Herb) == null || CraftDB.Get(Seasons.Herb) == null) bad.Add("no herb in " + Seasons.Current); if (SeasonGround.Current == null || SeasonGround.Current.Pieces == 0) bad.Add("nothing on the ground in " + Seasons.Current);
                yield return WorldScreenshots.Shot("v2_season_" + i);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Palette_Pets_Effects_Missions()
        {
            var bad = new List<string>();
            foreach (var kv in HeroLook.Garments)
            {
                if (kv.Value.Length > 10) bad.Add(kv.Key + ": more parts than rows");
                var all = kv.Value.SelectMany(g => g.colors).ToArray();
                if (all.Length > HeroLook.MaxPairs) bad.Add(kv.Key + ": " + all.Length + " colours");
                if (all.Distinct().Count() != all.Length) bad.Add(kv.Key + ": a colour in two parts: " + string.Join(",", all.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key)));
            }
            GameManager.State = PlayerState.NewCharacter("ranger"); yield return World();
            var p = PlayerController.Current; var s = GameManager.State;
            // every part in another colour
            var look = new Dictionary<string, LookEntry>(); int k = 0; var parts = HeroLook.For(s.Class.sprite);
            foreach (var g in parts) { look[g.id] = new LookEntry { garment = g.id, character = s.Class.sprite, h = k++ / (float)parts.Length, s = 0.75f, v = 0.7f }; }
            HeroLook.Store(s, s.Class.sprite, look); HeroLook.ApplyToPlayer(p);
            s.level = 40; float px = p.transform.position.x;
            foreach (var d in ExoticPets.All)
            {
                if (d.price < 1000) bad.Add(d.id + " is cheap");
                if (SouthLands.Art("Pets/" + d.id + "_anim_24x24").Length != 6) bad.Add(d.id + ": frames");
            }
            int n = 0; var row = new List<GameObject>();
            foreach (var d in ExoticPets.All)
            {
                var go = new GameObject("show"); go.transform.position = p.transform.position + new Vector3(-4.5f + 1.5f * n++, -2f); var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = SouthLands.Art("Pets/" + d.id + "_anim_24x24")[0]; sr.sortingOrder = 50; row.Add(go);
            }
            string[] fx = { "fire", "frost", "venom", "holy", "arcane", "legend" };
            for (int i = 0; i < fx.Length; i++) if (WeaponFx.Play(fx[i], (Vector2)p.transform.position + new Vector2(-5f + 2f * i, 2.6f), Color.white, 1.35f, 9f) == null) bad.Add("effect " + fx[i]);
            yield return new WaitForSeconds(0.32f);
            yield return WorldScreenshots.Shot("v2_pets_fx");
            foreach (var g in row) Object.Destroy(g);
            s.pets.Add("zorro"); s.pet = "zorro"; yield return new WaitForSeconds(1.6f);
            if (ExoticPet.Current == null) bad.Add("the pet does not come");
            WorldUI.OpenCustomize(); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_palette"); WorldUI.CloseAll();
            ExoticPets.OpenShop(); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_petshop"); WorldUI.CloseAll(); yield return null;
            // missions: a tale, and a place on the map when they have one
            foreach (var q in Quests.All.Where(q => q.id[0] == 'c'))
                if (string.IsNullOrEmpty(q.lore) || q.where?.Invoke(s) == null) bad.Add("mission " + q.id);
            foreach (var f in new[] { "boss_I", "boss_K", "boss_Q", "boss_F" }) if (QuestGuide.BossAt(f) == null) bad.Add("no way to " + f);
            QuestGuide.OpenList(); yield return new WaitForSecondsRealtime(0.4f); yield return WorldScreenshots.Shot("v2_missions"); WorldUI.CloseAll(); yield return null;
            // the seasons, photographed
            foreach (var day in new[] { 1, 3, 5, 7 }) { s.worldSeed = 4; s.day = day; s.clock = 720; yield return new WaitForSeconds(3.4f); yield return WorldScreenshots.Shot("v2_season_" + Seasons.Current); }
            // events are the world's own: another seed, another story
            string Story(int seed) => string.Join(",", Enumerable.Range(1, 12).Select(d => WorldEvents.Planned(seed, d, false) + "/" + WorldEvents.Planned(seed, d, true)));
            if (Story(11) == Story(12)) bad.Add("two worlds with the same story"); if (Story(11) != Story(11)) bad.Add("a world that changes its story");
            var ev = Object.FindAnyObjectByType<WorldEvents>();
            foreach (WorldEvents.Kind kind in System.Enum.GetValues(typeof(WorldEvents.Kind))) if (kind != WorldEvents.Kind.None) { ev.Begin(kind); yield return new WaitForSeconds(0.4f); }
            // fire burns a tree down by itself, and goes out
            var tree = Object.FindObjectsByType<Choppable>(FindObjectsSortMode.None).Where(t => t.kind == Choppable.Kind.Tree && !t.Down && WorldInfo.Current.TownAt(t.transform.position) == null && !WorldInfo.Current.Underground(t.transform.position)).OrderBy(t => Vector2.Distance(t.transform.position, p.transform.position)).First();
            WorldTests.Teleport(p, (Vector2)tree.transform.position + Vector2.down * 2f); yield return new WaitForSeconds(1f);
            TerrainFx.Ignite(tree.transform.position, 1.2f, 0); yield return null; yield return null;
            if (TerrainFx.Fires == 0) bad.Add("the tree does not burn");
            for (float t = 0; t < 90 && TerrainFx.Fires > 0; t += 1f) yield return new WaitForSeconds(1f);
            if (TerrainFx.Fires > 0) bad.Add("the fire never goes out");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
