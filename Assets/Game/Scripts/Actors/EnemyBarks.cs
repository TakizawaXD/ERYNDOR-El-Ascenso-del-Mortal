using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What enemies say while they fight (2026-11-28): short lines over their heads (UIRoot.Say) at the moments of the
    /// group tactics - spotting you, calling the pack, a leader's plan and the others answering, waiting their turn, cutting in
    /// behind you, smelling blood, retreating, panicking when their leader falls, swearing revenge for a fallen comrade.
    /// Each family has its own voice (orcs, goblins, the undead, demons; beasts only growl). Rate-limited so the battlefield
    /// talks, but never all at once: one line every few seconds overall, and each enemy waits a while before speaking again.</summary>
    public static class EnemyBarks
    {
        public enum Voice { Orc, Goblin, Undead, Demon, Beast }
        public enum Moment { Spot, CallPack, Plan, Answer, Wait, Opportunist, Finish, Retreat, Panic, AllyDown, Hurt }

        static readonly Color Red = new Color32(0xff, 0x8a, 0x7a, 0xff), Leader = new Color32(0xff, 0xc8, 0x5a, 0xff);
        static float _nextAny;
        static readonly Dictionary<int, float> _nextOf = new Dictionary<int, float>();

        static readonly Dictionary<(Voice, Moment), string[]> Lines = new Dictionary<(Voice, Moment), string[]>
        {
            // ---------------------------------------------------------------- orcs: blunt, loud
            { (Voice.Orc, Moment.Spot), new[] { "¡Carne fresca!", "¡Un humano! ¡A por él!", "¡Ahí está!" } },
            { (Voice.Orc, Moment.CallPack), new[] { "¡A mí, hermanos!", "¡Todos aquí, rápido!", "¡Cerradle el paso!" } },
            { (Voice.Orc, Moment.Plan), new[] { "¡Rodeadlo! ¡Que no escape!", "Tú por la izquierda, yo por detrás.", "¡Cansadlo y luego lo machacamos!" } },
            { (Voice.Orc, Moment.Answer), new[] { "¡Sí, jefe!", "¡Entendido!", "¡Ja! Será fácil." } },
            { (Voice.Orc, Moment.Wait), new[] { "Espera tu turno...", "Por detrás, por detrás...", "Que se canse primero." } },
            { (Voice.Orc, Moment.Opportunist), new[] { "¡Ahora, está distraído!", "¡Por la espalda!", "¡No mira, dale!" } },
            { (Voice.Orc, Moment.Finish), new[] { "¡Está sangrando! ¡Acabad con él!", "¡Ya es nuestro!", "¡Está débil!" } },
            { (Voice.Orc, Moment.Retreat), new[] { "¡Me retiro!", "¡Cubridme!", "¡Esto duele!" } },
            { (Voice.Orc, Moment.Panic), new[] { "¡Han matado al jefe!", "¡Huid!", "¡El jefe ha caído!" } },
            { (Voice.Orc, Moment.AllyDown), new[] { "¡Lo pagarás!", "¡Hermano!", "¡Venganza!" } },
            { (Voice.Orc, Moment.Hurt), new[] { "¡Arg!", "¡Maldito!", "¿Eso es todo?" } },
            // ---------------------------------------------------------------- goblins: sneaky, cowardly, giggling
            { (Voice.Goblin, Moment.Spot), new[] { "¡Ji, ji! ¡Un tonto!", "¡Mira, mira! ¡Botín!", "¡Intruso!" } },
            { (Voice.Goblin, Moment.CallPack), new[] { "¡Venid todos, hay botín!", "¡Aquí, aquí!", "¡Avisad a los demás!" } },
            { (Voice.Goblin, Moment.Plan), new[] { "Vosotros distraedlo, yo le pincho.", "¡Por los lados, por los lados!", "Que no nos vea venir..." } },
            { (Voice.Goblin, Moment.Answer), new[] { "¡Ji, ji, vale!", "¡Su bolsa es mía!", "¡Sí, sí!" } },
            { (Voice.Goblin, Moment.Wait), new[] { "Tú primero...", "Despacito...", "Ji, ji..." } },
            { (Voice.Goblin, Moment.Opportunist), new[] { "¡Pinchazo!", "¡Por detrás, ji, ji!", "¡Sorpresa!" } },
            { (Voice.Goblin, Moment.Finish), new[] { "¡Ya casi! ¡Ya casi!", "¡Se cae, se cae!", "¡Está débil, ji, ji!" } },
            { (Voice.Goblin, Moment.Retreat), new[] { "¡No me peguéis!", "¡Huyo, huyo!", "¡Ayuda!" } },
            { (Voice.Goblin, Moment.Panic), new[] { "¡El jefe ha muerto! ¡Corred!", "¡Sálvese quien pueda!", "¡Nos va a matar a todos!" } },
            { (Voice.Goblin, Moment.AllyDown), new[] { "¡Era mi primo!", "¡Asesino!", "¡Uy, uy, uy!" } },
            { (Voice.Goblin, Moment.Hurt), new[] { "¡Ay!", "¡Eso pica!", "¡Tramposo!" } },
            // ---------------------------------------------------------------- the undead: cold, slow, ominous
            { (Voice.Undead, Moment.Spot), new[] { "Un vivo...", "Sangre caliente...", "Únete a nosotros..." } },
            { (Voice.Undead, Moment.CallPack), new[] { "Levantaos...", "Hermanos de la tumba...", "Venid..." } },
            { (Voice.Undead, Moment.Plan), new[] { "Cercadlo. No hay prisa.", "Que no salga de aquí.", "La noche es nuestra." } },
            { (Voice.Undead, Moment.Answer), new[] { "Sí...", "Como ordenes...", "Morirá..." } },
            { (Voice.Undead, Moment.Wait), new[] { "Paciencia...", "Todos caen...", "Esperamos..." } },
            { (Voice.Undead, Moment.Opportunist), new[] { "Detrás de ti...", "No me ves...", "Ahora..." } },
            { (Voice.Undead, Moment.Finish), new[] { "Tu tumba espera.", "Se apaga...", "Pronto serás de los nuestros." } },
            { (Voice.Undead, Moment.Retreat), new[] { "Volveré...", "A las sombras...", "Aún no..." } },
            { (Voice.Undead, Moment.Panic), new[] { "El amo ha caído...", "Sin voz que nos guíe...", "Dispersaos..." } },
            { (Voice.Undead, Moment.AllyDown), new[] { "Polvo al polvo...", "Otro más...", "No importa. Somos muchos." } },
            { (Voice.Undead, Moment.Hurt), new[] { "No siento dolor...", "Inútil...", "Huesos rotos..." } },
            // ---------------------------------------------------------------- demons: arrogant, cruel
            { (Voice.Demon, Moment.Spot), new[] { "Un mortal...", "¡Arderás!", "Qué alma tan apetitosa." } },
            { (Voice.Demon, Moment.CallPack), new[] { "¡Hermanos del fuego!", "¡Al sacrificio!", "¡Rodeadlo de llamas!" } },
            { (Voice.Demon, Moment.Plan), new[] { "Quemad su retirada.", "Que sufra antes de caer.", "Atacad todos a la vez." } },
            { (Voice.Demon, Moment.Answer), new[] { "Con placer.", "Su alma es mía.", "¡Ja, ja, ja!" } },
            { (Voice.Demon, Moment.Wait), new[] { "Saboréalo...", "Que tiemble...", "Sin prisa." } },
            { (Voice.Demon, Moment.Opportunist), new[] { "¡Tu espalda arde!", "¡Ingenuo!", "¡Ahora!" } },
            { (Voice.Demon, Moment.Finish), new[] { "Tu alma ya es nuestra.", "¡Arrodíllate!", "Se acabó, mortal." } },
            { (Voice.Demon, Moment.Retreat), new[] { "¡Esto no ha terminado!", "¡Volveré con más fuego!", "¡Maldito!" } },
            { (Voice.Demon, Moment.Panic), new[] { "¿Cómo es posible?", "¡El señor ha caído!", "¡Retirada al abismo!" } },
            { (Voice.Demon, Moment.AllyDown), new[] { "¡Pagarás con tu alma!", "Insolente...", "¡Lo vengaré!" } },
            { (Voice.Demon, Moment.Hurt), new[] { "¡Gusano!", "¡Cómo te atreves!", "¡Ngh!" } },
            // ---------------------------------------------------------------- beasts: only growls and howls (no *stage directions*)
            { (Voice.Beast, Moment.Spot), new[] { "¡Grrr!", "¡Grraaah!", "¡Rrrr...!" } },
            { (Voice.Beast, Moment.CallPack), new[] { "¡Auuuuu!", "¡Auuu, auuu!", "¡Grraaah!" } },
            { (Voice.Beast, Moment.Plan), new[] { "¡Grrr...!", "¡Rrrr!", "¡Auuu!" } },
            { (Voice.Beast, Moment.Answer), new[] { "¡Grr!", "¡Auu!", "¡Rrr!" } },
            { (Voice.Beast, Moment.Wait), new[] { "Grrr...", "Rrrr...", "Ffff..." } },
            { (Voice.Beast, Moment.Opportunist), new[] { "¡Grraaah!", "¡Rrraah!", "¡Grrau!" } },
            { (Voice.Beast, Moment.Finish), new[] { "¡Grraaah!", "¡Auuuuu!", "¡Rrrr!" } },
            { (Voice.Beast, Moment.Retreat), new[] { "¡Caiii!", "¡Yip, yip!", "¡Aiii!" } },
            { (Voice.Beast, Moment.Panic), new[] { "¡Caiii, caiii!", "¡Auuu...!", "¡Yiiip!" } },
            { (Voice.Beast, Moment.AllyDown), new[] { "¡Auuuuuu!", "¡Grrr!", "¡Grraaah!" } },
            { (Voice.Beast, Moment.Hurt), new[] { "¡Yip!", "¡Caii!", "¡Grr!" } },
        };

        /// <summary>The voice of an enemy from its type (and its kind as a fallback).</summary>
        public static Voice VoiceOf(EnemyController e)
        {
            string t = e.typeId ?? ""; if (BeastDB.Is(t)) return BeastDB.Get(t).tier == 6 ? Voice.Undead : t.StartsWith("Orco") || t.StartsWith("Berserker") ? Voice.Orc : t.StartsWith("Caballero") || t.StartsWith("Descomp") ? Voice.Undead : Voice.Beast;
            if (t.StartsWith("Goblin") || t.StartsWith("Imp")) return t.StartsWith("Imp") ? Voice.Demon : Voice.Goblin;
            if (t.StartsWith("Orc") || t.StartsWith("Shield") || t.StartsWith("DarkSpear")) return Voice.Orc;
            if (t.StartsWith("Skeleton") || t.StartsWith("Crypt") || t.StartsWith("Buried") || t.StartsWith("Reaper") || t.StartsWith("Knight")
                || t.StartsWith("Cursed") || t.StartsWith("Funeral") || t.StartsWith("Scythe")) return Voice.Undead;
            if (t.StartsWith("Demon") || t.StartsWith("Invocador")) return Voice.Demon;
            if (t.Contains("Wolf") || t.StartsWith("Werewolf") || t.StartsWith("Hell") || t.StartsWith("Bat") || t.StartsWith("Slime")
                || t.StartsWith("Blood") || t.StartsWith("Maw") || t.StartsWith("Tentacle") || t.StartsWith("Minotaur") || t.StartsWith("Lava")
                || t.StartsWith("Fire") || t.StartsWith("Flame") || t.StartsWith("Eye")) return Voice.Beast;
            return e.kind == EnemyKind.Orc ? Voice.Orc : e.kind == EnemyKind.Demon ? Voice.Demon : Voice.Beast;
        }

        /// <summary>Says a line for that moment if the battlefield is not already talking. urgent ignores the global pause
        /// (used for answers in a conversation and panics). Returns whether it spoke.</summary>
        public static bool Say(EnemyController e, Moment m, float chance = 1f, bool urgent = false)
        {
            if (e == null || e.ally || e.health.IsDead || e.Hidden) return false;
            if (Random.value > chance) return false;
            // on Earth they keep their plans to themselves (user, 2026-12-25): no orders, no calls, no "now!"
            if ((m == Moment.Plan || m == Moment.Answer || m == Moment.Wait || m == Moment.Opportunist || m == Moment.CallPack) && !HellDimension.Contains(e.transform.position)) return false;
            float now = Time.time;
            if (!urgent && now < _nextAny) return false;
            if (_nextOf.TryGetValue(e.TacticId, out float mine) && now < mine) return false;
            if (!Lines.TryGetValue((VoiceOf(e), m), out var pool) || pool.Length == 0) return false;
            string line = pool[Random.Range(0, pool.Length)];
            UIRoot.Say(e.transform, line, 2.2f, e.rank != EnemyRank.Normal ? Leader : Red);
            _nextAny = now + Random.Range(2.2f, 3.5f);
            _nextOf[e.TacticId] = now + Random.Range(7f, 11f);
            if (_nextOf.Count > 200) _nextOf.Clear();
            return true;
        }

        /// <summary>A short exchange: the leader (or the toughest one) gives the plan, another answers a moment later.</summary>
        public static void Plan(EnemyController leader, EnemyController other, MonoBehaviour host)
        {
            if (leader == null || other == null || leader == other) return;
            if (!Say(leader, Moment.Plan)) return;
            host.StartCoroutine(AnswerLater(other));
        }

        static System.Collections.IEnumerator AnswerLater(EnemyController other)
        {
            yield return new WaitForSeconds(0.9f);
            Say(other, Moment.Answer, 1f, true);
        }
    }
}
