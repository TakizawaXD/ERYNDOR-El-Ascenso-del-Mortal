using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A wild creature of the ecosystem (2026-12-25): it grazes, drinks, rests at night, shelters from storms, keeps to its
    /// herd and its young, and runs from what eats it. Wolves and foxes get hungry and hunt. No physics: a drawing with a mind, that
    /// can be hunted by the hero like any animal.</summary>
    public class Beast : MonoBehaviour
    {
        public static readonly List<Beast> Live = new List<Beast>();
        public string kind; public Transform leader; public Beast mother; public bool young; public float hunger = 50, thirst = 40;
        public string Doing { get; private set; } = "pasta"; public bool Dead { get; private set; }
        public bool Predator => kind == "lobo" || kind == "zorro";
        Sprite[] _idle, _walk; bool _left; SpriteRenderer _sr; Health _hp; Vector2 _goal, _vel, _fear; float _anim, _think, _fearUntil, _look, _restUntil, _size = 1f; Beast _prey;
        readonly Footprints.Walker _feet = new Footprints.Walker();
        public static int Hunts;                                                    // how many hunts have ended (tests)

        static (float walk, float run, int hp, string drop) Def(string k) => k == "ciervo" ? (0.9f, 4.6f, 7, "carne") : k == "conejo" ? (1f, 4f, 2, "carne") : k == "zorro" ? (1.2f, 3.9f, 5, "cuero") : k == "lobo" ? (1.3f, 4.3f, 10, "piel_lobo") : (0.8f, 2.2f, 4, "carne");

        public static Beast Make(string kind, Vector2 at, Transform root)
        {
            Sprite[] idle, walk; bool left = false;
            if (kind == "vaca" || kind == "oveja" || kind == "gallina")
            {
                string sp = kind == "vaca" ? "cow" : kind == "oveja" ? "sheep" : "chicken"; Animal src = null;
                foreach (var a in FindObjectsByType<Animal>(FindObjectsInactive.Include)) if (a.species == sp) { src = a; break; }
                if (src == null) return null; idle = src.idle; walk = src.walk; left = true;
            }
            else
            {
                var f = SouthLands.Art(kind == "conejo" ? "Living/conejo_anim_16x14" : kind == "zorro" || kind == "perro" ? $"Pets/{kind}_anim_24x24" : $"Living/{kind}_anim_48x40"); if (f.Length < 4) return null;
                idle = new[] { f[0], f[1] }; walk = f.Length > 5 ? new[] { f[2], f[3], f[4], f[5] } : new[] { f[2], f[3] };
            }
            var g = new GameObject("Beast_" + kind); g.transform.SetParent(root, false); g.transform.position = at;
            var b = g.AddComponent<Beast>(); b.kind = kind; b._idle = idle; b._walk = walk; b._left = left; b._goal = at;
            var s = new GameObject("Sprite"); s.transform.SetParent(g.transform, false); b._sr = s.AddComponent<SpriteRenderer>(); b._sr.sprite = idle[0]; b._sr.spriteSortPoint = SpriteSortPoint.Pivot;
            b._size = AnimalSize.Scale(kind); g.transform.localScale = Vector3.one * b._size;
            var c = g.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = 0.32f / b._size; c.offset = new Vector2(0, 0.3f / b._size);
            b._hp = g.AddComponent<Health>(); b._hp.team = Team.Neutral; b._hp.Init(Def(kind).hp); b._hp.Damaged += b.Hurt; b._hp.Died += b.Die;
            b.hunger = Random.Range(20f, 70f); b.thirst = Random.Range(10f, 60f); b._think = Time.time + Random.Range(0.2f, 2f); return b;
        }
        public void Young(Beast m) { young = true; mother = m; _size *= 0.62f; transform.localScale = Vector3.one * _size; }

        void OnEnable() { Live.Add(this); }
        void OnDisable() { Live.Remove(this); }

        void Update()
        {
            if (GameManager.Paused || Dead) return;
            Vector2 me = transform.position; float dt = Time.deltaTime; var d = Def(kind); hunger += dt * 0.5f; thirst += dt * 0.35f;
            if (Time.time > _look) { _look = Time.time + 0.3f; Senses(me); }
            float v = d.walk; Vector2 to;
            if (leader != null) { to = leader.position; if ((to - me).magnitude < 1.4f) to = me; else v = Mathf.Min(5f, d.walk * 2.4f + (to - me).magnitude * 0.4f); if ((to - me).magnitude > 14f) transform.position = (Vector2)leader.position + Vector2.left; Doing = "sigue"; }
            else if (Time.time < _fearUntil) { to = me + _fear * 3f; v = d.run; Doing = "huye"; }
            else if (_prey != null)
            {
                if (_prey.Dead || (_prey.transform.position - transform.position).sqrMagnitude > 130f) { _prey = null; return; }
                to = _prey.transform.position; v = d.run * 1.05f; Doing = "caza"; if ((to - me).sqrMagnitude < 0.35f) { _prey.Eaten(); _prey = null; hunger = 0; _restUntil = Time.time + 25f; Hunts++; Doing = "come"; to = me; }
            }
            else { if (Time.time > _think) Think(me); to = _goal; }
            Vector2 dir = to - me; bool moving = dir.magnitude > 0.18f && Time.time > (Doing == "duerme" || Doing == "come" ? _restUntil : 0);
            if (moving)
            {
                dir = dir.normalized;
                if (!Walker.Open(me + dir * 0.5f, 0.15f)) { Vector2 q = Vector2.zero; for (int i = 1; i <= 3 && q == Vector2.zero; i++) { Vector2 a = Quaternion.Euler(0, 0, 45f * i) * dir, b = Quaternion.Euler(0, 0, -45f * i) * dir; if (Walker.Open(me + a * 0.5f, 0.15f)) q = a; else if (Walker.Open(me + b * 0.5f, 0.15f)) q = b; } if (q == Vector2.zero) { _goal = me; moving = false; } dir = q; }
                transform.position = me + dir * v * dt; if (Mathf.Abs(dir.x) > 0.1f) _sr.flipX = _left ? dir.x > 0 : dir.x < 0; if (moving && kind != "conejo") Footprints.Walk(me, dir * v, _feet, 0.32f, 0.7f);
            }
            _anim += dt * (moving ? 5f + v * 1.6f : 1.4f); var fr = moving ? _walk : _idle; _sr.sprite = fr[(int)_anim % fr.Length];
        }

        void Senses(Vector2 me)
        {
            if (leader != null) return; var p = PlayerController.Current; float shy = kind == "ciervo" ? 5.5f : kind == "conejo" ? 4f : kind == "zorro" ? 4.5f : kind == "lobo" ? 2.6f : 0f;
            if (p != null && shy > 0) { Vector2 h = p.transform.position; if (!GameInput.Run) shy *= 0.6f; if ((h - me).sqrMagnitude < shy * shy) Flee(h, 1.8f); }
            if (Predator)
            {
                if (hunger > 60 && _prey == null && Time.time > _restUntil) { float best = 90f; foreach (var b in Live) { if (b == this || b.Predator || b.Dead || b.leader != null || kind == "zorro" && b.kind != "conejo") continue; float q = ((Vector2)b.transform.position - me).sqrMagnitude; if (q < best) { best = q; _prey = b; } } }
                return;
            }
            foreach (var b in Live) if (b.Predator && !b.Dead && ((Vector2)b.transform.position - me).sqrMagnitude < 22f && (b._prey != null || b.kind == "lobo")) { Flee(b.transform.position, 2f); break; }
            foreach (var e in EnemyController.Active) if (e != null && !e.health.IsDead && ((Vector2)e.transform.position - me).sqrMagnitude < 10f) { Flee(e.transform.position, 1.6f); break; }
        }
        /// <summary>One bolts and the whole herd goes with it.</summary>
        public void Flee(Vector2 from, float secs)
        {
            bool news = Time.time > _fearUntil; _fear = ((Vector2)transform.position - from).normalized; _fearUntil = Time.time + secs; _prey = null; if (!news) return;
            foreach (var b in Live) if (b != this && b.kind == kind && Time.time > b._fearUntil && (b.transform.position - transform.position).sqrMagnitude < 30f) { b._fear = (_fear + Random.insideUnitCircle * 0.3f).normalized; b._fearUntil = Time.time + secs; }
        }

        void Think(Vector2 me)
        {
            _think = Time.time + Random.Range(2.5f, 6f); var ws = WeatherSystem.Current;
            if (mother != null && !mother.Dead) { _goal = (Vector2)mother.transform.position + Random.insideUnitCircle * 0.9f; Doing = "con su madre"; return; }
            if (ws != null && ws.Weather == WeatherSystem.Sky.Storm) { if (Wilds.Shelter(me, out var s)) { _goal = s; Doing = "se refugia"; return; } }
            bool sleepy = DayNight.IsNight && !Predator; if (sleepy && Random.value < 0.8f) { _goal = me; Doing = "duerme"; _restUntil = Time.time + 6f; return; }
            if (thirst > 70 && Wilds.Water(me, out var w)) { _goal = w; Doing = "bebe"; if ((w - me).sqrMagnitude < 1f) { thirst = 0; Motes.Ring(me + Vector2.up * 0.1f, new Color(0.8f, 0.9f, 1f, 0.7f), 6, 0.5f, false); } return; }
            // graze near the others
            Vector2 c = Vector2.zero; int n = 0; foreach (var b in Live) if (b != this && b.kind == kind && !b.young && (b.transform.position - transform.position).sqrMagnitude < 100f) { c += (Vector2)b.transform.position; n++; }
            _goal = Random.value < 0.5f ? me : (n > 0 && Random.value < 0.6f ? c / n : me) + Random.insideUnitCircle * 3f; Doing = _goal == me ? "pasta" : "pasea"; if (Doing == "pasta") hunger = Mathf.Max(0, hunger - (Predator ? 0 : 20)); if (!Walker.Open(_goal, 0.15f)) _goal = me;
        }

        void Hurt(DamageInfo d) { Blood.Hit((Vector2)transform.position + Vector2.up * 0.3f, transform.position, d, Blood.Red, _hp.maxHP, _hp.IsDead); leader = null; Flee((Vector2)transform.position - d.direction, 3f); }
        void Die()
        {
            if (Dead) return; Dead = true; var loot = new List<Corpse.Loot> { new Corpse.Loot { kind = PickupKind.Material, id = Def(kind).drop, n = kind == "ciervo" ? 2 : 1 } }; if (kind == "ciervo") loot.Add(new Corpse.Loot { kind = PickupKind.Material, id = "cuero", n = 1 });
            if (Corpse.Leave(this, _sr, char.ToUpperInvariant(kind[0]) + kind.Substring(1), loot, null, false, true) == null) Pickup.DropMat(Def(kind).drop, transform.position, 1); Destroy(gameObject, 0.05f);
        }
        /// <summary>Caught by another animal: only the remains are left.</summary>
        void Eaten() { if (Dead) return; Dead = true; Blood.Hit((Vector2)transform.position + Vector2.up * 0.2f, transform.position, new DamageInfo { amount = 3, direction = Random.insideUnitCircle.normalized }, Blood.Red, 3, true); Corpse.Leave(this, _sr, "Restos", new List<Corpse.Loot> { new Corpse.Loot { kind = PickupKind.Material, id = "hueso", n = 1 } }, null, false, true); Destroy(gameObject, 0.05f); }
    }

    /// <summary>Which animals live around the hero (2026-12-25): herds chosen by region and season (they move with the year), a few
    /// predators behind them, made out of sight and forgotten far away. Fish shoals and birds on the ground complete it.</summary>
    public class Wilds : MonoBehaviour
    {
        static int Cap => GfxSettings.Weak ? 6 : 11; const float Far = 34f; float _next, _spawn; static readonly List<Vector2> _trees = new List<Vector2>();
        public static Wilds I { get; private set; }
        void Awake() { I = this; }

        void Update()
        {
            if (Time.time < _next || GameManager.Paused) return; _next = Time.time + 1f;
            if (!WorldSim.Outside) { if (!WorldSim.Awake_) Clear(); return; }
            Vector2 hero = PlayerController.Current.transform.position;
            for (int i = Beast.Live.Count - 1; i >= 0; i--) { var b = Beast.Live[i]; if (b.leader == null && b.transform.parent == transform && ((Vector2)b.transform.position - hero).sqrMagnitude > Far * Far) Destroy(b.gameObject); }
            if (Time.time < _spawn || Beast.Live.Count >= Cap || WorldSim.Here != null) return; _spawn = Time.time + Random.Range(6f, 15f);
            Herd(hero + Random.insideUnitCircle.normalized * Random.Range(17f, 24f), WorldInfo.Current);
        }

        /// <summary>The herds of a region change with the season: deer come down from the snow in winter and go back in spring.</summary>
        public static string KindFor(char r, Season s, float dice)
        {
            bool cold = r == 'e' || r == 'T' || r == '5' || r == '6', dead = r == 'd' || r == 'V' || r == 'g' || r == 'h' || r == '$' || r == '!' || r == '>' || r == '&' || r == '7';
            if (dead || r == 'f' || r == '8' || r == ')') return dice < 0.25f ? "zorro" : null;
            if (cold) return s == Season.Winter ? dice < 0.6f ? "lobo" : null : dice < 0.4f ? "lobo" : dice < 0.8f ? "ciervo" : "conejo";
            float deer = s == Season.Winter || s == Season.Autumn ? 0.45f : 0.3f; return dice < deer ? "ciervo" : dice < deer + 0.33f ? "conejo" : dice < deer + 0.45f ? "zorro" : dice < deer + 0.53f ? "lobo" : "conejo";
        }

        public int Herd(Vector2 at, WorldInfo wi, string kind = null)
        {
            if (!Roads.Clear(wi, at) || kind == null && Walker.OnScreen(at)) return 0; kind = kind ?? KindFor(wi.RegionAt(at), Seasons.Current, Random.value); if (kind == null) return 0;
            int n = kind == "ciervo" ? Random.Range(3, 6) : kind == "conejo" ? Random.Range(2, 5) : kind == "lobo" ? Random.Range(1, 4) : 1; Beast first = null; int made = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = at + Random.insideUnitCircle * 2.2f; if (!Walker.Open(p)) continue; var b = Beast.Make(kind, p, transform); if (b == null) return made; made++;
                if (first == null) first = b; else if (i == n - 1 && n > 2 && Seasons.Current != Season.Winter && kind != "lobo") b.Young(first);
            }
            return made;
        }

        /// <summary>The nearest bank to drink from.</summary>
        public static bool Water(Vector2 me, out Vector2 at)
        {
            var wi = WorldInfo.Current; at = me; for (int r = 1; r < 11; r++) for (int k = 0; k < 8; k++) { Vector2 q = me + (Vector2)(Quaternion.Euler(0, 0, k * 45f) * Vector2.right) * r; if (!wi.InShallows(q)) continue; Vector2 d = (q - me).normalized; for (int b = 1; b < 4; b++) if (wi.Walkable(q - d * b) && !wi.InShallows(q - d * b)) { at = q - d * b; return true; } }
            return false;
        }
        /// <summary>The foot of something big and solid (a tree, a rock) to wait out a storm.</summary>
        public static bool Shelter(Vector2 me, out Vector2 at)
        {
            at = me; float best = 200f; bool ok = false; foreach (var c in Physics2D.OverlapCircleAll(me, 9f)) { if (c.isTrigger || c.GetComponentInParent<Actor>() != null || c is UnityEngine.Tilemaps.TilemapCollider2D || c is CompositeCollider2D) continue; Vector2 q = (Vector2)c.bounds.center + Vector2.down * (c.bounds.extents.y + 0.45f); float d = (q - me).sqrMagnitude; if (d < best && Walker.Open(q)) { best = d; at = q; ok = true; } }
            return ok;
        }
        public void Clear() { foreach (var b in Beast.Live.ToArray()) if (b.transform.parent == transform) Destroy(b.gameObject); }
    }

    /// <summary>Your own animals (2026-12-25): lure one with grain and it stays by your base; it gives milk, eggs or wool each day if
    /// it is fed, and two of a kind, well fed, bring a young one.</summary>
    public class Herd : MonoBehaviour
    {
        public const int Max = 10; readonly List<(HerdAnimal a, Beast b)> _on = new List<(HerdAnimal, Beast)>(); float _next; static int _day = -1; WorldLife _life;
        public static string Gives(string k) => k == "vaca" ? "leche" : k == "oveja" ? "lana" : "huevo";
        static string Local(string species) => species == "cow" ? "vaca" : species == "sheep" ? "oveja" : species == "chicken" ? "gallina" : null;
        public int Shown => _on.Count;

        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 1f; if (!WorldSim.Awake_) { Clear(); return; } var l = WorldSim.Life; var s = GameManager.State;
            if (l != _life) { _life = l; Clear(); _day = s.day; } if (_day != s.day) { _day = s.day; Breed(l, s.day, Random.value); }
            bool near = HomeBase.Exists && WorldSim.Outside && ((Vector2)PlayerController.Current.transform.position - HomeBase.Center).sqrMagnitude < 30f * 30f; if (!near) { Clear(); return; }
            foreach (var a in l.herd) if (!_on.Exists(x => x.a == a))
            {
                var at = HomeBase.Center + Random.insideUnitCircle * 5f; for (int i = 0; i < 12 && !Walker.Open(at); i++) at = HomeBase.Center + Random.insideUnitCircle * 7f; if (!Walker.Open(at)) continue;
                var b = Beast.Make(a.kind, at, transform); if (b == null) continue; if (s.day - a.born < 2) b.Young(null); var aa = a; Spot.Add(b.gameObject, () => Tend(aa, b), 1.1f); _on.Add((a, b));
            }
            _on.RemoveAll(x => { if (x.b != null && !x.b.Dead) { if (((Vector2)x.b.transform.position - HomeBase.Center).magnitude > 11f) x.b.leader = Anchor; else if (((Vector2)x.b.transform.position - HomeBase.Center).magnitude < 6f) x.b.leader = null; return false; } l.herd.Remove(x.a); return true; });
        }
        Transform _anchor; Transform Anchor { get { if (_anchor == null) { _anchor = new GameObject("Corral").transform; _anchor.SetParent(transform, false); } _anchor.position = HomeBase.Center; return _anchor; } }

        static void Tend(HerdAnimal a, Beast b)
        {
            var s = GameManager.State; bool fed = s.day - a.fed < 1.5f, ripe = fed && a.taken != s.day && s.day - a.born >= 2; string give = Gives(a.kind);
            WorldUI.Choice(char.ToUpperInvariant(a.kind[0]) + a.kind.Substring(1), s.day - a.born < 2 ? "Es una cría. Crecerá en un par de días." : fed ? ripe ? "Está bien comida y tiene algo para ti." : "Está bien comida. Vuelve mañana." : $"Tiene hambre. (Trigo: {s.InBag("trigo")})",
                new[] { ripe ? "Recoger " + CraftDB.Get(give).name.ToLowerInvariant() : "Acariciar", "Dar trigo", "Soltarla", "Dejarla" }, new System.Action[]
                {
                    () => { WorldUI.CloseAll(); if (ripe) { a.taken = s.day; Pickup.GrantOrDrop(give, a.kind == "gallina" ? 2 : 1, b.transform.position); s.AddXpSafe(4); } else { UIRoot.Popup((Vector2)b.transform.position + Vector2.up, "♥", new Color(1f, 0.6f, 0.7f)); Sfx.PlayAt(Sfx.AnimalSound(a.kind == "vaca" ? "cow" : a.kind == "oveja" ? "sheep" : "chicken"), b.transform.position, 0.6f); } },
                    () => { WorldUI.CloseAll(); if (!s.Consume("trigo", 1, false)) { UIRoot.Toast("NO TIENES TRIGO", 1.6f); return; } a.fed = s.day + 1; UIRoot.Popup((Vector2)b.transform.position + Vector2.up, "♥", new Color(1f, 0.6f, 0.7f)); Sfx.Play("eat", 0.5f); },
                    () => { WorldUI.CloseAll(); WorldSim.Life.herd.Remove(a); b.leader = null; b.Flee(PlayerController.Current.transform.position, 4f); Destroy(b.gameObject, 8f); }, WorldUI.CloseAll,
                });
        }

        public static void Breed(WorldLife l, int day, float dice)
        {
            foreach (var k in new[] { "vaca", "oveja", "gallina" }) { int grown = 0; foreach (var a in l.herd) if (a.kind == k && day - a.born >= 2 && day - a.fed <= 1.5f) grown++; if (grown >= 2 && l.herd.Count < Max && dice < 0.4f) { l.herd.Add(new HerdAnimal { kind = k, born = day, fed = day, taken = -1 }); UIRoot.Toast($"HA NACIDO UNA CRÍA DE {k.ToUpperInvariant()} EN TU BASE", 2.6f); return; } }
        }

        /// <summary>E on a farm animal of the fields: its produce once a day, or grain to take it home.</summary>
        public static bool Can(Animal a) => !a.aggressive && Local(a.species) != null && !Beyond.Inside;
        public static void Use(Animal a)
        {
            var s = GameManager.State; string k = Local(a.species), give = Gives(k), key = $"dio_{a.HomeKey}_{s.day}"; bool ripe = !s.Has(key);
            WorldUI.Choice(char.ToUpperInvariant(k[0]) + k.Substring(1), ripe ? "Está tranquila. Puedes recoger lo que da." : "Ya dio lo suyo por hoy.", new[] { ripe ? "Recoger " + CraftDB.Get(give).name.ToLowerInvariant() : "Acariciar", HomeBase.Exists ? "Atraer con trigo (2)" : "Atraer (necesitas una base)", "Dejarla" }, new System.Action[]
            {
                () => { WorldUI.CloseAll(); if (ripe) { s.Set(key); Pickup.GrantOrDrop(give, 1, a.transform.position); } else UIRoot.Popup((Vector2)a.transform.position + Vector2.up, "♥", new Color(1f, 0.6f, 0.7f)); },
                () => { WorldUI.CloseAll(); var l = WorldSim.Life; if (!HomeBase.Exists) { UIRoot.Toast($"CONSTRUYE UNA BASE DE {HomeBase.Needed} PIEZAS PARA TENER ANIMALES", 2.4f); return; } if (l.herd.Count >= Max) { UIRoot.Toast("NO CABEN MÁS ANIMALES EN TU BASE", 2f); return; } if (s.InBag("trigo") < 2) { UIRoot.Toast("NECESITAS 2 DE TRIGO", 1.8f); return; } s.Consume("trigo", 2, false); l.herd.Add(new HerdAnimal { kind = k, born = s.day - 5, fed = s.day + 1, taken = s.day }); Destroy(a.gameObject); UIRoot.Toast($"LA {k.ToUpperInvariant()} SE VA CONTENTA HACIA TU BASE", 2.6f); GameManager.AutoSave(); },
                WorldUI.CloseAll,
            });
        }
        void Clear() { foreach (var x in _on) if (x.b != null) Destroy(x.b.gameObject); _on.Clear(); }
    }

    /// <summary>The E prompt of the farm animals (added by Animal).</summary>
    public class FarmAnimal : Interactable
    {
        Animal _a; void Awake() { _a = GetComponent<Animal>(); promptHeight = 1.4f; }
        public override float NearBias => 0.6f;
        public override bool CanInteract => _a != null && WorldSim.Awake_ && Herd.Can(_a);
        public override void Interact(PlayerController p) => Herd.Use(_a);
    }
}
