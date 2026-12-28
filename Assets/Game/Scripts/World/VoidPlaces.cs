using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The monument of the Void on Monte Ceniza, beside the gate of Hell (which it does not replace): a black circle that swallows the light
    /// around it. It opens when the Devil has fallen, or to a hero of level 50. Made at runtime by HellGate.</summary>
    public class VoidGate : Interactable
    {
        public const string OpenFlag = "void_open"; public const int Level = 50;
        public static VoidGate Current { get; private set; }
        SpriteRenderer _sr; Sprite[] _f; LightGlow _glow; float _next, _said; bool _open;
        public static bool CanOpen(PlayerState s) => s != null && (s.Has(OpenFlag) || s.Has(Souls.DevilFlag) || s.level >= Level);

        public static void Raise(HellGate by)
        {
            if (by == null || Current != null) return; Vector2 g = by.transform.position; Physics2D.SyncTransforms(); Vector2? at = null;
            for (float r = 5f; r < 26f && at == null; r += 1f) for (int k = 0; k < 24 && at == null; k++) { var q = g + (Vector2)(Quaternion.Euler(0, 0, 90 + (k % 2 == 0 ? 1 : -1) * k * 7.5f) * Vector2.right) * r; if (Clear(q)) at = q; }
            if (at == null) at = g + Vector2.right * 4f; var go = new GameObject("VoidGate"); go.transform.SetParent(by.transform.parent, true); go.transform.position = at.Value; go.transform.localScale = Vector3.one * 0.5f; go.AddComponent<VoidGate>();
        }
        /// <summary>Room for the ring and for walking up to it from below.</summary>
        static bool Clear(Vector2 q)
        {
            var wi = WorldInfo.Current; if (wi == null || wi.TownAt(q) == null && wi.TownAt(HellGate.Current ? (Vector2)HellGate.Current.transform.position : q) != null) return false;
            for (float x = -2.5f; x <= 2.5f; x += 1f) for (float y = -2f; y <= 3f; y += 1f) if (!wi.Walkable(q + new Vector2(x, y))) return false;
            foreach (var c in Physics2D.OverlapBoxAll(q + Vector2.up * 0.4f, new Vector2(5f, 4.4f), 0f)) if (!c.isTrigger && c.GetComponentInParent<Actor>() == null) return false; return true;
        }

        void Awake()
        {
            Current = this; promptHeight = 6f; _f = PackFx.Frames("VoidFx/portal"); _sr = gameObject.AddComponent<SpriteRenderer>(); _sr.spriteSortPoint = SpriteSortPoint.Pivot; if (_f.Length > 0) _sr.sprite = _f[0]; var b = gameObject.AddComponent<BoxCollider2D>(); b.size = new Vector2(7f, 1.2f); b.offset = new Vector2(0, 0.7f);
            _glow = LightGlow.Attach(transform, new Vector2(0, 5f), 9f, new Color(0.62f, 0.5f, 1f), 0.5f, true);
        }
        void OnDestroy() { if (Current == this) Current = null; }

        protected override void Update()
        {
            base.Update(); if (!_sr.isVisible && Time.time > _next) { _next = Time.time + 0.5f; return; } bool open = CanOpen(GameManager.State); if (open != _open) { _open = open; if (_glow) _glow.strength = open ? 1f : 0.3f; }
            if (_f.Length > 0) _sr.sprite = _f[(int)(Time.time * (open ? 9f : 3f)) % _f.Length]; _sr.color = open ? Color.white : new Color(0.5f, 0.48f, 0.58f); float k = open ? 0.012f * Mathf.Sin(Time.time * 2.3f) : 0f; transform.localScale = new Vector3(0.5f + k, 0.5f - k, 1f);
            var p = PlayerController.Current; if (!open || p == null || !_sr.isVisible) return; Vector2 c = (Vector2)transform.position + Vector2.up * 2.6f; float d = Vector2.Distance(p.transform.position, transform.position);
            if (Time.time > _next) { _next = Time.time + 0.09f; float a = Random.value * 6.283f; Vector2 from = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(2.6f, 4.4f); Motes.One(from, (c - from) * 1.15f, Random.value < 0.5f ? new Color(0.72f, 0.45f, 1f) : new Color(0.4f, 0.65f, 1f), 0.85f, Random.value < 0.3f ? 2f : 1f); }
            if (d < 6f && Time.time > _said) { _said = Time.time + 9f; Sfx.PlayAt("void_hum", c, 0.6f); CameraFollow.Shake(0.5f, 0.02f); }
        }

        public override bool CanInteract => !GameManager.Transitioning;
        public override void Interact(PlayerController p)
        {
            var s = GameManager.State;
            if (!CanOpen(s)) { UIRoot.ShowDialog($"UN ANILLO DE PIEDRA NEGRA. DENTRO NO HAY NADA: NI SIQUIERA OSCURIDAD. SE ABRIRÁ CUANDO CAIGA EL DIABLO, O CUANDO ALCANCES EL NIVEL {Level} (ERES NIVEL {s.level})."); Sfx.Play("error", 0.6f); return; }
            if (s.Set(OpenFlag)) { Quests.Refresh(); for (int i = 0; i < 8; i++) Fx.Spawn(FxKind.Summon, (Vector2)transform.position + Vector2.up * 2.6f + Random.insideUnitCircle * 1.6f, 120, 10f); }
            WorldUI.Choice("El portal del Vacío", "«La Tierra es donde comienza la vida. El Infierno es donde arde. El Vacío es donde todo deja de existir». Lo que vive al otro lado es más fuerte que nada de este mundo.", new[] { "Cruzar", "Todavía no" }, new Action[] { () => { WorldUI.CloseAll(); VoidDimension.Enter(this); }, WorldUI.CloseAll });
        }
    }

    public class VoidExit : Interactable { public override bool CanInteract => !GameManager.Transitioning; public override void Interact(PlayerController p) => VoidDimension.Exit(); }

    /// <summary>One end of a rift: it joins two far places of the Void.</summary>
    public class VoidRift : Interactable
    {
        public string id; public Vector2 to; public override bool CanInteract => !GameManager.Transitioning;
        public override void Interact(PlayerController p) { if (VoidDimension.Fighting) { UIRoot.Toast("LA FISURA NO SE ABRE MIENTRAS ALGO TE MIRA", 2f); Sfx.Play("error", 0.6f); return; } GameManager.State.Set("void_rift_" + id); VoidDimension.Jump(to); }
    }

    /// <summary>The seal of the Core: four guardians hold it.</summary>
    public class VoidSeal : Interactable
    {
        public override void Interact(PlayerController p)
        {
            var left = VoidDimension.Guardians.Where(c => !VoidDimension.Down(c)).Select(c => VoidLords.NameOf(c)); Sfx.Play("void_hum", 0.7f);
            WorldUI.Choice("El sello del Núcleo", $"Cuatro cerraduras y ninguna llave: las llaves respiran. Quedan en pie: {string.Join(", ", left)}.", new[] { "Volveré" }, new Action[] { WorldUI.CloseAll });
        }
    }

    /// <summary>The stones without a name: they save the game, give back the strength and lead to one another. Their light keeps the dark away.</summary>
    public class VoidWaystone : Interactable
    {
        public string id; public LightGlow glow; string Flag => VoidDimension.StonePrefix + id; void Start() => Look();
        void Look() { bool on = GameManager.State.Has(Flag); var sr = GetComponent<SpriteRenderer>(); if (sr) sr.color = on ? Color.white : new Color(0.6f, 0.58f, 0.7f); if (glow) glow.strength = on ? 0.95f : 0.45f; }
        public override void Interact(PlayerController p)
        {
            if (GameManager.State.Set(Flag)) { Look(); Fx.Spawn(FxKind.Sparkle, (Vector2)transform.position + Vector2.up); Sfx.Play("levelup", 0.6f); UIRoot.TitleCard("PIEDRA SIN NOMBRE DESPERTADA", VoidDimension.RegionName(id[0])); }
            Main();
        }
        void Main() => WorldUI.Choice("Piedra sin nombre", "Es lo único que aquí pesa. Mientras la toques, tú también existes.", new[] { "Descansar y guardar", "Viajar a otra piedra", "Volver a la Tierra", "Salir" }, new Action[] { Rest, () => Others(0), () => { WorldUI.CloseAll(); VoidDimension.Remember(id); VoidDimension.Exit(); }, WorldUI.CloseAll });
        public void Rest()
        {
            var s = GameManager.State; s.hp = s.maxHP; s.Mana = s.MaxMana; s.RefillFlasks(); var p = PlayerController.Current; if (p) p.health.Init(s.maxHP, s.hp); VoidDimension.Remember(id);
            Fx.Spawn(FxKind.Heal, (Vector2)transform.position + Vector2.up * 0.4f); Sfx.Play("heal", 0.7f); WorldUI.CloseAll(); GameManager.AutoSave(false, true); UIRoot.Toast("EXISTES UN POCO MÁS · PARTIDA GUARDADA", 2.4f);
        }
        void Others(int page)
        {
            var l = VoidDimension.Stones.Where(x => x.id != id && GameManager.State.Has(VoidDimension.StonePrefix + x.id)).ToList(); var o = new List<string>(); var a = new List<Action>();
            foreach (var x in l.Skip(page * 4).Take(4)) { var to = x.id; o.Add(UIRoot.Pretty(VoidDimension.RegionName(to[0]))); a.Add(() => { WorldUI.CloseAll(); VoidDimension.TravelToStone(to); }); }
            if (l.Count > 4) { o.Add("Más piedras"); a.Add(() => Others((page + 1) * 4 < l.Count ? page + 1 : 0)); } o.Add("Atrás"); a.Add(Main); WorldUI.Choice("Piedra sin nombre", l.Count == 0 ? "Ninguna otra te recuerda todavía. Despiértalas tocándolas." : "¿Dónde quieres existir?", o.ToArray(), a.ToArray());
        }
    }

    /// <summary>What a world said last: three in every region. Reading one gives experience; all of them, a heart (VoidQuests).</summary>
    public class VoidEcho : Interactable
    {
        public char region; public int index; SpriteRenderer _sr; protected override bool Cullable => true;
        static readonly Dictionary<char, string[]> Words = new Dictionary<char, string[]>
        {
            ['P'] = new[] { "«Primero dejaron de cantar los pájaros. Luego dejamos de recordar que habían cantado».", "«Mi hijo me preguntó de qué color era el cielo. Miré. No supe contestar».", "«Si lees esto, tú también estás en el sitio donde acaban las cosas. Lo siento. Camina»." },
            ['B'] = new[] { "«Plantamos un árbol por cada muerto. Cuando no quedó nadie para plantar, siguieron creciendo».", "«No cortes las ramas. Son lo último que se acuerda de nosotros».", "«Los niños decían que los árboles tenían ojos. Dejamos de reírnos el tercer invierno»." },
            ['A'] = new[] { "«Grité mi nombre. Volvió otro. Ahora respondo a ese».", "«Ella no imita: ensaya».", "«Si oyes tu propia voz pidiendo ayuda, no bajes. Yo bajé»." },
            ['C'] = new[] { "«Aquí yace Vhalum, mundo de tres lunas. Causa de la muerte: nadie lo miraba».", "«El sepulturero llora con cada uno. Eso no le impide cavar».", "«Hay una fosa abierta, sin lápida. Mide exactamente lo que mide el tuyo»." },
            ['M'] = new[] { "«Navegamos once años hacia una orilla. Era su lomo».", "«El agua no moja. Olvida. Tócala y dime cómo se llamaba tu madre».", "«Tiramos el ancla. Todavía está cayendo»." },
            ['F'] = new[] { "«Celda 9: un rey. Delito: haber existido. Condena: que no».", "«El carcelero no tiene llaves porque no hay puertas. Solo hay gente que ya no recuerda salir».", "«Fuimos nosotros quienes construimos la fortaleza. Para él. Para que tuviera dónde guardarnos»." },
            ['T'] = new[] { "«Los suelos que flotan son trozos de promesas. Los que caen, también».", "«He saltado tantas veces que ya no sé cuál es el lado de abajo».", "«Cuando el puente aparezca, no corras. Solo quiere que alguien lo pise»." },
            ['N'] = new[] { "«En el centro no hay un monstruo. No hay nadie. Ese es su nombre».", "«El primer pacto no lo firmó un diablo. Lo firmó un hombre que no quería morir solo».", "«Diez reyes juraron no morir. Alguien tenía que hacerlo por ellos. Lleva haciéndolo desde entonces»." },
        };
        public string Flag => $"void_echo_{region}{index}";
        public static int Read(PlayerState s) => s.flags.Count(f => f.StartsWith("void_echo_"));
        public static void Spawn(Transform on, char region, int i, Vector2 at)
        {
            var f = PackFx.Frames("VoidFx/eco"); var go = new GameObject("VoidEcho"); go.transform.SetParent(on, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot; if (f.Length > 0) sr.sprite = f[0]; if (f.Length > 1) { var an = go.AddComponent<SpriteAnim>(); an.frames = f; an.fps = 6; an.loop = true; an.destroyAtEnd = false; }
            var e = go.AddComponent<VoidEcho>(); e.region = region; e.index = i; e._sr = sr; e.promptHeight = 1.9f; LightGlow.Attach(go.transform, new Vector2(0, 0.8f), 2f, new Color(0.7f, 0.85f, 1f), 0.6f, true);
        }
        public override void Interact(PlayerController p)
        {
            var s = GameManager.State; bool first = s.Set(Flag); Sfx.Play("void_whisper", 0.7f); string w = Words.TryGetValue(region, out var l) ? l[index % l.Length] : "…"; if (first) { Progression.AddXP(80 + s.level * 9); Motes.Gather((Vector2)transform.position + Vector2.up, new Color(0.7f, 0.85f, 1f), 24, 2f, 0.6f); Quests.Refresh(); GameManager.AutoSave(); }
            WorldUI.Choice($"Eco {Read(s)} de 24", w, new[] { "Recordarlo" }, new Action[] { WorldUI.CloseAll });
        }
    }

    /// <summary>The three who still have a voice: the one who was nobody before, the clockmaker (trades in matter of the Void) and the last prisoner (forges).</summary>
    public class VoidPerson : Interactable
    {
        public static readonly List<VoidPerson> All = new List<VoidPerson>(); public string id; Sprite[] _art; SpriteRenderer _sr; float _ph;
        static readonly Dictionary<string, (string name, string job, string[] lines)> People = new Dictionary<string, (string, string, string[])>
        {
            ["nadie_antes"] = ("El que fue antes", "Guía sin camino", new[] { "Yo también vine a salvar algo. Ya no recuerdo qué. Eso responde a tu pregunta, creo.", "Los puentes solo existen cuando el cielo se enfada. Písalos y no se irán nunca más: les hace ilusión.", "Si se apaga todo, busca un farol. La oscuridad no te mata: te convence.", "Tus enemigos de aquí no gritan sus golpes. Míralos a los hombros." }),
            ["relojera"] = ("Ío, la relojera", "Arregla horas de mundos muertos", new[] { "Este reloj marca la hora de un planeta que ya no está. Es muy puntual.", "No acepto monedas. ¿De qué rey? ¿De qué mundo?", "Tráeme trozos. De realidad, de sombra, de lo que caiga. Yo los pongo en orden." }),
            ["ultimo_preso"] = ("El último preso", "Herrero de la Fortaleza", new[] { "El carcelero olvidó mi delito. Yo también. Así que forjo.", "Cada cosa que mata un guardián deja una forma. Yo solo le doy filo.", "No quiero salir. Fuera es exactamente igual, pero sin paredes donde apoyarse." }),
        };
        public static string NameOf(string id) => People.TryGetValue(id, out var w) ? w.name.ToUpperInvariant() : id; protected override bool Cullable => true;
        public static VoidPerson Spawn(Transform root, string id, Vector2 at)
        {
            var go = new GameObject("VoidNpc_" + id); go.transform.SetParent(root, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot; var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(0.9f, 0.45f); b.offset = new Vector2(0, 0.22f);
            var p = go.AddComponent<VoidPerson>(); p.id = id; p.promptHeight = 2.4f; p._sr = sr; p._art = PackFx.Frames("VoidFx/" + id); p._ph = at.x; if (p._art.Length > 0) sr.sprite = p._art[0]; LightGlow.Attach(go.transform, new Vector2(0, 1.2f), 3f, new Color(0.8f, 0.85f, 1f), 0.7f, true); return p;
        }
        void Awake() => All.Add(this); void OnDestroy() => All.Remove(this);
        protected override void Update() { base.Update(); if (_art == null || _art.Length == 0) return; _sr.sprite = _art[Mathf.FloorToInt(Time.time * 5f + _ph) % _art.Length]; var p = PlayerController.Current; if (p) _sr.flipX = p.transform.position.x < transform.position.x - 0.3f; }
        void Say(string text, params (string, Action)[] o) { var w = People[id]; WorldUI.TalkZoom = 1; WorldUI.Talk(_art, w.name, w.job, text, o.Select(x => x.Item1).ToArray(), o.Select(x => x.Item2).ToArray()); }
        public override void Interact(PlayerController p) { GameManager.State.Set("void_met_" + id); Main(); }

        void Main()
        {
            var s = GameManager.State; var w = People[id]; var o = new List<(string, Action)>();
            if (id == "nadie_antes") { o.Add(("¿Qué debo hacer?", () => Say(Advice(s), ("Atrás", Main)))); o.Add(("¿Qué es este lugar?", () => Say("La Tierra es donde comienza la vida. El Infierno es donde arde. Y esto… esto es donde todo deja de existir. Con calma. Sin rencor.", ("Atrás", Main)))); }
            if (id == "relojera") { o.Add(("Cambiar materia", () => Trade(0))); o.Add(("Vender", () => WorldUI.OpenTrade(WorldUI.TradeMode.Sell, ""))); }
            if (id == "ultimo_preso") { o.Add(("Forjar un arma del Vacío", () => Forge(0))); o.Add(("Templar mi arma (2 minerales abismales)", Temper)); }
            o.Add(("Adiós", WorldUI.CloseAll)); Say(w.lines[(s.day + s.kills / 9) % w.lines.Length], o.ToArray());
        }
        static string Advice(PlayerState s)
        {
            if (VoidDimension.Down('N')) return "Lo hiciste. Nadie ha muerto. Es la primera vez que esa frase es una buena noticia.";
            if (VoidDimension.GuardiansDown >= 4) return "El sello está roto. Al norte, donde se acaba el norte. No lleves preguntas: él no tiene respuestas, solo manos.";
            var left = VoidDimension.Guardians.Where(c => !VoidDimension.Down(c)).Select(c => $"{UIRoot.Pretty(VoidLords.NameOf(c))}, en {UIRoot.Pretty(VoidDimension.RegionName(c))}"); return "Cuatro guardianes sujetan la puerta del Núcleo. Te quedan: " + string.Join("; ", left) + ".";
        }

        // ------------------------------------------------------------ the clockmaker
        public static readonly (string give, int n, (string id, int n)[] price)[] Stock =
        {
            ("farol_bolsillo", 2, new[] { ("esencia_vacio", 2) }), ("elixir_vacio", 1, new[] { ("esencia_vacio", 2), ("cristal_oscuridad", 1) }), ("ancla_vacio", 1, new[] { ("nucleo_dimensional", 1) }), ("elixir", 2, new[] { ("residuo_entidad", 2) }),
            ("medicina", 4, new[] { ("residuo_entidad", 1) }), ("kit_reparar", 1, new[] { ("mineral_abismal", 1) }), ("nucleo_dimensional", 1, new[] { ("fragmento_realidad", 4) }), ("fragmento_realidad", 1, new[] { ("cristal_oscuridad", 3) }),
        };
        static string Price((string id, int n)[] p) => string.Join(" y ", p.Select(x => $"{x.n} de {CraftDB.Get(x.id).name.ToLowerInvariant()}"));
        void Trade(int page)
        {
            var o = new List<(string, Action)>(); for (int i = page * 4; i < Mathf.Min(Stock.Length, page * 4 + 4); i++) { var x = Stock[i]; o.Add(($"{x.n} × {CraftDB.Get(x.give).name}: {Price(x.price)}", () => { Buy(x); Trade(page); })); }
            o.Add((page == 0 ? "Ver más" : "Volver al principio", () => Trade(1 - page))); o.Add(("Atrás", Main)); Say("Una cosa por otra. Así funcionaban los mundos, creo.", o.ToArray());
        }
        public static bool Buy((string give, int n, (string id, int n)[] price) x)
        {
            var s = GameManager.State; if (x.price.Any(m => s.InBag(m.id) < m.n)) { UIRoot.Toast("TE FALTA MATERIA", 1.6f); Sfx.Play("error", 0.6f); return false; } if (s.Room(x.give) < x.n) { Pickup.SayFull(); Sfx.Play("error", 0.6f); return false; }
            foreach (var m in x.price) s.Consume(m.id, m.n, false); s.Give(x.give, x.n); Sfx.Play("coin", 0.7f); UIRoot.MatToast(CraftDB.Get(x.give), x.n, 0); return true;
        }

        // ------------------------------------------------------------ the prisoner's forge
        void Forge(int page)
        {
            var l = VoidLords.All; var o = new List<(string, Action)>(); for (int i = page * 3; i < Mathf.Min(l.Length, page * 3 + 3); i++) { var x = l[i]; var it = ItemDB.Get(x.weapon); bool mine = GameManager.State.Owns(x.weapon); o.Add((VoidDimension.Down(x.r) ? it.name + (mine ? " (ya es tuya)" : "") : "??? (su dueño sigue en pie)", () => { if (!VoidDimension.Down(x.r)) { Say($"Eso lo lleva puesto {UIRoot.Pretty(x.name)}. Pídeselo tú.", ("Atrás", () => Forge(page))); return; } Say($"{it.name}. {it.desc} Necesito {Price(VoidLords.Cost)} y {VoidLords.Coins} monedas.", ("Forjar", () => { if (Make(x.weapon)) WorldUI.CloseAll(); else Say("Te falta algo. O ya la tienes. O las dos cosas.", ("Atrás", () => Forge(page))); }), ("Atrás", () => Forge(page))); })); }
            o.Add((page == 0 ? "Ver más" : "Volver al principio", () => Forge(1 - page))); o.Add(("Atrás", Main)); Say("Seis formas. Si perdiste la que te dejó un señor, yo recuerdo el molde.", o.ToArray());
        }
        public static bool Make(string item)
        {
            var s = GameManager.State; if (s.Owns(item) || s.coins < VoidLords.Coins || VoidLords.Cost.Any(m => s.InBag(m.id) < m.n)) { Sfx.Play("error", 0.6f); return false; }
            s.coins -= VoidLords.Coins; foreach (var m in VoidLords.Cost) s.Consume(m.id, m.n, false); s.AddItem(item); s.Set("void_forged"); Sfx.Play("anvil"); UIRoot.TitleCard("OBTIENES: " + ItemDB.Get(item).name.ToUpperInvariant(), "FORJADA CON LO QUE YA NO EXISTE"); Quests.Refresh(); GameManager.AutoSave(); return true;
        }
        void Temper()
        {
            var s = GameManager.State; if (s.Wear(s.weapon) <= 0) { Say("Tu arma está entera. Yo no.", ("Atrás", Main)); return; } if (!s.Consume("mineral_abismal", 2, false)) { Sfx.Play("error", 0.6f); Say("Dos trozos de mineral abismal. Con uno solo se deprime.", ("Atrás", Main)); return; }
            s.Repair(s.weapon, 99999); Sfx.Play("anvil", 0.9f); Say("Como nueva. Mejor: como si nunca la hubieras usado.", ("Gracias", WorldUI.CloseAll));
        }
    }

    /// <summary>The six lords: name, presentation, the colour of their sky and what only they leave.</summary>
    public static class VoidLords
    {
        public class Lord { public char r; public string type, pattern, name, line, down, after, weapon; public Color sky, fx; public float size; public string[] minions; }
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        public static readonly Lord[] All =
        {
            new Lord { r = 'B', type = "VacioArbol", pattern = "vacio_arbol", name = "EL ÁRBOL QUE RECUERDA", line = "CADA HOJA ES EL NOMBRE DE ALGUIEN. HAY UNA EN BLANCO", down = "EL ÁRBOL SUELTA SUS NOMBRES", after = "EL BOSQUE RESPIRA POR PRIMERA VEZ", weapon = "vac_arco", sky = C(0.62f, 0.95f, 0.85f), fx = C(0.35f, 0.95f, 0.8f), size = 0.95f, minions = new[] { "NinjaDeLaBufanda", "CapaEmboscada" } },
            new Lord { r = 'A', type = "VacioEco", pattern = "vacio_eco", name = "LA QUE REPITE", line = "TODO LO QUE HAGAS LO HARÁ ELLA. DESPUÉS, MEJOR", down = "EL ECO SE QUEDA SIN VOZ", after = "SOLO SE OYEN TUS PASOS", weapon = "vac_daga", sky = C(0.6f, 0.8f, 1f), fx = C(0.55f, 0.82f, 1f), size = 0.85f, minions = new[] { "GarrasDelSombrero", "NinjaCalaveraRojo" } },
            new Lord { r = 'C', type = "VacioSepulturero", pattern = "vacio_sepulturero", name = "EL SEPULTURERO DE MUNDOS", line = "YA HA CAVADO TU TUMBA. HA SIDO MUY CUIDADOSO CON LAS MEDIDAS", down = "EL SEPULTURERO DESCANSA", after = "ALGUIEN DEBERÍA ENTERRARLO A ÉL", weapon = "vac_hacha", sky = C(0.95f, 0.86f, 0.8f), fx = C(0.92f, 0.84f, 0.95f), size = 0.95f, minions = new[] { "ReptadorDeSombra", "HuespedDelCiempies" } },
            new Lord { r = 'F', type = "VacioCarcelero", pattern = "vacio_carcelero", name = "EL CARCELERO DEL OLVIDO", line = "NO RECUERDA TU DELITO. LA SENTENCIA SÍ", down = "TODAS LAS CELDAS SE ABREN", after = "NO SALE NADIE. YA NO QUEDABA NADIE", weapon = "vac_lanza", sky = C(1f, 0.62f, 0.68f), fx = C(1f, 0.32f, 0.42f), size = 0.95f, minions = new[] { "CentinelaIaido", "AcechadorCalavera" } },
            new Lord { r = 'M', type = "VacioLeviatan", pattern = "vacio_leviatan", name = "EL LEVIATÁN SIN ORILLA", line = "LA ISLA EN LA QUE ESTÁS DE PIE ACABA DE PARPADEAR", down = "EL MAR SE QUEDA QUIETO", after = "AHORA SÍ TIENE ORILLA", weapon = "vac_baston", sky = C(0.5f, 0.66f, 1f), fx = C(0.4f, 0.62f, 1f), size = 1.15f, minions = new[] { "VigiaDelOjo", "ReptadorDeSombra" } },
            new Lord { r = 'N', type = "VacioNadie", pattern = "vacio_nadie", name = "NADIE", line = "NO HAY NADIE. MÍRALO BIEN", down = "NADIE HA MUERTO", after = "Y EL VACÍO, POR PRIMERA VEZ, TIENE UN NOMBRE: EL TUYO", weapon = "vac_espada", sky = C(1f, 0.55f, 0.72f), fx = C(0.85f, 0.5f, 1f), size = 1.1f, minions = new[] { "RoninDeSangre", "SegadorDeCatana" } },
        };
        public static readonly (string id, int n)[] Cost = { ("mineral_abismal", 6), ("cristal_oscuridad", 4), ("fragmento_realidad", 3), ("nucleo_dimensional", 1) }; public const int Coins = 1200;
        public static Lord Of(char r) { foreach (var l in All) if (l.r == r) return l; return null; }
        public static string NameOf(char r) => Of(r)?.name ?? ""; public static string Line(char r) => Of(r)?.line ?? "";
        public static Color Sky(string flag) => string.IsNullOrEmpty(flag) ? Color.white : Of(flag[flag.Length - 1])?.sky ?? Color.white;

        /// <summary>What happens when one falls (GameManager.BossDown).</summary>
        public static IEnumerator Fall(char r, Vector2 where)
        {
            var l = Of(r); if (l == null) yield break; for (int i = 0; i < 7; i++) { Motes.Ring(where + Vector2.up, l.fx, 30, 3f + i); PackFx.Play("VoidFx/estallido", where + Random.insideUnitCircle * 2f + Vector2.up, Color.white, 1f + i * 0.1f, 14f, 90); yield return new WaitForSeconds(0.12f); }
            UIRoot.TitleCard(l.down, l.after); Sfx.Play("void_boss", 0.8f); Chest.SpawnTreasure(where); bool last = r == 'N'; Pickup.GrantOrDrop("nucleo_dimensional", last ? 4 : 2, where); Pickup.GrantOrDrop("residuo_entidad", 3, where); Pickup.GrantOrDrop("fragmento_realidad", last ? 6 : 3, where);
            var s = GameManager.State; if (!s.Owns(l.weapon)) { var it = ItemDB.Get(l.weapon); if (it != null) { s.AddItem(l.weapon); yield return new WaitForSeconds(3.2f); UIRoot.TitleCard("OBTIENES: " + it.name.ToUpperInvariant(), "SOLO EXISTE UNA"); } }
            if (VoidDimension.Guardians.IndexOf(r) >= 0 && VoidDimension.GuardiansDown == 4) { yield return new WaitForSeconds(3.2f); UIRoot.TitleCard("EL SELLO DEL NÚCLEO SE HA ROTO", "AL NORTE DE TODO, ALGO HA ABIERTO LOS OJOS"); VoidDimension.BreakSeal(); }
            Quests.Refresh(); GameManager.AutoSave();
        }
    }

    /// <summary>The story of the Void in the book of missions.</summary>
    public static class VoidQuests
    {
        public static bool Here(PlayerState s) => s.Has(VoidDimension.EnteredFlag);
        static int F(PlayerState s, string f) => s.Has(f) ? 1 : 0; static int Four(PlayerState s) => VoidDimension.Guardians.Count(c => s.Has(VoidDimension.BossPrefix + c));
        static Vector2? Next(PlayerState s) { if (!VoidDimension.PlayerInside) return null; foreach (char c in VoidDimension.Guardians) if (!VoidDimension.Down(c)) return VoidDimension.Lair(c); return null; }
        static Vector2? In(char r) => VoidDimension.PlayerInside ? VoidDimension.Lair(r) : null;
        public static IEnumerable<Quests.Quest> Build()
        {
            int i = 0; Quests.Quest Q(string id, string title, string what, string lore, string end, int goal, Func<PlayerState, int> n, string gift, Action<PlayerState> pay, Func<PlayerState, bool> see, Func<PlayerState, Vector2?> where = null) => new Quests.Quest { id = "vac_" + id, title = title, chain = $"EL VACÍO {++i}/7", description = what, lore = lore, epilogue = end, goal = goal, progress = n, rewardText = gift, reward = pay, visible = see, where = where ?? (s => null) };
            yield return Q("entrar", "DONDE TODO DEJA DE EXISTIR", "CRUZA EL PORTAL DEL VACÍO, JUNTO A LA PUERTA DEL INFIERNO DE MONTE CENIZA.", "Junto a la puerta del Infierno hay un anillo de piedra que nadie recuerda haber puesto. Dentro no hay oscuridad. No hay nada.", "Has llegado al sitio donde acaban las cosas. Y sigues aquí.", 1, s => F(s, VoidDimension.EnteredFlag), "3 FAROLES DE BOLSILLO", s => s.Give("farol_bolsillo", 3), s => VoidGate.CanOpen(s), s => VoidGate.Current != null && !VoidDimension.PlayerInside ? (Vector2)VoidGate.Current.transform.position : (Vector2?)null);
            yield return Q("mapa", "CARTOGRAFÍA DE LA NADA", "PISA LAS 8 REGIONES DEL VACÍO.", "Un mapa de lo que no existe. Alguien tendrá que hacerlo.", "Ocho nombres para ocho formas de desaparecer.", 8, s => VoidDimension.Order.Count(c => s.Has("void_reg_" + c)), "2 NÚCLEOS DIMENSIONALES Y 1 PUNTO DE HABILIDAD", s => { s.Give("nucleo_dimensional", 2); s.altarPoints++; }, Here);
            yield return Q("ecos", "LO ÚLTIMO QUE DIJERON", "LEE LOS 24 ECOS: HAY TRES EN CADA REGIÓN.", "Cada mundo dijo algo antes de apagarse. Casi nunca era importante. Por eso importa.", "Ahora alguien los recuerda a todos. No era tan difícil.", 24, VoidEcho.Read, "+1 CORAZÓN Y 1500 MONEDAS", s => { s.altarHearts++; s.coins += 1500; s.RecalcHP(false); }, Here);
            yield return Q("puentes", "PASOS SOBRE NADA", "HAZ REALES 3 PUENTES OCULTOS: APARECEN DURANTE LOS FENÓMENOS Y SE QUEDAN SI LOS PISAS.", "Hay puentes que solo existen mientras el cielo se rompe. Pero si alguien los cruza, se acuerdan de ser puentes.", "Tres puentes que ya no volverán a dudar.", 3, s => s.flags.Count(f => f.StartsWith("void_bridge_")), "4 ELIXIRES DE SOMBRA", s => s.Give("elixir_vacio", 4), Here);
            yield return Q("sello", "CUATRO CERRADURAS", "DERROTA A LOS CUATRO GUARDIANES DEL VACÍO.", "El árbol, la voz, el sepulturero y el carcelero. No guardan un tesoro: guardan una puerta. Y la guardan por miedo.", "El camino del norte está abierto. Ojalá no lo estuviera.", 4, Four, "+1 CORAZÓN Y 2 PUNTOS DE HABILIDAD", s => { s.altarHearts++; s.altarPoints += 2; s.RecalcHP(false); }, Here, Next);
            yield return Q("mar", "LA ORILLA", "DERROTA AL LEVIATÁN EN EL MAR DE OSCURIDAD.", "Los marineros buscaban una orilla. Llevaban once años navegando sobre ella.", "El mar está quieto. Ya puede dormir.", 1, s => F(s, "boss_V_M"), "6 MINERALES ABISMALES Y 1000 MONEDAS", s => { s.Give("mineral_abismal", 6); s.coins += 1000; }, Here, s => In('M'));
            yield return Q("nadie", "EL NOMBRE DE NADIE", "ENTRA EN EL NÚCLEO DEL VACÍO Y ENFRÉNTATE A QUIEN HAY DENTRO.", "Diez reyes juraron no morir. Alguien tuvo que morir por ellos, una vez tras otra, hasta que se gastó su nombre. Lo llaman Nadie. Nadie os espera.", "Nadie ha muerto. Por fin, para siempre. Y tú vuelves a casa sabiendo cómo se llamaba.", 1, s => F(s, VoidDimension.FinalFlag), "+2 CORAZONES Y 5000 MONEDAS", s => { s.altarHearts += 2; s.coins += 5000; s.RecalcHP(false); }, s => Here(s) && Four(s) == 4, s => In('N'));
        }
    }
}
