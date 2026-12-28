using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>One channel of Supabase Realtime (Phoenix protocol 1.0.0, text frames) over a secure WebSocket. The same code
    /// runs on Windows and Android, so PC and phone players share rooms. The network runs in the background; Poll() hands
    /// what arrived to the main thread.</summary>
    public class LiveSocket
    {
        [Serializable] class Join { public string topic, @event = "phx_join", @ref = "1", join_ref = "1"; public JoinBody payload; }
        [Serializable] class JoinBody { public Config config = new Config(); public string access_token; }
        [Serializable] class Config { public Cast broadcast = new Cast(); public bool @private; }
        [Serializable] class Cast { public bool ack = false, self = false; }
        [Serializable] class Out { public string topic, @event = "broadcast", @ref, join_ref = "1"; public OutBody payload; }
        [Serializable] class OutBody { public string type = "broadcast", @event = "s"; public CoopMsg payload; }
        [Serializable] class Tok { public string topic, @event = "access_token", @ref, join_ref = "1"; public TokBody payload; }
        [Serializable] class TokBody { public string access_token; }
        [Serializable] class In { public string topic, @event; public InBody payload; }
        [Serializable] class InBody { public string status, message; public InReply response; public CoopMsg payload; }
        [Serializable] class InReply { public string reason; }

        /// <summary>Tests point it at a local relay (ws://127.0.0.1:port); empty = the game's server.</summary>
        public static string TestUrl = "";

        public bool Joined { get; private set; }
        public bool Dead { get; private set; }
        public string Error { get; private set; } = "";
        public int Sent { get; private set; }
        public int Received { get; private set; }

        readonly string _topic;
        readonly bool _private;
        readonly ConcurrentQueue<string> _in = new ConcurrentQueue<string>(), _out = new ConcurrentQueue<string>();
        readonly SemaphoreSlim _wake = new SemaphoreSlim(0);
        readonly CancellationTokenSource _stop = new CancellationTokenSource();
        volatile string _netError;
        int _ref = 1;
        float _nextBeat;
        string _token;

        public LiveSocket(string room, string token)
        {
            _topic = "realtime:" + room; _token = token; _private = TestUrl.Length == 0;
            string url = TestUrl.Length > 0 ? TestUrl : Account.Url.Replace("https://", "wss://") + "/realtime/v1/websocket?apikey=" + Account.Key + "&vsn=1.0.0";
            var join = new Join { topic = _topic, payload = new JoinBody { access_token = token } };
            join.payload.config.@private = _private;
            Push(JsonUtility.ToJson(join));
            _nextBeat = Time.realtimeSinceStartup + 20f;
            Task.Run(() => Work(url));
        }

        async Task Work(string url)
        {
            var ws = new ClientWebSocket();
            try
            {
                using (var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token)) { limit.CancelAfter(12000); await ws.ConnectAsync(new Uri(url), limit.Token); }
                var read = Read(ws); var write = Write(ws);
                await Task.WhenAny(read, write);
                if (read.IsFaulted) _netError = read.Exception.GetBaseException().Message; else if (write.IsFaulted) _netError = write.Exception.GetBaseException().Message;
            }
            catch (Exception e) { if (!_stop.IsCancellationRequested) _netError = e.GetBaseException().Message; }
            finally { if (_netError == null) _netError = "cerrada"; try { ws.Abort(); ws.Dispose(); } catch { } }
        }

        async Task Read(ClientWebSocket ws)
        {
            var buf = new byte[16384]; var all = new MemoryStream();
            while (!_stop.IsCancellationRequested)
            {
                var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf), _stop.Token);
                if (r.MessageType == WebSocketMessageType.Close) return;
                all.Write(buf, 0, r.Count);
                if (all.Length > 512 * 1024) throw new IOException("mensaje demasiado grande");
                if (!r.EndOfMessage) continue;
                if (r.MessageType == WebSocketMessageType.Text && _in.Count < 2000) _in.Enqueue(Encoding.UTF8.GetString(all.GetBuffer(), 0, (int)all.Length));
                all.SetLength(0);
            }
        }

        async Task Write(ClientWebSocket ws)
        {
            while (true)
            {
                await _wake.WaitAsync(_stop.Token);
                if (_out.TryDequeue(out var s)) await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(s)), WebSocketMessageType.Text, true, _stop.Token);
            }
        }

        void Push(string s) { _out.Enqueue(s); _wake.Release(); }

        public void Send(CoopMsg m)
        {
            if (!Joined || Dead) return;
            Sent++;
            Push(JsonUtility.ToJson(new Out { topic = _topic, @ref = (++_ref).ToString(), payload = new OutBody { payload = m } }));
        }

        /// <summary>A private channel closes when its token expires: the renewed one goes in without leaving the room.</summary>
        public void Renew(string token)
        {
            if (!Joined || Dead || string.IsNullOrEmpty(token) || token == _token) return;
            _token = token;
            Push(JsonUtility.ToJson(new Tok { topic = _topic, @ref = (++_ref).ToString(), payload = new TokBody { access_token = token } }));
        }

        /// <summary>Main thread, every frame: keeps the line alive and delivers the messages of the others.</summary>
        public void Poll(Action<CoopMsg> got)
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _nextBeat) { _nextBeat = now + 20f; Push("{\"topic\":\"phoenix\",\"event\":\"heartbeat\",\"payload\":{},\"ref\":\"" + (++_ref) + "\"}"); }
            while (_in.TryDequeue(out var s))
            {
                In m; try { m = JsonUtility.FromJson<In>(s); } catch { continue; }
                if (m == null || m.topic != _topic) continue;
                switch (m.@event)
                {
                    case "phx_reply":
                        if (Joined) break;
                        if (m.payload != null && m.payload.status == "ok") Joined = true;
                        else Fail(m.payload != null && m.payload.response != null ? m.payload.response.reason : "");
                        break;
                    case "system": if (m.payload != null && m.payload.status == "error") Fail(m.payload.message); break;
                    case "phx_error": case "phx_close": Fail("cerrada"); break;
                    case "broadcast": if (m.payload != null && m.payload.payload != null && !string.IsNullOrEmpty(m.payload.payload.k)) { Received++; got(m.payload.payload); } break;
                }
            }
            if (!Dead && _netError != null) Fail(_netError);
        }

        void Fail(string why) { if (Dead) return; Dead = true; Joined = false; Error = string.IsNullOrEmpty(why) ? "sin respuesta" : why; _stop.Cancel(); }

        public async void Close(CoopMsg last = null)
        {
            if (Dead) return;
            if (last != null) Send(last);
            Dead = true; Joined = false;
            try { await Task.Delay(400); _stop.Cancel(); } catch { }
        }
    }

    // ---- what travels (short names: it is sent several times a second; distances in hundredths)
    [Serializable] public class CoopMsg
    {
        public string k;             // who sends it
        public int g;                // 0 state · 1 I want in · 2 welcome · 3 full · 4 other version · 5 goodbye
        public int pv;               // version of these messages
        public string to;            // for whom (2, 3, 4)
        public bool host;
        public string n, c, w, b;    // name, class, weapon, bow (only now and then)
        public int l;                // level (same)
        public int x, y, fx, fy, v, a, r, hp, mh;
        public bool play, open;      // in the world (not in a menu) · reachable from anywhere (not in a house, at sea or in another dimension)
        public int ck = -1, sky = -1, sea = -1; // the host's clock, sky and season
        public CoopFoe[] e;          // the creatures this player moves, near somebody
        public CoopHit[] q;          // blows to creatures that another moves, and to other heroes
        public string[] z;           // creatures that have just died
    }
    [Serializable] public struct CoopFoe { public string i, t; public int x, y, fx, fy, v, a, r, h, m, k, s; }
    [Serializable] public struct CoopHit { public string i, by; public int a, dx, dy, kb, el, st; public bool hv, cr, rg, me; }
}
