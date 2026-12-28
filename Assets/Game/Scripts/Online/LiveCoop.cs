using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The live side of co-op (2026-12-26): up to 8 heroes in one world, PC and phone together.
    ///  · everybody moves their own hero and sends it a few times a second; the others see it move (RemoteHero)
    ///  · each creature is moved by ONE of the players (the first of the room among those near it); the others see it as a
    ///    reflection (NetPuppet), hit it, and get their own experience and loot when it falls
    ///  · clock and sky are the host's; the story, the bag and the save are each one's own
    /// The fewer the players the finer the movement: the free plan of the server allows about 100 messages a second in all.</summary>
    public partial class LiveCoop : MonoBehaviour, ICoopBackend
    {
        public const int Protocol = 1;
        public const float Near = 40f, FoeRange = 18f;
        public static LiveCoop I { get; private set; }

        public class Mate
        {
            public string key, name = "", cls = "", weapon = "", bow = ""; public int level = 1, hp = 1, maxHp = 1;
            public bool host, play, open; public Vector2 at; public float seen; public RemoteHero body;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("LiveCoop"); DontDestroyOnLoad(go); I = go.AddComponent<LiveCoop>(); Coop.Backend = I;
        }

        readonly Dictionary<string, Mate> _mates = new Dictionary<string, Mate>();
        public IEnumerable<Mate> Mates => _mates.Values;
        public int MateCount => _mates.Count;
        public string Key { get; private set; } = "";
        public bool Hosting { get; private set; }
        /// <summary>In a room (also while it reconnects).</summary>
        public static bool Live => I != null && I._room != null;
        public string Problem { get; private set; } = "";
        public bool Ready => true;

        LiveSocket _s; string _room, _code; bool _in, _wasPlaying, _goToHost, _oldRun; int _tries; float _retryAt, _nextTick, _nextHello, _giveUpAt, _nextToken, _infoUntil, _nextInfo, _goAt, _hostSeen; int _gen;
        Action<bool, string> _done;
        CoopMsg _m = new CoopMsg();
        readonly List<CoopHit> _hits = new List<CoopHit>(); readonly List<string> _dead = new List<string>();

        // ------------------------------------------------------------ the room
        public void Connect(string playerName, Action<bool, string> done) => done?.Invoke(true, null);
        public void ListRooms(Action<List<CoopRoom>> done) => Account.ListPublicWorlds((l, err) =>
        {
            var r = new List<CoopRoom>(); if (l != null) foreach (var w in l) r.Add(new CoopRoom { id = w.code, host = w.host_name, name = "Mundo de " + w.host_name, players = w.players, max = w.max_players, map = w.place });
            done?.Invoke(r);
        });
        public void CreateRoom(string name, bool isPrivate, Action<bool, string> done) => Enter(name, true, done);
        public void JoinRoom(string code, Action<bool, string> done) => Enter(code, false, done);

        void Enter(string code, bool host, Action<bool, string> done)
        {
            Leave();
            _gen++; _code = code; _room = "mundo:" + code; Hosting = host; _done = done; _tries = 0; Problem = "";
            Key = host ? "0" : "1" + Guid.NewGuid().ToString("N").Substring(0, 7);
            _giveUpAt = Time.realtimeSinceStartup + 20f; _hostSeen = Time.realtimeSinceStartup;
            _oldRun = Application.runInBackground; Application.runInBackground = true;       // the window behind another one still plays
            Open();
        }

        void Open()
        {
            int gen = _gen;
            if (LiveSocket.TestUrl.Length > 0) { _s = new LiveSocket(_room, ""); return; }
            _retryAt = float.MaxValue;
            Account.WithToken(t =>
            {
                if (gen != _gen || _room == null) return;
                _retryAt = 0f;
                if (t == null) { Drop("Sin conexión con tu cuenta. Revisa tu internet."); return; }
                _nextToken = Time.realtimeSinceStartup + 60f; _s = new LiveSocket(_room, t);
            });
        }

        public void Leave() => Quit(null);

        void Quit(string why)
        {
            if (_room == null) return;
            _gen++;
            _s?.Close(new CoopMsg { k = Key, g = 5, pv = Protocol, host = Hosting }); _s = null; _room = null; _in = false; Coop.InRoom = false; _wasPlaying = _goToHost = false;
            foreach (var m in _mates.Values) if (m.body) Destroy(m.body.gameObject);
            _mates.Clear(); ReleaseFoes(); _hits.Clear(); _dead.Clear(); Account.WorldPlayers = 1;
            if (!Hosting) WeatherSystem.AutoCycle = true; Seasons.OnesOwn();
            Application.runInBackground = _oldRun;
            var d = _done; _done = null;
            if (d != null) d(false, why ?? "Conexión cancelada."); else if (why != null && PlayerController.Current != null) UIRoot.Toast(why, 4f);
        }

        /// <summary>The line fell: it tries again on its own for about a minute before giving the room up.</summary>
        void Drop(string why)
        {
            Problem = why; _s = null;
            bool refused = why.IndexOf("nauthorized", StringComparison.Ordinal) >= 0 || why.IndexOf("permission", StringComparison.OrdinalIgnoreCase) >= 0;
            if (refused) why = Hosting ? "El servidor no deja abrir la sala." : "No puedes entrar: el mundo se ha cerrado.";
            Debug.LogWarning("[Coop] " + Problem);
            if (++_tries > (_in ? 8 : 2) || (refused && _tries > 1)) { Quit(_in ? "SE PERDIÓ LA CONEXIÓN CON LA SALA" : refused ? why : "No se pudo conectar. Revisa tu internet."); return; }
            if (_in && _tries == 1 && PlayerController.Current != null) UIRoot.Toast("CONEXIÓN PERDIDA: RECONECTANDO...", 3f);
            _retryAt = Time.realtimeSinceStartup + Mathf.Min(10f, 1f * (1 << _tries));
        }

        void OnApplicationQuit() { _s?.Close(new CoopMsg { k = Key, g = 5, pv = Protocol, host = Hosting }); }

        void Update()
        {
            if (_room == null) return;
            float now = Time.realtimeSinceStartup;
            if (_s == null) { if (_retryAt > 0f && now >= _retryAt) { _retryAt = 0f; Open(); } }
            else
            {
                _s.Poll(Got);
                if (_room == null) return;
                if (_s != null && _s.Dead) Drop(_s.Error);
                if (_room == null) return;
            }
            if (_s != null && _s.Joined && !_in)
            {
                if (Hosting) Inside();
                else if (now >= _nextHello) { _nextHello = now + 1.5f; _s.Send(new CoopMsg { k = Key, g = 1, pv = Protocol, n = Account.DisplayName }); }
            }
            if (!_in) { if (now > _giveUpAt) Quit(Hosting ? "No se pudo abrir la sala. Revisa tu internet." : "Tu amigo no responde. Pídele que entre en su partida."); return; }
            if (_s != null && _s.Joined) _tries = 0;

            // the world was closed, or you went back to the menu
            if (Hosting && !Account.WorldOpen && LiveSocket.TestUrl.Length == 0) { Quit(null); return; }
            bool playing = PlayerController.Current != null && LevelInfo.Current != null;
            if (playing) _wasPlaying = true;
            else if (!Hosting && _wasPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameManager.MenuScene) { Quit(null); return; }
            if (!Hosting && now - _hostSeen > 45f) { Quit("TU AMIGO HA CERRADO SU MUNDO"); return; }

            if (now >= _nextToken && LiveSocket.TestUrl.Length == 0) { _nextToken = now + 60f; int gen = _gen; Account.WithToken(t => { if (gen == _gen && t != null) _s?.Renew(t); }); }
            Forget(now);
            if (playing && _goToHost && !GameManager.Transitioning) GoToHost(now);
            MoveBodies();
            FoesUpdate();
            if (now >= _nextTick || ((_hits.Count > 0 || _dead.Count > 0) && now >= _nextTick - Every() + 0.06f)) { _nextTick = now + Every(); Tick(playing); }
        }

        void Inside()
        {
            _in = true; _hostSeen = Time.realtimeSinceStartup; _infoUntil = _hostSeen + 4f; if (!Hosting) { Coop.InRoom = true; _goToHost = true; _goAt = 0f; WeatherSystem.AutoCycle = false; } else Coop.InRoom = true;
            var d = _done; _done = null; d?.Invoke(true, null);
        }

        /// <summary>Seconds between two sends: fine for two or three, wider the more there are, and slow when nobody is near.</summary>
        float Every()
        {
            int n = _mates.Count + 1; if (n == 1) return 1f;
            var p = PlayerController.Current; bool near = false;
            if (p) foreach (var m in _mates.Values) if (m.play && Vector2.Distance(m.at, p.transform.position) < Near) { near = true; break; }
            return near ? 1f / Mathf.Clamp(80f / (n * n), 1.25f, 8f) : 1f;
        }

        void Forget(float now)
        {
            string gone = null;
            foreach (var m in _mates.Values) if (now - m.seen > 12f) { gone = m.key; break; }
            if (gone != null) Lose(gone);
        }

        void Lose(string key)
        {
            if (!_mates.TryGetValue(key, out var m)) return;
            if (m.body) Destroy(m.body.gameObject);
            _mates.Remove(key); Count(); if (PlayerController.Current != null) UIRoot.Toast(m.name.ToUpper() + " SE HA IDO", 2.4f);
        }

        void Count() { Account.WorldPlayers = _mates.Count + 1; }

        // ------------------------------------------------------------ what arrives
        void Got(CoopMsg m)
        {
            if (m.k == Key) return;
            float now = Time.realtimeSinceStartup;
            if (Hosting && m.g == 1)
            {
                bool full = !_mates.ContainsKey(m.k) && _mates.Count >= Coop.MaxPlayers - 1;
                _s.Send(new CoopMsg { k = Key, host = true, pv = Protocol, to = m.k, g = m.pv != Protocol ? 4 : full ? 3 : 2 });
                _infoUntil = now + 4f; return;
            }
            if (m.g >= 2 && m.g <= 4)
            {
                if (_in || Hosting || m.to != Key) return;
                if (m.g == 2) Inside();
                else Quit(m.g == 3 ? "El mundo está lleno." : "Tenéis versiones distintas del juego: actualizad los dos.");
                return;
            }
            if (m.g == 5) { if (m.host) { if (_in) Quit("TU AMIGO HA CERRADO SU MUNDO"); } else Lose(m.k); return; }
            if (m.g != 0 || m.pv != Protocol || !_in) return;
            if (!_mates.TryGetValue(m.k, out var a))
            {
                if (_mates.Count >= Coop.MaxPlayers - 1) return;
                _mates[m.k] = a = new Mate { key = m.k }; _infoUntil = now + 4f; Count();
            }
            a.seen = now; a.host = m.host; a.play = m.play; a.open = m.open; a.hp = m.hp; a.maxHp = Mathf.Max(1, m.mh);
            if (m.host) _hostSeen = now;
            if (!string.IsNullOrEmpty(m.n))
            {
                bool fresh = a.name.Length == 0; string nm = m.n.Length > 16 ? m.n.Substring(0, 16) : m.n;
                a.name = nm.Replace("<", "").Replace(">", ""); a.cls = m.c; a.weapon = m.w; a.bow = m.b; a.level = m.l;
                if (fresh && PlayerController.Current != null) { UIRoot.Toast(a.name.ToUpper() + " ESTÁ EN EL MUNDO", 3f); Sfx.Play("confirm", 0.6f); }
                if (a.body) a.body.Dress(a);
            }
            a.at = new Vector2(m.x, m.y) / 100f;
            if (a.play) { if (a.body == null && a.cls.Length > 0) a.body = RemoteHero.Make(a); if (a.body) a.body.Got(m); }
            if (m.host && !Hosting) HostSky(m);
            if (PlayerController.Current == null) return;
            if (m.e != null) foreach (var f in m.e) FoeState(m.k, f);
            if (m.q != null) foreach (var h in m.q) Blow(m.k, h);
            if (m.z != null) foreach (var id in m.z) FoeDied(id);
        }

        /// <summary>One sun and one weather for everybody: the host's.</summary>
        void HostSky(CoopMsg m)
        {
            var s = GameManager.State; if (s == null || PlayerController.Current == null) return;
            if (m.ck >= 0)
            {
                float d = Mathf.Repeat(m.ck - s.clock + 720f, 1440f) - 720f;
                if (d > 2f) { if (s.clock + d < 1440f) DayNight.Advance(d); else s.clock = Mathf.Repeat(s.clock + d, 1440f); }
                else if (d < -2f) s.clock = Mathf.Repeat(s.clock + d, 1440f);
            }
            Seasons.Follow(m.sea);
            var w = WeatherSystem.Current; WeatherSystem.AutoCycle = false;
            if (w != null && m.sky >= 0 && m.sky <= (int)WeatherSystem.Sky.Storm && (int)w.Weather != m.sky) w.SetSky((WeatherSystem.Sky)m.sky);
        }

        void Blow(string from, CoopHit h)
        {
            var info = new DamageInfo { amount = Mathf.Clamp(h.a, 0, 99999), direction = new Vector2(h.dx, h.dy) / 100f, knockback = Mathf.Clamp(h.kb / 100f, 0f, 20f), heavy = h.hv, crit = h.cr, ranged = h.rg, element = (Element)Mathf.Clamp(h.el, 0, Enum.GetValues(typeof(Element)).Length - 1) };
            if (h.i == "P" + Key)
            {
                var p = PlayerController.Current; if (p == null || p.health.IsDead || GameManager.Transitioning || GameManager.Ended || SeaRide.On || SeaVoyage.On) return;
                info.source = Team.Enemy; info.amount = Mathf.Min(info.amount, Mathf.Max(1, p.health.maxHP)); var by = Puppet(h.by); if (by && h.me) info.attacker = by.transform;
                p.health.Damage(info); return;
            }
            var e = Mine(h.i); if (e == null || e.health.IsDead) return;
            if (h.st > 0) { e.Stun(Mathf.Min(3f, h.st / 1000f)); return; }
            info.source = Team.Player; info.net = info.proc = info.sure = true; info.amount = Mathf.Min(info.amount, Mathf.Max(1, Mathf.CeilToInt(e.health.maxHP * 0.6f)));
            if (_mates.TryGetValue(from, out var m) && m.body) info.attacker = m.body.transform;
            e.health.Damage(info);
        }

        // ------------------------------------------------------------ what is sent
        void Tick(bool playing)
        {
            if (_s == null || !_s.Joined) { _hits.Clear(); _dead.Clear(); return; }
            float now = Time.realtimeSinceStartup; var s = GameManager.State; var p = PlayerController.Current;
            var m = _m = new CoopMsg { k = Key, pv = Protocol, host = Hosting, play = playing };
            if (now < _infoUntil || now >= _nextInfo)
            {
                _nextInfo = now + 5f; string nm = LiveSocket.TestUrl.Length > 0 ? "Prueba" : Account.DisplayName;
                m.n = string.IsNullOrEmpty(nm) ? "Aventurero" : nm; m.c = s != null ? s.Look : ""; m.w = s != null ? s.weapon : ""; m.b = s != null ? s.bow : ""; m.l = s != null ? s.level : 1;
            }
            if (playing)
            {
                Vector2 at = p.transform.position; m.x = C(at.x); m.y = C(at.y); m.fx = (int)p.facing.x; m.fy = (int)p.facing.y; m.hp = p.health.hp; m.mh = p.health.maxHP;
                m.open = Interior.Current == null && !Beyond.Inside && !SeaRide.On && !SeaVoyage.On && !p.health.IsDead;
                Pose(p.AnimCtrl ? p.AnimCtrl.Animator : null, out m.v, out m.a, out m.r); if (p.Pose && p.Pose.Playing) { m.a = ComboDB.Hash(p.Pose.Combo); m.r = Mathf.Min(99, (int)(p.Pose.Progress * 100f)); }
                if (Hosting) { m.ck = Mathf.FloorToInt(s.clock); m.sea = (int)Seasons.Current; var w = WeatherSystem.Current; if (w != null) m.sky = (int)w.Weather; }
                m.e = MyFoes(at);
            }
            if (_hits.Count > 0) { m.q = _hits.ToArray(); _hits.Clear(); }
            if (_dead.Count > 0) { m.z = _dead.ToArray(); _dead.Clear(); }
            _s.Send(m);
        }

        public static int C(float v) => Mathf.RoundToInt(v * 100f);
        static readonly int P_Speed = Animator.StringToHash("Speed"), P_Moving = Animator.StringToHash("IsMoving");
        public static void Pose(Animator an, out int v, out int a, out int r)
        {
            v = a = r = 0; if (an == null || !an.isActiveAndEnabled || an.runtimeAnimatorController == null) return;
            var st = an.IsInTransition(0) ? an.GetNextAnimatorStateInfo(0) : an.GetCurrentAnimatorStateInfo(0);
            v = an.GetBool(P_Moving) ? C(an.GetFloat(P_Speed)) : 0; a = st.shortNameHash; r = Mathf.Min(99, (int)(st.normalizedTime * 100f)); if (st.loop) r = 0;
        }

        // ------------------------------------------------------------ travelling to a friend
        void GoToHost(float now)
        {
            if (_goAt == 0f) { _goAt = now + 1f; return; }
            if (now < _goAt) return;
            foreach (var m in _mates.Values)
                if (m.host) { if (!m.play) return; _goToHost = false; TravelTo(m); return; }
        }

        /// <summary>Beside a friend, wherever he is (his name in the list of the adventure).</summary>
        public bool TravelTo(Mate m)
        {
            var p = PlayerController.Current; if (p == null || p.health.IsDead || GameManager.Transitioning || GameManager.Ended || SeaRide.On || SeaVoyage.On || Interior.Current != null) return false;
            if (Beyond.Inside) { UIRoot.Toast("VUELVE PRIMERO A LA TIERRA", 2.6f); return false; }
            if (!m.play || !m.open) { UIRoot.Toast(m.name.ToUpper() + " ESTÁ DONDE NO PUEDES SEGUIRLE AHORA", 3f); return false; }
            foreach (var e in EnemyController.Active) if (e != null && !e.ally && !e.health.IsDead && e.Engaged && Vector2.Distance(e.transform.position, p.transform.position) < 9f) { UIRoot.Toast("NO PUEDES VIAJAR EN PLENO COMBATE", 2.4f); return false; }
            Vector2 to = m.at; var wi = WorldInfo.Current;
            if (wi != null) for (int i = 0; i < 24; i++) { Vector2 t = m.at + (Vector2)(Quaternion.Euler(0, 0, i * 45f) * Vector2.right) * (1.1f + i / 8 * 0.6f); if (wi.Walkable(t) && Physics2D.OverlapCircle(t + Vector2.up * 0.25f, 0.3f) == null) { to = t; break; } }
            GameManager.Travel(to, m.at - to); return true;
        }

        void MoveBodies()
        {
            var p = PlayerController.Current; Vector2 at = p ? (Vector2)p.transform.position : Vector2.zero;
            foreach (var m in _mates.Values)
                if (m.body) { bool on = p && m.play && Vector2.Distance(m.at, at) < Near; if (m.body.gameObject.activeSelf != on) m.body.gameObject.SetActive(on); }
        }
    }
}
