using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The way to the mission you follow (v2.0): its line in the HUD with distance and direction, the golden arrow in
    /// the world when you have set no pin of your own, its mark on the map, and the list of missions with their tales
    /// (journal, Enter).</summary>
    public static class QuestGuide
    {
        static readonly Dictionary<string, Vector2> Bosses = new Dictionary<string, Vector2>();
        static UnityEngine.SceneManagement.Scene _scene;

        /// <summary>Where a boss lives (the cave's boss: its mouth, found by the guide itself).</summary>
        public static Vector2? BossAt(string flag)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (sc != _scene)
            {
                _scene = sc; Bosses.Clear();
                foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!string.IsNullOrEmpty(e.bossFlag)) Bosses[e.bossFlag] = e.transform.position;
            }
            return Bosses.TryGetValue(flag, out var at) ? at : (Vector2?)null;
        }

        public static Vector2? NearestBoard()
        {
            var p = PlayerController.Current; if (p == null) return null;
            Vector2? best = null; float bd = float.MaxValue;
            foreach (var b in JobBoard.Boards)
            { if (!b) continue; float d = Vector2.Distance(b.transform.position, p.transform.position); if (d < bd) { bd = d; best = b.transform.position; } }
            return best;
        }

        static Quests.Quest _cur; static float _next; static Vector2? _target;

        /// <summary>The mission you follow: the one you chose, or the main story.</summary>
        public static Quests.Quest Tracked(PlayerState s)
        {
            var q = Quests.All.Find(x => x.id == s.track);
            bool Mine(Quests.Quest x) => x.Accepted(s) && !x.Rewarded(s) && x.visible(s); if (q != null && Mine(q)) return q;
            return Quests.All.Find(x => x.main && Mine(x)) ?? Quests.All.Find(x => x.chain != null && Mine(x)) ?? Quests.All.Find(Mine);
        }

        public static Vector2? Target
        {
            get
            {
                if (Time.unscaledTime < _next) return _target;
                _next = Time.unscaledTime + 0.4f;
                var s = GameManager.State; var wi = WorldInfo.Current;
                if (s == null || wi == null || !wi.IsWorld) return _target = null;
                _cur = Tracked(s);
                return _target = _cur != null ? _cur.where?.Invoke(s) : Quests.AnyTaken(s) ? null : NearestBoard();      // nothing taken yet: the way to the board
            }
        }

        static readonly string[] Winds = { "ESTE", "NORESTE", "NORTE", "NOROESTE", "OESTE", "SUROESTE", "SUR", "SURESTE" };
        /// <summary>" · 120 pasos al NORESTE" ("" when the mission has no place).</summary>
        public static string Way()
        {
            var t = Target; var p = PlayerController.Current; if (t == null || p == null) return ""; if (Beyond.Contains(p.transform.position) != Beyond.Contains(t.Value)) return " · en otro mundo";
            Vector2 d = t.Value - (Vector2)p.transform.position; if (d.magnitude < 6f) return " · estás aquí";
            int k = Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg / 45f); k = (k % 8 + 8) % 8;
            return $" · {Mathf.RoundToInt(d.magnitude)} pasos al {Winds[k].ToLowerInvariant()}";
        }

        public static void OpenList() => List(0);

        static void List(int page)
        {
            const int per = 6; var s = GameManager.State;
            var open = Quests.Visible(s).Where(q => !q.Rewarded(s)).OrderByDescending(q => q.main).ThenByDescending(q => q.chain != null).ToList();
            var cur = Tracked(s); var opts = new List<string>(); var acts = new List<System.Action>();
            foreach (var q in open.Skip(page * per).Take(per))
            {
                var qq = q; string n = q.goal > 1 ? $" {Mathf.Min(q.progress(s), q.goal)}/{q.goal}" : "";
                opts.Add((q == cur ? "> " : "") + UIRoot.Pretty(q.title) + n); acts.Add(() => Tale(qq, page));
            }
            if (open.Count > per) { opts.Add("Más misiones"); acts.Add(() => List((page + 1) * per < open.Count ? page + 1 : 0)); }
            opts.Add("Gaceta del mundo"); acts.Add(() => WorldUI.OpenNews());
            opts.Add("Álbum"); acts.Add(() => WorldUI.OpenAlbum());
            opts.Add("Cerrar"); acts.Add(WorldUI.CloseAll);
            WorldUI.Choice("Misiones", open.Count == 0 ? "No llevas ninguna misión. Elige una en el tablero de cualquier pueblo." : "Elige una para leer su historia y seguir su camino.", opts.ToArray(), acts.ToArray());
        }

        static void Tale(Quests.Quest q, int page)
        {
            var s = GameManager.State;
            string text = (q.chain != null ? UIRoot.Pretty(q.chain) + "\n" : "") + (string.IsNullOrEmpty(q.lore) ? "" : q.lore + "\n") + UIRoot.Pretty(q.description) + "\nRecompensa: " + UIRoot.Pretty(q.rewardText);
            WorldUI.Choice(UIRoot.Pretty(q.title), text, new[] { "Seguir esta misión", "Volver" }, new System.Action[]
            {
                () => { s.track = q.id; _next = 0; WorldUI.CloseAll(); UIRoot.Toast("SIGUES: " + q.title, 2f); },
                () => List(page),
            });
        }
    }
}
