using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Opciones > Gráficos (v1.1.0), from the title screen and from the pause menu. The PC and the phone see
    /// different lists: the PC has the frame cap and every effect; the phone has the drawing resolution, 30/60 fps and the
    /// touch buttons (size, opacity, left-handed). Left/right (or Enter) changes the highlighted row; a line at the bottom
    /// says what it does. The first row is the quality tier: Automática picks it from the device again.</summary>
    public class GraphicsPanel : MonoBehaviour
    {
        public static bool IsOpen => _open != null && _open.gameObject.activeInHierarchy;
        static GraphicsPanel _open;

        MenuList _menu;
        Text _title, _hint;
        GameObject _prevOverlay;
        Action _onClose;
        float _openedAt;
        readonly List<Row> _rows = new List<Row>();

        class Row { public string name, hint; public Func<string> value; public Action<int> change; }

        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Gold = new Color32(0xff, 0xc8, 0x5a, 0xff), Cream = new Color32(0xf4, 0xed, 0xea, 0xff);

        /// <summary>Opens the panel over the given canvas root.</summary>
        public static void Show(RectTransform root, Action onClose = null)
        {
            if (IsOpen) return;
            var dim = UIRoot.Rect(root, "Graphics", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.07f, 0.92f);
            var p = dim.gameObject.AddComponent<GraphicsPanel>();
            p._onClose = onClose;
            p.Build(dim);
        }

        void Build(RectTransform dim)
        {
            _open = this;
            _openedAt = Time.unscaledTime;
            DefineRows();
            const float W = 262, H = 172;
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            UIRoot.Backing(box, new Vector2(W, H));
            var bg = UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true); bg.rectTransform.sizeDelta = new Vector2(W, H);
            _title = UIRoot.Label(box, GfxSettings.Mobile ? "GRÁFICOS · CELULAR" : "GRÁFICOS · PC", new Vector2(0.5f, 1), new Vector2(0, -6), TextAnchor.UpperCenter, Gold);
            var rule = UIRoot.Img(box, null, false); rule.color = new Color(1f, 0.78f, 0.35f, 0.35f);
            var rr = rule.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1); rr.anchoredPosition = new Vector2(0, -17); rr.sizeDelta = new Vector2(W - 24, 1);

            var labels = new string[_rows.Count + 1];
            var acts = new Action[_rows.Count + 1];
            for (int i = 0; i < _rows.Count; i++) { int k = i; acts[i] = () => Change(k, +1); }
            acts[_rows.Count] = Close;
            Labels(labels);
            float rowH = _rows.Count > 12 ? 9.5f : 10f;
            _menu = MenuList.Create(box, labels, acts, Vector2.zero, Soft, Gold, rowH, W - 30);
            var mr = (RectTransform)_menu.transform;
            mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 1); mr.pivot = new Vector2(0.5f, 1); mr.anchoredPosition = new Vector2(0, -21);
            _menu.Changed = i => _hint.text = UIRoot.Pretty(i < _rows.Count ? _rows[i].hint : "Volver a las opciones.");
            _hint = UIRoot.Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 6), TextAnchor.LowerCenter, Cream);
            _hint.rectTransform.sizeDelta = new Vector2(W - 20, 10); _hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            _menu.Select(0);
            _prevOverlay = MenuList.Overlay;
            MenuList.Overlay = gameObject;
            Sfx.Play("menu_open", 0.6f);
        }

        void Labels(string[] into)
        {
            for (int i = 0; i < _rows.Count; i++) into[i] = $"{_rows[i].name}   < {_rows[i].value()} >";
            into[_rows.Count] = "Volver";
        }

        void Refresh()
        {
            var l = new string[_rows.Count + 1];
            Labels(l);
            _menu.SetLabels(l);
        }

        void Change(int row, int d)
        {
            if (row < 0 || row >= _rows.Count) return;
            _rows[row].change(d);
            Sfx.Play("select", 0.7f);
            Refresh();
        }

        void Update()
        {
            if (Time.unscaledTime - _openedAt < 0.2f) return;
            if (GameInput.Pause) { Close(); return; }
            if (GameInput.Left) Change(_menu.Index, -1);
            else if (GameInput.Right) Change(_menu.Index, +1);
        }

        void Close()
        {
            if (MenuList.Overlay == gameObject) MenuList.Overlay = _prevOverlay;
            if (_open == this) _open = null;
            Sfx.Play("menu_close", 0.6f);
            _onClose?.Invoke();
            Destroy(gameObject);
        }

        // ------------------------------------------------------------ the rows
        static int Wrap(int v, int d, int n) => ((v + d) % n + n) % n;

        void Add(string name, string hint, Func<string> value, Action<int> change) => _rows.Add(new Row { name = name, hint = hint, value = value, change = change });

        void DefineRows()
        {
            // quality tier: Baja, Media, Alta, Ultra, then "Automática" (re-detect) — phones stop at Alta
            int tiers = GfxSettings.Mobile ? 3 : 4;
            Add("Calidad", "Ajusta todo de una vez. Automática elige según tu dispositivo.",
                () => GfxSettings.PresetLabel,
                d =>
                {
                    int cur = GfxSettings.Preset < 0 ? tiers : GfxSettings.Preset;    // custom sits after the last tier
                    int next = Wrap(cur, d, tiers + 1);
                    if (next == tiers) { GfxSettings.ApplyTier(GfxSettings.DetectTier()); UIRoot.Toast("CALIDAD AUTOMÁTICA: " + GfxSettings.PresetLabel.ToUpperInvariant(), 1.6f); }
                    else GfxSettings.ApplyTier(next);
                });
            if (GfxSettings.Mobile)
            {
                Add("Resolución", "Menos píxeles: el celular se calienta menos y va más fluido.",
                    () => GfxSettings.RenderScale + "%", d => GfxSettings.RenderScale = Mathf.Clamp(GfxSettings.RenderScale + d * 10, 50, 100));
                Add("FPS", "30 ahorra batería; 60 se ve más suave.", () => FramePacing.Label, d => FramePacing.Step(d));
            }
            else
            {
                Add("FPS máx", "El límite de imágenes por segundo.", () => FramePacing.Label, d => FramePacing.Step(d));
                Add("Ratón", "Con Sí, el héroe mira, golpea y dispara hacia el puntero.", () => MouseAim.Enabled ? "Sí" : "No", d => MouseAim.Enabled = !MouseAim.Enabled);
            }
            Add("Luces", "Brillo de antorchas, hogueras y magia.", () => GfxSettings.LevelNames[GfxSettings.Lights], d => GfxSettings.Lights = Wrap(GfxSettings.Lights, d, 4));
            Add("Partículas", "Polvo, luciérnagas, ceniza y nieve del ambiente.", () => GfxSettings.LevelNames[GfxSettings.Particles], d => GfxSettings.Particles = Wrap(GfxSettings.Particles, d, 4));
            Add("Clima", "Cantidad de lluvia, nieve y hojas al viento.", () => GfxSettings.LevelNames[GfxSettings.Weather], d => GfxSettings.Weather = Wrap(GfxSettings.Weather, d, 4));
            Add("Vegetación", "Plantas y árboles en las tierras del sur (al cargar zonas nuevas).", () => GfxSettings.LevelNames[GfxSettings.Vegetation], d => GfxSettings.Vegetation = Wrap(GfxSettings.Vegetation, d, 4));
            if (!GfxSettings.Mobile)
            {
                Add("Brillo y color", "Estaciones, resplandor y contraste del mundo.", () => WorldLook.On ? "Sí" : "No", d => WorldLook.On = !WorldLook.On);
                Add("Niebla", "Bancos de niebla de cada región.", () => GfxSettings.Fog ? "Sí" : "No", d => GfxSettings.Fog = !GfxSettings.Fog);
                Add("Sangre", "Salpicaduras al golpear.", () => GfxSettings.Blood ? "Sí" : "No", d => GfxSettings.Blood = !GfxSettings.Blood);
                Add("Temblor", "Sacudida de la cámara con los golpes fuertes.", () => new[] { "No", "Suave", "Normal" }[GfxSettings.Shake], d => GfxSettings.Shake = Wrap(GfxSettings.Shake, d, 3));
            }
            else
            {
                Add("Puntería", "Con Sí, golpes, flechas y hechizos van al enemigo hacia el que vas.", () => MouseAim.Assist ? "Sí" : "No", d => MouseAim.Assist = !MouseAim.Assist);
                Add("Vibración", "Un toque corto al pulsar los botones de combate.", () => TouchControls.Buzz ? "Sí" : "No", d => TouchControls.Buzz = !TouchControls.Buzz);
                Add("Botones", "Tamaño de los botones táctiles.", () => GfxSettings.TouchSize + "%", d => { GfxSettings.TouchSize = Mathf.Clamp(GfxSettings.TouchSize + d * 10, 70, 140); TouchControls.Relayout(); });
                Add("Opacidad", "Qué tan visibles son los botones.", () => GfxSettings.TouchAlpha + "%", d => { GfxSettings.TouchAlpha = Mathf.Clamp(GfxSettings.TouchAlpha + d * 10, 30, 100); TouchControls.Relayout(); });
                Add("Mano", "Zurdo: joystick a la derecha, acciones a la izquierda.", () => GfxSettings.LeftHanded ? "Zurdo" : "Diestro", d => { GfxSettings.LeftHanded = !GfxSettings.LeftHanded; TouchControls.Relayout(); });
            }
            Add("Auto-ajuste", "Si el juego va lento, baja la calidad solo para no trabarse.", () => GfxSettings.Adaptive ? "Sí" : "No", d => GfxSettings.Adaptive = !GfxSettings.Adaptive);
        }
    }
}
