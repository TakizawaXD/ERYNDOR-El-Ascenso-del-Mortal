using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    public enum ItemSlot { Weapon, Bow, Armor }
    // HeavyAxe and Staff were added after None so the numbers of the older kinds never change
    public enum WeaponKind { Sword, Greatsword, Katana, Rapier, Dagger, Spear, Axe, Hammer, Bow, Longbow, Crossbow, None, HeavyAxe, Staff }
    public enum Rarity { Common, Rare, Epic, Legendary }
    public enum Element { None, Fire, Frost, Venom, Holy }

    /// <summary>One weapon or armour. Icons are cells of Assets/Art/UI/Icons/ui_items_16x16.png (Tools/ArtGen2/items.py).</summary>
    public class ItemDef
    {
        public string id, name, desc;
        public ItemSlot slot;
        public WeaponKind kind = WeaponKind.None;
        public Rarity rarity;
        public Element element;
        public int icon, damage, defense, hp, price, pierce, multishot = 1, lifesteal;
        public float crit, speedMod;

        public WeaponStyle Style => WeaponStyle.Of(kind);
        public Color RarityColor => ItemDB.RarityColors[(int)rarity];
        public string RarityName => ItemDB.RarityNames[(int)rarity];
    }

    /// <summary>How each kind of weapon swings: reach, hit radius, timings, effect and heavy-attack multiplier.</summary>
    public struct WeaponStyle
    {
        public float reach, radius, windup, recover, knockback, heavyMul;
        public string fx;         // Assets/Art/Effects/Weapons/fx_<fx>_anim_32x32.png
        public string label;

        public static WeaponStyle Of(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Greatsword: return new WeaponStyle { reach = 0.95f, radius = 1.0f, windup = 0.34f, recover = 0.4f, knockback = 8f, heavyMul = 1.8f, fx = "greatsword", label = "Espadón" };
                case WeaponKind.Katana: return new WeaponStyle { reach = 0.85f, radius = 0.8f, windup = 0.13f, recover = 0.22f, knockback = 4f, heavyMul = 1.5f, fx = "katana", label = "Katana" };
                case WeaponKind.Rapier: return new WeaponStyle { reach = 1.05f, radius = 0.45f, windup = 0.11f, recover = 0.2f, knockback = 3f, heavyMul = 1.4f, fx = "thrust", label = "Estoque" };
                case WeaponKind.Dagger: return new WeaponStyle { reach = 0.55f, radius = 0.55f, windup = 0.08f, recover = 0.17f, knockback = 2.5f, heavyMul = 1.4f, fx = "dagger", label = "Daga" };
                case WeaponKind.Spear: return new WeaponStyle { reach = 1.35f, radius = 0.5f, windup = 0.2f, recover = 0.3f, knockback = 6f, heavyMul = 1.6f, fx = "thrust", label = "Lanza" };
                case WeaponKind.Axe: return new WeaponStyle { reach = 0.8f, radius = 0.9f, windup = 0.28f, recover = 0.34f, knockback = 7f, heavyMul = 1.7f, fx = "axe", label = "Hacha" };
                case WeaponKind.Hammer: return new WeaponStyle { reach = 0.8f, radius = 1.1f, windup = 0.38f, recover = 0.42f, knockback = 11f, heavyMul = 2f, fx = "impact", label = "Martillo" };
                case WeaponKind.HeavyAxe: return new WeaponStyle { reach = 0.95f, radius = 1.15f, windup = 0.42f, recover = 0.45f, knockback = 10f, heavyMul = 2.1f, fx = "axe", label = "Hacha pesada" };
                case WeaponKind.Staff: return new WeaponStyle { reach = 0.85f, radius = 0.7f, windup = 0.22f, recover = 0.3f, knockback = 4f, heavyMul = 1.6f, fx = "magic", label = "Bastón" };
                case WeaponKind.Longbow: return new WeaponStyle { windup = 0.6f, recover = 0.2f, knockback = 5f, label = "Arco largo" };
                case WeaponKind.Crossbow: return new WeaponStyle { windup = 0.7f, recover = 0.25f, knockback = 6f, label = "Ballesta" };
                case WeaponKind.Bow: return new WeaponStyle { windup = 0.42f, recover = 0.2f, knockback = 4f, label = "Arco" };
                default: return new WeaponStyle { reach = 0.75f, radius = 0.75f, windup = 0.2f, recover = 0.3f, knockback = 5f, heavyMul = 1.6f, fx = "sword", label = "Espada" };
            }
        }

        public float ArrowSpeed => label == "Ballesta" ? 16f : label == "Arco largo" ? 14f : 11f;
    }

    public static class ItemDB
    {
        public static readonly string[] RarityNames = { "Común", "Raro", "Épico", "Legendario" };
        public static readonly Color[] RarityColors =
        {
            new Color32(0xd8, 0xd2, 0xc8, 0xff), new Color32(0x5c, 0xb8, 0xff, 0xff), new Color32(0xc3, 0x7a, 0xff, 0xff), new Color32(0xff, 0xb8, 0x3a, 0xff)
        };
        public static readonly string[] ElementNames = { "", "Fuego", "Escarcha", "Veneno", "Sagrado" };

        static ItemDef W(string id, string name, WeaponKind k, Rarity r, int icon, int dmg, int price, float crit = 0, Element e = Element.None, string desc = "") =>
            new ItemDef { id = id, name = name, slot = k >= WeaponKind.Bow && k <= WeaponKind.Crossbow ? ItemSlot.Bow : ItemSlot.Weapon, kind = k, rarity = r, icon = icon, damage = dmg, price = price, crit = crit, element = e, desc = desc };

        static ItemDef A(string id, string name, Rarity r, int icon, int def, int hp, float speed, int price, float crit = 0, string desc = "") =>
            new ItemDef { id = id, name = name, slot = ItemSlot.Armor, rarity = r, icon = icon, defense = def, hp = hp, speedMod = speed, price = price, crit = crit, desc = desc };

        public static readonly ItemDef[] All =
        {
            W("sword_short", "Espada corta", WeaponKind.Sword, Rarity.Common, 0, 0, 15, desc: "Ligera y fiable."),
            W("sword_long", "Espada larga", WeaponKind.Sword, Rarity.Common, 1, 1, 40, desc: "La espada del soldado."),
            W("sword_knight", "Espada del caballero", WeaponKind.Sword, Rarity.Rare, 2, 2, 90, 0.05f, desc: "Forjada en la Ciudadela."),
            W("greatsword", "Espadón", WeaponKind.Greatsword, Rarity.Rare, 3, 4, 120, desc: "Lento, amplio y demoledor."),
            W("katana", "Katana", WeaponKind.Katana, Rarity.Rare, 4, 2, 130, 0.10f, desc: "Cortes rapidísimos."),
            W("katana_moon", "Katana lunar", WeaponKind.Katana, Rarity.Epic, 5, 4, 280, 0.15f, Element.Frost, "Su filo hiela y ralentiza."),
            W("rapier", "Estoque", WeaponKind.Rapier, Rarity.Rare, 6, 1, 110, 0.22f, desc: "Estocadas largas, muchos críticos."),
            W("dagger", "Daga", WeaponKind.Dagger, Rarity.Common, 7, 0, 25, 0.12f, desc: "Corta distancia, gran velocidad."),
            W("dagger_venom", "Daga venenosa", WeaponKind.Dagger, Rarity.Epic, 8, 2, 240, 0.15f, Element.Venom, "Envenena a cada corte."),
            W("spear", "Lanza", WeaponKind.Spear, Rarity.Common, 9, 1, 45, desc: "Mantén a raya a tus enemigos."),
            W("halberd", "Alabarda", WeaponKind.Spear, Rarity.Rare, 10, 3, 130, desc: "Alcance enorme y golpe pesado."),
            W("trident", "Tridente del mar", WeaponKind.Spear, Rarity.Epic, 11, 4, 260, 0.05f, Element.Frost, "Reliquia de la Costa del Puerto."),
            W("axe", "Hacha de guerra", WeaponKind.Axe, Rarity.Common, 12, 2, 50, desc: "Tajos anchos y contundentes."),
            W("axe_frost", "Hacha de escarcha", WeaponKind.Axe, Rarity.Epic, 13, 5, 300, desc: "Hielo de los Picos Nevados.", e: Element.Frost),
            W("hammer", "Martillo de guerra", WeaponKind.Hammer, Rarity.Rare, 14, 4, 140, desc: "Aturde y derriba."),
            W("mace_holy", "Maza sagrada", WeaponKind.Hammer, Rarity.Epic, 15, 6, 460, desc: "Daño x1,5 contra demonios.", e: Element.Holy),
            W("blade_ash", "Hoja de ceniza", WeaponKind.Sword, Rarity.Legendary, 16, 6, 600, 0.10f, Element.Fire, "Arde con el fuego del Monte Ceniza."),
            W("sword_rune", "Espada rúnica", WeaponKind.Katana, Rarity.Legendary, 17, 7, 700, 0.15f, desc: "Cada golpe te devuelve vida."),
            W("heavyaxe", "Hacha de verdugo", WeaponKind.HeavyAxe, Rarity.Rare, 33, 5, 160, desc: "A dos manos: tajos lentos que derriban."),
            W("staff_oak", "Bastón de roble", WeaponKind.Staff, Rarity.Common, 34, 1, 50, desc: "Golpea y lanza saetas mágicas (3.er golpe y K)."),
            W("staff_frost", "Bastón de escarcha", WeaponKind.Staff, Rarity.Epic, 35, 5, 340, 0.05f, Element.Frost, "Sus saetas hielan y ralentizan."),
            // ---- the class lines of the smiths (2026-11-30): five steps of power per class, see ItemDB.ClassLine
            W("sword_steel", "Espada de acero templado", WeaponKind.Sword, Rarity.Rare, 1, 4, 210, desc: "Acero de la Ciudadela, bien equilibrado."),
            W("sword_captain", "Espada del capitán", WeaponKind.Sword, Rarity.Epic, 2, 6, 460, 0.05f, desc: "La llevan los capitanes de la guardia."),
            W("sword_king", "Espada del Rey", WeaponKind.Sword, Rarity.Legendary, 16, 9, 1400, 0.08f, Element.Holy, "Forjada para el primer rey de Aurelith."),
            W("sword_guard", "Espada de la Guardia", WeaponKind.Sword, Rarity.Rare, 2, 4, 220, desc: "Hoja ancha de la guardia real."),
            W("sword_royal", "Espada real", WeaponKind.Sword, Rarity.Epic, 2, 6, 470, 0.04f, desc: "Con el sello del rey en la guarda."),
            W("sword_crown", "Espada de la Corona", WeaponKind.Sword, Rarity.Legendary, 16, 9, 1450, 0.06f, Element.Holy, "Solo la empuña quien protege al reino."),
            W("spear_blessed", "Lanza bendita", WeaponKind.Spear, Rarity.Epic, 10, 6, 450, 0.04f, Element.Holy, "Bendecida en la Capilla. Castiga demonios."),
            W("spear_seraph", "Lanza del serafín", WeaponKind.Spear, Rarity.Legendary, 11, 9, 1400, 0.06f, Element.Holy, "Su punta brilla con luz propia."),
            W("axe_bloody", "Hacha sanguinaria", WeaponKind.Axe, Rarity.Epic, 12, 6, 460, desc: "Cada golpe te devuelve vida."),
            W("axe_doom", "Hacha del juicio", WeaponKind.HeavyAxe, Rarity.Legendary, 13, 10, 1500, desc: "Arde con el fuego de los verdugos.", e: Element.Fire),
            W("sabre", "Sable mercenario", WeaponKind.Sword, Rarity.Rare, 0, 3, 160, 0.08f, desc: "Rápido y barato: el arma del oficio."),
            W("sabre_gold", "Sable de oro", WeaponKind.Sword, Rarity.Epic, 1, 6, 480, 0.10f, desc: "Pagado con el botín de cien contratos."),
            W("sabre_corsair", "Sable del corsario", WeaponKind.Sword, Rarity.Legendary, 16, 9, 1400, 0.12f, Element.Venom, "Su filo envenena. Robado en la Costa."),
            W("staff_ember", "Bastón de brasas", WeaponKind.Staff, Rarity.Rare, 34, 3, 170, desc: "Sus saetas son bolas de fuego que queman.", e: Element.Fire),
            W("staff_arcane", "Bastón arcano", WeaponKind.Staff, Rarity.Epic, 35, 7, 600, 0.06f, desc: "Saetas arcanas mucho más potentes."),
            W("staff_archmage", "Bastón del archimago", WeaponKind.Staff, Rarity.Legendary, 35, 10, 1500, 0.08f, Element.Fire, "Lanza llamaradas que lo queman todo."),
            W("rapier_silver", "Estoque de plata", WeaponKind.Rapier, Rarity.Rare, 6, 3, 220, 0.24f, desc: "Ligero como una pluma."),
            W("rapier_duelist", "Estoque del duelista", WeaponKind.Rapier, Rarity.Epic, 6, 6, 480, 0.28f, desc: "Nunca perdió un duelo."),
            W("rapier_storm", "Estoque de la tormenta", WeaponKind.Rapier, Rarity.Legendary, 6, 9, 1400, 0.30f, Element.Frost, "Hiela al enemigo con cada estocada."),
            W("mace_iron", "Maza de hierro", WeaponKind.Hammer, Rarity.Common, 14, 2, 60, desc: "Sencilla y dura."),
            W("mace_dawn", "Maza del alba", WeaponKind.Hammer, Rarity.Legendary, 15, 9, 1400, 0.05f, Element.Holy, "Brilla como el sol al amanecer."),
            W("dagger_shadow", "Daga de las sombras", WeaponKind.Dagger, Rarity.Epic, 8, 5, 420, 0.20f, desc: "Corta sin hacer ruido."),
            W("katana_steel", "Katana de acero", WeaponKind.Katana, Rarity.Rare, 4, 4, 230, 0.10f, desc: "Plegada mil veces."),
            W("katana_dragon", "Katana del dragón", WeaponKind.Katana, Rarity.Legendary, 17, 10, 1500, 0.15f, Element.Fire, "Ruge como un dragón al cortar."),
            W("bow_storm", "Arco de la tormenta", WeaponKind.Longbow, Rarity.Epic, 21, 6, 620, 0.08f, Element.Frost, "Sus flechas hielan y frenan."),
            W("bow_short", "Arco corto", WeaponKind.Bow, Rarity.Common, 18, 0, 15, desc: "Disparo rápido."),
            W("bow_long", "Arco largo", WeaponKind.Longbow, Rarity.Common, 19, 1, 45, desc: "Flechas más rápidas y potentes."),
            W("crossbow", "Ballesta", WeaponKind.Crossbow, Rarity.Rare, 20, 3, 130, desc: "Los virotes atraviesan a un enemigo."),
            W("bow_elf", "Arco élfico", WeaponKind.Bow, Rarity.Epic, 21, 2, 280, 0.08f, desc: "Dispara tres flechas en abanico."),
            W("bow_bone", "Arco de hueso", WeaponKind.Longbow, Rarity.Rare, 22, 2, 120, 0.15f, desc: "Hecho con huesos de dragón joven."),
            W("bow_dragon", "Arco del dragón", WeaponKind.Longbow, Rarity.Legendary, 23, 8, 1400, 0.10f, Element.Fire, "Dos flechas ígneas por disparo."),
            A("armor_cloth", "Ropa de viaje", Rarity.Common, 24, 0, 0, 0.05f, 10, desc: "Cómoda, no protege mucho."),
            A("armor_leather", "Armadura de cuero", Rarity.Common, 25, 1, 0, 0.02f, 40, desc: "Ligera y flexible."),
            A("armor_chain", "Cota de malla", Rarity.Rare, 26, 2, 2, -0.03f, 100, desc: "Buena defensa sin pesar demasiado."),
            A("armor_plate", "Armadura de placas", Rarity.Rare, 27, 3, 4, -0.08f, 170, desc: "Muy resistente, algo lenta."),
            A("armor_paladin", "Armadura sagrada", Rarity.Epic, 28, 4, 6, -0.05f, 320, desc: "Bendecida en la Capilla."),
            A("armor_shadow", "Armadura sombría", Rarity.Epic, 29, 2, 2, 0.06f, 300, 0.10f, "Para quien ataca desde las sombras."),
            A("armor_ranger", "Capa de montaraz", Rarity.Rare, 30, 1, 2, 0.08f, 120, 0.05f, "Ligera: más velocidad y críticos."),
            A("armor_dragon", "Armadura dracónica", Rarity.Legendary, 31, 5, 8, -0.02f, 750, 0.05f, "Escamas de dragón: casi impenetrable."),
            A("armor_frost", "Coraza de escarcha", Rarity.Epic, 32, 4, 4, -0.04f, 280, desc: "Hielo eterno de los Picos."),
            // the relics of the new game + (Ascension): never in shops or chests, only on the lords of a second story
            // forged in Hell by Ferrán (HellPerson.Works): never found as loot; icon = 500 + place in GameAssets.InfernalIcons
            W("inf_espada", "Juramento del Abismo", WeaponKind.Sword, Rarity.Legendary, 500, 12, 2600, 0.12f, Element.Fire, "Infernal. Prende lo que toca y no pide perdón."),
            W("inf_hacha", "Partecírculos", WeaponKind.HeavyAxe, Rarity.Legendary, 501, 14, 2700, 0.06f, Element.Fire, "Infernal. Cada golpe te devuelve algo de lo que quita."),
            W("inf_lanza", "Tridente de Malacoda", WeaponKind.Spear, Rarity.Legendary, 502, 12, 2600, 0.1f, Element.Fire, "Infernal. Era un tenedor. De un demonio muy grande."),
            W("inf_baston", "Voz de los Condenados", WeaponKind.Staff, Rarity.Legendary, 503, 13, 2600, 0.12f, Element.Fire, "Infernal. Susurra los hechizos antes que tú."),
            W("inf_daga", "Última Palabra", WeaponKind.Dagger, Rarity.Legendary, 504, 9, 2500, 0.28f, Element.Venom, "Infernal. Corta, y luego sigue cortando."),
            W("inf_arco", "Costilla de Ignarath", WeaponKind.Longbow, Rarity.Legendary, 505, 10, 2600, 0.14f, Element.Fire, "Infernal. Dos flechas por disparo, las dos encendidas."),
            A("inf_armadura", "Coraza del Titán", Rarity.Legendary, 506, 7, 12, 0f, 2800, 0.04f, "Infernal. Escamas de dragón sobre hierro del abismo."),
            // of the lords of the Void (VoidLords): only they leave them, and the last prisoner remembers the moulds; icon = 507 + place
            W("vac_arco", "Rama que Recuerda", WeaponKind.Longbow, Rarity.Legendary, 507, 14, 4200, 0.18f, Element.Holy, "Del Vacío. Cada flecha susurra el nombre de a quién va."),
            W("vac_daga", "Segunda Voz", WeaponKind.Dagger, Rarity.Legendary, 508, 13, 4200, 0.34f, Element.Frost, "Del Vacío. Corta una vez. La herida se abre dos."),
            W("vac_hacha", "Pala de Mundos", WeaponKind.HeavyAxe, Rarity.Legendary, 509, 18, 4400, 0.08f, Element.None, "Del Vacío. Ha enterrado cosas más grandes que tú."),
            W("vac_lanza", "Llave del Olvido", WeaponKind.Spear, Rarity.Legendary, 510, 16, 4300, 0.14f, Element.Venom, "Del Vacío. No abre puertas: abre gente."),
            W("vac_baston", "Faro sin Orilla", WeaponKind.Staff, Rarity.Legendary, 511, 17, 4400, 0.16f, Element.Frost, "Del Vacío. Señala siempre hacia donde no hay costa."),
            W("vac_espada", "Nada", WeaponKind.Sword, Rarity.Legendary, 512, 18, 6000, 0.2f, Element.Holy, "Del Vacío. ¿Qué te mató? Nada."),
            W("plus_sword", "Última Promesa", WeaponKind.Sword, Rarity.Legendary, 16, 14, 4000, 0.12f, Element.Holy, "Reliquia. La espada con la que diez reyes juraron no morir."),
            W("plus_katana", "Hilo del Décimo Reloj", WeaponKind.Katana, Rarity.Legendary, 17, 14, 4000, 0.22f, Element.Frost, "Reliquia. Corta antes de que suene."),
            W("plus_axe", "Hambre de Asterión", WeaponKind.HeavyAxe, Rarity.Legendary, 13, 16, 4000, 0.08f, Element.Fire, "Reliquia. Te devuelve vida con cada golpe."),
            W("plus_staff", "Vela del Bibliotecario", WeaponKind.Staff, Rarity.Legendary, 35, 15, 4000, 0.12f, Element.Holy, "Reliquia. Una luz que ya no engaña."),
            W("plus_bow", "Marea Muerta", WeaponKind.Longbow, Rarity.Legendary, 23, 12, 4000, 0.15f, Element.Venom, "Reliquia. Tres flechas por disparo."),
            A("plus_armor", "Manto del Mortal", Rarity.Legendary, 31, 8, 14, 0.04f, 4000, 0.08f, "Reliquia. No protege del final, solo de lo de antes."),
        };

        static Dictionary<string, ItemDef> _byId;

        static ItemDB()
        {
            Get("bow_elf").multishot = 3; Get("bow_dragon").multishot = 2;
            Get("crossbow").pierce = 1; Get("sword_rune").lifesteal = 1; Get("axe_bloody").lifesteal = 1;
            Get("inf_hacha").lifesteal = 1; Get("inf_arco").multishot = 2;
            Get("plus_axe").lifesteal = 2; Get("plus_bow").multishot = 3; Get("plus_bow").pierce = 1;
        }

        public static ItemDef Get(string id)
        {
            if (_byId == null) { _byId = new Dictionary<string, ItemDef>(); foreach (var i in All) _byId[i.id] = i; }
            return id != null && _byId.TryGetValue(id, out var d) ? d : null;
        }

        /// <summary>Random loot of the given rarity range (used by chests, elites, champions and bosses).</summary>
        public static ItemDef Roll(Rarity min, Rarity max)
        {
            var pool = new List<ItemDef>();
            foreach (var i in All) if (!Ascension.IsRelic(i.id) && i.rarity >= min && i.rarity <= max) pool.Add(i);
            return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
        }

        /// <summary>Weighted rarity: higher threat makes better loot more likely.</summary>
        public static Rarity RollRarity(int threat, Rarity floor = Rarity.Common)
        {
            float r = Random.value;
            float leg = 0.01f + threat * 0.006f, epic = 0.07f + threat * 0.015f, rare = 0.3f + threat * 0.02f;
            var res = r < leg ? Rarity.Legendary : r < leg + epic ? Rarity.Epic : r < leg + epic + rare ? Rarity.Rare : Rarity.Common;
            return res < floor ? floor : res;
        }

        /// <summary>What a smith sells to each class (2026-11-30): only what that class can wield, from the weakest to the
        /// strongest (roughly +1, +3, +5, +7 and +9/+10 damage). The village smith keeps the first three steps; the royal smith
        /// of the Ciudadela has them all. Armour is for everybody (ArmorStock).</summary>
        public static readonly Dictionary<string, string[]> ClassLine = new Dictionary<string, string[]>
        {
            { "knight",   new[] { "sword_long", "sword_knight", "sword_steel", "greatsword", "sword_captain", "sword_king" } },
            { "royal",    new[] { "sword_long", "sword_knight", "sword_guard", "sword_royal", "sword_crown" } },
            { "crusader", new[] { "spear", "halberd", "trident", "spear_blessed", "spear_seraph" } },
            { "dark",     new[] { "axe", "heavyaxe", "axe_frost", "axe_bloody", "axe_doom" } },
            { "merc",     new[] { "sword_short", "sabre", "dagger_venom", "sabre_gold", "sabre_corsair" } },
            { "mage",     new[] { "staff_oak", "staff_ember", "staff_frost", "staff_arcane", "staff_archmage" } },
            { "blade",    new[] { "rapier", "rapier_silver", "rapier_duelist", "rapier_storm" } },
            { "paladin",  new[] { "mace_iron", "hammer", "mace_holy", "mace_dawn" } },
            { "ranger",   new[] { "bow_long", "dagger", "bow_bone", "crossbow", "bow_elf", "dagger_venom", "dagger_shadow", "bow_storm", "bow_dragon" } },
            { "samurai",  new[] { "katana", "katana_steel", "katana_moon", "sword_rune", "katana_dragon" } },
        };

        public static readonly string[] ArmorStock = { "armor_leather", "armor_chain", "armor_ranger", "armor_plate", "armor_shadow", "armor_frost", "armor_paladin", "armor_dragon" };

        /// <summary>The stock of a smith for this hero: its class line (the village smith only up to 500 coins) and armour.</summary>
        public static List<ItemDef> ShopFor(PlayerState s, bool royalSmith)
        {
            var list = new List<ItemDef>();
            if (!ClassLine.TryGetValue(s.classId, out var line)) line = ClassLine["knight"];
            foreach (var id in line) { var it = Get(id); if (it != null && s.Class.CanUse(it) && (royalSmith || it.price <= 500)) list.Add(it); }
            foreach (var id in ArmorStock) { var it = Get(id); if (it != null && (royalSmith || it.price <= 350)) list.Add(it); }
            list.Sort((a, b) => a.slot != b.slot ? a.slot.CompareTo(b.slot) : a.price.CompareTo(b.price));
            return list;
        }

        /// <summary>Loot for this hero: 75% of the time something its class can use (chests, the treasures of the dungeons).</summary>
        public static ItemDef RollFor(PlayerState s, Rarity min, Rarity max)
        {
            if (Random.value < 0.75f)
            {
                var pool = new List<ItemDef>();
                foreach (var i in All) if (!Ascension.IsRelic(i.id) && i.rarity >= min && i.rarity <= max && s.Class.CanUse(i) && (i.slot != ItemSlot.Armor || Random.value < 0.35f)) pool.Add(i);
                if (pool.Count > 0) return pool[Random.Range(0, pool.Count)];
            }
            return Roll(min, max);
        }

        public static readonly string[] SmithStock =
            { "sword_long", "sword_knight", "greatsword", "katana", "rapier", "spear", "halberd", "axe", "heavyaxe", "hammer", "staff_oak", "bow_long", "crossbow", "bow_bone", "armor_leather", "armor_chain", "armor_plate", "armor_ranger" };
    }
}
