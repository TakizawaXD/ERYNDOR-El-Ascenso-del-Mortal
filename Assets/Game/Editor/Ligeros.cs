using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodsGame.EditorTools
{
    /// <summary>Takes the sheets out of the prefabs (2026-12-29, BodyLook): each keeps a small portrait and an empty animator, and Resources/Cuerpos/(id)
    /// points to the real one. Runs before each build (CompilarPorPasos.Revisar) and when the prefabs are built again; doing it twice changes nothing.</summary>
    public static class Ligeros
    {
        const string Refs = "Assets/Game/Resources/Cuerpos", Faces = "Assets/Game/Cuerpos", StubAt = Faces + "/CuerpoVacio.controller", Bodies = "Assets/Art/Animations/Characters/";
        public static RuntimeAnimatorController Stub => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(StubAt);
        public static Sprite Face(string id) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Faces}/{id}.png");
        static JefeRef Ref(string id) => AssetDatabase.LoadAssetAtPath<JefeRef>($"{Refs}/{id}.asset");
        static bool IsBody(RuntimeAnimatorController c) => c is UnityEditor.Animations.AnimatorController && AssetDatabase.GetAssetPath(c).StartsWith(Bodies);

        public static void Aplicar() { Apply(); EditorApplication.Exit(0); }

        public static void Apply()
        {
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset"); var t = System.Diagnostics.Stopwatch.StartNew();
            // the controllers that the game carries: those of the prefabs it can make and those of the people drawn in the scene
            var scene = AssetDatabase.GetDependencies("Assets/Game/Scenes/World.unity", false); var from = AssetDatabase.GetDependencies(new[] { "Assets/Game/Resources/GameAssets.asset" }, false).Concat(scene).Distinct().ToArray();
            var prefabs = from.Where(p => p.EndsWith(".prefab") && Path.GetFileNameWithoutExtension(p) != "Player").ToList(); var ctrl = new HashSet<string>(from.Where(p => p.EndsWith(".controller")));
            foreach (var p in prefabs) foreach (var d in AssetDatabase.GetDependencies(p, false)) if (d.EndsWith(".controller")) ctrl.Add(d);
            foreach (var k in KnightClass.All) ctrl.Add($"{Bodies}{k.sprite}/{k.sprite}.controller");
            var want = ctrl.Where(p => p.StartsWith(Bodies) && File.Exists(p) && !p.Contains("/Jefe")).ToList(); foreach (var d in new[] { Refs, Faces }) if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
            MakeStub(want); int made = 0, n = 0;
            foreach (var p in want)
            {
                string id = Path.GetFileNameWithoutExtension(p); if (Ref(id) != null && Face(id) != null && Ref(id).body != null) continue;
                var c = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(p); var s = Idle(c); if (s == null) { Debug.LogError("[Ligeros] sin dibujo de reposo: " + id); continue; }
                Portrait(s, id); var r = Ref(id); if (r == null) { r = ScriptableObject.CreateInstance<JefeRef>(); AssetDatabase.CreateAsset(r, $"{Refs}/{id}.asset"); }
                r.body = c; r.mb = Weigh(p); EditorUtility.SetDirty(r); made++; if (++n % 12 == 0) { AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); }
            }
            AssetDatabase.SaveAssets(); int thin = 0;
            foreach (var p in prefabs)
            {
                if (!AssetDatabase.GetDependencies(p, false).Any(d => d.StartsWith(Bodies) && d.EndsWith(".controller"))) continue;
                var g = PrefabUtility.LoadPrefabContents(p); if (Dress(g)) { PrefabUtility.SaveAsPrefabAsset(g, p); thin++; } PrefabUtility.UnloadPrefabContents(g); if (thin % 20 == 19) EditorUtility.UnloadUnusedAssetsImmediate();
            }
            a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset");       // the sweeps above let go of the first one
            if (a != null && a.classControllers != null && a.classControllers.Any(c => c != null)) { a.classControllers = new RuntimeAnimatorController[0]; EditorUtility.SetDirty(a); }
            AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); Debug.Log($"[Ligeros] {want.Count} cuerpos ({made} nuevos), {thin} prefabs aligerados de {prefabs.Count}, {t.Elapsed.TotalSeconds:0} s");
        }

        /// <summary>Changes the body of one creature for its portrait. True when there was something to change.</summary>
        public static bool Dress(GameObject g)
        {
            bool any = false; var stub = Stub; if (stub == null) return false;
            foreach (var an in g.GetComponentsInChildren<Animator>(true))
            {
                var c = an.runtimeAnimatorController; if (c == null || !IsBody(c) || an.GetComponentInParent<JefeLook>(true) || an.GetComponentInParent<PlayerController>(true)) continue; string id = c.name; if (Ref(id) == null || Face(id) == null) continue;
                var b = an.GetComponent<BodyLook>(); if (b == null) b = an.gameObject.AddComponent<BodyLook>(); b.id = id; b.stub = stub; an.runtimeAnimatorController = stub;
                var sr = an.GetComponent<SpriteRenderer>(); if (sr != null) sr.sprite = Face(id); any = true;
            }
            return any;
        }

        static Sprite Idle(UnityEditor.Animations.AnimatorController c)
        {
            var clips = c.animationClips.Where(k => k != null).ToArray(); var k0 = clips.FirstOrDefault(k => k.name.EndsWith("_Idle_Down")) ?? clips.FirstOrDefault(k => k.name.Contains("_Idle_Right")) ?? clips.FirstOrDefault(k => k.name.Contains("Idle")) ?? clips.FirstOrDefault(); if (k0 == null) return null;
            foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(k0)) foreach (var f in AnimationUtility.GetObjectReferenceCurve(k0, b)) if (f.value is Sprite s) return s; return null;
        }

        static float Weigh(string controller) => AssetDatabase.GetDependencies(controller, true).Where(p => p.EndsWith(".png")).Sum(p => { var b = new byte[24]; using (var f = File.OpenRead(p)) f.Read(b, 0, 24); return ((b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]) * (float)(b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23])) * 4f / 1048576f; });

        /// <summary>The first picture of its rest, cut out into a file of its own with the same size and the same feet.</summary>
        static void Portrait(Sprite s, string id)
        {
            string at = $"{Faces}/{id}.png"; var all = new Texture2D(2, 2, TextureFormat.RGBA32, false); all.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture))); var r = s.rect;
            var cut = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false); cut.SetPixels(all.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height)); File.WriteAllBytes(at, cut.EncodeToPNG()); Object.DestroyImmediate(all); Object.DestroyImmediate(cut);
            AssetDatabase.ImportAsset(at); var i = (TextureImporter)AssetImporter.GetAtPath(at); i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.spritePixelsPerUnit = s.pixelsPerUnit; i.filterMode = FilterMode.Point; i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed; i.npotScale = TextureImporterNPOTScale.None;
            var set = new TextureImporterSettings(); i.ReadTextureSettings(set); set.spriteAlignment = (int)SpriteAlignment.Custom; set.spritePivot = new Vector2(s.pivot.x / r.width, s.pivot.y / r.height); set.spriteMeshType = SpriteMeshType.FullRect; i.SetTextureSettings(set); i.SaveAndReimport();
        }

        /// <summary>An animator with every parameter of the others and one empty state.</summary>
        static void MakeStub(List<string> from)
        {
            var c = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(StubAt); if (c == null) { c = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(StubAt); c.layers[0].stateMachine.AddState("Idle"); }
            var have = new HashSet<string>(c.parameters.Select(p => p.name));
            foreach (var path in from) { var o = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path); if (o != null) foreach (var p in o.parameters) if (have.Add(p.name)) c.AddParameter(new AnimatorControllerParameter { name = p.name, type = p.type, defaultBool = p.defaultBool, defaultFloat = p.defaultFloat, defaultInt = p.defaultInt }); }
            EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }

    /// <summary>The people that are drawn straight in a scene lose their sheets too when it is built or played (the scene file is not touched).</summary>
    public class LigerosEnEscena : IProcessSceneWithReport
    {
        public int callbackOrder => 50;
        public void OnProcessScene(Scene scene, BuildReport report) { int n = 0; foreach (var g in scene.GetRootGameObjects()) if (Ligeros.Dress(g)) n++; if (n > 0) Debug.Log($"[Ligeros] {scene.name}: {n} grupos con cuerpos aligerados"); }
    }
}
