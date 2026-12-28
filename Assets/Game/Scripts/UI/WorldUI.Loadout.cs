using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The quick bar editor (G, 2026-12-07): choose what Q uses (the healing flask, food, a remedy, a bomb...)
    /// and which learned skill sits on each of the keys 1, 2 and 3.</summary>
    public partial class WorldUI
    {
        public static void OpenLoadout()
        {
            var s = GameManager.State;
            if (s == null) return;
            while (s.abilitySlots.Count < 3) s.abilitySlots.Add("");
            string Skill(int i)
            {
                var d = i < s.abilitySlots.Count ? SkillDB.Get(s.abilitySlots[i]) : null;
                return d != null ? d.name : "(vacía)";
            }
            var opts = new[]
            {
                "Q: " + PlayerController.QuickName(s, s.QuickReady(s.quick) ? s.quick : PlayerState.FlaskQuick),
                "1: " + Skill(0), "2: " + Skill(1), "3: " + Skill(2), "Cerrar",
            };
            var acts = new Action[] { PickQuick, () => PickSkill(0), () => PickSkill(1), () => PickSkill(2), CloseAll };
            Choice("Barra rápida", "Elige qué usa la tecla Q y qué habilidad va en cada tecla 1, 2 y 3. (R cambia el objeto de Q sin abrir este menú.)",
                   opts, acts, GameAssets.I ? GameAssets.I.MatIcon(105) : null);
        }

        static void PickQuick()
        {
            var s = GameManager.State;
            var items = s.QuickItems();
            if (items.Count == 0) { Choice("Tecla Q", "No llevas nada que se pueda usar.", new[] { "Volver" }, new Action[] { OpenLoadout }); return; }
            var opts = new List<string>(); var acts = new List<Action>();
            foreach (var id in items)
            {
                string k = id;
                opts.Add((k == s.quick ? "> " : "") + PlayerController.QuickName(s, k));
                acts.Add(() => { s.quick = k; Sfx.Play("confirm"); UIRoot.Toast("Q: " + PlayerController.QuickName(s, k), 1.4f); OpenLoadout(); });
            }
            opts.Add("Volver"); acts.Add(OpenLoadout);
            Choice("Tecla Q", "¿Qué quieres tener a mano?", opts.ToArray(), acts.ToArray());
        }

        static void PickSkill(int slot)
        {
            var s = GameManager.State;
            var opts = new List<string>(); var acts = new List<Action>();
            foreach (var d in SkillDB.All)
            {
                if (d.kind != SkillKind.Active || s.SkillRank(d.id) == 0) continue;
                var def = d;
                int on = s.abilitySlots.IndexOf(def.id);
                opts.Add(def.name + (on >= 0 ? $" (tecla {on + 1})" : ""));
                acts.Add(() => { s.AssignAbility(def.id, slot); Sfx.Play("confirm"); UIRoot.Toast($"TECLA {slot + 1}: {def.name.ToUpperInvariant()}", 1.4f); OpenLoadout(); });
            }
            if (opts.Count == 0)
            {
                Choice($"Tecla {slot + 1}", "Aún no has aprendido habilidades activas. Ábrelas con H (árbol de habilidades).", new[] { "Volver" }, new Action[] { OpenLoadout });
                return;
            }
            opts.Add("Dejar vacía"); acts.Add(() => { s.abilitySlots[slot] = ""; Sfx.Play("confirm"); OpenLoadout(); });
            opts.Add("Volver"); acts.Add(OpenLoadout);
            Choice($"Tecla {slot + 1}", "¿Qué habilidad quieres en esta tecla?", opts.ToArray(), acts.ToArray());
        }
    }
}
