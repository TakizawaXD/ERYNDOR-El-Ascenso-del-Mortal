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
            PerfAtlases.Rebuild();                                  // world sprites packed into atlases: far fewer draw calls

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { EditorUtility.DisplayDialog("Sin escenas", "No hay escenas en File → Build Profiles.", "OK"); return; }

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
                options = BuildOptions.None,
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
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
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
            PerfAtlases.Rebuild();
            ApplyIcon();
            ApplyAndroidIcons();

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { EditorUtility.DisplayDialog("Sin escenas", "No hay escenas en File → Build Profiles.", "OK"); return; }
            Directory.CreateDirectory(BuildsRoot);
            string apk = Path.Combine(BuildsRoot, $"{ExeName}-v{ver}{GameUpdater.AndroidSuffix}");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.None,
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
