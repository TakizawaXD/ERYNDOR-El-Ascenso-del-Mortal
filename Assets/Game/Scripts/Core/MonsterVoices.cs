using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Every creature has the throat of its kind (2026-12-26, Tools/GameGen/bestias_voces.py): wolves howl and snarl, bulls snort, insects chitter,
    /// bones rattle, ghosts wail... idle, alert, attack, hurt and die; plus the roar of each great boss. Creatures near the hero also growl on their own.</summary>
    public class MonsterVoices : MonoBehaviour
    {
        // the first key contained in the type id wins: the precise ones go first
        static readonly (string key, string voice, float pitch)[] Map =
        {
            ("LoboColosal", "lobo", .72f), ("LoboSarnoso", "lobo", 1.08f), ("Werewolf", "lobo", .85f), ("Wolf", "lobo", 1f), ("Hellhound", "lobo", .8f), ("Carronera", "buitre", 1f),
            ("PanteraSombra", "felino", 1f), ("Acechador", "felino", .85f), ("Quimera", "felino", .78f), ("Garras", "felino", 1.1f), ("OsoGuerra", "oso", .9f), ("Abominable", "oso", .75f), ("Devorador", "oso", .85f), ("Mamut", "mamut", 1f),
            ("Mino", "toro", .95f), ("Ciervo", "ciervo", 1f), ("Reptil", "reptil", .95f), ("Basilisco", "reptil", .8f), ("Sierpe", "reptil", 1.1f), ("Raptor", "reptil", 1.35f), ("Draco", "dragon", 1f), ("Dragon", "dragon", .8f), ("Tirano", "dragon", .85f), ("Sapo", "rana", 1f),
            ("Escorpion", "insecto", .8f), ("Escarabajo", "insecto", 1f), ("Mantis", "insecto", 1.15f), ("Cangrejo", "insecto", .72f), ("Arana", "insecto", 1.3f), ("Tejedora", "insecto", .9f), ("Cienpies", "insecto", .7f), ("Ciempies", "insecto", .8f), ("Avispa", "avispa", 1f), ("Rata", "rata", 1f), ("Bat", "murcielago", 1f), ("Gusano", "gusano", 1f),
            ("Esqueleto", "hueso", .8f), ("Skeleton", "hueso", 1f), ("FlameSkull", "hueso", 1.25f), ("Calavera", "hueso", .95f), ("Wisp", "espectro", 1.15f), ("Wraith", "espectro", 1f), ("Reaper", "espectro", .8f), ("Espectro", "espectro", .75f), ("Lich", "espectro", .68f), ("Eco", "espectro", .7f), ("Ronin", "caballero", 1f), ("Centinela", "caballero", 1.1f),
            ("Cristal", "cristal", 1f), ("Obsidiana", "cristal", .8f), ("Petrificado", "piedra", 1f), ("GuardianAntiguo", "piedra", .85f), ("FrostColossus", "piedra", .7f), ("Lava", "magma", 1.1f), ("Magma", "magma", 1f), ("Brasas", "magma", .85f), ("Titan", "magma", .75f), ("FireSlug", "limo", .8f),
            ("Micelio", "hongo", 1f), ("Arbol", "hongo", .7f), ("Slime", "limo", 1f), ("Tentacle", "tentaculo", 1f), ("Leviatan", "tentaculo", .7f), ("Maw", "carne", 1.2f), ("TitanCarne", "carne", .7f), ("Aberracion", "carne", .85f), ("Engendro", "carne", 1.2f), ("MilBocas", "carne", .9f), ("Descompuesto", "carne", .95f), ("Blood", "carne", 1.05f), ("Eye", "ojo", 1f), ("Ojo", "ojo", .85f), ("Nucleo", "ojo", .7f),
            ("Goblin", "diablillo", .85f), ("Imp", "diablillo", 1f), ("DemonQueen", "dama", 1f), ("Knight", "caballero", 1f), ("Caballero", "caballero", .9f), ("DarkSpearman", "caballero", 1.05f), ("ShieldBrute", "caballero", .8f), ("General", "caballero", .75f), ("Carcelero", "caballero", .7f), ("Sepulturero", "hueso", .7f),
            ("Orc", "orco", 1f), ("Berserker", "orco", .85f), ("Verdugo", "orco", .75f), ("Demon", "demonio", 1f), ("Devil", "demonio", .8f), ("Warlock", "demonio", 1.15f), ("Cultist", "demonio", 1.3f), ("Summoner", "demonio", 1.1f), ("Invocador", "demonio", 1.1f), ("Nadie", "demonio", .7f), ("Capa", "espectro", .9f), ("Ninja", "caballero", 1.25f), ("Segador", "caballero", 1.1f), ("Reptador", "gusano", 1.2f),
        };
        static readonly Dictionary<string, (string, float)> _known = new Dictionary<string, (string, float)>();

        /// <summary>The kind of throat of a type and how deep it is. ("", 1) = none of its own.</summary>
        public static (string voice, float pitch) Of(string type)
        {
            if (string.IsNullOrEmpty(type)) return ("", 1f); if (_known.TryGetValue(type, out var v)) return v; v = ("", 1f);
            var j = JefeDB.Get(type); if (j != null) v = (j.voice, .72f); else { string id = CaveForms.Base(type); foreach (var (k, voice, p) in Map) if (id.Contains(k)) { v = (voice, CaveForms.Is(type) ? p * .88f : p); break; } }
            return _known[type] = v;
        }

        /// <summary>The voice of a boss as such: its own roar, or the common one.</summary>
        public static void Roar(EnemyController e, float vol = 1f, float pitch = 1f)
        {
            string n = e != null ? "rugido_" + e.typeId : ""; if (e != null && JefeDB.Is(e.typeId) && Sfx.Has(n)) Sfx.Say(n, e.transform.position, vol, pitch); else Sfx.Play("boss_roar", vol);
        }

        float _next;
        /// <summary>Growls heard so far (tests).</summary>
        public static int Growls { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { var go = new GameObject("MonsterVoices"); DontDestroyOnLoad(go); go.AddComponent<MonsterVoices>()._next = 4f; }

        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + Random.Range(2.6f, 6f); var p = PlayerController.Current; if (p == null || GameManager.Paused || p.health.IsDead) return;
            Growl(p.transform.position);
        }
        /// <summary>One creature near this place growls; the closer it is, the more likely.</summary>
        public static bool Growl(Vector2 at)
        {
            EnemyController who = null; float best = 0f;
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.ally || e.Hidden || e.Asleep || e.health.IsDead || Of(e.typeId).voice == "") continue; float d = Vector2.Distance(at, e.transform.position); if (d > 12f) continue;
                float k = Random.value * (13f - d); if (k > best) { best = k; who = e; }
            }
            if (who == null) return false; Growls++; Sfx.Voice(who, "idle", 0.5f); return true;
        }
    }
}
