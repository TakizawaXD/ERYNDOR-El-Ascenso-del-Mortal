using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace WoodsGame
{
    /// <summary>The player's ERYNDOR account (2026-12-04): sign in with the e-mail and password made on the website,
    /// stay signed in between sessions (refresh token in PlayerPrefs), and keep the three save slots in the cloud
    /// (Supabase table cloud_saves). Accounts are created on the web (eryndor-mu.vercel.app/cuenta), never in the game.
    /// Everything is asynchronous and optional: without an account or without internet the game plays as always.</summary>
    public static partial class Account
    {
        // Public by design (a Supabase "publishable" key): the table rules (RLS) are what keep each player's data private.
        public const string Url = "https://upanuojuzcwpgtrnawrf.supabase.co";
        public const string Key = "sb_publishable_J_I5EGsgy58oGPMcG4W_hg_J2knpER1";
        public const string RegisterPage = "https://eryndor-mu.vercel.app/cuenta#registro";
        public const string AccountPage = "https://eryndor-mu.vercel.app/perfil";   // cuenta, misiones y logros

        const string PRefresh = "eryndor_acc_refresh", PEmail = "eryndor_acc_email", PUser = "eryndor_acc_user", PUid = "eryndor_acc_uid";

        public static bool SignedIn => !string.IsNullOrEmpty(_refresh) && !string.IsNullOrEmpty(UserId);
        public static string Email { get; private set; } = "";
        public static string Username { get; private set; } = "";
        public static string UserId { get; private set; } = "";
        /// <summary>The name shown in rooms and on the title: the adventurer name, or the e-mail's first part.</summary>
        public static string DisplayName => !string.IsNullOrEmpty(Username) ? Username : (Email.Contains("@") ? Email.Substring(0, Email.IndexOf('@')) : Email);

        /// <summary>Fired (on the main thread) whenever the signed-in state or the cloud slots change.</summary>
        public static event Action Changed;
        /// <summary>A short line about the last cloud operation, for the menu ("Partidas sincronizadas", "Sin conexión"...).</summary>
        public static string Status { get; private set; } = "";
        public static bool Busy { get; private set; }

        static string _access = "", _refresh = "";
        static float _accessUntil;
        static bool _loaded;

        // ------------------------------------------------------------------ runner
        class Runner : MonoBehaviour
        {
            void OnApplicationQuit() { if (_pendingSlot >= 0) FlushUploadNow(); }
        }
        static Runner _runner;
        static Runner R
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject("Account") { hideFlags = HideFlags.HideInHierarchy };
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _runner = go.AddComponent<Runner>();
                }
                return _runner;
            }
        }
        static void Run(IEnumerator co) { if (Application.isPlaying) R.StartCoroutine(co); }
        static void Raise() { try { Changed?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }

        // ------------------------------------------------------------------ JSON shapes
        [Serializable] class AuthUser { public string id, email; public UserMeta user_metadata; }
        [Serializable] class UserMeta { public string username; }
        [Serializable] class AuthResponse { public string access_token, refresh_token; public int expires_in; public AuthUser user; }
        [Serializable] class AuthError { public string error, error_description, msg, message, error_code; }
        [Serializable] class Profile { public string username; }
        [Serializable] class ProfileList { public Profile[] items; }
        [Serializable] public class CloudSlot { public int slot; public string data, hero, class_id, updated_at; public int level, day; }
        [Serializable] class CloudSlotList { public CloudSlot[] items; }
        [Serializable] class Upsert { public int slot; public string data, hero, class_id; public int level, day; }

        static T Parse<T>(string json) where T : class { try { return JsonUtility.FromJson<T>(json); } catch { return null; } }
        static T[] ParseArray<T, TList>(string json, Func<TList, T[]> pick) where TList : class
        {
            var l = Parse<TList>("{\"items\":" + (string.IsNullOrEmpty(json) ? "[]" : json) + "}");
            return l != null ? pick(l) ?? new T[0] : new T[0];
        }

        // ------------------------------------------------------------------ start-up
        /// <summary>Restores the saved session (call once at start; cheap if there is none).</summary>
        public static void Init()
        {
            if (_loaded) return;
            _loaded = true;
            _refresh = PlayerPrefs.GetString(PRefresh, "");
            Email = PlayerPrefs.GetString(PEmail, "");
            Username = PlayerPrefs.GetString(PUser, "");
            UserId = PlayerPrefs.GetString(PUid, "");
            if (SignedIn) Run(RefreshThenSync());
        }

        static IEnumerator RefreshThenSync()
        {
            bool ok = false;
            yield return Refresh(r => ok = r);
            if (ok) yield return SyncAll();
            Raise();
        }

        // ------------------------------------------------------------------ sign in / out
        /// <summary>Signs in with e-mail and password. done(ok, message in Spanish).</summary>
        public static void SignIn(string email, string password, Action<bool, string> done)
        {
            Run(SignInCo(email.Trim(), password, done));
        }

        static IEnumerator SignInCo(string email, string password, Action<bool, string> done)
        {
            Busy = true; Raise();
            string body = "{\"email\":" + Q(email) + ",\"password\":" + Q(password) + "}";
            string text = null; long code = 0;
            yield return Send("POST", "/auth/v1/token?grant_type=password", body, false, (c, t) => { code = c; text = t; });
            Busy = false;
            if (code == 200 && Adopt(Parse<AuthResponse>(text)))
            {
                Status = "";
                yield return LoadProfile();
                yield return SyncAll();
                Raise();
                done?.Invoke(true, $"¡Bienvenido, {DisplayName}!");
                yield break;
            }
            Raise();
            done?.Invoke(false, ErrorText(code, text));
        }

        public static void SignOut()
        {
            if (!string.IsNullOrEmpty(_access))
            {
                string tok = _access;
                if (WorldOpen) Run(Send("PATCH", "/rest/v1/worlds?host_id=eq." + UnityWebRequest.EscapeURL(UserId), "{\"open\":false}", true, (c, t) => { }, tok));   // close your world first
                Run(Send("POST", "/auth/v1/logout", "{}", true, (c, t) => { }, tok));
            }
            _access = _refresh = ""; Email = Username = UserId = ""; _accessUntil = 0; Status = "";
            WorldOpen = false; FriendCode = ""; PlayerPrefs.DeleteKey(PFriend);
            PlayerPrefs.DeleteKey(PRefresh); PlayerPrefs.DeleteKey(PEmail); PlayerPrefs.DeleteKey(PUser); PlayerPrefs.DeleteKey(PUid);
            PlayerPrefs.Save();
            Raise();
        }

        /// <summary>Opens the website's sign-up page in the browser.</summary>
        public static void OpenRegister() => Application.OpenURL(RegisterPage);

        static bool Adopt(AuthResponse a)
        {
            if (a == null || string.IsNullOrEmpty(a.access_token)) return false;
            _access = a.access_token;
            if (!string.IsNullOrEmpty(a.refresh_token)) _refresh = a.refresh_token;
            _accessUntil = Time.realtimeSinceStartup + Mathf.Max(60, a.expires_in) - 60f;
            if (a.user != null)
            {
                if (!string.IsNullOrEmpty(a.user.id)) UserId = a.user.id;
                if (!string.IsNullOrEmpty(a.user.email)) Email = a.user.email;
                if (a.user.user_metadata != null && !string.IsNullOrEmpty(a.user.user_metadata.username) && string.IsNullOrEmpty(Username))
                    Username = a.user.user_metadata.username;
            }
            Remember();
            return true;
        }

        static void Remember()
        {
            PlayerPrefs.SetString(PRefresh, _refresh); PlayerPrefs.SetString(PEmail, Email);
            PlayerPrefs.SetString(PUser, Username); PlayerPrefs.SetString(PUid, UserId);
            PlayerPrefs.Save();
        }

        static IEnumerator Refresh(Action<bool> done)
        {
            if (string.IsNullOrEmpty(_refresh)) { done(false); yield break; }
            string text = null; long code = 0;
            yield return Send("POST", "/auth/v1/token?grant_type=refresh_token", "{\"refresh_token\":" + Q(_refresh) + "}", false, (c, t) => { code = c; text = t; });
            if (code == 200 && Adopt(Parse<AuthResponse>(text))) { yield return LoadProfile(); done(true); yield break; }
            if (code == 400 || code == 401 || code == 403)
            {
                // the session was closed elsewhere or expired for good: sign out quietly
                SignOut();
                Status = "Tu sesión caducó: vuelve a iniciar sesión.";
            }
            else Status = "Sin conexión con la nube.";
            done(false);
        }

        static IEnumerator EnsureToken(Action<bool> done)
        {
            if (!SignedIn) { done(false); yield break; }
            if (!string.IsNullOrEmpty(_access) && Time.realtimeSinceStartup < _accessUntil) { done(true); yield break; }
            yield return Refresh(done);
        }

        static IEnumerator LoadProfile()
        {
            string text = null; long code = 0;
            yield return Send("GET", "/rest/v1/profiles?select=username&id=eq." + UnityWebRequest.EscapeURL(UserId), null, true, (c, t) => { code = c; text = t; });
            if (code != 200) yield break;
            var list = ParseArray<Profile, ProfileList>(text, l => l.items);
            if (list.Length > 0 && !string.IsNullOrEmpty(list[0].username)) { Username = list[0].username; Remember(); }
        }

        // ------------------------------------------------------------------ cloud saves
        /// <summary>The cloud copies (filled by the last sync; index = slot, null = none).</summary>
        public static readonly CloudSlot[] Cloud = new CloudSlot[SaveSystem.Slots];

        /// <summary>Brings both sides up to date: a slot only in the cloud is downloaded, one only here is uploaded,
        /// and when both exist the most recently played one wins (the other is kept as "_bak" in PlayerPrefs).</summary>
        public static void Sync(Action done = null) => Run(SyncWrap(done));
        static IEnumerator SyncWrap(Action done) { yield return SyncAll(); Raise(); done?.Invoke(); }

        static IEnumerator SyncAll()
        {
            bool ok = false;
            yield return EnsureToken(r => ok = r);
            if (!ok) yield break;
            Busy = true; Raise();
            string text = null; long code = 0;
            yield return Send("GET", "/rest/v1/cloud_saves?select=slot,data,hero,class_id,level,day,updated_at&order=slot", null, true, (c, t) => { code = c; text = t; });
            if (code != 200) { Busy = false; Status = code == 404 ? "La nube aún no está preparada." : "No se pudo leer la nube."; yield break; }
            for (int i = 0; i < Cloud.Length; i++) Cloud[i] = null;
            foreach (var c in ParseArray<CloudSlot, CloudSlotList>(text, l => l.items))
                if (c != null && c.slot >= 0 && c.slot < Cloud.Length) Cloud[c.slot] = c;

            int down = 0, up = 0;
            for (int slot = 0; slot < SaveSystem.Slots; slot++)
            {
                string local = SaveSystem.Raw(slot);
                var cloud = Cloud[slot];
                if (cloud == null || string.IsNullOrEmpty(cloud.data))
                {
                    if (!string.IsNullOrEmpty(local)) { yield return UploadCo(slot, local); up++; }
                    continue;
                }
                if (string.IsNullOrEmpty(local)) { SaveSystem.WriteRaw(slot, cloud.data); down++; continue; }
                if (local == cloud.data) continue;
                long lt = SaveSystem.SavedAt(local), ct = SaveSystem.SavedAt(cloud.data);
                if (ct > lt) { SaveSystem.Backup(slot); SaveSystem.WriteRaw(slot, cloud.data); down++; }
                else if (lt > ct) { yield return UploadCo(slot, local); up++; }
            }
            if (down > 0) PlayerPrefs.Save();
            Busy = false;
            Status = down > 0 ? $"{down} partida(s) descargada(s) de la nube." : up > 0 ? "Partidas subidas a la nube." : "Partidas sincronizadas.";
        }

        static int _pendingSlot = -1;
        static string _pendingData;
        static float _nextUpload;
        static bool _uploading;

        /// <summary>Queues the active slot for upload (called when a save reaches the disk). Uploads are spaced
        /// a little so the frequent rest-point saves don't each send a request.</summary>
        public static void QueueUpload(int slot, string json)
        {
            if (!SignedIn || !Application.isPlaying || string.IsNullOrEmpty(json)) return;
            _pendingSlot = slot; _pendingData = json;
            if (!_uploading) Run(UploadLoop());
        }

        static IEnumerator UploadLoop()
        {
            _uploading = true;
            while (_pendingSlot >= 0)
            {
                while (Time.realtimeSinceStartup < _nextUpload) yield return null;
                int slot = _pendingSlot; string data = _pendingData;
                _pendingSlot = -1; _pendingData = null;
                bool ok = false;
                yield return EnsureToken(r => ok = r);
                if (ok) yield return UploadCo(slot, data);
                _nextUpload = Time.realtimeSinceStartup + 20f;
            }
            _uploading = false;
        }

        static IEnumerator UploadCo(int slot, string data)
        {
            var s = Parse<PlayerState>(data);
            var u = new Upsert { slot = slot, data = data, hero = s != null ? s.heroName ?? "" : "", class_id = s != null ? s.classId ?? "" : "",
                                 level = s != null ? s.level : 1, day = s != null ? s.day : 1 };
            long code = 0;
            yield return Send("POST", "/rest/v1/cloud_saves?on_conflict=user_id,slot", JsonUtility.ToJson(u), true, (c, t) => code = c,
                              null, "resolution=merge-duplicates,return=minimal");
            if (code >= 200 && code < 300)
            {
                Cloud[slot] = new CloudSlot { slot = slot, data = data, hero = u.hero, class_id = u.class_id, level = u.level, day = u.day, updated_at = DateTime.UtcNow.ToString("o") };
                Status = "Partida guardada en la nube.";
            }
            else Status = "No se pudo subir la partida (se guardó en este PC).";
            Raise();
        }

        /// <summary>Last chance when the game closes: a blocking upload of the queued slot (at most a few seconds).</summary>
        static void FlushUploadNow()
        {
            if (string.IsNullOrEmpty(_access) || _pendingSlot < 0) return;
            var s = Parse<PlayerState>(_pendingData);
            var u = new Upsert { slot = _pendingSlot, data = _pendingData, hero = s != null ? s.heroName ?? "" : "", class_id = s != null ? s.classId ?? "" : "",
                                 level = s != null ? s.level : 1, day = s != null ? s.day : 1 };
            using (var req = Make("POST", "/rest/v1/cloud_saves?on_conflict=user_id,slot", JsonUtility.ToJson(u), _access, "resolution=merge-duplicates,return=minimal"))
            {
                req.timeout = 4;
                var op = req.SendWebRequest();
                var until = DateTime.UtcNow.AddSeconds(4);
                while (!op.isDone && DateTime.UtcNow < until) System.Threading.Thread.Sleep(20);
            }
            _pendingSlot = -1;
        }

        // ------------------------------------------------------------------ HTTP
        static UnityWebRequest Make(string method, string path, string body, string token, string prefer = null)
        {
            var req = new UnityWebRequest(Url + path, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 15 };
            if (body != null) req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.SetRequestHeader("apikey", Key);
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("Authorization", "Bearer " + token);
            if (!string.IsNullOrEmpty(prefer)) req.SetRequestHeader("Prefer", prefer);
            return req;
        }

        static IEnumerator Send(string method, string path, string body, bool auth, Action<long, string> done, string token = null, string prefer = null)
        {
            using (var req = Make(method, path, body, auth ? (token ?? _access) : null, prefer))
            {
                yield return req.SendWebRequest();
                long code = req.result == UnityWebRequest.Result.ConnectionError ? 0 : req.responseCode;
                done(code, req.downloadHandler != null ? req.downloadHandler.text : "");
            }
        }

        static string Q(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }

        /// <summary>Supabase's error, in the game's Spanish.</summary>
        static string ErrorText(long code, string text)
        {
            if (code == 0) return "Sin conexión. Revisa tu internet.";
            var e = Parse<AuthError>(text);
            string m = ((e?.msg ?? "") + " " + (e?.error_description ?? "") + " " + (e?.message ?? "") + " " + (e?.error_code ?? "")).ToLowerInvariant();
            if (m.Contains("invalid login") || m.Contains("invalid_credentials")) return "Correo o contraseña incorrectos.";
            if (m.Contains("not confirmed")) return "Confirma tu correo con el enlace que te enviamos.";
            if (code == 429 || m.Contains("rate limit")) return "Demasiados intentos. Espera un minuto.";
            if (code >= 500) return "El servidor no responde. Prueba más tarde.";
            return "No se pudo iniciar sesión.";
        }
    }
}
