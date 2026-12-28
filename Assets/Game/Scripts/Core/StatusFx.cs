using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>One harmful status (2026-12-07): how often it hurts, how much, and what else it does to the hero.</summary>
    public class StatusDef
    {
        public string id, name;
        public Color color;
        public float tick = 1f;          // seconds between ticks
        public int dmg = 1;              // damage per tick
        public bool lethal;              // false: never the killing blow (leaves you at 1)
        public float speed = 1f;         // movement factor
        public float heal = 1f;          // healing factor
        public float regen = 1f;         // stamina regeneration factor
        public float damage = 1f;        // the hero's damage factor
        public int armor;                // armour lost
        public float dark;               // screen darkness 0..1
        public int glyph;                // StatusArt glyph
    }

    /// <summary>Damage-over-time statuses besides poison and fire (2026-12-07): bleeding, frostbite, shock, curse, plague,
    /// corrosion, rot, fever, darkness, laceration, suffocation, arcane burn, venom, weakness and petrification, plus
    /// hypothermia (the cold) and starvation (hunger). Enemies inflict them by kind; healing items cure them.
    /// Several can run at once on the same body; each one has its own clock.</summary>
    public class StatusFx : MonoBehaviour
    {
        static StatusDef D(string id, string name, Color c, int glyph, float tick, int dmg) =>
            new StatusDef { id = id, name = name, color = c, glyph = glyph, tick = tick, dmg = dmg };

        public static readonly StatusDef[] All =
        {
            Set(D("hemorragia", "Hemorragia", new Color(0.9f, 0.12f, 0.15f), 0, 1.6f, 1)),
            Set(D("congelacion", "Congelación", new Color(0.55f, 0.85f, 1f), 1, 2f, 1), speed: 0.85f),
            Set(D("electrocutado", "Electrocutado", new Color(1f, 0.92f, 0.3f), 2, 1.8f, 1)),
            Set(D("maldicion", "Maldición", new Color(0.7f, 0.35f, 0.95f), 3, 2.4f, 1), heal: 0.5f),
            Set(D("peste", "Peste", new Color(0.62f, 0.7f, 0.25f), 4, 2.2f, 1), regen: 0.75f),
            Set(D("corrosion", "Corrosión", new Color(0.55f, 1f, 0.2f), 5, 2f, 1), armor: 1),
            Set(D("putrefaccion", "Putrefacción", new Color(0.55f, 0.4f, 0.25f), 6, 2.4f, 1), heal: 0.75f),
            Set(D("fiebre", "Fiebre", new Color(1f, 0.55f, 0.25f), 7, 2.4f, 1), regen: 0.8f),
            Set(D("oscuridad", "Oscuridad", new Color(0.35f, 0.3f, 0.5f), 8, 2.6f, 1), dark: 0.45f),
            Set(D("laceracion", "Laceración", new Color(0.85f, 0.25f, 0.4f), 9, 2.4f, 1)),
            Set(D("asfixia", "Asfixia", new Color(0.6f, 0.65f, 0.75f), 10, 2f, 1)),
            Set(D("quemadura_arcana", "Quemadura arcana", new Color(0.35f, 0.95f, 1f), 11, 1.8f, 1)),
            Set(D("ponzona", "Ponzoña", new Color(0.25f, 0.6f, 0.2f), 12, 2f, 1)),
            Set(D("debilidad", "Debilidad", new Color(0.75f, 0.7f, 0.6f), 13, 2.6f, 1), damage: 0.9f),
            Set(D("petrificacion", "Petrificación", new Color(0.62f, 0.6f, 0.55f), 14, 2.8f, 1), speed: 0.75f),
            // from the world, not from enemies
            Set(D("hipotermia", "Hipotermia", new Color(0.75f, 0.9f, 1f), 15, 2f, 1), lethal: true, speed: 0.75f, regen: 0.6f),
            Set(D("inanicion", "Inanición", new Color(0.85f, 0.7f, 0.35f), 16, 4f, 1), lethal: true, regen: 0.5f),
        };

        static StatusDef Set(StatusDef d, bool lethal = false, float speed = 1f, float heal = 1f, float regen = 1f, float damage = 1f, int armor = 0, float dark = 0f)
        {
            d.lethal = lethal; d.speed = speed; d.heal = heal; d.regen = regen; d.damage = damage; d.armor = armor; d.dark = dark;
            return d;
        }

        static Dictionary<string, StatusDef> _byId;
        public static StatusDef Get(string id)
        {
            if (_byId == null) { _byId = new Dictionary<string, StatusDef>(); foreach (var d in All) _byId[d.id] = d; }
            return id != null && _byId.TryGetValue(id, out var r) ? r : null;
        }

        class Active { public StatusDef def; public float until, next, total; public int ticks; }
        readonly List<Active> _on = new List<Active>();
        Health _h;

        // ---------------------------------------------------------------- the hero's modifiers (read by movement, healing...)
        static StatusFx _player;
        static readonly List<(StatusDef def, float left, float total)> _shown = new List<(StatusDef, float, float)>();
        /// <summary>What the death screen says killed you, while a status tick is being dealt.</summary>
        public static string Cause;

        public static float SpeedMul => HellDimension.PaceMul * VoidDimension.PaceMul * Mul(d => d.speed) * Illness.Mul(d => d.speed);
        public static float HealMul => Mul(d => d.heal) * Illness.Mul(d => d.heal);
        public static float RegenMul => HellDimension.BreathMul * Mul(d => d.regen) * Illness.Mul(d => d.regen);
        public static float DamageMul => Mul(d => d.damage) * Illness.Mul(d => d.damage);
        public static int ArmorLoss { get { int a = Illness.Armor; if (Live(out var p)) foreach (var x in p._on) a += x.def.armor; return a; } }
        public static float Darkness { get { float a = Illness.Dark; if (Live(out var p)) foreach (var x in p._on) a = Mathf.Max(a, x.def.dark); return a; } }

        static bool Live(out StatusFx p)
        {
            p = _player;
            return p != null && p.enabled && p._on.Count > 0 && p._h != null && !p._h.IsDead;
        }

        static float Mul(System.Func<StatusDef, float> f)
        {
            if (!Live(out var p)) return 1f;
            float m = 1f;
            foreach (var x in p._on) m *= f(x.def);
            return m;
        }

        /// <summary>The hero's active statuses (def, seconds left, total), for the HUD.</summary>
        public static List<(StatusDef def, float left, float total)> Shown()
        {
            _shown.Clear();
            if (Live(out var p))
                foreach (var x in p._on) _shown.Add((x.def, Mathf.Max(0f, x.until - Time.time), x.total));
            Illness.Show(_shown);
            return _shown;
        }

        public static bool Has(Health h, string id)
        {
            if (h == null || !h.TryGetComponent<StatusFx>(out var s)) return false;
            foreach (var x in s._on) if (x.def.id == id) return true;
            return false;
        }

        // ---------------------------------------------------------------- apply / cure
        /// <summary>Gives h the status for (at least) seconds. quiet: no popup (statuses kept up every frame, like the cold).</summary>
        public static void Apply(Health h, string id, float seconds, bool quiet = false)
        {
            var def = Get(id);
            if (h == null || h.IsDead || def == null) return;
            bool world = id == "hipotermia" || id == "inanicion";
            if (h.team == Team.Player && !world && GameManager.State != null)
            {
                if (GameManager.State.Skill("antidote")) seconds *= 0.5f;          // skill: Sangre fría
                seconds *= 1f - GameManager.State.StatusResist;                    // Voluntad
            }
            var s = h.GetComponent<StatusFx>();
            if (s == null) s = h.gameObject.AddComponent<StatusFx>();
            s.enabled = true;
            if (h.team == Team.Player) _player = s;
            foreach (var x in s._on)
                if (x.def == def)
                {
                    float until = Mathf.Max(x.until, Time.time + seconds);
                    x.total = Mathf.Max(x.total, until - Time.time);
                    x.until = until;
                    return;
                }
            s._on.Add(new Active { def = def, until = Time.time + seconds, next = Time.time + def.tick, total = seconds });
            if (!quiet && h.team == Team.Player)
                UIRoot.Popup((Vector2)h.transform.position + Vector2.up * 1.5f, def.name.ToUpperInvariant(), def.color);
        }

        public static void Cure(Health h, string id)
        {
            if (h == null || !h.TryGetComponent<StatusFx>(out var s)) return;
            s._on.RemoveAll(x => x.def.id == id);
        }

        /// <summary>What a healing item cures: a bandage stops the bleeding, an ointment soothes the skin, medicine and
        /// the elixir cure every illness (never the cold or the hunger: for those you need warmth and food).</summary>
        public static void CureWith(Health h, string item)
        {
            if (h == null || !h.TryGetComponent<StatusFx>(out var s) || s._on.Count == 0) return;
            int before = s._on.Count;
            s._on.RemoveAll(x =>
            {
                string id = x.def.id;
                if (id == "hipotermia" || id == "inanicion") return false;
                switch (item)
                {
                    case "venda": return id == "hemorragia" || id == "laceracion";
                    case "unguento": return id == "hemorragia" || id == "laceracion" || id == "corrosion" || id == "congelacion" || id == "quemadura_arcana";
                    case "medicina": case "elixir": return true;
                }
                return false;
            });
            if (s._on.Count < before && h.team == Team.Player)
                UIRoot.Popup((Vector2)h.transform.position + Vector2.up * 1.5f, "CURADO", new Color(0.7f, 1f, 0.6f));
        }

        /// <summary>Rolling with a laceration tears it open.</summary>
        public static void PlayerRolled()
        {
            if (!Live(out var p)) return;
            foreach (var x in p._on)
                if (x.def.id == "laceracion") { p.Hurt(x.def, 1); return; }
        }

        // ---------------------------------------------------------------- what the enemies inflict
        /// <summary>A blow from an enemy may leave a status, by the kind of creature (and frost by its element).</summary>
        public static void FromHit(Health victim, DamageInfo info)
        {
            if (victim == null || victim.IsDead || info.dot || info.source != Team.Enemy) return;
            Illness.FromHit(victim, info);
            var foe = info.attacker ? info.attacker.GetComponentInParent<EnemyController>() : null;
            string id = info.element == Element.Frost ? "congelacion" : foe != null ? ForEnemy(foe.typeId) : null;
            if (id == null) return;
            // gentle (2026-12-07): a blow rarely leaves one, never two in a row, and one at a time at most
            if (Time.time < _nextFromHit || CountOf(victim) >= 1) return;
            float chance = foe != null && foe.isBoss ? 0.14f : 0.07f;
            if (Random.value > chance) return;
            _nextFromHit = Time.time + 12f;
            Apply(victim, id, foe != null && foe.isBoss ? 6f : 4.5f);
        }

        static float _nextFromHit;

        /// <summary>How many statuses from enemies h has now (the cold and hunger don't count).</summary>
        static int CountOf(Health h)
        {
            if (h == null || !h.TryGetComponent<StatusFx>(out var s)) return 0;
            int n = 0;
            foreach (var x in s._on) if (x.def.id != "hipotermia" && x.def.id != "inanicion") n++;
            return n;
        }

        static readonly (string key, string status)[] ByType =
        {
            ("Colossus", "petrificacion"), ("Golem", "petrificacion"), ("Minotaur", "petrificacion"),
            ("LichSoul", "maldicion"), ("Lich", "quemadura_arcana"), ("Summoner", "maldicion"), ("Invocador", "maldicion"),
            ("Shaman", "maldicion"), ("Devil", "maldicion"), ("Priest", "peste"),
            ("Wraith", "oscuridad"), ("Shade", "oscuridad"), ("Wisp", "oscuridad"), ("Espectro", "oscuridad"), ("Eye", "oscuridad"), ("Reaper", "oscuridad"),
            ("Slime", "corrosion"), ("Toxic", "corrosion"),
            ("Blood", "putrefaccion"), ("Bat", "fiebre"), ("Rat", "peste"), ("Zombie", "peste"),
            ("Imp", "electrocutado"), ("Demon", "debilidad"),
            ("Slug", "asfixia"), ("Skull", "asfixia"),
            ("Spider", "ponzona"), ("Snake", "ponzona"), ("Scorpion", "ponzona"), ("Swamp", "ponzona"),
            ("Frost", "congelacion"), ("Ice", "congelacion"),
            ("Wolf", "laceracion"), ("Werewolf", "laceracion"), ("Boar", "laceracion"), ("Goblin", "laceracion"), ("Rider", "laceracion"),
            ("Skeleton", "hemorragia"), ("Knight", "hemorragia"), ("Spear", "hemorragia"), ("Samurai", "hemorragia"),
            ("Guard", "hemorragia"), ("Archer", "hemorragia"), ("Orc", "hemorragia"),
        };

        static string ForEnemy(string type)
        {
            if (string.IsNullOrEmpty(type)) return null; if (JefeDB.Get(type) is JefeDB.Row j) return j.illness == "" ? null : j.illness; if (BeastDB.Get(type) is BeastDB.Row b) return b.illness == "" ? null : b.illness;
            foreach (var (key, status) in ByType) if (type.Contains(key)) return status;
            return null;
        }

        // ---------------------------------------------------------------- ticking
        void Awake() { _h = GetComponent<Health>(); }

        void Update()
        {
            if (_h == null || _h.IsDead) { _on.Clear(); enabled = false; return; }
            if (GameManager.Paused) return;
            float now = Time.time;
            for (int i = _on.Count - 1; i >= 0; i--)
            {
                var x = _on[i];
                if (now >= x.until) { _on.RemoveAt(i); continue; }
                if (now < x.next) continue;
                x.next = now + x.def.tick;
                x.ticks++;
                int dmg = x.def.dmg;
                if (x.def.id == "asfixia") dmg = Mathf.Min(2, 1 + x.ticks / 4);                       // it gets worse
                Side(x);
                Hurt(x.def, dmg);
                if (_h == null || _h.IsDead) return;
            }
            if (_on.Count == 0) enabled = false;
        }

        /// <summary>What each status does on its tick besides hurting.</summary>
        void Side(Active x)
        {
            if (_h.team != Team.Player) return;
            var p = PlayerController.Current;
            if (p == null) return;
            switch (x.def.id)
            {
                case "electrocutado": if (Random.value < 0.2f) p.Stun(0.3f); break;
                case "fiebre": p.DrainStamina(5f); break;
                case "quemadura_arcana":
                    var s = GameManager.State;
                    if (s != null && s.UsesMana) s.Mana -= 3; else p.DrainStamina(4f);
                    break;
            }
        }

        void Hurt(StatusDef def, int dmg)
        {
            int amount = def.lethal ? dmg : Mathf.Min(dmg, _h.hp - 1);
            if (amount <= 0) return;
            var info = new DamageInfo
            {
                amount = amount, element = Element.None, dot = true,
                source = _h.team == Team.Player ? Team.Enemy : Team.Player, direction = Vector2.zero,
            };
            Cause = def.name.ToUpperInvariant();
            bool hit = _h.Damage(info);
            Cause = null;
            if (!hit) return;
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 1.1f, amount.ToString(), def.color);
            if (Random.value < 0.5f)
                Fx.Spawn(def.id == "hemorragia" || def.id == "laceracion" ? FxKind.Blood : FxKind.Sparkle,
                    (Vector2)transform.position + Random.insideUnitCircle * 0.25f + Vector2.up * 0.5f, 120, 16f);
        }
    }
}
