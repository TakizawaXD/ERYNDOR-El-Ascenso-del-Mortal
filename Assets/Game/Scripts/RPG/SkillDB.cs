using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What one rank of a skill adds. Every field is summed over the ranks the hero has learned.</summary>
    [Serializable]
    public class SkillMods
    {
        public float meleePct, crit, dodge, speed, staminaRegen, healPct, coinPct, xpPct, discount, cdr, abilityPct;
        public int meleeDmg, arrowDmg, magicDmg, hp, armor, stamina;

        public void Add(SkillMods o)
        {
            meleePct += o.meleePct; crit += o.crit; dodge += o.dodge; speed += o.speed; staminaRegen += o.staminaRegen;
            healPct += o.healPct; coinPct += o.coinPct; xpPct += o.xpPct; discount += o.discount; cdr += o.cdr; abilityPct += o.abilityPct;
            meleeDmg += o.meleeDmg; arrowDmg += o.arrowDmg; magicDmg += o.magicDmg; hp += o.hp; armor += o.armor; stamina += o.stamina;
        }
    }

    /// <summary>How an active skill acts (PlayerAbilities runs it).</summary>
    public enum Prim { Dash, Whirl, Slam, Volley, Nova, Zone, Rain, Buff, Heal, Shield, Blink, Execute, Leap, Aura }

    /// <summary>An active skill: a move of its own on the keys 1, 2 and 3.</summary>
    public class AbilityDef
    {
        public Prim prim;
        public float mult = 1f, radius = 1.5f, cd = 8f, stamina = 20f, seconds, dist, spread = 30f, amount, arrive, delay = 0.7f;
        public int count = 1, pierce;
        public Element element;
        public string proj = "", buff = "";
        public bool explode;
    }

    public enum SkillKind { Passive, Active, Mod }

    /// <summary>When a passive effect goes off by itself (2026-12-07).</summary>
    public enum ProcWhen { Hit, Crit, Kill, Roll, Hurt, LowHp, Aura }
    /// <summary>What it does: a blast on the target, a cutting wave, a ring of shots, strikes from the sky, healing, a shield,
    /// a burst of rage; or, for the auras, a pulse that hurts everything around you or a ward that protects you.</summary>
    public enum ProcDo { Burst, Wave, Ring, Strike, Heal, Shield, Fury, Pulse, Ward }

    /// <summary>A passive that acts on its own (PlayerAbilities.Procs runs it). Its power, element and area are in the
    /// SkillDef's ability, like an active's.</summary>
    public class ProcDef
    {
        public ProcWhen when;
        public ProcDo act;
        public int every = 1;            // Hit: every Nth blow
        public float chance = 1f, cd, interval = 2f, amount, seconds;
        public Color color;
    }

    /// <summary>One node of a class's skill tree.</summary>
    public class SkillDef
    {
        public string id, name, desc, use, flag;  // flag: special behaviour switched on at rank 1
        public SkillKind kind;
        public int branch, row, maxRank = 1, level; // branch 0 activas, 1 pasivas, 2 utilidad; row 0..5 (Mesos 0-1, Termos 2-3, Exos 4-5)
        public string parent;                      // the node above it (must be learned first); null for a root
        public string[] needs = new string[0];
        public SkillMods mods = new SkillMods();
        public AbilityDef ability;                 // actives (and the power of a passive effect)
        public ProcDef proc;                       // passives that act by themselves (2026-12-07)
        public string target, modType;             // mods: the active they change and how
        public int tier => row / 2;                // 0 Mesos, 1 Termos, 2 Exos
    }

    /// <summary>Skill trees (2026-11-30, second version): every class has three branches like a constellation chart -
    ///   ACTIVAS   five moves of its own (keys 1, 2, 3) and the improvements of each one (element, area, recharge, power, leech)
    ///   PASIVAS   its fighting style: damage, defence, and the special behaviours (wide swings, fire blows, triple bolts...)
    ///   UTILIDAD  coins, experience, prices, stamina, recharge, loot, care of the equipment
    /// and three depths: MESOS (from level 2), TERMOS (level 10) and EXOS (level 20). A node opens when the one above it is
    /// learned. A skill point every 3 levels and one per boss beaten (SkillDB.PointsAt) for 45 ranks: no hero learns everything.</summary>
    public static class SkillDB
    {
        public static readonly string[] BranchNames = { "ACTIVAS", "PASIVAS", "UTILIDAD" };
        public static readonly string[] BandNames = { "MESOS", "TERMOS", "EXOS" };
        public static readonly int[] BandLevel = { 2, 10, 20 };

        static readonly Dictionary<string, SkillDef[]> Trees = new Dictionary<string, SkillDef[]>();
        static readonly Dictionary<string, SkillDef> ById = new Dictionary<string, SkillDef>();

        public static SkillDef[] For(string classId) => Trees.TryGetValue(classId ?? "", out var t) ? t : Trees["knight"];
        /// <summary>Every skill (the quick bar editor lists the learned actives).</summary>
        public static IEnumerable<SkillDef> All => ById.Values;
        public static SkillDef Get(string id) => id != null && ById.TryGetValue(id, out var d) ? d : null;

        /// <summary>Skill points are scarce (2026-11-30, level cap 80): one every 3 levels (26 at level 80) and one for every
        /// boss you have beaten (the masters of the Earth, the liches, the masters of Hell's dungeons, the Devil). A tree has
        /// 45 ranks, so a hero has to choose.</summary>
        public static int PointsAt(PlayerState s)
        {
            int bosses = s.altarPoints;
            foreach (var f in s.flags) if (f.StartsWith("boss_")) bosses++;
            return Mathf.Max(0, s.level / 3) + bosses;
        }

        public enum Why { Ok, Max, Level, Needs, Points }

        public static Why CanLearn(PlayerState s, SkillDef d)
        {
            int r = s.SkillRank(d.id);
            if (r >= d.maxRank) return Why.Max;
            if (s.level < d.level) return Why.Level;
            if (d.parent != null && s.SkillRank(d.parent) == 0) return Why.Needs;
            if (s.SkillPoints <= 0) return Why.Points;
            return Why.Ok;
        }

        // ================================================================ building blocks
        static SkillMods M(float meleePct = 0, int meleeDmg = 0, int arrowDmg = 0, int magicDmg = 0, float crit = 0, int hp = 0, int armor = 0,
                           float dodge = 0, float speed = 0, int stamina = 0, float staminaRegen = 0, float healPct = 0, float coinPct = 0,
                           float xpPct = 0, float discount = 0, float cdr = 0, float abilityPct = 0)
            => new SkillMods { meleePct = meleePct, meleeDmg = meleeDmg, arrowDmg = arrowDmg, magicDmg = magicDmg, crit = crit, hp = hp, armor = armor,
                               dodge = dodge, speed = speed, stamina = stamina, staminaRegen = staminaRegen, healPct = healPct, coinPct = coinPct,
                               xpPct = xpPct, discount = discount, cdr = cdr, abilityPct = abilityPct };

        /// <summary>An active skill. desc: what it does; use: when it pays off.</summary>
        static (string key, string name, string desc, string use, AbilityDef a) A(string key, string name, Prim p, string desc, string use,
            float mult = 1f, float radius = 1.5f, int count = 1, float cd = 8f, float st = 20f, Element el = Element.None, float sec = 0f,
            float dist = 0f, float spread = 30f, int pierce = 0, string proj = "", string buff = "", float amount = 0f, float arrive = 0f,
            bool explode = false, float delay = 0.7f)
            => (key, name, desc, use, new AbilityDef { prim = p, mult = mult, radius = radius, count = count, cd = cd, stamina = st, element = el,
                                                        seconds = sec, dist = dist, spread = spread, pierce = pierce, proj = proj, buff = buff,
                                                        amount = amount, arrive = arrive, explode = explode, delay = delay });

        /// <summary>A passive node: name, its bonuses per rank, an optional special behaviour, its ranks.</summary>
        static (string name, SkillMods m, string flag, int ranks) P(string name, SkillMods m, string flag = null, int ranks = 1) => (name, m, flag, ranks);

        static readonly string[] ModNames = { "fire", "frost", "holy", "venom", "wide", "long", "quick", "power", "leech" };

        /// <summary>One class: 5 actives (A B C roots, D under A's first mod, E the Exos move), 8 improvements of them, and the
        /// 9 nodes of its passive style; the utility branch is common to everybody.</summary>
        static void Klass(string cls, (string key, string name, string desc, string use, AbilityDef a)[] act, (int ab, string type)[] mods,
                          (string name, SkillMods m, string flag, int ranks)[] pas)
        {
            var t = new List<SkillDef>();
            string Id(string k) => cls + "_" + k;
            SkillDef Add(SkillDef d) { d.level = BandLevel[d.row / 2]; if (d.parent != null) d.needs = new[] { d.parent }; t.Add(d); return d; }

            // ---- ACTIVAS: rows  0 A B C | 1 modA modB modC | 2 D modB2 | 3 modD modC2 | 4 E | 5 modE modE2
            int[] actRow = { 0, 0, 0, 2, 4 };
            for (int i = 0; i < 5; i++)
            {
                var x = act[i];
                Add(new SkillDef { id = Id(x.key), name = x.name, desc = x.desc, use = x.use, kind = SkillKind.Active, branch = 0, row = actRow[i],
                                   maxRank = 2, ability = x.a });
            }
            // the mods, in the order: modA modB modC (row 1), modB2 (row 2), modD modC2 (row 3), modE modE2 (row 5)
            int[] modRow = { 1, 1, 1, 2, 3, 3, 5, 5 };
            var modIds = new string[8];
            for (int i = 0; i < 8; i++)
            {
                var (ab, type) = mods[i];
                var target = act[ab];
                string parent = i switch
                {
                    0 => Id(act[0].key), 1 => Id(act[1].key), 2 => Id(act[2].key),
                    3 => modIds[1], 4 => Id(act[3].key), 5 => modIds[2], _ => Id(act[4].key)
                };
                string key = target.key + "_" + type;
                modIds[i] = Id(key);
                Add(new SkillDef { id = Id(key), name = ModTitle(target.name, type), desc = ModDesc(target.a, type), use = ModUse(target.name, target.a, type),
                                   kind = SkillKind.Mod, branch = 0, row = modRow[i], parent = parent, target = Id(target.key), modType = type,
                                   flag = "m:" + Id(target.key) + ":" + type });
            }
            // 2026-12-06: one more improvement for B (under its second one) and for C (under its second one)
            foreach (var (ab, after, row) in new[] { (1, 3, 3), (2, 5, 4) })
            {
                var target = act[ab];
                string type = null;
                foreach (var tp in new[] { "power", "quick", "wide", "leech", "long" })
                    if (!Array.Exists(mods, m => m.ab == ab && m.type == tp)) { type = tp; break; }
                if (type == null) continue;
                string key = target.key + "_" + type;
                Add(new SkillDef { id = Id(key), name = ModTitle(target.name, type), desc = ModDesc(target.a, type), use = ModUse(target.name, target.a, type),
                                   kind = SkillKind.Mod, branch = 0, row = row, parent = modIds[after], target = Id(target.key), modType = type,
                                   flag = "m:" + Id(target.key) + ":" + type });
            }
            // D hangs under the first improvement of A, E under the improvement of D
            t.Find(d => d.id == Id(act[3].key)).parent = modIds[0];
            t.Find(d => d.id == Id(act[4].key)).parent = modIds[4];
            foreach (var d in t) d.needs = d.parent != null ? new[] { d.parent } : new string[0];

            // ---- PASIVAS: 0 P1 P2 | 1 F1(P1) H1(P2) | 2 F2(F1) K1(F1) F3(H1) | 4 F4(F2) F5(F3)
            string[] pk = { "p1", "p2", "f1", "h1", "f2", "k1", "f3", "f4", "f5" };
            int[] prow = { 0, 0, 1, 1, 2, 2, 2, 4, 4 };
            string[] ppar = { null, null, "p1", "p2", "f1", "f1", "h1", "f2", "f3" };
            for (int i = 0; i < 9; i++)
            {
                var x = pas[i];
                Add(new SkillDef { id = Id(pk[i]), name = x.name, kind = SkillKind.Passive, branch = 1, row = prow[i], parent = ppar[i] != null ? Id(ppar[i]) : null,
                                   mods = x.m, flag = x.flag, maxRank = x.ranks, desc = Describe(x.m, x.flag, x.ranks), use = PassiveUse(x.m, x.flag) });
            }

            // ---- UTILIDAD (common): 0 U1 U2 | 2 U3(U1) U4(U1) U5(U2) | 4 U6(U3) U7(U4) U8(U5)
            var u = new[]
            {
                ("u1", 0, (string)null, "Fortuna", M(coinPct: 0.1f), (string)null, 2, "Ganas más monedas de enemigos y cofres: compras antes el equipo bueno de tu clase."),
                ("u2", 0, null, "Resistencia", M(stamina: 10, staminaRegen: 0.1f), null, 2, "Más aguante y lo recuperas antes: ruedas, bloqueas y usas habilidades más veces."),
                ("u3", 2, "u1", "Erudito", M(xpPct: 0.1f), null, 2, "Ganas más experiencia por cada enemigo: subes de nivel antes y tienes más puntos."),
                ("u4", 2, "u1", "Regateo", M(discount: 0.1f), null, 1, "Los comerciantes y herreros te cobran un 10% menos por todo."),
                ("u5", 2, "u2", "Concentración", M(cdr: 0.08f), null, 2, "Tus habilidades activas (1, 2, 3) se recargan antes."),
                ("u6", 4, "u3", "Saqueador", M(coinPct: 0.1f), "looter", 1, "Al recolectar consigues un material más, y los enemigos sueltan más monedas."),
                ("u7", 4, "u4", "Cuidado del equipo", M(), "careful", 1, "Tus armas y armaduras se desgastan la mitad: menos visitas al herrero."),
                ("u8", 4, "u5", "Maestro de habilidades", M(cdr: 0.12f, abilityPct: 0.15f), null, 1, "Tus habilidades activas se recargan antes y hacen un 15% más de daño."),
            };
            foreach (var (k, row, par, name, m, flag, ranks, use) in u)
                Add(new SkillDef { id = Id(k), name = name, kind = SkillKind.Passive, branch = 2, row = row, parent = par != null ? Id(par) : null,
                                   mods = m, flag = flag, maxRank = ranks, desc = Describe(m, flag, ranks), use = use });

            // ---- more skills for everybody (2026-12-05): three passives deep in the PASIVAS branch, four in UTILIDAD
            var more = new[]
            {
                ("p_skin", 1, 3, "h1", "Piel curtida", M(hp: 6, armor: 1), (string)null, 2, "Más vida y armadura: aguantas mejor a los jefes de las cuevas y a los grupos."),
                ("p_kill", 1, 5, "f4", "Instinto asesino", M(meleePct: 0.1f, arrowDmg: 1, magicDmg: 1, crit: 0.08f), null, 1, "Todo lo que haces pega más fuerte y con más críticos."),
                ("p_last", 1, 5, "f5", "Último aliento", M(hp: 4), "second_wind", 1, null),
                ("u9", 2, 3, "u2", "Sangre fría", M(hp: 2), "antidote", 1, null),
                ("u10", 2, 3, "u4", "Pies ligeros", M(speed: 0.06f, dodge: 0.04f), null, 2, "Te mueves más rápido y a veces un golpe ni te toca."),
                ("u11", 2, 5, "u6", "Olfato de tesoro", M(), "treasure", 1, null),
                ("u12", 2, 5, "u8", "Cazador de jefes", M(), "bosshunter", 1, null),
                // 2026-12-06: more nodes in every branch
                ("p_aim", 1, 3, "k1", "Golpe certero", M(crit: 0.06f), null, 2, "Más golpes críticos: los enemigos duros caen antes."),
                ("p_wall", 1, 4, "p_skin", "Muro de hierro", M(hp: 8, armor: 2), null, 1, "Mucha más vida y armadura: plántate delante de los grupos."),
                ("p_fury", 1, 2, "f1", "Furia", M(meleePct: 0.08f, meleeDmg: 1), null, 2, "Tus golpes cuerpo a cuerpo pegan más fuerte."),
                ("u13", 2, 4, "u9", "Caminante", M(speed: 0.05f, staminaRegen: 0.1f), null, 2, "Viajas más rápido y recuperas el aguante antes."),
                ("u14", 2, 4, "u10", "Alquimista", M(healPct: 0.2f), null, 2, "Las pociones y la comida te curan más."),
                ("u15", 2, 5, "u7", "Erudito mayor", M(xpPct: 0.1f, coinPct: 0.05f), null, 1, "Más experiencia y algo más de oro de cada combate."),
            };
            foreach (var (k, br, row, par, name, m, flag, ranks, use) in more)
                Add(new SkillDef { id = Id(k), name = name, kind = SkillKind.Passive, branch = br, row = row, parent = Id(par),
                                   mods = m, flag = flag, maxRank = ranks, desc = Describe(m, flag, ranks), use = use ?? PassiveUse(m, flag) });
            foreach (var d in t) d.needs = d.parent != null ? new[] { d.parent } : new string[0];

            Trees[cls] = t.ToArray();
            foreach (var d in t) ById[d.id] = d;
        }

        // ================================================================ texts
        static string ModTitle(string ability, string type) => type switch
        {
            "fire" => ability + " ígnea", "frost" => ability + " helada", "holy" => ability + " sagrada", "venom" => ability + " venenosa",
            "wide" => ability + " amplia", "long" => ability + " duradera", "quick" => ability + " veloz", "power" => ability + " devastadora",
            _ => ability + " vampírica",
        };

        static string ModDesc(AbilityDef a, string type) => type switch
        {
            "fire" => "AHORA QUEMA: LOS ENEMIGOS ARDEN UNOS SEGUNDOS.",
            "frost" => "AHORA CONGELA: LOS ENEMIGOS SE FRENAN.",
            "holy" => "AHORA ES SAGRADA: MÁS DAÑO A DEMONIOS Y NO MUERTOS.",
            "venom" => "AHORA ENVENENA A LOS ENEMIGOS.",
            "wide" => a.prim == Prim.Shield ? "PARA 1 GOLPE MÁS." : a.prim == Prim.Dash || a.prim == Prim.Blink || a.prim == Prim.Leap ? "+40% DE DISTANCIA Y DE ÁREA." : "+40% DE ÁREA Y DE PROYECTILES.",
            "long" => "DURA UN 50% MÁS (O LLEGA MÁS LEJOS).",
            "quick" => "SE RECARGA UN 30% MÁS RÁPIDO.",
            "power" => a.prim == Prim.Heal ? "CURA UN 35% MÁS." : a.prim == Prim.Buff ? "SU EFECTO ES UN 35% MÁS FUERTE." : "+35% DE DAÑO.",
            _ => "CADA ENEMIGO QUE ALCANZA TE CURA 1 (HASTA 3).",
        };

        static string ModUse(string ability, AbilityDef a, string type) => type switch
        {
            "fire" => $"Mejora {ability}: el fuego sigue haciendo daño después del golpe. Muy fuerte contra grupos y enemigos con mucha vida.",
            "frost" => $"Mejora {ability}: los enemigos helados se mueven y atacan más despacio. Te da tiempo para rematar o huir.",
            "holy" => $"Mejora {ability}: la luz castiga a demonios, liches y criaturas del Infierno.",
            "venom" => $"Mejora {ability}: el veneno sigue dañando unos segundos. Ideal para golpear y apartarte.",
            "wide" => $"Mejora {ability}: alcanza a más enemigos a la vez.",
            "long" => $"Mejora {ability}: su efecto se mantiene más tiempo.",
            "quick" => $"Mejora {ability}: puedes usarla mucho más a menudo.",
            "power" => $"Mejora {ability}: su efecto principal es mucho más fuerte.",
            _ => $"Mejora {ability}: te cura al golpear, para aguantar en medio del combate.",
        };

        static readonly Dictionary<string, (string desc, string use)> Flags = new Dictionary<string, (string, string)>
        {
            { "cleave", ("GOLPES MÁS AMPLIOS", "Tus tajos cubren más espacio: golpeas a varios enemigos a la vez y fallas menos.") },
            { "whirl", ("EL GOLPE FUERTE (K) GIRA", "Tu golpe fuerte da una vuelta completa y alcanza a todos los que te rodean.") },
            { "berserk", ("+35% DE DAÑO CON POCA VIDA", "Con menos del 40% de vida tus golpes hacen +35% de daño: perfecto para remontar.") },
            { "regen", ("REGENERAS VIDA FUERA DE COMBATE", "Tras 5 s sin recibir daño recuperas medio corazón cada pocos segundos. Ahorra vendas.") },
            { "bulwark", ("RECIBES 1 DE DAÑO MENOS", "Cada golpe que recibes hace 1 de daño menos. Muy útil contra enemigos que pegan muchas veces.") },
            { "lifesteal", ("25% DE GOLPES TE CURA 1", "Un cuarto de tus golpes te cura 1 de vida. Cuanto más rápido golpeas, más te curas.") },
            { "killheal", ("CADA MUERTE TE CURA 2", "Cada enemigo que matas te devuelve 2 de vida.") },
            { "holy", ("GOLPES SAGRADOS", "Tus golpes son sagrados: hacen más daño a demonios, liches y criaturas del Infierno, con destellos dorados.") },
            { "fire_blade", ("GOLPES DE FUEGO", "Tus golpes prenden fuego: el enemigo arde y sigue perdiendo vida, con llamas en cada tajo.") },
            { "frost_blade", ("GOLPES DE HIELO", "Tus golpes congelan y frenan al enemigo, con escarcha en cada tajo.") },
            { "thrift", ("35% DE DISPAROS GRATIS", "Un 35% de tus disparos no gasta flecha.") },
            { "arrow_multi", ("+2 FLECHAS POR DISPARO", "Cada disparo suelta 2 flechas más en abanico (las de los lados hacen algo menos).") },
            { "arrow_volley", ("+2 FLECHAS MÁS POR DISPARO", "Otras 2 flechas por disparo: con Disparo múltiple, un abanico enorme.") },
            { "arrow_fire", ("FLECHAS DE FUEGO", "Tus flechas normales salen en llamas y hacen arder a lo que tocan.") },
            { "arrow_pierce", ("FLECHAS ATRAVIESAN 2 MÁS", "Tus flechas atraviesan a 2 enemigos más: una flecha hiere a toda una fila.") },
            { "bolt_fire", ("SAETAS DE FUEGO", "Tus saetas son bolas de fuego que queman y explotan al chocar.") },
            { "bolt_frost", ("SAETAS DE HIELO", "Tus saetas congelan. Con fuego también, se alternan fuego y hielo.") },
            { "bolt_split", ("3 SAETAS POR HECHIZO", "Cada hechizo lanza 3 saetas en abanico (5 el fuerte).") },
            { "bolt_pierce", ("SAETAS ATRAVIESAN 2", "Tus saetas atraviesan a 2 enemigos antes de romperse.") },
            { "bolt_nova", ("EL HECHIZO FUERTE ES UN ANILLO", "El hechizo fuerte (K) lanza un anillo de 8 saetas grandes en todas direcciones.") },
            { "looter", ("+1 MATERIAL AL RECOLECTAR", "Recolectar te da un material más.") },
            { "careful", ("EL EQUIPO SE DESGASTA LA MITAD", "Tus armas y armaduras se desgastan la mitad.") },
            { "second_wind", ("UN GOLPE MORTAL TE DEJA A 1 DE VIDA (CADA 3 MIN)", "Cuando un golpe te iba a matar, sobrevives con 1 de vida. Se recarga en 3 minutos.") },
            { "antidote", ("EL VENENO Y LAS QUEMADURAS TE DURAN LA MITAD", "El veneno del Lich Pestilente, el fuego y la lava te hacen mucho menos daño en total.") },
            { "treasure", ("EL DOBLE DE EQUIPO DE LOS ENEMIGOS", "Los enemigos sueltan armas y armaduras el doble de a menudo, y una moneda más.") },
            { "bosshunter", ("+20% DE DAÑO A JEFES Y CAMPEONES", "Los jefes de las cuevas, los liches, los campeones y tu propia alma caen antes.") },
        };

        /// <summary>The short effect line of a passive, built from its numbers (so text and effect never disagree).</summary>
        static string Describe(SkillMods m, string flag, int ranks)
        {
            var p = new List<string>();
            if (flag != null && Flags.TryGetValue(flag, out var f)) p.Add(f.desc);
            void N(float v, string s, bool pct) { if (Mathf.Abs(v) > 0.0001f) p.Add((v > 0 ? "+" : "") + (pct ? Mathf.RoundToInt(v * 100) + "%" : ((int)v).ToString()) + " " + s); }
            N(m.meleePct, "DE DAÑO", true); N(m.meleeDmg, "DE DAÑO", false); N(m.arrowDmg, "DE DAÑO DE FLECHA", false); N(m.magicDmg, "DE DAÑO MÁGICO", false);
            N(m.crit, "DE CRÍTICO", true); N(m.hp, "DE VIDA", false); N(m.armor, "DE ARMADURA", false); N(m.dodge, "DE ESQUIVA", true);
            N(m.speed, "DE VELOCIDAD", true); N(m.stamina, "DE AGUANTE", false); N(m.staminaRegen, "DE RECUPERACIÓN", true); N(m.healPct, "DE CURACIÓN", true);
            N(m.coinPct, "DE MONEDAS", true); N(m.xpPct, "DE EXPERIENCIA", true); N(m.discount, "DE DESCUENTO", true); N(m.cdr, "DE RECARGA", true);
            N(m.abilityPct, "DE DAÑO DE HABILIDADES", true);
            return string.Join(", ", p) + (ranks > 1 && p.Count > (flag != null ? 1 : 0) ? " POR RANGO." : ".");
        }

        static string PassiveUse(SkillMods m, string flag)
        {
            if (flag != null && Flags.TryGetValue(flag, out var f)) return f.use;
            if (m.meleePct > 0 || m.meleeDmg > 0) return "Todos tus golpes cuerpo a cuerpo y tus habilidades hacen más daño.";
            if (m.magicDmg > 0) return "Cada saeta y cada hechizo hace más daño.";
            if (m.arrowDmg > 0) return "Cada flecha, normal o especial, hace más daño.";
            if (m.crit > 0) return "Los críticos hacen el doble de daño: con más probabilidad, matas mucho antes.";
            if (m.armor > 0) return "Cada golpe que recibes hace menos daño (la armadura nunca para más del 60%).";
            if (m.hp > 0) return "Más vida para aguantar a jefes y grupos.";
            if (m.dodge > 0 || m.speed > 0) return "Te mueves más rápido y a veces un golpe ni te toca.";
            if (m.healPct > 0) return "Vendas, ungüentos, medicinas y guisos te curan más.";
            if (m.stamina > 0) return "Más aguante para rodar, bloquear, correr y usar habilidades.";
            return "";
        }

        // ================================================================ 2026-12-07: four more actives and four living passives
        /// <summary>A passive that acts by itself: when it goes off, what it does, and its power (like an active's).</summary>
        static (string key, string name, string desc, ProcDef p, AbilityDef a) X(string key, string name, string desc, ProcWhen when, ProcDo act,
            int every = 1, float chance = 1f, float cd = 0f, float interval = 2f, float amount = 0f, float sec = 0f, float mult = 1f,
            float radius = 1.5f, int count = 1, Element el = Element.None, string proj = "bolt", int pierce = 0, Color? col = null)
        {
            Prim prim = act switch
            {
                ProcDo.Burst => Prim.Slam, ProcDo.Wave => Prim.Volley, ProcDo.Ring => Prim.Nova, ProcDo.Strike => Prim.Rain,
                ProcDo.Heal => Prim.Heal, ProcDo.Shield => Prim.Shield, ProcDo.Fury => Prim.Buff, ProcDo.Pulse => Prim.Aura, _ => Prim.Shield,
            };
            var p = new ProcDef { when = when, act = act, every = every, chance = chance, cd = cd, interval = interval, amount = amount, seconds = sec,
                                  color = col ?? (el != Element.None ? WeaponFx.ElementColor(el) : new Color(0.8f, 0.9f, 1f)) };
            var a = new AbilityDef { prim = prim, mult = mult, radius = radius, count = count, element = el, proj = proj, pierce = pierce, amount = amount, seconds = sec };
            return (key, name, desc, p, a);
        }

        /// <summary>Four more actives (F and G from the second and third roots at TERMOS, H and I under them at EXOS) and four
        /// passives that act on their own (two blows or reactions, an aura, and one deep in the branch).</summary>
        static void Extend(string cls, (string key, string name, string desc, string use, AbilityDef a)[] act,
                           (string key, string name, string desc, ProcDef p, AbilityDef a)[] fx)
        {
            var t = new List<SkillDef>(Trees[cls]);
            string Id(string k) => cls + "_" + k;
            var roots = t.FindAll(d => d.branch == 0 && d.kind == SkillKind.Active && d.row == 0);
            string[] par = { roots[1].id, roots[2].id, Id(act[0].key), Id(act[1].key) };
            int[] rows = { 2, 2, 4, 4 };
            for (int i = 0; i < 4; i++)
            {
                var x = act[i];
                t.Add(new SkillDef { id = Id(x.key), name = x.name, desc = x.desc, use = x.use, kind = SkillKind.Active, branch = 0, row = rows[i],
                                     maxRank = 2, ability = x.a, parent = par[i], level = BandLevel[rows[i] / 2] });
            }
            string[] ppar = { "p1", "p2", "f2", "p_aim" };
            int[] prow = { 1, 2, 3, 5 };
            for (int i = 0; i < 4; i++)
            {
                var x = fx[i];
                t.Add(new SkillDef { id = Id(x.key), name = x.name, desc = x.desc, kind = SkillKind.Passive, branch = 1, row = prow[i], maxRank = 2,
                                     parent = Id(ppar[i]), proc = x.p, ability = x.a, flag = "fx", level = BandLevel[prow[i] / 2] });
            }
            foreach (var d in t) d.needs = d.parent != null ? new[] { d.parent } : new string[0];
            Trees[cls] = t.ToArray();
            foreach (var d in t) ById[d.id] = d;
        }

        static void MoreSkills()
        {
            const Prim Dash = Prim.Dash, Whirl = Prim.Whirl, Slam = Prim.Slam, Volley = Prim.Volley, Nova = Prim.Nova, Zone = Prim.Zone, Rain = Prim.Rain,
                       Buff = Prim.Buff, Heal = Prim.Heal, Shield = Prim.Shield, Blink = Prim.Blink, Execute = Prim.Execute, Leap = Prim.Leap, Aura = Prim.Aura;
            const Element Fire = Element.Fire, Frost = Element.Frost, Holy = Element.Holy, Venom = Element.Venom;
            const ProcWhen Hit = ProcWhen.Hit, Crit = ProcWhen.Crit, Kill = ProcWhen.Kill, Roll = ProcWhen.Roll, Hurt = ProcWhen.Hurt, LowHp = ProcWhen.LowHp, AuraW = ProcWhen.Aura;
            const ProcDo Burst = ProcDo.Burst, Wave = ProcDo.Wave, Ring = ProcDo.Ring, Strike = ProcDo.Strike, HealP = ProcDo.Heal, ShieldP = ProcDo.Shield,
                         Fury = ProcDo.Fury, Pulse = ProcDo.Pulse, Ward = ProcDo.Ward;
            var gold = new Color(1f, 0.85f, 0.4f); var blood = new Color(0.9f, 0.2f, 0.25f); var steel = new Color(0.8f, 0.88f, 1f);
            var petal = new Color(1f, 0.6f, 0.8f); var leaf = new Color(0.5f, 0.9f, 0.45f); var arcane = new Color(0.7f, 0.5f, 1f);

            Extend("knight", new[]
            {
                A("embate", "Embate helado", Slam, "GOLPE AL SUELO QUE CONGELA ALREDEDOR.", null, mult: 1.7f, radius: 2f, el: Frost, cd: 11f, st: 26f),
                A("triple", "Estocada triple", Dash, "3 ACOMETIDAS QUE BUSCAN ENEMIGOS.", null, mult: 0.9f, dist: 2.6f, count: 3, cd: 11f, st: 28f),
                A("espadas", "Muralla de espadas", Nova, "10 ESPADAS SALEN A TU ALREDEDOR.", null, mult: 1f, count: 10, proj: "dagger", cd: 14f, st: 30f),
                A("juramento", "Juramento", Buff, "+4 ARMADURA Y +15% DAÑO 12 S.", null, buff: "guard", amount: 4f, sec: 12f, cd: 30f, st: 20f),
            }, new[]
            {
                X("contragolpe", "Contragolpe", "AL RECIBIR UN GOLPE, TAJO EN ÁREA.", Hurt, Burst, cd: 2f, mult: 0.8f, radius: 1.6f, col: steel),
                X("valor", "Aura de valor", "AURA: +1 ARMADURA Y TE CURAS SOLO.", AuraW, Ward, interval: 6f, amount: 1f, radius: 1.6f, col: gold),
                X("filo", "Filo cortante", "CADA 5 GOLPES, UN CORTE A DISTANCIA.", Hit, Wave, every: 5, mult: 1.2f, pierce: 2, col: steel),
                X("ejecutor", "Ejecutor", "CADA MUERTE: +20% DAÑO 5 S.", Kill, Fury, amount: 0.2f, sec: 5f, col: blood),
            });

            Extend("royal", new[]
            {
                A("muro", "Muro de escudos", Shield, "PARAS LOS 4 PRÓXIMOS GOLPES.", null, count: 4, sec: 6f, cd: 22f, st: 22f),
                A("carga_real", "Carga real", Dash, "CARGA LARGA ENVUELTA EN LUZ.", null, mult: 1.5f, dist: 5f, el: Holy, cd: 9f, st: 22f),
                A("decreto", "Decreto", Nova, "8 SAETAS DE LUZ A TU ALREDEDOR.", null, mult: 1.2f, count: 8, proj: "bolt", el: Holy, cd: 14f, st: 28f),
                A("corona", "Corona de luz", Aura, "6 PULSOS DE LUZ ALREDEDOR.", null, mult: 0.9f, radius: 2.4f, count: 6, el: Holy, cd: 22f, st: 30f),
            }, new[]
            {
                X("represalia", "Represalia", "AL RECIBIR UN GOLPE, ANILLO DE LUZ.", Hurt, Ring, cd: 4f, mult: 0.7f, count: 6, el: Holy),
                X("aura_real", "Aura real", "AURA: +2 ARMADURA.", AuraW, Ward, interval: 9f, amount: 2f, radius: 1.8f, col: gold),
                X("escudo_vivo", "Escudo vivo", "AL MATAR, A VECES GANAS UN ESCUDO.", Kill, ShieldP, chance: 0.3f, amount: 1f, sec: 8f, col: gold),
                X("juicio_c", "Martillo del juicio", "CRÍTICO: CAE UN RAYO DE LUZ.", Crit, Strike, cd: 1f, mult: 1.4f, radius: 1.1f, count: 1, el: Holy),
            });

            Extend("crusader", new[]
            {
                A("ardiente", "Lanza ardiente", Volley, "LANZA DE FUEGO QUE ATRAVIESA 3.", null, mult: 1.8f, pierce: 3, proj: "bolt", el: Fire, cd: 7f, st: 20f),
                A("cruz", "Cruz de luz", Nova, "4 LANZAS DE LUZ EN CRUZ.", null, mult: 2f, count: 4, proj: "bolt", el: Holy, cd: 9f, st: 22f),
                A("salto_c", "Salto del cruzado", Leap, "SALTAS Y CAES CON LUZ.", null, mult: 1.8f, radius: 2f, dist: 4.5f, el: Holy, cd: 10f, st: 26f),
                A("llamada", "Llamada celestial", Rain, "10 RAYOS SAGRADOS.", null, mult: 1.5f, radius: 1.2f, count: 10, el: Holy, cd: 22f, st: 36f),
            }, new[]
            {
                X("estigma", "Estigma", "CADA 6 GOLPES, UN RAYO SAGRADO.", Hit, Strike, every: 6, mult: 1.3f, radius: 1.1f, el: Holy),
                X("aura_sagrada", "Aura sagrada", "AURA: QUEMA CON LUZ A LOS CERCANOS.", AuraW, Pulse, interval: 1.5f, mult: 0.25f, radius: 2f, el: Holy),
                X("fervor", "Fervor", "CADA MUERTE TE CURA 2.", Kill, HealP, amount: 2f, col: gold),
                X("martirio", "Martirio", "CASI MUERTO: ANILLO DE LUZ Y CURA 4.", LowHp, Ring, cd: 60f, mult: 1.2f, count: 12, amount: 4f, el: Holy),
            });

            Extend("dark", new[]
            {
                A("arrojadiza", "Hacha arrojadiza", Volley, "LANZAS EL HACHA: ATRAVIESA 2.", null, mult: 2f, pierce: 2, proj: "dagger", cd: 6f, st: 18f),
                A("pisoton", "Pisotón", Slam, "TEMBLOR ENORME A TU ALREDEDOR.", null, mult: 1.4f, radius: 2.8f, cd: 9f, st: 26f),
                A("decapitar", "Decapitar", Execute, "TAJO BRUTAL: EL DOBLE A HERIDOS.", null, mult: 5f, radius: 1.3f, cd: 16f, st: 34f),
                A("hoguera", "Hoguera de sangre", Aura, "5 PULSOS DE FUEGO ALREDEDOR.", null, mult: 1f, radius: 2.3f, count: 5, el: Fire, cd: 22f, st: 34f),
            }, new[]
            {
                X("hirviente", "Sangre hirviente", "AL RECIBIR UN GOLPE, ESTALLAS EN FUEGO.", Hurt, Burst, cd: 3f, mult: 0.9f, radius: 1.8f, el: Fire),
                X("aura_sangre", "Aura de sangre", "AURA: ENVENENA A LOS CERCANOS.", AuraW, Pulse, interval: 2f, mult: 0.3f, radius: 2.2f, el: Venom, col: blood),
                X("rabia", "Rabia", "CADA 4 GOLPES, UN HACHAZO EXTRA.", Hit, Burst, every: 4, mult: 0.8f, radius: 1.2f, col: blood),
                X("matanza", "Sed de matanza", "CADA MUERTE: +25% DAÑO 4 S.", Kill, Fury, amount: 0.25f, sec: 4f, col: blood),
            });

            Extend("merc", new[]
            {
                A("abrojos", "Abrojos", Zone, "PÚAS VENENOSAS A TUS PIES.", null, mult: 1.2f, radius: 2.2f, delay: 0.5f, el: Venom, cd: 10f, st: 18f),
                A("punal", "Puñal envenenado", Volley, "3 PUÑALES CON VENENO.", null, mult: 1f, count: 3, spread: 20f, proj: "dagger", el: Venom, cd: 6f, st: 15f),
                A("emboscada", "Emboscada", Blink, "APARECES DELANTE Y APUÑALAS.", null, mult: 1.4f, arrive: 1.8f, dist: 3.5f, cd: 8f, st: 18f),
                A("fragmentos", "Bomba de metralla", Zone, "UNA BOMBA ESTALLA DELANTE.", null, mult: 2.8f, radius: 2.5f, dist: 3f, delay: 0.8f, el: Fire, cd: 16f, st: 30f),
            }, new[]
            {
                X("rodar", "Rodar y cortar", "AL RODAR, LANZAS 5 PUÑALES.", Roll, Ring, cd: 2f, mult: 0.6f, count: 5, proj: "dagger", col: steel),
                X("nube", "Nube tóxica", "AURA: NUBE DE VENENO A TU ALREDEDOR.", AuraW, Pulse, interval: 2f, mult: 0.2f, radius: 1.8f, el: Venom),
                X("espalda", "Golpe por la espalda", "CRÍTICO: VENENO EN EL OBJETIVO.", Crit, Burst, cd: 1f, mult: 0.8f, radius: 1.1f, el: Venom),
                X("carronero", "Carroñero", "AL MATAR, A VECES TE CURAS 2.", Kill, HealP, chance: 0.35f, amount: 2f, col: leaf),
            });

            Extend("mage", new[]
            {
                A("cadena", "Cadena de rayos", Rain, "5 RAYOS SOBRE LOS CERCANOS.", null, mult: 1.3f, radius: 0.9f, count: 5, cd: 9f, st: 22f),
                A("muro_hielo", "Muro de hielo", Zone, "UN ESTALLIDO DE HIELO DELANTE.", null, mult: 1.6f, radius: 2.6f, dist: 2f, delay: 0.3f, el: Frost, cd: 12f, st: 24f),
                A("cometa", "Cometas", Volley, "3 COMETAS QUE EXPLOTAN.", null, mult: 1.8f, count: 3, spread: 25f, radius: 1.3f, proj: "fire", el: Fire, explode: true, cd: 10f, st: 28f),
                A("singularidad", "Singularidad", Aura, "8 PULSOS ARCANOS ALREDEDOR.", null, mult: 0.9f, radius: 2.8f, count: 8, cd: 24f, st: 40f),
            }, new[]
            {
                X("eco", "Eco arcano", "CADA 4 GOLPES, UNA SAETA EXTRA.", Hit, Wave, every: 4, mult: 1f, col: arcane),
                X("aura_glacial", "Aura glacial", "AURA: CONGELA A LOS CERCANOS.", AuraW, Pulse, interval: 1.8f, mult: 0.2f, radius: 2.2f, el: Frost),
                X("escarcha", "Paso de escarcha", "AL RODAR, ESTALLIDO DE HIELO.", Roll, Burst, cd: 2f, mult: 0.7f, radius: 2f, el: Frost),
                X("sobrecarga", "Sobrecarga", "CRÍTICO: 2 RAYOS ARCANOS.", Crit, Strike, cd: 1.5f, mult: 1f, radius: 1f, count: 2, col: arcane),
            });

            Extend("blade", new[]
            {
                A("cruzado", "Corte cruzado", Whirl, "2 CORTES CRUZADOS DE HIELO.", null, mult: 1.3f, radius: 1.6f, count: 2, el: Frost, cd: 7f, st: 20f),
                A("abanico_d", "Abanico de dagas", Volley, "6 DAGAS EN ABANICO.", null, mult: 0.7f, count: 6, spread: 50f, proj: "dagger", cd: 7f, st: 18f),
                A("reflejo", "Reflejo", Shield, "ESQUIVAS LOS 2 PRÓXIMOS GOLPES.", null, count: 2, sec: 5f, cd: 14f, st: 15f),
                A("sombras", "Mil sombras", Dash, "5 ACOMETIDAS VENENOSAS.", null, mult: 0.8f, dist: 2.5f, count: 5, el: Venom, cd: 20f, st: 36f),
            }, new[]
            {
                X("contra", "Contraataque", "AL RODAR, CORTAS ALREDEDOR.", Roll, Burst, cd: 1.5f, mult: 1f, radius: 1.5f, col: steel),
                X("aura_filo", "Aura de filo", "AURA: CUCHILLAS QUE GIRAN.", AuraW, Pulse, interval: 1.2f, mult: 0.2f, radius: 1.7f, col: steel),
                X("sangrado", "Sangrado", "CADA 3 GOLPES, VENENO.", Hit, Burst, every: 3, mult: 0.5f, radius: 1f, el: Venom),
                X("danza_e", "Danza eterna", "CADA MUERTE: +15% DAÑO 6 S.", Kill, Fury, amount: 0.15f, sec: 6f, col: petal),
            });

            Extend("paladin", new[]
            {
                A("cegadora", "Luz cegadora", Nova, "8 DESTELLOS SAGRADOS ALREDEDOR.", null, mult: 1f, count: 8, proj: "bolt", el: Holy, cd: 10f, st: 22f),
                A("circulo", "Círculo sagrado", Zone, "EL SUELO ESTALLA EN LUZ.", null, mult: 1.5f, radius: 2.6f, delay: 0.4f, el: Holy, cd: 12f, st: 24f),
                A("bendicion_m", "Bendición mayor", Heal, "CURAS 8 Y 1 POR S DURANTE 6 S.", null, amount: 8f, sec: 6f, cd: 20f, st: 22f),
                A("angel", "Ángel guardián", Shield, "PARAS LOS 4 PRÓXIMOS GOLPES.", null, count: 4, sec: 12f, cd: 28f, st: 28f),
            }, new[]
            {
                X("gracia_d", "Gracia divina", "AL RECIBIR UN GOLPE, A VECES TE CURAS.", Hurt, HealP, chance: 0.25f, cd: 1f, amount: 2f, col: gold),
                X("aura_cura", "Aura de curación", "AURA: TE CURAS CADA POCO.", AuraW, Ward, interval: 4f, amount: 0f, radius: 1.8f, col: leaf),
                X("castigo_s", "Castigo sagrado", "CADA 5 GOLPES, UN RAYO DE LUZ.", Hit, Strike, every: 5, mult: 1.3f, radius: 1.1f, el: Holy),
                X("resurgir", "Resurgir", "CASI MUERTA: ESCUDO DE 3 Y CURA 5.", LowHp, ShieldP, cd: 90f, amount: 3f, sec: 8f, col: gold),
            });

            Extend("ranger", new[]
            {
                A("venenosa", "Flecha venenosa", Volley, "FLECHA QUE ENVENENA Y ATRAVIESA 2.", null, mult: 2f, pierce: 2, proj: "arrow", el: Venom, cd: 6f, st: 16f),
                A("cepo", "Trampa de cepo", Zone, "UNA TRAMPA HELADA A TUS PIES.", null, mult: 1.8f, radius: 1.8f, delay: 0.9f, el: Frost, cd: 11f, st: 18f),
                A("escarcha_f", "Flechas de escarcha", Volley, "3 FLECHAS QUE CONGELAN.", null, mult: 1.4f, count: 3, spread: 18f, proj: "arrow", el: Frost, cd: 8f, st: 20f),
                A("tormenta_f", "Tormenta de flechas", Rain, "16 FLECHAS DEL CIELO.", null, mult: 0.9f, radius: 0.9f, count: 16, cd: 24f, st: 38f),
            }, new[]
            {
                X("aguila", "Ojo de águila", "CRÍTICO: 2 FLECHAS EXTRA.", Crit, Wave, cd: 1f, mult: 0.8f, count: 2, proj: "arrow", col: leaf),
                X("aura_bosque", "Aura del bosque", "AURA: TE CURAS Y ESQUIVAS MÁS.", AuraW, Ward, interval: 6f, amount: 1f, radius: 1.7f, col: leaf),
                X("paso_ligero", "Salto y disparo", "AL RODAR, ANILLO DE FLECHAS.", Roll, Ring, cd: 2.5f, mult: 0.6f, count: 6, proj: "arrow", col: leaf),
                X("cazadora", "Cazadora", "CADA MUERTE: +20% DAÑO 5 S.", Kill, Fury, amount: 0.2f, sec: 5f, col: leaf),
            });

            Extend("samurai", new[]
            {
                A("viento", "Corte del viento", Volley, "UNA ONDA DE VIENTO QUE ATRAVIESA 3.", null, mult: 2f, pierce: 3, proj: "bolt", cd: 6f, st: 18f),
                A("espiritu", "Espíritu de batalla", Buff, "+25% DAÑO 10 S.", null, buff: "dmg", amount: 0.25f, sec: 10f, cd: 24f, st: 15f),
                A("cerezo", "Flor de cerezo", Nova, "10 PÉTALOS AFILADOS ALREDEDOR.", null, mult: 0.9f, count: 10, proj: "dagger", cd: 12f, st: 26f),
                A("tajo_dragon", "Tajo del dragón", Execute, "TAJO DE FUEGO: EL DOBLE A HERIDOS.", null, mult: 5f, radius: 1.8f, dist: 3f, el: Fire, cd: 20f, st: 36f),
            }, new[]
            {
                X("filo_viento", "Filo del viento", "CADA 5 GOLPES, UNA ONDA DE VIENTO.", Hit, Wave, every: 5, mult: 1.2f, pierce: 2, col: steel),
                X("petalos", "Aura de pétalos", "AURA: PÉTALOS QUE CORTAN.", AuraW, Pulse, interval: 1.6f, mult: 0.22f, radius: 1.9f, col: petal),
                X("contra_p", "Contra perfecta", "AL RODAR, UN CORTE CIRCULAR.", Roll, Burst, cd: 1.5f, mult: 1.2f, radius: 1.6f, col: steel),
                X("ultimo", "Último corte", "AL MATAR, A VECES UN RAYO AL SIGUIENTE.", Kill, Strike, chance: 0.5f, mult: 1.2f, radius: 1f, count: 1, col: petal),
            });
        }

        // ================================================================ the ten trees
        static SkillDB()
        {
            const Prim Dash = Prim.Dash, Whirl = Prim.Whirl, Slam = Prim.Slam, Volley = Prim.Volley, Nova = Prim.Nova, Zone = Prim.Zone, Rain = Prim.Rain,
                       Buff = Prim.Buff, Heal = Prim.Heal, Shield = Prim.Shield, Blink = Prim.Blink, Execute = Prim.Execute, Leap = Prim.Leap, Aura = Prim.Aura;
            const Element Fire = Element.Fire, Frost = Element.Frost, Holy = Element.Holy, Venom = Element.Venom;

            Klass("knight", new[]
            {
                A("carga", "Carga", Dash, "CARGAS HACIA DELANTE Y GOLPEAS A TODO LO QUE CRUZAS.", "Para cerrar distancia con arqueros y magos, o atravesar un grupo y salir del cerco.", mult: 1.3f, dist: 4f, cd: 7f, st: 20f),
                A("torbellino", "Torbellino", Whirl, "GIRAS 3 VECES CON LA ESPADA GOLPEANDO A TODOS ALREDEDOR.", "Cuando te rodean: limpia el círculo y te da aire.", mult: 0.7f, radius: 1.7f, count: 3, cd: 9f, st: 25f),
                A("grito", "Grito de guerra", Buff, "+30% DE DAÑO DURANTE 8 S.", "Antes de un jefe o de un grupo grande, para acabar el combate antes.", buff: "dmg", amount: 0.3f, sec: 8f, cd: 20f, st: 15f),
                A("demoledor", "Golpe demoledor", Slam, "GOLPEAS EL SUELO: GRAN DAÑO Y DERRIBAS A LOS QUE ESTÉN CERCA.", "Rompe la presión de los grupos y los aleja de ti.", mult: 2f, radius: 2.2f, cd: 10f, st: 30f),
                A("tajo_rey", "Tajo del rey", Execute, "UN TAJO DEVASTADOR AL FRENTE: EL DOBLE CONTRA ENEMIGOS HERIDOS.", "Para rematar a un jefe o a un élite cuando les queda poca vida.", mult: 4.5f, radius: 1.3f, cd: 18f, st: 35f),
            }, new[] { (0, "fire"), (1, "wide"), (2, "long"), (1, "leech"), (3, "frost"), (2, "quick"), (4, "holy"), (4, "power") }, new[]
            {
                P("Esgrima", M(meleePct: 0.06f), null, 3), P("Temple", M(hp: 3), null, 3), P("Tajo amplio", M(crit: 0.03f), "cleave"), P("Guardia firme", M(armor: 1), null, 2),
                P("Furia", M(), "berserk"), P("Precisión", M(crit: 0.04f), null, 2), P("Segundo aliento", M(stamina: 10), "regen"),
                P("Maestro de armas", M(meleePct: 0.15f), "whirl"), P("Muro de acero", M(hp: 6), "bulwark"),
            });

            Klass("royal", new[]
            {
                A("embestida", "Embestida de escudo", Dash, "TE LANZAS CON EL ESCUDO POR DELANTE Y DERRIBAS A LOS QUE ALCANZAS.", "Aparta enemigos y abre hueco; separa a un élite de su grupo.", mult: 1f, dist: 3f, cd: 6f, st: 18f),
                A("egida", "Égida", Shield, "LOS PRÓXIMOS 3 GOLPES NO TE HACEN DAÑO (8 S).", "Para aguantar el ataque fuerte de un jefe o salir de un cerco sin perder vida.", count: 3, sec: 8f, cd: 16f, st: 20f),
                A("estandarte", "Estandarte", Buff, "+3 DE ARMADURA Y +15% DE DAÑO DURANTE 10 S.", "Planta el estandarte antes de una pelea larga.", buff: "guard", amount: 3f, sec: 10f, cd: 22f, st: 15f),
                A("martillo", "Martillo del rey", Slam, "UN GOLPE DE ESCUDO CONTRA EL SUELO QUE DERRIBA A TODOS ALREDEDOR.", "Para cortar el ataque de un grupo y contraatacar.", mult: 1.8f, radius: 2.4f, cd: 11f, st: 28f),
                A("juicio", "Juicio real", Rain, "CAEN 6 RAYOS DE LUZ SOBRE LOS ENEMIGOS CERCANOS.", "Castiga a todos a la vez, sobre todo a demonios.", mult: 1.6f, radius: 1.3f, count: 6, el: Holy, cd: 20f, st: 30f),
            }, new[] { (0, "holy"), (1, "wide"), (2, "long"), (1, "quick"), (3, "frost"), (2, "power"), (4, "wide"), (4, "power") }, new[]
            {
                P("Disciplina", M(meleePct: 0.06f), null, 3), P("Coraza real", M(hp: 3), null, 3), P("Embestida", M(stamina: 10), "cleave"), P("Muralla", M(armor: 1), null, 2),
                P("Juicio del rey", M(meleeDmg: 1), "holy"), P("Golpe certero", M(crit: 0.04f), null, 2), P("Baluarte", M(armor: 1), "regen"),
                P("Guardia de la corona", M(meleePct: 0.15f), "whirl"), P("Inquebrantable", M(hp: 8), "bulwark"),
            });

            Klass("crusader", new[]
            {
                A("estocada", "Estocada celestial", Dash, "TE LANZAS CON LA LANZA POR DELANTE ENVUELTO EN LUZ.", "Cruza el campo y castiga a lo que encuentres en el camino.", mult: 1.4f, dist: 4f, el: Holy, cd: 7f, st: 20f),
                A("lanza_luz", "Lanza de luz", Volley, "LANZAS UNA LANZA DE LUZ QUE ATRAVIESA A 4 ENEMIGOS.", "Para atacar a distancia a una fila de enemigos.", mult: 2f, count: 1, pierce: 4, proj: "bolt", el: Holy, cd: 6f, st: 18f),
                A("bendicion", "Bendición", Heal, "TE CURAS 5 Y LUEGO 1 POR SEGUNDO DURANTE 6 S.", "Para recuperarte en medio del combate sin gastar vendas.", amount: 5f, sec: 6f, cd: 18f, st: 15f),
                A("lluvia", "Lluvia sagrada", Rain, "CAEN 6 RAYOS SAGRADOS SOBRE LOS ENEMIGOS.", "Limpia grupos enteros, sobre todo de no muertos.", mult: 1.4f, radius: 1.2f, count: 6, el: Holy, cd: 14f, st: 28f),
                A("ira", "Ira divina", Nova, "UN ANILLO DE 12 LANZAS DE LUZ EN TODAS DIRECCIONES.", "Cuando te rodean muchos: los golpea a todos a la vez.", mult: 1.6f, count: 12, proj: "bolt", el: Holy, cd: 20f, st: 35f),
            }, new[] { (0, "wide"), (1, "power"), (2, "power"), (1, "wide"), (3, "fire"), (2, "quick"), (4, "power"), (4, "leech") }, new[]
            {
                P("Fe ardiente", M(meleePct: 0.06f), null, 3), P("Voto", M(hp: 2, healPct: 0.05f), null, 3), P("Lanza larga", M(crit: 0.03f), "cleave"), P("Penitencia", M(armor: 1), null, 2),
                P("Llama purificadora", M(meleeDmg: 1), "fire_blade"), P("Puntería sagrada", M(crit: 0.04f), null, 2), P("Mártir", M(hp: 2), "killheal"),
                P("Cruzada", M(meleePct: 0.15f), "whirl"), P("Fe inquebrantable", M(healPct: 0.2f), "bulwark"),
            });

            Klass("dark", new[]
            {
                A("salto", "Salto brutal", Leap, "SALTAS HACIA DELANTE Y CAES CON EL HACHA SOBRE LOS ENEMIGOS.", "Para caer en medio de un grupo o alcanzar a un arquero.", mult: 1.6f, radius: 1.8f, dist: 4f, cd: 8f, st: 25f),
                A("torbellino", "Torbellino de sangre", Whirl, "GIRAS 4 VECES CON EL HACHA ALREDEDOR TUYO.", "Contra grupos: cada vuelta golpea a todos.", mult: 0.7f, radius: 1.8f, count: 4, cd: 10f, st: 28f),
                A("frenesi", "Frenesí", Buff, "+40% DE DAÑO Y CADA GOLPE PUEDE CURARTE, DURANTE 8 S.", "Entra en frenesí y no pares de golpear: te curas mientras matas.", buff: "frenzy", amount: 0.4f, sec: 8f, cd: 22f, st: 15f),
                A("sismico", "Hachazo sísmico", Slam, "UN HACHAZO CONTRA EL SUELO QUE HACE TEMBLAR TODO ALREDEDOR.", "El golpe más fuerte del hachero contra un grupo.", mult: 2.2f, radius: 2.6f, cd: 12f, st: 32f),
                A("carniceria", "Carnicería", Whirl, "7 VUELTAS SALVAJES CON EL HACHA EN UN ÁREA GRANDE.", "Lo último del hachero: destroza todo lo que te rodea.", mult: 0.8f, radius: 2.2f, count: 7, cd: 20f, st: 40f),
            }, new[] { (0, "fire"), (1, "leech"), (2, "long"), (1, "wide"), (3, "power"), (2, "quick"), (4, "leech"), (4, "fire") }, new[]
            {
                P("Brutalidad", M(meleePct: 0.08f), null, 3), P("Piel curtida", M(hp: 3), null, 3), P("Hachazo", M(meleeDmg: 1), "cleave"), P("Sed de sangre", M(hp: 1), "lifesteal", 2),
                P("Furia", M(), "berserk"), P("Golpe salvaje", M(crit: 0.04f), null, 2), P("Festín", M(), "killheal"),
                P("Carnicero", M(meleePct: 0.2f), "whirl"), P("Inmortal", M(hp: 8), "regen"),
            });

            Klass("merc", new[]
            {
                A("humo", "Bomba de humo", Blink, "SALTAS ATRÁS Y DEJAS UNA NUBE DE VENENO DONDE ESTABAS.", "Para escapar de un cerco y que te persigan a través del veneno.", mult: 0.8f, radius: 1.6f, dist: -3f, el: Venom, cd: 9f, st: 15f),
                A("cuchillas", "Cuchillas", Volley, "LANZAS 5 CUCHILLOS EN ABANICO.", "Ataque a distancia barato para debilitar antes de entrar.", mult: 0.8f, count: 5, spread: 40f, proj: "dagger", cd: 6f, st: 15f),
                A("golpe_bajo", "Golpe bajo", Execute, "UN GOLPE TRAICIONERO: EL DOBLE CONTRA ENEMIGOS HERIDOS.", "Remata a los enemigos que huyen o a los élites tocados.", mult: 3f, radius: 1.1f, cd: 10f, st: 20f),
                A("trampa", "Trampa", Zone, "DEJAS UNA TRAMPA A TUS PIES QUE ESTALLA AL MOMENTO.", "Ponla y retrocede: los que te sigan caen en ella.", mult: 2.2f, radius: 1.8f, delay: 0.9f, cd: 12f, st: 20f),
                A("lluvia", "Lluvia de acero", Rain, "8 PUÑALES CAEN SOBRE LOS ENEMIGOS CERCANOS.", "Castiga a todo un grupo sin acercarte.", mult: 1.2f, radius: 1.1f, count: 8, cd: 18f, st: 30f),
            }, new[] { (0, "long"), (1, "venom"), (2, "power"), (1, "wide"), (3, "fire"), (2, "quick"), (4, "wide"), (4, "venom") }, new[]
            {
                P("Oficio", M(meleePct: 0.06f), null, 3), P("Esquiva", M(dodge: 0.03f, speed: 0.02f), null, 3), P("Hoja helada", M(meleeDmg: 1), "frost_blade"), P("Cuero curtido", M(hp: 2), null, 2),
                P("Botín", M(coinPct: 0.15f), "killheal"), P("Golpe sucio", M(crit: 0.05f), null, 2), P("Sangre fría", M(), "lifesteal"),
                P("Veterano", M(meleePct: 0.15f, crit: 0.05f), "whirl"), P("Superviviente", M(dodge: 0.05f), "bulwark"),
            });

            Klass("mage", new[]
            {
                A("bola", "Bola de fuego", Volley, "LANZAS UNA GRAN BOLA DE FUEGO QUE EXPLOTA AL CHOCAR.", "Daño en área a distancia: perfecta contra grupos que se acercan.", mult: 2.2f, count: 1, radius: 1.4f, proj: "fire", el: Fire, explode: true, cd: 5f, st: 18f),
                A("nova", "Nova de escarcha", Nova, "UN ANILLO DE 10 SAETAS DE HIELO A TU ALREDEDOR.", "Cuando te rodean: los daña y los frena para que puedas alejarte.", mult: 1f, count: 10, proj: "bolt", el: Frost, cd: 10f, st: 22f),
                A("teleport", "Teletransporte", Blink, "DESAPARECES Y APARECES 4 PASOS MÁS ALLÁ.", "La defensa del mago: sal del cerco o esquiva el ataque de un jefe.", dist: 4f, cd: 6f, st: 10f),
                A("meteoro", "Meteoro", Zone, "UN METEORO CAE DELANTE DE TI Y LO ARRASA TODO.", "El hechizo más fuerte contra grupos: apunta y espera el impacto.", mult: 3f, radius: 2.2f, dist: 3.5f, delay: 1f, el: Fire, cd: 14f, st: 30f),
                A("tormenta", "Tormenta arcana", Rain, "12 RAYOS ARCANOS CAEN SOBRE LOS ENEMIGOS CERCANOS.", "Lo último del mago: destruye todo lo que hay a tu alrededor.", mult: 1.2f, radius: 1.1f, count: 12, cd: 22f, st: 40f),
            }, new[] { (0, "wide"), (1, "wide"), (2, "quick"), (1, "power"), (3, "power"), (2, "long"), (4, "frost"), (4, "power") }, new[]
            {
                P("Saeta afilada", M(magicDmg: 1), null, 3), P("Mente clara", M(stamina: 8, staminaRegen: 0.1f), null, 3), P("Saeta de fuego", M(magicDmg: 1), "bolt_fire"), P("Barrera mística", M(hp: 3), null, 2),
                P("Saeta triple", M(), "bolt_split"), P("Foco arcano", M(crit: 0.04f), null, 2), P("Saeta de escarcha", M(), "bolt_frost"),
                P("Nova arcana", M(magicDmg: 2), "bolt_nova"), P("Lanza arcana", M(magicDmg: 1), "bolt_pierce"),
            });

            Klass("blade", new[]
            {
                A("sombra", "Paso de sombra", Blink, "APARECES 3 PASOS MÁS ALLÁ Y ATACAS AL LLEGAR.", "Entra y sal del combate a tu ritmo, golpeando por la espalda.", mult: 1f, arrive: 1.6f, dist: 3.2f, cd: 6f, st: 15f),
                A("danza", "Danza de cuchillas", Whirl, "5 GIROS RÁPIDOS CON EL ESTOQUE.", "Contra grupos pequeños: golpes rápidos a todos.", mult: 0.5f, radius: 1.5f, count: 5, cd: 8f, st: 22f),
                A("letal", "Estocada letal", Execute, "UNA ESTOCADA PRECISA: EL DOBLE CONTRA ENEMIGOS HERIDOS.", "Remata a cualquier enemigo tocado.", mult: 3.5f, radius: 1f, cd: 12f, st: 20f),
                A("mil", "Mil cortes", Dash, "3 ACOMETIDAS SEGUIDAS QUE BUSCAN AL ENEMIGO MÁS CERCANO.", "Persigue y castiga a varios enemigos en un instante.", mult: 0.9f, dist: 3f, count: 3, cd: 12f, st: 30f),
                A("tormenta", "Tormenta de acero", Whirl, "9 GIROS DE ACERO HELADO EN UN ÁREA AMPLIA.", "Lo último de la espadachina: congela y corta a todos.", mult: 0.6f, radius: 2f, count: 9, el: Frost, cd: 20f, st: 38f),
            }, new[] { (0, "power"), (1, "frost"), (2, "quick"), (1, "wide"), (3, "venom"), (2, "power"), (4, "leech"), (4, "wide") }, new[]
            {
                P("Filo", M(crit: 0.04f), null, 3), P("Danza", M(speed: 0.03f, dodge: 0.02f), null, 3), P("Sangría", M(), "lifesteal"), P("Paso de sombra", M(stamina: 10, staminaRegen: 0.15f), null, 2),
                P("Filo de escarcha", M(meleeDmg: 1), "frost_blade"), P("Estocada", M(meleePct: 0.1f), null, 2), P("Esquiva perfecta", M(dodge: 0.04f), "regen"),
                P("Tormenta de acero", M(meleePct: 0.2f), "whirl"), P("Intocable", M(dodge: 0.06f, speed: 0.05f), "bulwark"),
            });

            Klass("paladin", new[]
            {
                A("luz", "Luz sanadora", Heal, "TE CURAS 6 DE VIDA AL INSTANTE.", "Tu curación de emergencia, sin gastar objetos.", amount: 6f, cd: 12f, st: 15f),
                A("martillo", "Martillo sagrado", Slam, "UN GOLPE DE MAZA SAGRADA CONTRA EL SUELO.", "Daña y derriba a los que te rodean, sobre todo a no muertos.", mult: 1.6f, radius: 2f, el: Holy, cd: 9f, st: 25f),
                A("escudo", "Escudo de fe", Shield, "LOS PRÓXIMOS 2 GOLPES NO TE HACEN DAÑO (10 S).", "Para aguantar lo peor de un jefe.", count: 2, sec: 10f, cd: 16f, st: 18f),
                A("consagracion", "Consagración", Aura, "EL SUELO A TU ALREDEDOR ARDE CON LUZ: 4 PULSOS SAGRADOS.", "Quédate en medio del grupo y deja que la luz los queme.", mult: 0.8f, radius: 2.2f, count: 4, el: Holy, cd: 16f, st: 25f),
                A("milagro", "Milagro", Heal, "TE CURAS 15 Y LIBERAS UN ANILLO DE 12 RAYOS SAGRADOS.", "Lo último de la sacerdotisa: se salva y castiga a la vez.", amount: 15f, count: 12, mult: 1.2f, el: Holy, cd: 30f, st: 35f),
            }, new[] { (0, "power"), (1, "wide"), (2, "wide"), (1, "quick"), (3, "long"), (2, "long"), (4, "quick"), (4, "power") }, new[]
            {
                P("Gracia", M(healPct: 0.1f), null, 3), P("Vigor sagrado", M(hp: 3), null, 3), P("Castigo", M(meleePct: 0.08f), "holy"), P("Égida", M(armor: 1), null, 2),
                P("Comunión", M(meleeDmg: 1), "lifesteal"), P("Fe", M(crit: 0.04f), null, 2), P("Plegaria", M(hp: 2), "regen"),
                P("Santa de Aurelith", M(hp: 6), "whirl"), P("Mártir de la luz", M(healPct: 0.2f), "killheal"),
            });

            Klass("ranger", new[]
            {
                A("cargado", "Disparo cargado", Volley, "UNA FLECHA POTENTE QUE ATRAVIESA A 5 ENEMIGOS.", "Contra filas de enemigos o para abrir con mucho daño.", mult: 3f, count: 1, pierce: 5, proj: "arrow", cd: 5f, st: 15f),
                A("abanico", "Abanico", Volley, "7 FLECHAS EN UN ABANICO MUY ABIERTO.", "Para frenar a un grupo que se acerca.", mult: 0.8f, count: 7, spread: 70f, proj: "arrow", cd: 7f, st: 20f),
                A("salto", "Salto atrás", Blink, "SALTAS HACIA ATRÁS PARA RECUPERAR DISTANCIA.", "La arquera vive de la distancia: aléjate y sigue disparando.", dist: -3.5f, cd: 5f, st: 10f),
                A("lluvia", "Lluvia de flechas", Rain, "10 FLECHAS CAEN SOBRE LOS ENEMIGOS CERCANOS.", "Castiga a un grupo entero desde lejos.", mult: 1f, radius: 1f, count: 10, cd: 14f, st: 28f),
                A("cazador", "Flecha del cazador", Volley, "UNA FLECHA EN LLAMAS QUE ATRAVIESA TODO Y EXPLOTA.", "Lo último de la arquera: daño enorme en línea recta.", mult: 6f, count: 1, pierce: 99, radius: 1.6f, explode: true, proj: "arrow", el: Fire, cd: 18f, st: 35f),
            }, new[] { (0, "fire"), (1, "venom"), (2, "quick"), (1, "wide"), (3, "fire"), (2, "long"), (4, "power"), (4, "wide") }, new[]
            {
                P("Puntería", M(arrowDmg: 1), null, 3), P("Pies ligeros", M(speed: 0.04f, dodge: 0.02f), null, 3), P("Disparo múltiple", M(crit: 0.03f), "arrow_multi"), P("Capa de montaraz", M(hp: 2, dodge: 0.02f), null, 2),
                P("Flecha ígnea", M(arrowDmg: 1), "arrow_fire"), P("Ojo de halcón", M(crit: 0.04f), null, 2), P("Carcaj eterno", M(stamina: 8), "thrift"),
                P("Lluvia de flechas", M(arrowDmg: 2), "arrow_volley"), P("Flecha perforante", M(arrowDmg: 1), "arrow_pierce"),
            });

            Klass("samurai", new[]
            {
                A("iaido", "Iaido", Dash, "DESENVAINAS Y CRUZAS AL ENEMIGO DE UN SOLO CORTE.", "Entra en combate con un golpe fuerte y sal del alcance.", mult: 1.6f, dist: 4f, cd: 7f, st: 20f),
                A("luna", "Corte de luna", Whirl, "2 CORTES CIRCULARES AMPLIOS Y POTENTES.", "Golpea a todo lo que te rodea con fuerza.", mult: 1.1f, radius: 1.9f, count: 2, cd: 8f, st: 22f),
                A("meditacion", "Meditación", Buff, "+25% DE CRÍTICO Y TE CURAS 3, DURANTE 8 S.", "Concéntrate antes de un duelo importante.", buff: "focus", amount: 0.25f, sec: 8f, cd: 20f, st: 10f),
                A("vacio", "Tajo del vacío", Execute, "UN CORTE DE LARGO ALCANCE: EL DOBLE CONTRA ENEMIGOS HERIDOS.", "Remata desde lejos a un enemigo tocado.", mult: 3.2f, radius: 1.4f, dist: 2.5f, cd: 12f, st: 25f),
                A("dragon", "Danza del dragón", Dash, "3 ACOMETIDAS DE FUEGO QUE BUSCAN A LOS ENEMIGOS.", "Lo último del samurái: arrasa a varios enemigos con fuego.", mult: 1.2f, dist: 3f, count: 3, el: Fire, cd: 20f, st: 38f),
            }, new[] { (0, "frost"), (1, "wide"), (2, "long"), (1, "leech"), (3, "power"), (2, "quick"), (4, "power"), (4, "wide") }, new[]
            {
                P("Kenjutsu", M(meleePct: 0.07f), null, 3), P("Zen", M(stamina: 8, hp: 2), null, 3), P("Corte amplio", M(meleeDmg: 1), "cleave"), P("Armadura lacada", M(armor: 1), null, 2),
                P("Honor", M(), "berserk"), P("Iaijutsu", M(crit: 0.05f), null, 2), P("Meditación interior", M(hp: 2), "regen"),
                P("Danza del dragón", M(meleePct: 0.2f), "whirl"), P("Sin miedo", M(hp: 6), "bulwark"),
            });
            MoreSkills();
        }

        /// <summary>The power of an active at a rank with its learned improvements (for the panel and the HUD).</summary>
        public static bool HasMod(PlayerState s, string abilityId, string type) => s.Skill("m:" + abilityId + ":" + type);
    }
}
