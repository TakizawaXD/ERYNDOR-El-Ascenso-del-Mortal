using UnityEngine;

namespace WoodsGame
{
    /// <summary>The look of the world (v2.0): a last pass over the camera (WoodsGame/WorldLook) with the season's colours on
    /// the plants, a soft glow on what shines, a little contrast and vignette, and the tint of the running world event.
    /// Low graphics skip it; "Medias" leaves out the glow.</summary>
    [RequireComponent(typeof(Camera))]
    public class WorldLook : MonoBehaviour
    {
        public static bool On { get => PlayerPrefs.GetInt("gfx_look", 1) == 1; set => PlayerPrefs.SetInt("gfx_look", value ? 1 : 0); }
        Material _m; float _season; Vector4 _w = new Vector4(1, 0, 0, 0); Color _event = new Color(1, 1, 1, 0); float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (a, b) => Attach();
            Attach();
        }

        static void Attach()
        {
            foreach (var c in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (c.GetComponent<WorldLook>() == null) c.gameObject.AddComponent<WorldLook>();
        }

        void Awake()
        {
            var sh = Resources.Load<Shader>("WorldLook");
            if (sh == null || !sh.isSupported) { enabled = false; return; }
            _m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDestroy() { if (_m) Destroy(_m); }

        /// <summary>How green the land is: no seasons under a roof, underground or in Hell.</summary>
        static bool Outside()
        {
            var p = PlayerController.Current;
            return p != null && GameManager.State != null && LevelInfo.Current != null && Interior.Current == null && !WorldInfo.PlayerUnderground && !Beyond.Inside;
        }

        void Update()
        {
            if (_m == null) return;
            bool outside = Outside(); int s = (int)Seasons.Current; float k = Time.unscaledDeltaTime * (outside ? 0.35f : 3f);
            var to = new Vector4(s == 0 ? 1 : 0, s == 1 ? 1 : 0, s == 2 ? 1 : 0, s == 3 ? 1 : 0) * (outside ? 1 : 0);
            if (Time.timeSinceLevelLoad < 1f) _w = to; else _w = Vector4.MoveTowards(_w, to, k);
            var e = outside ? WorldEvents.Tint : new Color(1, 1, 1, 0);
            _event = Color.Lerp(_event, e, Time.unscaledDeltaTime * 0.8f);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_m == null || !On || GfxSettings.Lights == 0) { Graphics.Blit(src, dst); return; }
            _m.SetVector("_Season", _w); _m.SetColor("_Event", _event);
            bool glow = GfxSettings.Lights >= 2;
            _m.SetFloat("_Glow", glow ? 0.2f : 0f);
            if (!glow) { _m.SetTexture("_BloomTex", Texture2D.blackTexture); Graphics.Blit(src, dst, _m, 2); return; }
            int w = Mathf.Max(1, src.width / 4), h = Mathf.Max(1, src.height / 4);
            var a = RenderTexture.GetTemporary(w, h, 0, src.format); var b = RenderTexture.GetTemporary(w, h, 0, src.format);
            a.filterMode = b.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, a, _m, 0);
            for (int i = 0; i < 2; i++)
            {
                _m.SetVector("_Dir", new Vector4((1.3f + i) / w, 0)); Graphics.Blit(a, b, _m, 1);
                _m.SetVector("_Dir", new Vector4(0, (1.3f + i) / h)); Graphics.Blit(b, a, _m, 1);
            }
            _m.SetTexture("_BloomTex", a); Graphics.Blit(src, dst, _m, 2);
            RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b);
        }
    }
}
