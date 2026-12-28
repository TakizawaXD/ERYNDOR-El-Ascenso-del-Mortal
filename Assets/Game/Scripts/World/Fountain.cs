using UnityEngine;

namespace WoodsGame
{
    /// <summary>A working fountain (2026-12-07): its water trickles (you hear it close by), and with E you drink and
    /// wash: full stamina, a little life (once a minute), the fire on you is put out and the poison washed away. Once a
    /// day you may throw a coin in for luck: more loot for a while.</summary>
    public class Fountain : Interactable
    {
        public const float HealEvery = 60f, LuckMinutes = 5f;
        public static float LuckUntil;                        // the coin in the fountain: PlayerState.LootLuck reads it
        public static bool Lucky => Time.time < LuckUntil;

        float _nextHeal, _nextTrickle;

        protected override bool Cullable => true;

        void Start() { promptHeight = 2.2f; }

        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            p.RestoreStamina();
            if (p.health.TryGetComponent<Burning>(out var b)) b.enabled = false;
            Poison.Cure(p.health);
            StatusFx.CureWith(p.health, "venda");
            string said = "BEBES AGUA FRESCA · ALIENTO RENOVADO";
            if (Time.time >= _nextHeal && p.health.hp < p.health.maxHP)
            {
                _nextHeal = Time.time + HealEvery;
                p.health.Heal(Mathf.Max(2, Mathf.RoundToInt(p.health.maxHP * 0.25f)));
                Fx.Spawn(FxKind.Heal, p.Body);
                said = "BEBES AGUA FRESCA · VIDA Y ALIENTO";
            }
            // a coin for luck, once a game day
            if (s != null && s.coins > 0 && s.fountainDay != s.day)
            {
                s.fountainDay = s.day; s.coins -= 1;
                LuckUntil = Time.time + LuckMinutes * 60f;
                Sfx.Play("coin");
                said += " · LANZAS UNA MONEDA: ¡SUERTE! (5 MIN)";
            }
            Sfx.Play("drink");
            Fx.Spawn(FxKind.Sparkle, (Vector2)transform.position + Vector2.up * 1.2f);
            UIRoot.Toast(said, 2.4f);
        }

        protected override void Update()
        {
            base.Update();
            if (Time.time < _nextTrickle) return;
            _nextTrickle = Time.time + 2.4f;
            var p = PlayerController.Current;
            if (p != null && Vector2.Distance(p.transform.position, transform.position) < 9f)
                Sfx.PlayAt("fountain", transform.position, 0.45f);
        }
    }
}
