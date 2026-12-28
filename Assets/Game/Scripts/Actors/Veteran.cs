using UnityEngine;

namespace WoodsGame
{
    /// <summary>Enemies that have learnt (v2.0). From level 12 on, more and more of the common ones carry a trait, shown in their
    /// name and in a glow at their feet; they pay half as much again.</summary>
    public class Veteran : MonoBehaviour
    {
        public enum Trait { Acorazado, Veloz, Furioso, Vampiro, Regenerador }
        public static readonly string[] Names = { "ACORAZADO", "VELOZ", "FURIOSO", "VAMPIRO", "REGENERADOR" };
        static readonly Color[] Glow = { new Color(0.7f, 0.75f, 0.85f), new Color(0.5f, 0.9f, 1f), new Color(1f, 0.4f, 0.2f), new Color(0.85f, 0.15f, 0.35f), new Color(0.4f, 1f, 0.45f) };
        public Trait trait;
        EnemyController _e; float _hurt, _next; bool _fury; Health _hero;

        public static float Chance(int nature) => nature < 12 ? 0.04f : Mathf.Min(0.4f, 0.1f + (nature - 12) * 0.006f);

        public static void Maybe(EnemyController e, int nature)
        {
            if (e.isBoss || e.ally || e.rank == EnemyRank.Champion || e.fixedStats || Random.value >= Chance(nature)) return;
            Make(e, (Trait)Random.Range(0, 5));
        }

        public static Veteran Make(EnemyController e, Trait t)
        {
            var v = e.gameObject.AddComponent<Veteran>(); v.trait = t; v._e = e;
            e.displayName += " " + Names[(int)t]; e.xpReward = Mathf.RoundToInt(e.xpReward * 1.5f); e.coins = e.coins + e.coins / 2 + 1;
            if (t == Trait.Acorazado) { e.maxHP = Mathf.RoundToInt(e.maxHP * 1.4f); e.chaseSpeed *= 0.92f; e.knockbackResist = Mathf.Max(e.knockbackResist, 0.6f); }
            if (t == Trait.Veloz) { e.chaseSpeed *= 1.25f; e.attackCooldown *= 0.8f; }
            LightGlow.Attach(e.transform, new Vector2(0, 0.1f), 1.1f, Glow[(int)t], 0.6f, true);
            return v;
        }

        void Start() { _e.health.Damaged += OnHurt; }
        void OnDestroy() { if (_e && _e.health) _e.health.Damaged -= OnHurt; if (_hero) _hero.Damaged -= OnHero; }

        void OnHurt(DamageInfo d)
        {
            _hurt = Time.time;
            if (trait != Trait.Furioso || _fury || _e.health.IsDead || _e.health.hp > _e.health.maxHP * 0.45f) return;
            _fury = true; _e.damage += 1 + _e.damage / 3; _e.attackCooldown *= 0.6f; _e.chaseSpeed *= 1.15f; UIRoot.Popup(_e.Body + Vector2.up, "¡FURIA!", Glow[2]);
        }

        void OnHero(DamageInfo d)
        {
            if (!_e || _e.health.IsDead || d.attacker == null || d.attacker.GetComponentInParent<EnemyController>() != _e) return;
            int n = _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 7)); if (n > 0) UIRoot.Popup(_e.Body + Vector2.up, "+" + n, Glow[3]);
        }

        void Update()
        {
            if (trait == Trait.Vampiro && _hero == null && PlayerController.Current != null) { _hero = PlayerController.Current.health; _hero.Damaged += OnHero; }
            if (trait == Trait.Regenerador && Time.time - _hurt > 3f && Time.time > _next && _e.health.hp < _e.health.maxHP && !_e.health.IsDead) { _next = Time.time + 1f; _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 25)); }
        }
    }
}
