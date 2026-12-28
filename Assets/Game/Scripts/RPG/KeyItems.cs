using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The important things you carry (2026-12-06), shown in the third page of the bag ("CLAVE"): the keys of the
    /// castles and of the world, the trophies of the great bosses you have beaten, and the few tools a hero always has (the
    /// map, the journal). They live in the save as flags: a key is its gate's flag, its name is kept beside it as
    /// "kn:&lt;flag&gt;:&lt;NAME&gt;" when you pick it up.</summary>
    public static class KeyItems
    {
        public struct Entry { public string name, desc, icon; public Color color; }

        static readonly Color KeyCol = new Color32(0xff, 0xd0, 0x5a, 0xff), TrophyCol = new Color32(0xff, 0x8a, 0x5a, 0xff),
                              ToolCol = new Color32(0x9a, 0xd8, 0xff, 0xff), SoulCol = new Color32(0xb8, 0x9a, 0xff, 0xff);

        /// <summary>Remember the name of a key picked up (CastleKey, Chest).</summary>
        public static void NameKey(string flag, string name)
        {
            if (string.IsNullOrEmpty(flag) || string.IsNullOrEmpty(name)) return;
            GameManager.State.Set("kn:" + flag + ":" + name);
        }

        /// <summary>Remember a great boss beaten (its trophy).</summary>
        public static void NameBoss(string flag, string name)
        {
            if (string.IsNullOrEmpty(flag) || string.IsNullOrEmpty(name)) return;
            GameManager.State.Set("kn:" + flag + ":" + name);
        }

        public static List<Entry> For(PlayerState s)
        {
            var list = new List<Entry>();
            if (s == null) return list;
            var names = new Dictionary<string, string>();
            foreach (var f in s.flags)
                if (f.StartsWith("kn:"))
                {
                    int c = f.IndexOf(':', 3);
                    if (c > 3) names[f.Substring(3, c - 3)] = f.Substring(c + 1);
                }
            list.Add(new Entry { name = "Mapa de Eryndor", desc = "El mapa del mundo y de las cuevas. Pulsa M para abrirlo y marca un destino.", icon = "map", color = ToolCol });
            list.Add(new Entry { name = "Diario del héroe", desc = $"Nivel {s.level}, {s.kills} enemigos vencidos, día {s.day}. Tus logros, en el menú de pausa.", icon = "book", color = ToolCol });
            if (s.soul != null && s.soul.Exists)
                list.Add(new Entry { name = "Eco de tu alma", desc = "Tu alma espera donde caíste con tus cosas. Véncela para recuperarlas.", icon = "soul", color = SoulCol });
            var keys = new List<string>(); var bosses = new List<string>();
            foreach (var f in s.flags)
            {
                if (f.StartsWith("ckey_") || f.StartsWith("key_")) keys.Add(f);
                else if (f.StartsWith("boss_")) bosses.Add(f);
            }
            keys.Sort(); bosses.Sort();
            foreach (var k in keys)
            {
                string n = names.TryGetValue(k, out var nm) ? Pretty(nm) : k.StartsWith("ckey_") ? "Llave de castillo" : "Llave antigua";
                list.Add(new Entry { name = n, desc = k.StartsWith("ckey_") ? "Abre una puerta cerrada del castillo donde la encontraste." : "Abre un paso cerrado del mundo.", icon = "key", color = KeyCol });
            }
            foreach (var b in bosses)
            {
                string n = names.TryGetValue(b, out var nm) ? Pretty(nm) : "un señor de Eryndor";
                list.Add(new Entry { name = "Trofeo: " + n, desc = "Prueba de tu victoria sobre " + n + ". Te dio un punto de habilidad.", icon = "crown", color = TrophyCol });
            }
            return list;
        }

        /// <summary>"LLAVE DE HIERRO" -> "Llave de hierro".</summary>
        static string Pretty(string s)
        {
            s = s.Trim().Trim('"');
            if (s.Length == 0) return s;
            string low = s.ToLowerInvariant();
            return char.ToUpperInvariant(low[0]) + low.Substring(1);
        }
    }
}
