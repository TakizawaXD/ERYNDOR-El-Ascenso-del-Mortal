using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A room of a castle that becomes a trap (2026-12-05): walk in and the portcullises drop behind you, the
    /// enemies come in waves out of the doors and the walls, and only when the last one falls do the bars rise again (and
    /// the room's chest appears). The boss hall is one too: it shuts while its lord lives. Cleared once, it stays cleared.</summary>
    public class AmbushRoom : MonoBehaviour
    {
        public string id;
        public Rect area;                                  // world units
        public string waves = "";                          // "Skeleton,Bat,Bat;Orc,Skeleton" - one wave per ';'
        public bool boss;
        public List<AmbushBars> bars = new List<AmbushBars>();
        public GameObject reward;                          // shown when the room is cleared

        enum State { Idle, Fighting, Done }
        State _state;
        readonly List<EnemyController> _alive = new List<EnemyController>();
        string[] _waves;
        int _wave;
        float _nextCheck;

        string Flag => "amb_" + id;

        /// <summary>Every ambush room of the map (CastleDecor dresses them).</summary>
        public static readonly List<AmbushRoom> All = new List<AmbushRoom>();
        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        void Start()
        {
            _waves = string.IsNullOrEmpty(waves) ? new string[0] : waves.Split(';');
            if (GameManager.State.Has(Flag)) { _state = State.Done; if (reward) reward.SetActive(true); }
            else if (reward) reward.SetActive(false);
            PerfCuller.Register(this);
        }

        void Update()
        {
            if (_state == State.Done || Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.15f;
            var p = PlayerController.Current;
            if (p == null) return;
            if (_state == State.Idle)
            {
                var inner = new Rect(area.x + 1.2f, area.y + 1.2f, area.width - 2.4f, area.height - 2.4f);
                if (!inner.Contains(p.transform.position)) return;
                if (boss)
                {
                    _alive.Clear();
                    foreach (var e in EnemyController.Active)
                        if (e != null && e.isBoss && !e.health.IsDead && area.Contains(e.transform.position)) _alive.Add(e);
                    if (_alive.Count == 0) return;                   // the lord is already dead: the hall stays open
                }
                Begin();
                return;
            }
            // fighting
            _alive.RemoveAll(e => e == null || e.health == null || e.health.IsDead);
            if (p.health != null && p.health.IsDead) return;
            if (_alive.Count > 0) return;
            if (!boss && _wave < _waves.Length) { StartCoroutine(SpawnWave(_waves[_wave++])); _nextCheck = Time.time + 1.6f; return; }
            Finish();
        }

        void Begin()
        {
            _state = State.Fighting;
            foreach (var b in bars) if (b) b.Close();
            CameraFollow.Shake(0.25f, 0.08f);
            Sfx.Play("gate");
            if (!boss)
            {
                UIRoot.TitleCard("¡EMBOSCADA!", "LAS PUERTAS SE HAN CERRADO");
                StartCoroutine(SpawnWave(_waves.Length > 0 ? _waves[_wave++] : ""));
                _nextCheck = Time.time + 1.6f;
            }
        }

        IEnumerator SpawnWave(string wave)
        {
            if (string.IsNullOrEmpty(wave)) yield break;
            var types = wave.Split(',');
            if (_wave > 1) UIRoot.Toast("¡OTRA OLEADA!");
            Sfx.Play("summon", 0.7f);
            for (int i = 0; i < types.Length; i++)
            {
                var at = EdgePoint(i);
                var e = Castle.SpawnEnemy(types[i], at);
                if (e != null) _alive.Add(e);
                yield return new WaitForSeconds(0.25f);
            }
        }

        /// <summary>Spawn points along the room's walls (they come out of the doors and the stone).</summary>
        Vector2 EdgePoint(int i)
        {
            if (bars.Count > 0 && i % 2 == 0)
            {
                var b = bars[(i / 2) % bars.Count];
                if (b)
                {
                    Vector2 c = area.center, d = ((Vector2)b.transform.position - c);
                    return (Vector2)b.transform.position - d.normalized * 1.6f;       // just inside the door
                }
            }
            float t = (i * 0.37f + 0.13f) % 1f;
            switch (i % 4)
            {
                case 0: return new Vector2(Mathf.Lerp(area.xMin + 1, area.xMax - 1, t), area.yMax - 1.2f);
                case 1: return new Vector2(area.xMax - 1.2f, Mathf.Lerp(area.yMin + 1, area.yMax - 1, t));
                case 2: return new Vector2(Mathf.Lerp(area.xMin + 1, area.xMax - 1, t), area.yMin + 1.2f);
                default: return new Vector2(area.xMin + 1.2f, Mathf.Lerp(area.yMin + 1, area.yMax - 1, t));
            }
        }

        void Finish()
        {
            _state = State.Done;
            GameManager.State.Set(Flag);
            foreach (var b in bars) if (b) b.Open();
            Sfx.Play(boss ? "victory" : "chest");
            if (!boss) UIRoot.TitleCard("SALA DESPEJADA", "LAS PUERTAS SE ABREN");
            if (reward) { reward.SetActive(true); Fx.Spawn(FxKind.Sparkle, reward.transform.position + Vector3.up * 0.4f); }
        }
    }

    /// <summary>Shared helpers of the castles.</summary>
    public static class Castle
    {
        /// <summary>An enemy that comes out of a wall or a door: a puff of dust and it is on you (it never sleeps here).</summary>
        public static EnemyController SpawnEnemy(string type, Vector2 at)
        {
            var a = GameAssets.I;
            var prefab = a != null ? a.EnemyPrefab(CaveForms.At(type, at)) : null;
            if (prefab == null) { Debug.LogWarning("[Castle] no enemy prefab " + type); return null; }
            Fx.Spawn(FxKind.Poof, at + Vector2.up * 0.3f);
            var go = Object.Instantiate(prefab, at, Quaternion.identity);
            var e = go.GetComponent<EnemyController>();
            if (e != null) { e.activeAt = ActiveTime.Always; e.aggroRange = Mathf.Max(e.aggroRange, 10f); }
            return e;
        }
    }
}
