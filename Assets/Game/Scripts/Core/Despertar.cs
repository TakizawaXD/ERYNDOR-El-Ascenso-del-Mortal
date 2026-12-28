using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Two favours to the player's computer (2026-12-28). While the menu is up, the files of the game are read once in the background so that
    /// entering the world finds them in memory instead of on a slow disk; and Windows is told not to replace a window that is busy for a few
    /// seconds with the white "No responde" one.</summary>
    static class Despertar
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] static extern void DisableProcessWindowsGhosting();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void Quiet() { try { DisableProcessWindowsGhosting(); } catch (System.Exception) { } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ahead()
        {
            if (SystemInfo.systemMemorySize < 3500) return; string dir = Application.dataPath;
            new Thread(() =>
            {
                try
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew(); long read = 0; var box = new byte[1 << 20];
                    foreach (var f in Directory.GetFiles(dir)) { if (!f.EndsWith(".unity3d") && !Path.GetFileName(f).StartsWith("level") && !Path.GetFileName(f).StartsWith("sharedassets")) continue; using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20, FileOptions.SequentialScan); int n; while ((n = s.Read(box, 0, box.Length)) > 0) read += n; }
                    Debug.Log($"[Carga] leídos por adelantado {read >> 20} MB en {clock.ElapsedMilliseconds} ms");
                }
                catch (System.Exception) { }
            }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Lectura adelantada" }.Start();
        }
#endif
    }
}
