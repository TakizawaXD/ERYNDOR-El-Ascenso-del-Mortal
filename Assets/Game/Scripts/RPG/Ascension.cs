using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>New game + (v2.0): after an ending the same hero may begin the story again. You keep level, skills, equipment,
    /// coins, animals and your whole base with its people; the bosses, castles, chests and the main story come back, stronger,
    /// in a world with another seed (other dungeons, other signs). Its lords carry six relics that exist nowhere else.</summary>
    public static class Ascension
    {
        public const int Max = 7;
        public static int Cycle => GameManager.State == null ? 0 : Mathf.Clamp(GameManager.State.cycle, 0, Max);
        public static float Life => 1f + 0.45f * Cycle;
        public static int Blow => 3 * Cycle;
        public static float Xp => 1f + 0.35f * Cycle;
        public static bool Ready => GameManager.State != null && !string.IsNullOrEmpty(GameManager.State.ending) && GameManager.State.cycle < Max;

        static readonly string[] Gone = { "boss_", "soul_", "hell_", "trial_", "chest", "quest_m", "quest_c", "acepta_m", "acepta_c", "victory" };

        /// <summary>The same hero at the start of a new story. Nothing you built is touched.</summary>
        public static PlayerState Next(PlayerState old)
        {
            var s = JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(old));
            s.cycle = Mathf.Min(Max, old.cycle + 1); s.ending = "";
            s.flags.RemoveAll(f => f == "quest_s0" || Gone.Any(f.StartsWith));
            s.defeated.Clear(); s.track = ""; s.lastEvent = ""; s.signsTold = false;
            s.worldSeed = (old.worldSeed * 31 + 7919 * s.cycle) % 999983; if (s.worldSeed <= 0) s.worldSeed = 1 + s.cycle;
            s.saveX = s.saveY = s.autoX = s.autoY = s.pinX = s.pinY = -1; s.saveMap = ""; s.map = "";
            s.soul = new LostSoul(); s.hp = s.maxHP; s.hungerSpent = 0;
            return s;
        }

        public static void Ask(System.Action no)
        {
            if (!Ready) { UIRoot.Toast(Cycle >= Max ? "YA HAS LLEGADO AL ÚLTIMO CICLO" : "PRIMERO TERMINA LA HISTORIA", 2f); no?.Invoke(); return; }
            WorldUI.Choice("Partida nueva +" + (Cycle + 1), "Empiezas la historia otra vez con tu nivel, tu equipo, tu dinero, tus animales y tu base con sus vecinos. Vuelven los jefes, los castillos y los cofres, más fuertes, y sus señores guardan reliquias que no existen en otra parte.\nSe guarda una copia de la partida de ahora.",
                new[] { "Empezar de nuevo", "Todavía no" }, new System.Action[] { () => { WorldUI.CloseAll(); GameManager.NewGamePlus(); }, () => { WorldUI.CloseAll(); no?.Invoke(); } });
        }

        // ------------------------------------------------------------ the relics
        public static readonly string[] Relics = { "plus_sword", "plus_katana", "plus_axe", "plus_staff", "plus_bow", "plus_armor" };
        public static bool IsRelic(string id) => id != null && (id.StartsWith("plus_") || id.StartsWith("inf_") || id.StartsWith("vac_"));      // neither is ever found: they are earned

        /// <summary>The next relic for this hero (one he can use first), or null when there are none left.</summary>
        public static ItemDef Relic(PlayerState s)
        {
            if (s == null || s.cycle <= 0) return null;
            var left = Relics.Where(r => !s.Owns(r)).Select(ItemDB.Get).Where(d => d != null).ToList();
            return left.FirstOrDefault(s.Class.CanUse) ?? left.FirstOrDefault();
        }
    }
}
