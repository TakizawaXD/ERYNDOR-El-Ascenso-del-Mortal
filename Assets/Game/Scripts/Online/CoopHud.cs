using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Your companions on screen: the name over each one, and a short list (life, level, how far and which way).
    /// Clicking or touching a name (or the key 0, for the first) takes you to that friend.</summary>
    public class CoopHud : MonoBehaviour
    {
        class Row { public RectTransform rt; public Text text; public Image fill; public LiveCoop.Mate m; }
        class Tag { public Text text; public RectTransform rt; }
        const int Max = Coop.MaxPlayers - 1; const float W = 92f;
        static readonly Color Good = new Color32(0x8b, 0xe0, 0x8f, 0xff), Low = new Color32(0xff, 0x8a, 0x97, 0xff), Cream = new Color32(0xf4, 0xed, 0xea, 0xff);
        RectTransform _root, _list; readonly List<Row> _rows = new List<Row>(); readonly List<Tag> _tags = new List<Tag>(); float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { var go = new GameObject("CoopHud"); DontDestroyOnLoad(go); go.AddComponent<CoopHud>(); }

        void Build()
        {
            _root = UIRoot.CreateCanvas(transform, 90);
            _list = UIRoot.Rect(_root, "Companeros", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 22), new Vector2(W, 10)); _list.pivot = new Vector2(0, 1);
            for (int i = 0; i < Max; i++)
            {
                var r = new Row(); r.rt = UIRoot.Rect(_list, "Fila" + i, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -i * 14f), new Vector2(W, 13)); r.rt.pivot = new Vector2(0, 1);
                var bg = r.rt.gameObject.AddComponent<Image>(); bg.color = new Color(0.04f, 0.03f, 0.1f, 0.55f);
                r.text = UIRoot.Label(r.rt, "", new Vector2(0, 1), new Vector2(3, 0), TextAnchor.UpperLeft, Cream); r.text.rectTransform.sizeDelta = new Vector2(W + 40, 11); r.text.raycastTarget = false;
                r.fill = UIRoot.Img(r.rt, null, false); r.fill.raycastTarget = false; var f = r.fill.rectTransform; f.anchorMin = f.anchorMax = f.pivot = Vector2.zero; f.anchoredPosition = Vector2.zero; f.sizeDelta = new Vector2(W, 1);
                var tr = r.rt.gameObject.AddComponent<EventTrigger>(); var c = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick }; var row = r;
                c.callback.AddListener(_ => Go(row.m)); tr.triggers.Add(c); _rows.Add(r);
                var t = new Tag { text = UIRoot.Label(_root, "", new Vector2(0, 0), Vector2.zero, TextAnchor.LowerCenter, Good) }; t.rt = t.text.rectTransform; t.rt.pivot = new Vector2(0.5f, 0); t.rt.sizeDelta = new Vector2(120, 11); t.text.raycastTarget = false; _tags.Add(t);
            }
        }

        static void Go(LiveCoop.Mate m) { if (m == null || GameManager.InputBlocked) return; Sfx.Play("confirm", 0.6f); LiveCoop.I.TravelTo(m); }

        void LateUpdate()
        {
            var p = PlayerController.Current; bool on = LiveCoop.Live && LiveCoop.I.MateCount > 0 && p != null && !WorldUI.PanelOpen && !GameManager.Paused && !GameManager.Ended && !GameManager.Transitioning;
            if (_root == null) { if (!on) return; Build(); }
            if (_root.gameObject.activeSelf != on) { _root.gameObject.SetActive(on); _next = 0f; }
            if (!on) return;
            var cam = Camera.main; int i = 0;
            foreach (var m in LiveCoop.I.Mates)
            {
                if (i >= Max) break; var t = _tags[i++]; bool see = cam && m.body && m.body.isActiveAndEnabled;
                t.text.enabled = see; if (!see) continue;
                Vector3 v = cam.WorldToViewportPoint(m.body.transform.position + Vector3.up * 1.35f * m.body.Scale); var size = _root.rect.size; t.rt.anchoredPosition = new Vector2(Mathf.Round(v.x * size.x), Mathf.Round(v.y * size.y));
                if (t.text.text != m.name) t.text.text = m.name;
            }
            for (int k = i; k < Max; k++) _tags[k].text.enabled = false;
            if (Input.GetKeyDown(KeyCode.Alpha0) && !GameManager.InputBlocked) foreach (var m in LiveCoop.I.Mates) { Go(m); break; }
            if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.3f; i = 0;
            foreach (var m in LiveCoop.I.Mates)
            {
                if (i >= Max) break; var r = _rows[i++]; r.m = m; r.rt.gameObject.SetActive(true); Vector2 d = m.at - (Vector2)p.transform.position;
                string nm = m.name.Length > 10 ? m.name.Substring(0, 9) + "…" : m.name.Length == 0 ? "…" : m.name;
                r.text.text = !m.play ? nm + " · menú" : d.magnitude < 12f ? $"{nm} · Nv {m.level}" : $"{nm} · {Mathf.RoundToInt(d.magnitude)} m {Way(d)}";
                float f = m.play ? Mathf.Clamp01(m.hp / (float)m.maxHp) : 0f; r.fill.color = f < 0.35f ? Low : Good; r.fill.rectTransform.sizeDelta = new Vector2(Mathf.Round(W * f), 1);
            }
            for (int k = i; k < Max; k++) { _rows[k].m = null; _rows[k].rt.gameObject.SetActive(false); }
        }

        static readonly string[] Ways = { "E", "NE", "N", "NO", "O", "SO", "S", "SE" };
        public static string Way(Vector2 d) => Ways[Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360f) / 45f) % 8];
    }
}
