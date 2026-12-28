using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Conversation box (portrait, name, trade, text and answers), camp menu and the orders for raised allies.</summary>
    public partial class WorldUI
    {
        RectTransform _talk, _talkBox, _talkRibbon, _talkHi, _talkArrow, _talkSep, _talkPortraitBox;
        Image _talkPortrait, _talkFrame, _talkBack; int _talkZoom = 2;
        /// <summary>Size of the next speaker in the portrait: 2 for people, 1 for the big folk of Hell and the Void.</summary>
        public static int TalkZoom = 2;
        /// <summary>The dye of the next portrait (a guard in uniform); it lasts one talk.</summary>
        public static Material TalkPaint; public static string TalkCrest; Image _talkCrest; string _crestOf;
        Text _talkName, _talkJob, _talkText;
        MenuList _talkMenu;
        Sprite[] _talkFrames;
        float _talkAnim, _talkShown, _talkOpenT;
        string _talkFull = "";
        Vector2 _talkArrowAt;
        Image _talkHiImg;

        public static bool TalkOpen => _i != null && _i._talk != null && _i._talk.gameObject.activeSelf;
        public static string TalkText => _i != null ? _i._talkFull : "";
        public static int TalkOptions => _i != null && _i._talkMenu != null ? _i._talkMenu.Count : 0;
        public static MenuList TalkMenu => _i != null ? _i._talkMenu : null;

        const float TalkW = 312, TextX = 70, TextW = 232, CharsPerLine = 49, TypeSpeed = 75f;

        // The conversation box (2026-12-07): an ornate dark-blue plate with a gold frame and corner studs, the speaker's
        // portrait in a gilded frame that rises above the box, the name on a red ribbon over its top edge, the trade under
        // it, the words typed out letter by letter, a gold rule, and the answers with a glowing bar and an arrow on the
        // chosen one. It slides up when it opens.
        void BuildTalk()
        {
            _talk = UIRoot.Rect(_root, "Talk", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var shade = _talk.gameObject.AddComponent<Image>();
            shade.sprite = TalkArt.Vignette(); shade.color = new Color(0.02f, 0.01f, 0.05f, 0.55f);
            _panels.Add(_talk);
            _talkBox = UIRoot.Rect(_talk, "Box", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(TalkW, 60));
            var plate = UIRoot.Img(_talkBox, TalkArt.Plate(), true); UIRoot.Stretch(plate.rectTransform);

            // the portrait: a gilded frame standing up out of the box
            _talkPortraitBox = UIRoot.Rect(_talkBox, "PortraitFrame", new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, 20), new Vector2(58, 58));
            _talkFrame = _talkPortraitBox.gameObject.AddComponent<Image>(); _talkFrame.sprite = TalkArt.Frame(); _talkFrame.type = Image.Type.Sliced; _talkFrame.raycastTarget = false;
            var inner = UIRoot.Rect(_talkPortraitBox, "Inner", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            inner.offsetMin = new Vector2(4, 4); inner.offsetMax = new Vector2(-4, -4);
            _talkBack = inner.gameObject.AddComponent<Image>(); _talkBack.sprite = TalkArt.Backdrop(); _talkBack.raycastTarget = false;
            inner.gameObject.AddComponent<RectMask2D>();
            _talkPortrait = UIRoot.Img(inner, null, false); _talkPortrait.rectTransform.sizeDelta = new Vector2(64, 64);
            var shine = UIRoot.Img(_talkPortraitBox, TalkArt.Shine(), false); UIRoot.Stretch(shine.rectTransform);
            shine.rectTransform.offsetMin = new Vector2(4, 4); shine.rectTransform.offsetMax = new Vector2(-4, -4);

            // the name on its ribbon, over the top edge
            _talkRibbon = UIRoot.Rect(_talkBox, "Ribbon", new Vector2(0, 1), new Vector2(0, 1), new Vector2(TextX - 6, 7), new Vector2(90, 14));
            var rib = _talkRibbon.gameObject.AddComponent<Image>(); rib.sprite = TalkArt.Ribbon(); rib.type = Image.Type.Sliced; rib.raycastTarget = false;
            _talkName = Label(_talkRibbon, "", new Vector2(0, 0.5f), new Vector2(8, 2), TextAnchor.MiddleLeft, UIRoot.Cream);
            _talkJob = Label(_talkBox, "", new Vector2(0, 1), new Vector2(TextX, -8), TextAnchor.UpperLeft, GoldC);
            _talkText = Label(_talkBox, "", new Vector2(0, 1), new Vector2(TextX, -19), TextAnchor.UpperLeft, new Color32(0xe4, 0xdc, 0xcc, 0xff));
            _talkText.rectTransform.sizeDelta = new Vector2(TextW, 30); _talkText.horizontalOverflow = HorizontalWrapMode.Wrap;

            // the rule between the words and the answers, the bar and the arrow of the chosen answer
            _talkSep = UIRoot.Img(_talkBox, TalkArt.Rule(), false).rectTransform;
            _talkSep.anchorMin = _talkSep.anchorMax = new Vector2(0, 1); _talkSep.pivot = new Vector2(0, 0.5f); _talkSep.sizeDelta = new Vector2(TextW, 5);
            _talkHiImg = UIRoot.Img(_talkBox, TalkArt.Bar(), false); _talkHi = _talkHiImg.rectTransform;
            _talkHi.anchorMin = _talkHi.anchorMax = new Vector2(0, 1); _talkHi.pivot = new Vector2(0, 1); _talkHi.sizeDelta = new Vector2(TextW - 4, 10);
            _talkArrow = UIRoot.Img(_talkBox, TalkArt.Arrow(), false).rectTransform;
            _talkArrow.anchorMin = _talkArrow.anchorMax = new Vector2(0, 1); _talkArrow.pivot = new Vector2(0, 1); _talkArrow.sizeDelta = new Vector2(5, 7);
            _talk.gameObject.SetActive(false);
        }

        /// <summary>Shows a line of a conversation with its answers (W/S + Enter, or mouse).</summary>
        public static void Talk(Sprite[] portrait, string name, string job, string text, string[] options, Action[] actions)
        {
            var ui = I;
            bool opening = !ui._talk.gameObject.activeSelf;
            if (opening) { Open(ui._talk); ui._talkOpenT = 0f; }
            ui._talkFrames = portrait; ui._talkZoom = TalkZoom; TalkZoom = 2; ui._talkPortrait.material = TalkPaint; TalkPaint = null; ui._crestOf = TalkCrest; TalkCrest = null;
            bool face = portrait != null && portrait.Length > 0;
            ui._talkPortraitBox.gameObject.SetActive(face);
            float x0 = face ? TextX : 12, w = face ? TextW : TalkW - 24;
            // the portrait's backdrop takes a colour of its own per speaker
            ui._talkBack.color = TalkArt.Tint(name);
            var pr = ui._talkPortrait.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.localScale = Vector3.one;

            ui._talkName.text = UIRoot.Pretty(name ?? "");
            ui._talkRibbon.gameObject.SetActive(!string.IsNullOrEmpty(name));
            ui._talkRibbon.anchoredPosition = new Vector2(x0 - 6, 7);
            ui._talkRibbon.sizeDelta = new Vector2(Mathf.Clamp(ui._talkName.preferredWidth + 18, 40, TalkW - x0 - 8), 14);
            ui._talkJob.text = UIRoot.Pretty(job ?? "");
            ui._talkJob.rectTransform.anchoredPosition = new Vector2(x0 + 2, -9);
            bool hasJob = !string.IsNullOrEmpty(job);

            ui._talkFull = UIRoot.Pretty(text ?? ""); ui._talkShown = 0f; ui._talkText.text = "";
            float textTop = hasJob ? 19 : 11;
            int lines = Mathf.Clamp(Mathf.CeilToInt(ui._talkFull.Length / (CharsPerLine * w / TextW)), 1, 7);
            foreach (char c in ui._talkFull) if (c == '\n') lines++;
            lines = Mathf.Min(lines, 9);
            var tr = ui._talkText.rectTransform;
            tr.anchoredPosition = new Vector2(x0 + 2, -textTop); tr.sizeDelta = new Vector2(w, lines * 10 + 4);
            float textBottom = textTop + lines * 10 + 2;
            float sepY = textBottom + 3;
            ui._talkSep.anchoredPosition = new Vector2(x0, -sepY); ui._talkSep.sizeDelta = new Vector2(w, 5);
            ui._talkSep.gameObject.SetActive(options.Length > 0);
            float optTop = sepY + 5;
            float h = Mathf.Max(face ? 44 : 30, optTop + options.Length * 10 + 7);
            ui._talkBox.sizeDelta = new Vector2(TalkW, h);

            if (ui._talkMenu != null) Destroy(ui._talkMenu.gameObject);
            ui._talkMenu = MenuList.Create(ui._talkBox, options, actions, Vector2.zero, new Color32(0xb4, 0xae, 0xc4, 0xff), GoldC, 10);
            ui._talkMenu.plain = true;
            var mr = (RectTransform)ui._talkMenu.transform;
            mr.anchorMin = mr.anchorMax = new Vector2(0, 1); mr.pivot = new Vector2(0, 1);
            mr.anchoredPosition = new Vector2(x0 + 12, -optTop);
            mr.sizeDelta = new Vector2(w - 14, options.Length * 10);
            foreach (var t in ui._talkMenu.GetComponentsInChildren<Text>())
            {
                var rt = t.rectTransform; float y = rt.anchoredPosition.y;
                t.alignment = TextAnchor.UpperLeft;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(0, y); rt.sizeDelta = new Vector2(w - 14, 10);
            }
            ui._talkHi.sizeDelta = new Vector2(w - 2, 10);
            ui._talkHi.gameObject.SetActive(options.Length > 0); ui._talkArrow.gameObject.SetActive(options.Length > 0);
            float hx = x0, top = optTop;
            void Mark(int i)
            {
                ui._talkHi.anchoredPosition = new Vector2(hx + 2, -(top + i * 10) + 1);
                ui._talkArrow.anchoredPosition = ui._talkArrowAt = new Vector2(hx + 4, -(top + i * 10) - 1);
            }
            ui._talkMenu.Changed = Mark;
            ui._talkMenu.Select(0);
            ui._talkHi.SetAsLastSibling(); ui._talkArrow.SetAsLastSibling(); mr.SetAsLastSibling();
            ui._talkPortraitBox.SetAsLastSibling(); ui._talkRibbon.SetAsLastSibling();
            Sfx.Play("talk", 0.4f);
        }

        /// <summary>A simple menu box (camps, signs with options).</summary>
        public static void Choice(string title, string text, string[] options, Action[] actions, Sprite icon = null)
        {
            Talk(icon != null ? new[] { icon } : null, title, "", text, options, actions);
            if (icon != null) { var r = I._talkPortrait.rectTransform; r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(32, 32); r.anchoredPosition = Vector2.zero; }
        }

        void AnimateTalk()
        {
            float dt = Time.unscaledDeltaTime;
            _talkAnim += dt;
            // slide up and settle
            if (_talkOpenT < 1f)
            {
                _talkOpenT = Mathf.Min(1f, _talkOpenT + dt / 0.18f);
                float e = 1f - Mathf.Pow(1f - _talkOpenT, 3f);
                _talkBox.anchoredPosition = new Vector2(0, Mathf.Round(Mathf.Lerp(-24f, 4f, e)));
            }
            // the words, letter by letter (a key or click on an answer still works at once)
            if (_talkShown < _talkFull.Length)
            {
                _talkShown = Mathf.Min(_talkFull.Length, _talkShown + dt * TypeSpeed);
                _talkText.text = _talkFull.Substring(0, (int)_talkShown);
            }
            // the arrow nudges toward the answer and the bar breathes
            if (_talkArrow.gameObject.activeSelf)
            {
                _talkArrow.anchoredPosition = _talkArrowAt + new Vector2(Mathf.Round(Mathf.Sin(_talkAnim * 7f) * 1.2f), 0);
                _talkHiImg.color = new Color(1, 1, 1, 0.8f + 0.2f * Mathf.Sin(_talkAnim * 4f));
            }
            if (_talkFrames != null && _talkFrames.Length > 0)
            {
                var fr = _talkFrames[(int)(_talkAnim * 5) % _talkFrames.Length];
                _talkPortrait.color = Color.white;
                bool big = _talkFrames[0] != null && _talkFrames[0].rect.width >= 48;
                if (big) { UIRoot.ShowCharacter(_talkPortrait, fr, new Vector2(0, _talkZoom > 1 ? -24 : -27)); _talkPortrait.rectTransform.localScale = new Vector3(_talkZoom, _talkZoom, 1); }     // people at twice their size, feet in place
                Crown(big ? fr : null);
                if (!big) _talkPortrait.sprite = fr;                                            // a 32 px icon (camps, signs)
            }
        }

        /// <summary>The crest of the kingdom on the portrait of its knights (RealmGarb).</summary>
        void Crown(Sprite body)
        {
            if (body == null || _crestOf == null || !RealmGarb.Crest(body, _crestOf, out var crest, out var at, out var left)) { if (_talkCrest) _talkCrest.enabled = false; return; }
            if (_talkCrest == null) { _talkCrest = UIRoot.Img(_talkPortrait.rectTransform, null, false); _talkCrest.rectTransform.sizeDelta = new Vector2(32, 32); _talkCrest.rectTransform.pivot = new Vector2(0.5f, 18f / 32f); }
            var r = _talkCrest.rectTransform; r.anchorMin = r.anchorMax = new Vector2(body.pivot.x / body.rect.width, body.pivot.y / body.rect.height); r.anchoredPosition = at; r.localScale = new Vector3(left ? -1 : 1, 1, 1); _talkCrest.sprite = crest; _talkCrest.enabled = true;
        }

        // ================================================================ orders for the raised allies (V)
        int _summonSel;   // -1 = all

        public static void OpenSummons()
        {
            var ui = I;
            var allies = Summoning.Allies.ToList();
            if (allies.Count == 0)
            {
                Choice("Maldición del Invocador", $"No tienes invocaciones. Derrota a un enemigo y pulsa V junto a su cuerpo para alzarlo (máximo {Summoning.Max}).",
                    new[] { "Cerrar" }, new Action[] { CloseAll }, GameAssets.I && GameAssets.I.summonFx != null && GameAssets.I.summonFx.Length > 0 ? GameAssets.I.summonFx[0] : null);
                return;
            }
            ui._summonSel = Mathf.Clamp(ui._summonSel, -1, allies.Count - 1);
            string who = ui._summonSel < 0 ? "Todas" : allies[ui._summonSel].displayName;
            var lines = allies.Select((a, i) => $"{(i == ui._summonSel ? ">" : " ")} {a.displayName.Replace("ALIADO: ", "")} {a.health.hp}/{a.health.maxHP} · {Summoning.TaskName(a.allyTask)}");
            string text = string.Join("\n", lines);
            var opts = new List<string> { "Elegir: " + (ui._summonSel < 0 ? "todas" : who.Replace("ALIADO: ", "").ToLowerInvariant()), "Seguirme", "Atacar a los enemigos", "Guardar este lugar", "Liberar", "Cerrar" };
            var acts = new List<Action>
            {
                () => { ui._summonSel = ui._summonSel + 1 >= allies.Count ? -1 : ui._summonSel + 1; OpenSummons(); },
                () => Order(allies, Summoning.Follow), () => Order(allies, Summoning.Attack), () => Order(allies, Summoning.Guard),
                () => { foreach (var a in Targets(allies)) Summoning.Release(a); ui._summonSel = -1; CloseAll(); UIRoot.Toast("INVOCACIÓN LIBERADA"); },
                CloseAll,
            };
            Talk(null, $"Invocaciones {allies.Count}/{Summoning.Max}", "", text, opts.ToArray(), acts.ToArray());
        }

        static IEnumerable<EnemyController> Targets(List<EnemyController> allies) => I._summonSel < 0 ? allies : new[] { allies[I._summonSel] };

        static void Order(List<EnemyController> allies, string task)
        {
            foreach (var a in Targets(allies)) Summoning.SetTask(a, task);
            Sfx.Play("confirm");
            CloseAll();
            UIRoot.Toast("ÓRDEN: " + Summoning.TaskName(task).ToUpperInvariant(), 1.4f);
        }
    }
}
