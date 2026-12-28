using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The album as a book: a page per kind, the list on the left and the picture on the right.</summary>
    public partial class WorldUI
    {
        Book _album;
        public static bool AlbumOpen => _i != null && _i._album != null && _i._album.panel.gameObject.activeSelf;

        public static void OpenAlbum(int page = 0)
        {
            var ui = I; Album.Check();
            ui._album.tab = page; ui._album.sel = 0; ui._album.list.scroll = 0;
            Open(ui._album.panel); ui._album.opened = Time.unscaledTime; ui.RefreshAlbum();
        }

        void RefreshAlbum()
        {
            var b = _album; if (!b.panel.gameObject.activeSelf) return;            // choosing a row may have closed it
            var s = GameManager.State; b.tab = Mathf.Clamp(b.tab, 0, Album.Pages.Length - 1);
            var cards = Album.Page(b.tab); int found = Album.Found(s, b.tab); bool ends = b.tab == 4;
            b.title.text = $"Álbum {found}/{cards.Count}"; b.tabs.text = "← " + Album.Pages[b.tab] + " →";
            b.rows = cards.Select(c =>
            {
                int n = c.n(s); bool got = n > 0;
                return new Row
                {
                    icon = got ? c.art : null, bigIcon = got ? c.art : null, name = got ? c.name : "???", color = got ? UIRoot.Cream : Soft, right = got && n > 1 ? "x" + n : "",
                    title = got ? c.name : ends ? "Final sin ver" : "Sin descubrir", titleColor = got ? GoldC : Soft, sub = got ? "En tu álbum" : "Pista",
                    body = got ? c.about : c.clue, desc = s.Has("album_" + b.tab) ? "Página completa" : $"Al llegar a {Album.Goal(b.tab)}: {Album.Prizes(b.tab)} monedas y 2 puntos de atributo",
                    hint = "↑↓ elegir · ←→ página · Esc salir",
                };
            }).ToList();
            if (ends && Endings.Pending(s)) b.rows.Insert(0, new Row { name = "Elegir tu final", color = GoldC, title = "El trono vacío", titleColor = GoldC, body = "El Diablo ha caído y aún no has decidido qué pasa después.", act = () => Endings.Offer(GameManager.Victory), hint = "Enter: decidir" });
            if (ends && Ascension.Ready) b.rows.Insert(0, new Row { name = "Partida nueva +" + (Ascension.Cycle + 1), color = GoldC, title = "Partida nueva +", titleColor = GoldC, body = "La historia otra vez, con el mismo héroe y la misma base, en un mundo más duro.", act = () => Ascension.Ask(null), hint = "Enter: empezar" });
            ShowBook(b); b.coins.text = ""; Head(b);
        }

        void AlbumInput() => BookInput(_album, Album.Pages.Length, RefreshAlbum);
    }
}
