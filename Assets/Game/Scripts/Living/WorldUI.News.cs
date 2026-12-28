using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The world's gazette (key O, or from the missions): news, calendar with the forecast, towns, factions, rumours, finds.</summary>
    public partial class WorldUI
    {
        Book _news; static readonly string[] NewsTabs = { "Noticias", "Calendario", "Pueblos", "Facciones", "Rumores", "Hallazgos" };
        public static bool NewsOpen => _i != null && _i._news != null && _i._news.panel.gameObject.activeSelf;
        public static void OpenNews(int page = 0) { var ui = I; ui._news.tab = page; ui._news.sel = 0; ui._news.list.scroll = 0; Open(ui._news.panel); ui._news.opened = Time.unscaledTime; ui.RefreshNews(); }

        static readonly Color NewsGood = new Color(0.6f, 0.9f, 0.55f), NewsBad = new Color(1f, 0.5f, 0.45f);
        static Color KindColor(string k) => k == "victoria" || k == "fiesta" || k == "paz" || k == "obra" ? NewsGood : k == "guerra" || k == "ataque" || k == "luto" || k == "escasez" || k == "sequia" ? NewsBad : k == "ayuda" ? GoldC : UIRoot.Cream;
        static string Ago(float h) => h < 1.5f ? "ahora" : h < 24 ? $"hace {Mathf.RoundToInt(h)} h" : $"hace {Mathf.RoundToInt(h / 24)} d";
        static string Cut(string t, int n) => t.Length <= n ? t : t.Substring(0, n - 1).TrimEnd() + ".";
        static readonly Dictionary<string, (string word, MapIcons.Icon icon)> Kinds = new Dictionary<string, (string, MapIcons.Icon)>
        {
            ["comercio"] = ("Comercio", MapIcons.Icon.Shop), ["ayuda"] = ("Ayuda", MapIcons.Icon.Quest), ["fiesta"] = ("Fiesta", MapIcons.Icon.Fire), ["victoria"] = ("Victoria", MapIcons.Icon.Ready), ["paz"] = ("Paz", MapIcons.Icon.Ready),
            ["guerra"] = ("Guerra", MapIcons.Icon.Enemy), ["ataque"] = ("Ataque", MapIcons.Icon.Enemy), ["tropas"] = ("Tropas", MapIcons.Icon.Elite), ["disputa"] = ("Disputa", MapIcons.Icon.Elite), ["luto"] = ("Luto", MapIcons.Icon.Soul), ["escasez"] = ("Escasez", MapIcons.Icon.Chest),
            ["sequia"] = ("Sequía", MapIcons.Icon.Chest), ["obra"] = ("Obra", MapIcons.Icon.Built), ["vida"] = ("Vecinos", MapIcons.Icon.Npc),
        };
        static MapIcons.Icon KindIcon(string k) => Kinds.TryGetValue(k, out var x) ? x.icon : MapIcons.Icon.Dot;
        /// <summary>A headline that fits its row: what it is about and where.</summary>
        static string Head(NewsItem n) => Cut((Kinds.TryGetValue(n.kind, out var x) ? x.word : "Noticia") + " · " + (n.town == "" ? "Los reinos" : WorldSim.NameOf(n.town)), 26);
        static string StateWord(TownState s) => s.state == "asedio" ? "Bajo ataque" : s.state == "fiesta" ? "De fiesta" : s.state == "victoria" ? "Celebra una victoria" : s.state == "luto" ? "De luto" : s.mood > 70 ? "Próspero" : s.mood > 45 ? "Tranquilo" : "Pasa apuros";

        void RefreshNews()
        {
            var b = _news; if (!b.panel.gameObject.activeSelf) return; var l = WorldSim.Life; var s = GameManager.State; b.tab = Mathf.Clamp(b.tab, 0, NewsTabs.Length - 1);
            b.title.text = "Gaceta"; b.tabs.text = $"{NewsTabs[b.tab]} · {b.tab + 1} de {NewsTabs.Length}"; const string keys = "Flechas: elegir y pasar página · Esc: salir"; var rows = new List<Row>();
            if (l != null) switch (b.tab)
            {
                case 0: foreach (var n in l.news) rows.Add(new Row { name = Head(n), icon = MapIcons.Get(KindIcon(n.kind)), bigIcon = MapIcons.Get(KindIcon(n.kind)), color = KindColor(n.kind), title = n.town == "" ? "Los reinos" : WorldSim.NameOf(n.town), titleColor = KindColor(n.kind), sub = Ago(l.hour - n.at), body = n.text }); break;
                case 1:
                    var here = WorldSim.Nearest(PlayerController.Current.transform.position);
                    for (int d = s.day; d < s.day + Seasons.DaysEach * 4; d++)
                    {
                        var sn = RegionSky.SeasonOf(d); var fests = Festivals.All.Where(f => Festivals.On(f.town, d) == f).ToList(); string sky = RegionSky.Names[(int)RegionSky.At(here.region, d, 0)]; bool near = d < s.day + 3;
                        rows.Add(new Row { icon = MapIcons.Get(fests.Count > 0 ? MapIcons.Icon.Fire : MapIcons.Icon.Bed), bigIcon = MapIcons.Get(fests.Count > 0 ? MapIcons.Icon.Fire : MapIcons.Icon.Bed), name = (d == s.day ? "Hoy" : d == s.day + 1 ? "Mañana" : "Día " + d) + " · " + UIRoot.Pretty(Seasons.Names[(int)sn]), color = fests.Count > 0 ? GoldC : UIRoot.Cream, right = near ? sky : "", rightColor = Soft, title = UIRoot.Pretty(Seasons.Names[(int)sn]), sub = "Día " + d,
                            body = (near ? $"Tiempo en {here.name}: {sky}; de noche, {RegionSky.Names[(int)RegionSky.At(here.region, d, 1)]}.\n" : "Aún es pronto para saber qué tiempo hará.\n") + (fests.Count == 0 ? "Sin fiestas." : string.Join("\n", fests.Select(f => $"{f.name}, en {WorldSim.NameOf(f.town)}."))), desc = fests.Count > 0 ? fests[0].line : "" });
                    }
                    break;
                case 2:
                    foreach (var t in WorldSim.Towns)
                    {
                        var q = t.State; var dear = Enumerable.Range(0, WorldSim.GoodN).OrderByDescending(g => WorldSim.PriceOf(t, g)).First(); var cheap = Enumerable.Range(0, WorldSim.GoodN).OrderBy(g => WorldSim.PriceOf(t, g)).First();
                        string market = WorldSim.PriceOf(t, dear) > 1.1f ? $"Falta {WorldSim.Goods[dear]}. " : ""; if (WorldSim.PriceOf(t, cheap) < 0.93f) market += $"Sobra {WorldSim.Goods[cheap]}.";
                        rows.Add(new Row { icon = MapIcons.Get(MapIcons.Icon.Town), bigIcon = MapIcons.Get(MapIcons.Icon.Town), name = Cut(t.name, 22), color = q.state == "asedio" || q.state == "luto" ? NewsBad : UIRoot.Cream, right = q.state == "" ? "" : "!", title = t.name, titleColor = GoldC, sub = StateWord(q),
                            body = $"Ánimo {q.mood:0} · Riqueza {q.wealth:0}\nSeguridad {q.safety:0} · Daños {q.harm:0}\n{(market == "" ? "Mercado en calma." : market)}", desc = $"{Factions.Name(t.faction)}. Le has ayudado {q.helped} {(q.helped == 1 ? "vez" : "veces")}." });
                    }
                    break;
                case 3:
                    foreach (var f in Factions.All)
                    {
                        var q = Factions.Of(f.id); string ally = Factions.AllyOf(f.id);
                        rows.Add(new Row { icon = MapIcons.Get(MapIcons.Icon.Castle), bigIcon = MapIcons.Get(MapIcons.Icon.Castle), name = Cut(f.name, 24), color = Color.Lerp(f.col, Color.white, 0.25f), title = Cut(f.name, 20), titleColor = Color.Lerp(f.col, Color.white, 0.25f), sub = "Contigo: " + Factions.StandingWord(q.standing), body = $"{f.about}\nFuerza {q.power:0}. Ahora quiere: {q.goal.ToLowerInvariant()}.", desc = ally != "" ? "Aliada con " + Factions.Name(ally) + "." : "" });
                    }
                    break;
                case 4: foreach (var i in l.incidents) if (i.known) rows.Add(new Row { icon = MapIcons.Get(MapIcons.Icon.Quest), bigIcon = MapIcons.Get(MapIcons.Icon.Quest), name = IncidentLife.Title(i), color = GoldC, title = IncidentLife.Title(i), titleColor = GoldC, sub = $"Quedan {Mathf.Max(1, Mathf.RoundToInt(i.until - l.hour))} horas", body = IncidentLife.Hint(i), desc = "Está marcado en tu mapa." }); break;
                default: foreach (var f in l.finds) { var x = f.Split('|'); rows.Add(new Row { icon = MapIcons.Get(MapIcons.Icon.Dot), bigIcon = MapIcons.Get(MapIcons.Icon.Dot), name = x[1], title = x[1], titleColor = GoldC, sub = "Día " + x[2], body = "Cerca de " + WorldSim.NameOf(x.Length > 3 ? x[3] : "") + "." }); } break;
            }
            foreach (var r in rows) r.hint = keys; b.rows = rows; ShowBook(b); b.coins.text = b.tab == 5 ? $"{HiddenPlaces.Found}/{HiddenPlaces.Total}" : "";
            if (rows.Count == 0) b.hint.text = b.tab == 4 ? "No has oído ningún rumor: habla con viajeros y vecinos" : b.tab == 5 ? "Hay sitios que ningún mapa marca. Aún no has dado con ninguno" : "Sin novedades · Flechas: página · Esc: salir";
        }
        void NewsInput() => BookInput(_news, NewsTabs.Length, RefreshNews);
    }
}
