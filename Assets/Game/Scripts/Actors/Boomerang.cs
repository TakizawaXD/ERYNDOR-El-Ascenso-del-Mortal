using UnityEngine;

namespace WoodsGame
{
    /// <summary>A weapon that is thrown and comes back to the hand: it can hit going and coming.</summary>
    public class Boomerang : MonoBehaviour
    {
        EnemyController _e; Vector2 _dir; float _far, _gone, _t; int _dmg; Element _el; Color _c; bool _back, _hit; SpriteRenderer _sr; Sprite[] _f;
        public static void Send(EnemyController e, string what, Vector2 at, Vector2 dir, float far, int dmg, Element el, Color c)
        {
            var g = new GameObject("fx_thrown"); g.transform.position = at; var b = g.AddComponent<Boomerang>(); b._e = e; b._dir = dir.normalized; b._far = far; b._dmg = dmg; b._el = el; b._c = c; b._f = what.Contains("/") ? PackFx.Frames(what) : StripArt.Get("Suelo/" + what, 24, 12);
            b._sr = g.AddComponent<SpriteRenderer>(); b._sr.sortingOrder = 92; if (b._f.Length > 0) b._sr.sprite = b._f[0]; if (b._f.Length == 1) g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }
        void Update()
        {
            if (GameManager.Paused) return; _t += Time.deltaTime; if (_e == null || _e.health.IsDead || _t > 4f) { Destroy(gameObject); return; } Vector2 at = transform.position;
            if (!_back) { float sp = Mathf.Lerp(11f, 3f, _gone / _far); at += _dir * sp * Time.deltaTime; _gone += sp * Time.deltaTime; var w = WorldInfo.Current; if (_gone >= _far || w != null && w.IsWorld && !w.Walkable(at)) { _back = true; _hit = false; } }
            else { Vector2 to = _e.Body - at; if (to.magnitude < 0.5f) { Destroy(gameObject); return; } at += to.normalized * Mathf.Min(12f, 4f + _t * 5f) * Time.deltaTime; if (_f.Length == 1) transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg); }
            transform.position = at; if (_f.Length > 1) _sr.sprite = _f[(int)(_t * 16f) % _f.Length]; if (Random.value < 0.3f) Motes.One(at, Vector2.zero, _c, 0.25f, 1f);
            var p = PlayerController.Current; if (_hit || p == null || p.health.IsDead || (p.Body - at).magnitude > 0.55f || p.health.Invulnerable) return;
            _hit = p.health.Damage(new DamageInfo { amount = _dmg, knockback = 5f, direction = _back ? -_dir : _dir, source = _e.health.team, element = _el, ranged = true, attacker = _e.transform });
        }
    }
}
