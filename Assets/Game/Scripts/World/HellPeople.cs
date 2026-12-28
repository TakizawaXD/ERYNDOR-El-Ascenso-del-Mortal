using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The people of Hell (2026-12-25): the demon merchant who only takes souls, the smith of the abyss, and the damned who
    /// still have something to ask. All of them are the demons of the game with other colours (Tools/ArtGen2/hell_art.py, person()).</summary>
    public class HellPerson : Interactable
    {
        public static readonly List<HellPerson> All = new List<HellPerson>();
        public string id; public bool cheap; Sprite[] _art; SpriteRenderer _sr; float _ph;
        class Who { public string name, job; public string[] lines; }
        static readonly Dictionary<string, Who> People = new Dictionary<string, Who>
        {
            ["mercader"] = new Who { name = "Malacoda", job = "Mercader de almas", lines = new[] { "Las monedas de arriba aquí se funden. Tráeme almas: pesan menos y no hacen preguntas.", "Garantía de por vida. De la tuya, no de la mía.", "El Diablo me compra las velas. Imagínate cuánto le asusta la oscuridad." } },
            ["herrero"] = new Who { name = "Ferrán el Quemado", job = "Herrero del abismo", lines = new[] { "En vida hice diez espadas para diez reyes. Bajé con ellas.", "El hierro del abismo no se dobla: se convence.", "Tú trae el metal. El fuego lo pone la casa." } },
            ["virgilia"] = new Who { name = "Virgilia", job = "Guía de los que bajan", lines = new[] { "He acompañado a muchos hasta aquí abajo. A subir, a ninguno. Todavía.", "Las piedras frías son tu casa. Lo demás solo te tolera.", "Hay tres gigantes. Mientras uno siga en pie, la última puerta no se abre." } },
            ["soldado"] = new Who { name = "Soldado sin nombre", job = "Del ejército del general", lines = new[] { "Nos ordenó cargar contra el Diablo. Llevamos trescientos años cargando.", "Si oyes el cuerno, no obedezcas. Yo aún no he podido." } },
            ["jardinera"] = new Who { name = "Proserpina", job = "Jardinera del bosque calcinado", lines = new[] { "Todo el mundo cree que aquí no crece nada. Todo el mundo pisa sin mirar.", "La flor de ceniza solo se abre si alguien pasa cerca. Es tímida, no malvada." } },
            ["sepulturero"] = new Who { name = "Caronte Chico", job = "Sepulturero", lines = new[] { "Entierro a los que ya estaban enterrados. Es un oficio estable.", "Las jaulas no son mías. Yo cierro tumbas, no abro prisiones. Tú, en cambio..." } },
            ["nino"] = new Who { name = "Niño de la campanilla", job = "Perdido en Dite", lines = new[] { "Mi madre dijo que esperara en la plaza. Ya he contado hasta el último número.", "¿Arriba sigue habiendo lluvia?" } },
            ["capitan"] = new Who { name = "Capitana Elsa", job = "Última guardia", lines = new[] { "Quedamos una lanza y yo. La lanza se queja menos.", "Vienen en tres oleadas. Siempre tres. El Infierno es muy ordenado." } },
        };
        public static string NameOf(string id) => People.TryGetValue(id, out var w) ? w.name.ToUpperInvariant() : id;
        protected override bool Cullable => true;

        public static HellPerson Spawn(Transform root, string id, Vector2 at, bool cheap)
        {
            var go = new GameObject("HellNpc_" + id); go.transform.SetParent(root, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot; var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.9f, 0.45f); bc.offset = new Vector2(0, 0.25f);
            var p = go.AddComponent<HellPerson>(); p.id = id; p.cheap = cheap; p.promptHeight = 2.4f; p._sr = sr; p._art = PackFx.Frames("HellFx/" + id); p._ph = at.x; if (p._art.Length > 0) sr.sprite = p._art[0];
            LightGlow.Attach(go.transform, new Vector2(0, 1.2f), 2.6f, id == "herrero" || id == "mercader" ? new Color(1f, 0.6f, 0.3f) : new Color(0.55f, 0.85f, 1f), 0.55f, true);
            if (id == "herrero") { var f = PackFx.Frames("HellFx/forja"); if (f.Length > 0) { var fr = CastleKeeps.Put(root, f[0], at + new Vector2(3.6f, 0.2f), new Vector2(4f, 1.2f), 0.6f); fr.name = "HellForge"; var an = fr.gameObject.AddComponent<SpriteAnim>(); an.frames = f; an.fps = 8; an.loop = true; an.destroyAtEnd = false; LightGlow.Attach(fr.transform, new Vector2(0, 1.4f), 4f, new Color(1f, 0.5f, 0.15f), 0.9f, true); } }
            return p;
        }
        /// <summary>A soul that asks for help (the event).</summary>
        public static HellPerson Soul(Transform root, Vector2 at) { var p = Spawn(root, "alma", at, false); p.name = "LostSoul"; p.transform.localScale = Vector3.one * 1.5f; return p; }

        void Awake() => All.Add(this); void OnDestroy() => All.Remove(this);
        protected override void Update() { base.Update(); if (_art == null || _art.Length == 0) return; _sr.sprite = _art[Mathf.FloorToInt(Time.time * 6f + _ph) % _art.Length]; var p = PlayerController.Current; if (p) _sr.flipX = p.transform.position.x < transform.position.x - 0.3f; }

        // ------------------------------------------------------------ talking
        string Line(Who w) => w.lines[(GameManager.State.day + GameManager.State.kills / 7) % w.lines.Length];
        void Say(string text, params (string, Action)[] o) { var w = People[id]; WorldUI.TalkZoom = 1; WorldUI.Talk(_art, w.name, w.job, text, o.Select(x => x.Item1).ToArray(), o.Select(x => x.Item2).ToArray()); }
        public override void Interact(PlayerController p)
        {
            if (id == "alma") { WorldUI.Choice("Alma perdida", "«No los dejes acercarse... Llévame contigo, no peso nada».", new[] { "Voy a ayudarte" }, new Action[] { WorldUI.CloseAll }); return; }
            GameManager.State.Set("hell_met_" + id); Main();
        }
        void Main()
        {
            var o = new List<(string, Action)>(); var w = People[id]; var s = GameManager.State;
            foreach (var q in HellQuests.Of(id))
            {
                if (q.Paid(s)) continue; if (!s.Has(q.On)) { if (q.needs != null && !q.needs(s)) continue; var qq = q; o.Add(("¿Qué necesitas?", () => Say(qq.ask, ("Cuenta conmigo", () => { HellQuests.Accept(qq); WorldUI.CloseAll(); UIRoot.TitleCard("NUEVA MISIÓN: " + qq.title, qq.what); }), ("Ahora no", Main)))); break; }
                if (q.bring != null && s.InBag(q.bring) >= q.goal) { var qq = q; o.Add(($"Entregar {q.goal} de {CraftDB.Get(q.bring).name.ToLowerInvariant()}", () => { HellQuests.Deliver(qq); Say(qq.done, ("Adiós", WorldUI.CloseAll)); })); break; }
                o.Add(("Sobre lo que te pedí", () => Say(q.what.Substring(0, 1) + q.what.Substring(1).ToLowerInvariant() + $" ({Mathf.Min(q.Count(s), q.goal)}/{q.goal})", ("Sigo en ello", WorldUI.CloseAll)))); break;
            }
            if (id == "mercader") { o.Add(("Comprar con almas", () => Souls(0))); o.Add(("Vender", () => WorldUI.OpenTrade(WorldUI.TradeMode.Sell, ""))); }
            if (id == "herrero") { o.Add(("Forjar un arma infernal", () => Forge(0))); o.Add(("Protección contra el clima", Wear)); o.Add(("Fundir un lingote", Smelt)); o.Add(("Mejorar o reparar", () => WorldUI.OpenTrade(WorldUI.TradeMode.Upgrade, ""))); }
            if (id == "virgilia") o.Add(("¿Qué me falta por ver?", Hint)); if (id == "capitan" && HellDimension.Now == HellDimension.Event.None) o.Add(("Que vengan", () => { WorldUI.CloseAll(); HellDimension.Begin(HellDimension.Event.Invasion); }));
            if (PathHints.Warns(id)) o.Add((PathHints.AskAbyss, () => Say(PathHints.NotToAbyss(s, id), ("Lo tendré en cuenta", Main))));
            o.Add(("Adiós", WorldUI.CloseAll)); Say(Line(w), o.ToArray());
        }

        void Hint()
        {
            var s = GameManager.State; int reg = "ABCDIJHEFKNMG".Count(HellDimension.Known), st = HellDimension.Stones.Count(x => s.Has("hell_ws_" + x.id)), sec = s.flags.Count(f => f.StartsWith("hell_secret_")), v = s.flags.Count(f => f.StartsWith("hell_vault_"));
            Say($"Has pisado {reg} de 13 regiones y despertado {st} de 13 piedras. Gigantes caídos: {HellDimension.GiantsDown} de 3. Jaulas abiertas: {HellCage.Open(s)} de 12. Muros huecos: {sec} de 3. Cámaras con llave: {v} de 2.", ("Gracias", WorldUI.CloseAll));
        }

        // ------------------------------------------------------------ the soul shop
        public static readonly (string id, int n, int souls)[] Stock = { ("pocion_ignifuga", 2, 1), ("medicina", 3, 1), ("pocion_ascua", 1, 2), ("hierro_abismo", 2, 2), ("cristal_demonio", 1, 3), ("elixir", 1, 3), ("obsidiana", 3, 1), ("lingote_infernal", 1, 5), ("toldo", 2, 1), ("eq_mascara_gas", 1, 4), ("eq_capa_ceniza", 1, 4), ("eq_amuleto", 1, 9) };
        int Cost(int souls) => cheap ? Mathf.Max(1, souls / 2) : souls;
        void Souls(int page)
        {
            var s = GameManager.State; var o = new List<(string, Action)>();
            for (int i = page * 4; i < Mathf.Min(Stock.Length, page * 4 + 4); i++) { var it = Stock[i]; o.Add(($"{it.n} × {CraftDB.Get(it.id).name} ({Cost(it.souls)} alma{(Cost(it.souls) == 1 ? "" : "s")})", () => { Buy(it.id, it.n, Cost(it.souls)); Souls(page); })); }
            int last = (Stock.Length - 1) / 4; o.Add((page < last ? "Ver más" : "Volver al principio", () => Souls(page < last ? page + 1 : 0))); o.Add(("Atrás", Main)); Say($"Llevas {s.InBag("alma_perdida")} almas. {(cheap ? "Voy de paso: hoy, a mitad de precio." : "Sin rebajas.")}", o.ToArray());
        }
        public static bool Buy(string id, int n, int souls)
        {
            var s = GameManager.State; if (id.StartsWith("eq_") && s.InBag(id) > 0) { UIRoot.Toast("YA TIENES UNO: ÚSALO DESDE LA BOLSA", 1.8f); Sfx.Play("error", 0.6f); return false; } if (s.Room(id) < n) { Pickup.SayFull(); Sfx.Play("error", 0.6f); return false; } if (!s.Consume("alma_perdida", souls, false)) { Sfx.Play("error", 0.6f); UIRoot.Toast("NO TIENES BASTANTES ALMAS", 1.8f); return false; }
            s.Give(id, n); Sfx.Play("coin", 0.8f); UIRoot.MatToast(CraftDB.Get(id), n, 0); return true;
        }

        // ------------------------------------------------------------ the forge of the abyss
        public class Work { public string item; public int ingots, souls, coins; public (string id, int n)[] mats; }
        public static readonly Work[] Works =
        {
            new Work { item = "inf_espada", ingots = 4, souls = 4, coins = 600, mats = new[] { ("cristal_demonio", 3) } }, new Work { item = "inf_hacha", ingots = 5, souls = 4, coins = 700, mats = new[] { ("corazon_magma", 1) } },
            new Work { item = "inf_lanza", ingots = 4, souls = 4, coins = 600, mats = new[] { ("cuerno_demonio", 6) } }, new Work { item = "inf_daga", ingots = 3, souls = 3, coins = 500, mats = new[] { ("flor_ceniza", 6) } },
            new Work { item = "inf_arco", ingots = 3, souls = 4, coins = 600, mats = new[] { ("escama_dragon", 2) } }, new Work { item = "inf_baston", ingots = 3, souls = 6, coins = 600, mats = new[] { ("cristal_demonio", 6) } },
            new Work { item = "inf_armadura", ingots = 6, souls = 6, coins = 900, mats = new[] { ("escama_dragon", 3) } },
        };
        /// <summary>What he makes against the weather: it goes to the bag and is put on by using it.</summary>
        public static readonly Work[] Gear =
        {
            new Work { item = "eq_casco_magma", ingots = 2, souls = 2, coins = 250, mats = new[] { ("obsidiana", 5) } }, new Work { item = "eq_botas_volcan", ingots = 2, souls = 2, coins = 220, mats = new[] { ("obsidiana", 4) } },
            new Work { item = "eq_escudo_termico", ingots = 2, souls = 3, coins = 280, mats = new[] { ("cristal_demonio", 3) } }, new Work { item = "eq_orbe_frio", ingots = 1, souls = 3, coins = 300, mats = new[] { ("cristal_demonio", 4) } },
        };
        static bool Has(string item) => GameManager.State.Owns(item) || GameManager.State.InBag(item) > 0; static string TitleOf(string item) => ItemDB.Get(item)?.name ?? CraftDB.Get(item)?.name ?? item;
        void Wear() { var o = new List<(string, Action)>(); foreach (var w in Gear) o.Add((TitleOf(w.item) + (Has(w.item) ? " (ya es tuyo)" : ""), () => Say($"{TitleOf(w.item)}: {HellGear.Get(w.item).what}. Necesito {Needs(w)}.", ("Forjar", () => { if (Make(w)) WorldUI.CloseAll(); else Say("Te falta algo, o ya tienes uno.", ("Atrás", Wear)); }), ("Atrás", Wear)))); o.Add(("Atrás", Main)); Say("El cielo de aquí mata más que los demonios. Esto ayuda.", o.ToArray()); }
        static string Needs(Work w) => $"{w.ingots} lingotes, " + string.Join(", ", w.mats.Select(m => $"{m.n} de {CraftDB.Get(m.id).name.ToLowerInvariant()}")) + $", {w.souls} almas y {w.coins} monedas";
        void Forge(int page)
        {
            var o = new List<(string, Action)>(); for (int i = page * 4; i < Mathf.Min(Works.Length, page * 4 + 4); i++) { var w = Works[i]; var it = ItemDB.Get(w.item); o.Add((it.name + (GameManager.State.Owns(w.item) ? " (ya es tuya)" : ""), () => Offer(w, page))); }
            o.Add((page == 0 ? "Ver más" : "Volver al principio", () => Forge(1 - page))); o.Add(("Atrás", Main)); Say("Siete piezas. No hago otras y no hago dos iguales.", o.ToArray());
        }
        void Offer(Work w, int page) { var it = ItemDB.Get(w.item); Say($"{it.name}. {it.desc} Necesito {Needs(w)}.", ("Forjar", () => { if (Make(w)) WorldUI.CloseAll(); else Say("Te falta algo. Cuenta otra vez, despacio.", ("Atrás", () => Forge(page))); }), ("Atrás", () => Forge(page))); }
        public static bool Make(Work w)
        {
            var s = GameManager.State; if (Has(w.item) || (w.item.StartsWith("eq_") && s.Room(w.item) < 1) || s.coins < w.coins || s.InBag("lingote_infernal") < w.ingots || s.InBag("alma_perdida") < w.souls || w.mats.Any(m => s.InBag(m.id) < m.n)) { Sfx.Play("error", 0.6f); return false; }
            s.coins -= w.coins; s.Consume("lingote_infernal", w.ingots, false); s.Consume("alma_perdida", w.souls, false); foreach (var m in w.mats) s.Consume(m.id, m.n, false); if (w.item.StartsWith("eq_")) { s.Give(w.item, 1); s.Set("hell_gear"); } else { s.AddItem(w.item); s.Set("hell_forged"); } var p = PlayerController.Current;
            if (p) { Motes.Burst((Vector2)p.transform.position + Vector2.up, new Color(1f, 0.6f, 0.2f), 30, 3.5f); CameraFollow.Shake(0.3f, 0.07f); } Sfx.Play("anvil", 1f); UIRoot.TitleCard(TitleOf(w.item).ToUpperInvariant(), w.item.StartsWith("eq_") ? "ÚSALO DESDE LA BOLSA PARA PONÉRTELO" : "FORJADA EN EL ABISMO: EQUÍPALA EN EL INVENTARIO"); Quests.Refresh(); GameManager.AutoSave(); return true;
        }
        void Smelt()
        {
            var s = GameManager.State; if (s.InBag("hierro_abismo") >= 2 && s.InBag("azufre") >= 1 && s.Room("lingote_infernal") > 0) { s.Consume("hierro_abismo", 2, false); s.Consume("azufre", 1, false); s.Give("lingote_infernal", 1); Sfx.Play("anvil", 0.8f); UIRoot.MatToast(CraftDB.Get("lingote_infernal"), 1, 0); }
            Say($"Dos de hierro del abismo y uno de azufre por lingote. Te quedan {s.InBag("hierro_abismo")} y {s.InBag("azufre")}. Lingotes: {s.InBag("lingote_infernal")}.", ("Fundir otro", Smelt), ("Atrás", Main));
        }
    }
}
