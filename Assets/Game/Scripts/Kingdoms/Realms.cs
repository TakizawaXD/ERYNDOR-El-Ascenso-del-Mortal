using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What a kingdom remembers about the hero and about itself (inside PlayerState, so old saves simply start from nothing).</summary>
    [Serializable]
    public class RealmState
    {
        public string id; public float favor; public int rank;              // 0..100 · title held (Realms.Titles)
        public float unrest = 20; public int reign;                          // 0..100 · 0 the first monarch, 1 or 2 the heir who was crowned
        public int treasury = 60, army = 50;                                 // what the council decides moves them
        public string errand = "", what = "", dest = ""; public int need, from, errandDay, errands;   // the royal errand under way
        public List<int> houses = new List<int> { 0, 0, 0 };                 // how each noble house looks at you, -50..50
        public List<float> ties = new List<float>();                         // friendship with the other kingdoms, -100..100
        public List<string> homes = new List<string>(); public string room = ""; public int roomUntil;
        public int guard, guardDay, stipendDay, courtDay, siegeDay; public bool plot, plotTold; public int eventDay, events, crownDay, giftDay, tick;      // guard rounds served · the conspiracy
        public bool banned, pass, told, wary; public int drawn, lawDay, killed;      // the law of the capitals (CityLaw): gates closed · fine paid · it wrote to the others · it has been told about you
    }

    /// <summary>The six kingdoms (2026-12-26): who rules, who whispers in their ear, what they are proud of. The cities themselves are in
    /// Resources/Reinos (Tools/reinos/ciudad.py); RealmCity builds them, RealmFolk peoples them and Court makes them move.</summary>
    public static class Realms
    {
        public class Who { public string name, title, about, look; public bool lady; public Color tint = Color.white; public string[] says; }
        public class Def
        {
            public string id, name, people, town, faction, order, lands, music; public char region; public Vector2 near; public Color color, metal;
            public Who king, consort, heir1, heir2, general, treasurer, envoy, spy, chamberlain, mage, captain, priest; public string[] houses, houseAbout, laws, customs, history, folk, foes;
            public int Index => Array.IndexOf(All, this);
        }
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Who P(string title, string name, string about, string look, string tint, params string[] says) => new Who { title = title, name = name, about = about, look = look, tint = Hex(tint), says = says };

        public static readonly Def[] All =
        {
            new Def
            {
                id = "valtherion", name = "Valtherion", people = "valtheriano", town = "ciudadela", faction = "corona", order = "Orden del León Azul", lands = "Señorío de Rocablanca", music = "reino_valtherion", region = 'i', near = new Vector2(108, 184), color = Hex("5b86e0"), metal = Hex("f0c84c"),
                king = P("Rey", "Aldric", "Justo, cansado y más listo de lo que aparenta. Heredó la corona en plena guerra y nunca ha dormido una noche entera.", "NpcMartin", "ffe69e", "Un rey escucha primero. Habla.", "Mi padre decía que el trono es la silla más incómoda del reino. Tenía razón.", "Por las mañanas aún bajo a la Ciudadela vieja. La gente de allí me conoce desde niño."),
                consort = P("Reina", "Leonor", "Fundó tres escuelas y aprendió a tirar con arco para no tener que pedir escolta.", "HeroPriestess", "dfe8ff", "Si mi marido te ha dicho que duerme bien, miente.", "Las escuelas cuestan menos que las murallas y aguantan más."),
                heir1 = P("Princesa", "Isaura", "La heredera. Entrena con los caballeros y gana casi siempre.", "HeroSwordswoman", "cfe0ff", "Dicen que una princesa no debe sudar. Dicen muchas cosas."),
                heir2 = P("Príncipe", "Tristán", "Prefiere los libros. Sabe de leyes más que el magistrado, y se le nota.", "NpcNico", "ffffff", "¿Sabías que robar un pato se castiga peor que insultar al rey? Lo he comprobado. En el libro, digo."),
                general = P("General", "Rodrigo Alcor", "Treinta años de guerra y ni una medalla puesta.", "HeroCrusader", "b8c8e8", "Un ejército come tres veces al día. Las batallas, una al año. Haz la cuenta."),
                treasurer = P("Tesorera", "Beatriz Montfer", "Cuenta monedas y silencios.", "NpcMarta", "ffffff", "El oro no compra lealtad. La alquila."),
                envoy = P("Diplomático", "Lope Ferrán", "Habla seis lenguas y se calla en todas.", "NpcIlmaro", "ffffff", "Una guerra es una cena que alguien no supo organizar."),
                spy = P("Consejera", "la Dama Gris", "Nadie sabe su nombre. Ella sabe el tuyo.", "NpcElvira", "b8b8c8", "No me mires. Mira el tapiz. ¿Ves la puerta? Yo tampoco."),
                chamberlain = P("Chambelán", "Osric", "Lleva la agenda del rey y sospecha de todos los que no están en ella.", "NpcBartolo", "ffffff", "Su Majestad recibe de nueve a una y de cuatro a siete. La puntualidad también es una reverencia."),
                mage = P("Mago real", "Eldren", "Predijo una helada en agosto. Aún se lo recuerdan.", "NpcTordo", "b8c0ff", "La magia es como la sopa: remover mucho no la mejora."),
                captain = P("Capitana", "Mencía", "Manda la guardia de la ciudad y conoce cada tejado.", "HeroSwordswoman", "a8c0f0", "Tenemos la paga justa y las botas rotas. ¿Aún quieres alistarte?"),
                priest = P("Obispo", "Anselmo", "Bendice espadas con cara de pedir perdón.", "NpcGalen", "fff0c0", "Entra. La luz no pregunta de dónde vienes."),
                houses = new[] { "Montfer", "Alcor", "Rocablanca" }, houseAbout = new[] { "banqueros. Prestaron dinero a tres reyes y a los enemigos de esos reyes", "soldados. Siempre hay un Alcor en la muralla", "dueños de las canteras. Media ciudad está hecha con su piedra" },
                laws = new[] { "Nadie desenvaina en la plaza mayor.", "El pan tiene un precio máximo, y el rey lo paga si sube.", "Todo acusado puede pedir la palabra tres veces." }, customs = new[] { "Al pasar un entierro, se calla hasta el herrero.", "El primer grano del año se deja en la puerta de un desconocido.", "Los recién casados tocan la campana de la plaza." },
                history = new[] { "Valtherion nació de un campamento de heridos junto a un río. Nadie quiso seguir andando, y levantaron una muralla.", "El León Azul no fue un león. Fue una mujer con un estandarte y muy mal genio.", "Diez coronas se repartieron el mundo. Esta es la única que nunca cambió de cabeza por la fuerza." },
                folk = new[] { "Mi abuela decía que la piedra azul da suerte. Vendía piedra azul.", "Si oyes la campana dos veces, es fiesta. Tres, coge al niño y corre.", "El rey saluda con la mano izquierda. Dicen que la derecha no la suelta nunca de la espada.", "¿Buscas posada? Sigue el olor a guiso, no el cartel." }, foes = new[] { "Orc", "GoblinRider", "KnightFallen" },
            },
            new Def
            {
                id = "aurelith", name = "Aurelith", people = "aurelita", town = "aurora", faction = "orden", order = "Orden del Alba Serena", lands = "Señorío de las Terrazas", music = "reino_aurelith", region = 'c', near = new Vector2(362, 380), color = Hex("58c0cc"), metal = Hex("f0d078"),
                king = P("Reina", "Elianne", "Astrónoma antes que reina. Mide el tiempo en eclipses y las promesas en años.", "HeroPriestess", "fff4d8", "Siéntate. Las estrellas tardan mil años en contestar; yo procuro hacerlo antes.", "Abajo solo ven ruinas y templos vacíos. Mejor. Lo que se ve, se saquea.", "Gobernar es recordar qué olvidan los demás."),
                consort = P("Consorte", "Aurelio Vael", "Arquitecto. Diseñó la cúpula y nunca se fía de ella.", "NpcTomas", "ffffff", "Si oyes crujir la cúpula, no corras. Bueno, corre un poco."),
                heir1 = P("Príncipe", "Lucien", "Escribe poemas que nadie le pide y negocia tratados que nadie más entiende.", "NpcIlmaro", "e8f4ff", "Un tratado es un poema en el que todos mienten a la vez."),
                heir2 = P("Princesa", "Maelis", "Aprendiz de la torre. Incendió la biblioteca una vez. Solo un poco.", "NpcInes", "ffe8f4", "Fue un estante. Y eran los de contabilidad."),
                general = P("Comandante", "Ysolde Orsay", "Defiende la ciudad con veinte lanzas y una reputación enorme.", "HeroSwordswoman", "f0f0ff", "La mejor batalla es la que el enemigo cree haber perdido."),
                treasurer = P("Contador mayor", "Remi", "Cuenta los libros antes que el oro.", "NpcRamiro", "ffffff", "Tenemos noventa mil libros y cuarenta sillas. Las prioridades están claras."),
                envoy = P("Embajadora", "Coralie", "Nunca ha dicho que no. Tampoco que sí.", "NpcLucia", "ffffff", "Lo estudiaremos con el mayor interés. ¿Ves? Así se hace."),
                spy = P("Archivero", "Noel", "Guarda las cartas que la gente creyó quemar.", "NpcBartolo", "d8d8e8", "El fuego borra menos de lo que la gente espera."),
                chamberlain = P("Maestra de ceremonias", "Odile", "Sabe el orden exacto en que hay que inclinarse.", "NpcElvira", "ffffff", "Tres pasos, inclinación, dos pasos. Si dudas, sonríe y no pises la alfombra dorada."),
                mage = P("Archimaga", "Seren", "Rectora de las academias. Suspende con amabilidad.", "HeroPriestess", "c8d8ff", "Toda magia es una pregunta bien formulada."),
                captain = P("Capitán", "Théo", "Guardia del Alba. Se levanta antes que el sol por costumbre.", "HeroCrusader", "fff0e0", "Aquí la guardia patrulla en silencio. Hay gente leyendo."),
                priest = P("Sacerdotisa", "Alba", "Cuida los altares de los Primordiales.", "NpcClara", "fff8d8", "Los dioses se fueron. Alguien tiene que regar las plantas."),
                houses = new[] { "Lúmine", "Vael", "Serafín" }, houseAbout = new[] { "la casa de la reina: astrónomos y vidrieros", "arquitectos. Todo lo que se sostiene, lo sostienen ellos", "músicos y diplomáticos. Oyen crecer la hierba y los rumores" },
                laws = new[] { "Está prohibido destruir un libro, aunque sea malo.", "Nadie puede ser juzgado de noche.", "Quien enseña no paga impuestos." }, customs = new[] { "Al anochecer se enciende una vela por alguien que no está.", "Los contratos se firman bajo un cerezo.", "Se regala un libro al que se marcha de viaje." },
                history = new[] { "Cuando los Primordiales callaron, los sabios subieron a esta colina a esperar que volvieran a hablar. Siguen esperando, con mejor mobiliario.", "Las ruinas de abajo fueron la primera ciudad. La reina las deja como están para que nadie mire hacia arriba.", "Mil ventanas tiene el palacio. Una está siempre tapada, y nadie dice cuál." },
                folk = new[] { "Estudio para maestra. Me falta un examen y nueve años.", "Los cerezos florecen siempre. No preguntes a los de la torre, que explican.", "En las galerías venden cristal que canta. Desafina un poco.", "¿Has visto la biblioteca? Entré por una receta y salí en primavera." }, foes = new[] { "Skeleton", "EyeWatcher", "SkeletonSpear" },
            },
            new Def
            {
                id = "noxheim", name = "Noxheim", people = "noxheimer", town = "ciudadela", faction = "corona", order = "Orden del Velo", lands = "Señorío de los Faroles", music = "reino_noxheim", region = 'd', near = new Vector2(620, 240), color = Hex("b06ac0"), metal = Hex("d8d2e4"),
                king = P("Rey", "Casimir", "Cortés, pálido y puntual. Heredó una mesa puesta para una cena que nunca termina.", "NpcBartolo", "c8b8e0", "No te asustes de la oscuridad. Aquí es la que barre las calles.", "Mi antepasado invitó a cenar a la Muerte. Aún no hemos podido levantarnos de la mesa.", "La gente teme a Noxheim. Eso nos ahorra una muralla."),
                consort = P("Reina", "Vesper", "Toca el clavicordio a medianoche. Los vecinos de tres calles lo agradecen, o eso dicen.", "NpcElvira", "d8b8d8", "¿Oíste la música? Qué raro. Anoche no toqué."),
                heir1 = P("Princesa", "Morrigan", "Doma cuervos y embajadores.", "HeroSwordswoman", "c0a8d8", "Los cuervos traen mejores noticias que los nobles. Y muerden menos."),
                heir2 = P("Príncipe", "Dorian", "Coleccionista de relojes parados.", "NpcNico", "d0c8e8", "Todos marcan la misma hora. No fui yo."),
                general = P("Lancera mayor", "Hessa Sangral", "Se ríe en las batallas y en los entierros.", "HeroAxeKnight", "a898c0", "Mis lanzas no tienen miedo. Se lo prohibí por escrito."),
                treasurer = P("Tesorero", "Igor Crepús", "Cobra impuestos hasta por las sombras.", "NpcRamiro", "c8c0d8", "La sombra ocupa calle. La calle es del rey. Dos monedas."),
                envoy = P("Emisaria", "Lenore", "Le gustan las despedidas largas.", "NpcLucia", "d0c0e0", "Fuera nos llaman malditos. Luego piden crédito."),
                spy = P("Confesor", "Vlad", "Escucha a todos. No absuelve a nadie.", "NpcGalen", "b0a8c0", "Un secreto pesa menos entre dos. Trae el tuyo."),
                chamberlain = P("Mayordomo", "Alarico", "Lleva sirviendo la misma cena desde hace mucho. Mucho.", "NpcTomas", "c8c8d8", "El rey recibe cuando la vela llega a la mitad. O a las nueve, si prefiere el reloj."),
                mage = P("Nigromante real", "Umbra", "Con licencia, sello y horario de oficina.", "NpcTordo", "b898e0", "Los muertos son educados. Los vivos, ya veremos."),
                captain = P("Capitán", "Draven", "Conoce a cada ladrón por su nombre de pila.", "HeroCrusader", "9890b8", "De noche patrullamos en parejas. La pareja no siempre está viva."),
                priest = P("Prior", "Silvano", "Reza en voz baja para no despertar a nadie.", "NpcMartin", "c0b8d0", "Aquí las campanas suenan solas. Nosotros ponemos la hora."),
                houses = new[] { "Morvane", "Velmort", "Sangral" }, houseAbout = new[] { "criadores de cuervos y guardianes del archivo", "la casa del rey. Todos se parecen a los retratos, demasiado", "lanceros. Entierran a los suyos de pie" },
                laws = new[] { "No se apaga un farol ajeno.", "A los muertos se les paga lo que se les debía.", "Mentir en un velatorio cuesta una lengua. O diez monedas, desde la reforma." }, customs = new[] { "Se deja un plato vacío en cada cena.", "Los niños aprenden a contar con campanadas.", "Nadie da las gracias dos veces: la segunda la oye otro." },
                history = new[] { "El cuarto de los diez reyes no quiso que acabara su última cena. No acabó. El castillo aprendió a vivir alrededor de la mesa.", "La grieta que parte la ciudad se abrió la noche en que dejaron de contestar las cartas del norte.", "Dicen que Noxheim está maldita. Los noxheimers lo dicen también, para que no suban los alquileres." },
                folk = new[] { "Buenas noches. Aquí siempre son buenas.", "Si te cruzas con alguien sin sombra, salúdalo. Es de familia bien.", "El puente aguanta. Lo de abajo, también.", "Compré velas para un mes. Han durado una tarde. Alguien sopla." }, foes = new[] { "BloodMonster", "ScytheCultist", "Skeleton" },
            },
            new Def
            {
                id = "valgrimm", name = "Valgrimm", people = "valgrimés", town = "valgrimm", faction = "norte", order = "Hermandad del Lobo", lands = "Señorío de los Dos Fiordos", music = "reino_valgrimm", region = 'e', near = new Vector2(131, 82), color = Hex("d8606c"), metal = Hex("e2ecf6"),
                king = P("Reina", "Ingrid", "Se ganó la corona en el hielo, no en la cuna. Come con sus soldados y los llama por su nombre.", "HeroPriestess", "e0f0ff", "Acércate al fuego. Aquí nadie habla con frío.", "Una corona pesa menos que un hacha y hace más daño.", "También me verás en la fortaleza vieja. Una reina que solo se sienta se congela."),
                consort = P("Consorte", "Torvald", "Construye barcos en un reino de montañas. Tiene sus motivos.", "HeroAxeKnight", "ffffff", "El día que el hielo se funda, me daréis las gracias."),
                heir1 = P("Princesa", "Astrid", "Cazó su primer oso a los doce. El oso opina distinto.", "HeroSwordswoman", "e8f0ff", "Era pequeño. El oso. Bueno, y yo."),
                heir2 = P("Príncipe", "Leif", "Quiere ser skaldo. Canta fatal y le aplauden igual.", "NpcNico", "ffffff", "¿Quieres oír mi saga? Son solo cuarenta estrofas."),
                general = P("Jarl", "Bjorn Hrafn", "Perdió un ojo y ganó una historia distinta para cada taberna.", "HeroAxeKnight", "d8c8b8", "Fue un dragón. O una gaviota. Depende de quién pague."),
                treasurer = P("Guardiana de almacenes", "Sigrun", "En Valgrimm el tesoro se come.", "NpcMarta", "ffffff", "El oro no llena ollas. Cuento sacos."),
                envoy = P("Mensajero mayor", "Eirik", "Cruza el paso en invierno por gusto.", "NpcTomas", "ffffff", "La diplomacia del norte es sencilla: primero beber, luego hablar, luego repetir."),
                spy = P("Vidente", "Hild", "Tira las runas y luego pregunta en la taberna, por si acaso.", "NpcElvira", "d8e0e8", "Las runas dicen que vienes a preguntar algo. Las runas aciertan mucho con eso."),
                chamberlain = P("Senescal", "Gunnar", "Anuncia a los invitados a gritos. Es la tradición. Eso dice.", "NpcBartolo", "ffffff", "¡LA REINA RECIBE DE NUEVE A UNA! Y de cuatro a siete. Perdona, es la costumbre."),
                mage = P("Rúnico", "Ulf", "Graba runas en todo lo que se está quieto.", "NpcTordo", "c8e0ff", "No toques esa. Ni esa. Esa es una cuchara, pero tampoco."),
                captain = P("Escudera mayor", "Ragna", "Entrena a los reclutas descalzos en la nieve. Los suyos y los ajenos.", "HeroSwordswoman", "c8d0e0", "Si aguantas mi patio, aguantas cualquier cosa."),
                priest = P("Guardián", "Olaf", "Cuida el Primer Hielo, que no se ha derretido nunca.", "NpcGalen", "e8f8ff", "Pon la mano en el hielo. Si quema, estás vivo."),
                houses = new[] { "Hrafn", "Stormvik", "Bjarn" }, houseAbout = new[] { "guerreros y narradores. Es difícil saber dónde acaba lo uno", "navegantes sin mar. Esperan", "cazadores. Su salón huele a oso porque hay un oso" },
                laws = new[] { "A nadie se le niega techo en una tormenta.", "Las deudas de sangre se pagan con trabajo, no con sangre.", "El que rompe un escudo, forja dos." }, customs = new[] { "El primer trago es para los que no volvieron.", "Se canta al derribar un árbol.", "Las hachas se dejan en la puerta. Casi todas." },
                history = new[] { "Los clanes se mataban por el fuego de una sola hoguera. Una mujer la apagó y dijo: ahora hacemos una juntos.", "El trono es de piedra y roble del primer barco, que nunca llegó a navegar.", "El Coloso duerme al norte. Por eso aquí se canta fuerte: para oír si para." },
                folk = new[] { "¡Cierra la puerta, que se escapa el calor!", "Hoy hace bueno. Solo se me ha helado una ceja.", "Mi primo cruzó el paso en invierno. Era rápido. Casi.", "En el gran salón cabe todo el reino. Lo probamos cada invierno." }, foes = new[] { "OrcFrost", "WolfWarrior", "GoblinViking" },
            },
            new Def
            {
                id = "mirasol", name = "Mirasol", people = "mirasoleño", town = "mirasol", faction = "liga", order = "Orden del Girasol", lands = "Señorío de los Naranjos", music = "reino_mirasol", region = 'P', near = new Vector2(420, 250), color = Hex("f0a040"), metal = Hex("fff1c4"),
                king = P("Reina", "Samira", "Mercader antes que reina. Regatea hasta con el sol, y a veces gana.", "NpcLucia", "ffe0b0", "Te doy la bienvenida a la sombra, que aquí es lo más caro.", "Un buen trato deja a los dos un poco molestos.", "Gané esta corona en una subasta. Es una historia larga y casi legal."),
                consort = P("Consorte", "Hakim", "Cocinero. Conquistó a la reina con un guiso y no revela cuál.", "NpcHassan", "ffffff", "Nadie declara una guerra con el estómago lleno. Por eso cocino tanto."),
                heir1 = P("Príncipe", "Navid", "Conoce el precio de todo. Está aprendiendo el valor.", "NpcTomas", "ffe8c8", "Dime una cosa cualquiera y te digo cuánto cuesta. Tú, por ejemplo."),
                heir2 = P("Princesa", "Yasmin", "Se escapa al bazar disfrazada. Todo el bazar lo sabe.", "NpcRocio", "ffffff", "Shhh. Hoy soy vendedora de higos."),
                general = P("Comandante", "Farid Solano", "Protege las caravanas y duerme en ellas.", "HeroCrusader", "f0d0a0", "Un camino seguro vale por mil soldados. Y sale más barato."),
                treasurer = P("Maestra de cuentas", "Zoraida Azafrán", "Calcula de memoria mientras discute de otra cosa.", "NpcElvira", "ffffff", "Me debes tres monedas. Aún no sabes por qué. Ya lo verás."),
                envoy = P("Enviado", "Idris", "Ha vendido arena en el desierto.", "NpcIlmaro", "ffffff", "Era arena de muy buena calidad."),
                spy = P("Perfumista", "Nadira", "Reconoce a un mentiroso por el olor.", "NpcInes", "ffe0e8", "Miedo, caballo y pan de ayer. Has venido con prisa."),
                chamberlain = P("Maestro de puertas", "Omar", "Tiene cuarenta llaves y ninguna etiqueta.", "NpcRamiro", "ffffff", "La reina recibe de nueve a una y de cuatro a siete. La siesta es ley."),
                mage = P("Alquimista", "Soraya", "Convierte plomo en oro. Al revés le sale mejor.", "NpcClara", "ffe8b0", "Si huele a limón, vamos bien. Si no huele, sal corriendo."),
                captain = P("Capitán", "Tarik", "Guardia de la Solana. El único que lleva armadura en agosto.", "HeroCrusader", "ffd8a0", "Persigo ladrones a la hora de la siesta. Es cuando nadie corre, ni ellos."),
                priest = P("Guardiana del mediodía", "Amina", "Abre el templo cuando la sombra desaparece.", "HeroPriestess", "fff0c0", "El sol sale para todos. Las sombras hay que ganárselas."),
                houses = new[] { "Naranjal", "Solano", "Azafrán" }, houseAbout = new[] { "dueños de los huertos y del agua, que es decir de todo", "caravaneros. Nunca los encuentras en casa", "especieros. Su puerta huele a otro continente" },
                laws = new[] { "Un trato cerrado con la mano vale como uno escrito.", "Nadie paga por beber en una fuente.", "Pesar mal se castiga: un año pesando bien, gratis." }, customs = new[] { "Se ofrece té antes de hablar de dinero. Y durante.", "Los toldos se tiñen del color del primer hijo.", "En la cosecha, los ricos sirven la mesa." },
                history = new[] { "Mirasol fue un pozo. Luego dos personas quisieron venderse agua la una a la otra.", "La primera reina compró el trono a un rey arruinado y le dejó quedarse a comer. Se quedó treinta años.", "El Gran Bazar no ha cerrado desde hace dos siglos. Hubo un incendio. Se vendió la ceniza." },
                folk = new[] { "¡Naranjas! Dulces como una mentira bien contada.", "Hoy regalo el segundo si pagas el tercero.", "Al palacio se entra por la sombra. Hazme caso.", "¿Ves ese puesto? Lo mismo que el mío, pero con peor vendedor." }, foes = new[] { "GoblinRider", "OrcDesert", "GoblinAxe" },
            },
            new Def
            {
                id = "ytzala", name = "Ytzalá", people = "ytzal", town = "ytzala", faction = "liga", order = "Orden del Jaguar", lands = "Señorío de las Ceibas", music = "reino_ytzala", region = 'Y', near = new Vector2(99, 321), color = Hex("40c090"), metal = Hex("f0b93a"),
                king = P("Rey", "Balam", "Habla poco y la selva se calla para oírle.", "NpcHassan", "d8ffd8", "La piedra recuerda tus pasos. Pisa con cuidado.", "Gobierno para los que aún no han nacido. Los vivos se quejan más.", "Otros reinos cortan el árbol. Nosotros le preguntamos."),
                consort = P("Reina", "Ixchel", "Curandera. Conoce mil plantas y cuáles no hay que mencionar.", "NpcRocio", "e0ffe0", "Esa hoja cura la fiebre. La de al lado cura las ganas de preguntar."),
                heir1 = P("Príncipe", "Kaan", "Corredor de mensajes. Más rápido que la lluvia.", "NpcTomas", "ffffff", "Tardé un día en cruzar la selva. Me paré a comer."),
                heir2 = P("Princesa", "Itzel", "Lee las estrellas y corrige a los sacerdotes.", "NpcInes", "e8ffe8", "Se han equivocado de eclipse. Otra vez."),
                general = P("Señor de la guerra", "Tzacol Kaan", "Lleva la piel de un jaguar que se murió de viejo. Era su amigo.", "HeroAxeKnight", "c8e8a8", "El que hace ruido en la selva, invita a cenar."),
                treasurer = P("Contador de nudos", "Pakal", "Lleva las cuentas en cuerdas. Un tirón y sabe cuánto debes.", "NpcRamiro", "ffffff", "Este nudo eres tú. Está flojo."),
                envoy = P("Portavoz", "Nicté", "Traduce entre reinos, y entre reinos y monos.", "NpcLucia", "ffffff", "Los monos son más directos."),
                spy = P("Oyente", "Chel", "Se queda quieta hasta que la gente olvida que está.", "NpcElvira", "c8e0c8", "Llevas un rato delante de mí. No pasa nada, le ocurre a todos."),
                chamberlain = P("Guardián del umbral", "Ahau", "Pregunta tres veces quién eres. A la tercera, escucha.", "NpcGalen", "ffffff", "El rey se sienta de nueve a una y de cuatro a siete. El resto del día camina."),
                mage = P("Astrónomo", "Kukul", "Sabe cuándo acaba el mundo y dice que no es urgente.", "NpcTordo", "d8ffc8", "Queda tiempo. No mucho, pero mal repartido."),
                captain = P("Capitana", "Xoc", "Guerreros Jaguar. No los verás hasta que quieran.", "HeroSwordswoman", "b8e0a0", "Hay cuatro de los míos mirándote. No los busques, se ponen tímidos."),
                priest = P("Sumo sacerdote", "Itzamná", "Abre la Plaza Ceremonial cuando cantan las ranas.", "NpcMartin", "f0ffd0", "Las ranas no mienten nunca. Ni callan."),
                houses = new[] { "Ixtal", "Balam", "Tzunun" }, houseAbout = new[] { "talladores de jade. Tardan un año en cada pieza y diez en decidir cuál", "la casa del rey. Dicen que descienden del jaguar", "plumas, tintes y colibríes amaestrados" },
                laws = new[] { "Por cada árbol cortado, tres plantados.", "No se caza en luna nueva.", "El río es de todos; ensuciarlo es robar a todos." }, customs = new[] { "Se saluda a la ceiba al entrar en la ciudad.", "Los nombres se cambian una vez en la vida, y se celebra.", "La comida de fiesta se comparte con los monos. No hay otra opción." },
                history = new[] { "La pirámide estaba aquí antes que nosotros. Entramos con respeto y seguimos encontrando habitaciones.", "El primer rey pactó con el jaguar: él no mata de día, nosotros no entramos de noche.", "Hay un pasadizo bajo la biblioteca de nudos. Nadie lo menciona, así que todos lo conocen." },
                folk = new[] { "Si llueve, espera. Si no llueve, espera también, que lloverá.", "Mi hijo quiere ser jaguar. Ya hemos hablado.", "No te sientes en esa raíz. Le molesta.", "El mejor cacao está en el embarcadero. No digas que te lo dije." }, foes = new[] { "GoblinShaman", "WolfWarrior", "Tentacle" },
            },
        };

        public static Def Get(string id) { foreach (var d in All) if (d.id == id) return d; return null; }
        public static RealmState Of(string id)
        {
            var s = GameManager.State; if (s == null) return new RealmState { id = id }; var r = s.realms.Find(x => x.id == id);
            if (r == null) { r = new RealmState { id = id, siegeDay = s.day + 6 + Array.FindIndex(All, d => d.id == id) * 2 }; s.realms.Add(r); }
            while (r.ties.Count < All.Length) { int i = Array.FindIndex(All, d => d.id == id), j = r.ties.Count; r.ties.Add(i == j ? 100 : ((i * 37 + j * 37 + i * j * 13) % 60) - 15); }
            while (r.houses.Count < 3) r.houses.Add(0); return r;
        }
        public static float Tie(Def a, Def b) => Of(a.id).ties[b.Index];
        public static void Tie(Def a, Def b, float n) { var x = Of(a.id); var y = Of(b.id); x.ties[b.Index] = Mathf.Clamp(x.ties[b.Index] + n, -100, 100); y.ties[a.Index] = Mathf.Clamp(y.ties[a.Index] + n, -100, 100); }
        public static string TieWord(float t) => t >= 60 ? "hermanos de armas" : t >= 25 ? "aliados" : t > -10 ? "se toleran" : t > -45 ? "tensos" : "al borde de la guerra";

        // ------------------------------------------------------------ the hero at court
        public static readonly int[] Steps = { 0, 12, 30, 50, 72, 92 };
        public static string Title(Def d, int rank) => rank <= 0 ? "Forastero" : rank == 1 ? "Huésped de la corte" : rank == 2 ? "Amistad de la Corona" : rank == 3 ? d.order : rank == 4 ? d.lands : "Mano del Trono de " + d.name;
        public static int Earned(RealmState r) { int k = 0; for (int i = 1; i < Steps.Length; i++) if (r.favor >= Steps[i]) k = i; return k; }
        /// <summary>The kingdom thinks better or worse of you (and so does its faction, a little).</summary>
        public static void Please(Def d, float n, bool say = true)
        {
            var r = Of(d.id); float was = r.favor; r.favor = Mathf.Clamp(r.favor + n, -50, 100); Factions.Please(d.faction, n * 0.4f); if (!say || Mathf.Abs(n) < 0.5f) return;
            UIRoot.Toast((n > 0 ? "+" : "") + Mathf.RoundToInt(n) + " FAVOR DE " + d.name.ToUpperInvariant() + (Earned(r) > r.rank && r.favor > was ? " · LA CORONA QUIERE HONRARTE" : ""), 2.6f);
        }
        public static string FavorWord(float f) => f >= 92 ? "Venerable" : f >= 72 ? "De la casa" : f >= 50 ? "Honrosa" : f >= 30 ? "Buena" : f >= 12 ? "Conocida" : f > -8 ? "Ninguna" : f > -25 ? "Mala" : "Enemiga";
        public static Who Ruler(Def d) { int g = Of(d.id).reign; return g == 1 ? d.heir1 : g == 2 ? d.heir2 : d.king; }
        /// <summary>"Reina Astrid": an heir changes title with the crown.</summary>
        public static string RulerName(Def d) { int g = Of(d.id).reign; var w = Ruler(d); return g == 0 ? w.title + " " + w.name : (w.title.StartsWith("Princesa") ? "Reina " : "Rey ") + w.name; }
        public static Who Heir(Def d, int k) { int g = Of(d.id).reign; return k == 1 ? g == 1 ? d.king : d.heir1 : g == 2 ? d.king : d.heir2; }
    }
}
