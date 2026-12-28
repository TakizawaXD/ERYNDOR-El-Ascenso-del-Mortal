using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>One spell of the Mago's grimoire. The numbers live in a SkillDef of its own (outside the tree), so it grows
    /// with Inteligencia and Voluntad like every other skill.</summary>
    public class SpellDef
    {
        public string key, name, what; public int mana, level; public bool boon; public Color color; public SkillDef skill;
    }

    /// <summary>The grimoire (2026-12-27): L casts the chosen spell; holding L, or the mouse wheel, turns the page.</summary>
    public static class Spellbook
    {
        const Element None = Element.None, Fire = Element.Fire, Frost = Element.Frost, Venom = Element.Venom;

        public static readonly SpellDef[] All =
        {
            S("rayo", "RAYO EN CADENA", "SALTA ENTRE 5 ENEMIGOS", 7, 1, 0xb8a4ff, 3f, 1.6f),
            S("lanza", "LANZA DE HIELO", "ATRAVIESA Y CONGELA", 6, 1, 0x9ee6ff, 2.5f, 1.8f, 0f, Frost),
            S("llamarada", "LLAMARADA", "UN ABANICO DE FUEGO DELANTE", 7, 1, 0xff8c33, 3.5f, 1.7f, 0.5f, Fire),
            S("piel", "PIEL DE ESCARCHA", "+ARMADURA; QUIEN TE PEGA SE CONGELA", 9, 1, 0x7fd0ff, 20f, 0.5f, 0f, Frost, 15f, true),
            S("viento", "PASO DEL VIENTO", "CORRES MÁS Y RECUPERAS MANÁ", 8, 2, 0x9dffc4, 20f, 0f, 0f, None, 12f, true),
            S("orbes", "ORBES CAZADORES", "3 ORBES QUE PERSIGUEN", 8, 3, 0xff9df0, 5f, 0.95f),
            S("furia", "FURIA ARCANA", "+35% DE DAÑO MÁGICO", 10, 5, 0xff5a6a, 24f, 0f, 0f, None, 12f, true),
            S("espinas", "SENDERO DE ESPINAS", "BROTAN EN FILA Y ENVENENAN", 9, 7, 0x9ce65a, 6f, 1.3f, 0.7f, Venom),
            S("barrera", "BARRERA ARCANA", "PARA LOS PRÓXIMOS 3 GOLPES", 12, 9, 0xffe28a, 26f, 0f, 0f, None, 14f, true),
            S("vortice", "VÓRTICE", "LOS ATRAE Y ESTALLA", 16, 12, 0x8a5cff, 14f, 2.6f, 2f),
        };

        /// <summary>The prayers of the Sacerdotisa (PlayerAbilities.Prayers).</summary>
        public static readonly SpellDef[] Prayers =
        {
            P("luz", "LUZ SANADORA", "TE CURA Y CURA A TUS ALIADOS", 8, 1, 0xfff0a0, 6f, 0f, 0f, None, 0f, Prim.Heal),
            P("castigo_s", "CASTIGO DIVINO", "UN RAYO DE LUZ CAE SOBRE EL ENEMIGO", 6, 1, 0xffd85a, 2.5f, 1.7f, 0f, Element.Holy, 0f, Prim.Zone),
            P("nova_s", "NOVA SAGRADA", "HIERE ALREDEDOR; CADA UNO TE CURA", 8, 1, 0xffe9b0, 5f, 1.3f, 2.2f, Element.Holy, 0f, Prim.Nova),
            P("bendicion", "BENDICIÓN", "+25% DE DAÑO Y +ARMADURA", 9, 2, 0xffc06a, 22f, 0f, 0f, None, 15f, Prim.Buff),
            P("lanza_s", "LANZA DE LUZ", "ATRAVIESA A TODA LA FILA", 7, 3, 0xfff6d0, 3f, 1.8f, 0f, Element.Holy, 0f, Prim.Zone),
            P("santuario", "SANTUARIO", "SUELO SAGRADO: TE CURA Y LOS QUEMA", 12, 5, 0xffe28a, 14f, 0.5f, 2.4f, Element.Holy, 6f, Prim.Zone),
            P("vida", "CADENA DE VIDA", "LES ROBA LA VIDA Y TE LA DA", 10, 7, 0xff8a9a, 7f, 1.3f, 0f, None, 0f, Prim.Zone),
            P("fe", "ESCUDO DE FE", "PARA 3 GOLPES Y TE CURA POCO A POCO", 12, 9, 0x9ee6ff, 26f, 0f, 0f, None, 14f, Prim.Shield),
            P("juicio_s", "JUICIO DEL CIELO", "LUZ SOBRE TODOS LOS QUE VES", 16, 12, 0xfff0a0, 16f, 2.2f, 0f, Element.Holy, 0f, Prim.Zone),
            P("milagro", "MILAGRO", "SI CAES, TE LEVANTAS CON MEDIA VIDA", 18, 15, 0xffffff, 90f, 0f, 0f, None, 30f, Prim.Buff),
        };
        /// <summary>The tricks of the Mercenario (PlayerAbilities.Tricks): here "mana" is stamina.</summary>
        public static readonly SpellDef[] Tricks =
        {
            M("m_dagas", "ABANICO DE DAGAS", "LANZA 7 DAGAS DE UNA VEZ", 14, 1, 0xcfe0ea, 4f, 0.7f, 0f, None),
            M("m_trampa", "CEPO", "ATRAPA Y HIERE AL QUE LO PISA", 14, 1, 0xb8c4cc, 7f, 1.6f, 0f, None),
            M("m_afilar", "PIEDRA DE AFILAR", "+25% DE DAÑO", 16, 1, 0xffb45a, 24f, 0f, 0f, None, 18f, true),
            M("m_veneno", "FRASCO DE VENENO", "DEJA UNA NUBE QUE ENVENENA", 16, 2, 0x8cd84a, 8f, 0.45f, 1.5f, Venom, 4f),
            M("m_espalda", "POR LA ESPALDA", "APARECES DETRÁS Y APUÑALAS", 18, 3, 0xff5a6a, 7f, 2.4f, 0f, None),
            M("m_ron", "TRAGO DE RON", "TE CURA, +ARMADURA Y CORRES MÁS", 14, 5, 0xe0a060, 28f, 0f, 0f, None, 14f, true),
            M("m_bomba", "BOMBA INCENDIARIA", "ESTALLA DONDE CAE Y QUEMA", 22, 7, 0xff7a33, 9f, 2.3f, 1.8f, Fire),
            M("m_soborno", "SOBORNO", "PAGAS Y EL ENEMIGO DEJA DE PELEAR", 10, 9, 0xffe07a, 14f, 0f, 0f, None),
            M("m_contrato", "CONTRATO", "+15% DE DAÑO Y CADA MUERTE PAGA DOBLE", 18, 12, 0xffd040, 40f, 0f, 0f, None, 25f, true),
            M("m_barril", "BARRIL DE PÓLVORA", "GRAN EXPLOSIÓN AL MOMENTO", 30, 15, 0xff4a2a, 18f, 3.6f, 2.8f, Fire),
        };
        /// <summary>Samurái, Espadachina, Caballero (stamina) and Maga (mana): PlayerAbilities.Techniques.</summary>
        public static readonly SpellDef[] Bushido =
        {
            T("samurai", "s_arco", "ARCO SAMURÁI", "UNA FLECHA QUE LOS MANTIENE LEJOS", 0, 1, 0xe9e2d8, 0f, 1f),
            T("samurai", "s_iai", "IAI", "DESENVAINAS Y CRUZAS LA FILA DE UN TAJO", 14, 1, 0xfff0c0, 4f, 1.9f, 0.85f),
            T("samurai", "s_luna", "LUNA CRECIENTE", "UN TAJO QUE VUELA Y LOS ATRAVIESA", 14, 1, 0x9fd8ff, 3.5f, 1.5f),
            T("samurai", "s_calma", "MENTE EN CALMA", "+20% DE DAÑO Y +15% DE CRÍTICOS", 12, 2, 0x9dffc4, 24f, 0f, 0f, 15f, true),
            T("samurai", "s_kiai", "KIAI", "TU GRITO LOS ATURDE Y LOS FRENA", 16, 3, 0xffb45a, 11f, 0.8f, 2.8f),
            T("samurai", "s_tifon", "TIFÓN", "CUATRO GIROS CON LA KATANA", 20, 5, 0xb8e8f0, 8f, 0.8f, 1.7f),
            T("samurai", "s_junco", "GUARDIA DEL JUNCO", "PARA 3 GOLPES Y RESPONDE A CADA UNO", 16, 7, 0xffe28a, 24f, 1.5f, 0f, 14f, true),
            T("samurai", "s_petalos", "TORMENTA DE PÉTALOS", "PÉTALOS DE ACERO QUE PERSIGUEN A UNO", 20, 9, 0xffa8c8, 13f, 0.55f, 1.5f, 4f),
            T("samurai", "s_cien", "CIEN CORTES", "CORTAS A TODOS; LAS HERIDAS SE ABREN A LA VEZ", 28, 12, 0xff5a6a, 18f, 3f),
            T("samurai", "s_ultimo", "ÚLTIMO SAMURÁI", "SI CAES, TE LEVANTAS CON MEDIA VIDA", 24, 15, 0xffffff, 90f, 2f, 0f, 30f, true),
        };
        public static readonly SpellDef[] Fencing =
        {
            T("blade", "b_estocada", "ESTOCADA RELÁMPAGO", "CRUZAS LA FILA EN UN PARPADEO", 11, 1, 0x9deaff, 3f, 1.6f, 0.7f),
            T("blade", "b_punzadas", "MIL PUNZADAS", "OCHO PINCHAZOS EN UN SUSPIRO", 14, 1, 0xf0b8ff, 5f, 0.42f),
            T("blade", "b_vals", "VALS DE ACERO", "+20% DE DAÑO Y CORRES MÁS", 12, 1, 0xffd0e8, 22f, 0f, 0f, 14f, true),
            T("blade", "b_rosa", "ROSA DE ESPINAS", "CORTAS ALREDEDOR Y LOS DEJAS SANGRANDO", 15, 2, 0xff6a8a, 6f, 1.2f, 1.7f),
            T("blade", "b_finta", "FINTA", "SALTAS ATRÁS; TU REFLEJO LOS ATURDE", 12, 3, 0xc8b8ff, 7f, 0.9f, 1.4f),
            T("blade", "b_ojo", "PUNTO DÉBIL", "+30% DE GOLPES CRÍTICOS", 14, 5, 0xffe07a, 26f, 0f, 0f, 12f, true),
            T("blade", "b_viento", "CORTE DE VIENTO", "TRES FILOS QUE VUELAN", 16, 7, 0xa8ffd8, 6f, 0.95f),
            T("blade", "b_guardia", "EN GUARDIA", "PARA 3 GOLPES Y CONTRAATACA", 16, 9, 0xfff0a0, 24f, 1.4f, 0f, 14f, true),
            T("blade", "b_sombras", "BAILE DE SOMBRAS", "APARECES JUNTO A SEIS ENEMIGOS Y LOS CORTAS", 24, 12, 0xb07aff, 14f, 1.7f),
            T("blade", "b_final", "ÚLTIMO ACTO", "UNA ESTOCADA ENORME; PEOR SI YA ESTÁ HERIDO", 30, 15, 0xff4a7a, 18f, 4.6f),
        };
        public static readonly SpellDef[] Chivalry =
        {
            T("knight", "c_carga", "CARGA", "ATROPELLAS A TODA LA FILA", 14, 1, 0xcfe6ff, 5f, 1.4f, 0.95f),
            T("knight", "c_escudo", "ALZAR EL ESCUDO", "PARA 3 GOLPES Y LOS DEVUELVE", 14, 1, 0xffd85a, 22f, 1.2f, 0f, 14f, true),
            T("knight", "c_tajo", "GRAN TAJO", "UN ARCO ENORME QUE ROMPE ESCUDOS", 14, 1, 0xe8f1f4, 4f, 1.6f, 1.5f),
            T("knight", "c_valor", "GRITO DE VALOR", "+20% DE DAÑO Y +ARMADURA", 14, 2, 0xffb45a, 24f, 0f, 0f, 16f, true),
            T("knight", "c_desafio", "DESAFÍO", "LOS TRAES A TI Y LOS ATURDES", 14, 3, 0xff7a5a, 11f, 0.8f),
            T("knight", "c_onda", "ONDA DE ESPADA", "UN TAJO DE LUZ QUE VUELA LEJOS", 16, 5, 0x9fd0ff, 5f, 1.7f),
            T("knight", "c_aire", "SEGUNDO AIRE", "RECUPERAS VIDA Y TODO EL AGUANTE", 0, 7, 0x8af08a, 40f, 0f),
            T("knight", "c_clavada", "ESPADA CLAVADA", "LA TIERRA TIEMBLA CUATRO VECES", 22, 9, 0xe8b26a, 13f, 0.9f, 2.2f),
            T("knight", "c_lluvia", "JUICIO DE ESPADAS", "CAE UNA ESPADA SOBRE CADA ENEMIGO", 28, 12, 0xfff0a0, 17f, 2.3f),
            T("knight", "c_heroe", "HÉROE DEL REINO", "+35% DE DAÑO, +ARMADURA Y CORRES MÁS", 26, 15, 0xffe28a, 45f, 0f, 0f, 16f, true),
        };
        public static readonly SpellDef[] Witchcraft =
        {
            T("mage", "w_estrella", "ESTRELLA FUGAZ", "CAE SOBRE EL ENEMIGO Y ESTALLA", 7, 1, 0xffe07a, 2.8f, 1.7f, 1.1f),
            T("mage", "w_mariposas", "MARIPOSAS", "CINCO MARIPOSAS QUE PERSIGUEN", 7, 1, 0xff9df0, 4f, 0.6f),
            T("mage", "w_beso", "BESO DE LUNA", "TE CURA Y TE DEVUELVE MANÁ", 6, 1, 0xffb8d8, 12f, 0f),
            T("mage", "w_sueno", "POLVO DE SUEÑO", "DUERME A TODO UN GRUPO", 9, 2, 0xb8a8ff, 11f, 0.5f, 1.8f),
            T("mage", "w_reflejos", "REFLEJOS", "3 ESPEJOS PARAN GOLPES Y LOS DEVUELVEN", 10, 3, 0xa8f0ff, 24f, 1.2f, 0f, 14f, true),
            T("mage", "w_rosas", "JARDÍN DE ROSAS", "ROSAS QUE ENVENENAN Y ENREDAN", 11, 5, 0xff6a8a, 10f, 0.45f, 1.9f, 5f),
            T("mage", "w_sapo", "¡SAPO!", "CONVIERTE A UN ENEMIGO EN SAPO", 10, 7, 0x8cd84a, 14f, 0.8f),
            T("mage", "w_luna", "LUNA LLENA", "+30% DE DAÑO Y TE CURA POCO A POCO", 12, 9, 0xe8e0ff, 26f, 0f, 0f, 14f, true),
            T("mage", "w_lluvia", "LLUVIA DE ESTRELLAS", "DOCE ESTRELLAS SOBRE LOS ENEMIGOS", 16, 12, 0xffd85a, 15f, 0.9f, 0.9f),
            T("mage", "w_eclipse", "ECLIPSE", "LES ROBA LA LUZ A TODOS Y TE CURA", 20, 15, 0xb05aff, 20f, 2.5f),
        };
        static SpellDef T(string cls, string key, string name, string what, int cost, int level, int rgb, float cd, float mult, float radius = 0f, float sec = 0f, bool boon = false)
        {
            var d = S(key, name, what, cost, level, rgb, cd, mult, radius, key == "w_rosas" ? Venom : None, sec, boon); d.skill.id = cls + "_g_" + key; if (key is "s_junco" or "b_guardia" or "c_escudo" or "w_reflejos") d.skill.ability.prim = Prim.Shield; return d;
        }

        static SpellDef M(string key, string name, string what, int cost, int level, int rgb, float cd, float mult, float radius, Element el, float sec = 0f, bool boon = false)
        {
            var d = S(key, name, what, cost, level, rgb, cd, mult, radius, el, sec, boon); d.skill.id = "merc_g_" + key.Substring(2); return d;
        }

        static SpellDef P(string key, string name, string what, int mana, int level, int rgb, float cd, float mult, float radius, Element el, float sec, Prim prim)
        {
            var d = S(key, name, what, mana, level, rgb, cd, mult, radius, el, sec, prim == Prim.Buff || prim == Prim.Shield); d.skill.id = "paladin_g_" + key; d.skill.ability.prim = prim; return d;
        }

        /// <summary>The book of his class.</summary>
        public static SpellDef[] BookOf(PlayerState s) => BookOf(s?.Class.figure == KnightClass.Maga ? KnightClass.Maga : s?.classId) ?? All;
        static readonly SpellDef[][] Books = { All, Prayers, Tricks, Bushido, Fencing, Chivalry, Witchcraft };
        /// <summary>Null when that class has none.</summary>
        public static SpellDef[] BookOf(string cls) => cls == "mage" ? All : cls == "paladin" ? Prayers : cls == "merc" ? Tricks : cls == "samurai" ? Bushido : cls == "blade" ? Fencing : cls == "knight" ? Chivalry : cls == KnightClass.Maga ? Witchcraft : null;
        public static string Unit(PlayerState s) => s.UsesMana ? "MANÁ" : "AGUANTE";

        static SpellDef S(string key, string name, string what, int mana, int level, int rgb, float cd, float mult, float radius = 0f, Element el = None, float sec = 0f, bool boon = false)
            => new SpellDef { key = key, name = name, what = what, mana = mana, level = level, boon = boon, color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
                              skill = new SkillDef { id = "mage_g_" + key, name = name, desc = what, kind = SkillKind.Active,
                                                     ability = new AbilityDef { prim = boon ? key == "barrera" ? Prim.Shield : Prim.Buff : Prim.Zone, mult = mult, radius = radius, cd = cd, seconds = sec, element = el, count = 3 } } };

        public static SpellDef Get(string key) { foreach (var b in Books) { var d = System.Array.Find(b, s => s.key == key); if (d != null) return d; } return null; }
        public static bool Known(PlayerState s, SpellDef d) => s != null && s.Class.HasBook && s.level >= d.level && System.Array.IndexOf(BookOf(s), d) >= 0;
        /// <summary>The spell on the L key.</summary>
        public static SpellDef Current(PlayerState s) { var d = Get(s.spell); return d != null && Known(s, d) ? d : BookOf(s)[0]; }

        /// <summary>Turns the page to the next (or the last) spell he knows.</summary>
        public static SpellDef Turn(PlayerState s, int step)
        {
            var book = BookOf(s); int i = System.Array.IndexOf(book, Current(s));
            do i = (i + step + book.Length) % book.Length; while (!Known(s, book[i]));
            s.spell = book[i].key; return book[i];
        }
    }

    public partial class PlayerAbilities
    {
        // ---- the Mago's own blessings: they last side by side
        readonly Dictionary<string, float> _boons = new Dictionary<string, float>();
        public static bool Boon(string key) => Current != null && Current._boons.TryGetValue(key, out var t) && Time.time < t;
        public static float BoonLeft(string key) => Boon(key) ? Current._boons[key] - Time.time : 0f;
        static float BoonDamage => Boon("furia") || Boon("c_heroe") ? 1.35f : Boon("w_luna") ? 1.3f : Boon("s_calma") || Boon("b_vals") || Boon("c_valor") ? 1.2f : Boon("bendicion") ? 1.25f : (Boon("m_afilar") ? 1.25f : 1f) * (Boon("m_contrato") ? 1.15f : 1f);
        static int BoonArmor => Boon("piel") || Boon("bendicion") || Boon("m_ron") || Boon("c_valor") || Boon("c_heroe") ? 2 + GameManager.State.level / 5 : 0;
        public static float SpeedMul => Boon("viento") ? 1.3f : Boon("m_ron") || Boon("c_heroe") ? 1.12f : Boon("b_vals") ? 1.18f : 1f;
        static float BoonCrit => Boon("b_ojo") ? 0.3f : Boon("s_calma") ? 0.15f : 0f;

        float _windMana, _holdL = -1f; int _seenLevel = -1;
        /// <summary>The last spell cast (tests).</summary>
        public string LastSpell { get; private set; } = "";

        void SpellTick()
        {
            var s = S; if (s == null || !s.Class.HasBook) return; if (s.classId == "paladin" || s.classId == "samurai" || Boon("w_luna")) PrayerTick();
            if (Boon("viento") && Time.time >= _windMana) { _windMana = Time.time + 2f; s.Mana += 1; }
            if (_seenLevel >= 0 && s.level > _seenLevel) foreach (var d in Spellbook.BookOf(s)) if (d.level > _seenLevel && d.level <= s.level) UIRoot.Toast((s.classId == "paladin" ? "PLEGARIA NUEVA: " : s.classId == "merc" ? "TRUCO NUEVO: " : !s.UsesMana ? "TÉCNICA NUEVA: " : "HECHIZO NUEVO: ") + d.name + " · MANTÉN L PARA ELEGIRLO", 3.5f);
            _seenLevel = s.level;
        }

        /// <summary>L for the Mago: a tap casts, holding it (or the wheel) turns the page. True while the key is his.</summary>
        public bool SpellInput(bool free)
        {
            if (!S.Class.HasBook) return false;
            int wheel = GameInput.SpellWheel; if (wheel != 0) { Turn(wheel); return false; }
            if (_holdL < 0f) { if (!GameInput.Special) return false; _holdL = 0f; if (GameInput.SpecialHeld) return true; }
            if (GameInput.SpecialHeld) { float was = _holdL; _holdL += Time.deltaTime; if (was < 0.3f && _holdL >= 0.3f || was >= 0.3f && (int)((_holdL - 0.3f) / 0.55f) > (int)((was - 0.3f) / 0.55f)) Turn(1); return true; }
            bool tap = _holdL < 0.3f; _holdL = -1f; if (!tap || !free) return tap;
            return CastSpell(Spellbook.Current(S));
        }

        void Turn(int step)
        {
            var d = Spellbook.Turn(S, step); int known = 0, at = 0; foreach (var x in Spellbook.BookOf(S)) if (Spellbook.Known(S, x)) { known++; if (x == d) at = known; }
            UIRoot.Popup(_p.Body + Vector2.up * 0.9f, d.name, d.color); UIRoot.Toast($"{at}/{known}  {d.name} · {d.what} · {d.mana} {Spellbook.Unit(S)}", 2f); Sfx.Play("ui_click", 0.6f);
        }

        /// <summary>Casts it if it has recharged and there is mana. With no mana left he falls back on the bow.</summary>
        public bool CastSpell(SpellDef d)
        {
            if (d.key == "s_arco") { LastSpell = d.key; _p.TryBow(); return true; }          // his bow answers at once, as always
            var id = d.skill.id;
            if (Remaining(id) > 0f) { UIRoot.Popup(_p.Body + Vector2.up * 0.8f, $"{d.name}: {Remaining(id):0.0} S", UIRoot.Red); return true; }
            if (S.UsesMana && S.Mana < 3) { _p.TryBow(); return true; }
            if (NeedsFoe(d.key) is float near && near > 0f && Nearest(_p.Body, near, null) == null) { UIRoot.Popup(_p.Body + Vector2.up * 0.8f, "NADIE CERCA", d.color); return true; }
            if (!S.UsesMana) { if (!_p.Spend(d.mana * Scaling.Of(S, d.skill).costMul)) { UIRoot.Popup(_p.Body + Vector2.up * 0.8f, "SIN AGUANTE", UIRoot.Red); return true; } }
            else if (!_p.SpendMana(Mathf.Max(3, Mathf.RoundToInt(d.mana * Scaling.Of(S, d.skill).costMul)))) return true;
            _ready[id] = Time.time + Cooldown(d.skill); LastSpell = d.key;
            UIRoot.Popup(_p.Body + Vector2.up, d.name, d.color); StartCoroutine(RunSpell(d)); return true;
        }

        IEnumerator RunSpell(SpellDef d)
        {
            _p.AbilityLock(0.42f, "CastSpell"); Sfx.Play("magic_charge", 0.6f); WeaponFx.Play("runes", transform.position, d.color, 1.1f, 18f, 6);
            yield return new WaitForSeconds(d.boon ? 0.12f : 0.2f); if (_p.health.IsDead) yield break;
            switch (d.key)
            {
                case "rayo": yield return ChainBolt(d); break;
                case "lanza": Spear(d); break;
                case "llamarada": yield return Flames(d); break;
                case "orbes": Orbs(d); break;
                case "espinas": yield return Thorns(d); break;
                case "vortice": yield return Vortex(d); break;
                default: if (d.boon) Bless(d); else if (d.key[1] == '_' && d.key[0] != 'm') yield return RunTechnique(d); else if (S.classId == "merc") yield return RunTrick(d); else yield return RunPrayer(d); break;
            }
        }

        void Bless(SpellDef d)
        {
            float until = Time.time + d.skill.ability.seconds * Long(d.skill);
            if (d.skill.ability.prim == Prim.Shield) { _shieldHits = 3 + Scaling.Of(S, d.skill).shieldHits; _shieldUntil = until; Glow(d.color, until); }
            if (d.key == "m_ron") Mend(d, 0.2f);
            _boons[d.key] = until; SpellMote.Attach(transform, d);
            WeaponFx.Play("legend", _p.Body, d.color, 1.7f, 20f, 121); WeaponFx.Play("shockwave", transform.position, d.color, 1.4f, 18f, 5); Sfx.Play("magic_burst", 0.7f); Sfx.Play("boss_phase", 0.3f);
        }

        /// <summary>Piel de escarcha: whoever strikes him up close is chilled.</summary>
        public void FrostBack(DamageInfo hit)
        {
            if (!Boon("piel") || hit.attacker == null || hit.ranged || hit.dot) return; var h = hit.attacker.GetComponentInParent<Health>(); if (h == null || h.IsDead || h.team == Team.Player) return;
            var d = Spellbook.Get("piel"); Strike(d, h, Power(d.skill), 5f);
        }

        // ================================================================ the blows
        static EnemyController Nearest(Vector2 from, float range, HashSet<Health> not)
        {
            EnemyController best = null; float bd = float.MaxValue;
            foreach (var e in EnemyController.Active) { if (e == null || e.ally || e.health == null || e.health.IsDead || (not != null && not.Contains(e.health))) continue; float q = ((Vector2)e.transform.position - from).sqrMagnitude; if (q > range * range) continue; if (MouseAim.Active) q = ((Vector2)e.transform.position - MouseAim.Point).sqrMagnitude; if (q < bd) { bd = q; best = e; } }
            return best;
        }

        void Strike(SpellDef d, Health h, int dmg, float knock)
        {
            bool crit = Random.value < S.CritChance + CritBonus; Vector2 at = h.transform.position; var el = d.skill.ability.element;
            h.Damage(new DamageInfo { amount = crit ? dmg * 2 : dmg, direction = (at - (Vector2)transform.position).normalized, knockback = knock, source = Team.Player, heavy = true, crit = crit, element = el, attacker = transform, ranged = true });
            if (el != Element.None) Burst(at + Vector2.up * 0.4f, el, 0.8f);
        }

        IEnumerator ChainBolt(SpellDef d)
        {
            var done = new HashSet<Health>(); Vector2 from = _p.Body + _p.AimDir * 0.4f; float dmg = Power(d.skill);
            for (int i = 0; i < 5; i++)
            {
                var e = Nearest(from, i == 0 ? 7f : 4f, done); if (e == null) yield break;
                Vector2 to = (Vector2)e.transform.position + Vector2.up * 0.4f; done.Add(e.health); SpellZap.Between(from, to, d.color);
                Strike(d, e.health, Mathf.Max(1, Mathf.RoundToInt(dmg)), 3f); WeaponFx.Play("impact", to, d.color, 1.1f, 20f, 121); Sfx.PlayAt("magic_bolt", to, 0.7f);
                dmg *= 0.85f; from = to; yield return new WaitForSeconds(0.07f);
            }
        }

        Projectile Shot(SpellDef d, Vector2 dir, float speed, float size)
        {
            var a = GameAssets.I; if (a == null) return null; var p = Projectile.Fire(a.magicBoltPrefab ? a.magicBoltPrefab : a.fireballPrefab, _p.Body + dir * 0.5f, dir, speed, Power(d.skill), Team.Player, transform); if (p == null) return null;
            p.element = d.skill.ability.element; p.impactFx = WeaponFx.ImpactOf(p.element); p.transform.localScale *= size; var r = p.GetComponentInChildren<SpriteRenderer>(); if (r) r.color = d.color; WeaponFx.Trail(p.gameObject, d.color, 0.16f * size); return p;
        }

        void Spear(SpellDef d)
        {
            var p = Shot(d, _p.AimDir, 14f, 1.7f); if (p) { p.pierce = 6; p.transform.localScale = Vector3.Scale(p.transform.localScale, new Vector3(1.6f, 0.8f, 1f)); }
            WeaponFx.Play("frost", _p.Body + _p.AimDir * 0.5f, Color.white, 1.1f, 22f, 121); Sfx.Play("magic_burst", 0.8f);
        }

        IEnumerator Flames(SpellDef d)
        {
            var done = new HashSet<Health>(); Vector2 from = _p.Body, dir = _p.AimDir; int dmg = Power(d.skill); Sfx.Play("fireball", 0.9f);
            for (int k = 0; k < 4; k++)
            {
                for (int i = 0; i <= k; i++)                                                        // 1, 2, 3 and 4 tongues of fire
                {
                    Vector2 at = from + (Vector2)(Quaternion.Euler(0, 0, k == 0 ? 0f : -28f + 56f * i / k) * dir) * (0.8f + 0.7f * k);
                    HitArea(d.skill, at, 0.5f * Wide(d.skill), dmg, Element.Fire, 6f, done); WeaponFx.Play("fire", at, Color.white, 1.2f, 20f, 121);
                }
                yield return new WaitForSeconds(0.06f);
            }
            CameraFollow.Shake(0.12f, 0.06f);
        }

        void Orbs(SpellDef d)
        {
            for (int i = 0; i < 3; i++) { var p = Shot(d, Quaternion.Euler(0, 0, (i - 1) * 55f) * _p.AimDir, 5.5f, 1.25f); if (p) { p.life = 4f; p.gameObject.AddComponent<SpellSeeker>(); } }
            WeaponFx.Play("arcane", _p.Body + _p.AimDir * 0.4f, d.color, 1.2f, 22f, 121); Sfx.Play("magic_burst", 0.7f);
        }

        IEnumerator Thorns(SpellDef d)
        {
            var done = new HashSet<Health>(); Vector2 from = transform.position, dir = _p.AimDir; int dmg = Power(d.skill); var wi = WorldInfo.Current;
            for (int k = 1; k <= 7; k++)
            {
                Vector2 at = from + dir * 0.8f * k; if (wi != null && !wi.Walkable(at)) yield break;
                HitArea(d.skill, at, d.skill.ability.radius * Wide(d.skill), dmg, Element.Venom, 3f, done); Burst(at, Element.Venom, 0.9f); WeaponFx.Play("shockwave", at, d.color, 0.8f, 20f, 5); Fx.Spawn(FxKind.Dust, at, 5); Sfx.PlayAt("hit", at, 0.5f);
                yield return new WaitForSeconds(0.07f);
            }
        }

        IEnumerator Vortex(SpellDef d)
        {
            Vector2 at = FreePoint(transform.position, _p.AimDir, _p.AimReach(3.2f)); float r = 3.4f * Wide(d.skill), t0 = Time.time, next = 0f; var wi = WorldInfo.Current; Sfx.Play("summon", 0.7f);
            while (Time.time - t0 < 1.5f)
            {
                if (Time.time >= next) { next = Time.time + 0.25f; WeaponFx.Play("arcane", at + Vector2.up * 0.2f, d.color, 2f, 20f, 121); WeaponFx.Play("runes", at, d.color, 2.2f, 16f, 6); }
                foreach (var e in EnemyController.Active)
                {
                    if (e == null || e.ally || e.isBoss || e.health == null || e.health.IsDead) continue; Vector2 pos = e.transform.position; float dist = Vector2.Distance(pos, at); if (dist > r || dist < 0.5f) continue;
                    Vector2 to = Vector2.MoveTowards(pos, at, 3.2f * Time.deltaTime); if (wi != null && !wi.Walkable(to)) continue; e.Stagger(0.15f);
                    var rb = e.GetComponent<Rigidbody2D>(); if (rb) rb.position = to; e.transform.position = to;
                }
                yield return null;
            }
            HitArea(d.skill, at, d.skill.ability.radius * Wide(d.skill), Power(d.skill), Element.None, 12f); Fx.Spawn(FxKind.Explosion, at, 120); WeaponFx.Play("legend", at, d.color, 2.4f, 18f, 122); WeaponFx.Play("shockwave", at, d.color, 2.6f, 16f, 5);
            CameraFollow.Shake(0.3f, 0.15f); Sfx.Play("quake"); Sfx.Play("magic_burst");
        }
    }

    /// <summary>An orb that turns towards the nearest enemy.</summary>
    public class SpellSeeker : MonoBehaviour
    {
        Rigidbody2D _rb; float _born;
        void Awake() { _rb = GetComponent<Rigidbody2D>(); _born = Time.time; }
        void FixedUpdate()
        {
            if (_rb == null || Time.time - _born < 0.15f) return; Transform best = null; float bd = 64f; Vector2 me = transform.position;
            foreach (var e in EnemyController.Active) { if (e == null || e.ally || e.health == null || e.health.IsDead) continue; float q = ((Vector2)e.transform.position + Vector2.up * 0.3f - me).sqrMagnitude; if (q < bd) { bd = q; best = e.transform; } }
            if (best == null) return; Vector2 want = ((Vector2)best.position + Vector2.up * 0.3f - me).normalized * 7.5f;
            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, want, 32f * Time.fixedDeltaTime);
        }
    }

    /// <summary>A crooked thread of lightning that fades at once.</summary>
    public class SpellZap : MonoBehaviour
    {
        static Material _mat; LineRenderer _l; Vector2 _a, _b; float _t; Color _c;
        public static void Between(Vector2 a, Vector2 b, Color c)
        {
            if (_mat == null) { var sh = Shader.Find("Sprites/Default"); if (sh == null) return; _mat = new Material(sh); }
            var z = new GameObject("zap").AddComponent<SpellZap>(); z._a = a; z._b = b; z._c = c; z._l = z.gameObject.AddComponent<LineRenderer>(); z._l.sharedMaterial = _mat; z._l.sortingOrder = 122; z._l.positionCount = 8; z.Draw();
        }
        void Draw()
        {
            Vector2 side = Vector2.Perpendicular((_b - _a).normalized); for (int i = 0; i < 8; i++) _l.SetPosition(i, Vector2.Lerp(_a, _b, i / 7f) + (i == 0 || i == 7 ? Vector2.zero : side * Random.Range(-0.22f, 0.22f)));
            float k = 1f - _t / 0.22f; _l.startWidth = _l.endWidth = 0.13f * k; var w = Color.Lerp(_c, Color.white, 0.5f); w.a = k; _l.startColor = _l.endColor = w;
        }
        void Update() { _t += Time.deltaTime; if (_t >= 0.22f) { Destroy(gameObject); return; } Draw(); }
    }

    /// <summary>A little light that circles the Mago while a blessing lasts; it blinks when it is about to end.</summary>
    public class SpellMote : MonoBehaviour
    {
        static Sprite _dot; SpellDef _d; SpriteRenderer _r; int _slot;
        public static void Attach(Transform hero, SpellDef d)
        {
            foreach (var m in hero.GetComponentsInChildren<SpellMote>()) if (m._d == d) return;
            if (_dot == null)
            {
                var t = new Texture2D(5, 5, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++) { int q = Mathf.Abs(x - 2) + Mathf.Abs(y - 2); t.SetPixel(x, y, new Color(1, 1, 1, q <= 1 ? 1f : q == 2 ? 0.55f : 0f)); }
                t.Apply(); _dot = Sprite.Create(t, new Rect(0, 0, 5, 5), new Vector2(0.5f, 0.5f), 16f);
            }
            var go = new GameObject("mote_" + d.key); go.transform.SetParent(hero, false); var s = go.AddComponent<SpellMote>(); s._d = d; s._slot = System.Array.IndexOf(new[] { "piel", "viento", "furia", "barrera", "bendicion", "fe", "milagro", "m_afilar", "m_ron", "m_contrato", "s_calma", "s_junco", "s_ultimo", "b_vals", "b_ojo", "b_guardia", "c_escudo", "c_valor", "c_heroe", "w_reflejos", "w_luna" }, d.key);
            s._r = go.AddComponent<SpriteRenderer>(); s._r.sprite = _dot; s._r.color = d.color; WeaponFx.Trail(go, d.color, 0.12f); s.LateUpdate();
        }
        void LateUpdate()
        {
            float left = PlayerAbilities.BoonLeft(_d.key); if (left <= 0f) { Destroy(gameObject); return; }
            float a = Time.time * 3.2f + _slot * Mathf.PI * 0.5f; transform.localPosition = new Vector3(Mathf.Cos(a) * 0.75f, 0.5f + Mathf.Sin(a) * 0.32f, 0f);
            _r.sortingOrder = Mathf.Sin(a) > 0f ? 4 : 121; _r.enabled = left > 2.5f || Mathf.Repeat(Time.time, 0.3f) < 0.18f;
        }
    }
}
