using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>An open co-op room as the lobby lists it.</summary>
    public class CoopRoom
    {
        public string id;          // what Join() needs (the room code)
        public string name;        // "Sala de Takizawa"
        public string host;
        public int players, max = Coop.MaxPlayers;
        public string map;         // where the host is ("World", "Hell"...)
        public bool open = true;
    }

    /// <summary>The network side of co-op, so the lobby screen does not depend on one SDK: the Photon Fusion adapter
    /// implements this once the SDK and the App ID are in the project (fase 2).</summary>
    public interface ICoopBackend
    {
        bool Ready { get; }                     // connected to the lobby
        string Problem { get; }                 // why not (shown to the player), null when fine
        void Connect(string playerName, Action<bool, string> done);
        void ListRooms(Action<List<CoopRoom>> done);
        void CreateRoom(string name, bool isPrivate, Action<bool, string> done);   // done(ok, code or error)
        void JoinRoom(string code, Action<bool, string> done);
        void Leave();
    }

    public static class Coop
    {
        public const int MaxPlayers = 5;
        /// <summary>Set by the network adapter at start-up; null while the online part is not installed.</summary>
        public static ICoopBackend Backend;
        public static bool InRoom;
    }

    /// <summary>"Cooperativo" on the title (2026-12-04): the open rooms (up to 5 adventurers each), create one, or join
    /// a private one with its code. Requires an account (MainMenu asks to sign in first).</summary>
    public class CoopPanel : MonoBehaviour
    {
        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Accent = new Color32(0xd9, 0xa8, 0xff, 0xff),
                              Gold = new Color32(0xff, 0xc8, 0x5a, 0xff), Good = new Color32(0x8b, 0xe0, 0x8f, 0xff), Bad = new Color32(0xff, 0x8a, 0x97, 0xff);
        const float W = 256, H = 156;
        const int ListRows = 5;

        class Row { public RectTransform rt; public Text label; public Action act; public bool enabled = true; }

        RectTransform _box;
        Text _who, _status;
        readonly Text[] _roomText = new Text[ListRows];
        readonly List<Row> _rows = new List<Row>();
        List<CoopRoom> _rooms = new List<CoopRoom>();
        int _index;
        float _openedAt, _nextRefresh;
        bool _typingCode, _working;
        string _code = "";

        public static CoopPanel Create(RectTransform root)
        {
            var dim = UIRoot.Rect(root, "Coop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.09f, 0.82f);
            var p = dim.gameObject.AddComponent<CoopPanel>();
            var box = p._box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            UIRoot.Backing(box, new Vector2(W, H));
            var bg = UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true); bg.rectTransform.sizeDelta = new Vector2(W, H);
            if (!GameAssets.I || !GameAssets.I.panel) bg.color = new Color(0.08f, 0.05f, 0.14f, 0.97f);
            UIRoot.Label(box, "Cooperativo", new Vector2(0.5f, 1), new Vector2(0, -7), TextAnchor.UpperCenter, Accent);
            p._who = UIRoot.Label(box, "", new Vector2(0.5f, 1), new Vector2(0, -19), TextAnchor.UpperCenter, Soft);

            // the room list: five rows, each one clickable to join
            var list = UIRoot.Rect(box, "Rooms", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(W - 24, ListRows * 12 + 4));
            list.pivot = new Vector2(0.5f, 1);
            var lb = list.gameObject.AddComponent<Image>(); lb.color = new Color32(0x04, 0x03, 0x1f, 0xff);
            for (int i = 0; i < ListRows; i++)
            {
                int k = i;
                var rr = UIRoot.Rect(list, "Room" + i, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2 - i * 12), new Vector2(W - 28, 12));
                rr.pivot = new Vector2(0.5f, 1);
                var t = UIRoot.Label(rr, "", new Vector2(0, 0.5f), new Vector2(4, -1), TextAnchor.MiddleLeft, Soft);
                t.rectTransform.sizeDelta = new Vector2(W - 36, 12);
                p._roomText[i] = t;
                p.AddRow(rr, t, () => p.JoinListed(k));
            }
            float y = -32 - ListRows * 12 - 9;
            p.AddButton("Crear sala", ref y, () => p.Create(false));
            p.AddButton("Crear sala privada (con código)", ref y, () => p.Create(true));
            p.AddButton("Unirse con código", ref y, p.StartCode);
            p.AddButton("Volver", ref y, p.Close);
            p._status = UIRoot.Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 6), TextAnchor.LowerCenter, Soft);
            p._status.rectTransform.sizeDelta = new Vector2(W - 16, 12);
            dim.gameObject.SetActive(false);
            return p;
        }

        void AddButton(string text, ref float y, Action act)
        {
            var rt = UIRoot.Rect(_box, text, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(W - 24, 11));
            var t = UIRoot.Label(rt, text, new Vector2(0.5f, 0.5f), new Vector2(0, -1), TextAnchor.MiddleCenter, Soft);
            AddRow(rt, t, act);
            y -= 11;
        }

        void AddRow(RectTransform rt, Text t, Action act)
        {
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
            var row = new Row { rt = rt, label = t, act = act };
            var trig = rt.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { int i = _rows.IndexOf(row); if (i >= 0 && row.enabled && i != _index) { _index = i; Paint(); Sfx.Play("select", 0.4f); } });
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => { int i = _rows.IndexOf(row); if (i >= 0 && row.enabled) { _index = i; Paint(); Activate(); } });
            trig.triggers.Add(enter); trig.triggers.Add(click);
            _rows.Add(row);
        }

        public void Open()
        {
            transform.SetAsLastSibling();
            MenuList.Overlay = gameObject;
            gameObject.SetActive(true);
            _openedAt = Time.unscaledTime;
            _typingCode = false; _code = "";
            _who.text = $"Jugando como {Account.DisplayName} · hasta {Coop.MaxPlayers} aventureros por sala";
            _rooms.Clear();
            var b = Coop.Backend;
            if (b == null) { SetStatus("El servidor de salas aún no está conectado a esta versión.", Gold); Refill(); return; }
            if (!b.Ready)
            {
                SetStatus("Conectando con el servidor de salas…", Soft);
                _working = true;
                b.Connect(Account.DisplayName, (ok, msg) => { _working = false; if (!ok) SetStatus(msg, Bad); else Refresh(); });
            }
            else Refresh();
            Refill();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (MenuList.Overlay == gameObject) MenuList.Overlay = null;
        }

        void Refresh()
        {
            var b = Coop.Backend;
            if (b == null || !b.Ready) return;
            _nextRefresh = Time.unscaledTime + 4f;
            b.ListRooms(list => { _rooms = list ?? new List<CoopRoom>(); Refill(); SetStatus(_rooms.Count == 0 ? "No hay salas abiertas: ¡crea la primera!" : $"{_rooms.Count} sala(s) abiertas", Soft); });
        }

        void Refill()
        {
            bool online = Coop.Backend != null && Coop.Backend.Ready;
            for (int i = 0; i < ListRows; i++)
            {
                var r = i < _rooms.Count ? _rooms[i] : null;
                _roomText[i].text = r != null ? $"{Trim(r.name, 22)}   {r.players}/{r.max}" + (r.players >= r.max ? "  llena" : "")
                                              : (i == 0 && !online ? "Sin conexión con las salas" : "");
                _rows[i].enabled = r != null && r.players < r.max;
            }
            for (int i = ListRows; i < _rows.Count - 1; i++) _rows[i].enabled = online;   // create / join need the server
            _rows[_rows.Count - 1].enabled = true;                                         // Volver
            if (!_rows[_index].enabled) _index = FirstEnabled();
            Paint();
        }

        static string Trim(string s, int n) => string.IsNullOrEmpty(s) ? "Sala" : s.Length <= n ? s : s.Substring(0, n - 1) + "…";

        int FirstEnabled() { for (int i = 0; i < _rows.Count; i++) if (_rows[i].enabled) return i; return _rows.Count - 1; }

        void Paint()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                bool room = i < ListRows;
                r.label.color = !r.enabled ? (room ? Soft : new Color(Soft.r, Soft.g, Soft.b, 0.45f)) : i == _index ? Gold : room ? UIRoot.Cream : Soft;
            }
        }

        void SetStatus(string s, Color c) { _status.text = s ?? ""; _status.color = c; }

        void Move(int d)
        {
            int i = _index;
            for (int n = 0; n < _rows.Count; n++) { i = (i + d + _rows.Count) % _rows.Count; if (_rows[i].enabled) break; }
            _index = i; Paint(); Sfx.Play("select", 0.45f);
        }

        void Activate()
        {
            if (_working) return;
            var r = _rows[_index];
            if (!r.enabled) { Sfx.Play("error", 0.5f); return; }
            Sfx.Play("confirm", 0.6f);
            r.act?.Invoke();
        }

        void JoinListed(int i) { if (i < _rooms.Count) Join(_rooms[i].id); }

        void Create(bool isPrivate)
        {
            var b = Coop.Backend; if (b == null || !b.Ready) return;
            _working = true; SetStatus("Creando la sala…", Soft);
            b.CreateRoom($"Sala de {Account.DisplayName}", isPrivate, (ok, msg) =>
            {
                _working = false;
                if (!ok) { SetStatus(msg, Bad); return; }
                SetStatus(isPrivate ? $"Sala creada. Código para tus amigos: {msg}" : "Sala creada. Esperando aventureros…", Good);
            });
        }

        void StartCode() { _typingCode = true; _code = ""; SetStatus("Escribe el código de la sala y pulsa Enter (Esc cancela): _", Gold); }

        void Join(string code)
        {
            var b = Coop.Backend; if (b == null || !b.Ready || string.IsNullOrEmpty(code)) return;
            _working = true; SetStatus("Entrando en la sala…", Soft);
            b.JoinRoom(code, (ok, msg) => { _working = false; SetStatus(ok ? "¡Dentro! Cargando el mundo del anfitrión…" : msg, ok ? Good : Bad); });
        }

        void Update()
        {
            if (MenuList.Overlay != gameObject || Time.unscaledTime - _openedAt < 0.15f) return;
            if (_typingCode)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { _typingCode = false; SetStatus("", Soft); return; }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { _typingCode = false; Join(_code.Trim().ToUpperInvariant()); return; }
                foreach (char ch in Input.inputString)
                {
                    if (ch == '\b') { if (_code.Length > 0) _code = _code.Substring(0, _code.Length - 1); }
                    else if (char.IsLetterOrDigit(ch) && _code.Length < 8) _code += char.ToUpperInvariant(ch);
                }
                SetStatus($"Código de la sala: {_code}_", Gold);
                return;
            }
            if (Coop.Backend != null && Coop.Backend.Ready && Time.unscaledTime > _nextRefresh && !_working) Refresh();
            if (_working) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Sfx.Play("select", 0.5f); Close(); return; }
            if (GameInput.Up) Move(-1);
            else if (GameInput.Down) Move(1);
            else if (GameInput.Confirm) Activate();
        }
    }
}
