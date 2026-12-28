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
    /// <summary>The living world (2026-12-25), checked in the real map and photographed (Documentation/Screenshots/vivo_*).</summary>
    [Category("Living")]
    public class LivingTests
    {
        VirtualInput _in;
        static PlayerState S => GameManager.State;
        static Vector2 Hero => PlayerController.Current.transform.position;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); _in = new VirtualInput(); GameInput.Source = _in;
            GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; IncidentLife.Force = true; Time.timeScale = 1; WeatherSystem.AutoCycle = false;
            SceneManager.LoadScene("World");
            yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && PlayerController.Current != null && Roads.Ready, 150f, "world and roads");
            yield return new WaitForSeconds(1f);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; IncidentLife.Force = false; WeatherSystem.AutoCycle = true; Living.Wet = 0;
            GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null;
        }

        static IEnumerator Go(Vector2 at, float wait = 2.5f)
        {
            for (int i = 0; i < 4; i++)
            {
                WorldTests.Teleport(PlayerController.Current, at); PlayerController.Current.health.Init(9999); yield return new WaitForSeconds(wait);
                if (Vector2.Distance(PlayerController.Current.transform.position, at) < 12f) yield break; Debug.Log($"VIVO go: {at} -> {PlayerController.Current.transform.position}");   // loading the world puts the hero back in its village
            }
        }
        static void Hour(int h) { S.clock = h * 60; }
        static IEnumerator Shot(string n) => WorldScreenshots.Shot("vivo_" + n);

        [UnityTest, Timeout(300000)]
        public IEnumerator TheWorld_GoesOn_WithoutTheHero()
        {
            var l = WorldSim.Life; Assert.AreEqual(10, l.towns.Count); Assert.GreaterOrEqual(Roads.Count, 6, "roads between towns"); int most = 0; var kinds = new HashSet<string>(); float dear = 0, cheap = 9;
            for (int d = 0; d < 24; d++)
            {
                WorldSim.Run(24); most = Mathf.Max(most, l.parties.Count); foreach (var i in l.incidents) kinds.Add(i.kind); foreach (var n in l.news) kinds.Add("n_" + n.kind);
                foreach (var t in WorldSim.Towns)
                {
                    var s = t.State; Assert.IsTrue(s.stock.All(x => x >= 0 && x <= 100.01f && !float.IsNaN(x)), t.id); Assert.That(s.mood, Is.InRange(0, 100)); Assert.That(s.crops, Is.InRange(0.1f, 1.31f));
                    for (int g = 0; g < WorldSim.GoodN; g++) { float p = WorldSim.PriceOf(t, g); dear = Mathf.Max(dear, p); cheap = Mathf.Min(cheap, p); }
                }
            }
            Debug.Log($"VIVO sim: caravanas a la vez {most}, incidentes y noticias: {string.Join(" ", kinds)}, precios {cheap:0.00}-{dear:0.00}, animo {string.Join(" ", l.towns.Select(t => t.id + ":" + (int)t.mood + "/" + (int)t.wealth + "/" + (int)t.stock[0]))}");
            Assert.Greater(most, 0, "no caravans"); Assert.Greater(kinds.Count, 8); Assert.Greater(dear, 1.3f); Assert.Less(cheap, 0.8f); Assert.LessOrEqual(l.news.Count, 60);
            var back = JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(S)); Assert.AreEqual(l.hour, back.life.hour); Assert.AreEqual(l.news.Count, back.life.news.Count); Assert.AreEqual(l.towns[3].stock[2], back.life.towns[3].stock[2], 0.01f);
            // the shop follows the market
            var m = WorldSim.Get("mirasol"); m.State.stock[WorldSim.Grain] = 95; float low = WorldSim.PriceOf(m, 0); m.State.stock[WorldSim.Grain] = 4; Assert.Greater(WorldSim.PriceOf(m, 0), low * 2f);
            yield break;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryAnimal_HasItsRealSize()
        {
            var v = Object.FindObjectsByType<Villager>(FindObjectsInactive.Include).First(x => x.npcId == "bruna"); float person = Tall(v.GetComponentInChildren<SpriteRenderer>(true)); var bad = new List<string>(); var seen = new Dictionary<string, float>();
            foreach (var a in Object.FindObjectsByType<Animal>(FindObjectsInactive.Include)) seen[a.species] = Tall(a.GetComponentInChildren<SpriteRenderer>(true));
            foreach (var k in new[] { "ciervo", "lobo", "conejo", "zorro", "vaca", "oveja", "gallina", "perro" }) { var b = Beast.Make(k, Hero + new Vector2(3, 0), null); if (b != null) { yield return null; seen["b_" + k] = Tall(b.GetComponentInChildren<SpriteRenderer>()); Object.Destroy(b.gameObject); } else bad.Add("no " + k); }
            foreach (var m in Mount.All) { S.mount = m.id; Mount.Toggle(PlayerController.Current); yield return null; if (Mount.Current == null) { bad.Add("mount " + m.id); continue; } seen["m_" + m.id] = Tall(Mount.Current.GetComponent<SpriteRenderer>()); yield return new WaitForSeconds(0.3f); yield return Shot("montura_" + m.id); Mount.Toggle(PlayerController.Current); yield return null; }
            Debug.Log($"VIVO tallas: persona {person * 16:0} px; " + string.Join(", ", seen.Select(k => $"{k.Key} {k.Value * 16:0}")));
            foreach (var k in seen) { float want = AnimalSize.Height(k.Key.StartsWith("b_") ? k.Key.Substring(2) : k.Key), got = k.Value * 16f; if (want > 1 && Mathf.Abs(got - want) > Mathf.Max(2.5f, want * 0.15f)) bad.Add($"{k.Key} {got:0.0} != {want}"); } Assert.Greater(seen["cow"], seen["sheep"] * 1.3f); Assert.Greater(seen["sheep"], seen["chicken"] * 1.5f); Assert.Greater(seen["m_caballo"], person); Assert.IsEmpty(bad, string.Join(", ", bad));
        }
        /// <summary>Every kind of text box, photographed (cajas_*), also in a window that is not 16:9.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Boxes_LookGood_AndFitTheScreen()
        {
            Assert.IsTrue(UIRoot.Speaker("APRENDIZ: ¿Ves esa abolladura? Es mía.", out var who, out var words)); Assert.AreEqual("APRENDIZ", who); Assert.AreEqual("¿Ves esa abolladura? Es mía.", words);
            Assert.IsFalse(UIRoot.Speaker("TRES SELLOS CIERRAN ESTA PUERTA: UN DRAGÓN, UN TITÁN Y UN GENERAL", out _, out _)); Assert.IsFalse(UIRoot.Speaker("PUERTA DEL REY. CERRADA. NECESITAS: LLAVE", out _, out _));
            string longer = "UN ALTAR DE OBSIDIANA. EN SU CENTRO ARDE UN CÍRCULO DE RUNAS QUE PIDE ALMAS. LAS ALMAS DE LOS JEFES TIEMBLAN EN TU INTERIOR. SI LAS OFRECES, EL ALTAR ABRIRÁ LA PUERTA DEL INFIERNO, Y YA NO HABRÁ FORMA DE CERRARLA. ¿ESTÁS SEGURO DE QUE QUIERES SABER QUÉ HAY AL OTRO LADO?";
            Hour(11); UIRoot.TitleCard("", ""); UIRoot.Toast("", 0); yield return new WaitForSeconds(3f); bool was = Hud.TrayOpen;
            Hud.TrayOpen = true; yield return new WaitForSecondsRealtime(1f); Assert.IsTrue(GameObject.Find("TrayBody") != null); yield return WorldScreenshots.Shot("cajas_bandeja_abierta"); Hud.TrayOpen = false; yield return new WaitForSecondsRealtime(1f); Assert.IsTrue(GameObject.Find("TrayBody") == null, "it hides"); Assert.IsNotNull(GameObject.Find("TrayTab")); yield return WorldScreenshots.Shot("cajas_bandeja_cerrada"); Hud.TrayOpen = was;
            IEnumerator Read(string text, string shot, int w = 1280)
            {
                UIRoot.ShowDialog(text); Assert.IsTrue(UIRoot.DialogOpen); yield return new WaitForSecondsRealtime(4.5f); yield return WorldScreenshots.Shot("cajas_" + shot, w); var box = GameObject.Find("Dialog").GetComponent<RectTransform>(); var root = box.root.GetComponentInChildren<Canvas>().GetComponent<RectTransform>();
                Assert.LessOrEqual(box.rect.width, 320f); var t = box.GetComponentInChildren<UnityEngine.UI.Text>(); Assert.LessOrEqual(t.preferredHeight, box.rect.height - 20f, "the words fit"); _in.Press("Interact"); yield return null; yield return null; yield return null; Assert.IsFalse(UIRoot.DialogOpen, "E closes it");
            }
            yield return Read("APRENDIZ: ¿Ves esa abolladura? Es mía.", "vecino"); yield return Read(longer, "largo"); yield return Read("APRENDIZ: ¿Ves esa abolladura? Es mía.", "estrecha", 900);
            UIRoot.Toast("ELIGE TU MONTURA EN EL PUESTO DE MASCOTAS", 9); UIRoot.TitleCard("EL VACÍO", "DONDE TODO DEJA DE EXISTIR"); UIRoot.Say(PlayerController.Current.transform, "¡Mira por dónde andas, que el pan no se hace solo!", 9); yield return null; yield return null; yield return WorldScreenshots.Shot("cajas_avisos");
            UIRoot.TitleCard("", ""); UIRoot.Toast("", 0); GameManager.SetPaused(true); yield return null; yield return WorldScreenshots.Shot("cajas_pausa"); UIRoot.ShowControls(true); yield return null; yield return WorldScreenshots.Shot("cajas_controles"); UIRoot.ShowControls(false); GameManager.SetPaused(false); yield return null;
            WorldUI.Talk(null, "Ilmaro", "Sabio", "Dicen que en el Monte Ceniza hay una puerta que pide almas.", new[] { "¿Cómo se llega?", "Adiós" }, new System.Action[] { WorldUI.CloseAll, WorldUI.CloseAll }); yield return new WaitForSecondsRealtime(2f); yield return WorldScreenshots.Shot("cajas_charla"); WorldUI.CloseAll(); yield return null;
            WorldUI.OpenShop(); yield return null; yield return null; yield return WorldScreenshots.Shot("cajas_tienda"); WorldUI.CloseAll(); yield return null; WorldUI.OpenAchievements(); yield return null; yield return null; yield return WorldScreenshots.Shot("cajas_logros"); WorldUI.CloseAll();
            // the animals in a row beside the hero
            var l = new List<GameObject>(); float x = -7.5f; foreach (var k in new[] { "gallina", "conejo", "zorro", "perro", "oveja", "lobo", "vaca", "ciervo" }) { var b = Beast.Make(k, Hero + new Vector2(x, -1.6f), null); x += 2.1f; if (b == null) continue; b.enabled = false; l.Add(b.gameObject); }
            yield return null; yield return WorldScreenshots.Shot("animales_fila"); foreach (var g in l) Object.Destroy(g);
        }
        /// <summary>Height of what is really painted, in units.</summary>
        static float Tall(SpriteRenderer sr)
        {
            var sp = sr.sprite; var t = sp.texture; var rt = RenderTexture.GetTemporary(t.width, t.height); Graphics.Blit(t, rt); var was = RenderTexture.active; RenderTexture.active = rt; var r = sp.textureRect; var c = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
            c.ReadPixels(new Rect(r.x, SystemInfo.graphicsUVStartsAtTop ? t.height - r.y - r.height : r.y, r.width, r.height), 0, 0); c.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); int lo = 9999, hi = -1; var px = c.GetPixels32();
            for (int y = 0; y < c.height; y++) for (int x = 0; x < c.width; x++) if (px[y * c.width + x].a > 128) { lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            int w = c.width; Object.Destroy(c); return hi < 0 ? 0 : (hi - lo + 1) / sp.pixelsPerUnit * sr.transform.lossyScale.y;
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EveryIncident_IsStaged_AndCanEnd()
        {
            var l = WorldSim.Life; WorldSim.CatchUp(1); Hour(11); var town = WorldSim.Get("valle"); var none = new List<string>();
            foreach (var kind in new[] { "caravana", "perdido", "aventurero", "animal", "fiera", "mercader", "mercenarios", "campamento", "asedio" })
            {
                l.incidents.Clear(); var rng = new System.Random(kind.GetHashCode()); Vector2 at = Roads.Around(town, 20f, 50f, () => (float)rng.NextDouble()); Assert.AreNotEqual(Vector2.zero, at, "no room for " + kind);
                var i = WorldSim.Begin(l, kind, town.id, at, 20f, kind == "caravana" || kind == "campamento" || kind == "asedio" || kind == "aventurero" ? "bandidos" : ""); i.other = kind == "animal" ? "vaca" : "Olalla"; i.good = 0; i.n = 8;
                yield return Go(at + new Vector2(0, -14f), 1.2f); yield return Go(new Vector2(i.x, i.y - 1.8f), 1.2f); if (IncidentLife.I.Shown == 0) none.Add(kind); yield return Shot("suceso_" + kind); S.hp = S.maxHP;
                l.incidents.Remove(i); yield return Go(town.Center, 0.8f);
            }
            Assert.IsEmpty(none, "never staged: " + string.Join(", ", none));
            var w = WorldSim.Begin(l, "perdido", town.id, Hero, 9f); w.other = "Olalla"; int coins = S.coins, helped = town.State.helped; WorldSim.Win(w, 20, 10); Assert.Greater(S.coins, coins); Assert.AreEqual(helped + 1, town.State.helped); Assert.IsTrue(S.Memory("bruna").Knows("ayudo_pueblo"));
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Towns_HaveTheirOwnLife()
        {
            WorldSim.CatchUp(1); var empty = new List<string>();
            foreach (var t in WorldSim.Towns)
            {
                Hour(11); yield return Go(t.Center, 4f); int n = TownCrowd.I.Count; Debug.Log($"VIVO pueblo {t.id}: {n} vecinos"); if (n == 0) empty.Add(t.id); yield return Shot("pueblo_" + t.id);
                Assert.IsNotNull(FolkLife.Topic(t).Item1);
            }
            Assert.IsEmpty(empty, "nobody in " + string.Join(", ", empty));
            foreach (var d in NpcDB.All) { var (m, why) = FolkLife.Mood(d); Assert.That(m, Is.InRange(0, 100)); Assert.IsNotEmpty(why); Assert.IsNotEmpty(FolkLife.HowAreYou(d)); }
            foreach (var t in WorldSim.Towns) for (int k = 0; k < 10; k++) Assert.IsNotEmpty(Rumors.Hear(t));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Feasts_Raids_AndStorms_MoveThePeople()
        {
            WorldSim.CatchUp(1); var t = WorldSim.Get("valle"); int day = S.day; while (Festivals.On("valle", day) == null) day++; S.day = day; Hour(12); WorldSim.CatchUp(300); WorldSim.Life.hour = Mathf.Floor(WorldSim.Now); t.State.state = "fiesta"; t.State.stateUntil = WorldSim.Life.hour + 12;
            var tomas = Object.FindObjectsByType<Villager>(FindObjectsInactive.Include).First(x => x.npcId == "tomas"); yield return Go(t.Center, 5f); Assert.IsNotNull(Festivals.Now("valle")); Assert.AreEqual(FolkLife.Wish.Gather, FolkLife.Wants(tomas)); yield return Shot("fiesta_valle");
            t.State.state = "asedio"; t.State.stateUntil = WorldSim.Life.hour + 8; Assert.AreEqual(FolkLife.Wish.Shelter, FolkLife.Wants(tomas)); tomas.SnapToRoutine(); Assert.AreEqual("Shelter", tomas.Activity); t.State.state = "";
            // the rain leaves mud, and mud slows you
            WeatherSystem.Current.SetSky(WeatherSystem.Sky.Rain, 0.1f); Living.Wet = 0.95f; Vector2 road = Roads.PointOf("valle", "ciudadela", 0.4f); yield return Go(road, 2f); yield return Shot("barro"); Debug.Log($"VIVO barro: suelo {Sfx.Surface(road)}, paso {PlayerController.WadeMud:0.00}, camino {road}");
            WeatherSystem.Current.SetSky(WeatherSystem.Sky.Clear, 0.1f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Caravans_Travel_AndWildAnimalsLive()
        {
            Hour(10); WorldSim.CatchUp(400); var l = WorldSim.Life; l.parties.Clear(); var p = WorldSim.Send(l, "caravana", "valle", "ciudadela", 0, 12, 2); p.risk = false; float len = p.eta - p.left; p.left -= len * 0.4f; p.eta -= len * 0.4f;
            Vector2 at = Roads.PointOf("valle", "ciudadela", 0.4f); Assert.AreNotEqual(Vector2.zero, at, "no road"); yield return Go(at + Vector2.down * 2f, 3f); Assert.Greater(RoadLife.I.Convoys, 0, $"the caravan is not on the road: hero {Hero}, road {at}, parties {l.parties.Count}, outside {WorldSim.Outside}"); yield return Shot("caravana");
            Wilds.I.Clear(); int n = 0; var rng = new System.Random(4); for (int k = 0; k < 10 && n == 0; k++) { Vector2 q = Roads.Around(WorldSim.Get("valle"), 30, 70, () => (float)rng.NextDouble()); yield return Go(q, 0.4f); n = Wilds.I.Herd(q + new Vector2(4, 2), WorldInfo.Current, "ciervo"); }
            Assert.Greater(n, 1, "no herd"); var wolf = Beast.Make("lobo", Hero + new Vector2(7, 3), Wilds.I.transform); wolf.hunger = 100; yield return new WaitForSeconds(3f); yield return Shot("fauna"); Debug.Log("VIVO fauna: " + string.Join(", ", Beast.Live.Select(b => b.kind + "=" + b.Doing)));
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Farm_Hidden_Gazette()
        {
            WorldSim.CatchUp(1); var b = new BuiltThing { kind = "huerto", x = Hero.x, y = Hero.y, data = "trigo", t = Homestead.Now }; Homestead.Sown(b, "trigo"); Assert.AreEqual(0, b.tired); int full = Homestead.Yield(b); float t0 = b.t; Assert.IsTrue(Homestead.Water(b)); Assert.IsFalse(Homestead.Water(b)); Assert.Less(b.t, t0);
            Homestead.Sown(b, "trigo"); Homestead.Sown(b, "trigo"); Assert.AreEqual(2, b.tired); Assert.Less(Homestead.Yield(b), full); Homestead.Sown(b, "maiz"); Assert.AreEqual(0, b.tired); b.pest = true; Assert.Less(Homestead.Yield(b), 4);
            var places = HiddenPlaces.Places().ToList(); Debug.Log($"VIVO ocultos: {places.Count}/{HiddenPlaces.Total}, abiertos {places.Count(p => p.open)}"); Assert.GreaterOrEqual(places.Count, 14); foreach (var p in places) Assert.IsTrue(Roads.Clear(WorldInfo.Current, p.at), p.id);
            Assert.IsNotNull(HiddenPlaces.Clue(Hero)); Hour(12); var go = places.First(p => p.open); yield return Go(go.at + Vector2.down * 1.2f, 2.5f); yield return Shot("oculto"); var spot = Object.FindObjectsByType<Spot>(FindObjectsSortMode.None).FirstOrDefault(s => s.name.StartsWith("Hidden_")); Assert.IsNotNull(spot, "not shown"); spot.Interact(PlayerController.Current); Assert.AreEqual(1, HiddenPlaces.Found); yield return new WaitForSecondsRealtime(0.3f); for (int k = 0; k < 4 && UIRoot.DialogOpen; k++) { _in.Press("Confirm"); yield return null; yield return null; yield return new WaitForSecondsRealtime(0.3f); }
            WorldSim.Run(60); foreach (var i in WorldSim.Life.incidents) i.known = true;
            for (int k = 0; k < 6; k++) { WorldUI.OpenNews(k); yield return null; yield return null; Assert.IsTrue(WorldUI.NewsOpen); yield return Shot("gaceta_" + k); }
            WorldUI.CloseAll();
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Frame_Time_InATown()
        {
            WorldSim.CatchUp(1); Hour(11); var log = "";
            foreach (var id in new[] { "valle", "ciudadela", "mirasol" })
            {
                yield return Go(WorldSim.Get(id).Center, 5f); var with = new List<float>(); for (int i = 0; i < 240; i++) { yield return null; with.Add(Time.unscaledDeltaTime * 1000f); }
                var sim = Object.FindAnyObjectByType<WorldSim>().gameObject; int n = TownCrowd.I.Count; sim.SetActive(false); foreach (var w in Walker.Live.ToArray()) w.gameObject.SetActive(false); var off = new List<float>(); for (int i = 0; i < 240; i++) { yield return null; off.Add(Time.unscaledDeltaTime * 1000f); }
                foreach (var w in Walker.Live.ToArray()) w.gameObject.SetActive(true); sim.SetActive(true); with.Sort(); off.Sort(); log += $"{id} ({n} vecinos) con {with[120]:0.0}/{with[228]:0.0} ms, sin {off[120]:0.0}/{off[228]:0.0} ms; ";
            }
            Debug.Log("VIVO rendimiento mediana/p95: " + log);
        }
    }
}
