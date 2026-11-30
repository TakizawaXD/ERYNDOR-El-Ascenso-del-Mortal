using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The souls of the bosses of the Earth (2026-11-28). Every boss of the world leaves its soul when it falls;
    /// with all of them the altar of Monte Ceniza opens the gate to Hell, where the Devil waits.</summary>
    public static class Souls
    {
        public struct Boss { public string flag, name, soul; }

        /// <summary>The bosses of the Earth, in the order the story meets them.</summary>
        public static readonly Boss[] Earth =
        {
            new Boss { flag = "boss_I", name = "El Invocador", soul = "ALMA DEL INVOCADOR" },
            new Boss { flag = "boss_K", name = "Gorgrak el Caudillo", soul = "ALMA DE GORGRAK" },
            new Boss { flag = "boss_Q", name = "La Madre de Sangre", soul = "ALMA DE LA MADRE DE SANGRE" },
            new Boss { flag = "boss_F", name = "El Coloso de Escarcha", soul = "ALMA DEL COLOSO" },
        };

        public const string HellOpenFlag = "hell_open", HellEnteredFlag = "hell_entered", DevilFlag = "boss_D";

        public static string SoulFlag(string bossFlag) => "soul_" + bossFlag;
        public static bool Has(PlayerState s, Boss b) => s.Has(SoulFlag(b.flag)) || s.Has(b.flag);
        public static int Count(PlayerState s) => Earth.Count(b => Has(s, b));
        public static int Total => Earth.Length;
        public static bool All(PlayerState s) => Count(s) >= Total;
        public static string Missing(PlayerState s) => string.Join(", ", Earth.Where(b => !Has(s, b)).Select(b => b.name));

        /// <summary>A boss of the Earth fell: its soul is yours. Returns true when it was one.</summary>
        public static bool OnBossDown(string bossFlag)
        {
            var s = GameManager.State;
            var b = Earth.FirstOrDefault(x => x.flag == bossFlag);
            if (string.IsNullOrEmpty(b.flag) || s.Has(SoulFlag(bossFlag))) return false;
            s.Set(SoulFlag(bossFlag));
            int n = Count(s);
            var p = PlayerController.Current;
            if (p) { Fx.Spawn(FxKind.Summon, p.Body, 120, 10f); Fx.Spawn(FxKind.Sparkle, p.Body); }
            Sfx.Play("summon");
            UIRoot.Toast($"OBTIENES EL {b.soul}  ·  ALMAS {n}/{Total}", 3.2f);
            Quests.Refresh();
            return true;
        }
    }
}
