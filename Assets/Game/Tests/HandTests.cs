using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace WoodsGame.Tests
{
    /// <summary>The mouse and the finger (2026-12-29): the wheel, a drag and a pinch on the map, the X of every window, and fishing from the bank.</summary>
    public class HandTests
    {
        static PlayerController Hero => PlayerController.Current; static PlayerState S => GameManager.State;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); SpawnDirector.Enabled = false; Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; Fishing.BiteDelay = -1f; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        [UnityTest, Timeout(400000)]
        public IEnumerator Map_Windows_AndFishing()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); S.clock = 12 * 60; var bad = new List<string>();

            // what the world holds in memory by itself (pictures made or read while loading: a phone holds these too)
            var by = new Dictionary<string, float>(); float all = 0, twice = 0; foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) { string p = UnityEditor.AssetDatabase.GetAssetPath(t); if (p != "" && !p.StartsWith("Assets/") || t.hideFlags != HideFlags.None && p == "") continue; float mb = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) / 1048576f; all += mb; if (t.isReadable) twice += mb; string k = p == "" ? "(hecha) " + new string((t.name ?? "").TakeWhile(c => !char.IsDigit(c)).ToArray()) : System.IO.Path.GetDirectoryName(p).Replace('\\', '/').Replace("Assets/", ""); by.TryGetValue(k, out var v); by[k] = v + mb; }
            Debug.Log($"[Memoria] mundo cargado: {all:0} MB de dibujos ({twice:0} con copia). " + string.Join(", ", by.OrderByDescending(x => x.Value).Take(40).Select(x => $"{x.Key} {x.Value:0.0}")));

            // ---- the map
            WorldUI.ToggleMap(); yield return null; yield return null; Vector2 at = new Vector2(Screen.width * 0.6f, Screen.height * 0.55f);
            WorldUI.MapWheel(1, at); yield return null; yield return null;
            for (int i = 0; i < 3; i++) { var was = WorldUI.MapAt(at); int z = WorldUI.MapZoomLevel; WorldUI.MapWheel(1, at); yield return null; yield return null; var now = WorldUI.MapAt(at); if (was == null || now == null) { bad.Add("rueda: fuera del mapa"); break; } if (WorldUI.MapZoomLevel != z + 1) bad.Add("la rueda no acerca"); if (z >= 3 && Vector2.Distance(was.Value, now.Value) > 6f) bad.Add($"la rueda no sigue al raton: {was} -> {now}"); }
            var held = WorldUI.MapAt(at); Vector2 to = at + new Vector2(-Screen.width * 0.12f, Screen.height * 0.08f); WorldUI.MapDrag(at, to); yield return null; yield return null; var there = WorldUI.MapAt(to); if (held == null || there == null || Vector2.Distance(held.Value, there.Value) > 4f) bad.Add($"arrastrar: {held} -> {there}");
            yield return WorldScreenshots.Shot("mapa_raton"); int before = WorldUI.MapZoomLevel; WorldUI.MapPinch(300f, 90f, at); yield return null; if (WorldUI.MapZoomLevel >= before) bad.Add("dos dedos no alejan"); before = WorldUI.MapZoomLevel; WorldUI.MapPinch(100f, 320f, at); yield return null; if (WorldUI.MapZoomLevel <= before) bad.Add("dos dedos no acercan"); WorldUI.CloseAll(); yield return null;

            // ---- every window closes with its X
            var open = new (string n, Action a)[] { ("mapa", WorldUI.ToggleMap), ("mision", WorldUI.ToggleJournal), ("bolsa", WorldUI.ToggleInventory), ("personaje", WorldUI.ToggleCharacter), ("habilidades", WorldUI.ToggleSkills), ("logros", WorldUI.OpenAchievements), ("album", () => WorldUI.OpenAlbum()), ("crear", () => WorldUI.OpenCraft(false)), ("tienda", WorldUI.OpenShop), ("herrero", WorldUI.OpenSmith), ("arcon", WorldUI.OpenStash) };
            foreach (var (n, a) in open)
            {
                WorldUI.CloseAll(); yield return null; a(); yield return new WaitForSecondsRealtime(0.4f); if (!WorldUI.PanelOpen) { bad.Add(n + " no se abre"); continue; }
                var x = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Cerrar" && t.gameObject.activeInHierarchy); if (x == null) { bad.Add(n + " sin X"); continue; }
                var p = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)x).TransformPoint(((RectTransform)x).rect.center)), button = PointerEventData.InputButton.Left }; var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(p, hits);
                if (hits.Count == 0 || hits[0].gameObject.transform != x && !hits[0].gameObject.transform.IsChildOf(x)) bad.Add($"{n}: la X queda tapada por {(hits.Count > 0 ? hits[0].gameObject.name : "nada")}");
                if (n == "bolsa" || n == "habilidades" || n == "tienda" || n == "personaje") yield return WorldScreenshots.Shot("cerrar_" + n); ExecuteEvents.ExecuteHierarchy(x.gameObject, p, ExecuteEvents.pointerClickHandler); yield return null; yield return null; if (WorldUI.PanelOpen) bad.Add(n + " no se cierra con la X");
            }
            WorldUI.CloseAll(); yield return null; Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Fishing_FromTheBank()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); S.clock = 12 * 60; var bad = new List<string>();
            // ---- fishing: a bank by the water, the rod in the bag, E, a bite, E
            var wi = WorldInfo.Current; Vector2? bank = null; for (int r = 4; r < 160 && bank == null; r += 2) for (int d = 0; d < 360 && bank == null; d += 12) { var q = (Vector2)Hero.transform.position + (Vector2)(Quaternion.Euler(0, 0, d) * Vector2.right) * r; if (wi.Walkable(q) && !Fishing.Water(q) && !wi.Underground(q) && Fishing.Water(q + Vector2.right * 2f) && Fishing.Water(q + Vector2.right * 3f) && Fishing.Water(q + Vector2.right * 4f) && Physics2D.OverlapCircleAll(q, 0.7f).All(c => c.isTrigger)) bank = q; }
            if (bank == null) bad.Add("no hay orilla cerca");
            else
            {
                foreach (var e in EnemyController.Active.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject); WorldTests.Teleport(Hero, bank.Value); yield return new WaitForSeconds(0.6f); PlayerState.AddTo(S.bag, "cana", 1); Fishing.BiteDelay = 1.6f; int fish = Fish(); if (!Fishing.Offer(Hero)) { Vector2 h = Hero.transform.position; bad.Add($"no deja pescar en {bank}: heroe {h}, cana {S.InBag("cana")}, montado {Mount.Riding}, activa {Fishing.Active}, interior {Interior.Current != null}, agua " + string.Join("", Enumerable.Range(0, 20).Select(i => Fishing.Water(h + Vector2.right * i * 0.2f) ? "1" : "0"))); }
                var seen = new HashSet<string>(); float t0 = Time.time; bool pulled = false; while (Fishing.Active && Time.time - t0 < 14f) { if (seen.Add(Fishing.Stage)) { yield return new WaitForSeconds(0.12f); yield return WorldScreenshots.Shot("pesca_" + Fishing.Stage); } if (Fishing.Stage == "pica" && !pulled) { pulled = true; ((VirtualInput)GameInput.Source).Press("Interact"); } yield return null; }
                Debug.Log("[Pesca] " + string.Join(" > ", seen)); foreach (var s in new[] { "lanza", "espera", "pica" }) if (!seen.Contains(s)) bad.Add("pesca sin " + s); if (Fishing.Active) bad.Add("la pesca no termina"); if (Fish() <= fish) bad.Add("no saca nada");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        /// <summary>Every hero puts his weapon on his back to fish and guards himself in his own way: shield, weapon, or a dome of force.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator EveryHero_FishesAndGuards()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.clock = 12 * 60; var bad = new List<string>();
            foreach (var e in EnemyController.Active.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject);
            var sr = Hero.BodyRenderer; var an = sr.GetComponent<Animator>(); if (!an) an = Hero.GetComponentInChildren<Animator>(); var input = (VirtualInput)GameInput.Source; Vector2 at = Hero.transform.position;
            foreach (var k in KnightClass.All) foreach (var look in KnightClass.FiguresOf(k.id))
            {
                S.classId = k.id; S.figure = look == k.id ? "" : look; S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); an.runtimeAnimatorController = GameAssets.I.ClassController(k.id); if (Hero.Weapons) { Hero.Weapons.SetClass(an.runtimeAnimatorController, k.sprite); Hero.RefreshWeaponSet(); }
                HeroSkin.Wear(sr, S.Look); Hero.Face(Vector2.right); Hero.RestoreStamina(); yield return new WaitForSeconds(0.5f);
                bool bare = Resources.Load<TextAsset>("Skins/" + KnightClass.Get(look).Skin + "Sin") != null; Hero.Sheathe(); yield return new WaitForSeconds(0.25f); if (Hero.Sheathed != bare) bad.Add(look + ": no enfunda"); yield return WorldScreenshots.Shot("heroe_espalda_" + look);
                input.move = Vector2.right; yield return new WaitForSeconds(0.2f); input.move = Vector2.zero; if (Hero.Sheathed != bare) bad.Add(look + ": al andar saca el arma");
                input.block = true; yield return new WaitForSeconds(0.45f); if (!Hero.Blocking) bad.Add(look + ": no se cubre"); if (Hero.Sheathed) bad.Add(look + ": se cubre con el arma guardada"); bool magic = GuardField.Of(KnightClass.Get(look)) != null; if (magic != (Hero.GetComponentInChildren<GuardField>() != null)) bad.Add(look + ": campo de fuerza"); yield return WorldScreenshots.Shot("heroe_guardia_" + look);
                int hp = Hero.health.hp; Hero.health.Damage(new DamageInfo { amount = 3, source = Team.Enemy, direction = magic ? Hero.facing : -Hero.facing }); yield return new WaitForSeconds(0.08f); if (Hero.health.hp < hp) bad.Add(look + ": el golpe pasa la guardia"); yield return WorldScreenshots.Shot("heroe_golpe_" + look);
                input.block = false; yield return new WaitForSeconds(0.5f); Hero.Sheathe(true); yield return new WaitForSeconds(0.2f); if (!Hero.Sheathed || !sr.sprite.texture.name.EndsWith("Cana")) bad.Add(look + ": pesca con " + sr.sprite.texture.name); Hero.Unsheathe();
                input.move = Vector2.right; yield return null; Hero.Sheathe(); input.Press("Roll"); yield return new WaitForSeconds(0.2f); if (bare && !Hero.Sheathed) bad.Add(look + ": al rodar saca el arma"); yield return WorldScreenshots.Shot("heroe_rueda_" + look); input.move = Vector2.zero; yield return new WaitForSeconds(0.6f);
                input.block = false; yield return new WaitForSeconds(0.5f); if (Hero.GetComponentInChildren<GuardField>() != null) bad.Add(look + ": el campo no se apaga"); WorldTests.Teleport(Hero, at);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        /// <summary>What stands before the stairs of the castles that Exits_CanBeWalkedThrough found shut.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CastleStairs_AreOpen()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.maxHP = S.hp = 9999; Hero.health.Init(9999, 9999); var bad = new List<string>(); var input = (VirtualInput)GameInput.Source;
            foreach (var id in new[] { "Castle_b:D2", "Castle_c:D2", "Castle_c:U2", "Castle_j:U2", "Castle_b:U2" })
            {
                var g = MapGate.All.FirstOrDefault(x => x.id == id); if (g == null) { bad.Add(id + " no existe"); continue; }
                WorldTests.Teleport(Hero, g.arrival); yield return new WaitForSeconds(0.5f); MapGate.BlockUntil = 0; Vector2 to = g.transform.position; bool gone = false; float t0 = Time.time; var last = (Vector2)Hero.transform.position;
                while (Time.time - t0 < 8f && !gone) { last = Hero.transform.position; Vector2 d = to - last; input.move = Mathf.Abs(d.x) > 0.25f ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, Mathf.Sign(d.y)); yield return null; gone = GameManager.Transitioning; } input.move = Vector2.zero;
                if (gone) { Debug.Log($"[Escalera] {id} se cruza en {Time.time - t0:0.0} s"); yield return new WaitForSeconds(2.5f); continue; }
                var hits = Physics2D.OverlapAreaAll(last - new Vector2(0.4f, 0.2f), new Vector2(last.x + 0.4f, to.y)).Where(c => !c.isTrigger && !c.transform.IsChildOf(Hero.transform)).Select(c => $"{c.name}<{(c.transform.parent ? c.transform.parent.name : "-")}>[{c.GetType().Name} {c.bounds.min.x:0.0},{c.bounds.min.y:0.0} a {c.bounds.max.x:0.0},{c.bounds.max.y:0.0}]");
                bad.Add($"{id}: parado en {last}, llegada {g.arrival}, puerta {to}, pausa {GameManager.Paused}, delante: {string.Join("; ", hits)}"); yield return WorldScreenshots.Shot("escalera_" + id.Replace(":", "_"));
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        /// <summary>The cards of the interface and the thin bar of a boss: nothing over anything else, in wide, normal and square windows.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Interface_IsTidy()
        {
            SceneManager.LoadScene("World"); yield return WorldTests.Until(() => SceneManager.GetActiveScene().name == "World" && Hero != null && RealmLand.Built, 180f, "load"); yield return new WaitForSeconds(1f); S.clock = 12 * 60; S.coins = 12450; S.level = 27; S.maxHP = 320; S.hp = 214; Hero.health.Init(320, 214); S.attrPoints = 0;
            foreach (var e in EnemyController.Active.ToArray()) if (e) UnityEngine.Object.Destroy(e.gameObject); yield return new WaitForSeconds(1f); yield return WorldScreenshots.Shot("ui_normal");
            var boss = UnityEngine.Object.Instantiate(GameAssets.I.EnemyPrefab(JefeDB.All[0].id), Hero.transform.position + Vector3.right * 4f, Quaternion.identity).GetComponent<EnemyController>(); yield return null; yield return null; boss.Freeze(60f); boss.health.hp = Mathf.RoundToInt(boss.health.maxHP * 0.62f); BossHud.Show(boss, ""); yield return new WaitForSeconds(0.6f); var bad = new List<string>();
            foreach (var (w, h, n) in new[] { (1280, 720, "ui_jefe"), (1680, 720, "ui_jefe_ancha"), (960, 720, "ui_jefe_cuadrada") }) yield return WorldScreenshots.Shot(n, w, h);
            Assert.IsTrue(BossHud.BarVisible, "boss bar"); var bar = GameObject.Find("BossBar").GetComponent<RectTransform>(); var root = (RectTransform)bar.parent; float part = bar.sizeDelta.y * bar.localScale.y / root.rect.height, low = bar.anchoredPosition.y / root.rect.height; if (part > 0.05f) bad.Add($"la barra ocupa {part:P1} del alto"); if (low > 0.05f) bad.Add($"la barra no esta abajo: {low:P1}");
            BossHud.Hide(); UnityEngine.Object.Destroy(boss.gameObject); Assert.IsEmpty(bad, string.Join("\n", bad));
        }
        static int Fish() => new[] { "pez", "trucha", "pez_dorado" }.Sum(S.InBag);
    }
}
