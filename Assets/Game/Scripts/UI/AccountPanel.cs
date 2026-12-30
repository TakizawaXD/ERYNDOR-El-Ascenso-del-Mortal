using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>"Iniciar sesión" on the title (2026-12-04): e-mail + password of the account made on the website, or,
    /// when signed in, who you are and the cloud saves. A small form drawn like the other title dialogs: arrows or Tab
    /// move between rows, Enter acts, Esc closes, the mouse works too and Ctrl+V pastes into a field.</summary>
    public class AccountPanel : MonoBehaviour
    {
        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Accent = new Color32(0xd9, 0xa8, 0xff, 0xff),
                              Gold = new Color32(0xff, 0xc8, 0x5a, 0xff), Good = new Color32(0x8b, 0xe0, 0x8f, 0xff), Bad = new Color32(0xff, 0x8a, 0x97, 0xff);
        const float W = 236, H = 150;
        const int MaxField = 64;

        class Row { public RectTransform rt; public Text label; public Image box; public Action act; public bool field, secret; public string value = ""; public string caption; }

        readonly List<Row> _rows = new List<Row>();
        RectTransform _box;
        Text _title, _note, _status;
        int _index;
        float _openedAt, _blink;
        bool _signedInView, _working;

        /// <summary>Runs after a successful sign-in (the co-op screen uses it to continue where it was).</summary>
        public Action onSignedIn;
        public Action onClosed;

        public static AccountPanel Create(RectTransform root)
        {
            var dim = UIRoot.Rect(root, "Account", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.09f, 0.82f);
            var p = dim.gameObject.AddComponent<AccountPanel>();
            p._box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            UIRoot.Backing(p._box, new Vector2(W, H));
            var bg = UIRoot.Img(p._box, GameAssets.I ? GameAssets.I.panel : null, true); bg.rectTransform.sizeDelta = new Vector2(W, H);
            if (!GameAssets.I || !GameAssets.I.panel) bg.color = new Color(0.08f, 0.05f, 0.14f, 0.97f);
            p._title = UIRoot.Label(p._box, "", new Vector2(0.5f, 1), new Vector2(0, -7), TextAnchor.UpperCenter, Accent);
            p._note = UIRoot.Label(p._box, "", new Vector2(0.5f, 1), new Vector2(0, -19), TextAnchor.UpperCenter, Soft);
            p._note.rectTransform.sizeDelta = new Vector2(W - 20, 12);
            p._status = UIRoot.Label(p._box, "", new Vector2(0.5f, 0), new Vector2(0, 7), TextAnchor.LowerCenter, Soft);
            p._status.rectTransform.sizeDelta = new Vector2(W - 16, 12);
            p._status.horizontalOverflow = HorizontalWrapMode.Wrap;
            dim.gameObject.SetActive(false);
            Account.Changed += p.OnAccountChanged;
            return p;
        }

        void OnDestroy() { Account.Changed -= OnAccountChanged; }

        /// <summary>Shows the panel: the form when signed out (note = why it was opened), the account when signed in.</summary>
        public void Open(string note = null)
        {
            Account.Init();
            transform.SetAsLastSibling();
            MenuList.Overlay = gameObject;
            gameObject.SetActive(true);
            _openedAt = Time.unscaledTime;
            Build(note);
        }

        public void Close()
        {
            MobileKeyboard.Close();
            gameObject.SetActive(false);
            if (MenuList.Overlay == gameObject) MenuList.Overlay = null;
            onClosed?.Invoke();
        }

        void OnAccountChanged() { if (gameObject.activeInHierarchy && !_working && _signedInView != Account.SignedIn) Build(null); else if (gameObject.activeInHierarchy) RefreshStatus(); }

        // ---------------------------------------------------------------- layout
        void Build(string note)
        {
            foreach (var r in _rows) Destroy(r.rt.gameObject);
            _rows.Clear();
            _signedInView = Account.SignedIn;
            if (_signedInView)
            {
                _title.text = UIRoot.Pretty("Tu cuenta");
                _note.text = string.IsNullOrEmpty(note) ? $"Conectado como {Account.DisplayName}" : note;
                _note.color = Good;
                AddLine(Account.Email, -32);
                float y = -50;
                AddButton("Sincronizar partidas", ref y, () => { _working = true; SetStatus("Sincronizando…", Soft); Account.Sync(() => { _working = false; RefreshStatus(); }); });
                AddButton("Ver mi perfil y logros en la web", ref y, () => Application.OpenURL(Account.AccountPage));
                AddButton("Cerrar sesión", ref y, () => { Account.SignOut(); Build("Sesión cerrada."); });
                AddButton("Volver", ref y, Close);
                RefreshStatus();
            }
            else
            {
                _title.text = UIRoot.Pretty("Iniciar sesión");
                _note.text = string.IsNullOrEmpty(note) ? "Con tu cuenta de la web de ERYNDOR" : note;
                _note.color = string.IsNullOrEmpty(note) ? Soft : Gold;
                float y = -32;
                AddField("Correo", false, ref y);
                AddField("Contraseña", true, ref y);
                y -= 2;
                AddButton("Entrar", ref y, SignIn);
                AddButton("Crear cuenta (se abre la web)", ref y, () => { Account.OpenRegister(); SetStatus("Crea tu cuenta en la web y vuelve aquí para entrar.", Gold); });
                AddButton("Volver", ref y, Close);
                SetStatus(Account.Status, Bad);
            }
            Select(0);
        }

        void AddLine(string text, float y)
        {
            var rt = UIRoot.Rect(_box, "Line", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(W - 24, 12));
            var t = UIRoot.Label(rt, text, new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter, Soft);
            t.text = text;                                                   // e-mails as typed (no Pretty)
            _rows.Add(new Row { rt = rt, label = t });
            _rows[_rows.Count - 1].act = null;
        }

        void AddField(string caption, bool secret, ref float y)
        {
            // caption on top, a 14 px box under it; the pixel font draws ~2 px under its line box, so the text is raised
            var rt = UIRoot.Rect(_box, caption, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(W - 24, 26));
            UIRoot.Label(rt, caption, new Vector2(0, 1), new Vector2(2, 1), TextAnchor.UpperLeft, Accent);
            var field = UIRoot.Rect(rt, "Field", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 14));
            field.pivot = new Vector2(0.5f, 0);
            var box = field.gameObject.AddComponent<Image>(); box.color = new Color32(0x04, 0x03, 0x1f, 0xff);
            var t = UIRoot.Label(field, "", new Vector2(0, 0.5f), new Vector2(4, 1), TextAnchor.MiddleLeft, UIRoot.Cream);
            t.rectTransform.sizeDelta = new Vector2(W - 32, 12);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var row = new Row { rt = rt, label = t, box = box, field = true, secret = secret, caption = caption };
            Hook(field.gameObject, row);
            _rows.Add(row);
            y -= 28;
        }

        void AddButton(string text, ref float y, Action act)
        {
            var rt = UIRoot.Rect(_box, text, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(W - 24, 12));
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var t = UIRoot.Label(rt, text, new Vector2(0.5f, 0.5f), new Vector2(0, -1), TextAnchor.MiddleCenter, Soft);
            var row = new Row { rt = rt, label = t, act = act };
            Hook(rt.gameObject, row);
            _rows.Add(row);
            y -= 13;
        }

        void Hook(GameObject go, Row row)
        {
            var img = go.GetComponent<Image>(); if (img) img.raycastTarget = true;
            var trig = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { int i = _rows.IndexOf(row); if (i >= 0 && i != _index) { Select(i); Sfx.Play("select", 0.4f); } });
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => { int i = _rows.IndexOf(row); if (i >= 0) { Select(i); if (!row.field) Activate(); else Keyboard(row); } });
            trig.triggers.Add(enter); trig.triggers.Add(click);
        }

        bool Selectable(int i) => i >= 0 && i < _rows.Count && (_rows[i].field || _rows[i].act != null);

        void Select(int i)
        {
            if (_rows.Count == 0) return;
            int guard = 0;
            while (!Selectable(i) && guard++ < _rows.Count) i = (i + 1) % _rows.Count;
            _index = i;
            Paint();
        }

        void Move(int d)
        {
            int i = _index;
            for (int n = 0; n < _rows.Count; n++) { i = (i + d + _rows.Count) % _rows.Count; if (Selectable(i)) break; }
            _index = i; Paint();
            Sfx.Play("select", 0.45f);
        }

        void Paint()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                bool on = i == _index;
                if (r.field)
                {
                    r.box.color = on ? new Color32(0x1a, 0x10, 0x3a, 0xff) : new Color32(0x04, 0x03, 0x1f, 0xff);
                    var o = r.box.GetComponent<Outline>();
                    if (o == null) o = r.box.gameObject.AddComponent<Outline>();
                    o.effectColor = on ? (Color)Gold : new Color32(0x3a, 0x2a, 0x70, 0xff); o.effectDistance = new Vector2(1, -1);
                }
                else if (r.act != null) r.label.color = on ? Gold : Soft;
            }
        }

        void SetStatus(string text, Color c) { _status.text = text ?? ""; _status.color = c; }

        void RefreshStatus()
        {
            if (!_signedInView) return;
            if (Account.Busy) { SetStatus("Sincronizando…", Soft); return; }
            int n = 0; foreach (var c in Account.Cloud) if (c != null) n++;
            string s = string.IsNullOrEmpty(Account.Status) ? $"{n} de {SaveSystem.Slots} ranuras en la nube" : Account.Status;
            SetStatus(s, Soft);
        }

        // ---------------------------------------------------------------- actions
        void Activate()
        {
            if (_working || _index < 0 || _index >= _rows.Count) return;
            var r = _rows[_index];
            if (r.field && MobileKeyboard.Needed) { Keyboard(r); return; }   // phones: OK on a field opens the keyboard
            if (r.field) { Move(1); return; }                   // Enter on a field goes to the next row
            Sfx.Play("confirm", 0.6f);
            r.act?.Invoke();
        }

        void SignIn()
        {
            string email = "", pass = "";
            foreach (var r in _rows) if (r.field) { if (r.secret) pass = r.value; else email = r.value.Trim(); }
            if (!email.Contains("@") || email.Length < 5) { SetStatus("Escribe el correo de tu cuenta.", Bad); SelectField(false); return; }
            if (pass.Length < 6) { SetStatus("Escribe tu contraseña.", Bad); SelectField(true); return; }
            _working = true;
            SetStatus("Entrando…", Soft);
            Account.SignIn(email, pass, (ok, msg) =>
            {
                _working = false;
                if (this == null) return;
                if (!ok) { SetStatus(msg, Bad); Sfx.Play("error", 0.6f); return; }
                Sfx.Play("confirm", 0.8f);
                Build(msg);
                if (onSignedIn != null) { var go = onSignedIn; onSignedIn = null; Close(); go(); }
            });
        }

        void SelectField(bool secret) { for (int i = 0; i < _rows.Count; i++) if (_rows[i].field && _rows[i].secret == secret) { _index = i; Paint(); return; } }

        // ---------------------------------------------------------------- phones: the system keyboard
        /// <summary>Opens the phone's keyboard for this field (nothing on a PC, where you just type).</summary>
        void Keyboard(Row r)
        {
            if (!MobileKeyboard.Needed || r == null || !r.field || _working) return;
            MobileKeyboard.Open(r, r.value, r.secret ? TouchScreenKeyboardType.Default : TouchScreenKeyboardType.EmailAddress,
                                r.secret, r.caption, MaxField);
        }

        /// <summary>Copies what is typed on the phone's keyboard into the field; Done on the e-mail goes on to the
        /// password, Done on the password signs in.</summary>
        void PollKeyboard(Row cur)
        {
            foreach (var r in _rows)
            {
                if (!r.field || !MobileKeyboard.Poll(r, out string text, out bool done, out bool cancelled)) continue;
                r.value = ""; Type(text, r);
                if (!done || cancelled) return;
                if (r.secret) { Sfx.Play("confirm", 0.6f); SignIn(); }
                else { SelectField(true); Keyboard(_rows[_index]); }
                return;
            }
        }

        // ---------------------------------------------------------------- input
        void Update()
        {
            if (MenuList.Overlay != gameObject) return;
            _blink += Time.unscaledDeltaTime;
            var cur = _index >= 0 && _index < _rows.Count ? _rows[_index] : null;
            // field text (with a blinking caret on the focused one)
            foreach (var r in _rows)
                if (r.field)
                {
                    string shown = r.secret ? new string('*', r.value.Length) : r.value;
                    if (shown.Length == 0 && MobileKeyboard.Needed && !MobileKeyboard.OpenFor(r)) { r.label.text = "Toca para escribir"; r.label.color = Soft; continue; }
                    r.label.color = UIRoot.Cream;
                    if (shown.Length > 34) shown = "…" + shown.Substring(shown.Length - 33);
                    r.label.text = shown + (r == cur && (_blink % 1f) < 0.55f ? "_" : "");
                }
            if (Time.unscaledTime - _openedAt < 0.15f || _working) return;
            PollKeyboard(cur);
            if (_working || !gameObject.activeSelf) return;

            if ((Input.GetKeyDown(KeyCode.Escape) || GameInput.RightClick || (TouchControls.Active && TouchControls.Instance.UiBack)) && !MobileKeyboard.JustClosed) { Sfx.Play("select", 0.5f); Close(); return; }
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.Tab)) { Move(shift ? -1 : 1); return; }
            if (Input.GetKeyDown(KeyCode.UpArrow)) { Move(-1); return; }
            if (Input.GetKeyDown(KeyCode.DownArrow)) { Move(1); return; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                // Enter on the password field signs in straight away
                if (cur != null && cur.field && cur.secret) { Sfx.Play("confirm", 0.6f); SignIn(); }
                else Activate();
                return;
            }
            if (cur == null || !cur.field)
            {
                // on the buttons the usual W/S also move
                if (GameInput.Up) Move(-1); else if (GameInput.Down) Move(1);
                return;
            }
            // AltGr (the @ on Spanish keyboards: AltGr+2 or AltGr+Q) reaches Unity as Ctrl+Alt: that is typing, not a shortcut
            bool altGr = Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr) || Input.GetKey(KeyCode.LeftAlt);
            bool ctrl = !altGr && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            if (ctrl && Input.GetKeyDown(KeyCode.V)) { Type(GUIUtility.systemCopyBuffer, cur); return; }
            if (ctrl) return;
            foreach (char ch in Input.inputString)
            {
                if (ch == '\b') { if (cur.value.Length > 0) cur.value = cur.value.Substring(0, cur.value.Length - 1); }
                else if (ch == '\n' || ch == '\r' || ch == '\t') continue;
                else Type(ch.ToString(), cur);
            }
        }

        /// <summary>For tests: writes into the e-mail (or password) field as if typed.</summary>
        public void TypeInto(bool password, string text) { foreach (var r in _rows) if (r.field && r.secret == password) { Type(text, r); return; } }

        void Type(string text, Row r)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (char ch in text)
            {
                if (r.value.Length >= MaxField) break;
                if (ch < ' ' || ch == 127) continue;
                if (!r.secret && ch == ' ') continue;                        // e-mails have no spaces
                r.value += ch;
            }
            _blink = 0f;
        }
    }
}
