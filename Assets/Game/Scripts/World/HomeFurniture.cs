using UnityEngine;

namespace WoodsGame
{
    /// <summary>Furniture that does something (2026-12-07): every room of a house is of use now.
    ///   fireplace, stove: warm yourself and roast the raw meat you carry · cauldron: brew remedies (the crafting list) ·
    ///   forge: improve your gear · weapon rack: repair it · wardrobe, armour stand: change your look ·
    ///   cupboard, crate, sacks: search them once a day for provisions · barrel, kegs: a drink that renews your breath ·
    ///   pew: kneel and pray (life back) · painting: a story of the kingdom.
    /// The busy ones also sound while you are in the room (RoomSound).</summary>
    public class HomeFurniture : Interactable
    {
        public string kind = "";
        public string text = "";

        protected override bool Cullable => true;

        static readonly string[] Pantry = { "racion", "carne_asada", "tela", "madera", "aceite", "hierba", "frasco", "combustible", "antorcha" };

        string Key => MapDB.Key("search", transform.position, gameObject.scene.name);

        public override bool CanInteract
        {
            get
            {
                if (kind == "cupboard" || kind == "crate" || kind == "sacks")
                {
                    var s = GameManager.State;
                    return s != null && !s.Searched(Key);
                }
                return true;
            }
        }

        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            switch (kind)
            {
                case "fireplace": case "stove":
                {
                    Survival.Warmth = 100f;
                    int meat = s.InBag("carne");
                    if (meat > 0 && s.Consume("carne", meat, false))
                    {
                        s.Give("carne_asada", meat);
                        Sfx.Play("craft", 0.7f);
                        UIRoot.Toast($"TE CALIENTAS JUNTO AL FUEGO Y ASAS {meat} DE CARNE", 2.4f);
                    }
                    else UIRoot.Toast("TE CALIENTAS JUNTO AL FUEGO · TRAE CARNE CRUDA Y LA ASARÁS AQUÍ", 2.4f);
                    Sfx.Play("fire_ignite", 0.5f);
                    Fx.Spawn(FxKind.Sparkle, p.Body);
                    break;
                }
                case "cauldron": WorldUI.OpenCraft(false); break;
                case "forge": WorldUI.OpenTrade(WorldUI.TradeMode.Upgrade, ""); break;
                case "weapon_rack": WorldUI.OpenTrade(WorldUI.TradeMode.Repair, ""); break;
                case "wardrobe": case "armor_stand": WorldUI.OpenCustomize(); break;
                case "barrel": case "kegs":
                    p.RestoreStamina();
                    Sfx.Play("drink");
                    UIRoot.Toast(kind == "kegs" ? "UN TRAGO DE SIDRA · ALIENTO RENOVADO" : "AGUA DEL BARRIL · ALIENTO RENOVADO", 2f);
                    break;
                case "pew":
                    if (p.health.hp < p.health.maxHP) { p.health.Heal(Mathf.Max(2, p.health.maxHP / 3)); Fx.Spawn(FxKind.Heal, p.Body); }
                    Sfx.Play("levelup", 0.5f);
                    UIRoot.Toast("TE ARRODILLAS Y REZAS EN SILENCIO · TUS HERIDAS SE CIERRAN", 2.4f);
                    break;
                case "cupboard": case "crate": case "sacks":
                {
                    s.Search(Key);
                    uint h = (uint)(Key.GetHashCode() ^ (s.day * 7919));
                    string id = Pantry[h % (uint)Pantry.Length];
                    int n = 1 + (int)((h >> 8) % 2);
                    if ((h >> 12) % 4 == 0) { s.coins += 3 + (int)((h >> 16) % 6); Sfx.Play("coin"); UIRoot.Toast("ENCUENTRAS UNAS MONEDAS OLVIDADAS", 2f); }
                    else
                    {
                        Pickup.Grant(PickupKind.Material, id, n, p);
                        Sfx.Play("chest", 0.6f);
                    }
                    break;
                }
                default:
                    if (!string.IsNullOrEmpty(text)) UIRoot.ShowDialog(text);
                    break;
            }
        }
    }

}
