using System.Collections.Generic;

namespace WoodsGame
{
    /// <summary>The people of the Southern Lands (2026-12-07): three neighbours in each of the six towns, with their own
    /// way of talking, their errands, and rumours about the hidden dungeons (which is how you learn where to look).
    /// They walk a daily routine around their square and go home at night (SouthLands.SpawnVillager).</summary>
    public static class SouthFolk
    {
        static string[] L(params string[] s) => s;

        static NpcDef N(string id, string town, string name, string job, string personality, string first, string[] again, string[] barks,
                        (string, string)[] topics, NpcQuest quest = null, string likes = null, string likesThanks = null)
            => new NpcDef
            {
                id = id, name = name, job = job, sprite = "", town = "S_" + town, personality = personality,
                bio = name + ". " + job + ".", first = L(first), again = again,
                friend = L("¡Qué alegría verte por aquí otra vez!", "Siempre eres bienvenido en " + TownName(town) + "."),
                night = L("Es tarde... ¿No deberías estar durmiendo? Las noches del sur no son seguras."),
                barks = barks, busy = L("Ahora no puedo, perdona."),
                topics = topics, quest = quest, likes = likes, likesThanks = likesThanks,
            };

        static string TownName(string id)
        {
            foreach (var t in SouthLands.Towns) if (t.id == id) return t.name;
            return "el sur";
        }

        static NpcQuest Q(string title, string mat, int n, string offer, string done, string reward, int coins) => new NpcQuest
        {
            title = title, mat = mat, n = n, offer = offer, accepted = "Gracias. Aquí te espero.", progress = "¿Lo tienes ya? Necesito " + n + ".",
            done = done, reward = reward, give = s => s.coins += coins,
        };

        public static readonly NpcDef[] All =
        {
            // ======================================================== CIUDAD DE AURORA
            N("s_lucan", "aurora", "Lucan", "Capitán de la guardia de Aurora", "Serio, leal, cansado de malas noticias.",
              "Bienvenido a Aurora, viajero. Si vienes del norte, has cruzado el mar en mal momento: algo se mueve bajo las Tierras Altas.",
              L("Mantén la espada a mano fuera de las murallas.", "La Ciudadela de Obsidiana humea otra vez al este. Mala señal."),
              L("¡Atentos en la puerta!", "Otra patrulla que no vuelve..."),
              new[] { ("¿Qué hay en las Tierras Altas?", "Brumagris. Un castillo en la nieve y, más abajo, una cripta de reyes olvidados. Nadie que haya entrado en la cripta ha vuelto a contarlo. Dicen que la esconde un anillo de rocas heladas entre la niebla."),
                      ("¿Y la Ciudadela de Obsidiana?", "Un arconte de fuego gobierna allí. Sigue el camino de los Cañones Rojos hacia el norte y verás su humo.") },
              Q("ACERO PARA LA GUARDIA", "hierro", 5, "Mis hombres pelean con hojas melladas. ¿Me traes 5 menas de hierro?", "Con esto forjaremos espadas nuevas. Toma tu paga, la has ganado.", "60 MONEDAS", 60)),
            N("s_iria", "aurora", "Iria", "Sacerdotisa de la capilla del alba", "Dulce, sabia, preocupada por los suyos.",
              "La luz te guarde, peregrino. Si estás herido, la capilla siempre tiene un banco para ti.",
              L("Rezo por los que se pierden en los caminos.", "La campana del alba suena para todos."),
              L("Que la luz os guarde.", "Hoy huele a lluvia del mar."),
              new[] { ("¿Conoces algún secreto del sur?", "Los viejos hablan de un árbol tan grande que sus raíces son una cueva. Está en la Selva de Ytzal, lejos de los caminos, donde la tierra se cierra en un círculo de piedra.") }),
            N("s_tobal", "aurora", "Tóbal", "Mercader de especias", "Charlatán, exagerado, simpático.",
              "¡Pimienta de Ytzalá, sal de Puerto Coral, azafrán de Mirasol! ¿No? ¿Ni un saquito? ¡Qué gente!",
              L("¡El mejor precio del sur, palabra de Tóbal!", "Si vas a Rocaroja, no bebas su agua. Créeme."),
              L("¡Especias! ¡Especias frescas!", "¡Ay, mis rodillas!"),
              new[] { ("¿Qué se cuenta en los caminos?", "¡Que en el Bosque de los Hongos hay una gruta que brilla por dentro! Un amigo la vio... desde lejos. Muy lejos. Corriendo.") }),
            // ======================================================== MIRASOL
            N("s_marta", "mirasol", "Marta", "Granjera de Mirasol", "Alegre, trabajadora, madre de seis.",
              "¡Hola, forastero! ¿Has visto qué trigo? Este año las Llanuras Doradas están más doradas que nunca.",
              L("Si tienes hambre, en el granero sobra pan.", "Mis hijos dicen que de mayores serán caballeros como tú."),
              L("¡A recoger!", "¿Dónde se ha metido esa vaca?"),
              new[] { ("¿Hay peligros por aquí?", "Escarabajos enormes salen de noche de un nido al sur de las llanuras, entre las rocas nevadas. Se comen el grano y lo que pillan.") },
              Q("FLORES PARA LA FIESTA", "flor_luna", 3, "Para la fiesta de la cosecha necesito 3 flores de luna. Crecen de noche en los bosques.", "¡Qué bonitas! La fiesta será preciosa. Toma, para el camino.", "40 MONEDAS", 40)),
            N("s_benito", "mirasol", "Benito", "Molinero", "Gruñón, lento, de corazón tierno.",
              "Hmm. Otro aventurero. Mientras no me pises la harina...",
              L("El viento sopla del mar. Buen día para moler.", "Hmm."),
              L("Hmm.", "Maldito viento..."),
              new[] { ("¿Hace mucho que vives aquí?", "Toda la vida. Mi abuelo construyó ese molino con sus manos. Y sus manos eran más grandes que las mías.") }),
            N("s_lola", "mirasol", "Lola", "Pastora", "Soñadora, curiosa, habladora.",
              "¿Vienes del Viejo Mundo? ¡Cuéntame! ¿Es verdad que allí hay un rey de verdad, con corona y todo?",
              L("Algún día me iré en barco al norte.", "Las ovejas no me escuchan, pero tú sí."),
              L("¡Tralará!", "¡Venid, ovejitas!"),
              new[] { ("¿Qué hay al este?", "Los Cañones Rojos. Los mineros de Rocaroja cavaron tan hondo que despertaron algo. Ahora la mina vieja está tapiada... y escondida cañón abajo, muy al sur del pueblo.") }),
            // ======================================================== YTZALÁ
            N("s_ixchel", "ytzala", "Ixchel", "Guardiana de los árboles", "Silenciosa, firme, orgullosa de su selva.",
              "Caminas con pies pesados, extranjero. En la selva hay que escuchar antes de pisar.",
              L("Los árboles recuerdan a quien los hiere.", "El templo del oeste ya no es nuestro."),
              L("...", "Escucha. ¿Lo oyes?"),
              new[] { ("¿Qué pasó en el templo?", "El Templo-Fortaleza de Ytzal era sagrado. Ahora lo gobierna un sacerdote jaguar que exige sangre. Su camino sale al suroeste del pueblo."),
                      ("¿Y las raíces del Árbol Madre?", "Bajo el árbol más viejo hay una cueva. Está muy al sur, lejos de cualquier sendero, y la guardan lobos. No vayas si no estás listo.") }),
            N("s_kai", "ytzala", "Kai", "Cazador", "Bromista, ágil, valiente.",
              "¡Ja! ¡Un caballero con armadura en la selva! ¿No te cueces ahí dentro?",
              L("Si cazas algo grande, avísame.", "Las serpientes de aquí son del tamaño de un tronco. Bueno... de un tronco pequeño."),
              L("¡Shhh! Una presa...", "¡Ja!"),
              new[] { ("¿Algún consejo?", "No cruces los pantanos de noche. Y si ves rocas formando un círculo en mitad de la selva, no es casualidad.") }),
            N("s_nana", "ytzala", "Nana Yul", "Curandera", "Anciana, misteriosa, cariñosa.",
              "Ven, niño, siéntate. Tienes los ojos de quien ha visto demasiado.",
              L("Mis hierbas curan casi todo. Casi.", "El sur es viejo. Más viejo que tus reyes."),
              L("Hmmm... esta hoja no...", "Paciencia..."),
              new[] { ("¿Puedes leer mi futuro?", "Veo un barco, una corona rota y una puerta de piedra en la niebla. Lo demás lo decides tú.") },
              Q("HIERBAS DE LA SELVA", "limo", 4, "Para mis ungüentos necesito 4 porciones de limo. Lo dejan las criaturas del pantano.", "Bien, bien. Con esto curaré a medio pueblo. Toma, te lo has ganado.", "50 MONEDAS", 50)),
            // ======================================================== BROTALUZ
            N("s_fungo", "brotaluz", "Fungo", "Alcalde de Brotaluz", "Ceremonioso, nervioso, entrañable.",
              "¡Bienvenido a Brotaluz, el pueblo que brilla de noche! Ejem. Soy el alcalde. Sí. El alcalde.",
              L("¿Has visto qué setas? ¡Las más altas del sur!", "Ejem. Sí. Bienvenido otra vez."),
              L("Ejem.", "¿Dónde puse mi sombrero?"),
              new[] { ("¿Por qué brillan las setas?", "¡Ah! Porque comen la luz de la luna y la devuelven de noche. O eso dice mi abuela. Mi abuela dice muchas cosas."),
                      ("¿Algo extraño por aquí?", "Ejem... lejos, al suroeste, donde acaban las setas gigantes, hay una gruta. Las esporas que salen de ella... hacen cosas raras a la gente. No vayas. Bueno, vayas o no, yo no te he dicho nada.") }),
            N("s_luma", "brotaluz", "Luma", "Recolectora de setas", "Risueña, despistada, brillante.",
              "¡Hola, hola! ¿Quieres una seta? Esta no es venenosa. Creo. ¡Casi seguro!",
              L("¡Mira, esta brilla azul!", "Las setas rojas no se comen. Lo aprendí por las malas."),
              L("¡Una seta nueva!", "¡Ay, qué bonita!"),
              new[] { ("¿Conoces bien el bosque?", "¡Como mi bolsillo! Bueno, mi bolsillo tiene un agujero. Pero el bosque también.") }),
            N("s_oro", "brotaluz", "Oro", "Alfarero", "Tranquilo, filosófico.",
              "La arcilla del bosque de hongos es la mejor. Huele raro, pero es la mejor.",
              L("Todo se rompe, hasta las vasijas buenas.", "Siéntate. El barro no tiene prisa."),
              L("Hmm...", "Más agua..."),
              new[] { ("¿Por qué vives aquí?", "Porque aquí nadie corre. Hasta los monstruos van despacio entre tanta seta.") }),
            // ======================================================== ROCAROJA
            N("s_brasa", "rocaroja", "Brasa", "Jefa de mineros", "Dura, directa, justa.",
              "Si vienes a buscar trabajo, la mina nueva paga bien. Si vienes a buscar la vieja... olvídalo.",
              L("Pico y pala, forastero.", "El cañón se come a los despistados."),
              L("¡Más vagonetas!", "¡Cuidado con ese puntal!"),
              new[] { ("¿Qué pasa con la mina vieja?", "Las Minas Profundas. Cavamos donde no debíamos y salieron orcos de las grietas. Tapiamos la boca y la escondimos cañón abajo, muy al sur. Su capataz, Kragg, sigue ahí dentro.") },
              Q("PLATA PARA ROCAROJA", "plata", 3, "El filón de plata se ha agotado y nos piden un pago. ¿Me traes 3 de plata?", "Nos salvas el mes. Toma tu parte y un buen trago.", "80 MONEDAS", 80)),
            N("s_pico", "rocaroja", "Pico", "Minero", "Fanfarrón, leal.",
              "¿Ves este brazo? ¡Partí una roca de un puñetazo! Bueno... de dos. Tres.",
              L("¡El polvo rojo no se quita nunca!", "Hoy he encontrado un rubí. Bueno, era un cristal. Rojo."),
              L("¡Ja!", "¡Pum, pum, pum!"),
              new[] { ("¿Qué hay en los cañones?", "Lagartos, orcos y cactus que pinchan más que una suegra. ¡Y al norte, la Ciudadela de Obsidiana!") }),
            N("s_rosa", "rocaroja", "Rosa", "Tabernera", "Sarcástica, cálida.",
              "Aquí se bebe agua del pozo o cerveza. Te recomiendo la cerveza.",
              L("La casa invita... a pagar.", "Hoy no hay pelea. Todavía."),
              L("¡Una jarra más!", "Limpia esa mesa, Pico."),
              new[] { ("¿Rumores?", "Un pescador de Puerto Coral jura que la marea baja descubre una cueva en la costa sur. Dice que dentro hay un capitán con escamas. También jura que vio una sirena. Yo le sirvo menos.") }),
            // ======================================================== PUERTO CORAL
            N("s_marino", "coral", "Marino", "Capitán del puerto", "Rudo, generoso, nostálgico.",
              "¡Ahoy! Si quieres volver al Viejo Mundo, mi barco sale cada día. Si quieres quedarte, ¡bienvenido a Puerto Coral!",
              L("El mar da y el mar quita.", "Huele a tormenta. Bien."),
              L("¡Amarrad bien esos cabos!", "¡Ahoy!"),
              new[] { ("¿Qué es esa fortaleza en la costa?", "La Fortaleza del Coral Hundido. Antes era nuestra. Ahora la gobierna una bestia del fondo del mar. Sigue la costa hacia el sur."),
                      ("¿Y la Cueva de las Mareas?", "En la punta sur, donde la playa se acaba. Sólo los locos van. Y los piratas. Que viene a ser lo mismo.") }),
            N("s_perla", "coral", "Perla", "Pescadora", "Soñadora, valiente.",
              "¿Ves ese coral? Lo saqué yo del fondo, aguantando la respiración. ¡Dos minutos!",
              L("Las redes no se remiendan solas.", "Algún día bucearé hasta la fortaleza hundida."),
              L("¡Pescado fresco!", "¡Esta red está rota otra vez!"),
              new[] { ("¿Qué hay bajo el mar?", "Ciudades, dice mi abuelo. Yo sólo he visto peces y una bota.") },
              Q("REDES NUEVAS", "cuero", 4, "Una tormenta rompió mis redes. ¿Me traes 4 de cuero para reforzarlas?", "¡Gracias! Mañana salgo a pescar. Toma, y vuelve a por pescado cuando quieras.", "45 MONEDAS", 45)),
            N("s_conchita", "coral", "Conchita", "Vendedora de conchas", "Charlatana, cotilla.",
              "¡Conchas, collares, caracolas! ¿Para tu amada? ¿Para tu amado? ¿Para tu caballo?",
              L("¡Esta caracola canta si la soplas!", "¿Sabes lo último? ¡Ay, no te lo puedo contar!"),
              L("¡Conchas bonitas!", "¿Has oído lo de...?"),
              new[] { ("¿Qué se dice por el puerto?", "¡Que el barco del capitán Marino casi se hunde! Y que en la selva del oeste un cazador vio un círculo de rocas con lobos dentro. ¡Ay, qué miedo!") }),
        };

        public static IEnumerable<NpcDef> Of(string town)
        {
            foreach (var d in All) if (d.town == "S_" + town) yield return d;
        }

        public static string SignText(string town, string name)
        {
            switch (town)
            {
                case "aurora": return "CIUDAD DE AURORA, CAPITAL DEL SUR. NORTE: EL MUELLE Y EL BARCO AL VIEJO MUNDO. ESTE: MIRASOL. SUR: YTZALÁ Y LA SELVA.";
                case "mirasol": return "MIRASOL, ALDEA DE LAS LLANURAS DORADAS. OESTE: AURORA. ESTE: LOS CAÑONES ROJOS Y ROCAROJA. SUR: BROTALUZ.";
                case "ytzala": return "YTZALÁ, ALDEA DE LA SELVA. CUIDADO CON LOS PANTANOS. SUROESTE: EL TEMPLO-FORTALEZA.";
                case "brotaluz": return "BROTALUZ, EL PUEBLO QUE BRILLA DE NOCHE. NO COMAS LAS SETAS ROJAS.";
                case "rocaroja": return "ROCAROJA, PUEBLO MINERO. NORTE: LA CIUDADELA DE OBSIDIANA. PROHIBIDO BAJAR A LA MINA VIEJA.";
                case "coral": return "PUERTO CORAL. EL BARCO DEL CAPITÁN MARINO VA AL PUERTO DE LAS RUINAS, EN EL VIEJO MUNDO.";
            }
            return name ?? "...";
        }
    }
}
