using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The people of a capital: every post of the plan has somebody with a name, a trade and hours. Only those near the hero have a
    /// body (they come from the Walker pool and go back to it); the rest are a line in a list.</summary>
    public class RealmFolk : MonoBehaviour
    {
        public class Person { public string name, role; public Looks.Look look; public string lookName; public Color tint = Color.white; public string[] lines; public bool kid; public Realms.Who court; public string folk; }
        public RealmCity city; public static RealmFolk I { get; private set; } float _next; int _cursor; static readonly List<Walker> _crowd = new List<Walker>();
        public int Bodies { get { int n = 0; foreach (var p in city.posts) if (p.w) n++; return n; } }
        void Awake() => I = this;
        void Start() => Neighbours();
        /// <summary>More people in the streets (2026-12-28): around those of the plan, always the same ones in the same places.</summary>
        void Neighbours()
        {
            var plan = city.posts.Where(p => p.room == "" && p.kind is "vecino" or "vendedor" or "viajero" or "noble" or "nino" or "mercader").ToList(); plan.RemoveAll(p => p.room != ""); if (plan.Count == 0) return; var old = Random.state; Random.InitState(city.def.Index * 977 + 31); string[] kinds = { "vecino", "nino", "artesano", "madre", "nino", "vecino", "abuelo", "nino", "campesino", "noble", "vecino" };
            for (int k = 0, t = 0; k < More && t < More * 12; t++) { Vector2 at = plan[Random.Range(0, plan.Count)].at + Random.insideUnitCircle * 9f; if (!RealmCity.Roomy(at) || !Walker.Open(at, 0.35f) || Room(at) != "" || !city.Streets.Contains(at) || city.posts.Any(p => (p.at - at).sqrMagnitude < 2.6f)) continue; city.posts.Add(new RealmCity.Post { kind = kinds[k++ % kinds.Length], at = at, extra = "", room = "", i = city.posts.Count }); }
            Random.state = old;
        }
        public const int More = 33;
        void OnDestroy() { foreach (var p in city.posts) if (p.w) { p.w.Return(); p.w = null; } EmptyCrowd(); HeroSkin.ForgetFolk(f => Walker.Live.Exists(w => w && w.Folk == f)); if (I == this) I = null; }

        static readonly Dictionary<string, (string f, string m)> Names = new Dictionary<string, (string, string)>
        {
            ["valtherion"] = ("Jimena Alda Teresa Urraca Violante Sancha Berta Constanza", "Nuño Gonzalo Fadrique Bermudo Tello Froilán Guzmán Íñigo"),
            ["aurelith"] = ("Céline Margot Solène Aveline Noémie Lise Odette Mireille", "Bastien Lucas Émile Gaspard Thibault Rémy Olivier Marcel"),
            ["noxheim"] = ("Mina Carmilla Isolda Ofelia Selene Griselda Edda Lucy", "Vasil Emeric Lazar Otto Radu Ambros Klaus Silas"),
            ["valgrimm"] = ("Freydis Gudrun Solveig Inga Helga Thora Liv Runa", "Sven Harald Ivar Knut Rolf Arne Egil Snorri"),
            ["mirasol"] = ("Zahra Leila Dalia Farah Jazmín Nur Salma Aziza", "Karim Rashid Yusuf Salim Bilal Jamal Nasir Anwar"),
            ["ytzala"] = ("Nayeli Zyanya Xóchitl Citlali Izel Yaretzi Tlali Sasil", "Canek Yaxkin Ikal Tonatiuh Chaac Nahuel Tupac Yunuen"),
        };
        static readonly string[] Women = { "NpcRocio", "NpcMarta", "NpcLucia", "NpcInes", "NpcElvira", "NpcClara", "NpcBruna" }, Men = { "NpcTomas", "NpcRamiro", "NpcMartin", "NpcIlmaro", "NpcHassan", "NpcGalen", "NpcBartolo", "NpcTordo" }, Kids = { "NpcNico", "NpcPip" };
        public static (string f, string m) NamesOf(string realm) => Names[realm];
        static int Hash(int a, int b) => ((a * 73856093) ^ (b * 19349663)) & 0x7fffffff;

        /// <summary>Who holds this post. The same person every day: the look, the name and what they say come from the plan.</summary>
        public Person Of(RealmCity.Post p)
        {
            var d = city.def; if (Court.CourtWho(d, p.kind) is Realms.Who c) return new Person { name = c.title + " " + c.name, role = c.title, lookName = c.look, folk = Court.Dress(d, p.kind), tint = Court.Dress(d, p.kind) != null ? Color.white : c.tint, lines = c.says, court = c };
            int h = Hash(p.i + 11, d.Index + 5); bool f = h % 2 == 0; var set = Names[d.id]; var list = (f ? set.f : set.m).Split(' '); string n = list[(h / 7) % list.Length]; var q = new Person { lookName = f ? Women[(h / 3) % Women.Length] : Men[(h / 3) % Men.Length] };
            Color robe = Color.Lerp(Color.white, d.color, 0.3f), poor = Color.Lerp(Color.white, new Color(0.8f, 0.72f, 0.6f), 0.5f); string G(string m, string w) => f ? w : m;
            void Set(string role, params string[] says) { q.role = role; q.name = n; q.lines = says; }
            switch (p.kind)
            {
                case "guardia": case "guardia_real": case "patrulla": q.lookName = p.kind == "guardia_real" ? "HeroCrusader" : h % 3 == 0 ? "HeroSwordswoman" : "HeroCrusader"; Set(p.kind == "guardia_real" ? "Guardia real" : "Guardia", "Todo en orden. Por eso sospecho.", $"Sirvo a {Realms.RulerName(d)}. Y a mis pies, que ya no me sirven a mí.", "Si ves algo raro, avisa. Si eres tú, avisa también.", "El turno acaba con la campana. Mira tú si la oyes."); break;
                case "soldado": q.lookName = h % 4 == 0 ? "HeroSwordswoman" : h % 4 == 1 ? "HeroAxeKnight" : "HeroCrusader"; Set("Soldado", "El muñeco va ganando.", "Mil golpes al día. Voy por el cuarenta.", "El general nos mira. No te gires."); break;
                case "instructor": q.lookName = "HeroAxeKnight"; Set("Instrucción", "¡El escudo no pesa! ¡Pesas tú!", "Otra vez. Ahora sin cerrar los ojos.", "Un buen soldado vuelve a casa. Repetidlo."); break;
                case "noble": case "noble_corte": q.tint = Color.Lerp(Color.white, d.metal, 0.35f); Set(G("Noble", "Noble"), "He oído algo delicioso sobre los " + d.houses[h % 3] + ". No puedo contarlo. Pregúntame otra vez.", "En la corte nadie susurra por casualidad.", "Mi familia lleva aquí nueve generaciones y ocho deudas.", $"¿Tu casa? ¿Ninguna? Qué cómodo."); break;
                case "embajador": { var o = Realms.All[(d.Index + 1 + GameManager.State.day) % 6]; if (o == d) o = Realms.All[(d.Index + 1) % 6]; q.tint = Color.Lerp(Color.white, o.color, 0.4f); Set("Embajada de " + o.name, $"Traigo saludos de {o.name}. Y una lista de quejas, para luego.", $"{d.name} y {o.name}: {Realms.TieWord(Realms.Tie(d, o))}. Eso dicen los papeles.", "La cena estuvo bien. El brindis, no tanto."); break; }
                case "consejero": Set("Consejo real", "Aconsejar es decir lo evidente con cara de cansancio.", "Hoy el consejo discutió si discutir. Ganó el sí.", "La corona escucha a quien ya ha hecho algo por ella."); q.tint = robe; break;
                case "heraldo": q.tint = robe; Set("Heraldo", "Anuncio lo que pasa hoy. Lo de mañana aún no me pagan."); break;
                case "mensajero": Set("Mensajería real", "Tres cartas, dos ampollas.", "Si lees esto, es que me has parado. Tengo prisa.", "Las malas noticias pesan lo mismo, pero se corre menos."); break;
                case "criado": case "criado_casa": q.tint = poor; Set("Servicio", "Cuarenta habitaciones. Una escoba.", "El señor pidió silencio. Con una campanilla.", "Yo no he visto nada. ¿Qué tendría que haber visto?", "Si buscas la biblioteca, mira bien las estanterías. Digo, por el polvo."); break;
                case "cocinero": Set("Cocina real", "¡Fuera de mi cocina! ...Bueno, prueba esto.", "La sopa lleva seis horas. El rey, seis minutos.", "El secreto es la sal. El otro secreto no lo cuento."); break;
                case "sabio": case "maestro": q.tint = robe; Set(p.kind == "sabio" ? G("Sabio", "Sabia") : G("Maestro", "Maestra"), d.history[h % 3], "Leer despacio es leer dos veces.", "La respuesta está en el tercer estante. La pregunta, no lo sé."); break;
                case "alumno": Set("Estudiante", "El examen es mañana. O fue ayer.", "Se me da bien la historia. La inventada, sobre todo.", d.laws[h % 3] + " Entra en el examen."); break;
                case "sacerdote": q.tint = Color.Lerp(Color.white, d.metal, 0.25f); Set(G("Sacerdote", "Sacerdotisa"), d.customs[h % 3], "Paz a tus botas, que han andado mucho.", "Hoy hay sitio en el banco de atrás. Siempre hay sitio en el banco de atrás."); break;
                case "cartografo": Set("Cartografía", "Este borde del mapa lo dibujé de memoria. La memoria de otro.", "Aquí había un pueblo. Lo tapé con el tintero.", "Mira la mesa: está todo el reino. No soples."); break;
                case "peticionario": q.tint = poor; Set("Pide audiencia", "Vengo por una vaca. La vaca no lo sabe.", "Llevo tres días en esta cola. He hecho amigos.", "¿Tú también vienes a quejarte? Ponte detrás."); break;
                case "armero": Set("Armería real", "Todas tienen nombre. Esa se llama Perdón.", "No toques el filo. No es por ti, es por el filo."); break;
                case "carcelero": q.tint = poor; Set("Carcelero", "Aquí abajo se está fresco. Es lo único bueno.", "No les des conversación, que luego la quieren todos los días.", "Las llaves las llevo yo. ¿Las llevaba yo?"); break;
                case "preso": q.tint = new Color(0.82f, 0.78f, 0.74f); Set("Preso", "Yo no fui. Fue el otro. El otro dice lo mismo.", "Robé un pan. Era muy grande. Era una panadería.", "Detrás de la pared se oyen pasos. Aquí no hay nadie detrás de la pared.", "¿Qué día es? No me lo digas."); break;
                case "mercader": case "vendedor": Set(G("Mercader", "Mercader"), "Con licencia real. El sello es casi auténtico.", "Mira sin tocar. Toca pagando.", "Hoy barato. Mañana, quién sabe. Yo lo sé: caro.", d.folk[h % 4]); break;
                case "madre": Set(G("Padre", "Madre"), "Pasa, pasa. Límpiate los pies. Los dos.", "Si ves a mi hijo en la fuente, dile que ya lo he visto yo.", d.customs[h % 3]); break;
                case "artesano": Set(G("Artesano", "Artesana"), "Lo que hago con las manos lo deshacen mis hijos con los pies.", "Mi abuelo hizo esta mesa. Cojea desde entonces.", d.folk[(h + 1) % 4]); break;
                case "abuelo": q.tint = new Color(0.92f, 0.92f, 0.95f); Set(G("Abuelo", "Abuela"), d.history[(h + 1) % 3], "En mis tiempos las murallas eran más bajas y la gente saltaba menos.", "Siéntate. No tengo prisa desde hace veinte años."); break;
                case "nino": q.kid = true; q.lookName = Kids[h % 2]; Set("Niño", "¡A que no me pillas!", "De mayor quiero ser puente.", "He visto al dragón. Era un gato. Pero grande.", "Mi madre dice que no hable con aventureros. ¿Eres aventurero?"); break;
                case "musico": q.tint = robe; Set("Música", "Esta canción tiene treinta estrofas. Os canto las buenas: dos.", "Se aceptan monedas. Los tomates, maduros.", "La escribí para un rey. No me ha contestado."); break;
                case "viajero": case "viajero_dentro": Set("Viajero", "He venido de lejos a ver el castillo. ¿Es ese? Me lo imaginaba más alto.", "¿Cuál es la calle principal? Llevo una hora en la secundaria.", d.folk[(h + 2) % 4]); break;
                case "posadero": Set(G("Posadero", "Posadera"), "Hay cama, hay sopa y hay reglas. La sopa es lo mejor.", "La habitación del fondo es la tranquila. La otra es la barata."); break;
                case "tabernero": Set(G("Tabernero", "Tabernera"), "¿Lo de siempre? ¿Es la primera vez? Entonces lo de siempre.", "Aquí se paga antes. Lo aprendí después."); break;
                case "bebedor": Set("Parroquiano", "Brindo por el rey. Y por mi mujer. Y por esta silla.", "No estoy borracho. Es el suelo, que es de Noxheim.", "Me echaron de tres tabernas. Esta es más comprensiva."); break;
                case "soplon": q.tint = new Color(0.7f, 0.7f, 0.76f); Set("Alguien discreto", "Baja la voz. ¿Quieres oír algo? Tiene precio."); break;
                case "herrero": Set(G("Herrero", "Herrera"), "El yunque está libre. Mis oídos, ya no.", "El hierro habla. Dice «clang»."); break;
                case "boticario": Set(G("Boticario", "Boticaria"), "Esto cura casi todo. Lo otro cura el casi.", "Tres gotas. Cuatro, si ya da igual."); break;
                case "enfermo": q.tint = new Color(0.86f, 0.94f, 0.84f); Set("Convaleciente", "Dicen que estoy mejor. Se lo dicen entre ellos.", "Fue una seta. Era preciosa."); break;
                case "gremio": Set("Gremio de mercaderes", "Doce pesos, once medidas y una sola verdad: el margen.", "El arancel sube cuando dos reinos se miran mal."); break;
                case "mozo": q.tint = poor; Set("Mozo de cuadra", "Este se llama Trueno. Le dan miedo los truenos.", "No te pongas detrás. Te lo digo por experiencia."); break;
                case "jardinero": Set("Jardinería real", "Las rosas del consorte. Si se seca una, me seco yo.", "No pises ahí. Ni ahí. Vuela."); break;
                case "campesino": q.tint = poor; Set(G("Campesino", "Campesina"), "Traigo nabos. Me llevo multas.", "El año viene bueno. No lo digas alto."); break;
                case "marinero": Set("Marinería", "El río no es el mar, pero moja igual.", "Zarpamos con la marea. Aquí no hay marea. Por eso seguimos."); break;
                case "cabeza": { int k = Array.IndexOf(d.houses.Select(x => x.ToUpperInvariant()).ToArray(), p.extra); q.tint = Color.Lerp(Color.white, d.metal, 0.45f); string casa = k >= 0 ? d.houses[k] : p.extra.Length > 0 ? p.extra[0] + p.extra.Substring(1).ToLowerInvariant() : "sin nombre"; Set("Cabeza de la casa " + casa, "Esta casa recuerda a quien la ayuda. Y a quien no.", "Los cuadros son de mis antepasados. Ese es un caballo. También cuenta.", "Aquí se habla de negocios después del postre."); break; }
                case "curandera": Set(G("Curandero", "Curandera"), "Respira. Otra vez. Bien, eso ya lo sabías hacer.", "La mitad de curar es escuchar. La otra mitad sabe fatal."); break;
                case "monedero": Set("Tesorería", "Contar es fácil. Lo difícil es que no te miren."); break;
                default: Set(G("Vecino", "Vecina"), d.folk[h % 4], d.folk[(h + 1) % 4], d.customs[(h + 2) % 3], $"Mira, el castillo. Mi cuñado puso una piedra. Cuando pasa, la saluda."); break;
            }
            // the clothes of their land (2026-12-28), by what they are; soldiers keep their uniform
            if (!q.lookName.StartsWith("Hero")) q.folk = d.id + "_" + (q.kid ? new[] { "k", "k2", "k3" }[h / 7 % 3] : p.kind == "abuelo" ? "a" : p.kind is "noble" or "noble_corte" or "cabeza" or "consejero" or "embajador" ? G("m3", "f3") : (f ? "f" : "m") + (1 + h / 5 % 2)); if (q.folk != null && !(p.kind is "enfermo" or "preso" or "soplon" or "embajador")) q.tint = Color.white;
            if (p.kind == "embajador") { var o = Realms.All[(d.Index + 1 + GameManager.State.day) % 6]; if (o == d) o = Realms.All[(d.Index + 1) % 6]; q.folk = o.id + G("_m3", "_f3"); q.tint = Color.white; }        // dressed as at home
            return q;
        }

        /// <summary>Where they are at this hour: their post, another room, or nowhere (asleep, at home).</summary>
        public Vector2? Place(RealmCity.Post p, int h)
        {
            Vector2? In(string a) => city.SpotIn(a, p.i + 3); bool day = h >= 7 && h < 19, late = h >= 23 || h < 6; bool hall = Court.ThroneOpen(city.def, h);
            switch (p.kind)
            {
                case "monarca": return hall ? p.at : h >= 13 && h < 16 ? In("comedor") : h >= 19 && h < 22 ? Court.Now == "banquete" ? In("comedor") : In("consejo") : In("rey");
                case "consorte": return hall ? p.at : h >= 13 && h < 16 ? In("comedor") : h >= 19 && h < 22 ? In("capilla") : In("reina");
                case "heredero": return hall && h < 13 ? p.at : h >= 13 && h < 16 ? In("comedor") : h >= 16 && h < 19 ? In("armeria") : h < 22 && h >= 19 ? In("biblioteca") : In("heredero1");
                case "princesa": return h >= 13 && h < 16 ? In("comedor") : late ? In("heredero2") : p.at;
                case "consejero": case "general": case "tesorero": case "diplomatico": return late ? (Vector2?)null : p.at;
                case "espia": return h >= 1 && h < 5 ? In("biblioteca") : p.at;
                case "noble_corte": case "chambelan": case "heraldo": return late ? null : p.at;
                case "peticionario": case "embajador": case "magistrado": case "noble": case "cartografo": case "armero": case "alumno": case "maestro": case "gremio": return day ? p.at : (Vector2?)null;
                case "nino": return h >= 8 && h < 20 && !Court.Siege ? p.at : (Vector2?)null;
                case "vecino": case "campesino": case "jardinero": case "vendedor": case "mercader": case "viajero": case "sabio": case "marinero": case "musico": return !Court.Siege && h >= 7 && h < (p.kind == "musico" ? 23 : p.kind == "vecino" ? 21 : 20) ? p.at : (Vector2?)null;
                case "soldado": case "instructor": return h >= 6 && h < 20 ? p.at : (Vector2?)null;
                case "bebedor": case "soplon": return h >= 12 || h < 2 ? p.at : (Vector2?)null;
                default: return p.at;
            }
        }

        void Update()
        {
            var hero = PlayerController.Current; if (hero == null || GameManager.State == null || RealmCity.I != city || !city.Close(hero.transform.position)) return;
            Vector2 me = hero.transform.position; string room = Interior.Current != null ? RoomOf(Interior.Current) : ""; int h = DayNight.Hour;
            if (Time.time >= _next)
            {
                _next = Time.time + 0.35f; bool jump = (me - _was).sqrMagnitude > 200f; _was = me; int fresh = jump ? 60 : 5;
                foreach (var p in city.posts)
                {
                    var at = Place(p, h); if (at == null || Gone(p)) { if (p.w && (jump || !Walker.OnScreen(p.w.transform.position))) { p.w.Return(); p.w = null; } continue; }
                    bool same = Room(at.Value) == room; float d = (at.Value - me).sqrMagnitude;
                    if (p.w) { if (!p.w.gameObject.activeSelf) { p.w = null; continue; } if (((Vector2)p.w.transform.position - me).sqrMagnitude > 27f * 27f || !same && (jump || !Walker.OnScreen(p.w.transform.position)) || (p.w.home - at.Value).sqrMagnitude > 4f && !Walker.OnScreen(p.w.transform.position)) { p.w.Return(); p.w = null; } continue; }
                    if (!same || d > 21f * 21f || fresh <= 0 || !jump && Walker.OnScreen(at.Value, 0.05f)) continue; fresh--; Wake(p, at.Value);
                }
            }
            int n = city.posts.Count; for (int k = 0; k < 24 && n > 0; k++) { var p = city.posts[_cursor++ % n]; if (p.w) Live(p); }
        }
        Vector2 _was = new Vector2(-9999, 0); public void Refill() { _was = new Vector2(-9999, 0); _next = 0; }        // everybody back to their place at once
        bool Gone(RealmCity.Post p) => CityLaw.Fallen(city.def.id, p.i) || p.kind == "patrulla" && Court.Now == "desfile" && p.i % 2 == 0;
        string RoomOf(Interior r) { foreach (var kv in city.rooms) if (kv.Value == r) return kv.Key; return "?"; }
        string Room(Vector2 p) { foreach (var kv in city.rooms) if (kv.Value.bounds.Contains(p)) return kv.Key; return ""; }

        void Wake(RealmCity.Post p, Vector2 at)
        {
            p.who ??= Of(p); if (p.kind is "monarca" or "heredero" or "princesa" or "embajador" or "guardia" or "guardia_real") p.who = Of(p); var q = p.who; q.look = q.kid ? Looks.Kid : Looks.Get(q.lookName);
            bool guard = p.kind.StartsWith("guardia") || p.kind == "patrulla"; string title = q.court != null ? q.name : q.name + ", " + q.role.ToLowerInvariant(), post = guard && p.room == "" ? "guardia" : "realeza"; var w = (q.folk != null ? Walker.RentFolk(q.folk.Split('_')[0], 0, at, title, post, q.folk.Split('_')[1]) : null) ?? Walker.Rent(q.look, at, title, post); if (w == null) return;
            p.w = w; p.to = null; p.again = Time.time + Random.Range(1f, 5f); w.lines = q.lines; w.Tint(q.tint); if (q.kid) { w.Size(0.94f); w.speed = 2.3f; } w.home = at; w.fighter = guard || p.kind is "soldado" or "capitan" or "instructor" or "general"; w.coward = !w.fighter; w.face = Vector2.down;
            if (p.kind == "guardia_real" && p.room == "castillo") w.face = at.x < city.Get("trono").rect.center.x ? Vector2.right : Vector2.left; if (p.kind is "alumno" or "bebedor" or "peticionario") w.face = Vector2.up;
            Crown(w, p.kind == "monarca" && w.Folk == null); w.talk = Court.TalkOf(city, p);
            if (guard || p.kind is "soldado" or "instructor" or "capitan" or "general") { w.Tint(Color.white); w.Uniform(city.def.id); if (guard) GuardSoul.Enlist(w, city.def.id, 5000 + p.i, q.name, q.role); }        // the colours of the flag, and a character of their own
        }
        static void Crown(Walker w, bool on = true)
        {
            var c = w.transform.Find("Corona"); if (c != null) { Destroy(c.gameObject); c.name = "x"; } if (!on) return; var s = RealmArt.One("corona"); if (s == null) return; var g = new GameObject("Corona"); g.transform.SetParent(w.transform, false); g.transform.localPosition = new Vector3(0, 1.42f, -0.01f); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = 1; g.AddComponent<RealmCrown>().w = w;
        }

        /// <summary>What each one does while you look.</summary>
        void Live(RealmCity.Post p)
        {
            var w = p.w; if (w.busy || Time.time < p.again) return; Vector2 at = w.home; float r = 0;
            switch (p.kind)
            {
                case "patrulla": if (w.Arrived || w.Stuck) { var c = p.extra.Split(','); if (c.Length < 2) return; Vector2 far = city.FromPlan(float.Parse(c[0]) + 0.5f, float.Parse(c[1]) + 0.5f); bool back = ((Vector2)w.transform.position - far).sqrMagnitude < 9f || w.Stuck; p.to = back ? p.at : far; w.Goal = p.to; p.again = Time.time + 2.5f; w.home = w.transform.position; } return;
                case "soldado": case "instructor": p.again = Time.time + Random.Range(1.1f, 2.2f); w.Swing(); if (Random.value < 0.3f) Sfx.PlayAt("swing_light", w.transform.position, 0.25f); if (p.kind == "instructor" && Random.value < 0.12f) w.Say(p.who.lines[Random.Range(0, 3)]); return;
                case "herrero": p.again = Time.time + 1.6f; Sfx.PlayAt("anvil", w.transform.position, 0.25f); Motes.Burst((Vector2)w.transform.position + new Vector2(-0.6f, 0.7f), new Color(1f, 0.7f, 0.3f), 4, 2f); return;
                case "musico": p.again = Time.time + 1.3f; Motes.One((Vector2)w.transform.position + new Vector2(Random.Range(-0.3f, 0.3f), 1.6f), new Vector2(Random.Range(-0.3f, 0.3f), 0.8f), Color.Lerp(city.def.metal, Color.white, 0.3f), 1.4f, 1.3f); if (Random.value < 0.12f) w.Say("♪ La la la ♪", 1.6f); return;
                case "mago": p.again = Time.time + 1.8f; Motes.Ring((Vector2)w.transform.position + Vector2.up * 0.8f, city.def.color, 6, 0.8f); return;
                case "vecino": case "viajero": r = 7f; break;
                case "noble": case "mensajero": case "campesino": r = 6f; break;
                case "nino": r = 5f; break;
                case "jardinero": case "mozo": case "criado": case "sabio": case "marinero": r = 3.5f; break;
                case "noble_corte": case "criado_casa": case "cocinero": case "madre": case "vecino_casa": case "sacerdote": case "carcelero": r = 2.4f; break;
            }
            p.again = Time.time + (p.kind == "nino" ? Random.Range(0.6f, 2f) : Random.Range(3f, 9f)); if (r <= 0 || !w.Arrived) return;
            for (int k = 0; k < 6; k++) { Vector2 q = at + Random.insideUnitCircle * r; if (!RealmCity.Roomy(q) || Room(q) != p.room && Room(q) != Room(at) || !Walker.ClearWay(w.transform.position, q)) continue; w.Goal = q; break; }
        }

        // ------------------------------------------------------------ crowds for the great days
        public static IReadOnlyList<Walker> Crowd => _crowd;
        public static Walker Extra(string look, Vector2 at, string who, string role, Color tint, params string[] lines)
        {
            var w = (string.IsNullOrEmpty(look) && I != null ? Walker.RentFolk(I.city.def.id, Hash((int)(at.x * 7), (int)(at.y * 5)), at, who, role) : null) ?? Walker.Rent(string.IsNullOrEmpty(look) ? Looks.Any(false) : Looks.Get(look), at, who, role); if (w == null) return null; Crown(w, false); w.lines = lines; w.Tint(tint); w.home = at; _crowd.Add(w); return w;
        }
        public static void EmptyCrowd() { foreach (var w in _crowd) if (w) w.Return(); _crowd.Clear(); }
        public RealmCity.Post Post(string kind) => city.posts.Find(p => p.kind == kind);
    }

    public class RealmCrown : MonoBehaviour { public Walker w; void OnDisable() { Destroy(gameObject); } }
}
