using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A pit: step into it (off the platform) and you fall into the abyss (2026-12-06): the hero spins and shrinks
    /// into the dark, the screen goes black, and you wake up at the entrance of the dungeon with a third of your life gone.
    /// Enemies that wander over it fall too and are badly hurt (lure them in).</summary>
    public class PitTrap : MonoBehaviour
    {
        public Rect area;                    // world units
        public int damage = 2;
        float _cool, _enemyCool;

        /// <summary>The hero is falling (no control, no hits).</summary>
        public static bool HeroFalling => _faller != null && _faller == PlayerController.Current;
        static PlayerController _faller;

        void OnEnable() => PerfCuller.Register(this);

        void Update()
        {
            EnemiesFall();
            var p = PlayerController.Current;
            if (p == null || p.health == null || p.health.IsDead || HeroFalling) return;
            Vector2 feet = p.transform.position;
            var near = new Rect(area.x - 4f, area.y - 4f, area.width + 8f, area.height + 8f);
            if (!near.Contains(feet)) return;
            if (!area.Contains(feet) || OnPlatform(feet)) return;
            if (Time.time < _cool) return;
            _cool = Time.time + 2f;
            p.StartCoroutine(Fall(p, area, damage));
        }

        static bool OnPlatform(Vector2 at)
        {
            foreach (var m in MovingPlatform.All) if (m.Carries(at)) return true;
            return false;
        }

        void EnemiesFall()
        {
            if (Time.time < _enemyCool) return;
            _enemyCool = Time.time + 0.25f;
            var list = EnemyController.Active;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var e = list[i];
                if (e == null || e.health == null || e.health.IsDead) continue;
                Vector2 at = e.transform.position;
                if (!area.Contains(at) || OnPlatform(at)) continue;
                Fx.Spawn(FxKind.Dust, at);
                Sfx.PlayAt("quake", at, 0.3f);
                e.health.Damage(new DamageInfo { amount = Mathf.Max(damage * 4, Mathf.CeilToInt(e.health.maxHP * 0.5f)), direction = Vector2.zero,
                                                 knockback = 0f, source = Team.Neutral });
                // what survives climbs out on the nearest edge
                if (!e.health.IsDead)
                {
                    float l = at.x - area.xMin, r = area.xMax - at.x, d = at.y - area.yMin, u = area.yMax - at.y;
                    float m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(d, u));
                    Vector2 to = m == l ? new Vector2(area.xMin - 0.6f, at.y) : m == r ? new Vector2(area.xMax + 0.6f, at.y)
                               : m == d ? new Vector2(at.x, area.yMin - 0.6f) : new Vector2(at.x, area.yMax + 0.6f);
                    var rb = e.GetComponent<Rigidbody2D>();
                    if (rb) { rb.position = to; rb.linearVelocity = Vector2.zero; }
                    e.transform.position = to;
                }
            }
        }

        /// <summary>The fall: spin and shrink into the pit, black, wake up at the entrance (the gate you came in by, or the
        /// edge of the pit if there is none near), and the blow of the fall.</summary>
        static IEnumerator Fall(PlayerController p, Rect area, int baseDamage)
        {
            _faller = p;
            p.health.SetInvulnerable(true);
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb) rb.linearVelocity = Vector2.zero;
            var body = p.BodyRenderer != null ? p.BodyRenderer.transform : p.transform;
            Vector3 scale0 = body.localScale; Quaternion rot0 = body.localRotation; Vector3 pos0 = body.localPosition;
            Color col0 = p.BodyRenderer != null ? p.BodyRenderer.color : Color.white;
            Vector2 start = p.transform.position;
            Vector2 centre = new Vector2(Mathf.Clamp(start.x, area.xMin + 0.3f, area.xMax - 0.3f), Mathf.Clamp(start.y, area.yMin + 0.3f, area.yMax - 0.3f));
            Sfx.Play("wpn_whiff", 0.6f);
            UIRoot.Popup(start + Vector2.up, "¡AAAH!", new Color(1f, 0.5f, 0.4f));
            CameraFollow.Shake(0.15f, 0.05f);
            const float dur = 0.75f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = t / dur, e = k * k;
                if (rb) rb.linearVelocity = Vector2.zero;
                p.transform.position = Vector2.Lerp(start, centre, Mathf.Min(1f, k * 2f));
                body.localScale = scale0 * Mathf.Lerp(1f, 0.05f, e);
                body.localRotation = rot0 * Quaternion.Euler(0, 0, 540f * e);
                body.localPosition = pos0 + Vector3.down * 0.4f * e;
                if (p.BodyRenderer != null) p.BodyRenderer.color = Color.Lerp(col0, Color.black, e);
                yield return null;
            }
            Fx.Spawn(FxKind.Dust, centre);
            Sfx.Play("quake", 0.6f);
            yield return UIRoot.Fade(1f, 0.25f);

            // back at the entrance of the dungeon
            Vector2 back = MapGate.LastArrival.HasValue && Vector2.Distance(MapGate.LastArrival.Value, start) < 160f
                ? MapGate.LastArrival.Value
                : PlayerController.SafeSpot != Vector2.zero && !area.Contains(PlayerController.SafeSpot) ? PlayerController.SafeSpot
                : new Vector2(area.xMin - 1f, area.center.y);
            if (rb) { rb.position = back; rb.linearVelocity = Vector2.zero; }
            p.transform.position = back;
            body.localScale = scale0; body.localRotation = rot0; body.localPosition = pos0;
            if (p.BodyRenderer != null) p.BodyRenderer.color = col0;
            CameraFollow.SnapTo(back + Vector2.up * 0.5f);
            yield return new WaitForSeconds(0.25f);
            yield return UIRoot.Fade(0f, 0.35f);
            p.health.SetInvulnerable(false);
            _faller = null;

            // the blow: a third of your life (it can kill)
            int dmg = Mathf.Max(baseDamage * 4, Mathf.CeilToInt(p.health.maxHP * 0.4f));
            CameraFollow.Shake(0.3f, 0.12f);
            UIRoot.Popup(back + Vector2.up, "¡CAÍDA! -" + dmg, new Color(1f, 0.45f, 0.35f));
            Sfx.Play("player_hurt", 0.8f);
            p.health.Damage(new DamageInfo { amount = dmg, direction = Vector2.zero, knockback = 0f, source = Team.Neutral });
        }

    }
}
