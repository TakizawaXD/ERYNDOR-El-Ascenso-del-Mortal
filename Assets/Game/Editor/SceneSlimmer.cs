using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodsGame.EditorTools
{
    /// <summary>When the game is built, the trees, tufts, flowers and glints of the world leave the scene and become the table of SceneryStore,
    /// and its painted ground (500 pictures, half a gigabyte) becomes a list of names. World.unity itself is never changed. In the editor it
    /// only runs when ERYNDOR_ESCENA=1 (the tests of the loading).</summary>
    public class SceneSlimmer : IProcessSceneWithReport
    {
        public int callbackOrder => 10;
        const string Refs = "Assets/Game/Resources/Suelo";
        static readonly string[] Groups = { "Nature", "GrassTufts", "FarmLife", "WaterGlints" };

        /// <summary>The painted ground, packed (Resources/Suelo/*.bytes): the same pixels, deflated, so neither the build nor the player has to hold half a
        /// gigabyte of pictures. Only what changed is packed again. Before every build.</summary>
        [MenuItem("Tools/Performance/Empaquetar el suelo")]
        public static void PackGround()
        {
            Directory.CreateDirectory(Refs); int made = 0; long size = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/World/Ground" }))
            {
                string from = AssetDatabase.GUIDToAssetPath(g), to = $"{Refs}/{Path.GetFileNameWithoutExtension(from)}.bytes"; if (!from.EndsWith(".png") || !(AssetImporter.GetAtPath(from) is TextureImporter ti)) continue;
                if (File.Exists(to) && File.GetLastWriteTimeUtc(to) >= File.GetLastWriteTimeUtc(from)) { size += new FileInfo(to).Length; continue; }
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(from)); var set = new TextureImporterSettings(); ti.ReadTextureSettings(set); Vector2 pivot = set.spriteAlignment == (int)SpriteAlignment.Custom ? set.spritePivot : set.spriteAlignment == (int)SpriteAlignment.BottomLeft ? Vector2.zero : set.spriteAlignment == (int)SpriteAlignment.Center ? Vector2.one * 0.5f : throw new Exception("pivote del suelo: " + from);
                var px = t.GetPixels32(); var raw = new byte[px.Length * 4]; for (int i = 0; i < px.Length; i++) { raw[i * 4] = px[i].r; raw[i * 4 + 1] = px[i].g; raw[i * 4 + 2] = px[i].b; raw[i * 4 + 3] = px[i].a; }
                using (var f = File.Create(to)) { using (var w = new BinaryWriter(f, System.Text.Encoding.UTF8, true)) { w.Write(t.width); w.Write(t.height); w.Write(ti.spritePixelsPerUnit); w.Write(pivot.x); w.Write(pivot.y); } using var z = new DeflateStream(f, System.IO.Compression.CompressionLevel.Optimal); z.Write(raw, 0, raw.Length); }
                UnityEngine.Object.DestroyImmediate(t); made++; size += new FileInfo(to).Length;
            }
            AssetDatabase.Refresh(); Debug.Log($"[Escena] suelo empaquetado: {made} nuevos, {size >> 20} MB en total");
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (scene.name != "World" || report == null && Environment.GetEnvironmentVariable("ERYNDOR_ESCENA") != "1") return; var clock = System.Diagnostics.Stopwatch.StartNew();
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray(); int before = all.Length; var wi = UnityEngine.Object.FindAnyObjectByType<WorldInfo>(FindObjectsInactive.Include);
            var host = new GameObject("SceneryStore"); SceneManager.MoveGameObjectToScene(host, scene); var store = host.AddComponent<SceneryStore>(); var asleep = new GameObject("Modelos"); asleep.transform.SetParent(host.transform, false); asleep.SetActive(false);
            var parents = new List<Transform>(); var models = new List<GameObject>(); var from = new List<byte>(); var known = new Dictionary<string, int>(); var items = new List<(Vector2 at, Vector2 scale, ushort m, Color32 c, bool flip)>(); var gone = new List<GameObject>();
            var towns = MapDB.Places.Where(p => p.kind == "town").Select(p => p.Bounds).ToArray();
            foreach (var t in all)
            {
                if (t.childCount > 0 || !t.parent || Array.IndexOf(Groups, t.parent.name) < 0 || !t.gameObject.activeSelf || t.rotation != Quaternion.identity || Mathf.Abs(t.position.z) > 0.001f) continue;
                if (towns.Any(r => t.position.x > r.xMin - 6 && t.position.x < r.xMax + 6 && t.position.y > r.yMin - 6 && t.position.y < r.yMax + 6)) continue;      // the towns stay whole: things are placed there from afar
                var parts = t.GetComponents<Component>(); if (parts.Any(c => c == null) || !parts.All(Plain)) continue; var sr = t.GetComponent<SpriteRenderer>(); if (!sr || !sr.sprite) continue;
                string key = t.parent.name + "|" + t.name + "|" + t.gameObject.layer + "|" + t.gameObject.tag + "|" + string.Join("|", parts.Select(Text));
                if (!known.TryGetValue(key, out int m))
                {
                    int p = parents.IndexOf(t.parent); if (p < 0) { p = parents.Count; parents.Add(t.parent); } known[key] = m = models.Count; var g = UnityEngine.Object.Instantiate(t.gameObject, asleep.transform); g.name = t.name;
                    g.transform.position = Vector3.zero; g.transform.localScale = Vector3.one; var s = g.GetComponent<SpriteRenderer>(); if (s.sortingOrder > -50 && s.sortingOrder < 50) s.spriteSortPoint = SpriteSortPoint.Pivot; g.SetActive(false); models.Add(g); from.Add((byte)p);
                }
                items.Add((t.position, t.lossyScale, (ushort)m, sr.color, sr.flipX)); gone.Add(t.gameObject);
            }
            items.Sort((a, b) => a.m.CompareTo(b.m));
            store.parents = parents.ToArray(); store.models = models.ToArray(); store.modelParent = from.ToArray(); store.at = items.Select(i => i.at).ToArray(); store.scale = items.Select(i => i.scale).ToArray(); store.model = items.Select(i => i.m).ToArray(); store.tint = items.Select(i => i.c).ToArray(); store.flip = items.Select(i => i.flip).ToArray();

            var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Ground"); var names = new List<string>(); var at = new List<Vector2>(); var order = new List<int>(); var rect = new List<Rect>();
            if (root) foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!sr.sprite || sr.transform.childCount > 0 || !File.Exists($"{Refs}/{sr.sprite.name}.bytes")) continue; var b = sr.bounds;
                    names.Add(sr.sprite.name); at.Add(sr.transform.position); order.Add(sr.sortingOrder); rect.Add(new Rect(b.min.x, b.min.y, b.size.x, b.size.y)); gone.Add(sr.gameObject);
                }
            store.groundRoot = root ? root.transform : host.transform; store.groundName = names.ToArray(); store.groundAt = at.ToArray(); store.groundOrder = order.ToArray(); store.groundRect = rect.ToArray();
            foreach (var g in gone) UnityEngine.Object.DestroyImmediate(g);
            foreach (var sr in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true))) if (sr.sortingOrder > -50 && sr.sortingOrder < 50) sr.spriteSortPoint = SpriteSortPoint.Pivot;     // depth by the feet, so GameManager need not walk the whole map
            Debug.Log($"[Escena] {before} objetos -> {before - gone.Count + models.Count}: {items.Count} adornos en {models.Count} modelos, {names.Count} suelos ({clock.ElapsedMilliseconds} ms)");
        }

        static bool Plain(Component c) => c is Transform || c is SpriteRenderer || c is BoxCollider2D || c is CircleCollider2D || c is PolygonCollider2D || c is CapsuleCollider2D || c is Choppable || c is SpriteAnim || c is Breakable b && string.IsNullOrEmpty(b.onceKey);
        static readonly Regex Owner = new Regex("\"m_GameObject\":\\{[^}]*\\},?");
        static string Text(Component c)
        {
            if (c is Transform) return ""; if (c is SpriteRenderer s) return $"S{s.sprite.GetEntityId()},{(s.sharedMaterial ? s.sharedMaterial.GetEntityId().ToString() : "-")},{s.sortingLayerID},{s.sortingOrder},{s.flipY},{s.enabled},{s.drawMode},{s.size},{s.maskInteraction}";
            return c.GetType().Name + Owner.Replace(EditorJsonUtility.ToJson(c), "");
        }
    }
}
