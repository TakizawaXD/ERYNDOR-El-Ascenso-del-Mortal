using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The album (v2.0, key Y): every fish, plant, enemy, animal and ending, with its picture once you have found it
    /// and a clue until then. A full page gives a prize.</summary>
    public static class Album
    {
        public class Card { public string id, name, clue, about; public Sprite art; public System.Func<PlayerState, int> n; }
        public static readonly string[] Pages = { "Peces", "Plantas", "Enemigos", "Animales", "Finales" };
        static readonly int[] Prize = { 1500, 1200, 5000, 6000, 8000 };
        static readonly Dictionary<int, List<Card>> _cards = new Dictionary<int, List<Card>>();

        public static void Note(string kind, string id)
        {
            var s = GameManager.State; if (s == null || string.IsNullOrEmpty(id)) return;
            string key = kind + ":" + id; bool first = PlayerState.CountIn(s.album, key) == 0; PlayerState.AddTo(s.album, key, 1);
            if (first) { var c = All.FirstOrDefault(x => x.id == key); if (c != null) UIRoot.Toast("NUEVO EN EL ÁLBUM: " + c.name.ToUpperInvariant(), 2f); Check(); }
        }

        static IEnumerable<Card> All { get { for (int i = 0; i < Pages.Length; i++) foreach (var c in Page(i)) yield return c; } }
        static Card Thing(string kind, string id, string name, Sprite art, string clue, string about) => new Card { id = kind + ":" + id, name = name, art = art, clue = clue, about = about, n = s => PlayerState.CountIn(s.album, kind + ":" + id) };

        public static List<Card> Page(int page)
        {
            if (_cards.TryGetValue(page, out var have) && have.Count > 0) return have;
            var l = new List<Card>(); _cards[page] = l;
            switch (page)
            {
                case 0:
                    foreach (var f in Homestead.Fish)
                    {
                        string where = f == "pez_dorado" ? "En cualquier agua, con mucha suerte." : f == "pez_hielo" ? "En las aguas de las tierras frías." : f == "pez_magma" ? "En los lagos de las tierras quemadas." : f == "anguila" ? "De noche, o en la ciénaga." : "En ríos y lagos, de día.";
                        l.Add(Thing("pez", f, CraftDB.Get(f)?.name ?? f, HomeArt.Icon(f), where, where));
                    }
                    break;
                case 1:
                    void P(string id, string name, string where) => l.Add(Thing("planta", id, name, HomeArt.One("planta_" + id), where, where));
                    P("bayas", "Arbusto de bayas", "En los prados y en el frío."); P("frambuesa", "Frambueso", "En los prados."); P("girasol", "Girasol", "En los prados."); P("amapola", "Amapola", "En los prados.");
                    P("lavanda", "Lavanda", "En los prados."); P("rosal", "Rosal silvestre", "En los prados."); P("helecho", "Helecho", "En las tierras oscuras."); P("seta_gigante", "Seta gigante", "En las tierras oscuras.");
                    P("espino", "Espino", "En tierras duras: desierto, ceniza y nieve."); P("cactus", "Cactus", "En el desierto."); P("escarcha", "Flor de escarcha", "En las tierras frías.");
                    P("flor_cerezo", "Cerezo enano", "Solo en primavera."); P("manzanilla", "Manzanilla", "Solo en verano."); P("hoja_ambar", "Arce ámbar", "Solo en otoño."); P("muerdago", "Muérdago", "Solo en invierno.");
                    foreach (var c in Homestead.Crops) l.Add(Thing("cultivo", c.id, c.name, HomeArt.Icon(c.id), "Siémbralo y coséchalo en tu huerto.", "De tu propio huerto."));
                    break;
                case 2:
                    var a = GameAssets.I; if (a == null || a.enemyPrefabs == null) break;
                    foreach (var g in a.enemyPrefabs)
                    {
                        var e = g ? g.GetComponent<EnemyController>() : null; if (e == null || e.isBoss || string.IsNullOrEmpty(e.typeId) || l.Exists(x => x.id == "foe:" + e.typeId)) continue;
                        string id = e.typeId; var sr = g.GetComponentInChildren<SpriteRenderer>(true);
                        l.Add(new Card { id = "foe:" + id, name = UIRoot.Pretty(e.displayName), art = sr ? sr.sprite : null, clue = "Aún no lo has derrotado.",
                            about = $"Vida {e.maxHP} y daño {e.damage} de base.{BeastDB.Tale(id)} {SpeciesDB.Tale(id)}", n = s => PlayerState.CountIn(s.huntKills, id) });
                    }
                    break;
                case 3:
                    foreach (var d in ExoticPets.All) { var art = SouthLands.Art("Pets/" + d.id + "_anim_24x24"); l.Add(new Card { id = "pet:" + d.id, name = d.name, art = art.Length > 0 ? art[0] : null, clue = "En el puesto de mascotas.", about = d.gift + ".", n = s => s.pets.Contains(d.id) ? 1 : 0 }); }
                    foreach (var d in Mount.All) { var art = SouthLands.Art("Pets/" + d.id + "_mount_anim_48x40"); l.Add(new Card { id = "mount:" + d.id, name = d.name, art = art.Length > 0 ? art[0] : null, clue = "Montura. En el puesto de mascotas.", about = d.gift + ".", n = s => s.mounts.Contains(d.id) ? 1 : 0 }); }
                    break;
                case 4:
                    foreach (var d in Endings.All) l.Add(new Card { id = "end:" + d.id, name = d.name, art = MapIcons.Get(MapIcons.Icon.Dot), clue = d.need, about = d.tale, n = s => s.endings.Contains(d.id) ? 1 : 0 });
                    break;
            }
            return l;
        }

        public static int Found(PlayerState s, int page) => Page(page).Count(c => c.n(s) > 0);
        /// <summary>Eight of every ten enemies are enough (some only live in far corners); the other pages want them all.</summary>
        public static int Goal(int page) => page == 2 ? Mathf.CeilToInt(Page(page).Count * 0.8f) : Page(page).Count;
        public static int Prizes(int page) => Prize[page];

        /// <summary>Pays the pages that are complete.</summary>
        public static void Check()
        {
            var s = GameManager.State; if (s == null) return;
            for (int i = 0; i < Pages.Length; i++)
            {
                if (Page(i).Count == 0 || Found(s, i) < Goal(i) || !s.Set("album_" + i)) continue;
                s.coins += Prize[i]; s.attrPoints += 2; Sfx.Jingle("levelup");
                UIRoot.TitleCard("PÁGINA COMPLETA: " + Pages[i].ToUpperInvariant(), $"+{Prize[i]} MONEDAS Y 2 PUNTOS DE ATRIBUTO"); GameManager.AutoSave(false, true);
            }
        }
    }
}
