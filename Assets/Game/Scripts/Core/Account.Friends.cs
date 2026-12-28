using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace WoodsGame
{
    /// <summary>«Invitar a tu mundo» (2026-12-05): every account has a friend code (K7QX-29). Opening your world publishes
    /// a row in Supabase (table worlds) that stays alive while you play; a friend types your code and find_world tells
    /// them whose world it is and whether it is open. The live connection (positions, combat) goes through Coop.Backend
    /// using the friend code as the room name. SQL: supabase/amigos_y_mundos.sql.</summary>
    public static partial class Account
    {
        [Serializable] public class FriendWorld
        {
            public string host_name, hero, class_id, place;
            public int level, players, max_players;
            public bool online;
        }
        [Serializable] class FriendWorldList { public FriendWorld[] items; }
        /// <summary>A public room anyone can enter (list_public_worlds).</summary>
        [Serializable] public class PublicWorld
        {
            public string code, host_name, hero, class_id, place;
            public int level, players, max_players;
        }
        [Serializable] class PublicWorldList { public PublicWorld[] items; }
        [Serializable] class WorldRow { public string hero, class_id, place; public int level, players, max_players; public bool open, is_public; }

        const string PFriend = "eryndor_acc_friend", PRecent = "eryndor_friends_recent";

        /// <summary>Your friend code ("" until loaded; LoadFriendCode fills it).</summary>
        public static string FriendCode { get; private set; } = "";
        /// <summary>True while your world is open to your friends (a heartbeat keeps it alive).</summary>
        public static bool WorldOpen { get; private set; }
        /// <summary>Public: your open world shows in «Salas abiertas» and anyone can enter. Otherwise only with your code.</summary>
        public static bool WorldPublic
        {
            get => PlayerPrefs.GetInt("eryndor_world_public", 1) == 1;
            set { PlayerPrefs.SetInt("eryndor_world_public", value ? 1 : 0); PlayerPrefs.Save(); if (WorldOpen) Run(BeatCo(null)); Changed?.Invoke(); }
        }
        public const float WorldBeatEvery = 30f;

        static string Normal(string code)
        {
            var s = (code ?? "").Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
            return s.Length == 6 ? s.Substring(0, 4) + "-" + s.Substring(4) : s;
        }

        public static void LoadFriendCode(Action<string> done)
        {
            if (string.IsNullOrEmpty(FriendCode)) FriendCode = PlayerPrefs.GetString(PFriend, "");
            Run(LoadFriendCodeCo(done));
        }

        static IEnumerator LoadFriendCodeCo(Action<string> done)
        {
            bool ok = false;
            yield return EnsureToken(o => ok = o);
            if (!ok) { done?.Invoke(FriendCode); yield break; }
            long code = 0; string text = null;
            yield return Send("POST", "/rest/v1/rpc/my_friend_code", "{}", true, (c, t) => { code = c; text = t; });
            if (code == 200 && !string.IsNullOrEmpty(text) && text.Length > 2 && text != "null")
            {
                FriendCode = text.Trim().Trim('"');
                PlayerPrefs.SetString(PFriend, FriendCode);
            }
            else if (code == 404) Status = "Falta preparar los códigos de amigo en el servidor.";
            done?.Invoke(FriendCode);
        }

        /// <summary>Looks a friend's world up by code. done(world or null, error message).</summary>
        public static void FindWorld(string friendCode, Action<FriendWorld, string> done) => Run(FindWorldCo(Normal(friendCode), done));

        static IEnumerator FindWorldCo(string friendCode, Action<FriendWorld, string> done)
        {
            bool ok = false;
            yield return EnsureToken(o => ok = o);
            if (!ok) { done(null, "Inicia sesión para entrar en el mundo de un amigo."); yield break; }
            if (friendCode.Length != 7) { done(null, "El código tiene 6 letras y números (por ejemplo K7QX-29)."); yield break; }
            if (friendCode == FriendCode) { done(null, "Ese es tu propio código: dáselo a tus amigos."); yield break; }
            long code = 0; string text = null;
            yield return Send("POST", "/rest/v1/rpc/find_world", "{\"p_code\":" + Q(friendCode) + "}", true, (c, t) => { code = c; text = t; });
            if (code == 0) { done(null, "Sin conexión. Revisa tu internet."); yield break; }
            if (code != 200) { done(null, "El servidor no respondió. Prueba de nuevo."); yield break; }
            var list = ParseArray<FriendWorld, FriendWorldList>(text, l => l.items);
            if (list.Length == 0) { done(null, $"No hay ningún aventurero con el código {friendCode}."); yield break; }
            Remember(friendCode, list[0].host_name);
            done(list[0], null);
        }

        /// <summary>The public rooms alive right now (not yours). done(list or null, error message).</summary>
        public static void ListPublicWorlds(Action<List<PublicWorld>, string> done) => Run(ListPublicCo(done));

        static IEnumerator ListPublicCo(Action<List<PublicWorld>, string> done)
        {
            bool ok = false;
            yield return EnsureToken(o => ok = o);
            if (!ok) { done(null, "Inicia sesión para ver las salas abiertas."); yield break; }
            long code = 0; string text = null;
            yield return Send("POST", "/rest/v1/rpc/list_public_worlds", "{}", true, (c, t) => { code = c; text = t; });
            if (code == 0) { done(null, "Sin conexión. Revisa tu internet."); yield break; }
            if (code == 404) { done(null, "Falta preparar las salas públicas en el servidor."); yield break; }
            if (code != 200) { done(null, "El servidor no respondió. Prueba de nuevo."); yield break; }
            done(new List<PublicWorld>(ParseArray<PublicWorld, PublicWorldList>(text, l => l.items)), null);
        }

        // ------------------------------------------------------------------ your world
        /// <summary>Opens (or closes) your world to your friends. While open, a heartbeat every 30 s keeps it visible.</summary>
        public static void SetWorldOpen(bool open, Action<bool, string> done = null)
        {
            if (open == WorldOpen) { done?.Invoke(true, null); return; }
            WorldOpen = open;
            Run(BeatCo(done));
            if (open) Run(BeatLoop());
            Changed?.Invoke();
        }

        /// <summary>How many adventurers are in your world right now (1 = only you; the co-op backend updates it).</summary>
        public static int WorldPlayers = 1;

        static IEnumerator BeatLoop()
        {
            while (WorldOpen)
            {
                yield return new WaitForSecondsRealtime(WorldBeatEvery);
                if (!WorldOpen || !SignedIn) yield break;
                yield return BeatCo(null);
            }
        }

        static IEnumerator BeatCo(Action<bool, string> done)
        {
            bool ok = false;
            yield return EnsureToken(o => ok = o);
            if (!ok) { WorldOpen = false; done?.Invoke(false, "Inicia sesión para abrir tu mundo."); Changed?.Invoke(); yield break; }
            var s = GameManager.State;
            var row = new WorldRow
            {
                hero = s != null ? s.DisplayName : DisplayName, class_id = s != null ? s.classId : "", level = s != null ? s.level : 1,
                place = s != null ? s.map ?? "" : "", players = Mathf.Clamp(WorldPlayers, 1, Coop.MaxPlayers), max_players = Coop.MaxPlayers, open = WorldOpen, is_public = WorldPublic,
            };
            long code = 0; string text = null;
            yield return Send("POST", "/rest/v1/worlds?on_conflict=host_id", JsonUtility.ToJson(row), true, (c, t) => { code = c; text = t; }, null, "resolution=merge-duplicates,return=minimal");
            bool good = code >= 200 && code < 300;
            if (!good && WorldOpen && code == 404) { WorldOpen = false; Changed?.Invoke(); }
            done?.Invoke(good, good ? null : code == 0 ? "Sin conexión. Revisa tu internet." : code == 404 ? "Falta preparar los mundos en el servidor." : "No se pudo abrir tu mundo.");
        }

        // ------------------------------------------------------------------ recent friends (this PC)
        public class Recent { public string code, name; }

        /// <summary>The last friends whose code you typed (newest first, up to 3).</summary>
        public static List<Recent> RecentFriends()
        {
            var list = new List<Recent>();
            foreach (var part in PlayerPrefs.GetString(PRecent, "").Split('|'))
            {
                var kv = part.Split('=');
                if (kv.Length == 2 && kv[0].Length == 7) list.Add(new Recent { code = kv[0], name = kv[1] });
            }
            return list;
        }

        static void Remember(string code, string name)
        {
            var list = RecentFriends();
            list.RemoveAll(r => r.code == code);
            list.Insert(0, new Recent { code = code, name = (name ?? "").Replace("|", "").Replace("=", "") });
            if (list.Count > 3) list.RemoveRange(3, list.Count - 3);
            PlayerPrefs.SetString(PRecent, string.Join("|", list.ConvertAll(r => r.code + "=" + r.name)));
            PlayerPrefs.Save();
        }

        public static string Pretty(string code) => Normal(code);
    }
}
