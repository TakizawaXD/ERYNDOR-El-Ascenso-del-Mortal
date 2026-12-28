using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The goals live in a tray at the right edge (2026-12-26): T, or a click / tap on its tab, slides it out of the way and
    /// back. It remembers how you left it. Shut, only the tab stays, with how many goals are open; it lights up when one advances.</summary>
    public partial class Hud
    {
        const string TrayPref = "hud_tray";
        RectTransform _trayBody, _trayTab; Text _tabText; Image _tabArt; float _slide = 1f, _glow; string _trayWas = ""; static bool _tabSeen; static RectTransform _tab;
        static int _open = -1;
        public static bool TrayOpen { get { if (_open < 0) _open = PlayerPrefs.GetInt(TrayPref, 1); return _open == 1; } set { _open = value ? 1 : 0; PlayerPrefs.SetInt(TrayPref, _open); } }

        /// <summary>The pointer is on the tab: that click is not a blow of the sword.</summary>
        public static bool OverTray => _tabSeen && _tab && _tab.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(_tab, Input.mousePosition, _tab.GetComponentInParent<Canvas>().rootCanvas.worldCamera);

        void BuildTray()
        {
            _trayTab = UIRoot.Rect(_goals, "TrayTab", new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(70, 14)); _tab = _trayTab;
            _tabArt = UIRoot.Img(_trayTab, TalkArt.Note(), true); UIRoot.Stretch(_tabArt.rectTransform);
            _tabText = UIRoot.Label(_trayTab, "", new Vector2(0.5f, 0.5f), new Vector2(0, 1), TextAnchor.MiddleCenter, Gold);
            _trayBody = UIRoot.Rect(_goals, "TrayBody", new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -13), new Vector2(160, 20));
            UIRoot.Stretch(UIRoot.Img(_trayBody, TalkArt.Note(), true).rectTransform); _slide = TrayOpen ? 1f : 0f;
        }

        void LayTray(List<(string text, Color col)> lines)
        {
            _tabSeen = true; bool free = !GameManager.InputBlocked && !GameManager.Paused;
            if (free && (GameInput.Tray || Input.GetMouseButtonDown(0) && OverTray)) { TrayOpen = !TrayOpen; Sfx.Play("select", 0.5f); }
            // what counts as news: everything but the first line, which carries the distance
            string now = ""; for (int i = 1; i < lines.Count; i++) now += lines[i].text + "|"; if (now != _trayWas) { if (_trayWas != "" && !TrayOpen) _glow = 1f; _trayWas = now; }
            float dt = Time.unscaledDeltaTime; _glow = Mathf.Max(0, _glow - dt / 2.5f); _slide = Mathf.MoveTowards(_slide, TrayOpen ? 1f : 0f, dt / 0.2f);
            _tabText.text = TrayOpen ? "T · Ocultar" : Taken() is int n && n > 0 ? $"T · Misiones {n}" : "T · Avisos"; _tabText.color = Color.Lerp(Gold, Color.white, _glow * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f)));
            _trayTab.sizeDelta = new Vector2(Mathf.Ceil(_tabText.preferredWidth) + 14, 14); _trayTab.localScale = Vector3.one * (1f + 0.12f * _glow);
            _trayBody.gameObject.SetActive(_slide > 0f); if (_slide <= 0f) return;
            float w = 60; for (int i = 0; i < lines.Count && i < GoalRows; i++) w = Mathf.Max(w, _goalText[i].preferredWidth + 25); w = Mathf.Min(w, 304f);
            float e = 1f - Mathf.Pow(1f - _slide, 3f); _trayBody.sizeDelta = new Vector2(Mathf.Ceil(w), Mathf.Min(lines.Count, GoalRows) * 12 + 9); _trayBody.anchoredPosition = new Vector2(Mathf.Round((1f - e) * (w + 8f)), -13);
        }
        /// <summary>Missions the hero has taken and not finished.</summary>
        static int Taken() { int n = 0; foreach (var q in Quests.Visible(GameManager.State)) if (!q.Rewarded(GameManager.State)) n++; return n; }
    }
}
