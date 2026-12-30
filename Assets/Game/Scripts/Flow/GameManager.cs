using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WoodsGame
{
    /// <summary>Open-world flow: new game / continue, death -> last campfire, bosses, victory, pause, enemy respawn.</summary>
    public partial class GameManager : MonoBehaviour
    {
        public static readonly string MenuScene = "MainMenu";
        public static readonly string WorldScene = "World";
        public static readonly string[] Levels = { WorldScene };
        public const float RespawnSeconds = 150f;

        public static PlayerState State = new PlayerState();
        public static int LevelIndex { get; private set; }
        public static bool Paused { get; private set; }
        static int _shut = -1;                                   // the click that closes a window is not also a blow
        public static bool InputBlocked => _shut == Time.frameCount || UIRoot.DialogOpen || WorldUI.PanelOpen || Paused || _transitioning || _ended || PitTrap.HeroFalling || SeaRide.On;   // Paused: online the world keeps running under the menu
        public static bool Ended => _ended;
        /// <summary>A fade (scene load, door, sleep) is running; player input is blocked meanwhile.</summary>
        public static bool Transitioning => _transitioning;
        public static bool Won { get; private set; }
        public static int EnemiesAlive => _enemies.Count;

        static readonly HashSet<EnemyController> _enemies = new HashSet<EnemyController>();
        static bool _transitioning, _ended;
        static GameManager _i;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            // top-down depth: sprites lower on screen draw in front (pivots are at the feet)
            GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            GraphicsSettings.transparencySortAxis = new Vector3(0, 1, 0);
            SceneManager.sceneLoaded += (s, m) => { _enemies.Clear(); _ended = false; Won = false; UIRoot.HideAll(); WorldUI.CloseAll(); SetPaused(false); OnMapLoaded(s); };
        }

        static GameManager I
        {
            get
            {
                if (_i) return _i;
                var go = new GameObject("GameManager");
                DontDestroyOnLoad(go);
                return _i = go.AddComponent<GameManager>();
            }
        }

        // ------------------------------------------------------------ autosave
        const float AutoSaveEvery = 60f;
        float _nextAutoSave;
        static Vector2? _resumeAt;

        /// <summary>Saves the whole game where you stand (progress, inventory, time, position). Rest points still decide
        /// where you come back after dying; Continue starts where you were.</summary>
        public static bool AutoSave(bool toast = false) => AutoSave(toast, true);

        /// <summary>flush: write to disk now (false for the periodic autosave, which reaches the disk every 5 minutes).</summary>
        public static bool AutoSave(bool toast, bool flush)
        {
            var p = PlayerController.Current;
            if (_ended || p == null || p.health.IsDead || LevelInfo.Current == null || State == null) return false;
            if (SeaRide.On || SeaVoyage.On) return false;                      // at sea: it saves on arrival
            State.hp = p.health.hp;
            Vector2 at = p.transform.position;
            // Hell is built at runtime: its saves keep the place of the Earth and come back to the last stone (2026-12-25)
            if (VoidDimension.Contains(at)) State.Set(VoidDimension.InsideFlag); else State.flags.Remove(VoidDimension.InsideFlag);
            if (HellDimension.Contains(at)) State.Set(HellDimension.InsideFlag); else State.flags.Remove(HellDimension.InsideFlag);
            if (!Beyond.Contains(at)) { State.autoX = at.x; State.autoY = at.y; }
            if (string.IsNullOrEmpty(State.saveMap)) State.saveMap = CurrentMap;
            State.Set("world_v3");
            SaveSystem.Save(State, flush || SaveSystem.SinceFlush > 300f);
            if (toast) UIRoot.Toast("PARTIDA GUARDADA", 1.4f);
            return true;
        }

        void OnApplicationQuit() { AutoSave(); SaveSystem.Flush(); }                // whatever was only in memory reaches the disk
        void OnApplicationPause(bool paused) { if (paused) { AutoSave(); SaveSystem.Flush(); } }   // phones: leaving the app

        void Update()
        {
            if (LevelInfo.Current != null && !_ended && !_transitioning && Time.unscaledTime >= _nextAutoSave)
            {
                if (_nextAutoSave > 0f) AutoSave(true, false);              // in memory now, on disk every 5 min (no freeze)
                _nextAutoSave = Time.unscaledTime + AutoSaveEvery;
            }
            if (Coop.Online && Time.timeScale == 0f && (Paused || WorldUI.PanelOpen)) Time.timeScale = 1f;   // the world was opened while paused
            bool inLevel = LevelInfo.Current != null;
            if (!inLevel || _ended || _transitioning || UIRoot.DialogOpen || GraphicsPanel.IsOpen) return;
            if (WorldUI.PanelOpen)
            {
                if (GameInput.Back) { WorldUI.CloseAll(); _shut = Time.frameCount; }
                else if (GameInput.Map) WorldUI.ToggleMap();
                else if (GameInput.Journal) WorldUI.ToggleJournal();
                else if (GameInput.Character) WorldUI.ToggleCharacter();
                else if (GameInput.Inventory) WorldUI.ToggleInventory();
                else if (GameInput.Skills) WorldUI.ToggleSkills();
                else if (GameInput.Album && WorldUI.AlbumOpen || GameInput.News && WorldUI.NewsOpen) WorldUI.CloseAll();
                return;
            }
            if (UIRoot.AccountOpen || UIRoot.DonateOpen) return;                                   // the account panel handles its own Esc
            if (GameInput.Pause || Paused && GameInput.RightClick) { SetPaused(!Paused); _shut = Time.frameCount; }
            else if (!Paused && GameInput.Map) WorldUI.ToggleMap();
            else if (!Paused && GameInput.Journal) WorldUI.ToggleJournal();
            else if (!Paused && GameInput.Character) WorldUI.ToggleCharacter();
            else if (!Paused && GameInput.Inventory) WorldUI.ToggleInventory();
            else if (!Paused && GameInput.Skills) WorldUI.ToggleSkills();
            else if (!Paused && GameInput.Loadout) WorldUI.OpenLoadout();
            else if (!Paused && GameInput.Album) WorldUI.OpenAlbum();
            else if (!Paused && GameInput.News) WorldUI.OpenNews();
        }

        public static void Ensure() { var _ = I; }

        public static void SetLevelFromScene(string sceneName)
        {
            int i = System.Array.IndexOf(Levels, sceneName);
            if (i >= 0) LevelIndex = i;
        }

        // ------------------------------------------------------------ flow
        public static void NewGame() => NewGame(KnightClass.Default);

        /// <summary>Fresh character of the chosen knight class.</summary>
        public static void NewGame(string classId) => NewGame(classId, "");

        public static void NewGame(string classId, string heroName)
        {
            State = PlayerState.NewCharacter(classId, heroName); ClassSelect.Dress(State);
            State.Set("world_v3"); _resumeAt = null;
            LoadMap(MapDB.StartMap, null);              // the adventure starts in the village
        }

        /// <summary>The story again, with the same hero and the same base, in a harder world (Ascension). The finished game is
        /// kept apart (SaveSystem.KeepBefore).</summary>
        public static void NewGamePlus()
        {
            if (!Ascension.Ready) return;
            SaveSystem.KeepBefore(State);
            State = Ascension.Next(State); State.Set("world_v3"); _resumeAt = null; _ended = false;
            UIRoot.HideVictory(); SaveSystem.Save(State); LoadMap(MapDB.StartMap, null);
        }

        public static bool CanContinue => SaveSystem.HasAny;

        public static void Continue()
        {
            var s = SaveSystem.Load();
            State = s ?? new PlayerState();
            State.hp = State.maxHP; State.Mana = State.MaxMana;
            bool v3 = State.Has("world_v3");
            string map = ResumeMap(State);              // the map of the last rest point
            _resumeAt = v3 && State.HasAuto ? new Vector2(State.autoX, State.autoY) : (Vector2?)null;   // ...or where you autosaved
            LoadMap(map, null);
        }

        /// <summary>The overworld map (no gate: the player keeps its builder / rest-point position).</summary>
        public static void LoadWorld() { LoadMap(WorldScene, null); }

        // kept for compatibility with older callers/tests
        public static void LoadLevel(int index) { LoadWorld(); }

        IEnumerator LoadRoutine(string scene)
        {
            _transitioning = true;
            SetPaused(false);
            yield return UIRoot.Fade(1f, 0.35f);
            // in the background behind the loading screen: the world is huge and a plain LoadScene froze the window
            // long enough for Windows to call the game "No responde" (2026-12-07)
            var place = MapDB.Place(scene);
            yield return LoadingScreen.Load(scene, place != null && !string.IsNullOrEmpty(place.title) ? place.title : "EL MUNDO DE ERYNDOR");
            if (scene == WorldScene && VoidDimension.ResumesHere(State)) { yield return null; yield return null; VoidDimension.Resume(); yield return null; }
            else if (scene == WorldScene && HellDimension.ResumesHere(State)) { yield return null; yield return null; HellDimension.Resume(); yield return null; }
            yield return LoadingScreen.Hide(0.3f);
            yield return UIRoot.Fade(0f, 0.35f);
            _transitioning = false;
        }

        /// <summary>Back to the last campfire. Your progress stays; what you carried stayed with your soul where you fell
        /// (HeroSoul, taken in PlayerDied).</summary>
        public static void Respawn()
        {
            _resumeAt = null;                           // dying always sends you to the rest point
            State.hp = State.maxHP; State.Mana = State.MaxMana;
            SaveSystem.Save(State);
            LoadMap(ResumeMap(State), null);
        }

        public static void Retry() { Respawn(); }

        public static void ToMenu()
        {
            AutoSave();
            SetPaused(false);
            I.StartCoroutine(I.MenuRoutine());
        }

        IEnumerator MenuRoutine()
        {
            _transitioning = true;
            yield return UIRoot.Fade(1f, 0.3f);
            UIRoot.HideAll(); WorldUI.CloseAll();
            yield return LoadingScreen.Load(MenuScene, "ERYNDOR");
            yield return LoadingScreen.Hide(0.25f);
            yield return UIRoot.Fade(0f, 0.3f);
            _transitioning = false;
        }

        public static void PlayerDied()
        {
            if (_ended) return;
            _ended = true;
            WorldUI.CloseAll();                   // a camp / shop / conversation never stays open over the death screen
            // the coins stay with your soul where you fell (the bag stays with you, 2026-12-07); saved now, so quitting doesn't bring them back
            var p = PlayerController.Current;
            HeroSoul.Leave(State, SceneManager.GetActiveScene().name, PlayerController.SafeSpot != Vector2.zero ? PlayerController.SafeSpot : p ? (Vector2)p.transform.position : Vector2.zero);
            State.hp = State.maxHP; State.Mana = State.MaxMana;
            State.RefillFlasks();                 // you wake up at the fire with your flasks full
            SaveSystem.Save(State);
            State.hp = 0;
            Sfx.Music(false);
            Sfx.Jingle("defeat");
            UIRoot.ShowGameOver();
        }

        public static void Victory()
        {
            if (_ended) return;
            _ended = true; Won = true;
            State.Set("victory");
            SaveSystem.Save(State);
            Sfx.Music(false);
            Sfx.Jingle("victory");
            UIRoot.ShowVictory();
        }

        /// <summary>Close the victory screen and keep exploring the world.</summary>
        public static void KeepExploring()
        {
            _ended = false;
            UIRoot.HideVictory();
            Sfx.Music(true);
        }

        public static void CompleteLevel() { }   // the open world has no level exits

        // ------------------------------------------------------------ travel (Hell)
        /// <summary>Fades out, moves the player to a point (facing a way), fades in, then runs after.</summary>
        public static void Travel(Vector2 to, Vector2 face, System.Action after = null) { if (!_transitioning) I.StartCoroutine(I.TravelRoutine(to, face, after)); }

        IEnumerator TravelRoutine(Vector2 to, Vector2 face, System.Action after)
        {
            _transitioning = true;
            Sfx.Play("summon", 0.8f);
            yield return UIRoot.Fade(1f, 0.35f);
            var p = PlayerController.Current;
            if (p != null)
            {
                var rb = p.GetComponent<Rigidbody2D>();
                rb.position = to; rb.linearVelocity = Vector2.zero; p.transform.position = to;
                p.Face(face);
            }
            Interior.Current = null; RealmCity.Arrived(to);
            CameraFollow.SnapTo(to + Vector2.up * 0.5f);
            yield return null;
            yield return UIRoot.Fade(0f, 0.35f);
            _transitioning = false;
            after?.Invoke();
        }

        // ------------------------------------------------------------ houses
        public static void EnterInterior(Interior room) { if (room != null && !_transitioning) I.StartCoroutine(I.Door(room, true)); }
        public static void ExitInterior() { if (Interior.Current != null && !_transitioning) I.StartCoroutine(I.Door(Interior.Current, false)); }

        /// <summary>The nearest open ground to a point (2026-12-05: the lighthouse's door left you standing in the sea).</summary>
        public static Vector2 DryGround(Vector2 at)
        {
            var wi = WorldInfo.Current;
            if (wi == null || wi.Walkable(at)) return at;
            for (int r = 1; r <= 6; r++)
                for (int a = 0; a < 16; a++)
                {
                    // prefer below the door (in front of the house), then the sides
                    float ang = -Mathf.PI / 2 + (a % 2 == 0 ? 1 : -1) * ((a + 1) / 2) * Mathf.PI / 8;
                    var c = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (r * 0.5f);
                    if (wi.Walkable(c) && wi.Walkable(c + Vector2.left * 0.3f) && wi.Walkable(c + Vector2.right * 0.3f)) return c;
                }
            return at;
        }

        IEnumerator Door(Interior room, bool enter)
        {
            _transitioning = true;
            Sfx.Play(enter ? "door_open" : "door_close", 0.8f);
            yield return UIRoot.Fade(1f, 0.22f);
            var p = PlayerController.Current;
            if (p != null)
            {
                Vector2 to = enter ? room.entry : DryGround(room.outside);
                var rb = p.GetComponent<Rigidbody2D>();
                rb.position = to; rb.linearVelocity = Vector2.zero; p.transform.position = to;
                p.Face(enter ? Vector2.up : Vector2.down);
            }
            Interior.Current = enter ? room : null;
            Interior.EnteredAt = Time.time;
            CameraFollow.SnapTo(p != null ? (Vector2)p.transform.position + Vector2.up * 0.5f : Vector2.zero);
            yield return null;
            yield return UIRoot.Fade(0f, 0.22f);
            _transitioning = false;
            if (enter) UIRoot.TitleCard(room.title, "");
        }

        /// <summary>Bed: sleep until dawn (at night) or until dusk (by day), full health, save at the bed.</summary>
        public static void Sleep(Vector2 spot) { if (!_transitioning) I.StartCoroutine(I.SleepRoutine(spot)); }

        IEnumerator SleepRoutine(Vector2 spot)
        {
            _transitioning = true;
            bool night = DayNight.IsNight;
            yield return UIRoot.Fade(1f, 0.6f);
            DayNight.SkipTo(night ? DayNight.DawnHour : DayNight.DuskHour);
            State.hp = State.maxHP; State.Mana = State.MaxMana;
            var p = PlayerController.Current;
            if (p != null) p.health.Init(State.maxHP, State.hp);
            SetRestPoint(spot, CurrentMap);
            SaveSystem.Save(State);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return UIRoot.Fade(0f, 0.6f);
            _transitioning = false;
            UIRoot.Toast(night ? "DESCANSAS HASTA EL AMANECER · PARTIDA GUARDADA" : "DESCANSAS HASTA EL ANOCHECER · PARTIDA GUARDADA", 2.6f);
        }

        public static void SetPaused(bool p)
        {
            if (Paused != p) Sfx.Play(p ? "menu_open" : "menu_close", 0.6f);
            Paused = p;
            Time.timeScale = p && !Coop.Online ? 0f : 1f;               // online the pause is only a menu: the others keep playing
            UIRoot.ShowPause(p);
        }

        // ------------------------------------------------------------ enemies
        public static void RegisterEnemy(EnemyController e) { _enemies.Add(e); }

        public static void EnemyKilled(EnemyController e)
        {
            _enemies.Remove(e); LiveCoop.EnemyDied(e);
            Progression.OnEnemyKilled(e);
            if (e.isBoss) KeyItems.NameBoss(!string.IsNullOrEmpty(e.bossFlag) ? e.bossFlag : null, e.displayName);
            if (e.isBoss) I.StartCoroutine(I.BossDown(e.bossFlag, e.transform.position));
        }

        IEnumerator BossDown(string flag, Vector2 where)
        {
            if (string.IsNullOrEmpty(flag)) { UIRoot.HideBoss(); yield break; }   // a roaming boss-like foe (the infernal lich): no milestone
            UIRoot.HideBoss();
            foreach (var sb in FindObjectsByType<SummonerBoss>(FindObjectsSortMode.None)) sb.Crumble();
            yield return new WaitForSeconds(2.5f);
            if (flag == Souls.DevilFlag) { if (string.IsNullOrEmpty(State.ending)) Endings.Offer(Victory); else Victory(); yield break; }          // the Devil, in Hell: the end of the story
            if (Souls.OnBossDown(flag)) yield return new WaitForSeconds(3.4f);  // every boss of the Earth leaves its soul
            if (flag == "boss_F") { UIRoot.TitleCard("EL CORAZÓN HELADO SE APAGA", "LOS PICOS NEVADOS VUELVEN A RESPIRAR"); yield break; }
            if (flag == "boss_I")
            {
                // the Summoner's last breath: his curse passes to the knight
                State.Set(Summoning.CurseFlag);
                var p = PlayerController.Current;
                if (p) { Fx.Spawn(FxKind.Summon, p.transform.position, -1, 8f); CameraFollow.Shake(0.6f, 0.12f); }
                Sfx.Play("boss_roar");
                UIRoot.TitleCard("LA MALDICIÓN DEL INVOCADOR", "FIN DE LA PRIMERA PARTE");
                yield return new WaitForSeconds(3f);
                UIRoot.ShowDialog("«NO MUERO... ME QUEDO EN TI.»  AHORA PUEDES ALZAR A LOS ENEMIGOS QUE DERROTES: PULSA V JUNTO A UN CUERPO RECIENTE (MÁXIMO 4) Y V DE NUEVO PARA DARLES ÓRDENES. SI UNA INVOCACIÓN MUERE, LA PIERDES PARA SIEMPRE.");
                SaveSystem.Save(State);
                yield break;
            }
            if (flag.StartsWith(VoidDimension.BossPrefix)) { yield return VoidLords.Fall(flag[flag.Length - 1], where); yield break; }      // a lord of the Void
            if (flag.StartsWith("boss_H_") || flag == "boss_HQ")                 // a giant of the open Hell, or the first summoner
            {
                char r = flag[flag.Length - 1]; string[] say = r == 'K' ? new[] { "IGNARATH HA CAÍDO", "EL VOLCÁN SE CALMA" } : r == 'E' ? new[] { "EL TITÁN SE ENFRÍA", "LOS RÍOS DE FUEGO BAJAN" } : r == 'M' ? new[] { "EL GENERAL DESCANSA", "EL CUERNO DEJA DE SONAR" } : new[] { "EL PRIMER PACTO SE ROMPE", "NADIE MÁS VOLVERÁ A FIRMAR" };
                UIRoot.TitleCard(say[0], say[1]); Chest.SpawnTreasure(where); Pickup.GrantOrDrop("alma_perdida", r == 'Q' ? 15 : 8, where); Pickup.GrantOrDrop(r == 'K' ? "escama_dragon" : "corazon_magma", r == 'K' ? 4 : 1, where);
                if (r != 'Q' && HellDimension.GiantsDown == 3) { yield return new WaitForSeconds(3.4f); UIRoot.TitleCard("LOS TRES SELLOS SE HAN ROTO", "ALGO DESPIERTA BAJO EL CAMPO DE LA ÚLTIMA GUERRA"); Sfx.Play("bell"); }
                Quests.Refresh(); AutoSave(); yield break;
            }
            if (flag.StartsWith("boss_H"))                                       // the master of a dungeon of Hell
            {
                UIRoot.TitleCard("EL SEÑOR DE LA MAZMORRA HA CAÍDO", "EL CALOR AFLOJA... POR AHORA");
                Chest.SpawnTreasure(where);                                      // and its treasure (2026-11-30)
                yield break;
            }
            if (flag.StartsWith("boss_C"))                                       // the boss of a cave (CaveBoss)
            {
                UIRoot.TitleCard("EL SEÑOR DE LA CUEVA HA CAÍDO", "SU TESORO ES TUYO");
                Chest.SpawnTreasure(where);
                AutoSave();
                yield break;
            }
            if (flag == "boss_R" || flag.StartsWith("boss_L"))                   // a lich of the dungeons
            {
                UIRoot.TitleCard(flag == "boss_R" ? "EL REY SEPULTADO HA CAÍDO" : "EL LICH SE DESHACE EN POLVO", "LA MAZMORRA QUEDA EN SILENCIO");
                Chest.SpawnTreasure(where);                                      // and its treasure (2026-11-30)
                AutoSave();
                yield break;
            }
            bool both = State.Has("boss_K") && State.Has("boss_Q");
            UIRoot.TitleCard(both ? "¡EL SELLO HA CAÍDO!" : "UN GUARDIÁN HA CAÍDO",
                             both ? "EL CAMINO AL MONTE CENIZA ESTÁ ABIERTO" : "EL SELLO DEL MONTE CENIZA SE DEBILITA");
        }

        /// <summary>A map resident died: it comes back after RespawnSeconds (the timer survives leaving the map, see GameManager.Maps).</summary>
        public static void ScheduleRespawn(EnemyController e)
        {
            // caves and dungeons stay cleared: their creatures only come back when you rest at a bonfire (or after three
            // days), never behind your back while you explore (2026-11-30: cleared zones filled up again)
            var wi = WorldInfo.Current;
            if (e != null && wi != null && wi.Underground(e.Home)) { RecordDefeat(e, 3 * 1440f); return; }
            RecordDefeat(e);
            I.StartCoroutine(I.RespawnRoutine(e, RespawnSeconds));
        }
    }
}
