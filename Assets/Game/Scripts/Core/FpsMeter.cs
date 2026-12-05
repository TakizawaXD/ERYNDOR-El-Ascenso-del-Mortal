using UnityEngine;

namespace WoodsGame
{
    /// <summary>F3 shows the frame rate (2026-12-05): frames per second, the average and the worst frame of the last second
    /// in milliseconds, how many enemies are awake and how many garbage collections happened - enough to see where a map
    /// drops below 60. Hidden by default; it costs nothing while hidden.</summary>
    public class FpsMeter : MonoBehaviour
    {
        static FpsMeter _i;
        bool _show;
        int _frames, _gc0;
        float _t, _sum, _worst, _fps, _avg, _worstShown;
        int _gcShown;
        string _text = "";
        GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_i) return;
            var go = new GameObject("FpsMeter");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<FpsMeter>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3)) { _show = !_show; _gc0 = System.GC.CollectionCount(0); }
            if (!_show) return;
            float dt = Time.unscaledDeltaTime;
            _frames++; _sum += dt; _worst = Mathf.Max(_worst, dt); _t += dt;
            if (_t < 1f) return;
            _fps = _frames / _t; _avg = _sum / _frames * 1000f; _worstShown = _worst * 1000f;
            int gc = System.GC.CollectionCount(0); _gcShown = gc - _gc0; _gc0 = gc;
            _text = $"{_fps:0} / {FramePacing.Label} FPS   media {_avg:0.0} ms   peor {_worstShown:0.0} ms   enemigos activos {EnemyController.Active.Count}   GC {_gcShown}/s";
            _frames = 0; _sum = 0; _worst = 0; _t = 0;
        }

        void OnGUI()
        {
            if (!_show) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
            var r = new Rect(8, 8, 720, 24);
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); float goal = FramePacing.Target > 0 ? FramePacing.Target : 120f;
            GUI.color = _fps >= goal * 0.96f ? Color.green : _fps >= goal * 0.75f ? Color.yellow : Color.red;
            GUI.Label(new Rect(14, 10, 714, 22), _text, _style);
            GUI.color = Color.white;
        }
    }
}
