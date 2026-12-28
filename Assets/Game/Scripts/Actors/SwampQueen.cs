using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>VERMIS, MADRE DE LA PONZOÑA (2026-12-07), the boss of the Sunken Mire. On top of her blows (CaveBoss gives
    /// her the boss bar, her kin, the fury and the reward): every few seconds she spits poison where you stand and where you
    /// are running to; at half life she floods the lair with a ring of miasma that leaves one gap; and getting close to her poisons you.
    /// She lives in poison: her own pools do not hurt her.</summary>
    public class SwampQueen : MonoBehaviour
    {
        EnemyController _e;
        float _next;
        bool _ringDone;
        int _phase = 1;

        void Start()
        {
            _e = GetComponent<EnemyController>();
            _next = Time.time + 3f;
        }

        void Update()
        {
            if (_e == null || _e.health == null || _e.health.IsDead || !_e.Engaged || GameManager.Paused) return;
            var p = PlayerController.Current;
            if (p == null || p.health.IsDead) return;
            float f = _e.health.hp / (float)Mathf.Max(1, _e.health.maxHP);
            if (f <= 0.5f) _phase = 2;
            // getting close to her poisons
            if (Vector2.Distance(p.transform.position, transform.position) < 1.6f && !Poison.IsPoisoned(p.health)) Poison.Apply(p.health, 4f, _phase);
            if (_phase == 2 && !_ringDone) { _ringDone = true; StartCoroutine(Ring(p)); return; }
            if (Time.time < _next) return;
            _next = Time.time + (_phase == 2 ? 3.6f : 5f);
            StartCoroutine(Spit(p));
        }

        IEnumerator Spit(PlayerController p)
        {
            _e.Hold(0.7f);
            Sfx.PlayAt("spit", transform.position, 0.8f);
            yield return new WaitForSeconds(0.3f);
            if (p == null) yield break;
            Vector2 at = p.transform.position;
            var rb = p.GetComponent<Rigidbody2D>();
            Vector2 lead = at + (rb ? rb.linearVelocity * 0.9f : Vector2.zero);
            MiasmaPool.Spawn(LichFx.Kind.Plague, at, 1.3f, 0.8f, 4.5f, _phase, transform);
            if ((lead - at).sqrMagnitude > 0.5f) MiasmaPool.Spawn(LichFx.Kind.Plague, lead, 1.2f, 1f, 4.5f, _phase, transform);
            if (_phase == 2)
                for (int i = 0; i < 2; i++)
                {
                    Vector2 r = at + Random.insideUnitCircle.normalized * Random.Range(2f, 3.2f);
                    var wi = WorldInfo.Current;
                    if (wi == null || wi.Walkable(r)) MiasmaPool.Spawn(LichFx.Kind.Plague, r, 1.1f, 1.1f, 4f, _phase, transform);
                }
        }

        IEnumerator Ring(PlayerController p)
        {
            _e.Hold(1.2f);
            Sfx.Play("boss_roar", 0.9f);
            CameraFollow.Shake(0.4f, 0.15f);
            yield return new WaitForSeconds(0.5f);
            if (p == null) yield break;
            Vector2 c = p.transform.position;
            int gap = Random.Range(0, 10);
            for (int i = 0; i < 10; i++)
                if (i != gap) MiasmaPool.Spawn(LichFx.Kind.Plague, c + (Vector2)(Quaternion.Euler(0, 0, i * 36f) * Vector2.right) * 2.8f, 1.1f, 1.3f, 5f, 2, transform);
            _next = Time.time + 4f;
        }
    }
}
