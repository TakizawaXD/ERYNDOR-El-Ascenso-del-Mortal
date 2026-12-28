using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The guards of the kingdoms on duty (2026-12-06): the soldiers, knights and captains at the gates and in the
    /// castles watch around their post, and when an enemy comes close they shout, run at it and cut it down, then walk back
    /// to their post. Added at runtime to every guard of the towns (NpcIdle and Villager guards, see IsGuard).</summary>
    public class CastleGuard : MonoBehaviour
    {
        /// <summary>During a tourney the guards watch instead of joining in.</summary>
        public static bool Truce;
        public float sight = 7f, leash = 11f, speed = 2.9f;
        public int damage = 6;

        Animator _anim;
        Behaviour _routine;                 // the NpcIdle / Villager that drives it while at peace
        Vector2 _home;
        float _nextSwing, _nextLook, _side = 1f;
        bool _busy, _hasAttack, _hasMove, _hasSpeed;
        EnemyController _target;

        public bool Engaged => _target != null || _returning;
        bool _returning;

        static readonly string[] GuardSprites = { "HeroSoldier", "HeroSwordswoman", "HeroCrusader", "HeroAxeKnight", "HeroKnight" };

        /// <summary>A guard by its object name (NPC_HeroSoldier...) or by its job in NpcDB.</summary>
        public static bool IsGuard(GameObject go, string job = null)
        {
            string n = go.name;
            foreach (var s in GuardSprites) if (n.Contains(s)) return true;
            return job != null && job.ToLowerInvariant().Contains("guardia");
        }

        public static void Attach(GameObject go, Behaviour routine)
        {
            if (go.GetComponent<CastleGuard>() != null) return;
            var g = go.AddComponent<CastleGuard>();
            g._routine = routine;
        }

        void Start()
        {
            _anim = GetComponentInChildren<Animator>();
            _home = transform.position; Dress();
            if (_anim != null)
                foreach (var p in _anim.parameters)
                {
                    if (p.name == "Attack" && p.type == AnimatorControllerParameterType.Trigger) _hasAttack = true;
                    if (p.name == "IsMoving") _hasMove = true;
                    if (p.name == "Speed") _hasSpeed = true;
                }
            // the guards of the castles hit harder as the world gets harder
            var s = GameManager.State;
            if (s != null) damage = Mathf.Max(damage, 4 + s.level / 2);
        }

        /// <summary>Those who guard for a living wear the colours of their kingdom (2026-12-26); an innkeeper with an old sword does not.</summary>
        void Dress()
        {
            if (_anim == null) return; string sprite = null; var v = GetComponent<Villager>();
            if (v != null) { string job = v.Def != null && v.Def.job != null ? v.Def.job.ToLowerInvariant() : ""; if (!job.Contains("guardia") && !job.Contains("capit") && !job.Contains("caballer") && !job.Contains("soldad")) return; sprite = v.Def.sprite; }
            else foreach (var s in GuardSprites) if (name.Contains(s)) sprite = s;
            var sr = _anim.GetComponent<SpriteRenderer>(); string realm = v != null && v.Def != null ? RealmUniform.OfPeople(v.Def.town) ?? RealmUniform.At(transform.position) : RealmUniform.At(transform.position); if (RealmUniform.Wear(sr, sprite, realm)) { RealmGarb.Bind(gameObject, sr); RealmGarb.Put(sr, realm); }
        }

        void Update()
        {
            if (GameManager.Paused || _busy) return;
            if (_target != null && (_target.health == null || _target.health.IsDead || Vector2.Distance(_target.transform.position, _home) > leash))
            {
                _target = null; _returning = true;
            }
            if (Truce) { if (_target != null) { _target = null; _returning = true; } }
            else if (_target == null && Time.time >= _nextLook)
            {
                _nextLook = Time.time + 0.3f;
                float best = sight;
                foreach (var e in EnemyController.Active)
                {
                    if (e == null || e.ally || e.health == null || e.health.IsDead) continue;
                    float d = Vector2.Distance(e.transform.position, transform.position);
                    if (d < best && (_returning || Vector2.Distance(e.transform.position, transform.position) < leash)) { best = d; _target = e; }
                }
                if (_target != null)
                {
                    if (!_returning) _home = transform.position;   // the post (a villager guard is wherever its round has taken it)
                    _returning = false;
                    if (_routine) _routine.enabled = false;
                    UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.7f, Random.value < 0.5f ? "¡AL ATAQUE!" : "¡ALTO AHÍ!", new Color(1f, 0.85f, 0.4f));
                }
            }
            if (_target != null)
            {
                Vector2 to = _target.Body - (Vector2)transform.position;
                Face(to);
                if (to.magnitude > 1.1f) { Move(to.normalized, speed); return; }
                Move(Vector2.zero, 0);
                if (Time.time >= _nextSwing) StartCoroutine(Swing());
                return;
            }
            if (_returning)
            {
                Vector2 to = _home - (Vector2)transform.position;
                if (to.magnitude < 0.12f)
                {
                    transform.position = _home; Move(Vector2.zero, 0); Face(Vector2.down);
                    _returning = false;
                    if (_routine) _routine.enabled = true;
                    return;
                }
                Face(to); Move(to.normalized, speed * 0.6f);
            }
        }

        IEnumerator Swing()
        {
            _busy = true; _nextSwing = Time.time + 0.9f;
            if (_hasAttack) _anim.SetTrigger("Attack");
            Sfx.PlayAt("swing", transform.position, 0.4f);
            yield return new WaitForSeconds(0.22f);
            if (_target != null && _target.health != null && !_target.health.IsDead)
                Combat.Hit(_target.Body, 0.8f, new DamageInfo { amount = damage, knockback = 5f, source = Team.Player }, transform);
            yield return new WaitForSeconds(0.25f);
            _busy = false;
        }

        void Move(Vector2 dir, float spd)
        {
            if (spd > 0)
            {
                Vector2 next = (Vector2)transform.position + dir * spd * Time.deltaTime;
                var wi = WorldInfo.Current;
                if (wi == null || wi.Walkable(next)) transform.position = next;
            }
            if (_hasMove) _anim.SetBool("IsMoving", spd > 0.01f);
            if (_hasSpeed) _anim.SetFloat("Speed", spd > 0.01f ? 0.35f : 0f);
        }

        void Face(Vector2 d)
        {
            if (d.sqrMagnitude < 0.0001f || _anim == null) return;
            var f = Combat.Snap4(d);
            if (f.x != 0f) _side = Mathf.Sign(f.x);
            _anim.SetFloat("MoveX", Combat.AnimX(f, _side)); _anim.SetFloat("MoveY", f.y);
        }
    }
}
