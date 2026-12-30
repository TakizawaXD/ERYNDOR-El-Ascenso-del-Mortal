using UnityEngine;

namespace WoodsGame
{
    /// <summary>The magic drawn in the character packs (Resources/PackFx, made by Tools/CharAnim/newpacks.py): pillars of fire
    /// and skulls, bone spikes, soul bombs, ice crystals, beams, cannonballs...</summary>
    public static class PackFx
    {
        static readonly Sprite[] None = new Sprite[0];
        public static Sprite[] Frames(string name) => string.IsNullOrEmpty(name) ? None : SouthLands.Art(name.Contains("/") ? name : "PackFx/" + name) ?? None;

        public static GameObject Play(string name, Vector2 at, Color tint, float scale = 1f, float fps = 12f, int order = 90)
        {
            var f = Frames(name); if (f.Length == 0) return null;
            var go = new GameObject("fx_" + name); go.transform.position = at; go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[0]; sr.sortingOrder = order; sr.color = tint;
            var an = go.AddComponent<SpriteAnim>(); an.frames = f; an.fps = fps;
            return go;
        }

        /// <summary>A ray from a point to another (the pack's beam, stretched to the length).</summary>
        public static void Beam(string name, Vector2 from, Vector2 to, Color tint)
        {
            var go = Play(name, from, tint, 1f, 9f, 116); if (go == null) return;
            var d = to - from; var s = go.GetComponent<SpriteRenderer>().sprite;
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(d.magnitude / Mathf.Max(0.1f, s.bounds.size.x), 1.4f, 1f);
        }
    }

    /// <summary>A telegraphed strike: a mark on the ground that fills up, then the effect falls and hurts whoever stayed there.</summary>
    public class SkillMark : MonoBehaviour
    {
        float _born, _delay, _radius, _scale, _pool, _next; int _dmg; Transform _owner; string _fx; Color _c, _tint; Element _el; SpriteRenderer _sr; bool _done, _quiet; Team _team;

        public static SkillMark Spawn(Vector2 at, float radius, float delay, int dmg, EnemyController owner, string fx, Color c, Color tint, Element el, float scale = 1f, float pool = 0f)
        {
            var go = new GameObject("SkillMark"); go.transform.position = at;
            var m = go.AddComponent<SkillMark>();
            m._born = Time.time; m._delay = delay; m._radius = radius; m._dmg = dmg; m._owner = owner.transform; m._team = owner.health.team; m._fx = EnemySkill.Fit(owner, fx, 1.5f); m._c = c; m._tint = tint; m._el = el; m._scale = scale; m._pool = pool;
            m._sr = go.AddComponent<SpriteRenderer>(); m._sr.sprite = BossAssets.I ? BossAssets.I.telegraph : null; m._quiet = !owner.isBoss && !Beyond.Contains(at); m._sr.enabled = !m._quiet; m._sr.sortingOrder = -29; m._sr.color = new Color(c.r, c.g, c.b, 0.3f);
            if (m._sr.sprite) { float s = radius * 2f / m._sr.sprite.bounds.size.x; go.transform.localScale = new Vector3(s, s, 1f); }
            return m;
        }

        void Update()
        {
            if (GameManager.Paused) { _born += Time.deltaTime; return; }
            float t = Time.time - _born;
            if (!_done)
            {
                float k = t / _delay;
                // the common creatures of the Earth draw no circle: only the ground stirring a little where the blow is going to land
                if (_quiet && Time.time > _next) { _next = Time.time + 0.09f; Motes.One((Vector2)transform.position + Random.insideUnitCircle * _radius * 0.6f, Vector2.up * 0.5f, _c, 0.35f, 1f, false); }
                if (_sr) _sr.color = new Color(_c.r, _c.g, _c.b, 0.25f + 0.5f * k * Mathf.Abs(Mathf.Sin(k * 12f)));
                if (k < 1f) return;
                _done = true; _born = Time.time; t = 0f;
                Vector2 at = transform.position;
                if (!JefeFx.Erupt(_owner, at) && !string.IsNullOrEmpty(_fx)) PackFx.Play(_fx, at + Vector2.down * _radius * 0.4f, _tint, _scale);
                Motes.Burst(at, _c, 14, 3.2f, _el != Element.Venom, 2f, _radius * 0.5f);
                Hurt(_dmg, true);
                if (_el != Element.None) TerrainFx.Hit(at, _el, _scale, false);
                Sfx.PlayAt(_el == Element.Frost ? "ice" : _el == Element.Venom ? "spit" : _el == Element.Fire ? "fireball" : "quake", at, 0.5f);
                if (_pool <= 0f) { Destroy(gameObject); return; }
                if (_sr) _sr.enabled = true;
            }
            // a pool: it stays on the floor and bites once a second
            if (t > _pool) { Destroy(gameObject); return; }
            if (_sr) _sr.color = new Color(_c.r, _c.g, _c.b, 0.5f * Mathf.Clamp01((_pool - t) * 2f));
            if (Time.time < _next) return;
            _next = Time.time + 0.25f;
            Motes.One((Vector2)transform.position + Random.insideUnitCircle * _radius * 0.7f, Vector2.up * 0.6f, _c, 0.6f, 2f);
            if (t > 0.9f) { _born += 0.9f; _pool -= 0.9f; Hurt(Mathf.Max(1, _dmg / 2), false); }
        }

        void Hurt(int dmg, bool heavy) =>
            Combat.Hit(transform.position, _radius * 0.9f, new DamageInfo { amount = dmg, knockback = heavy ? 5f : 0f, source = _team, heavy = heavy, element = _el, ranged = true }, _owner);
    }
}
