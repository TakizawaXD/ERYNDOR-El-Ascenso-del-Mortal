using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What the hero himself says (2026-12-27). The Guerrero del Hacha is loud, hungry, vain about his beard and in love with
    /// his axe, Brunilda; nearly dead, he roars and those around him falter. The Mercenario only thinks of what he will charge.</summary>
    public class HeroVoice : MonoBehaviour
    {
        public enum Say { Enter, Spot, Boss, Kill, Streak, Hurt, Low, Combo, Idle, Coin }

        static readonly Dictionary<Say, string[]> Dark = new Dictionary<Say, string[]>
        {
            [Say.Enter] = new[] { "¡Brunilda y yo ya estamos aquí!", "Huele a pelea. Y a estofado.", "¿Quién quiere conocer a Brunilda?" },
            [Say.Spot] = new[] { "¡Ja! ¡Carne fresca, Brunilda!", "¡Tú! ¡Sí, tú, el feo!", "¡Venid todos, que me aburro!", "¡Por mi barba, por fin alguien!" },
            [Say.Boss] = new[] { "¡Ese sí que es de mi talla!", "Brunilda, hoy cenamos en grande.", "¡Cuanto más grande, más ruido al caer!" },
            [Say.Kill] = new[] { "¡Leña!", "¡Siguiente!", "¡Qué rojo más bonito!", "Brunilda tenía sed.", "Buena chica, Brunilda.", "¿Ya está? ¿Eso era todo?" },
            [Say.Streak] = new[] { "¡JA, JA, JA! ¡MÁS!", "¡MÁS SANGRE! ¡MÁS!", "¡Que corra la sangre!", "¡Perdí la cuenta! ¡Otra vez desde uno!", "¡Hoy se escribe una canción!" },
            [Say.Hurt] = new[] { "¡Cuidado con la barba!", "¡Eso solo me enfada más!", "¡Mi abuela pega más fuerte!" },
            [Say.Low] = new[] { "¡¡GRRAAAAH!!", "¡¡TODAVÍA ESTOY DE PIE!!", "¡¡BRUNILDAAA!!" },
            [Say.Combo] = new[] { "¡Así se tala un bosque!", "¡Bebe, Brunilda, bebe!", "¡A trocitos!", "¿Habéis visto eso? ¡Que alguien lo pinte!", "¡Eso, con las dos manos!" },
            [Say.Idle] = new[] { "Tengo hambre.", "Me estoy trenzando la barba. No miréis.", "Brunilda, ¿tú también te aburres?", "Un día seré jarl. O panadero.", "Que nadie se entere: me dan miedo las gallinas." },
        };
        static readonly Dictionary<Say, string[]> Merc = new Dictionary<Say, string[]>
        {
            [Say.Enter] = new[] { "Primero el contrato, luego la espada.", "Cobro por adelantado." },
            [Say.Spot] = new[] { "Esto lleva recargo.", "Nada personal. Es trabajo.", "¿Cuánto vale tu cabeza?" },
            [Say.Boss] = new[] { "Por este pido el doble.", "Ahora entiendo por qué pagaban tanto." },
            [Say.Kill] = new[] { "Contrato cerrado.", "Ese ya está cobrado.", "Trabajo limpio." },
            [Say.Streak] = new[] { "Descuento por cantidad: ninguno.", "Hoy me retiro rico." },
            [Say.Hurt] = new[] { "¡Eso te lo cobro aparte!", "La armadura no es gratis, ¿sabes?" },
            [Say.Low] = new[] { "No me pagan para morir.", "Esto no venía en el contrato." },
            [Say.Combo] = new[] { "Eso tiene un precio.", "Nadie dijo que fuera a jugar limpio." },
            [Say.Idle] = new[] { "Parado no gano nada.", "Cuatro, cinco, seis... faltan monedas.", "El tiempo es oro. Literalmente." },
            [Say.Coin] = new[] { "Gracias por la propina.", "Esto lo guardo yo." },
        };

        /// <summary>The Mago and the Maga are one class that talks in two ways: he is old, learned and forgetful; she laughs at everything.</summary>
        static readonly Dictionary<Say, string[]> Mage = new Dictionary<Say, string[]>
        {
            [Say.Enter] = new[] { "Según mis cálculos... es por aquí. O por allá.", "¿Traje el bastón? Ah, lo llevo en la mano." },
            [Say.Spot] = new[] { "Fascinante. Y hostil.", "Página cuarenta: cómo tratar con brutos.", "Un ejemplar perfecto para mis notas." },
            [Say.Boss] = new[] { "Esto no salía en los libros.", "Por fin, un problema digno de mí." },
            [Say.Kill] = new[] { "Quod erat demonstrandum.", "Teoría confirmada.", "Anotado: arden bien." },
            [Say.Streak] = new[] { "¡La magia no se discute!", "¡Trescientos años de estudio para esto!" },
            [Say.Hurt] = new[] { "¡Cuidado con la túnica, es antigua!", "¡Qué falta de modales!" },
            [Say.Low] = new[] { "Mis huesos ya no están para esto...", "Debí quedarme en la biblioteca." },
            [Say.Combo] = new[] { "¡Observa y aprende!", "Elemental. Literalmente elemental." },
            [Say.Idle] = new[] { "¿Qué venía yo a hacer aquí?", "Mmm... ¿era con dos erres?", "En mis tiempos los dragones saludaban." },
        };
        static readonly Dictionary<Say, string[]> Witch = new Dictionary<Say, string[]>
        {
            [Say.Enter] = new[] { "¡Hola, bosque! ¿Me echabas de menos?", "Hoy huele a travesura." },
            [Say.Spot] = new[] { "¡Uy, qué cara! ¿Te la arreglo?", "¿Tú qué prefieres: rosas o ser sapo?", "Ven, que no muerdo. Mis flores sí." },
            [Say.Boss] = new[] { "Madre mía, qué sapo más grande vas a ser.", "¿Bailamos, grandullón?" },
            [Say.Kill] = new[] { "¡Puf! Y ya no está.", "Dulces sueños.", "Uno menos para el té." },
            [Say.Streak] = new[] { "¡Ji, ji, ji! ¡Otra, otra!", "¡Que lluevan estrellas!" },
            [Say.Hurt] = new[] { "¡Oye! ¡El sombrero no!", "Eso te va a costar un hechizo muy feo." },
            [Say.Low] = new[] { "Luna, échame una mano...", "Vale, ya no me hace gracia." },
            [Say.Combo] = new[] { "¡Tachán!", "¿Has visto qué bonito?" },
            [Say.Idle] = new[] { "Mis mariposas se aburren.", "¿Y si pinto la luna de rosa?", "Un sapo me debe dinero. Larga historia." },
        };

        static HeroVoice _i; PlayerController _p; Dictionary<Say, string[]> _lines; float _next, _still, _fight = -99f, _roar, _look; int _streak; float _streakUntil; Vector2 _was; string _last = "";
        /// <summary>The last line said, and the roars given (tests).</summary>
        public static string LastLine => _i ? _i._last : ""; public static int Roars { get; private set; }

        public static void Attach(PlayerController p)
        {
            string c = GameManager.State != null ? GameManager.State.classId : ""; var lines = c == "dark" ? Dark : c == "merc" ? Merc : c == "mage" ? (GameManager.State.Class.figure == KnightClass.Maga ? Witch : Mage) : null; var v = p.GetComponent<HeroVoice>(); if (lines == null) { if (v) Destroy(v); return; }
            if (!v) v = p.gameObject.AddComponent<HeroVoice>(); v._p = p; v._lines = lines; _i = v; v._next = Time.time + 2.5f; v._still = 0f; v.Invoke(nameof(Hello), 3f);
        }
        void Hello() => Speak(Say.Enter, 0.6f);

        public static void Tell(Say m, float chance = 1f, bool urgent = false) { if (_i) _i.Speak(m, chance, urgent); }

        void Speak(Say m, float chance, bool urgent = false)
        {
            if (_p == null || _p.health.IsDead || (!urgent && Time.time < _next) || Random.value > chance || !_lines.TryGetValue(m, out var pool)) return;
            string line = pool[Random.Range(0, pool.Length)]; if (line == _last) line = pool[(System.Array.IndexOf(pool, line) + 1) % pool.Length]; _last = line;
            UIRoot.Say(transform, line, 2.4f, new Color32(0xff, 0xc8, 0x5a, 0xff)); _next = Time.time + Random.Range(7f, 11f);
        }

        public static void OnKill(EnemyController e)
        {
            if (!_i) return; if (Time.time > _i._streakUntil) _i._streak = 0; _i._streak++; _i._streakUntil = Time.time + 6f; _i._fight = Time.time;
            if (_i._streak >= 4 && _i._streak % 4 == 0) _i.Speak(Say.Streak, 0.8f); else _i.Speak(Say.Kill, e != null && e.rank != EnemyRank.Normal ? 0.9f : 0.3f);
        }

        public static void OnHurt()
        {
            if (!_i || _i._p.health.IsDead) return; _i._fight = Time.time; var h = _i._p.health;
            if (h.hp <= h.maxHP * 0.3f && Time.time >= _i._roar) { _i._roar = Time.time + 25f; _i.Speak(Say.Low, 1f, true); if (_i._lines == Dark) _i.Roar(); } else _i.Speak(Say.Hurt, 0.35f);
        }

        /// <summary>He roars: those around him are pushed off balance for a moment.</summary>
        void Roar()
        {
            Roars++; CameraFollow.Shake(0.35f, 0.18f); Sfx.Play("boss_phase", 0.6f); WeaponFx.Play("shockwave", transform.position, new Color(1f, 0.45f, 0.25f), 2.6f, 16f, 121); UIRoot.Popup(_p.Body + Vector2.up * 1.3f, "RUGIDO", new Color(1f, 0.45f, 0.25f));
            foreach (var e in EnemyController.Active) if (e != null && !e.ally && e.health != null && !e.health.IsDead && Vector2.Distance(e.Body, _p.Body) < 3f) e.Stagger(0.9f);
        }

        void Update()
        {
            if (_p == null || Time.time < _look) return; _look = Time.time + 0.4f; Vector2 at = transform.position; bool near = false;
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.ally || e.Hidden || e.health == null || e.health.IsDead) continue; float d = ((Vector2)e.transform.position - at).sqrMagnitude; if (d > 36f) continue; near = true;
                if (Time.time - _fight > 12f) { Speak(e.isBoss ? Say.Boss : Say.Spot, e.isBoss ? 1f : 0.7f); _fight = Time.time; } break;
            }
            if (near) _fight = Time.time; _still = near || (at - _was).sqrMagnitude > 0.001f ? 0f : _still + 0.4f; _was = at; if (_still > 18f) { _still = 0f; Speak(Say.Idle, 1f); }
        }
    }
}
