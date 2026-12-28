using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The 27 bosses redrawn one by one (2026-12-26, Tools/CharAnim/jefes27*.py): each has its own body, projectile, eruption, slash,
    /// particles (Resources/JefeFx), two abilities and roar (Resources/WorldAudio/sfx_rugido_*). Names, life and rewards stay in CaveBoss, SouthDungeon and Hell.txt.</summary>
    public static class JefeDB
    {
        public class Row
        {
            public string id, a, b, voice, illness = "", pattern = ""; public EnemyKind kind; public AIProfile ai; public int hp, dmg, xp; public float speed; public bool ranged, falls, heavy, dry;
            public Color c; public Element el; public EnemySkill.Move ma, mb; public int na, nb; public (string, float)[] loot;
        }
        const EnemyKind O = EnemyKind.Orc, D = EnemyKind.Demon, B = EnemyKind.BloodMonster;
        const AIProfile Bru = AIProfile.Brute, Cha = AIProfile.Charger, Due = AIProfile.Duelist, Cas = AIProfile.Caster;
        const EnemySkill.Move Slam = EnemySkill.Move.Slam, Whirl = EnemySkill.Move.Whirl, Leap = EnemySkill.Move.Leap, Dash = EnemySkill.Move.Dash, Spikes = EnemySkill.Move.Spikes, Pillars = EnemySkill.Move.Pillars, Volley = EnemySkill.Move.Volley, Nova = EnemySkill.Move.Nova, Howl = EnemySkill.Move.Howl;
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static (string, float)[] L(params (string, float)[] l) => l;

        public static readonly Row[] All =
        {
            // the caves
            new Row { id = "JefeFenrak", kind = O, ai = Cha, hp = 24, dmg = 3, xp = 8, speed = 3.2f, c = C(.62f, .8f, 1f), el = Element.Frost, a = "LAS FAUCES DEL INVIERNO", ma = Spikes, na = 5, b = "SALTO DEL ALFA", mb = Leap, nb = 1, falls = true, voice = "lobo", loot = L(("piel_lobo", 1f), ("colmillo", 1f)) },
            new Row { id = "JefeGrommash", kind = O, ai = Bru, hp = 26, dmg = 3, xp = 8, speed = 2.3f, c = C(1f, .72f, .25f), a = "DERRUMBE DE LA VETA", ma = Pillars, na = 5, b = "PICO GIRATORIO", mb = Volley, nb = 3, heavy = true, voice = "orco", loot = L(("hierro", 1f), ("plata", .7f)) },
            new Row { id = "JefeCentinela", kind = D, ai = Bru, hp = 28, dmg = 3, xp = 10, speed = 1.9f, c = C(.35f, .75f, 1f), a = "GÉISERES DEL LAGO", ma = Pillars, na = 6, b = "MAREA", mb = Nova, nb = 9, heavy = true, dry = true, voice = "piedra", loot = L(("cristal", 1f), ("limo", .8f)) },
            new Row { id = "JefeSenescal", kind = D, ai = Due, hp = 26, dmg = 3, xp = 10, speed = 2.5f, c = C(.45f, 1f, .55f), a = "LOS QUE SIRVIERON", ma = Spikes, na = 6, b = "LAS LLAVES DEL REINO", mb = Volley, nb = 5, dry = true, voice = "caballero", loot = L(("hueso", 1f), ("plata", .8f)) },
            new Row { id = "JefeMinoEscarcha", kind = O, ai = Cha, hp = 30, dmg = 4, xp = 14, speed = 2.7f, c = C(.6f, .8f, 1f), el = Element.Frost, a = "GLACIAR", ma = Slam, na = 7, b = "ESQUIRLAS", mb = Nova, nb = 10, falls = true, heavy = true, voice = "toro", illness = "congelacion", loot = L(("corazon_escarcha", .8f), ("cristal", 1f)) },
            new Row { id = "JefeAsterionTumbas", kind = D, ai = Cha, hp = 30, dmg = 4, xp = 14, speed = 2.5f, c = C(1f, .82f, .35f), a = "SARCÓFAGOS", ma = Pillars, na = 6, b = "PLAGA DE ESCARABAJOS", mb = Volley, nb = 5, dry = true, heavy = true, voice = "toro", loot = L(("hueso", 1f), ("pagina_prohibida", .5f)) },
            new Row { id = "JefeCorazonMagma", kind = D, ai = Bru, hp = 32, dmg = 5, xp = 18, speed = 1.7f, ranged = true, c = C(1f, .5f, .12f), el = Element.Fire, a = "LATIDO DE LAVA", ma = Nova, na = 10, b = "ERUPCIÓN", mb = Spikes, nb = 6, heavy = true, dry = true, voice = "magma", illness = "quemadura", loot = L(("nucleo", 1f), ("brasa", 1f)) },
            new Row { id = "JefeMorgra", kind = O, ai = Due, hp = 28, dmg = 3, xp = 9, speed = 2.6f, ranged = true, c = C(.35f, 1f, .8f), a = "¡ANCLAS AL FONDO!", ma = Pillars, na = 5, b = "ANDANADA", mb = Volley, nb = 3, voice = "dama", loot = L(("plata", 1f), ("bomba", .8f)) },
            // the castles
            new Row { id = "JefeAsterionEterno", kind = D, ai = Cha, hp = 34, dmg = 5, xp = 20, speed = 2.7f, c = C(1f, .85f, .4f), a = "LOS MUROS DEL LABERINTO", ma = Spikes, na = 7, b = "SOLES DE ORO", mb = Nova, nb = 10, heavy = true, voice = "toro", loot = L(("obsidiana", 1f), ("cuero", 1f)) },
            new Row { id = "JefeInfernal", kind = D, ai = Cas, hp = 34, dmg = 4, xp = 20, speed = 2.3f, ranged = true, c = C(1f, .45f, .1f), el = Element.Fire, a = "PIRAS DE DRAKMOR", ma = Pillars, na = 6, b = "CALAVERAS EN LLAMAS", mb = Volley, nb = 5, heavy = true, voice = "dragon", illness = "quemadura", loot = L(("nucleo", 1f), ("brasa", 1f)) },
            new Row { id = "JefeDemonioTorre", kind = D, ai = Cas, hp = 36, dmg = 5, xp = 20, speed = 2.2f, ranged = true, c = C(.72f, .42f, 1f), a = "RELOJES DE ARENA", ma = Pillars, na = 6, b = "LAS HORAS ROBADAS", mb = Nova, nb = 12, voice = "demonio", loot = L(("pagina_prohibida", 1f), ("cuerno_demonio", 1f)) },
            new Row { id = "JefeReyCaido", kind = D, ai = Cha, hp = 34, dmg = 4, xp = 18, speed = 2.8f, c = C(.5f, .75f, 1f), a = "LLUVIA DE ESPADAS", ma = Pillars, na = 7, b = "CARGA DEL REY", mb = Dash, nb = 1, dry = true, heavy = true, voice = "caballero", loot = L(("plata", 1f), ("hierro", 1f)) },
            new Row { id = "JefeReyLobo", kind = O, ai = Due, hp = 32, dmg = 4, xp = 18, speed = 3f, c = C(.55f, .95f, .35f), a = "RAÍCES DE ELDORIA", ma = Spikes, na = 7, b = "AULLIDO DEL BOSQUE", mb = Howl, nb = 1, voice = "lobo", loot = L(("piel_lobo", 1f), ("flor_luna", .8f)) },
            // the south
            new Row { id = "JefeItzama", kind = O, ai = Cas, hp = 32, dmg = 4, xp = 18, speed = 2.6f, ranged = true, c = C(.3f, .95f, .6f), a = "LA SERPIENTE EMPLUMADA", ma = Spikes, na = 6, b = "MÁSCARAS DE JADE", mb = Volley, nb = 5, voice = "felino", loot = L(("cristal", 1f), ("flor_luna", 1f)) },
            new Row { id = "JefeArconte", kind = D, ai = Due, hp = 36, dmg = 5, xp = 20, speed = 2.4f, ranged = true, c = C(1f, .28f, .2f), el = Element.Fire, a = "CORONA DE OBSIDIANA", ma = Slam, na = 8, b = "ASTILLAS NEGRAS", mb = Nova, nb = 12, heavy = true, dry = true, voice = "demonio", loot = L(("obsidiana", 1f), ("nucleo", .8f)) },
            new Row { id = "JefeDamaBruma", kind = D, ai = Cas, hp = 30, dmg = 4, xp = 18, speed = 2.5f, ranged = true, c = C(.85f, .55f, .75f), el = Element.Frost, a = "JARDÍN DE LUTO", ma = Pillars, na = 6, b = "POLILLAS DE NIEBLA", mb = Volley, nb = 6, falls = true, dry = true, voice = "dama", loot = L(("ectoplasma", 1f), ("corazon_escarcha", .8f)) },
            new Row { id = "JefeMicelia", kind = B, ai = Cas, hp = 30, dmg = 3, xp = 12, speed = 1.6f, ranged = true, c = C(.75f, .95f, .3f), el = Element.Venom, a = "LA CORTE BROTA", ma = Pillars, na = 7, b = "NUBE DE ESPORAS", mb = Nova, nb = 10, dry = true, voice = "hongo", illness = "veneno", loot = L(("limo", 1f), ("ectoplasma", .7f)) },
            new Row { id = "JefeKragg", kind = O, ai = Bru, hp = 32, dmg = 4, xp = 14, speed = 1.9f, c = C(1f, .55f, .2f), a = "TALADRO DE ROCAROJA", ma = Spikes, na = 6, b = "ENGRANAJES SUELTOS", mb = Volley, nb = 4, heavy = true, dry = true, voice = "piedra", loot = L(("hierro", 1f), ("plata", 1f)) },
            new Row { id = "JefeReyBruma", kind = D, ai = Cas, hp = 32, dmg = 4, xp = 16, speed = 1.8f, ranged = true, c = C(.62f, .85f, 1f), a = "EL CEMENTERIO DESPIERTA", ma = Spikes, na = 6, b = "CORONAS VACÍAS", mb = Volley, nb = 5, dry = true, voice = "espectro", loot = L(("filacteria", .8f), ("ectoplasma", 1f)) },
            new Row { id = "JefeEscamas", kind = O, ai = Cha, hp = 30, dmg = 4, xp = 14, speed = 2.9f, c = C(.35f, .8f, 1f), a = "EL TIBURÓN SALTA", ma = Pillars, na = 5, b = "ARPONES", mb = Volley, nb = 3, voice = "reptil", loot = L(("plata", 1f), ("aceite_fuego", .7f)) },
            new Row { id = "JefeReinaEscarabajo", kind = B, ai = Cas, hp = 32, dmg = 4, xp = 14, speed = 2.2f, ranged = true, c = C(1f, .78f, .3f), a = "MANDÍBULAS DE LA ARENA", ma = Pillars, na = 6, b = "EL ENJAMBRE", mb = Volley, nb = 7, voice = "insecto", loot = L(("cristal", 1f), ("sangre", .8f)) },
            new Row { id = "JefeUrsula", kind = O, ai = Cha, hp = 32, dmg = 4, xp = 14, speed = 3f, c = C(.5f, 1f, .4f), a = "EL HUERTO DE DIENTES", ma = Spikes, na = 6, b = "ZARPAZO DE CORTEZA", mb = Dash, nb = 1, voice = "oso", loot = L(("lena", 1f), ("flor_luna", .8f)) },
            // Hell (HellDimension.SpawnDungeonBoss gives them BossBrain: the pattern is theirs)
            new Row { id = "JefeMinoAbismo", kind = D, ai = Cha, hp = 34, dmg = 5, xp = 20, speed = 2.8f, c = C(1f, .2f, .18f), pattern = "minotaur", a = "LA BOCA DEL ABISMO", ma = Spikes, na = 7, b = "MANGUALES", mb = Volley, nb = 5, heavy = true, voice = "toro", loot = L(("cuerno_demonio", 1f), ("hierro_abismo", 1f)) },
            new Row { id = "JefeGuardiana", kind = D, ai = Cas, hp = 30, dmg = 4, xp = 18, speed = 2f, ranged = true, c = C(.75f, .5f, 1f), pattern = "warlock", a = "EL TOMO QUE TE LEE", ma = Pillars, na = 6, b = "PÁGINAS SUELTAS", mb = Nova, nb = 10, voice = "dama", loot = L(("pagina_prohibida", 1f), ("cuerno_demonio", .6f)) },
            new Row { id = "JefeCarcelero", kind = D, ai = Bru, hp = 34, dmg = 4, xp = 18, speed = 2.1f, c = C(.4f, .75f, 1f), pattern = "crypt", a = "CELDAS", ma = Pillars, na = 6, b = "GANCHOS", mb = Volley, nb = 5, heavy = true, voice = "caballero", loot = L(("alma_perdida", 1f), ("hierro_abismo", .8f)) },
            new Row { id = "JefeCapatazMagma", kind = D, ai = Bru, hp = 36, dmg = 5, xp = 20, speed = 1.7f, ranged = true, c = C(1f, .62f, .15f), el = Element.Fire, pattern = "forge", a = "COLADA", ma = Slam, na = 8, b = "LINGOTES VIVOS", mb = Volley, nb = 5, heavy = true, dry = true, voice = "magma", illness = "quemadura", loot = L(("nucleo", 1f), ("hierro_abismo", 1f)) },
            new Row { id = "JefeArchibrujo", kind = D, ai = Cas, hp = 30, dmg = 4, xp = 20, speed = 2.1f, ranged = true, c = C(1f, .5f, .3f), pattern = "warlock", a = "LA MANO DEL PACTO", ma = Pillars, na = 7, b = "OJOS ERRANTES", mb = Nova, nb = 11, dry = true, voice = "demonio", loot = L(("alma_perdida", 1f), ("pagina_prohibida", 1f)) },
        };

        static Dictionary<string, Row> _by;
        public static Row Get(string id)
        {
            if (id == null || !id.StartsWith("Jefe")) return null;
            if (_by == null) { _by = new Dictionary<string, Row>(); foreach (var r in All) _by[r.id] = r; }
            return _by.TryGetValue(id, out var row) ? row : null;
        }
        public static bool Is(string id) => Get(id) != null;
    }
}
