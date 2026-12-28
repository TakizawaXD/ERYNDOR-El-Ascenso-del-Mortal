using UnityEngine;

namespace WoodsGame
{
    /// <summary>The presence of a boss: loads its sheets when you come near, sheds its particles, shakes the ground when it is heavy, and roars.</summary>
    [DefaultExecutionOrder(-60)]
    public class JefeLook : MonoBehaviour
    {
        public string id; public RuntimeAnimatorController stub;
        const float Near = 34f, Far = 70f;
        EnemyController _e; Animator _anim; ParticleSystem _ps; ResourceRequest _req; JefeDB.Row _r; bool _met, _fallen; float _mote, _far; int _third; Vector2 _last; float _walked;
        /// <summary>Its sheets are in memory.</summary>
        public bool Loaded { get; private set; }

        void Awake() { _e = GetComponent<EnemyController>(); _anim = GetComponentInChildren<Animator>(); _r = JefeDB.Get(id); _last = transform.position; if (Distance() < 20f) Load(); }
        void Start() { if (_e && _e.health) { _e.health.Damaged += OnHurt; _e.health.Died += OnDied; } }
        void OnDestroy() { if (_e && _e.health) { _e.health.Damaged -= OnHurt; _e.health.Died -= OnDied; } }
        float Distance() { var p = PlayerController.Current; return p ? Vector2.Distance(p.transform.position, transform.position) : 999f; }

        /// <summary>Puts on its real animator now.</summary>
        public void Load() { if (!Loaded) Wear(Resources.Load<JefeRef>("Jefes/" + id)); }
        void Wear(JefeRef r)
        {
            _req = null; if (r == null || r.body == null || !_anim) { Debug.LogWarning("[JefeLook] missing Resources/Jefes/" + id); Loaded = true; return; }
            _anim.runtimeAnimatorController = r.body; Loaded = true; _far = 0f; if (_e && _e.health) _e.Face(_e.facing);
        }

        void Update()
        {
            float d = Distance();
            if (!Loaded) { if (_req != null) { if (_req.isDone) Wear(_req.asset as JefeRef); } else if (d < 18f || _e != null && _e.Engaged) Load(); else if (d < Near) _req = Resources.LoadAsync<JefeRef>("Jefes/" + id); return; }
            if (_e == null || _e.health.IsDead) return;
            if (d > Far) { _far += Time.deltaTime; if (_far > 15f && stub) { _anim.runtimeAnimatorController = stub; Loaded = false; Resources.UnloadUnusedAssets(); } return; }
            _far = 0f; if (d > 18f || GameManager.Paused || _r == null) return;
            if (!_met && _e.Engaged) { _met = true; MonsterVoices.Roar(_e, 1f); CameraFollow.Shake(0.45f, 0.08f); JefeFx.Shed(id, _e.Body, 22, 5f); Motes.Ring(transform.position, _r.c, 26, 6f); }
            Vector2 at = transform.position; _walked += Mathf.Min(1f, (at - _last).magnitude); _last = at;
            if (_walked > (_r.heavy ? 1.9f : 2.6f)) { _walked = 0f; Motes.Burst(at, new Color(.66f, .55f, .4f), _r.heavy ? 6 : 3, 1.4f, false); if (_r.heavy) { Sfx.PlayAt("quake", at, 0.16f); CameraFollow.Shake(0.08f, 0.02f); } }
            if (Time.time < _mote) return; _mote = Time.time + Random.Range(0.12f, 0.24f) / Mathf.Max(0.3f, GfxSettings.ParticleMul); if (GfxSettings.ParticleMul <= 0f) return;
            if (_ps == null) _ps = JefeFx.Cloud(id, transform);
            var q = at + new Vector2(Random.Range(-1.8f, 1.8f), _r.falls ? Random.Range(2f, 4.6f) : Random.Range(0.1f, 3.4f)); JefeFx.One(_ps, q, new Vector2(Random.Range(-0.4f, 0.4f), _r.falls ? -1f : Random.Range(0.4f, 1.1f)), Random.Range(0.9f, 1.7f));
        }

        void OnHurt(DamageInfo d)
        {
            if (d.amount <= 0 || _e.health.IsDead) return; JefeFx.Shed(id, _e.Body, d.crit ? 6 : 3, 3f);
            int third = 2 - Mathf.Clamp(Mathf.CeilToInt(_e.health.hp * 3f / Mathf.Max(1, _e.health.maxHP)) - 1, 0, 2); if (third <= _third) return; _third = third;
            // a third of its life gone: it roars and its own power bursts around it
            MonsterVoices.Roar(_e, 1f); CameraFollow.Shake(0.5f, 0.12f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; JefeFx.Rise(id, (Vector2)transform.position + new Vector2(Mathf.Cos(a) * 3.4f, Mathf.Sin(a) * 2.2f)); }
        }

        void OnDied()
        {
            if (_fallen) return; _fallen = true; MonsterVoices.Roar(_e, 0.9f, 0.82f); CameraFollow.Shake(0.8f, 0.14f); JefeFx.Rise(id, transform.position);
            JefeFx.Shed(id, _e.Body, 40, 6f); if (_r != null) { Motes.Ring(transform.position, _r.c, 30, 7f); Motes.Burst(_e.Body, _r.c, 26, 4f); } if (_ps) _ps.Stop();
        }

        public void Cut(bool heavy) => JefeFx.Cut(this, _e.Body + _e.facing * 1.8f, _e.facing, heavy);
    }
}
