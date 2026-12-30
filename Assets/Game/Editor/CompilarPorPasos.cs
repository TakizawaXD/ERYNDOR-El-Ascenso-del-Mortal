using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>The release build in two runs of the editor (batch mode), for a computer with little memory: Revisar packs the ground and the
    /// atlases and checks every animation; Windows / Android, in a fresh editor, only build. They refuse to build what Revisar has not passed.</summary>
    public static class CompilarPorPasos
    {
        const string Seal = "Library/revisado.txt";
        static object Call(string name, params object[] a) => typeof(ReleaseBuilder).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, a);
        static string Sign => PlayerSettings.bundleVersion + " " + EditorUserBuildSettings.activeBuildTarget;
        static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        public static void Revisar()
        {
            File.Delete(Seal); Ligeros.Apply(); SceneSlimmer.PackGround(); PerfAtlases.Rebuild(); bool ok = (bool)Call("ScenesHaveScripts", new object[] { Scenes }) && (bool)Call("AnimationsReady");
            if (ok) File.WriteAllText(Seal, Sign); Debug.Log("[Pasos] revisado: " + ok + " " + Sign); EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void Windows()
        {
            Checked(); PlayerSettings.productName = ReleaseBuilder.ProductName; PlayerSettings.MTRendering = true; PlayerSettings.graphicsJobs = true; PlayerSettings.gpuSkinning = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, true); Call("ApplyIcon"); if (Directory.Exists("ERYNDOR")) Directory.Delete("ERYNDOR", true);
            Build("ERYNDOR/ERYNDOR.exe", BuildTarget.StandaloneWindows64);
        }

        /// <summary>The same settings as ReleaseBuilder.BuildAndroid.</summary>
        public static void Android()
        {
            Checked(); var v = System.Version.Parse(PlayerSettings.bundleVersion); var android = UnityEditor.Build.NamedBuildTarget.Android; PlayerSettings.productName = ReleaseBuilder.ProductName;
            PlayerSettings.SetApplicationIdentifier(android, ReleaseBuilder.AndroidId); PlayerSettings.Android.bundleVersionCode = v.Major * 10000 + v.Minor * 100 + v.Build;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; ReleaseBuilder.OldPhones(); PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.Android.startInFullscreen = true; PlayerSettings.Android.renderOutsideSafeArea = false;
            EditorUserBuildSettings.buildAppBundle = false; Call("ApplyIcon"); Call("ApplyAndroidIcons"); Directory.CreateDirectory("Builds");
            Build("Builds/ERYNDOR-v" + v + "-Android.apk", BuildTarget.Android);
        }

        static void Checked() { if (!File.Exists(Seal) || File.ReadAllText(Seal) != Sign) { Debug.LogError("[Pasos] falta Revisar para " + Sign); EditorApplication.Exit(2); throw new Exception("sin revisar"); } }

        static void Build(string to, BuildTarget target)
        {
            EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = to, target = target, options = BuildOptions.CompressWithLz4HC });
            Debug.Log($"[Pasos] {r.summary.result} {to} {r.summary.totalSize >> 20} MB en {r.summary.totalTime.TotalMinutes:0.0} min, {r.summary.totalErrors} errores"); EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
