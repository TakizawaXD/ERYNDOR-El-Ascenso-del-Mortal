using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The loot window of a fallen enemy: the list of what its body carries, with the details of the selected
    /// entry on the right. Enter takes the selected thing; the first row takes everything.</summary>
    public partial class WorldUI
    {
        Book _loot;
        Corpse _corpse;

        public static bool LootOpen => _i != null && _i._loot != null && _i._loot.panel.gameObject.activeSelf;

        public static void OpenLoot(Corpse c)
        {
            var ui = I;
            ui._corpse = c;
            ui._loot.sel = 0; ui._loot.list.scroll = 0;
            Open(ui._loot.panel);
            ui._loot.opened = Time.unscaledTime;
            ui.RefreshLoot();
        }

        void RefreshLoot()
        {
            var b = _loot; var c = _corpse;
            if (c == null || c.loot.Count == 0) { CloseAll(); return; }
            b.title.text = "Saquear"; b.tabs.text = UIRoot.Pretty(c.title);
            b.rows.Clear();
            var p = PlayerController.Current;
            if (c.loot.Count > 1)
                b.rows.Add(new Row
                {
                    name = "Tomar todo", right = c.loot.Count + "", rightColor = UIRoot.Cream, color = GoldC,
                    title = "Tomar todo", titleColor = GoldC, sub = c.loot.Count + " cosas",
                    body = string.Join("\n", c.loot.Take(5).Select(l => "· " + l.Name + (l.n > 1 ? " x" + l.n : ""))) + (c.loot.Count > 5 ? "\n…" : ""),
                    hint = "Enter tomar todo · Esc salir",
                    act = () => c.TakeAll(p),
                });
            foreach (var l in c.loot)
            {
                var e = l;
                var r = new Row { name = e.Name, right = "x" + e.n, rightColor = UIRoot.Cream, hint = "Enter tomar · Esc salir", act = () => c.Take(e, p) };
                var a = GameAssets.I;
                switch (e.kind)
                {
                    case PickupKind.Coin:
                        r.icon = a ? a.coin : null; r.right = "+" + Pickup.CoinValue(1) * e.n; r.rightColor = GoldC;
                        r.title = "Monedas"; r.sub = "Oro del enemigo"; break;
                    case PickupKind.Arrows:
                        r.icon = a ? a.arrows : null; r.title = "Flechas"; r.sub = "Para el arco"; break;
                    case PickupKind.Item:
                    {
                        var it = ItemDB.Get(e.id);
                        r.icon = Ii(it); r.bigIcon = IiL(it); r.right = "";
                        if (it != null)
                        {
                            r.color = it.RarityColor; r.title = it.name; r.titleColor = it.RarityColor;
                            r.sub = it.RarityName; r.desc = it.desc;
                            if (GameManager.State.Owns(it.id)) r.body = "Ya lo tienes: se cambia por monedas.";
                        }
                        break;
                    }
                    default:
                    {
                        var m = CraftDB.Get(e.id);
                        r.icon = Mi(m); r.title = m?.name ?? e.id; r.sub = "Material"; r.desc = m?.desc ?? "";
                        if (m != null) r.body = "En la bolsa: " + GameManager.State.InBag(e.id) + "/" + m.BagCap;
                        break;
                    }
                }
                b.rows.Add(r);
            }
            ShowBook(b);
        }

        void LootInput()
        {
            if (_corpse == null) { CloseAll(); return; }
            BookInput(_loot, 1, RefreshLoot);
        }
    }
}
