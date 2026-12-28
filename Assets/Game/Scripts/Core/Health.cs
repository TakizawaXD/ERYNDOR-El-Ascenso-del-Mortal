using System;
using UnityEngine;

namespace WoodsGame
{
    public enum Team { Player, Enemy, Neutral }

    public struct DamageInfo
    {
        public int amount;
        public Vector2 direction;   // push direction (from attacker to victim)
        public float knockback;     // units/second of initial push
        public Team source;
        public bool heavy;
        public bool crit;
        public Element element;
        public Transform attacker;  // who swung (melee hits can be parried; null for traps / damage over time)
        public bool net;            // a blow that arrives from another player (co-op): already worked out in his machine
        public bool ranged;         // arrows, fireballs, spit: can be blocked but not parried
        public bool dot;            // a tick of damage over time (burning): never sets you alight again
        public bool sure;           // a blow of the script (a boss's kin falling with it): never trimmed by Balance
        public bool proc;           // dealt by a passive effect (2026-12-07): it never sets off another one
    }

    /// <summary>Hit points, invulnerability window and damage/heal events.</summary>
    public class Health : MonoBehaviour
    {
        public Team team = Team.Enemy;
        public int maxHP = 6;
        public int hp = 6;
        public float invulnerableAfterHit = 0.25f;

        public bool IsDead => hp <= 0;
        public bool Invulnerable => _forcedInvuln || Time.time < _invulnUntil;

        public event Action<DamageInfo> Damaged;
        public event Action Died;
        public event Action Changed;
        /// <summary>Optional last word on incoming damage (defense, dodge, block). Return amount 0 to cancel the hit.</summary>
        public Func<DamageInfo, DamageInfo> filter;
        /// <summary>Asked when a blow would kill: true = it does not die (the skeletons fall to bones and rise again).</summary>
        public Func<DamageInfo, bool> beforeDeath;
        /// <summary>Raised when a hit was cancelled by the filter (blocked / dodged).</summary>
        public event Action<DamageInfo> Avoided;

        /// <summary>Takes the whole blow instead of this body (co-op).</summary>
        public Func<DamageInfo, bool> intercept;
        /// <summary>Life as another machine says it is (co-op).</summary>
        public void Sync(int life, int max) { maxHP = Mathf.Max(1, max); life = Mathf.Clamp(life, 0, maxHP); if (life == hp) return; hp = life; Changed?.Invoke(); }
        /// <summary>It falls now, whatever protects it (co-op: it has died in the machine that moved it).</summary>
        public void Kill() { if (IsDead) return; hp = 0; Changed?.Invoke(); Died?.Invoke(); }

        float _invulnUntil;
        bool _forcedInvuln;

        public void SetInvulnerable(bool on) { _forcedInvuln = on; }

        public void Init(int max, int current = -1)
        {
            maxHP = Mathf.Max(1, max);
            hp = current < 0 ? maxHP : Mathf.Clamp(current, 0, maxHP);
            Changed?.Invoke();
        }

        /// <summary>How hard the enemies hit the hero.</summary>
        public const float EnemyDamageScale = 0.82f;

        public bool Damage(DamageInfo info)
        {
            if (intercept != null) return intercept(info);            // the hero of another player: his machine decides
            if (IsDead || (info.net ? _forcedInvuln : Invulnerable) || info.source == team || info.amount <= 0) return false;
            if (team == Team.Player && info.element == Element.Fire && !info.dot) info.amount = Burning.Resist(info.amount);
            // the enemies hit the hero a little softer (2026-12-07); traps (Neutral) keep their full bite
            if (team == Team.Player && info.source == Team.Enemy && !info.dot) info.amount = Mathf.Max(1, Mathf.RoundToInt(info.amount * EnemyDamageScale));
            if (team == Team.Enemy && info.source == Team.Player && !info.net) info.amount = Mathf.Max(1, Mathf.RoundToInt(info.amount * Farming.DamageMul(this)));   // hunting mastery
            if (team == Team.Enemy && info.source == Team.Player && !info.sure) info.amount = Balance.Trim(this, info.amount);      // never at one blow (v2.0)
            if (team == Team.Player && info.source != Team.Player && !info.dot) info.amount = Mathf.Max(1, Mathf.RoundToInt(info.amount * ClassPassives.Taken()));
            if (filter != null)
            {
                info = filter(info);
                if (info.amount <= 0) { _invulnUntil = Time.time + 0.15f; Avoided?.Invoke(info); return false; }
            }
            hp = Mathf.Max(0, hp - info.amount);
            _invulnUntil = Time.time + invulnerableAfterHit;
            Damaged?.Invoke(info);
            Changed?.Invoke();
            if (hp == 0 && beforeDeath != null && beforeDeath(info)) { hp = Mathf.Max(1, hp); Changed?.Invoke(); return true; }
            if (team == Team.Enemy && info.source == Team.Player && !info.dot && !info.proc) { ClassPassives.OnDealt(); PlayerAbilities.Current?.OnDealt(this, info); }   // passive effects
            if (team == Team.Player && !info.dot) PlayerAbilities.Current?.OnHurt();
            if (hp == 0) Died?.Invoke();
            // fire sets the player alight; in Hell every blow of its creatures burns (2026-11-28)
            else if (team == Team.Player && !info.dot && (info.element == Element.Fire || (info.source == Team.Enemy && HellDimension.PlayerInside)))
                Burning.Apply(this, 2f, 1);
            if (hp > 0 && team == Team.Player && !info.dot && info.element == Element.Venom) Poison.Apply(this, 6f, 1);   // venom poisons you
            if (hp > 0 && team == Team.Player && !info.dot) StatusFx.FromHit(this, info);                                  // bleeding, curses...
            return true;
        }

        public int Heal(int amount)
        {
            if (IsDead) return 0;
            int before = hp;
            if (team == Team.Player) amount = Mathf.RoundToInt(amount * StatusFx.HealMul);      // curse / rot
            if (amount <= 0) return 0;
            hp = Mathf.Min(maxHP, hp + amount);
            Changed?.Invoke();
            return hp - before;
        }
    }
}
