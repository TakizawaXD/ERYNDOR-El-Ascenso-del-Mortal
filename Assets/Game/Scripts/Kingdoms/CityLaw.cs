using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The law of the capitals (2026-12-29): inside the walls weapons are carried on the back. Whoever walks in with a weapon out is
    /// warned; the third time a guard comes over, strikes once and says why. Raising a hand against a guard sets the knights on you and
    /// closes the city; killing them weighs on your name (karma) and the other capitals are told. The way back is a fine at the gate
    /// and an audience with the crown. How they fight is CitySquad. Everything lasting is in RealmState and PlayerState.karma.</summary>
    public class CityLaw : MonoBehaviour
    {
        public const int Patience = 3, Infamous = 50; const float Grace = 9f;
        /// <summary>Tests drive the hero by hand: the law only looks at them when they ask for it.</summary>
        public static bool Watch; static bool Asleep => GameInput.Source is VirtualInput && !Watch;
        public static CityLaw I { get; private set; }
        static PlayerState S => GameManager.State; static PlayerController P => PlayerController.Current;

        Realms.Def _d; PlayerController _hero; float _out, _next, _more, _calmAt, _blowUntil; bool _was, _asked; Walker _sent; Vector2 _sentHome; int _called; bool _told; CitySquad _squad; public CitySquad Squad => _squad;
        readonly List<Walker> _knights = new List<Walker>(); static readonly HashSet<string> _fallen = new HashSet<string>(); static int _fallenDay = -1;
        public bool Hunting { get; private set; } public Walker Sent => _sent; public IReadOnlyList<Walker> Knights => _knights;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (FindAnyObjectByType<CityLaw>() != null) return; var g = new GameObject("CityLaw"); DontDestroyOnLoad(g); g.AddComponent<CityLaw>(); }
        void Awake() { I = this; _squad = gameObject.AddComponent<CitySquad>(); }

        // ------------------------------------------------------------ what a kingdom thinks of you
        public static int Fine(Realms.Def d) { var r = Realms.Of(d.id); return 150 + S.level * 15 + r.killed * (120 + S.level * 10); }
        /// <summary>The gates are closed: banned here, or so infamous that nobody wants you in.</summary>
        public static bool Closed(Realms.Def d) { var r = Realms.Of(d.id); return !r.pass && (r.banned || S.karma >= Infamous && r.wary); }
        /// <summary>How many times they let it go: a city that has been told about you is less patient.</summary>
        public static int Limit(Realms.Def d) => Realms.Of(d.id).wary ? Patience - 1 : Patience;
        public static string Name(int karma) => karma <= 0 ? "Limpio" : karma < 20 ? "Manchado" : karma < Infamous ? "Buscado" : "Infame";
        public static bool Fallen(string realm, int post) => _fallenDay == S.day && _fallen.Contains(realm + post);

        // ------------------------------------------------------------ every frame
        void Update()
        {
            var p = P; if (p == null || S == null || GameManager.Transitioning) return;
            if (GameInput.Sheathe && !GameManager.Paused && !GameManager.InputBlocked && !WorldUI.PanelOpen && !UIRoot.DialogOpen && !p.health.IsDead && !Fishing.Active) { if (p.Sheathed) p.Unsheathe(); else p.Sheathe(); }
            if (Asleep || GameManager.Paused || p.health.IsDead) { if (p.health.IsDead) Peace(); return; }
            if (_hero != p) { _hero = p; Peace(); _d = null; }      // another hero, another game
            var d = RealmCity.PlayerInside ? RealmCity.Here : null; if (d != _d) { Peace(); _d = d; _out = 0; _was = p.Sheathed; _asked = _told = false; if (d != null) Enter(d); }
            if (d == null || RealmCity.I == null || RealmCity.I.def != d) return;
            if (Hunting) { Hunt(d); return; }
            if (Closed(d)) { Turn(d); return; }
            if (Time.time >= _next) { _next = Time.time + 0.5f; Bodies(); }
            Weapons(d, p); Blow(p);
        }

        void Enter(Realms.Def d)
        {
            var r = Realms.Of(d.id); if (Closed(d)) return; if (r.lawDay != S.day) { r.lawDay = S.day; r.drawn = 0; }
            if (r.wary && !r.pass) Guard(14f)?.Say("Han llegado cartas sobre ti. Un paso en falso y se acabó.", 3.4f);
        }

        /// <summary>Somebody must fight in the streets (a siege, a tourney, thieves, beasts): then the weapon is welcome.</summary>
        static bool Excused(PlayerController p)
        {
            if (Court.Siege || Court.Fighting || Fishing.Active || Mount.Riding) return true; if (Interior.Current != null && Guard(12f) == null) return true; Vector2 me = p.transform.position;
            foreach (var e in EnemyController.Active) if (e != null && !e.ally && e.health != null && !e.health.IsDead && ((Vector2)e.transform.position - me).sqrMagnitude < 196f) return true; return false;
        }

        void Weapons(Realms.Def d, PlayerController p)
        {
            bool away = p.Sheathed; bool drew = _was && !away; _was = away; if (away || Excused(p) || !HeroSkin.CanBare(S.Look)) { _out = 0; return; }
            if (_sent != null) return; if (_out <= 0) { _out = Time.time; if (!drew) { Notice("Guarda el arma: en la ciudad va a la espalda", d); return; } }
            if (drew || Time.time > _out + Grace) { _out = Time.time; Strike(d); }
        }
        void Strike(Realms.Def d)
        {
            var r = Realms.Of(d.id); r.drawn++; int left = Limit(d) - r.drawn; if (left > 0) { Notice(left == 1 ? "Último aviso: guarda el arma" : "Aviso de la guardia: guarda el arma", d, left == 1 ? "Última vez que te lo digo. Guárdala." : "¡Eh! El arma, a la espalda."); return; }
            r.drawn = 0; if (_told) { Guard(12f)?.Say("Se acabó la paciencia. ¡A por él!", 2.4f); Outlaw(d, "La guardia va a por ti: "); return; } _told = true; Send(d);
        }
        /// <summary>The nearest guard says it aloud; only when there is none, a small line on the screen.</summary>
        static void Notice(string text, Realms.Def d, string say = "Aquí las armas van guardadas.") { string key = TouchControls.Active ? "" : " (4)"; Sfx.Play("error", 0.35f); var g = Guard(7f); if (g) g.Say(say + key, 3f); else UIRoot.Toast(text + key, 2.6f); }

        // ------------------------------------------------------------ the soldier who comes over
        void Send(Realms.Def d)
        {
            var w = Guard(16f) ?? Knight(d, 6f, 9f); if (w == null) return; _sent = w; _sentHome = w.home; _blowUntil = Time.time + 12f; w.busy = w.law = true; w.Goal = null; w.follow = P.transform; w.followGap = 0.95f; Body(w); w.Say("¡Tú! ¡Quieto ahí!", 2f);
        }
        void Blow(PlayerController p)
        {
            var w = _sent; if (w == null) return; if (!w || !w.gameObject.activeSelf) { _sent = null; return; }
            if (Time.time > _blowUntil) { Back(w); return; } if (!w.Near(1.35f)) return;
            w.Point(p.transform.position); w.Swing(); Sfx.PlayAt("swing", w.transform.position, 0.6f); int hurt = Mathf.Min(p.health.hp - 1, Mathf.Max(1, Mathf.RoundToInt(p.health.maxHP * 0.08f)));
            if (hurt > 0) p.health.Damage(new DamageInfo { amount = hurt, knockback = 5f, source = Team.Neutral, direction = ((Vector2)(p.transform.position - w.transform.position)).normalized, attacker = w.transform });
            w.Say("¡Que la guardes! No te lo repito.", 3.2f); Blows++; _out = Time.time + 2f; Back(w);
        }
        public int Blows { get; private set; }
        void Back(Walker w) { _sent = null; if (!w) return; w.law = false; w.busy = false; w.follow = null; w.home = _sentHome; w.Goal = _sentHome; if (_knights.Contains(w)) { _knights.Remove(w); StartCoroutine(Leave(w)); } }
        System.Collections.IEnumerator Leave(Walker w) { float t = Time.time + 14f; while (w && w.gameObject.activeSelf && Time.time < t && Walker.OnScreen(w.transform.position)) yield return null; if (w && !w.law) w.Return(); }

        // ------------------------------------------------------------ guards one can hurt
        static IEnumerable<(Walker w, int post)> Guards() { var c = RealmCity.I; if (c == null) yield break; for (int i = 0; i < c.posts.Count; i++) { var q = c.posts[i]; if (q.w && q.w.gameObject.activeSelf && IsGuard(q.kind)) yield return (q.w, q.i); } }
        static Walker Guard(float r) { var p = P; if (p == null) return null; Walker best = null; float b = r * r; foreach (var (w, _) in Guards()) { if (w.Down) continue; float k = ((Vector2)(w.transform.position - p.transform.position)).sqrMagnitude; if (k < b) { b = k; best = w; } } return best; }
        void Bodies() { foreach (var (w, _) in Guards()) if (w.Near(9f)) Body(w); foreach (var q in RealmCity.I.posts) if (q.w && q.w.gameObject.activeSelf && !q.w.Down && q.w.Near(5f)) Body(q.w).guard = IsGuard(q.kind); }
        static bool IsGuard(string kind) => kind.StartsWith("guardia") || kind is "patrulla" or "soldado";
        static GuardBody Body(Walker w) { var b = w.GetComponentInChildren<GuardBody>(); return b ? b : GuardBody.Put(w); }
        /// <summary>A knight in the colours of the kingdom, arriving from around the corner.</summary>
        Walker Knight(Realms.Def d, float near, float far, string look = null, string title = "Caballero")
        {
            Vector2 me = P.transform.position; var body = look != null ? Looks.All.Find(x => x.name == look) : null; for (int k = 0; k < 30; k++)
            {
                Vector2 q = me + (Vector2)(Quaternion.Euler(0, 0, Random.value * 360f) * Vector2.right) * Random.Range(near, far); if (!Walker.Open(q) || Interior.At(q) != Interior.At(me) || k < 20 && Walker.OnScreen(q, 0f) || !Walker.ClearWay(q, me) && k < 25) continue;
                var w = Walker.Rent(body ?? RealmUniform.Knight(7 + _called), q, title, "ley"); if (w == null) return null; _called++; w.Uniform(d.id); GuardSoul.Enlist(w, d.id, 9000 + _called, null, title); _knights.Add(w); Body(w); return w;
            }
            return null;
        }

        /// <summary>The hero has hit a guard. The first stray blow is let pass; not when the guard was already facing you.</summary>
        public bool Struck(Walker w)
        {
            if (_d == null || Asleep || Excused(P)) return false; var b = w.GetComponentInChildren<GuardBody>(); bool guard = !b || b.guard; if (Hunting) return guard; if (_sent == null && !_asked) { _asked = true; w.Say(guard ? "¡Cuidado con eso! Otra más y llamo a los caballeros." : "¡Eh! ¡Mira dónde das!", 3f); return false; }
            if (!guard) w.Say("¡Socorro! ¡Guardias!", 2f); Outlaw(_d, guard ? "Has atacado a la guardia: " : "Has atacado a la gente: "); return guard;
        }
        void Outlaw(Realms.Def d, string why)
        {
            var r = Realms.Of(d.id); if (_sent) { _sent.law = _sent.busy = false; _sent.follow = null; _sent = null; } Hunting = true; _squad.Muster(); _more = Time.time + 1.2f; _calmAt = Time.time + 6f; _called = 0; r.banned = true; r.pass = false; Realms.Please(d, -12, false); Sfx.Play("bell", 0.9f);
            foreach (var q in RealmCity.I.posts) if (q.w && !IsGuard(q.kind) && q.w.Near(12f)) q.w.Scare(P.transform.position, 7f);
            UIRoot.Toast(why + d.name + " te cierra sus puertas", 3.2f); var g = Guard(12f); if (g) g.Say("¡A las armas! ¡A mí los caballeros!", 2.6f); GameManager.AutoSave();
        }
        public const int Squadron = 9, Muster = 16, Swords = 6; int Blades => _squad.Count(CitySquad.Role.Wall) + _squad.Count(CitySquad.Role.Flank);
        /// <summary>Who comes next: a healer first, then bows and blades, so that the squad always has all its trades.</summary>
        string NextLook() => _squad.Count(CitySquad.Role.Healer) < (_called < 8 ? 1 : 2) ? "HeroPriestess" : _squad.Count(CitySquad.Role.Archer) < 2 ? "HeroRanger" : null;
        void Hunt(Realms.Def d)
        {
            var p = P; _squad.Think(); if (Time.time < _next) return; _next = Time.time + 0.3f; bool close = false;
            foreach (var w in Guards().Select(x => x.w).Concat(_knights).ToList())
            {
                if (!w || w.Down || !w.gameObject.activeSelf) continue; if (!w.Near(w.prey ? 22f : 14f)) { if (w.prey) { w.prey = null; w.orders = null; } continue; }
                if (!w.prey && Blades < Swords) _squad.Join(w, Body(w).health); if (w.prey && w.Near(13f)) close = true;
            }
            _knights.RemoveAll(w => !w || !w.gameObject.activeSelf);
            string look = NextLook(); if (_squad.Men.Count < Squadron && _called < Muster && Time.time > _more && (look != null || Blades < Swords))
            {
                _more = Time.time + 1.6f; var w = Knight(d, 7f, 11f, look, look == "HeroPriestess" ? "Sanadora" : look == "HeroRanger" ? "Arquera" : "Caballero"); if (w) { _squad.Join(w, Body(w).health); if (look == null) w.Say("¡Por " + d.name + "!", 1.6f); }
            }
            if (close) _calmAt = Time.time + 8f; else if (Time.time > _calmAt) Peace();
        }
        /// <summary>The hunt is over: everybody back to their place.</summary>
        void Peace()
        {
            Hunting = false; _squad.Disband(); if (_sent) Back(_sent); foreach (var (w, _) in Guards()) if (w.prey) { w.prey = null; w.Goal = w.home; } foreach (var w in _knights.ToArray()) if (w) { w.prey = null; if (!w.Down) StartCoroutine(Leave(w)); } _knights.Clear();
        }

        /// <summary>A guard has died by the hero's hand.</summary>
        public void Killed(Walker w)
        {
            var d = _d ?? Realms.Get(w.Realm); if (d == null) return; var r = Realms.Of(d.id); r.killed++; r.banned = true; r.pass = false; S.karma += 10; if (_fallenDay != S.day) { _fallenDay = S.day; _fallen.Clear(); } foreach (var (g, i) in Guards()) if (g == w) _fallen.Add(d.id + i);
            Realms.Please(d, -8, false); UIRoot.Toast($"Karma: {Name(S.karma).ToLowerInvariant()} ({S.karma})", 2.8f); if (!r.told) Letters(d, r); GameManager.AutoSave();
        }
        /// <summary>The other capitals are told that somebody dangerous walks the roads.</summary>
        static void Letters(Realms.Def d, RealmState r)
        {
            r.told = true; foreach (var o in Realms.All) { if (o == d) continue; var x = Realms.Of(o.id); x.wary = true; Realms.Please(o, -5, false); WorldSim.Tell(o.town, "corona", $"{d.name} avisa a todas las capitales: {S.DisplayName} ha matado a un guardia. Cuidado con esa persona."); }
            WorldSim.Tell(d.town, "corona", $"{S.DisplayName} no puede volver a {d.name} hasta pagar su multa y dar la cara ante la corona.");
        }

        // ------------------------------------------------------------ at the closed gate
        void Turn(Realms.Def d) { if (Interior.Current != null || GameManager.InputBlocked || WorldUI.PanelOpen || UIRoot.DialogOpen) return; RealmCity.Leave(); StartCoroutine(AtTheGate(d)); }
        System.Collections.IEnumerator AtTheGate(Realms.Def d) { yield return null; float t = Time.unscaledTime + 12f; while ((GameManager.Transitioning || RealmCity.PlayerInside) && Time.unscaledTime < t) yield return null; if (!RealmCity.PlayerInside && P != null && !P.health.IsDead) Gate(d); }
        /// <summary>What the guard at the gate says to somebody who may not come in.</summary>
        public static void Gate(Realms.Def d)
        {
            int cost = Fine(d); var r = Realms.Of(d.id); string why = r.banned ? r.killed > 0 ? $"Has matado a {(r.killed == 1 ? "uno de los nuestros" : r.killed + " de los nuestros")}." : "Te enfrentaste a la guardia." : "Las otras ciudades nos han escrito sobre ti.";
            WorldUI.Choice("Puerta de " + d.name, $"{why} No entras. Si quieres volver, paga la multa ({cost} monedas) y da la cara ante {Realms.RulerName(d)}.", new[] { $"Pagar {cost} monedas", "Marcharme" }, new Action[] { () => Pay(d), WorldUI.CloseAll });
        }
        public static bool Pay(Realms.Def d)
        {
            int cost = Fine(d); WorldUI.CloseAll(); if (S.coins < cost) { UIRoot.Toast($"Te faltan {cost - S.coins} monedas para la multa", 2.6f); return false; }
            var r = Realms.Of(d.id); S.coins -= cost; r.pass = true; r.treasury = Mathf.Min(100, r.treasury + 4); Sfx.Play("coin"); UIRoot.Toast("Multa pagada. Guarda el arma y habla con " + Realms.RulerName(d), 3.4f); GameManager.AutoSave(); return true;
        }
        /// <summary>The crown forgives: the ban is lifted, and the cities it wrote to are told so.</summary>
        public static void Pardon(Realms.Def d)
        {
            var r = Realms.Of(d.id); r.banned = r.pass = r.told = r.wary = false; r.killed = r.drawn = 0; S.karma = Mathf.Max(0, S.karma - 20); if (!Realms.All.Any(o => Realms.Of(o.id).told)) foreach (var o in Realms.All) Realms.Of(o.id).wary = false;
            WorldSim.Tell(d.town, "corona", $"{S.DisplayName} ha pagado su multa y la corona de {d.name} le perdona."); UIRoot.Toast(d.name + " te perdona. Karma: " + Name(S.karma).ToLowerInvariant(), 3f); Sfx.Jingle("discover"); GameManager.AutoSave();
        }
    }

    /// <summary>The body of a guard that can be hurt, on a child of its walker; it goes when the walker goes back to the pool.</summary>
    public class GuardBody : MonoBehaviour
    {
        public Walker w; public Health health; public bool guard = true; float _red;
        public static GuardBody Put(Walker w)
        {
            var g = new GameObject("Cuerpo"); g.transform.SetParent(w.transform, false); var c = g.AddComponent<CapsuleCollider2D>(); c.isTrigger = true; c.size = new Vector2(0.7f, 1.2f); c.offset = new Vector2(0, 0.6f); var h = g.AddComponent<Health>(); h.team = Team.Neutral; h.invulnerableAfterHit = 0.2f;
            var s = GameManager.State; h.Init(Mathf.Max(30, Mathf.Max(s.SwordDamage, Mathf.Max(s.ArrowDamage, s.MagicDamage)) * 7)); var b = g.AddComponent<GuardBody>(); b.w = w; b.health = h; h.filter = b.Filter; h.Damaged += b.Hurt; h.Died += b.Fall; return b;
        }
        DamageInfo Filter(DamageInfo d) { if (d.source != Team.Player || w.Down || CityLaw.I == null || !CityLaw.I.Struck(w)) d.amount = 0; else if (CityLaw.I.Squad.Shielded(w, d.attacker ? (Vector2)d.attacker.position : (Vector2)w.transform.position)) { d.amount = Mathf.Max(1, Mathf.RoundToInt(d.amount * 0.4f)); d.knockback = 0; Sfx.PlayAt("block", w.transform.position, 0.6f); } return d; }
        void Hurt(DamageInfo d) { CityLaw.I?.Squad.Hit(w); _red = Time.time + 0.12f; w.Tint(new Color(1f, 0.5f, 0.45f)); UIRoot.Popup((Vector2)w.transform.position + Vector2.up * 1.5f, d.amount.ToString(), Color.white); }
        void Update() { if (_red > 0 && Time.time > _red) { _red = 0; w.Tint(Color.white); } }
        void Fall() { CityLaw.I?.Killed(w); w.Drop(); }
        void OnDisable() { if (w) w.Rise(); Destroy(gameObject); }
    }
}
