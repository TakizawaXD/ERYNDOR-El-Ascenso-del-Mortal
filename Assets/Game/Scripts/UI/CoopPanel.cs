using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>An open co-op room as the network side sees it.</summary>
    public class CoopRoom
    {
        public string id;          // the room name: the host's friend code
        public string name;        // "Mundo de Takizawa"
        public string host;
        public int players, max = Coop.MaxPlayers;
        public string map;
        public bool open = true;
    }

    /// <summary>The live connection of co-op (positions, combat), so this screen does not depend on one SDK. The host's
    /// friend code is the room name: CreateRoom(code) when you open your world, JoinRoom(code) to enter a friend's.</summary>
    public interface ICoopBackend
    {
        bool Ready { get; }
        string Problem { get; }
        void Connect(string playerName, Action<bool, string> done);
        void ListRooms(Action<List<CoopRoom>> done);
        void CreateRoom(string name, bool isPrivate, Action<bool, string> done);
        void JoinRoom(string code, Action<bool, string> done);
        void Leave();
    }

    public static class Coop
    {
        public const int MaxPlayers = 8;
        /// <summary>Set by the network adapter at start-up; null while the live connection is not installed.</summary>
        public static ICoopBackend Backend;
        public static bool InRoom;
        /// <summary>Playing with others (or with your world open to them): the game never stops, not even in the pause
        /// menu or the inventory, so nobody else is frozen or left waiting.</summary>
        public static bool Online => InRoom || Account.WorldOpen;
    }

    /// <summary>"Cooperativo" (redesign 2026-12-07): three tabs.
    /// · Salas abiertas: the public worlds alive right now; pick one and you are in (up to 8 per world).
    /// · Mi mundo: your friend code, public / only-with-code, open or close your world, copy the code.
    /// · Unirse con código: type a friend's code; your last 3 friends with whether they are playing.
    /// ← → switch tabs, ↑ ↓ move, Enter acts, Esc goes back. Requires an account (MainMenu asks to sign in first).</summary>
    public class CoopPanel : MonoBehaviour
    {
        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Accent = new Color32(0xd9, 0xa8, 0xff, 0xff),
                              Gold = new Color32(0xff, 0xc8, 0x5a, 0xff), Good = new Color32(0x8b, 0xe0, 0x8f, 0xff), Bad = new Color32(0xff, 0x8a, 0x97, 0xff),
                              Ink = new Color32(0x04, 0x03, 0x1f, 0xff), Dim = new Color(0.66f, 0.64f, 0.72f, 0.45f);
        const float W = 296, H = 196;
        const int RoomsShown = 7;
        const float RoomsEvery = 12f;

        class Row { public RectTransform rt; public Text label; public Action act; public bool enabled = true, field; public Color idle = Soft; }

        /// <summary>Starts (or continues) your game after opening your world: set by the main menu.</summary>
        public Action onPlay;

        RectTransform _box, _page;
        Text _who, _status;
        readonly Text[] _tabText = new Text[3];
        readonly Image[] _tabLine = new Image[3];
        readonly List<Row> _rows = new List<Row>();
        int _index, _tab;
        float _openedAt, _blink, _nextRooms;
        Row _openRow, _visRow;
        Text _roomsHead;
        bool _loadingRooms;
        bool _working;
        string _code = "";
        Text _codeText, _worldText;
        readonly Dictionary<string, Account.FriendWorld> _recentState = new Dictionary<string, Account.FriendWorld>();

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
            p._who = UIRoot.Label(box, "", new Vector2(0.5f, 1), new Vector2(0, -18), TextAnchor.UpperCenter, Soft);

            // the two tabs, each with a line under it when selected (clickable too)
            string[] names = { "Salas abiertas", "Mi mundo", "Unirse con código" };
            for (int i = 0; i < 3; i++) p._tabText[i] = p.Tab(box, names[i], (i - 1) * W / 3, i, out p._tabLine[i]);
            var rule = UIRoot.Img(box, null, false); rule.color = new Color(1f, 1f, 1f, 0.08f);
            var rr = rule.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1); rr.anchoredPosition = new Vector2(0, -42); rr.sizeDelta = new Vector2(W - 24, 1);

            p._page = UIRoot.Rect(box, "Page", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            p._status = UIRoot.Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 7), TextAnchor.LowerCenter, Soft);
            p._status.rectTransform.sizeDelta = new Vector2(W - 20, 12);
            p._status.horizontalOverflow = HorizontalWrapMode.Wrap;
            dim.gameObject.SetActive(false);
            Account.Changed += p.OnAccountChanged;
            return p;
        }

        void OnDestroy() { Account.Changed -= OnAccountChanged; }
        void OnAccountChanged() { if (gameObject.activeInHierarchy && _tab == 1) PaintWorld(); }

        Text Tab(RectTransform box, string text, float x, int tab, out Image line)
        {
            var rt = UIRoot.Rect(box, "Tab" + tab, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, -30), new Vector2(W / 3 - 8, 13));
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var t = UIRoot.Label(rt, text, new Vector2(0.5f, 0.5f), new Vector2(0, 0), TextAnchor.MiddleCenter, Soft);
            line = UIRoot.Img(rt, null, false);
            var lr = line.rectTransform; lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0); lr.anchoredPosition = new Vector2(0, -5); lr.sizeDelta = new Vector2(W / 3 - 20, 2);
            var trig = rt.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => { if (!_working && _tab != tab) { Sfx.Play("select", 0.5f); ShowTab(tab); } });
            trig.triggers.Add(click);
            return t;
        }

        // ---------------------------------------------------------------- open / close
        public void Open()
        {
            transform.SetAsLastSibling();
            MenuList.Overlay = gameObject;
            gameObject.SetActive(true);
            _openedAt = Time.unscaledTime;
            _who.text = $"Jugando como {Account.DisplayName} · hasta {Coop.MaxPlayers} aventureros por mundo";
            _code = "";
            ShowTab(Account.WorldOpen ? 1 : 0);
            Account.LoadFriendCode(c => { if (this && gameObject.activeInHierarchy && _tab == 1) PaintWorld(); });
        }

        public void Close()
        {
            MobileKeyboard.Close();
            gameObject.SetActive(false);
            if (MenuList.Overlay == gameObject) MenuList.Overlay = null;
        }

        void ShowTab(int tab)
        {
            _tab = tab;
            foreach (Transform c in _page) Destroy(c.gameObject);
            _rows.Clear();
            _codeText = _worldText = _roomsHead = null;
            _openRow = _visRow = null;
            for (int i = 0; i < 3; i++) { _tabText[i].color = tab == i ? Gold : Soft; _tabLine[i].color = tab == i ? Gold : Color.clear; }
            SetStatus("", Soft);
            if (tab == 0) BuildRooms(); else if (tab == 1) BuildInvite(); else BuildJoin();
            _index = FirstEnabled();
            Paint();
        }

        // ---------------------------------------------------------------- tab 1: salas abiertas
        List<Account.PublicWorld> _rooms;

        void BuildRooms()
        {
            _roomsHead = Line("", -50, Soft);
            float y = -63;
            if (_rooms != null)
                for (int i = 0; i < _rooms.Count && i < RoomsShown; i++)
                {
                    var w = _rooms[i];
                    bool full = w.players >= w.max_players;
                    Button(RoomText(w), ref y, () => Join(w.code), TextAnchor.MiddleLeft);
                    var row = _rows[_rows.Count - 1];
                    row.enabled = !full;
                    row.idle = w.players > 1 ? Good : UIRoot.Cream;
                }
            y = -151;
            Button("Actualizar la lista", ref y, () => LoadRooms(true));
            Button("Volver", ref y, Close);
            PaintRooms();
            if (_rooms == null || Time.unscaledTime >= _nextRooms) LoadRooms(false);
        }

        static string RoomText(Account.PublicWorld w)
        {
            string who = string.IsNullOrEmpty(w.hero) || w.hero == w.host_name ? Trim(w.host_name, 14) : Trim(w.host_name, 12) + " · " + Trim(w.hero, 10);
            string full = w.players >= w.max_players ? "  lleno" : "";
            return $"{who}   Nv {Mathf.Max(1, w.level)}   {Mathf.Max(1, w.players)}/{w.max_players}{full}";
        }

        void PaintRooms()
        {
            if (_roomsHead == null) return;
            if (_loadingRooms && _rooms == null) { _roomsHead.text = "Buscando salas abiertas…"; _roomsHead.color = Soft; return; }
            if (_rooms == null) { _roomsHead.text = "Salas públicas: entra en la que quieras."; _roomsHead.color = Soft; return; }
            if (_rooms.Count == 0)
            {
                _roomsHead.text = "No hay salas abiertas ahora. ¡Abre la tuya en «Mi mundo»!";
                _roomsHead.color = Gold;
                return;
            }
            int more = _rooms.Count - RoomsShown;
            _roomsHead.text = (_rooms.Count == 1 ? "1 sala abierta" : $"{_rooms.Count} salas abiertas") + (more > 0 ? $" · se muestran {RoomsShown}" : "") + " · elige una y entra";
            _roomsHead.color = Good;
        }

        void LoadRooms(bool byHand)
        {
            if (_loadingRooms) return;
            _loadingRooms = true;
            _nextRooms = Time.unscaledTime + RoomsEvery;
            if (byHand) SetStatus("Buscando salas abiertas…", Soft);
            PaintRooms();
            Account.ListPublicWorlds((list, err) =>
            {
                _loadingRooms = false;
                if (!this || !gameObject.activeInHierarchy) return;
                if (list == null) { if (_tab == 0) SetStatus(err, Bad); return; }
                _rooms = list;
                if (_tab != 0 || _working) return;
                // rebuild the list keeping the cursor on the same row when possible
                int keep = _index;
                ShowTab(0);
                _index = Mathf.Clamp(keep, 0, Mathf.Max(0, _rows.Count - 1));
                if (!_rows[_index].enabled) _index = FirstEnabled();
                Paint();
                if (byHand) SetStatus(list.Count == 0 ? "Nadie tiene su mundo abierto al público ahora mismo." : "Lista al día.", list.Count == 0 ? Soft : Good);
            });
        }

        // ---------------------------------------------------------------- tab 2: mi mundo
        void BuildInvite()
        {
            Line("Tu código de amigo", -50, Soft);
            var card = CodeBox(-62, 128, 22, Gold);
            _codeText = UIRoot.Label(card, "", new Vector2(0.5f, 0.5f), new Vector2(0, 1), TextAnchor.MiddleCenter, Gold);
            _worldText = Line("", -90, Soft);
            float y = -106;
            Button("", ref y, () => { Account.WorldPublic = !Account.WorldPublic; PaintWorld(); });
            _visRow = _rows[_rows.Count - 1];
            Line("", -118, Dim).name = "VisHelp";
            y = -136;
            Button("", ref y, ToggleWorld);
            _openRow = _rows[_rows.Count - 1];
            Button("Copiar código", ref y, CopyCode);
            Button("Volver", ref y, Close);
            PaintWorld();
        }

        void PaintWorld()
        {
            if (_codeText == null) return;
            string c = Account.FriendCode;
            _codeText.text = string.IsNullOrEmpty(c) ? "· · · ·" : string.Join(" ", c.ToCharArray());   // spaced: easy to read aloud
            bool pub = Account.WorldPublic;
            _worldText.text = Account.WorldOpen
                ? $"Tu mundo está abierto {(pub ? "a todos" : "a tus amigos")} · {Mathf.Clamp(Account.WorldPlayers, 1, Coop.MaxPlayers)}/{Coop.MaxPlayers} aventureros"
                : "Tu mundo está cerrado";
            _worldText.color = Account.WorldOpen ? Good : Soft;
            if (_visRow != null) _visRow.label.text = pub ? "Sala: Pública" : "Sala: Solo con código";
            var help = _page.Find("VisHelp");
            if (help) help.GetComponent<Text>().text = pub ? $"Sale en «Salas abiertas»: cualquiera puede entrar (máx. {Coop.MaxPlayers})." : "Solo entra quien escriba tu código.";
            if (_openRow != null) _openRow.label.text = Account.WorldOpen ? "Cerrar mi mundo" : "Abrir mi mundo y jugar";
            if (string.IsNullOrEmpty(c) && string.IsNullOrEmpty(_status.text) && !string.IsNullOrEmpty(Account.Status)) SetStatus(Account.Status, Bad);
        }

        void ToggleWorld()
        {
            if (string.IsNullOrEmpty(Account.FriendCode)) { SetStatus("Aún no tienes código: comprueba tu conexión.", Bad); return; }
            bool open = !Account.WorldOpen;
            _working = true; SetStatus(open ? "Abriendo tu mundo…" : "Cerrando tu mundo…", Soft);
            Account.SetWorldOpen(open, (ok, err) =>
            {
                _working = false;
                if (!this || !gameObject.activeInHierarchy) return;
                PaintWorld();
                if (!ok) { SetStatus(err, Bad); return; }
                if (!open) { SetStatus("Tu mundo está cerrado: nadie más puede entrar.", Soft); return; }
                var b = Coop.Backend;
                if (b != null && b.Ready) b.CreateRoom(Account.FriendCode, !Account.WorldPublic, (k, m) => { if (!k) { Account.SetWorldOpen(false); UIRoot.Toast(m.ToUpper(), 5f); } });
                SetStatus(Account.WorldPublic ? "¡Sala pública abierta! Entrando en tu partida…" : "¡Mundo abierto! Entrando en tu partida…", Good);
                if (onPlay != null) { Close(); onPlay(); }
            });
        }

        void CopyCode()
        {
            if (string.IsNullOrEmpty(Account.FriendCode)) { SetStatus("Aún no tienes código: comprueba tu conexión.", Bad); return; }
            GUIUtility.systemCopyBuffer = Account.FriendCode;
            SetStatus($"Copiado: {Account.FriendCode}. Pégaselo a tus amigos.", Good);
        }

        // ---------------------------------------------------------------- tab 3: unirse con código
        void BuildJoin()
        {
            Line("Código de tu amigo", -50, Soft);
            var field = CodeBox(-62, 128, 18, Accent);
            var t = UIRoot.Label(field, "", new Vector2(0.5f, 0.5f), new Vector2(0, 1), TextAnchor.MiddleCenter, UIRoot.Cream);
            var fr = new Row { rt = field, label = t, field = true, idle = UIRoot.Cream };
            Hook(field.gameObject, fr);
            float y = -84;
            Button("Entrar en su mundo", ref y, () => Join(_code));
            var recent = Account.RecentFriends();
            Line(recent.Count > 0 ? "Amigos recientes" : "Aquí aparecerán los amigos con los que juegues.", -97, Dim);
            y = -108;
            foreach (var r in recent)
            {
                var k = r;
                Button(RecentText(k), ref y, () => Join(k.code), TextAnchor.MiddleLeft);
                Refresh(k);
            }
            y = Mathf.Min(y, -162);
            Button("Volver", ref y, Close);
            PaintField();
        }

        string RecentText(Account.Recent r)
        {
            string state = !_recentState.TryGetValue(r.code, out var w) ? "…" : w == null ? "" : w.online ? $"jugando {w.players}/{w.max_players}" : "mundo cerrado";
            return $"{Trim(r.name, 14)}  {r.code}" + (state.Length > 0 ? "   " + state : "");
        }

        void Refresh(Account.Recent r)
        {
            Account.FindWorld(r.code, (w, err) =>
            {
                _recentState[r.code] = w;
                if (!this || !gameObject.activeInHierarchy || _tab != 2) return;
                foreach (var row in _rows) if (row.act != null && row.label.text.Contains(r.code)) { row.label.text = RecentText(r); row.idle = w != null && w.online ? Good : Soft; }
                Paint();
            });
        }

        void PaintField()
        {
            var f = _rows.Find(r => r.field);
            if (f == null) return;
            bool on = _rows.IndexOf(f) == _index;
            string shown = _code.Length > 4 ? _code.Substring(0, 4) + "-" + _code.Substring(4) : _code;
            f.label.text = shown.Length == 0 && MobileKeyboard.Needed && !MobileKeyboard.OpenFor(f) ? "Toca para escribir" :
                           shown.Length == 0 && !on ? "K 7 Q X - 2 9" : string.Join(" ", shown.ToCharArray()) + (on && (_blink % 1f) < 0.5f ? " _" : "");
            f.label.color = shown.Length == 0 && !on ? Dim : UIRoot.Cream;
        }

        void Join(string code)
        {
            code = (code ?? "").Replace("-", "");
            if (code.Length != 6) { SetStatus("Escribe las 6 letras y números del código de tu amigo.", Bad); return; }
            _working = true; SetStatus("Buscando el mundo de tu amigo…", Soft);
            Account.FindWorld(code, (w, err) =>
            {
                _working = false;
                if (!this || !gameObject.activeInHierarchy) return;
                if (w == null) { SetStatus(err, Bad); return; }
                if (!w.online) { SetStatus($"{w.host_name} tiene su mundo cerrado. Pídele que lo abra.", Gold); if (_tab == 0) LoadRooms(false); return; }
                if (w.players >= w.max_players) { SetStatus($"El mundo de {w.host_name} está lleno ({w.players}/{w.max_players}).", Gold); return; }
                var b = Coop.Backend;
                if (b == null) { SetStatus($"Mundo de {w.host_name} encontrado ({w.players}/{w.max_players}). La conexión en vivo llega pronto.", Gold); return; }
                _working = true; SetStatus($"Entrando en el mundo de {w.host_name}…", Soft);
                b.JoinRoom(Account.Pretty(code), (ok, msg) => { _working = false; if (!this) return; SetStatus(ok ? "¡Dentro! Cargando el mundo de tu amigo…" : msg, ok ? Good : Bad); if (ok && onPlay != null) { Close(); onPlay(); } });
            });
        }

        // ---------------------------------------------------------------- building blocks
        Text Line(string text, float y, Color c)
        {
            var t = UIRoot.Label(_page, text, new Vector2(0.5f, 1), new Vector2(0, y), TextAnchor.UpperCenter, c);
            t.rectTransform.sizeDelta = new Vector2(W - 24, 12);
            return t;
        }

        RectTransform CodeBox(float y, float w, float h, Color frame)
        {
            var outer = UIRoot.Rect(_page, "CodeBox", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(w, h));
            outer.pivot = new Vector2(0.5f, 1);
            var o = outer.gameObject.AddComponent<Image>(); o.color = frame;
            var inner = UIRoot.Rect(outer, "Inner", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-2, -2));
            inner.gameObject.AddComponent<Image>().color = Ink;
            return outer;
        }

        void Button(string text, ref float y, Action act, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = UIRoot.Rect(_page, text, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(W - 40, 11));
            var t = UIRoot.Label(rt, text, align == TextAnchor.MiddleLeft ? new Vector2(0, 0.5f) : new Vector2(0.5f, 0.5f), new Vector2(align == TextAnchor.MiddleLeft ? 6 : 0, 0), align, Soft);
            t.rectTransform.sizeDelta = new Vector2(W - 48, 12);
            var row = new Row { rt = rt, label = t, act = act };
            Hook(rt.gameObject, row);
            y -= 11;
        }

        void Hook(GameObject go, Row row)
        {
            var hit = go.GetComponent<Image>(); if (hit == null) hit = go.AddComponent<Image>();
            if (!row.field) hit.color = new Color(1, 1, 1, 0);
            hit.raycastTarget = true;
            var trig = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { int i = _rows.IndexOf(row); if (i >= 0 && row.enabled && i != _index) { _index = i; Paint(); Sfx.Play("select", 0.4f); } });
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => { int i = _rows.IndexOf(row); if (i >= 0 && row.enabled) { _index = i; Paint(); if (!row.field) Activate(); else Keyboard(row); } });
            trig.triggers.Add(enter); trig.triggers.Add(click);
            _rows.Add(row);
        }

        static string Trim(string s, int n) => string.IsNullOrEmpty(s) ? "Amigo" : s.Length <= n ? s : s.Substring(0, n - 1) + "…";

        int FirstEnabled() { for (int i = 0; i < _rows.Count; i++) if (_rows[i].enabled) return i; return 0; }

        void Paint()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (r.field) { r.rt.GetComponent<Image>().color = i == _index ? Gold : Accent; continue; }
                r.label.color = !r.enabled ? Dim : i == _index ? Gold : r.idle;
            }
            PaintField();
        }

        void SetStatus(string s, Color c) { _status.text = s ?? ""; _status.color = c; }

        void Move(int d)
        {
            if (_rows.Count == 0) return;
            int i = _index;
            for (int n = 0; n < _rows.Count; n++) { i = (i + d + _rows.Count) % _rows.Count; if (_rows[i].enabled) break; }
            _index = i; Paint(); Sfx.Play("select", 0.45f);
        }

        void Activate()
        {
            if (_working || _rows.Count == 0) return;
            var r = _rows[_index];
            if (r.field && MobileKeyboard.Needed && _code.Length < 6) { Keyboard(r); return; }   // phones: type the code first
            if (r.field) { Join(_code); return; }
            if (!r.enabled) { Sfx.Play("error", 0.5f); return; }
            Sfx.Play("confirm", 0.6f);
            r.act?.Invoke();
        }

        void Update()
        {
            if (MenuList.Overlay != gameObject || Time.unscaledTime - _openedAt < 0.15f) return;
            _blink += Time.unscaledDeltaTime;
            if (_working) return;
            var cur = _rows.Count > 0 ? _rows[_index] : null;
            // phones: the system keyboard writes the code; Done tries to join
            foreach (var r in _rows)
                if (r.field && MobileKeyboard.Poll(r, out string typed, out bool done, out bool cancelled))
                {
                    _code = ""; AddCode(typed); PaintField();
                    if (done && !cancelled && _code.Length == 6) Join(_code);
                    return;
                }
            if ((Input.GetKeyDown(KeyCode.Escape) || GameInput.RightClick || (TouchControls.Active && TouchControls.Instance.UiBack)) && !MobileKeyboard.JustClosed) { Sfx.Play("select", 0.5f); Close(); return; }
            if (cur != null && cur.field)
            {
                // typing the friend's code: letters and numbers only, the dash is put by itself; AltGr is typing too
                bool altGr = Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr) || Input.GetKey(KeyCode.LeftAlt);
                bool ctrl = !altGr && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
                if (ctrl && Input.GetKeyDown(KeyCode.V)) AddCode(GUIUtility.systemCopyBuffer);
                else if (!ctrl)
                    foreach (char ch in Input.inputString)
                    {
                        if (ch == '\b') { if (_code.Length > 0) _code = _code.Substring(0, _code.Length - 1); }
                        else if (ch == '\n' || ch == '\r') { Activate(); return; }
                        else AddCode(ch.ToString());
                    }
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Tab)) Move(1);
                else if (Input.GetKeyDown(KeyCode.UpArrow)) Move(-1);
                else if (Input.GetKeyDown(KeyCode.LeftArrow)) { Sfx.Play("select", 0.5f); ShowTab((_tab + 2) % 3); }
                else if (Input.GetKeyDown(KeyCode.RightArrow)) { Sfx.Play("select", 0.5f); ShowTab((_tab + 1) % 3); }
                PaintField();
                return;
            }
            if (_tab == 0 && !_loadingRooms && Time.unscaledTime >= _nextRooms) LoadRooms(false);   // the list stays fresh by itself
            if (GameInput.Left) { Sfx.Play("select", 0.5f); ShowTab((_tab + 2) % 3); }
            else if (GameInput.Right) { Sfx.Play("select", 0.5f); ShowTab((_tab + 1) % 3); }
            else if (GameInput.Up) Move(-1);
            else if (GameInput.Down) Move(1);
            else if (GameInput.Confirm) Activate();
        }

        /// <summary>Phones: opens the system keyboard for the friend's code.</summary>
        void Keyboard(Row r)
        {
            if (!MobileKeyboard.Needed || _working) return;
            MobileKeyboard.Open(r, _code, TouchScreenKeyboardType.ASCIICapable, false, "Código de tu amigo (K7QX29)", 7);
        }

        void AddCode(string s)
        {
            foreach (char ch in s ?? "")
            {
                if (_code.Length >= 6) break;
                char u = char.ToUpperInvariant(ch);
                if ((u >= 'A' && u <= 'Z') || (u >= '0' && u <= '9')) _code += u;
            }
            _blink = 0f;
        }
    }
}
