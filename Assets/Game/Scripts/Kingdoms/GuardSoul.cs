using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>Under the helmet there is somebody (2026-12-26). Every guard has a name, a temper and something to tell, always the same ones for
    /// the same post. The temper decides what they say, what they shout, how fast they walk, how far they look and how much they chat;
    /// the kingdom puts its own matters in their mouth, and they remember having spoken with you.</summary>
    public class GuardSoul
    {
        public class Temper { public string id, about, cry; public string[] hail, idle, duty, self, won; public float speed = 1f, sight = 6f, chat = 1f; }
        static string[] L(params string[] l) => l;
        public static readonly Temper[] Tempers =
        {
            new Temper { id = "veterano", about = "Lleva media vida de guardia y se le nota en las rodillas.", cry = "¡A mí, sin prisas!", speed = 0.95f, sight = 7.5f,
                hail = L("Buenas. Pisa por donde piso yo.", "Te he visto venir desde el recodo."), idle = L("He visto caer tres capitanes y ninguna muralla.", "Las rodillas avisan de la lluvia. Hoy callan.", "Mira las sombras, no los árboles."),
                duty = L("Como siempre: nueve partes de aburrimiento y una de gritos.", "Tranquila. Esa es la que más me preocupa."), self = L("Veintidós años de ronda. El primero fue el peor; el segundo, el que cuenta. Los demás son el mismo.", "Tuve una espada con nombre. Se rompió. A esta no le he puesto ninguno."), won = L("Uno menos. Limpiad el filo.", "Bah. En mis tiempos venían de seis en seis.") },
            new Temper { id = "novato", about = "Le queda grande el casco. Le sobra voluntad.", cry = "¡Ay! Digo... ¡a mí!", speed = 1.12f, sight = 5f, chat = 1.2f,
                hail = L("¡Alto! ¿Quién va? ...¿Lo he dicho bien?", "¡Hola! Perdón. Buenas. Circule."), idle = L("¿Era la tercera torre o la cuarta?", "El casco no me deja ver, pero protege muchísimo.", "Mi madre cree que estoy en la cocina."),
                duty = L("¡Muy bien! Creo. ¿Cómo se sabe?", "He dado cuatro vueltas y solo me he perdido en dos."), self = L("Es mi segunda semana. En la primera me dormí de pie, y dicen que eso ya es media carrera.", "Me alisté por el uniforme. Los colores son bonitos, ¿verdad?"), won = L("¿Le he dado yo? ¡Le he dado yo!", "¿Ya está? ¿Puedo abrir los ojos?") },
            new Temper { id = "bromista", about = "Se ríe hasta en los funerales. Le han cambiado de turno por ello.", cry = "¡Eh, feo! ¡Aquí!", chat = 1.6f,
                hail = L("¡Alto! La bolsa o... no, espera, eso lo dicen los otros.", "Contraseña. Vale cualquiera, no me acuerdo de la buena."), idle = L("¿Qué hace un guardia sin caballo? Lo mismo, pero más despacio.", "Le he puesto nombre a cada piedra. Esa es Ramona.", "Si no vuelvo, mi sopa es para el caballo."),
                duty = L("De maravilla. Hoy solo me han atacado dos moscas.", "Dando vueltas. Como la sopa, pero con menos sal."), self = L("Quise ser bufón, pero pagaban peor y pegaban más.", "Mi padre era guardia, mi abuelo era guardia. Mi bisabuelo era ladrón: de algún sitio hay que partir."), won = L("¡Y sin despeinarme! Bueno, llevo casco.", "Decidle a su madre que lo sentimos.") },
            new Temper { id = "severo", about = "Conoce el reglamento de memoria. El reglamento no le conoce a él.", cry = "¡Formad!", sight = 7f, chat = 0.4f,
                hail = L("Circula.", "Armas envainadas junto a la muralla."), idle = L("Recta la espalda.", "Un puesto vacío es una puerta abierta.", "Silencio en la ronda."),
                duty = L("Sin novedad. Es lo único que debe haber.", "Se cumple. No hay más que decir."), self = L("Una vez llegué tarde. Una. Aquel día entraron.", "No tengo historias. Tengo turnos."), won = L("Amenaza eliminada. A vuestros puestos.", "Correcto.") },
            new Temper { id = "supersticioso", about = "Lleva siete amuletos y desconfía del octavo.", cry = "¡Atrás, mal bicho!", sight = 7f,
                hail = L("Entra con el pie derecho. Hazme caso.", "¿Has visto algún cuervo? ¿Cuántos? No, no me lo digas."), idle = L("Tres veces he contado las torres. Tres veces han salido distintas.", "Hoy el viento huele a lunes.", "No silbes de noche. Contesta algo."),
                duty = L("Mal. Demasiado bien. O sea, mal.", "He tocado hierro en cada esquina. De momento funciona."), self = L("Me leyeron la mano: larga vida y pies fríos. Lo segundo ya se cumple.", "Este diente es de lobo. Este es mío. Los dos dan suerte."), won = L("Lo soñé. Con otro final, pero lo soñé.", "Que nadie pise la sangre. Trae tormenta.") },
            new Temper { id = "poeta", about = "Escribe versos en el dorso de los partes. El capitán los corrige.", cry = "¡Por la muralla y el alba!", speed = 0.92f, chat = 1.3f,
                hail = L("Llega alguien con polvo de cien caminos. Bienvenido sea el polvo.", "Buen paso, caminante."), idle = L("La muralla sueña que es montaña.", "Rima con «acero»... «sendero», no; «puchero», tampoco.", "Qué luz. Lástima de turno."),
                duty = L("La noche es larga y yo, corto de rima.", "Doy vueltas a la ciudad y la ciudad me da vueltas a mí."), self = L("Tengo un libro casi acabado. Le falta el principio.", "Una vez leí un poema a un orco. Se fue. Nunca sabré si le gustó."), won = L("Cayó como cae el otoño: con mucho ruido.", "Breve, como los buenos versos.") },
            new Temper { id = "gloton", about = "Mide la ronda en comidas. Va por la merienda.", cry = "¡Y yo sin comer!", speed = 0.9f, chat = 1.1f,
                hail = L("¿Eso que huelo es pan? ¿No? Pues sigue.", "Buenas. ¿No llevarás un trocito de queso?"), idle = L("Faltan dos vueltas para el estofado.", "Quien inventó la empanada merece una estatua.", "Mi estómago también hace guardia."),
                duty = L("Con hambre. Pero con honor. Pero con hambre.", "La ronda, bien. El rancho, peor que el enemigo."), self = L("Conozco las doce tabernas de la ciudad. En once me fían.", "Pedí la muralla del norte porque da a la panadería."), won = L("Esto abre el apetito.", "¿Se come? No, ¿verdad?") },
            new Temper { id = "orgulloso", about = "Limpia el escudo cuatro veces al día. Dos son para mirarse.", cry = "¡Atrás! ¡Ahora me toca a mí!", speed = 1.05f,
                hail = L("Sí, puedes mirar el uniforme. Sin tocar.", "Saluda como es debido: estos colores se han ganado."), idle = L("El mejor filo de la guardia. Lo digo yo, que lo afilo.", "Que se vea el emblema. Para eso está.", "El de la torre me envidia. Se le nota desde aquí."),
                duty = L("Impecable. Estando yo, ¿cómo iba a ir?", "Ningún enemigo pasa. Saben quién está hoy."), self = L("Gané el torneo de primavera. El de verano estaba amañado.", "Estos colores los llevó mi abuela en la muralla. Yo los llevo mejor."), won = L("¿Lo habéis visto? Decid que lo habéis visto.", "Ni una mancha en el uniforme.") },
            new Temper { id = "melancolico", about = "Mira mucho al horizonte. El horizonte no contesta.", cry = "Otra vez... ¡a mí!", speed = 0.88f, chat = 0.7f,
                hail = L("Pasas. Todos pasan. Yo me quedo.", "Buen viaje. Alguien tiene que tenerlo."), idle = L("Desde aquí se ve mi casa. Desde mi casa no se me ve a mí.", "Las hojas también hacen guardia, hasta que se cansan.", "Hay días que la muralla es para que no salgamos."),
                duty = L("Va. Siempre va. Esa es la pena.", "Tranquila como una carta que no llega."), self = L("Ella vive al otro lado de la montaña. Le escribo. Contesta su hermano.", "Quería ver el mar. Me dieron la muralla, que también acaba en cielo."), won = L("También él tendría a alguien esperando.", "Ya está. Nunca se siente como uno cree.") },
            new Temper { id = "curioso", about = "Pregunta tanto que una vez confesó un inocente.", cry = "¿Y ese qué es? ¡A por él!", sight = 8f, chat = 1.5f,
                hail = L("¿De dónde vienes? ¿Y a dónde vas? ¿Y eso qué es?", "Esas botas han pisado cuevas. ¿Cuál?"), idle = L("¿Quién contó por primera vez las estrellas? ¿Y quién lo comprobó?", "Bajo esa piedra vive algo. Lo tengo apuntado.", "¿Por qué el caballo siempre mira al oeste?"),
                duty = L("Interesantísima. He contado mil doscientas piedras y sobra una.", "Bien. ¿Y la tuya? ¿Qué has visto? ¿Mordía?"), self = L("Quería ser cartógrafo, pero me mareo con los mapas.", "Tengo un cuaderno con todas las cosas raras. Tú sales en la página cuarenta."), won = L("¿Puedo quedarme un diente? Es para mirarlo.", "Fascinante. Y ahora, muerto.") },
        };
        /// <summary>What is on the mind of the guard of each kingdom.</summary>
        static readonly Dictionary<string, string[]> Home = new Dictionary<string, string[]>
        {
            ["valtherion"] = L("El león de la bandera ruge por nosotros. A mí ya no me queda voz.", "El azul se ve de lejos. Esa es la idea.", "La corona paga el día uno. Hoy no es uno."),
            ["aurelith"] = L("Blanco y oro. Precioso. Adivina quién lava el blanco.", "El sol de la bandera no calienta, pero anima.", "Aquí hasta las puertas piden que las trates de usted."),
            ["noxheim"] = L("La luna de la bandera nos ve mejor de noche. Nosotros a ella también.", "En Noxheim nadie teme a la oscuridad. Le pagamos alquiler.", "Si te invitan a cenar en una cripta, lleva abrigo."),
            ["valgrimm"] = L("El lobo de la bandera es de verdad. Vive detrás del cuartel.", "Aquí el rojo es para que nos encuentren en la nieve.", "Frío no hace. Frío hizo el año pasado."),
            ["mirasol"] = L("El girasol mira al sol y yo miro el camino. Él sale ganando.", "Con este naranja no hay quien se esconda. Tampoco hace falta.", "Agua en la cantimplora y sombra en el casco: eso es estrategia."),
            ["ytzala"] = L("El jaguar de la bandera no duerme. Por eso a mí me dejan cabecear.", "La selva se acerca un dedo cada noche. Por la mañana la empujamos.", "Si una liana se mueve, no es una liana."),
        };
        static readonly (string id, string a, string b)[] Pairs =
        {
            ("veterano", "Esa correa, más corta.", "Sí, sí. Ya va."), ("novato", "¿Tú has visto alguno de cerca?", "Demasiado. Mira al frente."), ("bromista", "Te sigue una vaca.", "No voy a mirar... ¿Dónde?"),
            ("severo", "Vas fuera de paso.", "El paso va fuera de mí."), ("supersticioso", "Has pisado la raya.", "¿Qué raya? ¿QUÉ RAYA?"), ("poeta", "¿Qué rima con «guardia»?", "«Tardía», como tu relevo."),
            ("gloton", "¿Te vas a acabar eso?", "Es mi guante."), ("orgulloso", "¿Me brilla el casco?", "Se te ve desde el reino de al lado."), ("melancolico", "¿Nunca piensas en irte?", "Todos los días, hasta la hora de cenar."), ("curioso", "¿Qué habrá detrás de esa loma?", "Otra loma. Sigue andando."),
        };

        public Temper temper; public string name, realm, job; public int seed; public float next; public bool fought; Walker _w;
        string Key => $"guardia_{realm}_{seed}"; static PlayerState S => GameManager.State;

        /// <summary>Gives this body its soul: the one that belongs to this number in this kingdom.</summary>
        public static GuardSoul Enlist(Walker w, string realm, int seed, string name = null, string job = "Guardia")
        {
            int h = (seed * 73856093 ^ realm.Length * 19349663 ^ realm[0] * 83492791) & 0x7fffffff; var s = new GuardSoul { _w = w, realm = realm, seed = seed, job = job, temper = Tempers[(h / 7) % Tempers.Length] };
            if (name == null) { var n = RealmFolk.NamesOf(realm); var l = (w.LookName == "HeroSwordswoman" || h % 3 == 0 ? n.f : n.m).Split(' '); name = l[(h / 11) % l.Length]; }
            s.name = name; w.who = name + ", " + job.ToLowerInvariant(); w.soul = s; w.cry = s.temper.cry; w.speed *= s.temper.speed; w.sight = s.temper.sight; w.lines = s.temper.idle; w.fighter = true; w.coward = false; w.talk = _ => s.Talk(); s.next = Time.time + Random.Range(5f, 20f); return s;
        }
        static string One(string[] l) => l[Random.Range(0, l.Length)];

        /// <summary>What they say to a hero who comes close: it depends on the hour, the sky, your title and whether you have met.</summary>
        public string Hail()
        {
            var r = Realms.Of(realm); var d = Realms.Get(realm); var ws = WeatherSystem.Current; float k = Random.value;
            if (r.rank >= 4 && k < 0.5f) return $"¡Firmes! {(temper.id == "novato" ? "¿Se dice «excelencia»? ¡Excelencia!" : "Un honor, " + S.DisplayName + ".")}"; if (r.rank >= 1 && k < 0.3f) return $"{Realms.Title(d, r.rank)}, ¿verdad? Puedes pasar cuando quieras.";
            if (r.favor < 0 && k < 0.5f) return "Tú. He oído hablar de ti, y no a tu madre."; if (S.Has(Key) && k < 0.55f) return temper.id == "severo" ? "Otra vez tú. Circula." : $"¡{S.DisplayName}! Otra vez por aquí.";
            if (Court.Siege && k < 0.8f) return "¡Dentro o fuera, pero decide! ¡Vienen!"; if (ws != null && ws.Weather == WeatherSystem.Sky.Storm && k < 0.7f) return "¡Busca techo! ¡Yo no puedo, pero tú sí!"; if (ws != null && WeatherSystem.Current.Raining && k < 0.7f) return "Llueve por dentro del casco. Otra vez.";
            if (DayNight.IsNight && k < 0.75f) return "De noche fuera de la muralla... Acércate a la antorcha."; return One(temper.hail);
        }
        public string Mutter() => Random.value < 0.35f ? One(Home[realm]) : One(temper.idle);
        public string After() => One(temper.won);
        public static (string, string) Exchange(GuardSoul a, GuardSoul b) { var p = Pairs.First(x => x.id == a.temper.id); return Random.value < 0.75f ? (p.a, p.b) : (One(Home[a.realm]), One(b.temper.idle)); }

        // ------------------------------------------------------------ talking
        void Talk() { string hi = Hail(); if (!S.Has(Key)) { S.Set(Key); hi += $" Me llamo {name}."; } Box(hi); }
        void Box(string text)
        {
            if (!_w || _w.soul != this) { WorldUI.CloseAll(); return; } var near = WorldSim.Nearest(_w.transform.position); WorldUI.TalkPaint = RealmUniform.Portrait(_w.LookName, realm); WorldUI.TalkCrest = realm;
            WorldUI.Talk(_w.Portrait ? new[] { _w.Portrait } : null, name, job, text, new[] { "¿Cómo va la guardia?", "Háblame de ti", "¿Qué se cuenta por aquí?", "Seguir mi camino" }, new Action[]
                { () => Box(Random.value < 0.4f ? One(Home[realm]) : One(temper.duty)), () => Box(One(temper.self)), () => Box(Rumors.Hear(near)), WorldUI.CloseAll });
        }
    }
}
