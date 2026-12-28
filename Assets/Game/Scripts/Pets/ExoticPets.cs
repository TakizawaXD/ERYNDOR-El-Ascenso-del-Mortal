using UnityEngine;

namespace WoodsGame
{
    /// <summary>The exotic companions the pet shops sell (v2.0). They cost a fortune and each one helps in its own way.
    /// One walks with you (PlayerState.pet) next to your cat; the ones you own are in PlayerState.pets.</summary>
    public static class ExoticPets
    {
        public class Def { public string id, name, gift; public int price, level; public float speed = 5.6f; public bool flies; }

        public static readonly Def[] All =
        {
            new Def { id = "perro", name = "Perro de caza", price = 1500, level = 1, gift = "Muerde a tus enemigos y desentierra comida" },
            new Def { id = "cerdito", name = "Mini pig", price = 2000, level = 3, speed = 5.2f, gift = "Hoza la tierra y encuentra bayas y setas" },
            new Def { id = "zorro", name = "Zorro rojo", price = 2500, level = 5, gift = "Olfatea monedas: +20% de oro y a veces trae más" },
            new Def { id = "buho", name = "Búho sabio", price = 4000, level = 10, flies = true, gift = "+12% de experiencia y luz en la noche" },
            new Def { id = "lobo_blanco", name = "Lobo blanco", price = 7500, level = 18, speed = 6.2f, gift = "Un cazador feroz: el triple de daño que un perro" },
            new Def { id = "hada", name = "Hada del claro", price = 12000, level = 25, flies = true, gift = "Te cura poco a poco durante todo el viaje" },
            new Def { id = "dragoncito", name = "Cría de dragón", price = 25000, level = 35, flies = true, gift = "Escupe fuego: quema enemigos y también el bosque" },
        };

        public static Def Get(string id) { foreach (var d in All) if (d.id == id) return d; return null; }
        public static string Active => GameManager.State != null ? GameManager.State.pet : "";
        public static float CoinMul => Active == "zorro" ? 1.2f : 1f;
        public static float XpMul => Active == "buho" ? 1.12f : 1f;

        public static void OpenShop()
        {
            var s = GameManager.State; int n = All.Length;
            var opts = new string[n + 2]; var acts = new System.Action[n + 2];
            for (int i = 0; i < n; i++)
            {
                var d = All[i];
                opts[i] = d.name + (s.pets.Contains(d.id) ? (s.pet == d.id ? " · contigo" : " · tuyo") : " · " + d.price + " monedas");
                acts[i] = () => Detail(d);
            }
            opts[n] = "Monturas..."; acts[n] = Mount.OpenShop;
            opts[n + 1] = "Volver"; acts[n + 1] = WorldUI.CloseAll;
            WorldUI.Choice("Tienda de mascotas", $"Animales raros traídos de todo el reino. No son baratos.\nTienes {s.coins} monedas.", opts, acts);
        }

        static void Detail(Def d)
        {
            var s = GameManager.State; bool own = s.pets.Contains(d.id);
            var art = SouthLands.Art("Pets/" + d.id + "_anim_24x24");
            string act = own ? (s.pet == d.id ? "Que descanse en casa" : "Que venga conmigo") : "Comprar por " + d.price;
            WorldUI.Choice(d.name, d.gift + (own ? "." : $".\nPrecio: {d.price} monedas (tienes {s.coins}). Pide nivel {d.level}."), new[] { act, "Volver" }, new System.Action[]
            {
                () =>
                {
                    if (!own)
                    {
                        if (s.level < d.level) { Sfx.Play("cancel", 0.6f); UIRoot.Toast("NECESITAS NIVEL " + d.level + " PARA CUIDARLO", 2f); return; }
                        if (s.coins < d.price) { Sfx.Play("cancel", 0.6f); UIRoot.Toast("TE FALTAN " + (d.price - s.coins) + " MONEDAS", 2f); return; }
                        s.coins -= d.price; s.pets.Add(d.id); Sfx.Play("victory", 0.6f);
                        UIRoot.TitleCard(d.name.ToUpperInvariant(), "UN NUEVO COMPAÑERO SE UNE A TI");
                    }
                    s.pet = own && s.pet == d.id ? "" : d.id;
                    GameManager.AutoSave(false, true); WorldUI.CloseAll();
                },
                OpenShop,
            }, art.Length > 0 ? art[0] : null);
        }
    }
}
