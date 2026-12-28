using UnityEngine;

namespace WoodsGame
{
    /// <summary>Drawings of El Invocador that no animator state has (kneeling with his ribs open, dissolving into smoke, raging):
    /// (the giants of BossBrain.Giants use it too, with their own set)
    /// they replace the animator's picture while they last. Sheets: Resources/SummonerFx/pose_*, drawn looking right.</summary>
    public class SummonerPose : MonoBehaviour
    {
        public string set = "SummonerFx/pose_"; Sprite[] _f; float _fps, _t0; bool _loop; SpriteRenderer _sr; EnemyController _e;
        public string Current { get; private set; } = "";

        void Awake() { _e = GetComponent<EnemyController>(); var t = transform.Find("Sprite"); _sr = t ? t.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>(); }

        public void Play(string pose, float fps, bool loop = false)
        {
            var f = PackFx.Frames(set + pose); if (f.Length == 0) return;
            _f = f; _fps = fps; _loop = loop; _t0 = Time.time; Current = pose;
        }

        public void Stop() { _f = null; Current = ""; if (_sr) _sr.flipX = false; }

        void LateUpdate()
        {
            if (_f == null || _sr == null) return;
            if (_e.health.IsDead) { Stop(); return; }
            int i = Mathf.FloorToInt((Time.time - _t0) * _fps);
            if (_loop) i %= _f.Length; else if (i >= _f.Length) { Stop(); return; }
            _sr.sprite = _f[i]; _sr.flipX = _e.facing.x < 0f;
        }
    }
}
