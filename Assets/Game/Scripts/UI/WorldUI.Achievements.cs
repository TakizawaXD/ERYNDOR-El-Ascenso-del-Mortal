using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The achievements book: one tab per group (Combate, Jefes, Aventura, Oficio, Héroe), the list on the left
    /// (gold when unlocked, grey with the count when not) and the selected one on the right with its progress.</summary>
    public partial class WorldUI
    {
        Book _ach;
        static string[] AchTabs => Achievements.All.Select(d => d.group).Distinct().ToArray();

        public static bool AchievementsOpen => _i != null && _i._ach != null && _i._ach.panel.gameObject.activeSelf;

        public static void OpenAchievements()
        {
            var ui = I;
            Achievements.Refresh();
            ui._ach.sel = 0; ui._ach.list.scroll = 0;
            Open(ui._ach.panel);
            ui._ach.opened = Time.unscaledTime;
            ui.RefreshAchievements();
        }

        static string ProgressBar(int n, int goal)
        {
            const int W = 12;
            int k = goal <= 0 ? 0 : Mathf.Clamp(Mathf.FloorToInt(n * W / (float)goal), 0, W);
            return new string('#', k) + new string('-', W - k);
        }

        void RefreshAchievements()
        {
            var b = _ach; var s = GameManager.State;
            var tabs = AchTabs;
            b.tab = Mathf.Clamp(b.tab, 0, tabs.Length - 1);
            b.title.text = $"Logros {Achievements.Count(s)}/{Achievements.All.Count}";
            b.tabs.text = "← " + tabs[b.tab] + " →";
            b.rows = Achievements.All.Where(d => d.group == tabs[b.tab]).Select(d =>
            {
                bool got = Achievements.Got(s, d.id);
                int n = 0; try { n = Mathf.Min(d.progress(s), d.goal); } catch { }
                return new Row
                {
                    name = d.name, color = got ? GoldC : Soft,
                    right = got ? "+" : d.goal > 1 ? $"{n}/{d.goal}" : "", rightColor = got ? GoldC : Soft,
                    title = d.name, titleColor = got ? GoldC : UIRoot.Cream,
                    sub = got ? "Conseguido" : "Bloqueado",
                    body = d.desc,
                    desc = got ? "" : d.goal > 1 ? $"{ProgressBar(n, d.goal)}  {n}/{d.goal}" : "Aún no",
                    hint = "↑↓ elegir · ←→ grupo · Esc salir",
                };
            }).ToList();
            ShowBook(b);
            b.coins.text = ""; Head(b);
        }

        void AchievementsInput() => BookInput(_ach, AchTabs.Length, RefreshAchievements);
    }
}
