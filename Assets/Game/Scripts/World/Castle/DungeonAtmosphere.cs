using UnityEngine;

namespace WoodsGame
{
    /// <summary>What a castle feels like from inside (2026-12-05). The music and the bed of sound are MusicDirector's and
    /// AmbienceDirector's ("castle", "amb_dungeon"); this adds the rest while the hero walks a castle (regions C..L):
    /// a black vignette that breathes slowly around the screen, and sounds that come from somewhere down the corridors -
    /// water dripping, chains, a door creaking, a moan, whispers, the stone groaning (with a tremor and dust).
    /// Costs nothing outside the castles.</summary>
    public class DungeonAtmosphere : MonoBehaviour
    {
        static DungeonAtmosphere _i;
        Camera _cam;
        SpriteRenderer _vig;
        float _alpha, _next, _nextSound;
        bool _inside, _boss;

        /// <summary>True while the hero is inside one of the ten castles.</summary>
        public static bool Inside => _i != null && _i._inside;

        public static bool IsCastleRegion(char r) => r >= 'C' && r <= 'L';

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_i) return;
            var go = new GameObject("DungeonAtmosphere");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<DungeonAtmosphere>();
        }

        void Update()
        {
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 0.5f;
                var p = PlayerController.Current; var wi = WorldInfo.Current;
                bool was = _inside;
                _inside = p != null && wi != null && Interior.Current == null && IsCastleRegion(wi.RegionAt(p.transform.position));
                _boss = _inside && BossArena.Fighting == null && AnyBossNear(p.transform.position);
                if (_inside && !was) _nextSound = Time.time + Random.Range(2f, 5f);
                if (_inside) CastleDecor.DressNear(p.transform.position);          // 2026-12-06: torches, candles, cobwebs, bones
            }
            float want = _inside ? (_boss ? 0.8f : 0.55f) : 0f;          // 2026-12-06: lighter, the rooms are lit now
            _alpha = Mathf.MoveTowards(_alpha, want, Time.unscaledDeltaTime * 0.6f);
            Vignette();
            if (_inside && !GameManager.Paused && Time.time >= _nextSound) Sound();
        }

        static bool AnyBossNear(Vector2 at)
        {
            foreach (var e in EnemyController.Active)
                if (e != null && e.isBoss && ((Vector2)e.transform.position - at).sqrMagnitude < 18f * 18f) return true;
            return false;
        }

        // ------------------------------------------------------------ the vignette
        void Vignette()
        {
            if (_alpha <= 0.001f) { if (_vig) _vig.enabled = false; return; }
            if (_cam == null || _vig == null || _vig.transform.parent != _cam.transform)
            {
                _cam = Camera.main;
                if (_cam == null) return;
                if (_vig) Destroy(_vig.gameObject);
                var go = new GameObject("DungeonVignette");
                go.transform.SetParent(_cam.transform, false);
                go.transform.localPosition = new Vector3(0, 0, 9f);
                _vig = go.AddComponent<SpriteRenderer>();
                _vig.sprite = VignetteSprite();
                _vig.sortingOrder = DayNightLighting.OverlayOrder + 2;          // over the darkness and the torchlight, under the UI
            }
            _vig.enabled = true;
            float h = _cam.orthographicSize * 2f;
            _vig.transform.localScale = new Vector3(h * _cam.aspect * 1.04f, h * 1.04f, 1f);
            float breathe = 1f + 0.06f * Mathf.Sin(Time.time * 0.7f);         // the dark leans in and out
            var c = _boss ? new Color(0.16f, 0f, 0.02f) : Color.black;          // near the lord of the castle it turns to blood
            c.a = _alpha * breathe;
            _vig.color = c;
        }

        static Sprite _sprite;
        static Sprite VignetteSprite()
        {
            if (_sprite) return _sprite;
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 1.1f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            t.SetPixels32(px); t.Apply();
            return _sprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);   // 1 x 1 unit, scaled to the screen
        }

        // ------------------------------------------------------------ sounds from down the corridors
        static readonly (string name, float weight, float vol)[] Sounds =
        {
            ("dng_drip", 0.32f, 0.5f), ("dng_chain", 0.16f, 0.45f), ("dng_creak", 0.13f, 0.45f),
            ("dng_moan", 0.14f, 0.4f), ("dng_whisper", 0.13f, 0.35f), ("dng_rumble", 0.12f, 0.6f),
        };

        void Sound()
        {
            _nextSound = Time.time + Random.Range(5f, 12f);
            var p = PlayerController.Current;
            if (p == null) return;
            float pick = Random.value, acc = 0f;
            var s = Sounds[0];
            foreach (var o in Sounds) { acc += o.weight; if (pick <= acc) { s = o; break; } }
            if (!Sfx.Has(s.name)) return;
            Vector2 at = (Vector2)p.transform.position + Random.insideUnitCircle.normalized * Random.Range(4f, 9f);
            Sfx.PlayAt(s.name, at, s.vol);
            if (s.name == "dng_rumble")                                        // the old stones settle
            {
                CameraFollow.Shake(0.5f, 0.04f);
                for (int k = 0; k < 3; k++) Fx.Spawn(FxKind.Dust, (Vector2)p.transform.position + Random.insideUnitCircle * 4f + Vector2.up * 2f);
            }
        }
    }
}
