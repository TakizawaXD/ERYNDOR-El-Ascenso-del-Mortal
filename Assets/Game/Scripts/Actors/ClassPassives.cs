using UnityEngine;

namespace WoodsGame
{
    /// <summary>One living passive for each class (v2.0), besides its old perk. Only the Mago gets his mana back by himself.</summary>
    public class ClassPassives : MonoBehaviour
    {
        static float _haste, _guardReady, _focusFrom, _afterRoll, _nextHeal, _faith; static Vector2 _pos;
        static bool _focused;

        public static (string name, string text) Of(string id) => id switch
        {
            "mage" => ("MANANTIAL", "Tu maná se regenera solo."),
            "royal" => ("ESCUDO REAL", "Cada 12 s, el siguiente golpe que recibas pierde el 60%."),
            "crusader" => ("FE DE HIERRO", "Al matar, recibes un 30% menos de daño durante 5 s."),
            "dark" => ("FURIA", "Cuanta menos vida te queda, más daño haces (hasta +35%)."),
            "merc" => ("OPORTUNISTA", "Al matar, corres un 18% más durante 5 s."),
            "blade" => ("DANZA", "Tras rodar, tu siguiente golpe hace un 40% más."),
            "paladin" => ("LUZ GUARDIANA", "Por debajo del 40% de vida, te curas poco a poco."),
            "ranger" => ("PASO DE CAZADORA", "Corres un 8% más y recuperas flechas al matar."),
            "samurai" => ("CONCENTRACIÓN", "Quieto un segundo, tu siguiente golpe hace un 60% más."),
            _ => ("TENACIDAD", "Tu aguante vuelve un 30% más rápido."),
        };

        static PlayerState S => GameManager.State;
        static string Id => S != null ? S.classId : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<ClassPassives>() == null) { var g = new GameObject("ClassPassives"); DontDestroyOnLoad(g); g.AddComponent<ClassPassives>(); } }

        public static float DamageMul
        {
            get
            {
                if (S == null) return 1f; return PlayerController.OrderDamage * Own;
            }
        }
        static float Own
        {
            get
            {
                switch (Id)
                {
                    case "dark": return 1f + 0.35f * (1f - Mathf.Clamp01(S.hp / (float)Mathf.Max(1, S.maxHP)));
                    case "blade": return Time.time < _afterRoll ? 1.4f : 1f;
                    case "samurai": return _focused ? 1.6f : 1f;
                }
                return 1f;
            }
        }
        public static float SpeedMul => Id == "ranger" ? 1.08f : Id == "merc" && Time.time < _haste ? 1.18f : 1f;
        public static float StaminaMul => Id == "knight" ? 1.3f : 1f;
        /// <summary>Seconds between points of mana that come back alone (0 = never).</summary>
        public static float ManaEvery => Id == "mage" ? 1.5f : 0f;

        /// <summary>The Escudo Real is ready again at once.</summary>
        public static void ReadyGuard() => _guardReady = 0f;
        /// <summary>How much of a blow gets through.</summary>
        public static float Taken() => PlayerController.OrderTaken * TakenOwn();
        static float TakenOwn()
        {
            if (Id == "royal" && Time.time >= _guardReady)
            {
                _guardReady = Time.time + 12f;
                var p = PlayerController.Current; if (p) WeaponFx.Play("runes", p.Body, new Color(0.6f, 0.8f, 1f), 1.1f, 18f, 121);
                Sfx.Play("block", 0.7f); return 0.4f;
            }
            return Id == "crusader" && Time.time < _faith ? 0.7f : 1f;
        }

        public static void OnRoll() { if (Id == "blade") _afterRoll = Time.time + 2f; }
        /// <summary>The blow landed: what was held for it is spent.</summary>
        public static void OnDealt() { if (Id == "blade") _afterRoll = 0; if (_focused) { _focused = false; _focusFrom = Time.time; } }
        public static void OnKill()
        {
            _haste = Time.time + 5f; _faith = Time.time + 5f;
            if (Id == "ranger" && Random.value < 0.6f) S.arrows += Random.Range(1, 3);
        }

        void Update()
        {
            var p = PlayerController.Current; if (p == null || S == null || p.health.IsDead) return;
            Vector2 at = p.transform.position;
            if ((at - _pos).sqrMagnitude > 0.0009f) { _pos = at; _focusFrom = Time.time; }
            if (Id == "samurai" && !_focused && Time.time - _focusFrom > 1f) { _focused = true; WeaponFx.Play("legend", p.Body, new Color(1f, 0.85f, 0.5f, 0.8f), 0.8f, 20f, 121); }
            if (Id == "samurai" && _focused && Time.time - _focusFrom < 0.02f && (at - _pos).sqrMagnitude > 1f) _focused = false;
            if (Id == "paladin" && Time.time >= _nextHeal && p.health.hp < p.health.maxHP * 0.4f) { _nextHeal = Time.time + 1.5f; p.health.Heal(1); }
        }
    }
}
