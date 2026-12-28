using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WoodsGame.EditorTools
{
    /// <summary>A Windows build to try things on (batch mode): Builds/prueba, no zip, no dialogs, the version untouched.
    /// Unity.exe -batchmode -quit -projectPath ... -executeMethod WoodsGame.EditorTools.PruebaCarga.Windows</summary>
    public static class PruebaCarga
    {
        public static void Windows()
        {
            SceneSlimmer.PackGround(); PerfAtlases.Rebuild(); Directory.CreateDirectory("Builds/prueba");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = "Builds/prueba/ERYNDOR.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC });
            Debug.Log($"[Prueba] {r.summary.result} {r.summary.totalSize >> 20} MB en {r.summary.totalTime.TotalMinutes:0.0} min"); EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
