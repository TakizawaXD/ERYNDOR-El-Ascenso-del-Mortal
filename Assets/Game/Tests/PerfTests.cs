using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.Profiling;
using UnityEditorInternal;
#endif

namespace WoodsGame.Tests
{
    /// <summary>How long a frame takes in the busiest places, and which code takes it (2026-12-26). Every line starts with [Perf]; the ceilings are wide,
    /// they only catch a real relapse.</summary>
    public class PerfTests
    {
        static PlayerController Hero => PlayerController.Current;
        [UnitySetUp] public IEnumerator SetUp() { SaveSystem.Key = "woods_save_TEST"; SaveSystem.Delete(); GameInput.Source = new VirtualInput(); GameManager.State = PlayerState.NewCharacter("knight"); Time.timeScale = 1; yield return null; }
        [UnityTearDown] public IEnumerator TearDown() { SaveSystem.Delete(); SaveSystem.Key = "woods_save_v2"; SpawnDirector.Enabled = true; GameInput.Source = new KeyboardInput(); WorldUI.CloseAll(); Time.timeScale = 1; yield return null; }

        [UnityTest, Timeout(400000)]
        public IEnumerator Frames_AreCheap()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("World"); yield return WorldTests.Until(() => Hero != null && RealmLand.Built, 180f, "load"); GameManager.State.maxHP = GameManager.State.hp = 9999; Hero.health.Init(9999, 9999); DayNight.SkipTo(10); SpawnDirector.Enabled = true;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var bad = new List<string>();
            var spots = new List<(string n, Vector2 at)> { ("bosque", new Vector2(187, 239)), ("pueblo", WorldSim.Towns[0].Center) }; foreach (var id in new[] { "valtherion", "ytzala" }) { var l = RealmLand.Of(Realms.Get(id)); spots.Add((id + " fuera", l.gate + Vector2.down * 8f)); spots.Add((id + " plaza", l.gate + Vector2.up * 34f)); }
            foreach (var (n, at) in spots)
            {
                WorldTests.Teleport(Hero, at); yield return new WaitForSeconds(5f); var ms = new List<float>();
#if UNITY_EDITOR
                UnityEngine.Profiling.Profiler.maxUsedMemory = 256 * 1024 * 1024; ProfilerDriver.ClearAllFrames(); ProfilerDriver.profileEditor = false; ProfilerDriver.enabled = true; UnityEngine.Profiling.Profiler.enabled = true;
#endif
                for (int i = 0; i < 260; i++) { Hero.transform.position += new Vector3(i % 80 < 40 ? 0.05f : -0.05f, 0); yield return null; ms.Add(Time.unscaledDeltaTime * 1000f); }
#if UNITY_EDITOR
                UnityEngine.Profiling.Profiler.enabled = false; ProfilerDriver.enabled = false; Report(n);
#endif
                ms.Sort(); float med = ms[ms.Count / 2], p95 = ms[(int)(ms.Count * 0.95f)]; Debug.Log($"[Perf] {n}: mediana {med:0.0} ms, peor 5% {p95:0.0} ms, dibujos {Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(s => s.isVisible)}, guiones {Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Count(m => m.isActiveAndEnabled)}"); if (med > 40f) bad.Add($"{n}: {med:0} ms");
            }
            Debug.Log("[Perf] guiones por tipo: " + string.Join(" · ", Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.isActiveAndEnabled).GroupBy(m => m.GetType()).Where(g => new[] { "Update", "LateUpdate", "FixedUpdate" }.Any(u => g.Key.GetMethod(u, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) != null)).OrderByDescending(g => g.Count()).Take(45).Select(g => g.Key.Name + " " + g.Count())));
            SpawnDirector.Enabled = false; Assert.IsEmpty(bad, string.Join("; ", bad));
        }
#if UNITY_EDITOR
        /// <summary>The average of the last frames, by function: own time and garbage.</summary>
        static void Report(string where)
        {
            var self = new Dictionary<string, (double ms, double gc)>(); var full = new Dictionary<string, double>(); int n = 0;
            for (int f = Mathf.Max(ProfilerDriver.firstFrameIndex, ProfilerDriver.lastFrameIndex - 220); f <= ProfilerDriver.lastFrameIndex; f++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false); if (v == null || !v.valid) continue; n++; var st = new Stack<int>(); st.Push(v.GetRootItemID()); var kids = new List<int>();
                while (st.Count > 0) { int id = st.Pop(); string name = v.GetItemName(id); double ms = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime), gc = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnGcMemory); { if (gc > 0 && name.Contains("[Invoke]")) { full.TryGetValue(name, out var fg); full[name] = fg + gc; } self.TryGetValue(name, out var o); self[name] = (o.ms + ms, o.gc + (v.HasItemChildren(id) ? 0 : gc)); } if (v.HasItemChildren(id)) { v.GetItemChildren(id, kids); foreach (int k in kids) st.Push(k); } }
            }
            if (n == 0) { Debug.Log("[Perf] " + where + ": sin datos"); return; }
            Debug.Log($"[Perf] {where} | código: " + string.Join(" · ", self.OrderByDescending(k => k.Value.ms).Take(26).Select(k => $"{k.Key} {k.Value.ms / n:0.00}"))); Debug.Log($"[Perf] {where} | basura por fotograma: " + $"{self.TryGetValue("GC.Alloc", out var all) switch { true => all.gc / n / 1024, _ => 0 }:0.0}K: " + string.Join(" · ", full.OrderByDescending(k => k.Value).Take(14).Select(k => $"{k.Key.Replace("WoodsGame.dll!WoodsGame::", "")} {k.Value / n / 1024:0.00}K")));
        }
#endif
    }
}
