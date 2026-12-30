using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The life of a court: hours of audience, errands, titles, houses, secrets, and what the hero can do with each thing of the city.
    /// The events of the day are in Court.Events.cs. Everything that lasts is in RealmState.</summary>
    public partial class Court : MonoBehaviour
    {
        public RealmCity city; public static Court I { get; private set; }
        static PlayerState S => GameManager.State; Realms.Def D => city.def; RealmState R => Realms.Of(city.def.id);
        void Awake() => I = this;

        // ------------------------------------------------------------ hours
        public static bool ThroneOpen(Realms.Def d, int h) => (h >= 9 && h < 13 || h >= 16 && h < 19) && !Siege;
        public static Realms.Who CourtWho(Realms.Def d, string kind) => kind switch
        {
            "monarca" => new Realms.Who { title = Realms.RulerName(d).Split(' ')[0], name = Realms.Ruler(d).name, about = Realms.Ruler(d).about, look = Realms.Ruler(d).look, tint = Realms.Ruler(d).tint, says = Realms.Ruler(d).says },
            "consorte" => d.consort, "heredero" => Realms.Heir(d, 1), "princesa" => Realms.Heir(d, 2), "general" => d.general, "tesorero" => d.treasurer, "diplomatico" => d.envoy, "espia" => d.spy,
            "chambelan" => d.chamberlain, "mago" => d.mage, "capitan" => d.captain, "sumo" => d.priest, _ => null
        };
        /// <summary>Their own figure (Tools/CharAnim/corte.py): crown, ermine, robes of office. The general and the captain wear the uniform.</summary>
        public static string Dress(Realms.Def d, string kind)
        {
            int g = Realms.Of(d.id).reign; string s = kind switch
            {
                "monarca" => g == 1 ? "h1r" : g == 2 ? "h2r" : "rey", "consorte" => "con", "heredero" => g == 1 ? "reyd" : "h1", "princesa" => g == 2 ? "reyd" : "h2", "tesorero" => "tes", "diplomatico" => "emb", "espia" => "esp",
                "chambelan" => "cha", "mago" => "mag", "sumo" => "sac", _ => null
            };
            return s == null ? null : d.id + "_" + s;
        }
        public static string Greeting(Realms.Def d) { var r = Realms.Of(d.id); return r.rank > 0 ? Realms.Title(d, r.rank).ToUpperInvariant() : ""; }
        public static string SignLine(RealmCity c)
        {
            var me = (Vector2)PlayerController.Current.transform.position; string Dir(Vector2 to) { Vector2 v = to - me; return Mathf.Abs(v.x) > Mathf.Abs(v.y) ? v.x > 0 ? "al este" : "al oeste" : v.y > 0 ? "al norte" : "al sur"; }
            return $"El castillo, {Dir(c.CastleDoor)}. La plaza, {Dir(c.Plaza)}. La salida, {Dir(c.ExitAt)}.";
        }

        // ------------------------------------------------------------ talking
        static void Ask(Walker w, string text, params (string say, Action act)[] o)
        {
            string n = w ? w.who : "", job = ""; int c = n.IndexOf(','); if (c > 0) { job = n.Substring(c + 2); job = char.ToUpperInvariant(job[0]) + job.Substring(1); n = n.Substring(0, c); } var face = w && w.Portrait ? new[] { w.Portrait } : null;
            if (w && w.Realm != null) WorldUI.TalkPaint = RealmUniform.Portrait(w.LookName, w.Realm);
            if (o.Length == 0) o = new (string, Action)[] { ("Seguir mi camino", WorldUI.CloseAll) }; WorldUI.Talk(face, n, job, text, o.Select(x => x.say).ToArray(), o.Select(x => x.act).ToArray());
        }
        static void Note(string title, string text, params (string say, Action act)[] o) { if (o.Length == 0) o = new (string, Action)[] { ("Cerrar", WorldUI.CloseAll) }; WorldUI.Choice(title, text, o.Select(x => x.say).ToArray(), o.Select(x => x.act).ToArray()); }
        static string One(string[] l) => l[Random.Range(0, l.Length)];
        static readonly (string, Action) Bye = ("Hasta otra", WorldUI.CloseAll);

        public static Action<Walker> TalkOf(RealmCity c, RealmCity.Post p)
        {
            var ct = I; if (ct == null) return null;
            switch (p.kind)
            {
                case "monarca": return ct.Monarch;
                case "consorte": case "heredero": case "princesa": return w => ct.Royal(w, p);
                case "chambelan": return ct.Chamberlain; case "heraldo": return w => Ask(w, ct.Programme());
                case "general": case "capitan": return ct.Captain; case "tesorero": return ct.Treasurer; case "diplomatico": return ct.Envoy; case "espia": return ct.Spy;
                case "mago": return ct.Mage; case "cabeza": return w => ct.House(w, p.extra); case "soplon": return ct.Whisper; case "embajador": return ct.Ambassador;
                case "vendedor": case "mercader": return w => Ask(w, One(w.lines), ("Enséñame el género", () => WorldUI.OpenShop(p.i % 3 == 0 ? "exotic" : "general", "")), Bye);
                case "boticario": return w => Ask(w, One(w.lines), ("Necesito remedios", () => WorldUI.OpenShop("healer", "")), Bye);
                case "herrero": return w => Ask(w, One(w.lines), ("Comprar", () => WorldUI.OpenTrade(WorldUI.TradeMode.Buy, "")), ("Mejorar mi equipo", () => WorldUI.OpenTrade(WorldUI.TradeMode.Upgrade, "")), ("Reparar", () => WorldUI.OpenTrade(WorldUI.TradeMode.Repair, "")), Bye);
                case "curandera": return w => ct.Heal(w); case "sumo": return w => Ask(w, One(w.lines), ("¿Qué costumbres tenéis aquí?", () => Ask(w, One(ct.D.customs), Bye)), Bye);
                case "posadero": return w => Ask(w, One(w.lines), ("Una habitación (30 monedas)", () => ct.Rent(ct.city.uses.Find(u => u.kind == "alquiler" && u.room == p.room))), ("¿Qué se cuenta?", () => Ask(w, Rumors.Hear(WorldSim.Get(ct.D.town)), Bye)), Bye);
                case "tabernero": return w => Ask(w, One(w.lines), ("Una sopa (12 monedas)", () => ct.Soup(w)), ("¿Qué se cuenta?", () => Ask(w, ct.Gossip(), Bye)), Bye);
                case "instructor": return ct.Train;
                default: return null;
            }
        }

        // ------------------------------------------------------------ the monarch
        void Monarch(Walker w)
        {
            var d = D; var r = R; string flag = "reino_audiencia_" + d.id; if (S.Set(flag)) { Realms.Please(d, 4, false); Quests.Refresh(); UIRoot.TitleCard(Realms.RulerName(d).ToUpperInvariant(), "TU PRIMERA AUDIENCIA EN " + d.name.ToUpperInvariant()); }
            if (r.pass) { Mercy(w); return; }
            if (!ThroneOpen(d, DayNight.Hour) && Now != "banquete") { Ask(w, "Ahora no soy la corona, solo alguien con sueño. Ven a la sala del trono: de nueve a una, o de cuatro a siete.", Bye); return; }
            var o = new List<(string, Action)>(); var letter = Carrying(d);
            if (letter != null) o.Add(("Traigo una carta de " + letter.name, () => Letter(w, letter)));
            if (r.crownDay > 0) o.Add(("Hablar de la sucesión", () => Succession(w)));
            if (Realms.Earned(r) > r.rank) o.Add(("Recibir los honores", () => Honours(w)));
            if (S.Has("reino_prueba_" + d.id) && !S.Has("reino_trama_fin_" + d.id)) o.Add(("Majestad, hay una conspiración", () => Denounce(w)));
            if (r.errand == "") o.Add(("¿En qué puedo servir?", () => Offer(w))); else if (ErrandDone(d)) o.Add(("El encargo está cumplido", () => Pay(w))); else o.Add(("Sobre el encargo...", () => Ask(w, ErrandText(d) + " Tómate el tiempo que necesites. Menos del que quieras.", ("No puedo hacerlo", () => { r.errand = ""; Realms.Please(d, -2); Quests.Refresh(); WorldUI.CloseAll(); }), ("Sigo en ello", WorldUI.CloseAll))));
            if (o.Count < 5) o.Add(("Hablar del reino", () => Realm(w))); if (o.Count < 6 && r.giftDay != S.day) o.Add(("Rendir homenaje (100 monedas)", () => Tribute(w))); o.Add(("Con vuestro permiso", WorldUI.CloseAll));
            Ask(w, r.favor < -8 ? "Te escucho. No confundas eso con confianza." : r.unrest > 70 ? "Se oyen gritos en la calle. Dime que traes algo mejor." : r.rank >= 3 ? $"{S.DisplayName}. Esta sala también es tuya. Habla." : One(Realms.Ruler(d).says), o.ToArray());
        }
        /// <summary>Whoever was thrown out of the city, once the fine is paid, answers for it here (CityLaw).</summary>
        void Mercy(Walker w)
        {
            var d = D; var r = R; string what = r.killed > 0 ? $"{(r.killed == 1 ? "Un guardia mío no volvió" : r.killed + " guardias míos no volvieron")} a casa por tu culpa. La multa paga el entierro, no el olvido." : r.banned ? "Levantaste la mano contra mi guardia. La multa está pagada; falta lo difícil." : "He leído las cartas que llegaron sobre ti. Ninguna era amable.";
            Ask(w, what + " ¿Qué tienes que decir?", ("Me equivoqué. No volverá a pasar", () => { CityLaw.Pardon(d); Ask(w, "Te tomo la palabra. La próxima vez no habrá próxima vez. Puedes moverte por la ciudad.", Bye); }), ("Hice lo que tenía que hacer", () => Ask(w, "Entonces hemos acabado. Vuelve cuando tengas otra respuesta.", Bye)));
        }
        void Tribute(Walker w) { if (S.coins < 100) { Ask(w, "Guarda eso. Te hará falta más que a mí.", Bye); return; } S.coins -= 100; R.giftDay = S.day; R.treasury = Mathf.Min(100, R.treasury + 3); Sfx.Play("coin"); Realms.Please(D, 3); Ask(w, "La corona lo agradece. El tesorero, el doble.", Bye); }

        void Honours(Walker w)
        {
            var d = D; var r = R; r.rank++; string t = Realms.Title(d, r.rank), gift; var it = (ItemDef)null;
            switch (r.rank)
            {
                case 1: S.coins += 150; gift = "150 monedas. Las puertas del castillo se abren para ti."; break;
                case 2: it = ItemDB.RollFor(S, Rarity.Rare, Rarity.Rare); gift = "Un arma o prenda de la armería. Puedes entrar en el consejo y en la sala de armas."; break;
                case 3: S.altarPoints++; gift = "Un punto de habilidad. Los aposentos reales te reciben."; break;
                case 4: S.altarHearts++; S.RecalcHP(false); gift = "Un corazón más, tierras a tu nombre y una renta diaria en la tesorería."; break;
                default: S.altarPoints += 2; it = ItemDB.RollFor(S, Rarity.Epic, Rarity.Legendary); gift = "Dos puntos de habilidad y una pieza que solo guardaba la corona."; break;
            }
            if (it != null) Pickup.DropItem(it, (Vector2)PlayerController.Current.transform.position + Vector2.down * 0.5f); S.Set("reino_titulo_" + r.rank); WorldUI.CloseAll(); StartCoroutine(Kneel(w, t, gift));
        }
        System.Collections.IEnumerator Kneel(Walker w, string title, string gift)
        {
            Sfx.Jingle("victory"); var p = PlayerController.Current; for (int i = 0; i < 4; i++) { Motes.Ring((Vector2)p.transform.position + Vector2.up * 0.4f, D.metal, 26, 3f + i); yield return new WaitForSeconds(0.25f); } UIRoot.TitleCard(title.ToUpperInvariant(), "TÍTULO CONCEDIDO POR " + Realms.RulerName(D).ToUpperInvariant());
            foreach (var x in city.posts) if (x.w && x.kind == "guardia_real" && x.w.Near(12f)) { x.w.Swing(); if (Random.value < 0.4f) x.w.Say("¡Honor!", 1.6f); }
            yield return new WaitForSeconds(2.6f); UIRoot.Toast(gift.ToUpperInvariant(), 5f); WorldSim.Tell(D.town, "corona", $"{S.DisplayName} recibe en {D.name} el título de «{title}»."); Quests.Refresh(); GameManager.AutoSave();
        }

        void Realm(Walker w)
        {
            var d = D; Ask(w, $"Se dice que gobernar {d.name} es fácil. Lo dice quien no lo ha hecho.",
                ("¿Cómo está el reino?", () => { var r = R; Ask(w, $"{(r.treasury > 65 ? "Las arcas están llenas" : r.treasury > 35 ? "Las arcas aguantan" : "Las arcas hacen eco")}, {(r.army > 65 ? "el ejército está fuerte" : r.army > 35 ? "el ejército cumple" : "faltan espadas")} y {(r.unrest > 65 ? "la calle hierve" : r.unrest > 35 ? "la calle murmura" : "la calle duerme tranquila")}.", ("Entiendo", () => Realm(w))); }),
                ("Contadme su historia", () => Ask(w, One(d.history), ("Contadme más", () => Realm(w)), Bye)), ("¿Qué leyes debo respetar?", () => Ask(w, string.Join(" ", d.laws), ("Lo recordaré", () => Realm(w)))),
                ("¿Y los otros reinos?", () => Ask(w, Neighbours(), ("Pedid la paz con quien peor os llevéis", () => Plead(w, true)), ("Mano dura con ellos", () => Plead(w, false)), ("Volver", () => Realm(w)))), Bye);
        }
        string Neighbours() => string.Join(" ", Realms.All.Where(x => x != D).Select(x => $"{x.name}: {Realms.TieWord(Realms.Tie(D, x))}."));
        void Plead(Walker w, bool peace)
        {
            if (R.rank < 2) { Ask(w, $"Ese consejo lo escucho de quien tiene al menos el título de «{Realms.Title(D, 2)}».", Bye); return; } if (R.courtDay == S.day) { Ask(w, "Ya me has aconsejado hoy. Una corona digiere despacio.", Bye); return; }
            R.courtDay = S.day; var o = Realms.All.Where(x => x != D).OrderBy(x => Realms.Tie(D, x)).First(); Realms.Tie(D, o, peace ? 14 : -14); if (!peace) R.army = Mathf.Min(100, R.army + 6); WorldSim.Tell(D.town, "corona", peace ? $"{D.name} y {o.name} vuelven a escribirse." : $"{D.name} refuerza su frontera con {o.name}.");
            Ask(w, peace ? $"Enviaré a alguien a {o.name}. Con buenas palabras y mejor vino." : $"Que {o.name} vea nuestras lanzas. De lejos, si puede ser.", Bye);
        }

        // ------------------------------------------------------------ royal errands
        static readonly (string id, int n)[] Wanted = { ("hierro", 6), ("tela", 6), ("hierba", 10), ("madera", 10), ("cuero", 6), ("piedra", 12), ("venda", 5), ("lena", 12) };
        static string FoeName(string t) { var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(t) : null; var e = pf ? pf.GetComponent<EnemyController>() : null; return e != null && !string.IsNullOrEmpty(e.displayName) ? e.displayName : t; }
        void Offer(Walker w)
        {
            var d = D; var r = R; int k = r.errands; string kind = k % 4 == 2 ? "carta" : k % 4 == 1 ? "entrega" : k % 4 == 3 && !S.Has("reino_prueba_" + d.id) && !S.Has("reino_trama_fin_" + d.id) ? "secreto" : "caza"; string what = "", dest = ""; int need = 1, from = 0; string ask;
            if (kind == "caza") { what = d.foes[(k / 2) % d.foes.Length]; need = 6 + r.rank * 2; from = PlayerState.CountIn(S.huntKills, what); ask = $"Los caminos ya no son nuestros. Hay demasiados enemigos: {FoeName(what)}. Que haya {need} menos."; }
            else if (kind == "entrega") { var g = Wanted[(k + d.Index * 3) % Wanted.Length]; what = g.id; need = g.n + r.rank * 2; ask = $"Los almacenes están vacíos. Trae {need} de {CraftDB.Get(what).name.ToLowerInvariant()} y nadie preguntará de dónde salieron."; }
            else if (kind == "carta") { var o = Realms.All[(d.Index + 1 + k / 4) % 6]; if (o == d) o = Realms.All[(d.Index + 1) % 6]; dest = o.id; ask = $"Esta carta va a {o.name}, a manos de {Realms.RulerName(o)}. Ni a su chambelán ni a su perro. El lacre debe llegar entero."; }
            else ask = "Alguien de esta corte me vende. En la biblioteca hay un libro sin polvo. Busca detrás, y no me digas que te lo dije yo.";
            Ask(w, ask, ("Contad conmigo", () => { r.errand = kind; r.what = what; r.dest = dest; r.need = need; r.from = from; r.errandDay = S.day; Sfx.Play("confirm"); WorldUI.CloseAll(); UIRoot.Toast("ENCARGO REAL: " + ErrandText(d).ToUpperInvariant(), 4f); Quests.Refresh(); }), ("Hoy no puedo", WorldUI.CloseAll));
        }
        public static string ErrandText(Realms.Def d)
        {
            var r = Realms.Of(d.id); switch (r.errand)
            {
                case "caza": return $"Vence enemigos ({FoeName(r.what)}): {Mathf.Min(r.need, PlayerState.CountIn(S.huntKills, r.what) - r.from)} de {r.need}.";
                case "entrega": return $"Reúne {CraftDB.Get(r.what).name.ToLowerInvariant()}: {Mathf.Min(r.need, S.InBag(r.what))} de {r.need}.";
                case "carta": { var o = Realms.Get(r.dest); return S.Has("reino_carta_" + d.id) ? $"La carta llegó a {o.name}. Vuelve a contarlo." : $"Lleva la carta a {Realms.RulerName(o)}, en {o.name}."; }
                case "secreto": return S.Has("reino_prueba_" + d.id) ? "Tienes las pruebas. Llévalas al trono." : "Registra la biblioteca del castillo: hay un libro sin polvo.";
                default: return "";
            }
        }
        public static bool ErrandDone(Realms.Def d)
        {
            var r = Realms.Of(d.id); return r.errand switch { "caza" => PlayerState.CountIn(S.huntKills, r.what) - r.from >= r.need, "entrega" => S.InBag(r.what) >= r.need, "carta" => S.Has("reino_carta_" + d.id), "secreto" => S.Has("reino_prueba_" + d.id) || S.Has("reino_trama_fin_" + d.id), _ => false };
        }
        void Pay(Walker w)
        {
            var d = D; var r = R; if (r.errand == "entrega" && !S.Consume(r.what, r.need, false)) return; S.flags.Remove("reino_carta_" + d.id); int coins = 120 + S.level * 12 + r.rank * 60, xp = 80 + S.level * 14; if (r.errand == "caza") r.unrest = Mathf.Max(0, r.unrest - 6); if (r.errand == "entrega") r.treasury = Mathf.Min(100, r.treasury + 6);
            r.errand = ""; r.errands++; S.coins += coins; Progression.AddXP(xp); Realms.Please(d, 9); Sfx.Play("coin"); Quests.Refresh(); GameManager.AutoSave(false, true); WorldSim.Tell(d.town, "corona", $"{S.DisplayName} cumple un encargo de la corona de {d.name}.");
            Ask(w, $"Bien hecho. {coins} monedas, y algo que vale más: ya sé cómo te llamas.", ("¿Hay algo más?", () => Monarch(w)), ("Con vuestro permiso", WorldUI.CloseAll));
        }
        /// <summary>The kingdom whose letter the hero carries for this one.</summary>
        static Realms.Def Carrying(Realms.Def to) { foreach (var d in Realms.All) { var r = Realms.Of(d.id); if (r.errand == "carta" && r.dest == to.id && !S.Has("reino_carta_" + d.id)) return d; } return null; }
        void Letter(Walker w, Realms.Def from)
        {
            void Done(float tie, float mine, string say) { S.Set("reino_carta_" + from.id); Realms.Tie(from, D, tie); Realms.Please(D, mine); Quests.Refresh(); Ask(w, say, Bye); }
            Ask(w, $"El lacre de {from.name}, entero. Eso ya dice algo de ti. ¿Qué crees que quieren?", ("Paz, y lo dicen en serio", () => Done(16, 4, "Entonces contestaré en serio. Hacía tiempo que no lo hacía.")), ("No lo sé: no la he leído", () => Done(9, 6, "La respuesta correcta era esa. Casi nadie la acierta.")), ("Ganar tiempo", () => Done(-8, 3, "Eso pensaba yo. Gracias por no adornarlo.")));
        }

        // ------------------------------------------------------------ family and council
        void Royal(Walker w, RealmCity.Post p)
        {
            var who = CourtWho(D, p.kind); string key = $"reino_{p.kind}_{D.id}_{S.day}"; Ask(w, One(who.says),
                ("¿Qué tal en palacio?", () => { bool first = S.Set(key); if (first) { S.flags.RemoveAll(f => f.StartsWith($"reino_{p.kind}_{D.id}_") && f != key); Realms.Please(D, 1.5f); } Ask(w, first ? $"{Gossip()} Gracias por preguntar. Aquí casi nadie lo hace." : "Igual que hace un rato, pero más tarde.", Bye); }),
                ("Háblame de ti", () => Ask(w, who.about, Bye)), Bye);
        }
        void Chamberlain(Walker w)
        {
            int h = DayNight.Hour; bool open = ThroneOpen(D, h); int next = h < 9 ? 9 : h < 16 ? 16 : 9; string ruler = Realms.RulerName(D);
            Ask(w, open ? $"{ruler} recibe ahora. Avanza por la alfombra y no silbes." : $"{ruler} no recibe a esta hora. De nueve a una y de cuatro a siete.", open ? ("Pedir audiencia", (Action)(() => { WorldUI.CloseAll(); Announce(); })) : ($"Esperar hasta las {next}", () => { WorldUI.CloseAll(); StartCoroutine(Wait(next)); }),
                ("¿Qué hay hoy en palacio?", () => Ask(w, Programme(), Bye)), ("¿Qué pasa con mi título?", () => Ask(w, $"Tu título: «{Realms.Title(D, R.rank)}». {(R.rank >= 5 ? "No hay otro por encima, salvo el trono." : Realms.Earned(R) > R.rank ? "La corona quiere honrarte. Habla en el trono." : $"Para «{Realms.Title(D, R.rank + 1)}» te falta {Mathf.CeilToInt(Realms.Steps[R.rank + 1] - R.favor)} de favor. Encargos, consejos, torneos: todo cuenta.")}", Bye)), Bye);
        }
        System.Collections.IEnumerator Wait(int hour) { yield return UIRoot.Fade(1f, 0.5f); DayNight.SkipTo(hour); yield return new WaitForSecondsRealtime(0.4f); yield return UIRoot.Fade(0f, 0.5f); UIRoot.Toast("LA SALA DEL TRONO ABRE SUS PUERTAS", 2.4f); }
        void Announce() { Sfx.Jingle("discover"); UIRoot.TitleCard(S.DisplayName.ToUpperInvariant(), R.rank > 0 ? Realms.Title(D, R.rank).ToUpperInvariant() : "PIDE AUDIENCIA"); foreach (var x in city.posts) if (x.w && x.kind == "guardia_real" && x.w.Near(14f)) x.w.Swing(); }

        void Captain(Walker w)
        {
            var r = R; string grade = r.guard >= 12 ? "Capitanía de honor" : r.guard >= 6 ? "Sargento" : r.guard >= 2 ? "Guardia" : "Recluta";
            if (_round != null) { Ask(w, $"Te quedan {_round.Count} puestos. Las piernas primero, las preguntas después.", Bye); return; }
            Ask(w, One(w.lines), r.guard == 0 ? ("Quiero alistarme", (Action)(() => { r.guard = 1; Realms.Please(D, 3); Sfx.Play("confirm"); Ask(w, "Dentro. La paga es poca, la sopa es mucha. Cada día hay una ronda: cuatro puestos y vuelta.", ("Hacer la ronda de hoy", () => { WorldUI.CloseAll(); StartRound(); }), Bye); })) : r.guardDay == S.day ? ("¿Hay más trabajo?", () => Ask(w, "La ronda de hoy ya está hecha. Descansa, que mañana la calle sigue ahí.", Bye)) : ("Hacer la ronda de hoy", () => { WorldUI.CloseAll(); StartRound(); }),
                ("¿Qué grado tengo?", () => Ask(w, r.guard == 0 ? "Ninguno. Eres alguien con espada, que no es lo mismo." : $"{grade}. {r.guard - 1} rondas cumplidas.", Bye)), ("¿Cómo está el ejército?", () => Ask(w, r.army > 60 ? "Fuerte. Que vengan." : r.army > 30 ? "Justo. Que no vengan todos a la vez." : "Me faltan espadas y me sobran cartas pidiéndolas.", Bye)), Bye);
        }
        void Treasurer(Walker w)
        {
            var r = R; Ask(w, One(w.lines), r.rank >= 4 ? r.stipendDay == S.day ? ("Mi renta", (Action)(() => Ask(w, "Ya cobraste hoy. Lo tengo apuntado. Lo tengo todo apuntado.", Bye))) : ("Cobrar mi renta", () => { int n = Mathf.RoundToInt(60 * r.rank * (0.5f + r.treasury / 100f)); r.stipendDay = S.day; S.coins += n; r.treasury = Mathf.Max(0, r.treasury - 1); Sfx.Play("coin"); Ask(w, $"{n} monedas. Firma aquí. Y aquí. Y aquí.", Bye); }) : ("¿Aceptáis donativos? (250)", () => { if (S.coins < 250) { Ask(w, "Vuelve con bolsa. Y con algo dentro.", Bye); return; } S.coins -= 250; r.treasury = Mathf.Min(100, r.treasury + 9); Realms.Please(D, 5); Ask(w, "Queda anotado. En tinta de la buena.", Bye); }), ("¿Cómo van las cuentas?", () => Ask(w, $"El tesoro está al {r.treasury} de cien. {(r.treasury < 35 ? "No lo digas en la calle." : "Podría ser peor. Lo ha sido.")}", Bye)), Bye);
        }
        void Envoy(Walker w) => Ask(w, One(w.lines), ("¿Con quién nos llevamos bien?", () => Ask(w, Neighbours(), Bye)), ("¿Puedo ayudar?", () => Ask(w, "Las cartas importantes salen del trono. Pide encargos: una de cada cuatro veces será viajar.", Bye)), Bye);
        void Spy(Walker w)
        {
            string d = D.id; if (S.Has("reino_prueba_" + d) && !S.Has("reino_trama_fin_" + d)) { Ask(w, "Llevas papeles que queman. Yo no diría nada en voz alta. Bueno, una cosa: el trono, o el fuego.", ("Quemar los papeles", () => Burn(w)), ("Los llevaré al trono", WorldUI.CloseAll)); return; }
            Ask(w, One(w.lines), ("¿Qué se oye?", () => { if (R.rank < 2) Ask(w, "Nada. Eso es lo que se oye cuando no te conocen.", Bye); else { S.Set("reino_pista_" + d); Ask(w, S.Has("reino_trama_fin_" + d) ? "Silencio. Del bueno, esta vez." : $"La casa {D.houses[Traitor]} compra lacre negro y vende sonrisas. En la biblioteca hay un libro sin polvo.", Bye); } }), Bye);
        }
        void Mage(Walker w) => Ask(w, One(w.lines), ("Un hechizo de amparo (60 monedas)", () => { if (S.coins < 60) { Ask(w, "La magia es gratis. El incienso, no.", Bye); return; } S.coins -= 60; S.hp = S.maxHP; S.Mana = S.MaxMana; var p = PlayerController.Current; p.health.Init(S.maxHP, S.hp); Motes.Ring((Vector2)p.transform.position + Vector2.up * 0.5f, D.color, 40, 5f); Sfx.Play("heal"); Ask(w, "Listo. Si brillas de noche, se pasa.", Bye); }), ("Vender y comprar rarezas", () => WorldUI.OpenShop("exotic", "")), Bye);

        // ------------------------------------------------------------ noble houses and secrets
        int Traitor => (D.Index * 2 + 1) % 3;
        int HouseOf(string extra) => Array.FindIndex(D.houses, h => h.ToUpperInvariant() == extra);
        void House(Walker w, string extra)
        {
            int k = HouseOf(extra); if (k < 0) { Ask(w, One(w.lines), Bye); return; } var r = R; int me = r.houses[k]; string key = $"reino_casa_{D.id}_{k}_"; bool today = S.Has(key + S.day);
            Ask(w, me <= -20 ? "Te recuerdo. No es un cumplido." : me >= 25 ? $"La casa {D.houses[k]} pone un cubierto más cuando vienes." : $"Casa {D.houses[k]}: {D.houseAbout[k]}.",
                ("Hacer un regalo (80 monedas)", () => { if (today) { Ask(w, "Dos regalos en un día es una deuda. Mañana.", Bye); return; } if (S.coins < 80) { Ask(w, "Se agradece la intención. Se cobra lo otro.", Bye); return; } S.coins -= 80; S.flags.RemoveAll(f => f.StartsWith(key)); S.Set(key + S.day); Affinity(k, 10); Ask(w, "Qué detalle. No preguntaré qué quieres. Aún.", Bye); }),
                ("¿Qué opináis de las otras casas?", () => { int o = (k + 1) % 3; Ask(w, $"¿Los {D.houses[o]}? Son {D.houseAbout[o]}. Y no saben sentarse a la mesa.", ("Tenéis razón", () => { if (!S.Has(key + "ch" + S.day)) { S.Set(key + "ch" + S.day); Affinity(k, 5); Affinity(o, -4); } WorldUI.CloseAll(); }), ("No hablo mal de nadie", () => { WorldUI.CloseAll(); if (!S.Has(key + "ch" + S.day)) { S.Set(key + "ch" + S.day); Realms.Please(D, 1); } })); }),
                (me >= 25 ? "Pedir su apoyo en la corte" : "¿Necesitáis algo?", () => { if (me < 25) { Ask(w, "Discreción, sobre todo. Y que no toques el tapiz.", Bye); return; } if (r.courtDay == S.day) { Ask(w, "Hoy ya se habló bastante de ti.", Bye); return; } r.courtDay = S.day; Affinity(k, -12); Realms.Please(D, 7); Ask(w, "Diré tu nombre en la cena. Con el tono correcto.", Bye); }), Bye);
        }
        public void Affinity(int k, int n) { var h = R.houses; h[k] = Mathf.Clamp(h[k] + n, -50, 50); UIRoot.Toast($"CASA {D.houses[k].ToUpperInvariant()}: {(n > 0 ? "+" : "")}{n}", 1.8f); }

        void Whisper(Walker w) => Ask(w, One(w.lines), ("Pagar (40 monedas)", () => { if (S.coins < 40) { Ask(w, "Los secretos no fían.", Bye); return; } S.coins -= 40; S.Set("reino_pista_" + D.id); Ask(w, S.Has("reino_prueba_" + D.id) ? Gossip() : $"En el castillo hay una biblioteca. En la biblioteca, un libro sin polvo. Detrás, algo que la casa {D.houses[Traitor]} no quiere que veas.", Bye); }), Bye);
        string Gossip()
        {
            var r = R; var l = new List<string> { $"Dicen que la casa {D.houses[Random.Range(0, 3)]} debe dinero a medio reino.", $"{D.consort.name} no soporta a {D.treasurer.name}. Sonríen mucho.", $"{Realms.Heir(D, 1).name} se escapó anoche. Volvió con barro y sin explicación.", $"{D.chamberlain.name} ha perdido la agenda. No se lo digas a nadie: díselo a todos." };
            if (r.unrest > 50) l.Add("En el mercado ya no bajan la voz para quejarse. Mala señal."); if (r.siegeDay - S.day <= 2 && r.siegeDay >= S.day) l.Add("Los exploradores han visto fuegos en el camino. Muchos fuegos."); if (!S.Has("reino_prueba_" + D.id)) l.Add("El criado de la biblioteca limpia todos los libros menos uno."); return One(l.ToArray());
        }
        public static void Secret(RealmCity c, string what) { S.Set("reino_pista_" + c.def.id); Progression.AddXP(50 + S.level * 6); UIRoot.Toast("HAS DESCUBIERTO EL PASADIZO DEL CASTILLO", 3f); }
        void Denounce(Walker w) => Ask(w, $"¿La casa {D.houses[Traitor]}? Piensa bien lo que vas a decir. Después no se podrá recoger.",
            ("Aquí están las pruebas", () => { PlotEnd(); Affinity(Traitor, -45); R.unrest = Mathf.Max(0, R.unrest - 18); S.coins += 300 + S.level * 10; Realms.Please(D, 16); WorldSim.Tell(D.town, "corona", $"Descubierta una conspiración en {D.name}: la casa {D.houses[Traitor]} pierde sus sellos."); Ask(w, "Mi padre desconfiaba de ellos. Yo lo llamé viejo. Te debo una corona, y yo pago.", Bye); }),
            ("Pedid clemencia para ellos", () => { PlotEnd(); Affinity(Traitor, 30); Realms.Please(D, 9); R.unrest = Mathf.Max(0, R.unrest - 8); Ask(w, "Clemencia. Es más cara que el castigo. La pagaré, y ellos sabrán a quién se la deben.", Bye); }), ("Quizá me equivoqué", WorldUI.CloseAll));
        void Burn(Walker w) { PlotEnd(); Affinity(Traitor, 45); int n = 500 + S.level * 15; S.coins += n; R.unrest = Mathf.Min(100, R.unrest + 30); R.crownDay = S.day + 2; Sfx.Play("fire_ignite"); Ask(w, $"Qué frío hacía aquí. {n} monedas, de parte de nadie. Y en dos días, quizá, otra cabeza bajo la corona.", Bye); }
        void PlotEnd() { S.Set("reino_trama_fin_" + D.id); if (R.errand == "secreto") { } Quests.Refresh(); GameManager.AutoSave(false, true); }

        void Succession(Walker w)
        {
            var a = Realms.Heir(D, 1); var b = Realms.Heir(D, 2);
            Ask(w, "La calle pide otra cara, y yo pido dormir. ¿A quién seguiría la gente si tú se lo pidieras?", ($"A {a.name}", () => Crown(1)), ($"A {b.name}", () => Crown(2)), ("A vos. Quedaos.", () => { WorldUI.CloseAll(); R.crownDay = 0; R.unrest = Mathf.Max(0, R.unrest - 25); R.army = Mathf.Max(0, R.army - 10); Realms.Please(D, 8); UIRoot.TitleCard("LA CORONA SE QUEDA", "Y NO OLVIDARÁ QUIÉN LA SOSTUVO"); }));
        }
        void Crown(int k)
        {
            WorldUI.CloseAll(); var r = R; r.reign = r.reign == k ? 0 : k; r.crownDay = 0; r.unrest = 12; foreach (var p in city.posts) if (p.kind is "monarca" or "heredero" or "princesa") { p.who = null; if (p.w) { p.w.Return(); p.w = null; } } RealmFolk.I.Refill();
            Realms.Please(D, 10, false); S.Set("reino_coronacion"); WorldSim.Tell(D.town, "corona", $"{D.name} corona a {Realms.RulerName(D)}."); StartCoroutine(Coronation());
        }

        // ------------------------------------------------------------ the things of the city
        public static void Wire(RealmCity c, RealmCity.Use u, GameObject go)
        {
            var t = I; Spot On(Action a, float h = 1.4f, Func<bool> when = null) => Spot.Add(go, a, h, when); var d = c.def;
            switch (u.kind)
            {
                case "tienda": On(() => WorldUI.OpenShop(string.IsNullOrEmpty(u.extra) || u.extra == "-" ? "general" : u.extra, ""), 1.9f); break;
                case "tablon": On(() => Note("Tablón de " + d.name, t.Programme() + (Realms.Of(d.id).errand != "" ? " Tu encargo: " + ErrandText(d) : ""))); break;
                case "yunque": { var s = go.AddComponent<ShopStall>(); s.smith = true; s.promptHeight = 1.3f; break; }
                case "alistarse": On(() => { var w = c.posts.Find(p => p.kind == "capitan" && p.w)?.w; if (w) t.Captain(w); else Note("Lista de la guardia", "El cargo está vacante hasta mañana. La silla, también."); }); break;
                case "estudiar": On(() => Note("Pupitre", "Una clase cuesta 60 monedas. Se aprende algo todos los días, una vez al día.", ("Estudiar", () => { string k = "reino_clase_"; if (S.Has(k + S.day)) { Note("Pupitre", "Hoy ya no te cabe nada más."); return; } if (S.coins < 60) { Note("Pupitre", "No te llega para la clase."); return; } S.coins -= 60; S.flags.RemoveAll(f => f.StartsWith(k)); S.Set(k + S.day); Progression.AddXP(90 + S.level * 18); Note("La lección de hoy", One(d.history.Concat(d.laws).ToArray())); }), ("Otro día", WorldUI.CloseAll))); break;
                case "rezar": On(() => { var p = PlayerController.Current; if (!S.Searched("reino_rezo_" + d.id)) { S.Search("reino_rezo_" + d.id); S.hp = S.maxHP; p.health.Init(S.maxHP, S.hp); Motes.Burst((Vector2)p.transform.position + Vector2.up * 0.6f, d.metal, 24, 1.8f); Sfx.Play("heal"); UIRoot.Toast("TE SIENTES EN PAZ", 2f); } else UIRoot.Toast("EL SILENCIO TAMBIÉN CONTESTA", 2f); }); break;
                case "curar": On(() => t.Heal(c.posts.Find(p => p.kind == "curandera" && p.w)?.w)); break;
                case "cama": On(() => { if (Realms.Of(d.id).homes.Contains(u.extra)) GameManager.Sleep(u.at + Vector2.down * 0.9f); else UIRoot.Toast("ESTA CASA NO ES TUYA: SE VENDE EN LA PUERTA", 2.4f); }); break;
                case "baul": On(() => { if (Realms.Of(d.id).homes.Contains(u.extra)) WorldUI.OpenStash(); else UIRoot.Toast("ESTA CASA NO ES TUYA: SE VENDE EN LA PUERTA", 2.4f); }); break;
                case "alquiler": On(() => t.Rent(u)); break;
                case "cofre": On(() => t.Coffer(u)); break;
                case "audiencia": On(() => { var w = c.posts.Find(p => p.kind == "monarca" && p.w)?.w; if (w && ThroneOpen(d, DayNight.Hour)) { if (Now == "audiencia" && !t.Did) t.Petition(w); else t.Monarch(w); } else Note("El trono", "Vacío. Impresiona menos de lo que cuentan y más de lo que parece. La corona recibe de nueve a una y de cuatro a siete."); }); break;
                case "juicio": On(() => t.Trial()); break;
                case "consejo": On(() => t.Council()); break;
                case "banquete": On(() => t.Banquet()); break;
                case "mapa": On(() => Note("Mesa de mapas", string.Join(" ", Realms.All.Select(x => x == d ? "" : $"{x.name}: {Realms.TieWord(Realms.Tie(d, x))}.").Where(x => x != "")) + $" Próxima amenaza: {(Realms.Of(d.id).siegeDay - S.day <= 3 ? "cerca. Se ven fuegos en el camino" : "lejos, de momento")}.")); break;
                case "leer": On(() => { int i = Random.Range(0, 3); Note("Crónica de " + d.name, d.history[i] + " " + d.customs[i]); }); break;
                case "mirador": On(() => { S.Set("reino_mirador_" + d.id); UIRoot.TitleCard(d.name.ToUpperInvariant(), DayNight.IsNight ? "LAS VENTANAS SON OTRO CIELO" : "DESDE AQUÍ TODO PARECE EN ORDEN"); if (Siege) UIRoot.Toast("LOS ENEMIGOS ESTÁN EN LA PUERTA DE LA CIUDAD", 3f); }); break;
                case "tesoro": On(() => { var w = c.posts.Find(p => p.kind == "tesorero")?.w; Note("El tesoro de la corona", $"Cofres, coronas viejas y un inventario muy largo. Está al {Realms.Of(d.id).treasury} de cien. Alguien ha contado hasta las telarañas.", ("Coger un puñado", () => { if (S.Searched("reino_robo_" + d.id)) { Note("El tesoro", "Hoy ya has tentado a la suerte."); return; } S.Search("reino_robo_" + d.id); int n = 150 + S.level * 8; S.coins += n; Realms.Of(d.id).treasury -= 6; Realms.Please(d, -14); WorldUI.CloseAll(); }), ("No tocar nada", WorldUI.CloseAll)); }); break;
                case "hechizo": On(() => { Motes.Ring(u.at + Vector2.up * 0.4f, d.color, 34, 3f); Sfx.Play("magic_charge", 0.6f); S.Mana = S.MaxMana; UIRoot.Toast("EL CÍRCULO TE DEVUELVE EL MANÁ", 2f); }); break;
                case "secreto": On(() => t.SecretPapers()); break;
                case "nota_rey": On(() => Note("Un cuaderno", $"«No sé si gobierno {d.name} o si {d.name} me deja estar. Preguntar a {d.consort.name}. Dormir.»")); break;
                case "nota_reina": On(() => { S.Set("reino_pista_" + d.id); Note("Una carta sin enviar", $"«La casa {d.houses[t.Traitor]} sonríe demasiado. He dejado el libro de siempre en la biblioteca, sin limpiar, para acordarme.»"); }); break;
                case "nota_heredero1": On(() => Note("Un diario con candado abierto", $"«Hoy {d.captain.name} me ha dejado ganar. Mañana no se lo permito.»")); break;
                case "nota_heredero2": On(() => Note("Un papel arrugado", $"«Lista de cosas que haré si algún día reino: 1. Abolir los lunes. 2. Pedir perdón a {d.chamberlain.name}. 3. Nada más, que cansa.»")); break;
            }
        }
        public static void WireHome(RealmCity c, RealmCity.Home h, GameObject go)
        {
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = RealmArt.One("letrero"); sr.spriteSortPoint = SpriteSortPoint.Pivot; go.transform.localScale = Vector3.one * 0.8f; var d = c.def; var r = Realms.Of(d.id); if (r.homes.Contains(h.id)) { go.SetActive(false); return; }
            Spot.Add(go, () => Note("Se vende", $"Casa amueblada, con cama y arcón. {h.price} monedas. Los vecinos van incluidos.", ("Comprar", () => { if (S.coins < h.price) { Note("Se vende", "No te llega. La casa espera; el precio, no siempre."); return; } S.coins -= h.price; r.homes.Add(h.id); Realms.Please(d, 6); Sfx.Jingle("discover"); WorldUI.CloseAll(); UIRoot.TitleCard("TU CASA EN " + d.name.ToUpperInvariant(), "DUERME, GUARDA TUS COSAS Y SALUDA A LOS VECINOS"); go.SetActive(false); Quests.Refresh(); GameManager.AutoSave(false, true); }), ("Seguir mirando", WorldUI.CloseAll)), 2f);
        }
        void Rent(RealmCity.Use u)
        {
            if (u == null) { WorldUI.CloseAll(); return; } Note("Habitación", "Treinta monedas la noche. Sábanas limpias, crujidos de la casa.", ("Dormir", () => { if (S.coins < 30) { Note("Habitación", "Con eso, el establo. Y ya hay caballo."); return; } S.coins -= 30; WorldUI.CloseAll(); GameManager.Sleep(u.at + Vector2.down * 0.9f); }), ("Ahora no", WorldUI.CloseAll));
        }
        void Heal(Walker w)
        {
            var ill = Illness.List(); int cost = 10 + ill.Count * 25; Ask(w, ill.Count > 0 ? $"Tienes {ill.Count} cosas que no deberías tener. Lo arreglo por {cost}." : $"Te veo entero. Por {cost} te dejo además presentable.", ("Cúrame", () => { if (S.coins < cost) { Ask(w, "Te apunto. No me gusta apuntar.", Bye); return; } S.coins -= cost; foreach (var x in ill) Illness.Cure(x.id); S.hp = S.maxHP; PlayerController.Current.health.Init(S.maxHP, S.hp); Sfx.Play("heal"); Ask(w, "Ya está. No lo mojes.", Bye); }), ("Comprar remedios", () => WorldUI.OpenShop("healer", "")), Bye);
        }
        void Soup(Walker w) { if (S.coins < 12) { Ask(w, "La sopa es pobre, pero no gratis.", Bye); return; } S.coins -= 12; S.hp = Mathf.Min(S.maxHP, S.hp + 4 + S.maxHP / 4); PlayerController.Current.health.Init(S.maxHP, S.hp); Sfx.Play("eat"); Ask(w, "Caliente por fuera y por dentro. No preguntes por la carne.", ("¿Qué se cuenta?", () => Ask(w, Gossip(), Bye)), Bye); }
        void Coffer(RealmCity.Use u)
        {
            string k = $"reino_cofre_{D.id}_{city.uses.IndexOf(u)}"; if (S.Has(k)) { UIRoot.Toast("NO QUEDA NADA DE VALOR", 1.6f); return; } bool castle = u.room == "castillo" || u.room == "alta"; int n = 30 + city.uses.IndexOf(u) * 13 % 40 + S.level * 3;
            Note(castle ? "Cofre de la corona" : "Un cofre ajeno", "Hay monedas envueltas en un pañuelo. Alguien las contó muchas veces.", ("Cogerlas", () => { S.Set(k); S.coins += n; Sfx.Play("chest"); Realms.Please(D, castle ? -3 : -2); WorldUI.CloseAll(); UIRoot.Toast($"+{n} MONEDAS. ALGUIEN LAS ECHARÁ DE MENOS", 2.6f); }), ("Cerrar el cofre", () => { S.Set(k); WorldUI.CloseAll(); Realms.Please(D, 1); UIRoot.Toast("ALGUIEN TE HA VISTO CERRARLO", 2.2f); }));
        }
        void SecretPapers()
        {
            if (S.Has("reino_prueba_" + D.id)) { Note("Cámara secreta", "Una mesa, dos sillas y olor a lacre. Quien se sentaba aquí ya no vuelve."); return; }
            Note("Cámara secreta", $"Cartas con el sello de la casa {D.houses[Traitor]}: fechas, nombres y una lista de guardias con precio. Con esto cae una casa. O una corona.", ("Llevarse las cartas", () => { S.Set("reino_prueba_" + D.id); Sfx.Play("page"); WorldUI.CloseAll(); UIRoot.Toast("TIENES LAS PRUEBAS: LLÉVALAS AL TRONO... O A QUIEN PAGUE POR QUEMARLAS", 4.5f); Quests.Refresh(); }), ("Dejarlas", WorldUI.CloseAll));
        }
        public static void Fountain(RealmCity c) { if (S.coins < 1) { UIRoot.Toast("NI UNA MONEDA PARA UN DESEO", 1.6f); return; } S.coins--; Sfx.Play("splash", 0.6f); bool first = !S.Searched("reino_fuente_" + c.def.id); S.Search("reino_fuente_" + c.def.id); UIRoot.Toast(first ? "PIDES UN DESEO. EL AGUA SE LO PIENSA" : "OTRO DESEO. EL AGUA EMPIEZA A CONOCERTE", 2.2f); if (first) Progression.AddXP(10 + S.level * 2); }
        public static void LeftCity() { if (I != null) I.StopAll(); }
    }
}
