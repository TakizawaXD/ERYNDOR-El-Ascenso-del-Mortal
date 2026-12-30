using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The loading screen (2026-12-07, a night road since 2026-12-28): your own hero walks through the wood towards the castle, and every
    /// lantern he passes is lit; the castle comes into view as the loading ends. The map loads in the background (LoadSceneAsync) and prepares
    /// itself a task at a time (WorldPrep), so the window keeps answering and the hero keeps walking. Art: Tools/CharAnim/carga.py.</summary>
    public class LoadingScreen : MonoBehaviour
    {
        static LoadingScreen _i;
        CanvasGroup _group; RectTransform _all, _fill, _castle, _tipBox; Text _title, _tip, _pct, _step; RawImage _far, _wood, _road, _hero; float _shown, _target, _value, _nextTip, _walk, _tipFade; int _tipIdx, _row, _rows = 1;
        class Lamp { public RectTransform at; public Image glow, light; public float x, on; } readonly List<Lamp> _lamps = new List<Lamp>(); class Fly { public RectTransform at; public Image im; public float x, y, seed; } readonly List<Fly> _flies = new List<Fly>();

        public static bool Visible => _i != null && _i._group.alpha > 0.01f;

        static readonly string[] Tips =
        {
            "Descansa en las hogueras: guardan tu partida y te devuelven la vida.",
            "Si caes, tu alma guarda lo que llevabas. Vuelve y véncela para recuperarlo.",
            "Atrae a los enemigos a las trampas de los castillos: a ellos también les hacen daño.",
            "Los guardias de los reinos defienden su puesto. Lleva a tus perseguidores hasta ellos.",
            "Cada nivel te da 5 puntos de atributo. Pulsa C para repartirlos.",
            "El veneno del pantano quita vida poco a poco. Las pociones y los antídotos lo curan.",
            "Rueda con ESPACIO entre los golpes de los jefes: mientras ruedas no te pueden herir.",
            "Las llaves y los trofeos se guardan en la pestaña CLAVE de la bolsa.",
            "De noche salen los caballeros caídos. No te alejes de las antorchas.",
            "Pulsa M para ver el mapa. Arrástralo con el ratón o el dedo y acércalo con la rueda.",
            "Cada clase tiene sus propios combos. Prueba a encadenar J y K.",
        };

        static LoadingScreen I
        {
            get
            {
                if (_i) return _i; var go = new GameObject("LoadingScreen"); DontDestroyOnLoad(go); _i = go.AddComponent<LoadingScreen>(); _i.Build(); return _i;
            }
        }

        // ------------------------------------------------------------ the picture
        static Texture2D Art(string path, bool repeat = false)
        {
            var b = Resources.Load<TextAsset>(path); if (!b) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = path }; t.LoadImage(b.bytes, true); t.wrapModeU = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.wrapModeV = TextureWrapMode.Clamp; return t;
        }
        RawImage Strip(Texture2D t, float foot, float w, float x = 0)
        {
            var r = new GameObject(t ? t.name : "x", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>(); r.transform.SetParent(_all, false); r.texture = t; r.raycastTarget = false; r.enabled = t; var q = r.rectTransform;
            q.anchorMin = q.anchorMax = new Vector2(0.5f, 0.5f); q.pivot = new Vector2(0.5f, 0); q.anchoredPosition = new Vector2(x, foot); q.sizeDelta = new Vector2(w, t ? t.height : 1); if (t) r.uvRect = new Rect(0, 0, w / t.width, 1); return r;
        }
        static Color32 C(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);
        const float Wide = 480f, Foot = -47f;                                // the whole picture; the ground the hero treads, from the middle of the screen

        void Build()
        {
            var root = UIRoot.CreateCanvas(transform, 900); _group = root.gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;
            var bg = UIRoot.Img(root, null, false); UIRoot.Stretch(bg.rectTransform); bg.color = C(0x0e, 0x0c, 0x26); _all = UIRoot.Rect(root, "Camino", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Wide, 280));
            Strip(Art("Elegir/cielo"), -126, 440); _far = Strip(Art("Carga/lejos", true), -46, Wide); _wood = Strip(Art("Carga/bosque", true), -40, Wide); var ct = Art("Carga/castillo"); var cs = Strip(ct, -32, ct ? ct.width : 1, 260); _castle = cs.rectTransform; _road = Strip(Art("Carga/camino", true), -90, Wide);
            var dark = UIRoot.Img(_all, null, false); dark.color = C(0x12, 0x10, 0x22); dark.rectTransform.sizeDelta = new Vector2(Wide, 60); dark.rectTransform.anchoredPosition = new Vector2(0, -119);

            var lt = Art("Carga/farol"); var gt = Art("Elegir/luz"); var gs = gt ? Sprite.Create(gt, new Rect(0, 0, gt.width, gt.height), new Vector2(0.5f, 0.5f), 16f) : null;
            for (int i = 0; i < 6; i++)
            {
                var post = Strip(lt, -42, lt ? lt.width : 1); var l = new Lamp { at = post.rectTransform, x = i * 96f - 240f }; l.glow = UIRoot.Img(post.transform, gs, false); l.glow.rectTransform.sizeDelta = new Vector2(84, 84); l.glow.rectTransform.anchorMin = l.glow.rectTransform.anchorMax = new Vector2(0.5f, 1); l.glow.rectTransform.anchoredPosition = new Vector2(0, -6);
                l.light = UIRoot.Img(post.transform, null, false); l.light.rectTransform.anchorMin = l.light.rectTransform.anchorMax = new Vector2(0.5f, 1); l.light.rectTransform.sizeDelta = new Vector2(5, 5); l.light.rectTransform.anchoredPosition = new Vector2(0.5f, -6.5f); _lamps.Add(l);
            }
            var ht = Art("Carga/andar"); _hero = Strip(ht, Foot, 48, -34); _hero.rectTransform.sizeDelta = new Vector2(48, 40); _rows = ht ? ht.height / 40 : 1;
            for (int i = 0; i < 22; i++) { var f = UIRoot.Img(_all, null, false); f.rectTransform.sizeDelta = Vector2.one * (i % 4 == 0 ? 2 : 1); _flies.Add(new Fly { at = f.rectTransform, im = f, x = Random.Range(-230f, 230f), y = Random.Range(-60f, 30f), seed = Random.value * 50f }); }

            _title = UIRoot.Label(root, "", new Vector2(0.5f, 0.5f), new Vector2(0, 64), TextAnchor.MiddleCenter, UIRoot.Gold); _step = UIRoot.Label(root, "", new Vector2(0.5f, 0.5f), new Vector2(0, 51), TextAnchor.MiddleCenter, new Color(0.8f, 0.78f, 0.9f));
            var frame = UIRoot.Rect(root, "Bar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10, -62), new Vector2(222, 6)); Bar(frame, C(0x1f, 0x1a, 0x1a), 0); Bar(frame, C(0x5a, 0x48, 0x30), 1); Bar(frame, C(0x1c, 0x16, 0x26), 2);
            var fill = UIRoot.Img(frame, null, false); fill.color = C(0xe8, 0xa8, 0x40); _fill = fill.rectTransform; _fill.anchorMin = _fill.anchorMax = _fill.pivot = new Vector2(0, 0.5f); _fill.anchoredPosition = new Vector2(1, 0); _fill.sizeDelta = new Vector2(0, 4); var shine = UIRoot.Img(_fill, null, false); shine.color = C(0xff, 0xe0, 0x90); var q = shine.rectTransform; q.anchorMin = new Vector2(0, 1); q.anchorMax = Vector2.one; q.pivot = new Vector2(0.5f, 1); q.offsetMin = new Vector2(0, -1); q.offsetMax = Vector2.zero;
            _pct = UIRoot.Label(root, "", new Vector2(0.5f, 0.5f), new Vector2(118, -62), TextAnchor.MiddleCenter, UIRoot.Gold); _tip = UIRoot.Label(root, "", new Vector2(0.5f, 0.5f), new Vector2(0, -78), TextAnchor.MiddleCenter, new Color(0.86f, 0.82f, 0.74f)); _tip.rectTransform.sizeDelta = new Vector2(300, 20); _tip.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        static void Bar(RectTransform f, Color c, int k) { var im = UIRoot.Img(f, null, false); im.color = c; UIRoot.Stretch(im.rectTransform); im.rectTransform.offsetMin = Vector2.one * (k - 1); im.rectTransform.offsetMax = -Vector2.one * (k - 1); }

        void Update()
        {
            if (_group.alpha <= 0f) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), now = Time.unscaledTime;       // after a long frame he goes on from where he was: no jump
            _value = Mathf.MoveTowards(_value, _target, dt * Mathf.Max(0.35f, (_target - _value) * 5f)); _fill.sizeDelta = new Vector2(Mathf.Round(220f * _value), 4); _pct.text = Mathf.RoundToInt(_value * 100f) + "%";
            _walk += dt * 34f; Slide(_far, 0.12f); Slide(_wood, 0.45f); Slide(_road, 1f); if (_hero.texture) _hero.uvRect = new Rect((int)(_walk / 4.2f) % 8 / 8f, 1f - (_row + 1f) / _rows, 1 / 8f, 1f / _rows);
            float near = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1f, _value)); _castle.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(290, 104, near)), -32);
            foreach (var l in _lamps)
            {
                float x = Mathf.Repeat(l.x - _walk + 288f, 576f) - 288f; if (x > 250f) l.on = 0; l.at.anchoredPosition = new Vector2(Mathf.Round(x), -42); if (x < -26f + _value * 40f) l.on = Mathf.MoveTowards(l.on, 1, dt * 3.5f);
                float k = l.on * (0.82f + 0.18f * Mathf.PerlinNoise(now * 5f, l.x)); l.light.color = Color.Lerp(C(0x3a, 0x34, 0x4a), C(0xff, 0xe2, 0x90), l.on); l.glow.color = new Color(1f, 0.66f, 0.28f, 0.5f * k);
            }
            foreach (var f in _flies) { float t = now * 0.5f + f.seed, x = Mathf.Repeat(f.x - _walk * 0.7f + 240f, 480f) - 240f; f.at.anchoredPosition = new Vector2(Mathf.Round(x + Mathf.Sin(t * 1.7f) * 9f), Mathf.Round(f.y + Mathf.Sin(t * 2.3f + 1) * 7f)); f.im.color = new Color(1f, 0.9f, 0.5f, Mathf.Clamp01(Mathf.Sin(t * 3f + f.seed)) * 0.8f); }
            _tipFade = Mathf.MoveTowards(_tipFade, now > _nextTip - 0.35f ? 0 : 1, dt * 3f); var c = _tip.color; c.a = _tipFade; _tip.color = c; if (now > _nextTip) NextTip();
            string s = UIRoot.Pretty(WorldPrep.Busy ? WorldPrep.Doing : _value < 0.8f ? "Preparando el camino" : "Ya casi estamos") + new string('.', (int)(now * 2.5f) % 4); if (_step.text != s) _step.text = s;
        }
        void Slide(RawImage r, float k) { if (!r.texture) return; var u = r.uvRect; u.x = Mathf.Floor(_walk * k) / r.texture.width % 1f; r.uvRect = u; }

        void NextTip() { _nextTip = Time.unscaledTime + 5.5f; _tipIdx = (_tipIdx + 1 + Random.Range(0, Tips.Length - 1)) % Tips.Length; _tip.text = UIRoot.Pretty(Tips[_tipIdx]); }

        /// <summary>The walker is the hero of this game, with the figure they chose.</summary>
        void Dress()
        {
            _row = 0; var names = Resources.Load<TextAsset>("Carga/orden"); if (!names || GameManager.State == null) return; var l = names.text.Split('\n'); int k = System.Array.FindIndex(l, n => n.Trim() == GameManager.State.Look); if (k < 0) k = System.Array.FindIndex(l, n => n.Trim() == GameManager.State.classId); _row = Mathf.Max(0, k);
        }

        public static void Show(string title)
        {
            var i = I; i._title.text = UIRoot.Pretty(string.IsNullOrEmpty(title) ? "CARGANDO" : title); i._value = i._target = 0f; i._group.alpha = 1f; i._group.blocksRaycasts = true; i._shown = Time.unscaledTime; foreach (var l in i._lamps) l.on = 0; i.Dress(); i.NextTip(); i._tipFade = 0; i.Update();
        }

        public static void Progress(float p) { if (_i) _i._target = Mathf.Max(_i._target, Mathf.Clamp01(p)); }

        public static IEnumerator Hide(float seconds = 0.3f)
        {
            if (!_i) yield break; _i._target = 1f;
            while (_i._value < 0.99f || Time.unscaledTime - _i._shown < 0.6f) { yield return null; }         // the bar reaches the end
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { _i._group.alpha = 1f - t / seconds; yield return null; }
            _i._group.alpha = 0f; _i._group.blocksRaycasts = false;
        }

        /// <summary>Loads a scene in the background behind the screen; the window keeps answering all the time.</summary>
        public static IEnumerator Load(string scene, string title)
        {
            Show(title); yield return null; yield return null;           // the screen is drawn before the work starts
            var clock = System.Diagnostics.Stopwatch.StartNew(); var prio = Application.backgroundLoadingPriority; Application.backgroundLoadingPriority = ThreadPriority.Normal;
            var op = SceneManager.LoadSceneAsync(scene); if (op == null) { Application.backgroundLoadingPriority = prio; yield break; } op.allowSceneActivation = false;
            while (op.progress < 0.9f) { Progress(op.progress / 0.9f * 0.7f); yield return null; }
            Progress(0.74f); yield return null; Debug.Log($"[Carga] {scene} leído: {clock.ElapsedMilliseconds} ms"); float scale = Time.timeScale; clock.Restart(); op.allowSceneActivation = true;
            while (!op.isDone) yield return null; Debug.Log($"[Carga] {scene} montado: {clock.ElapsedMilliseconds} ms"); Application.backgroundLoadingPriority = prio;
            yield return null; Time.timeScale = 0;                           // nobody moves while the land is being finished
            while (WorldPrep.Busy) { Progress(0.76f + 0.2f * WorldPrep.Progress); yield return null; }
            Time.timeScale = scale > 0 ? scale : 1; for (int k = 0; k < 4; k++) { Progress(0.96f + k * 0.01f); yield return null; }
            Debug.Log($"[Carga] {scene} terminado: {clock.ElapsedMilliseconds} ms");
        }
    }
}
