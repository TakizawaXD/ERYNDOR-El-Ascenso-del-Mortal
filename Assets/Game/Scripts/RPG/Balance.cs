using UnityEngine;

namespace WoodsGame
{
    /// <summary>Growing strong without becoming a god (v2.0). Three rules:
    ///  * an enemy grows with the hero (Nature) and is never harder than him: its life and its blow stay between a floor and a ceiling;
    ///  * no single blow takes more than a part of an enemy's life, whatever crits, buffs or skills pile up;
    ///  * armour never makes you untouchable: a blow always takes a small part of your life, less if the foe is far below you.
    /// So levels still show (fewer blows, less pain), but nobody dies at the first touch.</summary>
    public static class Balance
    {
        static PlayerState S => GameManager.State;

        // a kinder game (2026-12-26): the three numbers to touch if it is too easy or too hard
        public const float FoeLife = 0.85f, BossLife = 0.88f, FoeBlow = 0.82f;
        /// <summary>What really reaches the hero of an enemy's blow.</summary>
        public static int Soft(DamageInfo d, int amount) => d.source == Team.Enemy && amount > 0 ? Mathf.Max(1, Mathf.RoundToInt(amount * FoeBlow)) : amount;

        /// <summary>A plain blow of the hero with what he carries, without luck or buffs.</summary>
        public static int TypicalBlow
        {
            get { if (S == null) return 1; int m = S.SwordDamage; if (S.UsesMana) m = Mathf.Max(m, S.MagicDamage); if (S.Class.UsesBow) m = Mathf.Max(m, S.ArrowDamage); return Mathf.Max(1, m); }
        }

        /// <summary>How many of those blows it should take.</summary>
        public static float Hits(int nature, bool boss, EnemyRank rank)
        {
            float h = Mathf.Lerp(2.1f, 3.4f, (nature - 1) / 20f);
            return boss ? h * 7f : rank == EnemyRank.Champion ? h * 3.2f : rank == EnemyRank.Elite ? h * 1.9f : h;
        }

        public static int LifeFloor(int nature, bool boss, EnemyRank rank, int baseLife) =>
            Mathf.RoundToInt(TypicalBlow * Hits(nature, boss, rank) * (boss ? 1f : Mathf.Clamp(Mathf.Sqrt(baseLife / 9f), 0.85f, 1.45f)));

        /// <summary>The ceiling: never more of the hero's blows than these to bring it down...</summary>
        public static int LifeCap(bool boss, EnemyRank rank) => Mathf.Max(6, TypicalBlow * (boss ? 45 : rank == EnemyRank.Champion ? 18 : rank == EnemyRank.Elite ? 11 : 6));
        /// <summary>...and never a harder blow than this part of his life, armour counted.</summary>
        public static int BlowCap(bool boss, EnemyRank rank) => S == null ? 99 : S.Armor + Mathf.Max(1, Mathf.RoundToInt(S.maxHP * (boss ? 0.22f : rank == EnemyRank.Champion ? 0.2f : rank == EnemyRank.Elite ? 0.17f : 0.13f)));

        /// <summary>The most that one blow can take from this enemy, as a part of its whole life.</summary>
        public static float Share(EnemyController e)
        {
            if (e.isBoss) return 0.08f; if (e.rank == EnemyRank.Champion) return 0.16f; if (e.rank == EnemyRank.Elite) return 0.26f;
            return S != null && S.level < 10 ? 0.55f : 0.4f;
        }

        /// <summary>Trims a blow of the hero's side against an enemy.</summary>
        public static int Trim(Health h, int amount)
        {
            if (!h.TryGetComponent<EnemyController>(out var e) || e.ally) return amount;
            return Mathf.Min(amount, Mathf.Max(1, Mathf.FloorToInt(h.maxHP * Share(e))));
        }

        /// <summary>What a blow takes from the hero at the very least, after his armour.</summary>
        public static int Bite(DamageInfo d, int left, int maxHP)
        {
            var e = d.attacker ? d.attacker.GetComponentInParent<EnemyController>() : null;
            if (e == null || d.dot || d.source != Team.Enemy || S == null) return left;
            float part = (e.isBoss ? 0.075f : e.rank == EnemyRank.Champion ? 0.06f : e.rank == EnemyRank.Elite ? 0.045f : 0.032f) * (d.heavy ? 1.5f : 1f) * Mathf.Clamp(1f + (e.Level - S.level) * 0.015f, 0.5f, 1.3f);
            return Mathf.Max(left, Mathf.FloorToInt(maxHP * part));
        }
    }
}
