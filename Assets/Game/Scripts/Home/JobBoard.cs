using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The board of trades (v2.0), one in every town: honest work. Take an order, bring what it asks, get paid. Each
    /// trade has its own level (three orders a level) and pays better the more you do it. Four orders a day.</summary>
    public class JobBoard : Interactable
    {
        public const int PerDay = 4;
        protected override bool Cullable => true;
        public static readonly List<JobBoard> Boards = new List<JobBoard>();

        class Trade { public string id, name; public (string mat, int n)[] orders; }
        static readonly Trade[] Trades =
        {
            new Trade { id = "lenador", name = "LEÑADOR", orders = new[] { ("lena", 10), ("madera_roble", 6), ("madera_pino", 6), ("madera_cerezo", 5) } },
            new Trade { id = "pescador", name = "PESCADOR", orders = new[] { ("trucha", 3), ("salmon", 2), ("anguila", 2) } },
            new Trade { id = "granjero", name = "GRANJERO", orders = new[] { ("trigo", 6), ("zanahoria", 6), ("tomate", 6), ("calabaza", 3), ("maiz", 5) } },
            new Trade { id = "minero", name = "MINERO", orders = new[] { ("piedra", 10), ("hierro", 5), ("cristal", 2) } },
            new Trade { id = "cocinero", name = "COCINERO", orders = new[] { ("pan", 2), ("pescado_asado", 2), ("carne_asada", 3), ("sopa_calabaza", 1) } },
        };

        public static int Level(string trade) => 1 + PlayerState.CountIn(GameManager.State.jobs, trade) / 3;

        // ------------------------------------------------------------ the missions (2026-12-28)
        public const string Title = "TABLERO DE MISIONES";
        public override void Interact(PlayerController p) => Menu();

        static void Menu()
        {
            var s = GameManager.State; var open = Quests.OnBoard(s); int mine = Quests.Visible(s).Count(q => !q.Rewarded(s));
            WorldUI.Choice(Title, open.Count == 0 ? "No hay papeles nuevos. Vuelve cuando hayas avanzado." : (Quests.AnyTaken(s) ? "Papeles clavados con prisa. Coge el que quieras." : "Aquí cuelga el pueblo lo que necesita. Coge un papel: nadie te obliga.") + (mine > 0 ? $" Llevas {mine}." : ""),
                new[] { $"Misiones ({open.Count})", "Trabajo del día", "Salir" }, new System.Action[] { () => { if (open.Count == 0) Menu(); else List(0); }, Orders, WorldUI.CloseAll }, HomeArt.One("tablon"));
        }

        static void List(int page)
        {
            const int per = 5; var s = GameManager.State; var open = Quests.OnBoard(s); if (open.Count == 0) { Menu(); return; } if (page * per >= open.Count) page = 0; var o = new List<string>(); var a = new List<System.Action>();
            foreach (var q in open.Skip(page * per).Take(per)) { var qq = q; o.Add(UIRoot.Pretty(q.title) + (q.main ? " · historia" : "")); a.Add(() => Paper(qq, page)); }
            if (open.Count > per) { o.Add("Más papeles"); a.Add(() => List(page + 1)); } o.Add("Volver"); a.Add(Menu);
            WorldUI.Choice(Title, Starters.Over(s) ? "¿Cuál quieres leer?" : "Encargos sencillos, para empezar. ¿Cuál quieres leer?", o.ToArray(), a.ToArray(), HomeArt.One("tablon"));
        }

        static void Paper(Quests.Quest q, int page)
        {
            var s = GameManager.State; bool done = q.Done(s);
            WorldUI.Choice(UIRoot.Pretty(q.title), (string.IsNullOrEmpty(q.lore) ? "" : q.lore + "\n") + UIRoot.Pretty(q.description) + "\nRecompensa: " + UIRoot.Pretty(q.rewardText), new[] { done ? "Ya está hecho: cobrar" : "Aceptar misión", "Dejar el papel" },
                new System.Action[] { () => { WorldUI.CloseAll(); Quests.Accept(q); }, () => List(page) });
        }

        /// <summary>A golden "!" over the board while there is something the hero has not taken.</summary>
        SpriteRenderer _mark; float _look;
        protected override void Update()
        {
            base.Update(); if (Time.time < _look) { if (_mark && _mark.enabled) _mark.transform.localPosition = new Vector3(0, 2.75f + Mathf.Sin(Time.time * 3f) * 0.08f, 0); return; } _look = Time.time + 1f; var a = GameAssets.I; if (!a || !a.promptQuest || GameManager.State == null) return;
            if (!_mark) { var g = new GameObject("Aviso"); g.transform.SetParent(transform, false); _mark = g.AddComponent<SpriteRenderer>(); _mark.sprite = a.promptQuest; _mark.sortingOrder = DayNightLighting.OverlayOrder + 2; } _mark.enabled = Quests.OnBoard(GameManager.State).Count > 0;
        }

        // ------------------------------------------------------------ the trades
        static void Orders()
        {
            var s = GameManager.State;
            if (s.jobDay != s.day) { s.jobDay = s.day; s.jobsToday = 0; }
            var labels = new List<string>(); var acts = new List<System.Action>();
            string text;
            if (Current(s, out var tr, out var mat, out int n, out int pay))
            {
                var m = CraftDB.Get(mat);
                text = $"{tr.name}, NIVEL {Level(tr.id)}. El encargo: {n} de {m.name.ToLowerInvariant()}. Llevas {s.InBag(mat)}. Pago: {pay} monedas.";
                if (s.InBag(mat) >= n) { labels.Add("ENTREGAR"); acts.Add(() => Deliver(s, tr, mat, n, pay)); }
                labels.Add("DEJAR EL ENCARGO"); acts.Add(() => { s.job = ""; UIRoot.Toast("ENCARGO ABANDONADO", 1.4f); });
            }
            else if (s.jobsToday >= PerDay) text = "Hoy ya no quedan encargos. Vuelve mañana.";
            else
            {
                text = $"Trabajo honrado, pago al contado. Encargos que puedes hacer hoy: {PerDay - s.jobsToday}.";
                foreach (var t in Trades)
                {
                    var o = t.orders[(s.day * 7 + s.jobsToday * 3 + t.id.Length) % t.orders.Length]; var d = CraftDB.Get(o.mat); if (d == null) continue;
                    int cash = Mathf.RoundToInt((12 + d.price * o.n * 1.5f) * (1f + 0.12f * (Level(t.id) - 1)));
                    labels.Add($"{t.name}: {o.n} {d.name} · {cash} MONEDAS");
                    var tt = t; acts.Add(() => { s.job = $"{tt.id}|{o.mat}|{o.n}|{cash}"; Sfx.Play("page"); UIRoot.Toast($"ENCARGO: {o.n} DE {d.name.ToUpperInvariant()}", 2.4f); });
                }
            }
            labels.Add("SALIR"); acts.Add(() => { });
            WorldUI.Choice("TRABAJO DEL DÍA", text, labels.ToArray(), acts.ToArray(), HomeArt.Icon("trigo"));
        }

        static bool Current(PlayerState s, out Trade t, out string mat, out int n, out int pay)
        {
            t = null; mat = null; n = pay = 0;
            var a = (s.job ?? "").Split('|'); if (a.Length != 4) return false;
            foreach (var x in Trades) if (x.id == a[0]) t = x;
            mat = a[1];
            return t != null && CraftDB.Get(mat) != null && int.TryParse(a[2], out n) && int.TryParse(a[3], out pay);
        }

        static void Deliver(PlayerState s, Trade t, string mat, int n, int pay)
        {
            if (!s.Consume(mat, n, false)) return;
            int before = Level(t.id);
            s.coins += pay; s.jobsToday++; s.job = ""; PlayerState.AddTo(s.jobs, t.id, 1); s.AddXpSafe(15 + 5 * before);
            Sfx.Play("sell"); UIRoot.Toast(Level(t.id) > before ? $"{t.name}: ¡SUBES A NIVEL {Level(t.id)}! +{pay} MONEDAS" : $"ENCARGO CUMPLIDO: +{pay} MONEDAS", 2.4f);
            GameManager.AutoSave(false, true);
        }

        /// <summary>Puts a board on free ground near the middle of every town.</summary>
        public static void PlaceAll(WorldInfo wi)
        {
            if (FindAnyObjectByType<JobBoard>() != null) return;
            var root = new GameObject("JobBoards").transform; Boards.Clear();
            foreach (var t in MapDB.Places)
            {
                if (t.kind != "town") continue;
                for (int i = 0; i < 160; i++)
                {
                    float a = i * 2.4f, r = 3f + i * 0.09f; Vector2 at = t.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!wi.Walkable(at) || Fishing.Water(at) || Physics2D.OverlapBox(at + Vector2.up * 0.4f, new Vector2(2.6f, 1.6f), 0) != null) continue;
                    var sr = CastleKeeps.Put(root, HomeArt.One("tablon"), at, new Vector2(1.6f, 0.4f), 0.2f);
                    var board = sr.gameObject.AddComponent<JobBoard>(); board.promptHeight = 2.2f; Boards.Add(board);
                    break;
                }
            }
        }
    }
}
