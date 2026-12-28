using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The written missions (v2.0): "Las diez coronas" (the story of the ten castles) and "Una vida en Eryndor"
    /// (home, land and trades). They are ordinary Quests with a tale and a place, so they are saved, paid and listed like the
    /// rest; QuestGuide shows the way.</summary>
    public static class Chronicle
    {
        // biome of the castle, what is told before, what is learnt after
        static readonly (char b, string title, string tale, string after)[] Crowns =
        {
            ('a', "LA PRIMERA CORONA", "Hace trescientos años diez reyes compartieron una sola corona, partida en diez trozos. Juraron no morir jamás. Gormak saqueó el castillo del primero y se sentó en su trono, sin saber qué dormía debajo.", "En el salón hay un trozo de corona, tibio como una mano. Alguien susurra nueve nombres."),
            ('b', "EL REY QUE AULLABA", "El segundo rey amaba más a sus lobos que a sus hijos. Cuando llegó la muerte pidió seguir cazando, y el bosque se lo concedió. Desde entonces las raíces sujetan su fortaleza para que no salga.", "El lobo murió con cara de hombre. En su collar pone: «Perdónanos, Valtherion»."),
            ('c', "LOS QUE CONSTRUYERON EL MUNDO", "Los Primordiales no eran reyes, sino albañiles. Levantaron el sello que separa Eryndor del Infierno y dejaron un guardián con una sola orden: que nadie toque la piedra.", "La piedra tiene diez huecos. La corona nunca fue una joya: era la llave del sello."),
            ('j', "LA FLOTA QUE NO VOLVIÓ", "El Almirante zarpó para tirar su trozo al fondo del mar. El mar le devolvió el barco, la tripulación y el juramento. Siguen de guardia, esperando un puerto que ya no existe.", "El cuaderno de a bordo acaba así: «No era el mar quien nos llamaba. Era él, desde abajo»."),
            ('d', "LA CENA ETERNA", "En Noxheim el cuarto rey invitó a todo su pueblo a una cena. Nadie se levantó de la mesa. Bebe para no recordar, y cuanto más bebe, más recuerda.", "En la carta del banquete solo hay un plato, y es el nombre del pueblo."),
            ('f', "EL TORO DE LAS ARENAS", "Asterión no es un monstruo: es el hijo del rey del desierto, encerrado en un alcázar que le construyeron como cuna. Creció y las paredes no.", "Llevaba el trozo de corona cosido a un juguete."),
            ('e', "LA LUZ QUE ENGAÑA", "En Valgrimm los viajeros siguen una luz en la nieve y no vuelven. Es el Espectro Fatuo: fue el bibliotecario que escribió el juramento y se arrepintió demasiado tarde.", "Entre sus papeles está el contrato. La firma del otro lado es una garra."),
            ('h', "EL BRUJO DE LA TORRE NEGRA", "Fue él quien enseñó a los reyes a no morir, y el único que cobró. En su torre se guardan diez relojes de arena. Nueve ya están vacíos.", "El décimo reloj lleva tu nombre, y la arena sube en vez de bajar."),
            ('g', "LA FRAGUA DE DRAKMOR", "Aquí se partió la corona. El fuego de Drakmor es el único que puede volver a unirla, y el Infernal lo cuida porque sabe qué pasará cuando esté entera.", "Los trozos se atraen. Falta uno solo: el del rey que ideó el juramento."),
            ('i', "EL REY CAÍDO DE VALTHERION", "Valtherion propuso el pacto para salvar a su hija enferma. Ella murió de todos modos, y él lleva tres siglos sin poder seguirla. No te pedirá clemencia: te pedirá que no falles.", "La corona está entera y ya no pesa. El sello aguantará... mientras alguien acabe con quien firmó al otro lado."),
        };

        public static IEnumerable<Quests.Quest> Build()
        {
            for (int i = 0; i < Crowns.Length; i++)
            {
                var (b, title, tale, after) = Crowns[i]; int k = i;
                var site = CastleKeeps.All.First(x => x.biome == b);
                bool has = CaveBoss.Bosses.TryGetValue(site.name, out var lord); string flag = has ? lord.flag : site.FoundFlag;
                string who = has ? lord.name : "SU SEÑOR";
                int gold = 120 + 80 * i;
                yield return new Quests.Quest
                {
                    id = "c" + i, title = title, chain = "LAS DIEZ CORONAS " + (i + 1) + "/10", lore = tale, epilogue = after,
                    description = $"VE A {site.name}, CRUZA LOS PASADIZOS, SUPERA SU RETO ({CastleTrial.Def(b).name}), ENTRA EN LA TORRE Y VENCE A {who}.",
                    progress = s => s.Has(flag) ? 1 : 0, rewardText = $"+{gold} MONEDAS Y UN FRAGMENTO DE LA CORONA" + (i == 9 ? " · +2 CORAZONES" : ""),
                    reward = s => { s.coins += gold; if (k == 9) { s.maxHP += 4; s.hp = s.maxHP; } },
                    visible = s => k == 0 || s.Has("quest_c" + (k - 1)),
                    // first the outer gate, then (once inside the walls) the door of the keep
                    where = s => { var p = PlayerController.Current; return p != null && site.Area.Contains(p.transform.position) ? CastleTrial.Target(site, p.transform.position) : site.Gate + Vector2.down * 2f; },
                };
            }
            // ------------------------------------------------ a life in Eryndor
            yield return Life(0, "UN TECHO PROPIO", "Bruna, la carpintera, decía que nadie es forastero donde tiene una puerta que cerrar. Tala, corta tablas y levanta la tuya.",
                "PULSA B Y CONSTRUYE 12 PIEZAS: SUELO, PAREDES, PUERTA Y TEJADO. TU BASE SE GUARDA AL MOMENTO.", s => s.built.Count, 12, "+80 MONEDAS", s => s.coins += 80);
            yield return Life(1, "LO QUE NO CABE EN LA MOCHILA", "Los viejos mercaderes viajaban ligeros porque dejaban su vida en un baúl.",
                "LA MOCHILA TIENE UN LÍMITE. CONSTRUYE UN BAÚL (B, MUEBLES) Y GUARDA AHÍ TUS MATERIALES.", s => s.built.Count(t => t.kind == "baul"), 1, "+60 MONEDAS Y 6 DE HIERRO", s => { s.coins += 60; s.Give("hierro", 6); });
            yield return Life(2, "EL AGUA RECUERDA", "Los pescadores del lago juran que los peces viejos conocen el nombre de los reyes. Nadie ha conseguido que uno lo diga.",
                "COMPRA UNA CAÑA EN LA TIENDA, ACÉRCATE A LA ORILLA Y PESCA 5 PECES.", s => s.fishCaught, 5, "+100 MONEDAS", s => s.coins += 100);
            yield return Life(3, "PAN PARA EL INVIERNO", "El año del primer eclipse no hubo cosecha. Desde entonces, en Eryndor se siembra antes de rezar.",
                "CONSTRUYE HUERTOS (B, GRANJA), SIÉMBRALOS Y COSECHA 5 VECES. CADA CULTIVO TIENE SU ESTACIÓN.", s => s.harvests, 5, "+1 CORAZÓN", s => { s.maxHP += 2; s.hp = s.maxHP; });
            yield return Life(4, "UN OFICIO HONRADO", "Hay quien salva el reino con una espada y quien lo salva llevando leña a tiempo.",
                "MIRA EL TABLERO DE CUALQUIER PUEBLO, PIDE EL TRABAJO DEL DÍA Y ENTREGA 6 PEDIDOS.", s => s.jobs.Sum(j => j.n), 6, "+250 MONEDAS", s => s.coins += 250);
            yield return Life(5, "TESTIGO DEL CIELO ROTO", "Lunas rojas, piedras que caen, muertos en la niebla. El sello se agrieta, y por cada grieta entra una noche distinta.",
                "SUPERA 3 EVENTOS DEL MUNDO: HORDAS, CARAVANAS O CAMPEONES ERRANTES (SALEN EN EL MAPA).", s => s.eventsWon, 3, "+300 MONEDAS Y 4 DE PLATA", s => { s.coins += 300; s.Give("plata", 4); });
        }

        static Quests.Quest Life(int i, string title, string tale, string how, Func<PlayerState, int> n, int goal, string pay, Action<PlayerState> give) => new Quests.Quest
        {
            id = "v" + i, title = title, chain = "UNA VIDA EN ERYNDOR " + (i + 1) + "/6", lore = tale, description = how, progress = n, goal = goal, rewardText = pay, reward = give,
            visible = s => i == 0 || s.Has("quest_v" + (i - 1)),
            where = s => i == 4 ? QuestGuide.NearestBoard() : i == 5 ? WorldEvents.Place : null,
        };
    }
}
