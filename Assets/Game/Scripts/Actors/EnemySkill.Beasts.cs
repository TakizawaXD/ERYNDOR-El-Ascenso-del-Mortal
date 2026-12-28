using UnityEngine;

namespace WoodsGame
{
    /// <summary>What the creatures of the bestiary do (2026-12-25): the plain ones know one trick; from tier 2 on they alternate two and lose their temper when half dead.</summary>
    public partial class EnemySkill
    {
        static readonly Color Pink = new Color(1f, 0.65f, 0.8f), Sand = new Color(0.9f, 0.75f, 0.45f);
        static EnemySkill()
        {
            void A(string id, Def d) => Defs[id] = d;
            Def X(string n, Move m, Color c, Air a, float every = 6.5f, int k = 4, Element el = Element.None, string fx = "", string shot = "", Color? tint = null, bool drain = false) => D(n, m, c, a, el, fx, k, every, shot, tint, drain);
            // the 27 great bosses: their two abilities (JefeDB); what bursts, flies and cuts is drawn by JefeFx
            foreach (var r in JefeDB.All)
            {
                var air = r.falls ? Air.Fall : r.heavy ? Air.Dust : Air.Rise;
                A(r.id, Two(D(r.a, r.ma, r.c, air, r.el, "", r.na, 6.5f), D(r.b, r.mb, r.c, air, r.el, "", r.nb, 7f, "fireball")));
            }
            A("RataGigante", X("MORDISCO", Move.Dash, Dirt, Air.Dust, 8)); A("Escarabajo", X("EMBESTIDA", Move.Slam, Dirt, Air.Dust, 9)); A("AvispaDorada", X("AGUIJONAZO", Move.Dash, Gold, Air.None, 7));
            A("SapoVenenoso", Two(X("GRAN SALTO", Move.Leap, Acid, Air.Drip), X("CHARCO VENENOSO", Move.Pool, Acid, Air.Drip, 7, 3, Element.Venom)));
            A("LoboSarnoso", Two(X("DENTELLADA", Move.Dash, Dirt, Air.Dust, 6), X("AULLIDO ENFERMO", Move.Howl, Acid, Air.None, 12)));
            A("Carronera", Two(X("ARRANCAR CARNE", Move.Dash, Red, Air.Dust, 6, drain: true), X("RISA DE LA MANADA", Move.Howl, Gold, Air.None, 12)));
            A("PanteraSombra", Two(X("SALTO DE SOMBRA", Move.Leap, Violet, Air.Rise, 5.5f), X("ZARPAZO DOBLE", Move.Dash, Violet, Air.Rise, 5.5f)));
            A("MantisCerezo", Two(X("GUADAÑAS", Move.Whirl, Pink, Air.Fall, 6), X("CORTE DE PÉTALO", Move.Dash, Pink, Air.Fall, 6)));
            A("Engendro", Two(X("ABRAZO", Move.Dash, Red, Air.Drip, 6, drain: true), X("SALTO TORCIDO", Move.Leap, Red, Air.Drip, 7)));
            A("OrcoMasacrador", Two(X("HACHAZO AL SUELO", Move.Slam, Dirt, Air.Dust, 7, 5), X("GIRO DE HACHA", Move.Whirl, Steel, Air.Dust, 7)));
            A("CangrejoAcorazado", Two(X("CAPARAZÓN", Move.Guard, Steel, Air.Dust, 9), X("PINZA AL SUELO", Move.Slam, Dirt, Air.Dust, 7)));
            A("ReptilPantano", Two(X("GIRO MORTAL", Move.Whirl, Acid, Air.Drip, 7, drain: true), X("LANZARSE", Move.Leap, Dirt, Air.Drip, 6)));
            A("Micelio", Two(X("NUBE DE ESPORAS", Move.Pool, Acid, Air.Rise, 6, 4, Element.Venom), X("RAÍCES", Move.Spikes, Dirt, Air.Rise, 7, 5, fx: "spikes")));
            A("GusanoArena", Two(X("SURGIR", Move.Leap, Sand, Air.Dust, 6), X("ESPINAS DE ARENA", Move.Spikes, Sand, Air.Dust, 7, 6, fx: "spikes")));
            A("EscorpionTitan", Two(X("AGUIJÓN", Move.Dash, Gold, Air.Dust, 5.5f, 4, Element.Venom), X("LLUVIA DE VENENO", Move.Pool, Acid, Air.Drip, 7, 4, Element.Venom)));
            A("LoboColosal", Two(X("SALTO A LA GARGANTA", Move.Leap, Gold, Air.Dust, 5.5f, drain: true), X("AULLIDO DE GUERRA", Move.Howl, Gold, Air.None, 11)));
            A("Abominable", Two(X("CUATRO PUÑOS", Move.Slam, Ice, Air.Fall, 6.5f, 7, Element.Frost), X("PÚAS DE GLACIAR", Move.Spikes, Ice, Air.Fall, 7, 6, Element.Frost, "crystal")));
            A("MinotauroAcorazado", Two(X("EMBESTIDA DE HIERRO", Move.Dash, Steel, Air.Dust, 5.5f), X("HACHA DOBLE", Move.Whirl, Steel, Air.Dust, 7)));
            A("OrcoVerdugo", Two(X("SENTENCIA", Move.Slam, Red, Air.Dust, 7, 8), X("CORTE DE CADALSO", Move.Whirl, Red, Air.Dust, 7)));
            A("EsqueletoColosal", Two(X("COSTILLAS DE LA TIERRA", Move.Spikes, Bone, Air.Rise, 6.5f, 8, fx: "spikes"), X("MANOTAZO", Move.Slam, Bone, Air.Dust, 7, 6)));
            A("Basilisco", Two(X("MIRADA DE PIEDRA", Move.Beam, Soul, Air.Rise, 7, fx: "eyebeam", shot: "fireball", tint: new Color(0.6f, 1f, 0.5f)), X("COLA DE PIEDRA", Move.Whirl, Dirt, Air.Dust, 7, shot: "fireball", tint: new Color(0.6f, 1f, 0.5f))));
            A("QuimeraFallida", Two(X("TRES BOCAS", Move.Dash, Red, Air.Drip, 5.5f, drain: true), X("VÓMITO", Move.Pool, Acid, Air.Drip, 7, 4, Element.Venom)));
            A("OsoGuerra", Two(X("ZARPAZO", Move.Slam, Dirt, Air.Dust, 6, 6), X("CARGA ACORAZADA", Move.Dash, Steel, Air.Dust, 6)));
            A("RaptorRojo", Two(X("GARRA DE HOZ", Move.Leap, Sand, Air.Dust, 5), X("ACOSO", Move.Dash, Red, Air.Dust, 5)));
            A("SierpeEscarcha", Two(X("ALIENTO HELADO", Move.Beam, Ice, Air.Fall, 6.5f, 4, Element.Frost, "firebeam", "fireball", new Color(0.55f, 0.85f, 1f)), X("LANZAS DE HIELO", Move.Spikes, Ice, Air.Fall, 7, 6, Element.Frost, "crystal", "fireball", new Color(0.55f, 0.85f, 1f))));
            A("GuardianPetrificado", Two(X("PIEL DE PIEDRA", Move.Guard, Soul, Air.Dust, 9), X("PUÑO DE MONTAÑA", Move.Slam, Dirt, Air.Dust, 6.5f, 8)));
            A("BestiaObsidiana", Two(X("ESTAMPIDA DE LAVA", Move.Dash, Ember, Air.Rise, 5.5f, 4, Element.Fire), X("ESQUIRLAS DE OBSIDIANA", Move.Spikes, Ember, Air.Rise, 7, 7, Element.Fire, "spikes")));
            A("BerserkerMagma", Two(X("DOS HOJAS", Move.Whirl, Ember, Air.Rise, 5.5f, 4, Element.Fire), X("SALTO DE LA FORJA", Move.Leap, Ember, Air.Rise, 6, 4, Element.Fire)));
            A("CaballeroMaldito", Two(X("ESTOCADA MALDITA", Move.Dash, Violet, Air.Rise, 5), X("ESPADAS DEL JURAMENTO", Move.Spikes, Violet, Air.Rise, 7, 7, fx: "spikes")));
            A("AranaCristal", Two(X("TELA DE ESQUIRLAS", Move.Volley, Violet, Air.Rise, 6, 5, shot: "fireball", tint: new Color(0.8f, 0.6f, 1f)), X("JARDÍN DE CRISTAL", Move.Spikes, Violet, Air.Rise, 7, 7, fx: "crystal", shot: "fireball", tint: new Color(0.8f, 0.6f, 1f))));
            A("CentinelaCeleste", Two(X("JUICIO", Move.Beam, Gold, Air.Rise, 6, fx: "firebeam", shot: "fireball", tint: new Color(1f, 0.9f, 0.6f)), X("CORONA SOLAR", Move.Nova, Gold, Air.Rise, 7, 12, shot: "fireball", tint: new Color(1f, 0.9f, 0.6f))));
            A("MamutHelado", Two(X("ESTAMPIDA", Move.Dash, Ice, Air.Dust, 6), X("PISOTÓN GLACIAL", Move.Slam, Ice, Air.Fall, 6.5f, 10, Element.Frost)));
            A("AcechadorGlacial", Two(X("SALTO BLANCO", Move.Leap, Ice, Air.Fall, 5, 4, Element.Frost), X("COLMILLOS DE SABLE", Move.Dash, Ice, Air.Fall, 5, drain: true)));
            A("Descompuesto", Two(X("CUATRO MANOS", Move.Whirl, Soul, Air.Drip, 6), X("REVENTAR", Move.Pool, Acid, Air.Drip, 6.5f, 5, Element.Venom)));
            A("TejedoraTumbas", Two(X("CAER SOBRE TI", Move.Leap, Red, Air.None, 5.5f), X("ALMAS ENREDADAS", Move.Pillars, Soul, Air.Rise, 7, 5, Element.Venom, "soulbomb")));
            A("DevoradorOseo", Two(X("MANDÍBULA PARTIDA", Move.Dash, Red, Air.Drip, 5, drain: true), X("OSARIO", Move.Spikes, Bone, Air.Rise, 7, 8, fx: "spikes")));
            A("ColosoCristal", Two(X("PRISMA", Move.Nova, Violet, Air.Rise, 7, 12, shot: "fireball", tint: new Color(0.8f, 0.6f, 1f)), X("PUÑO DE CRISTAL", Move.Slam, Violet, Air.Rise, 6.5f, 9)));
            A("AberracionSangre", Two(X("SEIS BRAZOS", Move.Whirl, Red, Air.Drip, 5.5f, drain: true), X("MAREA ROJA", Move.Pool, Red, Air.Drip, 6.5f, 5)));
            A("CiervoCorrupto", Two(X("CORNADA", Move.Dash, Red, Air.Drip, 5.5f), X("RAÍCES PODRIDAS", Move.Spikes, Acid, Air.Rise, 7, 7, Element.Venom, "spikes")));
            A("TitanCarne", Two(X("DERRUMBE", Move.Slam, Red, Air.Drip, 6, 12), X("COSTILLAS", Move.Spikes, Bone, Air.Drip, 7, 10, fx: "spikes", drain: true)));
            A("VerdugoBrasas", Two(X("CUCHILLA AL ROJO", Move.Slam, Ember, Air.Rise, 6, 12, Element.Fire), X("COLUMNAS DE BRASA", Move.Pillars, Ember, Air.Rise, 7, 7, Element.Fire, "firepillar")));
            A("DracoMagma", Two(X("ALIENTO DE MAGMA", Move.Beam, Ember, Air.Rise, 5.5f, 4, Element.Fire, "firebeam", "fireball"), X("COLETAZO", Move.Whirl, Ember, Air.Dust, 6.5f, 4, Element.Fire, shot: "fireball")));
            A("MilBocas", Two(X("CORO", Move.Nova, Red, Air.Drip, 6, 12, shot: "fireball", tint: new Color(1f, 0.45f, 0.5f)), X("TENTÁCULOS", Move.Pillars, Violet, Air.Drip, 7, 6, Element.Venom, "soulbomb", "fireball", new Color(1f, 0.45f, 0.5f))));
            A("CienpiesVolcanico", Two(X("ENROSCARSE", Move.Whirl, Ember, Air.Rise, 5.5f, 4, Element.Fire), X("SALIR DE LA TIERRA", Move.Leap, Ember, Air.Dust, 5.5f, 4, Element.Fire)));
            A("GuardianAntiguo", Two(X("PROTOCOLO SOLAR", Move.Beam, Gold, Air.Rise, 6.5f, fx: "firebeam"), X("PUÑOS DE LA CIUDAD", Move.Slam, Gold, Air.Dust, 6, 12)));
            A("TiranoAncestral", Two(X("DEVORAR", Move.Dash, Red, Air.Dust, 5, drain: true), X("RUGIDO DEL TIRANO", Move.Howl, Red, Air.Dust, 10)));
            Kits();              // and then each kind gets its own three (EnemySkill.Nature)
        }
    }
}
