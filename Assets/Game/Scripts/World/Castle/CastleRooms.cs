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

    /// <summary>The portcullis of an ambush room: hidden in the vault while the room sleeps, it drops when the trap springs.</summary>
    public class AmbushBars : MonoBehaviour
    {
        public Sprite[] frames;                            // closed .. raised
        SpriteRenderer _sr; Collider2D _col;

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>(); _col = GetComponent<Collider2D>();
            if (_sr) _sr.enabled = false;
            if (_col) _col.enabled = false;
        }

        public void Close() { if (_col) _col.enabled = true; if (_sr) _sr.enabled = true; StopAllCoroutines(); StartCoroutine(Run(false)); }
        public void Open() { StopAllCoroutines(); StartCoroutine(Run(true)); }

        IEnumerator Run(bool open)
        {
            if (frames == null || frames.Length == 0) { Done(open); yield break; }
            for (int k = 0; k < frames.Length; k++)
            {
                _sr.sprite = frames[open ? k : frames.Length - 1 - k];
                yield return new WaitForSeconds(0.06f);
            }
            Done(open);
        }

        void Done(bool open)
        {
            if (_col) _col.enabled = !open;
            if (_sr) _sr.enabled = !open;
        }
    }

    /// <summary>Things that wait in the dark (a dark room, a door of a corridor): get close and they come out of the walls.</summary>
    public class Lurker : MonoBehaviour
    {
        public string types = "Skeleton";
        public Vector2[] spots;
        public float radius = 4.5f;
        bool _done;

        void OnEnable() => PerfCuller.Register(this);

        void Update()
        {
            if (_done) return;
            var p = PlayerController.Current;
            if (p == null || ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude > radius * radius) return;
            _done = true;
            StartCoroutine(Emerge());
        }

        IEnumerator Emerge()
        {
            var list = types.Split(',');
            Sfx.PlayAt("summon", transform.position, 0.6f);
            for (int i = 0; i < list.Length; i++)
            {
                Vector2 at = spots != null && spots.Length > 0 ? spots[i % spots.Length] : (Vector2)transform.position + Random.insideUnitCircle * 2f;
                Castle.SpawnEnemy(list[i], at);
                yield return new WaitForSeconds(0.3f);
            }
            Destroy(gameObject, 2f);
        }
    }

    /// <summary>A key of a castle: pick it up and the door that wants it will open (LockedGate keyFlag).</summary>
    public class CastleKey : MonoBehaviour
    {
        public string id, keyName = "LLAVE";

        void Start() { if (GameManager.State.Has(id)) Destroy(gameObject); else PerfCuller.Register(this); }

        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude > 0.8f) return;
            GameManager.State.Set(id);
            Sfx.Play("chest");
            Fx.Spawn(FxKind.Sparkle, transform.position);
            UIRoot.TitleCard(keyName, "ABRE UNA PUERTA DE ESTE PISO");
            Destroy(gameObject);
        }
    }

    /// <summary>A cracked wall that sounds hollow: break it (a blow, a bomb) and the passage behind stays open for good.</summary>
    public class SecretWall : MonoBehaviour
    {
        public string id;

        void Start()
        {
            if (GameManager.State.Has(id)) { Destroy(gameObject); return; }
            var bk = GetComponent<Breakable>();
            if (bk) bk.OnBreak += () =>
            {
                GameManager.State.Set(id);
                Sfx.Play("gate");
                CameraFollow.Shake(0.2f, 0.07f);
                UIRoot.TitleCard("¡UN PASO SECRETO!", "ESTE MURO ESTABA HUECO");
            };
        }
    }

    /// <summary>Shared helpers of the castles.</summary>
    public static class Castle
    {
        /// <summary>An enemy that comes out of a wall or a door: a puff of dust and it is on you (it never sleeps here).</summary>
        public static EnemyController SpawnEnemy(string type, Vector2 at)
        {
            var a = GameAssets.I;
            var prefab = a != null ? a.EnemyPrefab(type) : null;
            if (prefab == null) { Debug.LogWarning("[Castle] no enemy prefab " + type); return null; }
            Fx.Spawn(FxKind.Poof, at + Vector2.up * 0.3f);
            var go = Object.Instantiate(prefab, at, Quaternion.identity);
            var e = go.GetComponent<EnemyController>();
            if (e != null) { e.activeAt = ActiveTime.Always; e.aggroRange = Mathf.Max(e.aggroRange, 10f); }
            return e;
        }
    }
}
