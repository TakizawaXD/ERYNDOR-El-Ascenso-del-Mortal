using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WoodsGame.Tests
{
    /// <summary>What the catalogue of the game drags into memory (2026-12-29): the phones closed the game because every creature was loaded at once, 1.6 GB.
    /// The editor loads pictures as they are used and a phone all of them with what names them, so the names are followed here.</summary>
    public class PhoneMemoryTests
    {
        /// <summary>The real animator of a prefab (its own only has a portrait: BodyLook), and the first picture of its rest.</summary>
        public static RuntimeAnimatorController BodyOf(GameObject p) { var b = p.GetComponentInChildren<BodyLook>(true); return b ? Resources.Load<JefeRef>("Cuerpos/" + b.id).body : p.GetComponentInChildren<Animator>(true).runtimeAnimatorController; }
        public static Sprite SheetOf(GameObject p)
        {
            var c = BodyOf(p).animationClips.Where(k => k != null).ToArray(); var idle = c.FirstOrDefault(k => k.name.EndsWith("_Idle_Down")) ?? c.FirstOrDefault(k => k.name.Contains("_Idle_Right")) ?? c.First(k => k.name.Contains("Idle"));
            foreach (var b in UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(idle)) foreach (var k in UnityEditor.AnimationUtility.GetObjectReferenceCurve(idle, b)) if (k.value is Sprite s) return s; return null;
        }

        static float Weigh(string root)
        {
            float mb = 0; foreach (var p in UnityEditor.AssetDatabase.GetDependencies(root, true))
            {
                if (!p.EndsWith(".png")) continue; var b = new byte[24]; using (var f = System.IO.File.OpenRead(p)) f.Read(b, 0, 24);
                mb += ((b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]) * (float)(b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23])) * 4f / 1048576f;
            }
            Debug.Log($"[Memoria] {root}: {mb:0} MB de dibujos"); return mb;
        }

        [Test] public void TheCatalogue_FitsInAPhone() => Assert.Less(Weigh("Assets/Game/Resources/GameAssets.asset"), 150f);

        [Test] public void EveryBody_HasItsSheetsAndItsPortrait()
        {
            var bad = new List<string>(); int n = 0;
            foreach (var g in GameAssets.I.enemyPrefabs)
            {
                if (g == null) continue; if (g.GetComponent<JefeLook>()) continue; var b = g.GetComponentInChildren<BodyLook>(true); if (b == null) { if (g.GetComponentInChildren<Animator>(true)) bad.Add(g.name + " sin BodyLook"); continue; }
                n++; var r = Resources.Load<JefeRef>("Cuerpos/" + b.id); if (r == null || r.body == null || r.mb <= 0) bad.Add(b.id + " sin cuerpo"); var sr = b.GetComponent<SpriteRenderer>(); if (sr == null || sr.sprite == null) bad.Add(g.name + " sin retrato"); if (b.stub == null) bad.Add(g.name + " sin base");
            }
            foreach (var k in KnightClass.All) if (GameAssets.I.ClassController(k.id) == null) bad.Add("clase " + k.id); Assert.Greater(n, 100); Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        [Test] public void Tiers_FollowThePhone()
        {
            Assert.AreEqual(0, DeviceCheck.Tier(1900, 8, 26, 10)); Assert.AreEqual(0, DeviceCheck.Tier(2900, 8, 26, 10)); Assert.AreEqual(1, DeviceCheck.Tier(5600, 8, 26, 10)); Assert.AreEqual(2, DeviceCheck.Tier(7600, 8, 26, 10));
            Assert.AreEqual(0, DeviceCheck.Tier(7600, 8, 4, 10), "graphics too slow"); Assert.AreEqual(1, DeviceCheck.Tier(7600, 8, 26, 20), "slow processor");
        }

        [UnityTest, Timeout(60000)] public IEnumerator TheCheck_EndsByItself()
        {
            var d = DeviceCheck.Begin(false); float t0 = Time.realtimeSinceStartup; yield return new WaitForSeconds(0.8f); yield return WorldScreenshots.Shot("adaptar_telefono"); while (DeviceCheck.Running && Time.realtimeSinceStartup - t0 < 15f) yield return null; Assert.IsFalse(DeviceCheck.Running); Assert.Less(Time.realtimeSinceStartup - t0, 8f);
        }

        /// <summary>A creature comes near, wears its sheets, moves, and lets go of them when the hero leaves.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator ACreature_DressesNearAndUndressesFar()
        {
            LogAssert.ignoreFailingMessages = true; SceneManager.LoadScene("MainMenu"); yield return new WaitForSeconds(1f); foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false); var cam = new GameObject("Cam") { tag = "MainCamera" }.AddComponent<Camera>(); cam.orthographic = true; cam.transform.position = new Vector3(500, 500, -10);
            var go = Object.Instantiate(GameAssets.I.EnemyPrefab("Skeleton"), new Vector3(0, 0, 0), Quaternion.identity); var b = go.GetComponentInChildren<BodyLook>(); go.GetComponent<EnemyController>().enabled = false;      /* there is no hero in the menu: its mind would put it to sleep */ yield return new WaitForSeconds(0.5f); Assert.IsFalse(b.Loaded, "far: only the portrait");
            cam.transform.position = new Vector3(3, 0, -10); float t0 = Time.realtimeSinceStartup; while (!b.Loaded && Time.realtimeSinceStartup - t0 < 10f) yield return null; Assert.IsTrue(b.Loaded, "near"); Debug.Log($"[Memoria] vestido en {Time.realtimeSinceStartup - t0:0.00} s, {BodyLook.Megabytes:0.0} MB");
            var seen = new HashSet<Sprite>(); var sr = b.GetComponent<SpriteRenderer>(); for (float t = 0; t < 1.5f; t += Time.deltaTime) { cam.Render(); seen.Add(sr.sprite); yield return null; } var an = b.GetComponent<Animator>(); var st = an.GetCurrentAnimatorClipInfo(0); Assert.Greater(seen.Count, 1, $"it does not move: animator {an.enabled} x{an.speed} {an.cullingMode}, {(an.runtimeAnimatorController ? an.runtimeAnimatorController.name : "none")}, clip {(st.Length > 0 ? st[0].clip.name + " " + st[0].clip.length : "none")} t={an.GetCurrentAnimatorStateInfo(0).normalizedTime:0.00}, visible {sr.isVisible}, sprite {(sr.sprite ? sr.sprite.name : "none")}, scale {Time.timeScale}");
            cam.transform.position = new Vector3(500, 500, -10); yield return new WaitForSeconds(1f); Assert.IsFalse(b.Loaded, "far again"); BodyLook.Sweep(true); Assert.AreEqual(0, BodyLook.Kinds); Object.Destroy(go); Object.Destroy(cam.gameObject);
        }
    }
}
