using UnityEngine;

namespace WoodsGame
{
    /// <summary>Arrow / fireball / spit. Trigger collider; stops on walls (solid colliders) and on the first target hit.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        public int damage = 2;
        public Team team = Team.Player;
        public float life = 2.5f;
        public bool rotateToDirection = true;
        public FxKind impactFx = FxKind.Hit;
        [HideInInspector] public int pierce;       // extra targets it passes through (Ranger perk)
        [HideInInspector] public bool crit;
        [HideInInspector] public float push = 4f, reel;   // how hard it shoves, and the seconds the victim reels
        [HideInInspector] public Element element;
        [HideInInspector] public bool proc;        // shot by a passive effect
        /// <summary>Shot by a bow: it never breaks plants nor sets trees on fire.</summary>
        [HideInInspector] public bool arrow;
        Transform _owner;
        Rigidbody2D _rb;
        float _born;

        public static Projectile Fire(GameObject prefab, Vector2 pos, Vector2 dir, float speed, int dmg, Team team, Transform owner)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, Quaternion.identity);
            var p = go.GetComponent<Projectile>();
            p.damage = dmg; p.team = team; p._owner = owner;
            p.arrow = GameAssets.I != null && prefab == GameAssets.I.arrowPrefab;
            p._rb = go.GetComponent<Rigidbody2D>();
            p._rb.gravityScale = 0;
            p._rb.linearVelocity = dir.normalized * speed;
            if (p.rotateToDirection)
            {
                // sprites face right; snap to 90 degrees for crisp pixels when shot along an axis
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(ang, Mathf.Round(ang / 90f) * 90f)) < 8f) ang = Mathf.Round(ang / 90f) * 90f;
                go.transform.rotation = Quaternion.Euler(0, 0, ang);
            }
            JefeFx.Dress(p, owner);                    // the great bosses throw what is theirs
            return p;
        }

        [HideInInspector] public int bounces; MirrorCrystal _mirror; float _mirrorAt;
        /// <summary>A mirror gives it back: it is the hero's now, whoever shot it, and a little stronger if it was not.</summary>
        public void Bounce(Vector2 dir, MirrorCrystal by)
        {
            bounces++; _mirror = by; _mirrorAt = Time.time; _born = Time.time; float speed = Mathf.Max(5f, _rb.linearVelocity.magnitude); if (team == Team.Enemy) { team = Team.Player; damage = Mathf.CeilToInt(damage * 1.5f); var hero = PlayerController.Current; _owner = hero ? hero.transform : null; }
            _rb.linearVelocity = dir * speed; if (rotateToDirection) transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        /// <summary>Every shot in the air.</summary>
        public static readonly System.Collections.Generic.List<Projectile> Live = new System.Collections.Generic.List<Projectile>();
        public Vector2 Velocity => _rb ? _rb.linearVelocity : Vector2.zero;
        void OnEnable() => Live.Add(this);
        void OnDisable() => Live.Remove(this);
        void Awake() { _rb = GetComponent<Rigidbody2D>(); _born = Time.time; }

        void Update()
        {
            if (Time.time - _born > life) Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_owner != null && other.transform.IsChildOf(_owner)) return;
            if (other.GetComponentInParent<Projectile>() || other.GetComponentInParent<Pickup>() || other.GetComponentInParent<LevelExit>()) return;
            if (other.TryGetComponent<MirrorCrystal>(out var mirror)) { if (mirror == _mirror && Time.time - _mirrorAt < 0.6f) return; if (!mirror.Turn(this)) Impact(); return; }
            var h = other.GetComponentInParent<Health>();
            if (h != null)
            {
                if (h.team == team || h.IsDead) return;
                if (h.Invulnerable) return;    // rolling through arrows / fireballs
                h.Damage(new DamageInfo { amount = damage, direction = _rb.linearVelocity.normalized, knockback = push, source = team, crit = crit, element = element, ranged = true, attacker = _owner, proc = proc });
                if (reel > 0f && !h.IsDead) { var foe = h.GetComponent<EnemyController>(); if (foe != null) foe.Stagger(reel); }
                if (pierce-- > 0) { Fx.Spawn(impactFx, transform.position); return; }
                Impact();
                return;
            }
            var b = other.GetComponentInParent<Breakable>();
            if (b != null && team == Team.Player && !(arrow && b.Plant)) { b.Break(); Impact(); return; }
            if (!other.isTrigger) Impact();   // trees, rocks, walls, water edge
        }

        void Impact()
        {
            Fx.Spawn(impactFx, transform.position);
            if (element != Element.None) WeaponFx.ElementBurst(transform.position, element, 0.8f, !arrow);
            Sfx.PlayAt("hit", transform.position, 0.6f);
            Destroy(gameObject);
        }
    }
}
