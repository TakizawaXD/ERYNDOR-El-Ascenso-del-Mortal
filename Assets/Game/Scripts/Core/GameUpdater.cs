using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace WoodsGame
{
    /// <summary>Auto-updater. On start the game asks GitHub for the latest release of the repo, compares its tag
    /// (v1.2.3) with <see cref="Application.version"/> (Player Settings → Version) and, when the release is newer,
    /// downloads its Windows zip, checks it, and hands over to a small script that waits for the game to close,
    /// copies the new files over the install folder and starts the game again. Saves live in PlayerPrefs (the Windows
    /// registry, keyed by company + product name), outside the install folder, so they survive every update.</summary>
    public static class GameUpdater
    {
        public const string Owner = "TakizawaXD";
        public const string Repo = "ERYNDOR-El-Ascenso-del-Mortal";
        /// <summary>The release asset the updater downloads: the zip whose name ends like this.</summary>
        public const string WindowsSuffix = "-Windows.zip";
        /// <summary>The phone build of a release (2026-11-30): an .apk the player downloads and installs over the old one.</summary>
        public const string AndroidSuffix = "-Android.apk";
        public static string AssetSuffix => Application.platform == RuntimePlatform.Android ? AndroidSuffix : WindowsSuffix;
        /// <summary>Windows replaces its own files and restarts; a phone can only download the new .apk and let the system install it.</summary>
        public static bool CanSelfInstall => Application.platform == RuntimePlatform.WindowsPlayer;
        /// <summary>Where the newer build found by Check() can be downloaded.</summary>
        public static string DownloadUrl => _asset != null ? _asset.browser_download_url : null;

        static string LatestUrl => $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest";

        public enum Phase { Idle, Checking, UpToDate, Available, Downloading, Installing, Failed }

        public static Phase State { get; private set; } = Phase.Idle;
        public static float Progress { get; private set; }
        public static string Error { get; private set; }
        public static string LatestVersion { get; private set; }
        public static string CurrentVersion => Application.version;

        /// <summary>True only in a Windows player build: the editor and other platforms never update themselves.</summary>
        public static bool Supported =>
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
            true;
#else
            false;
#endif

        // ---------------------------------------------------------------- GitHub JSON
        [Serializable] class ReleaseJson { public string tag_name; public string name; public bool draft; public bool prerelease; public AssetJson[] assets; }
        [Serializable] class AssetJson { public string name; public string browser_download_url; public long size; public string digest; }

        static AssetJson _asset;

        // ---------------------------------------------------------------- versions
        /// <summary>"v1.2.3", "1.2", "V2.0.0-beta" → comparable Version (missing parts are 0). Null when unreadable.</summary>
        public static Version Parse(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return null;
            v = v.Trim().TrimStart('v', 'V');
            int cut = v.IndexOfAny(new[] { '-', '+', ' ' });
            if (cut >= 0) v = v.Substring(0, cut);
            var parts = v.Split('.');
            var n = new int[3];
            for (int i = 0; i < parts.Length && i < 3; i++)
                if (!int.TryParse(parts[i], out n[i]) || n[i] < 0) return null;
            return new Version(n[0], n[1], n[2]);
        }

        /// <summary>True when <paramref name="latest"/> is a strictly higher version than <paramref name="current"/>.</summary>
        public static bool IsNewer(string latest, string current)
        {
            var l = Parse(latest); var c = Parse(current);
            return l != null && c != null && l > c;
        }

        // ---------------------------------------------------------------- check
        /// <summary>Asks GitHub for the latest release. Ends in UpToDate, Available or Failed.</summary>
        public static IEnumerator Check()
        {
            State = Phase.Checking; Error = null; _asset = null;
            LeaveTempFolder();
            using (var req = UnityWebRequest.Get(LatestUrl))
            {
                req.SetRequestHeader("User-Agent", "ERYNDOR-Updater");
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                req.timeout = 10;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    // 404 = the repo has no release yet: nothing to update, not an error worth showing
                    if (req.responseCode == 404) { State = Phase.UpToDate; yield break; }
                    Fail("No se pudo comprobar si hay actualizaciones: " + req.error); yield break;
                }
                ReleaseJson rel;
                try { rel = JsonUtility.FromJson<ReleaseJson>(req.downloadHandler.text); }
                catch (Exception e) { Fail("Respuesta de actualización no válida: " + e.Message); yield break; }
                if (rel == null || rel.draft || rel.prerelease || !IsNewer(rel.tag_name, CurrentVersion)) { State = Phase.UpToDate; yield break; }
                if (rel.assets != null)
                    foreach (var a in rel.assets)
                        if (a.name != null && a.name.EndsWith(AssetSuffix, StringComparison.OrdinalIgnoreCase)) { _asset = a; break; }
                if (_asset == null) { State = Phase.UpToDate; Debug.LogWarning($"[Updater] La release {rel.tag_name} no tiene un archivo *{AssetSuffix}"); yield break; }
                LatestVersion = Parse(rel.tag_name).ToString();
                State = Phase.Available;
            }
        }

        // ---------------------------------------------------------------- download + install
        /// <summary>Downloads the zip found by <see cref="Check"/>, verifies it and starts the installer; then quits the game.</summary>
        public static IEnumerator DownloadAndInstall()
        {
            if (State != Phase.Available || _asset == null) yield break;
            State = Phase.Downloading; Progress = 0;
            // 2026-11-30: a fresh folder each time. The old fixed "ERYNDOR_update" could stay locked (the game
            // relaunched by the previous update kept it as its working folder), and every later update failed.
            CleanOldWork();
            string work = Path.Combine(Path.GetTempPath(), "ERYNDOR_update_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            string zip = Path.Combine(work, "update.zip");
            try { Directory.CreateDirectory(work); }
            catch (Exception e) { Fail("No se pudo preparar la descarga. Cierra el juego y vuelve a abrirlo.", e.Message); yield break; }

            using (var req = new UnityWebRequest(_asset.browser_download_url, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(zip) { removeFileOnAbort = true };
                req.SetRequestHeader("User-Agent", "ERYNDOR-Updater");
                var op = req.SendWebRequest();
                while (!op.isDone) { Progress = req.downloadProgress; yield return null; }
                if (req.result != UnityWebRequest.Result.Success) { Fail("Falló la descarga. Revisa tu conexión.", req.error); yield break; }
            }
            Progress = 1;

            // integrity: size always, SHA-256 when GitHub publishes it ("sha256:…")
            var info = new FileInfo(zip);
            if (!info.Exists || (_asset.size > 0 && info.Length != _asset.size)) { Fail("La descarga está incompleta."); yield break; }
            if (!string.IsNullOrEmpty(_asset.digest) && _asset.digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            {
                string want = _asset.digest.Substring(7).ToLowerInvariant(), got;
                using (var sha = SHA256.Create()) using (var fs = File.OpenRead(zip))
                    got = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (got != want) { Fail("La descarga está dañada (checksum distinto)."); yield break; }
            }

            State = Phase.Installing;
            try { StartInstaller(work, zip); }
            catch (Exception e) { Fail("No se pudo iniciar la instalación.", e.Message); yield break; }
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        /// <summary>Writes and launches a batch script that waits for this process to exit, unpacks the zip
        /// (Windows' built-in tar.exe), mirrors it over the install folder and relaunches the game.</summary>
        static void StartInstaller(string work, string zip)
        {
            string installDir = Path.GetDirectoryName(Application.dataPath);           // <install>/<Game>_Data → <install>
            string dataName = Path.GetFileName(Application.dataPath);                    // "ERYNDOR_Data" → "ERYNDOR.exe" (works on Mono and IL2CPP)
            string exe = Path.Combine(installDir, dataName.Substring(0, dataName.Length - "_Data".Length) + ".exe");
            int pid = Process.GetCurrentProcess().Id;
            string files = Path.Combine(work, "files");
            string log = Path.Combine(work, "update.log");
            string bat = Path.Combine(work, "update.bat");

            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine($"cd /d \"{installDir}\"");                                   // never sit inside the temp folder
            sb.AppendLine($"set \"LOG={log}\"");
            sb.AppendLine("echo Actualizando ERYNDOR... > \"%LOG%\"");
            // wait (max ~60 s) for the game to close so its files are no longer locked
            sb.AppendLine("set /a tries=0");
            sb.AppendLine(":wait");
            sb.AppendLine($"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul");
            sb.AppendLine("if not errorlevel 1 ( set /a tries+=1 & if %tries% lss 60 ( timeout /t 1 /nobreak >nul & goto wait ) )");
            sb.AppendLine($"mkdir \"{files}\" >nul 2>&1");
            sb.AppendLine($"tar -xf \"{zip}\" -C \"{files}\" >> \"%LOG%\" 2>&1");
            sb.AppendLine("if errorlevel 1 goto fail");
            // copy over the install folder (robocopy: 0-7 = success, 8+ = error)
            sb.AppendLine($"robocopy \"{files}\" \"{installDir}\" /E /R:3 /W:1 /NFL /NDL /NP >> \"%LOG%\" 2>&1");
            sb.AppendLine("if errorlevel 8 goto fail");
            sb.AppendLine($"start \"\" /D \"{installDir}\" \"{exe}\"");
            sb.AppendLine($"rmdir /s /q \"{files}\" >nul 2>&1");
            sb.AppendLine($"(goto) 2>nul & rmdir /s /q \"{work}\"");                     // the script removes its own folder
            sb.AppendLine(":fail");
            sb.AppendLine("echo ERROR durante la actualizacion. >> \"%LOG%\"");
            sb.AppendLine($"start \"\" /D \"{installDir}\" \"{exe}\"");
            sb.AppendLine("exit /b 1");
            File.WriteAllText(bat, sb.ToString(), new UTF8Encoding(false));

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{bat}\"\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = installDir,
            });
        }

        /// <summary>Short message for the player; the technical detail only goes to the log.</summary>
        static void Fail(string msg, string detail = null)
        {
            Error = msg; State = Phase.Failed;
            Debug.LogWarning("[Updater] " + msg + (detail != null ? " | " + detail : ""));
        }

        /// <summary>A game relaunched by an older updater starts with the temp folder as its working folder,
        /// which locks it. Move to the install folder so it can be cleaned.</summary>
        static void LeaveTempFolder()
        {
            if (!CanSelfInstall) return;
            try { Directory.SetCurrentDirectory(Path.GetDirectoryName(Application.dataPath)); } catch { }
        }

        /// <summary>Best-effort removal of folders left by earlier updates; one that is still locked is just skipped.</summary>
        static void CleanOldWork()
        {
            try
            {
                foreach (var d in Directory.GetDirectories(Path.GetTempPath(), "ERYNDOR_update*"))
                    try { Directory.Delete(d, true); } catch { }
            }
            catch { }
        }
    }
}
