using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>People who come to live at your base (v2.0). A base of twelve pieces with a free bed brings a visitor each
    /// morning; if you let them stay, each works at a trade every day and leaves what they made in your chests.</summary>
    public class Settlers : MonoBehaviour
    {
        public const int Max = 6;
        public class Trade { public string id, name, line; public (string mat, int n)[] daily; }
        static (string, int)[] D(params (string, int)[] d) => d;
        public static readonly Trade[] Trades =
        {
            new Trade { id = "granjero", name = "GRANJERO", line = "Cosecho lo maduro y vuelvo a sembrarlo", daily = D() },
            new Trade { id = "lenador", name = "LEÑADOR", line = "Traigo leña y buena madera cada mañana", daily = D(("lena", 6), ("madera_roble", 2)) },
            new Trade { id = "guardia", name = "GUARDIA", line = "Defiendo la base con mi arco en los asedios", daily = D() },
            new Trade { id = "minero", name = "MINERO", line = "Pico piedra y, con suerte, hierro", daily = D(("piedra", 6), ("hierro", 1)) },
            new Trade { id = "cocinero", name = "COCINERO", line = "Dejo comida hecha en la despensa", daily = D(("pan", 1), ("carne_asada", 1)) },
            new Trade { id = "curandero", name = "CURANDERO", line = "Preparo medicinas, y te curo si me hablas", daily = D(("medicina", 1)) },
        };
        static readonly string[] Names = { "Bruna", "Tadeo", "Iria", "Goyo", "Nerea", "Fermín", "Alba", "Ulises", "Marga", "Simón", "Leonor", "Bastián" };

        public static Trade Of(string who) { var id = (who ?? "").Split('|')[0]; foreach (var t in Trades) if (t.id == id) return t; return null; }
        public static string NameOf(string who) { var a = (who ?? "").Split('|'); return a.Length > 1 ? a[1] : "Alguien"; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<Settlers>() == null) { var go = new GameObject("Settlers"); DontDestroyOnLoad(go); go.AddComponent<Settlers>(); } }

        float _next; readonly List<Settler> _here = new List<Settler>();
        public static readonly List<Settler> All = new List<Settler>();

        void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 1f;
            var s = GameManager.State; var wi = WorldInfo.Current; var p = PlayerController.Current;
            if (s == null || p == null || wi == null || !wi.IsWorld || LevelInfo.Current == null) return;
            if (s.settlerDay == 0) s.settlerDay = s.day;
            if (s.day > s.settlerDay) Morning(s);
            Tend(s, p);
        }

        /// <summary>A new day: everyone works, and somebody may be waiting at the door.</summary>
        public static void Morning(PlayerState s)
        {
            int days = Mathf.Clamp(s.day - s.settlerDay, 1, 3); s.settlerDay = s.day;
            var got = new List<ItemStack>(); bool full = false;
            foreach (var who in s.settlers)
            {
                var t = Of(who); if (t == null) continue;
                foreach (var (mat, n) in t.daily) Store(s, mat, n * days, got, ref full);
                if (t.id == "granjero")
                    foreach (var b in s.built)
                        if (b.kind == "huerto" && Homestead.Stage(b) >= 3) { var c = Homestead.CropOf(b.data); if (Store(s, c.id, Homestead.Yield(b), got, ref full)) { b.t = Homestead.Now; Homestead.Sown(b, c.id); s.harvests++; } }
            }
            if (full) UIRoot.Toast("TUS BAÚLES ESTÁN LLENOS: TUS VECINOS NO TIENEN DÓNDE GUARDAR", 3f);
            else if (got.Count > 0)
            {
                var l = new List<string>(); foreach (var g in got) if (l.Count < 4) l.Add($"{CraftDB.Get(g.id).name.ToUpperInvariant()} X{g.n}");
                UIRoot.Toast("TUS VECINOS HAN GUARDADO: " + string.Join(", ", l), 4f);
            }
            if (string.IsNullOrEmpty(s.guest) && HomeBase.Exists && s.settlers.Count < Mathf.Min(Max, HomeBase.Beds))
            {
                foreach (var t in Trades)
                    if (!s.settlers.Exists(w => w.StartsWith(t.id + "|"))) { s.guest = t.id + "|" + Names[(WorldEvents.Seed + s.settlers.Count * 5) % Names.Length]; break; }
                if (s.guest != "") UIRoot.Toast($"{NameOf(s.guest).ToUpperInvariant()} ESPERA EN TU BASE: QUIERE QUEDARSE A VIVIR", 4f);
            }
            GameManager.AutoSave(false, true);
        }

        static bool Store(PlayerState s, string mat, int n, List<ItemStack> got, ref bool full)
        {
            if (CraftDB.Get(mat) == null) return false;
            if (!s.ChestRoom(mat)) { full = true; return false; }
            PlayerState.AddTo(s.stash, mat, n); PlayerState.AddTo(got, mat, n); return true;
        }

        /// <summary>Keeps the right people walking around the base while you are near.</summary>
        void Tend(PlayerState s, PlayerController p)
        {
            _here.RemoveAll(x => x == null);
            bool near = HomeBase.Near(p.transform.position, 34f);
            var want = new List<string>(); if (near) { want.AddRange(s.settlers); if (!string.IsNullOrEmpty(s.guest)) want.Add(s.guest); }
            foreach (var x in _here.ToArray()) if (!want.Contains(x.who)) { _here.Remove(x); Destroy(x.gameObject); }
            foreach (var w in want)
            {
                if (_here.Exists(x => x.who == w)) continue;
                var at = HomeBase.Spot(2f, 8f); if (at == null) continue;
                var n = Settler.Spawn(w, at.Value); if (n != null) _here.Add(n);
            }
        }

        public static void Accept(string who)
        {
            var s = GameManager.State; s.guest = ""; s.settlers.Add(who);
            Sfx.Play("victory", 0.6f); UIRoot.TitleCard(NameOf(who).ToUpperInvariant() + " SE QUEDA", Of(who).name + " · " + s.settlers.Count + " VECINOS EN TU BASE"); GameManager.AutoSave(false, true);
        }
    }
}
