using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>Release tools for the auto-updater (see Documentation/ACTUALIZACIONES.md):
    /// bump the game version (Player Settings → Version, read by GameUpdater as Application.version),
    /// then build the Windows .exe and pack the zip that is uploaded to the GitHub release.</summary>
    public static class ReleaseBuilder
    {
        public const string ExeName = "ERYNDOR";
        public const string ProductName = "ERYNDOR";
        const string BuildsRoot = "Builds";                         // the zips uploaded to GitHub
        const string GameFolder = ExeName;                          // the playable game, in the project root

        // ---------------------------------------------------------------- version
        [MenuItem("Tools/Release/Versión: subir parche (x.y.Z)", priority = 100)]
        static void BumpPatch() => Bump(0, 0, 1);

        [MenuItem("Tools/Release/Versión: subir menor (x.Y.0)", priority = 101)]
        static void BumpMinor() => Bump(0, 1, 0);

        [MenuItem("Tools/Release/Versión: subir mayor (X.0.0)", priority = 102)]
        static void BumpMajor() => Bump(1, 0, 0);

        static void Bump(int major, int minor, int patch)
        {
            var v = GameUpdater.Parse(PlayerSettings.bundleVersion) ?? new Version(1, 0, 0);
            var n = major > 0 ? new Version(v.Major + 1, 0, 0)
                  : minor > 0 ? new Version(v.Major, v.Minor + 1, 0)
                  : new Version(v.Major, v.Minor, v.Build + 1);
            PlayerSettings.bundleVersion = n.ToString();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Release] Versión {v} → {n}");
        }

        // ---------------------------------------------------------------- build
        [MenuItem("Tools/Release/Compilar Windows (.exe + zip para GitHub)", priority = 120)]
        public static void BuildWindows()
        {
            var ver = GameUpdater.Parse(PlayerSettings.bundleVersion);
            if (ver == null) { EditorUtility.DisplayDialog("Versión no válida", $"La versión \"{PlayerSettings.bundleVersion}\" no es del tipo 1.2.3.", "OK"); return; }
            PlayerSettings.bundleVersion = ver.ToString();          // normalise "1.0" → "1.0.0"
            PlayerSettings.productName = ProductName;               // window title + where saves live: must never change between versions
            // performance (2026-11-28): rendering work on its own threads, sprites batched by the GPU, 60 fps (FramePacing.cs)
            PlayerSettings.MTRendering = true;
            PlayerSettings.graphicsJobs = true;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, true);
            SceneSlimmer.PackGround(); PerfAtlases.Rebuild();                                  // world sprites packed into atlases: far fewer draw calls

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { EditorUtility.DisplayDialog("Sin escenas", "No hay escenas en File → Build Profiles.", "OK"); return; }
            if (!ScenesHaveScripts(scenes)) return;

            if (!AnimationsReady()) return;
            string folder = GameFolder;                              // G:\Juegos\ERYNDOR\ERYNDOR.exe (always the latest build)
            Directory.CreateDirectory(BuildsRoot);
            string zip = Path.Combine(BuildsRoot, $"{ExeName}-v{ver}{GameUpdater.WindowsSuffix}");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            ApplyIcon();

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(folder, ExeName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC,            // the art has flat colours: 4.6 GB on disk become a few hundred MB, not a pixel lost, and the world is read in a fraction of the time
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Compilación fallida", $"Resultado: {report.summary.result}. Revisa la consola.", "OK");
                return;
            }

            Zip(folder, zip);
            long mb = new FileInfo(zip).Length / (1024 * 1024);
            Debug.Log($"[Release] Listo: {Path.GetFullPath(folder)}\\{ExeName}.exe  ·  zip: {Path.GetFullPath(zip)} ({mb} MB)");
            EditorUtility.DisplayDialog("Versión compilada",
                $"v{ver} lista.\n\nSube este archivo a una nueva Release de GitHub con la etiqueta  v{ver}:\n\n{Path.GetFullPath(zip)}", "Abrir carpeta");
            EditorUtility.RevealInFinder(zip);
        }

        // ---------------------------------------------------------------- Android (2026-11-30)
        public const string AndroidId = "com.takizawaxd.eryndor";        // never change it: a new id is a different app on the phone

        /// <summary>Builds Builds/ERYNDOR-v1.2.3-Android.apk for phones: landscape only, 64-bit ARM (IL2CPP), Android 8.0+.
        /// Needs the "Android Build Support" module (Unity Hub → Installs → Add modules). Upload the .apk to the same GitHub
        /// release as the Windows zip: the game on the phone finds it there (GameUpdater.AndroidSuffix).
        /// To install a new version over an old one, Android requires the same signing key: set a keystore in
        /// Player Settings → Android → Publishing Settings before the first public .apk and keep it safe.</summary>
        [MenuItem("Tools/Release/Compilar Android (.apk para móviles)", priority = 121)]
        /// <summary>What lets an old phone in (2026-12-29): also 32-bit processors, and OpenGL ES 3 before Vulkan, whose drivers on phones of
        /// 2016-2019 leave the screen black; the drawing jobs, which those drivers do not bear either, are off.</summary>
        internal static void OldPhones()
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            PlayerSettings.graphicsJobs = false; PlayerSettings.SetMobileMTRendering(UnityEditor.Build.NamedBuildTarget.Android, true);
        }

        public static void BuildAndroid()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Falta el módulo de Android",
                    "Instala \"Android Build Support\" (con OpenJDK y Android SDK & NDK Tools) desde Unity Hub → Installs → " +
                    "Unity 6000.6.4f1 → Add modules, y vuelve a abrir el proyecto.", "OK");
                return;
            }
            var ver = GameUpdater.Parse(PlayerSettings.bundleVersion);
            if (ver == null) { EditorUtility.DisplayDialog("Versión no válida", $"La versión \"{PlayerSettings.bundleVersion}\" no es del tipo 1.2.3.", "OK"); return; }
            PlayerSettings.bundleVersion = ver.ToString();
            PlayerSettings.productName = ProductName;
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AndroidId);
            PlayerSettings.Android.bundleVersionCode = ver.Major * 10000 + ver.Minor * 100 + ver.Build;   // must grow with every release
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            OldPhones();
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            // landscape only: the game is drawn for a wide screen
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = false;
            EditorUserBuildSettings.buildAppBundle = false;            // an .apk to share; Google Play would need an .aab
            if (!PlayerSettings.Android.useCustomKeystore)
                Debug.LogWarning("[Release] Android: sin keystore propio se firma con la clave de depuración de este PC. " +
                                 "Para que las actualizaciones se instalen encima, configura un keystore antes de publicar.");
            SceneSlimmer.PackGround(); PerfAtlases.Rebuild();
            ApplyIcon();
            ApplyAndroidIcons();

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { EditorUtility.DisplayDialog("Sin escenas", "No hay escenas en File → Build Profiles.", "OK"); return; }
            if (!ScenesHaveScripts(scenes)) return; if (!AnimationsReady()) return;
            Directory.CreateDirectory(BuildsRoot);
            string apk = Path.Combine(BuildsRoot, $"{ExeName}-v{ver}{GameUpdater.AndroidSuffix}");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.CompressWithLz4HC,            // the art has flat colours: 4.6 GB on disk become a few hundred MB, not a pixel lost, and the world is read in a fraction of the time
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Compilación fallida", $"Resultado: {report.summary.result}. Revisa la consola.", "OK");
                return;
            }
            long mb = new FileInfo(apk).Length / (1024 * 1024);
            Debug.Log($"[Release] Android listo: {Path.GetFullPath(apk)} ({mb} MB)");
            EditorUtility.DisplayDialog("APK compilada",
                $"v{ver} para Android lista ({mb} MB).\n\nPásala al teléfono para probarla, o súbela a la Release v{ver} de GitHub junto al zip de Windows:\n\n{Path.GetFullPath(apk)}", "Abrir carpeta");
            EditorUtility.RevealInFinder(apk);
        }

        public const string IconPath = "Assets/Game/Icon/GameIcon.png";

        /// <summary>Uses Assets/Game/Icon/GameIcon.png as the default icon (the .exe, the window and the taskbar).</summary>
        /// <summary>2026-12-05: a component whose class lives in a file with another name (several MonoBehaviours in one
        /// .cs) works in the editor, but the scene keeps no script file for it (m_Script without a guid) and the built
        /// game crashes loading that scene ("level1 is corrupted! Position out of bounds"). Refuse to build until each
        /// such class has its own file named after it.</summary>
        static bool ScenesHaveScripts(string[] scenes)
        {
            var bad = new System.Collections.Generic.List<string>();
            foreach (var scene in scenes)
            {
                if (!File.Exists(scene)) continue;
                int n = 0;
                foreach (var line in File.ReadLines(scene))
                    if (line.StartsWith("  m_Script: {fileID: ") && !line.Contains("guid:")) n++;
                if (n > 0) bad.Add($"{scene}: {n}");
            }
            if (bad.Count == 0) return true;
            EditorUtility.DisplayDialog("Componentes sin script",
                "Estas escenas tienen componentes cuya clase no está en un archivo con su mismo nombre. El juego compilado " +
                "se cerraría al cargarlas:\n\n" + string.Join("\n", bad) +
                "\n\nPon cada MonoBehaviour en su propio .cs (mismo nombre que la clase) y vuelve a generar la escena.", "OK");
            return false;
        }

        /// <summary>2026-12-26: version 1.2.0 went out with its characters frozen, because most animations were missing when it was built. Every animator
        /// controller must hold all its clips, and every clip its pictures, or there is no build.</summary>
        static bool AnimationsReady()
        {
            var bad = new System.Collections.Generic.List<string>(); int clips = 0, all = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GUIDToAssetPath(guid)); if (c == null) { bad.Add(AssetDatabase.GUIDToAssetPath(guid)); continue; }
                if (c.name == "JefeVacio" || c.name == "CuerpoVacio") continue;               // the empty base of the bosses that draw themselves (JefeLook)
                all++; int here = 0, states = 0, frozen = 0; var todo = new System.Collections.Generic.Stack<UnityEditor.Animations.AnimatorStateMachine>(c.layers.Select(l => l.stateMachine));
                while (todo.Count > 0) { var m = todo.Pop(); foreach (var ch in m.stateMachines) todo.Push(ch.stateMachine); foreach (var st in m.states) { states++; if (st.state.motion == null) frozen++; } }
                foreach (var k in c.animationClips) if (HasPictures(k)) here++;
                clips += here; if (here < c.animationClips.Length || here == 0 || frozen > 0) bad.Add($"{c.name}: {here} de {c.animationClips.Length} clips, {frozen} de {states} estados sin movimiento");
                if (all % 12 == 0) EditorUtility.UnloadUnusedAssetsImmediate();          // each clip brings its pictures with it: all of them together fill the memory
            }
            int sets = 0;                                          // the weapon sets swap the clips of their class
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorOverrideController", new[] { "Assets" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AssetDatabase.GUIDToAssetPath(guid)); if (c == null) continue; sets++;
                if (c.runtimeAnimatorController == null || c.animationClips.Length == 0 || c.animationClips.Any(k => !HasPictures(k))) bad.Add(c.name); else clips += c.animationClips.Length;
                if (sets % 6 == 0) EditorUtility.UnloadUnusedAssetsImmediate();
            }
            int refs = 0;                                          // the bodies read from the disk point to their animator (BodyLook, JefeLook)
            foreach (var guid in AssetDatabase.FindAssets("t:JefeRef", new[] { "Assets/Game/Resources" })) { var path = AssetDatabase.GUIDToAssetPath(guid); refs++; if (!AssetDatabase.GetDependencies(path, false).Any(d => d.EndsWith(".controller") || d.EndsWith(".overrideController"))) bad.Add(path + " no apunta a nada"); }
            var list = AssetDatabase.FindAssets("t:JefeRef", new[] { "Assets/Game/Resources" }).Select(g => AssetDatabase.GUIDToAssetPath(g)["Assets/Game/Resources/".Length..^".asset".Length]).OrderBy(x => x, StringComparer.Ordinal);
            File.WriteAllText("Assets/Game/Resources/Animaciones.txt", string.Join("\n", list) + "\n"); AssetDatabase.ImportAsset("Assets/Game/Resources/Animaciones.txt");       // the built game reads it to check itself (BuildCheck)
            if (refs == 0) bad.Add("no hay cuerpos en Resources"); Debug.Log("[Release] cuerpos con animador: " + refs);
            EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect();       // the build needs all the memory there is
            Debug.Log($"[Release] Animaciones: {all} controladores, {sets} juegos de armas, {clips} clips, con fallos {bad.Count}: {string.Join(", ", bad.Take(20))}");
            if (all > 0 && bad.Count == 0) return true;
            EditorUtility.DisplayDialog("Faltan animaciones", "El juego saldría con personajes quietos:\n\n" + (all == 0 ? "no hay ningún controlador" : string.Join("\n", bad.Take(20))), "OK");
            return false;
        }

        /// <summary>A clip that changes pictures and has them all lost shows nothing (a clip that only moves or tints is fine).</summary>
        static bool HasPictures(AnimationClip k)
        {
            if (k == null) return false; var b = AnimationUtility.GetObjectReferenceCurveBindings(k);
            return b.Length == 0 || b.Any(x => AnimationUtility.GetObjectReferenceCurve(k, x).Any(f => f.value != null));
        }

        static void ApplyIcon()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (tex == null) { Debug.LogWarning($"[Release] No se encontró el icono {IconPath}; el .exe usará el de Unity."); return; }
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
        }

        /// <summary>The phone icon (2026-12-05, drawn by Tools/AppIcon/android_icon.py): the adaptive icon takes the night
        /// sky as its background layer and the knight as its foreground (the launcher crops it to a circle, squircle or
        /// square); the round and legacy icons take the full framed picture.</summary>
        static void ApplyAndroidIcons()
        {
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Icon/icon_android_bg.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Icon/icon_android_fg.png");
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Icon/icon_android.png");
            if (bg == null || fg == null || full == null) { Debug.LogWarning("[Release] Faltan los iconos de Android en Assets/Game/Icon; el .apk usará el icono general."); return; }
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                bool adaptive = kind.ToString().IndexOf("Adaptive", StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (var icon in icons)
                {
                    if (adaptive && icon.maxLayerCount >= 2) icon.SetTextures(bg, fg);
                    else icon.SetTextures(full);
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
        }

        /// <summary>Zips the build folder's contents (no top folder), leaving out Unity's do-not-ship folders.</summary>
        static void Zip(string folder, string zip)
        {
            if (File.Exists(zip)) File.Delete(zip);
            string root = Path.GetFullPath(folder);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(root.Length + 1).Replace('\\', '/');
                    if (rel.Contains("_DoNotShip") || rel.Contains("_ButDontShipItWithYourGame")) continue;
                    archive.CreateEntryFromFile(file, rel, System.IO.Compression.CompressionLevel.Optimal);
                }
        }
    }
}
