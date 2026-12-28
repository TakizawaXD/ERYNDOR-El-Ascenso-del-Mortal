using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Active skills of the skill tree (2026-11-30): the moves on the keys 1, 2 and 3.
    /// Every class has five of its own (SkillDB); each is one of a few shapes (Prim) with its numbers - dash, whirl, slam,
    /// volley, nova, zone, rain, aura, buff, heal, shield, blink, execute, leap - and the improvements the hero learned:
    /// an element (fire / frost / holy / venom), wider, longer, quicker, stronger, or leeching life.
    /// Damage comes from the hero's own attack (sword, arrows or magic) times the move's multiplier and rank.
    /// Buffs and shields are read by PlayerController (DamageMul, ArmorBonus, CritBonus, Absorb, FrenzyLeech).</summary>
    public partial class PlayerAbilities : MonoBehaviour
    {
        public static PlayerAbilities Current { get; private set; }

        PlayerController _p;
        PlayerState S => GameManager.State;
        readonly Dictionary<string, float> _ready = new Dictionary<string, float>();

        // ---- temporary effects of the buffs and shields
        float _buffUntil, _shieldUntil;
        string _buff = "";
        float _buffAmount;
        int _shieldHits;
        LightGlow _glow;

        public static float DamageMul => (Active("dmg") ? 1f + Current._buffAmount : Active("frenzy") ? 1f + Current._buffAmount : Active("guard") ? 1.15f : 1f) * BoonDamage * (1f + ProcFury) * StatusFx.DamageMul * ClassPassives.DamageMul;
        public static int ArmorBonus => (Active("guard") ? Mathf.RoundToInt(Current._buffAmount) : 0) + BoonArmor + ProcArmor - StatusFx.ArmorLoss;
        public static float CritBonus => (Active("focus") ? Current._buffAmount : 0f) + BoonCrit;
        public static bool FrenzyLeech => Active("frenzy");
        static bool Active(string b) => Current != null && Current._buff == b && Time.time < Current._buffUntil;

        /// <summary>A shield (Égida, Escudo de fe) eats this blow.</summary>
        public static bool Absorb()
        {
            var c = Current;
            if (c == null || c._shieldHits <= 0 || Time.time > c._shieldUntil) return false;
            c._shieldHits--;
            WeaponFx.Spark(c._p.Body, new Color(1f, 0.9f, 0.5f));
            UIRoot.Popup(c._p.Body + Vector2.up * 0.7f, c._shieldHits > 0 ? "ESCUDO " + c._shieldHits : "ESCUDO ROTO", UIRoot.Gold);
            Sfx.Play("parry", 0.7f); c.Answer();
            return true;
        }

        void Awake() { _p = GetComponent<PlayerController>(); Current = this; }
        void OnEnable() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; }

        void Update()
        {
            if (_glow != null && Time.time > Mathf.Max(_buffUntil, _shieldUntil)) { Destroy(_glow.gameObject); _glow = null; }
            ProcTick(); SpellTick();
        }

        // ================================================================ API
        public float Remaining(string id) => _ready.TryGetValue(id, out var t) ? Mathf.Max(0, t - Time.time) : 0f;
        /// <summary>The Mago and the Sacerdotisa pay their skills with mana (a bit less than the stamina they would cost).</summary>
        public static int ManaCost(SkillDef d) => Mathf.Max(4, Mathf.RoundToInt(d.ability.stamina * 0.8f * Scaling.Of(GameManager.State, d).costMul));
        public static float StaminaCost(SkillDef d) => d.ability.stamina * Scaling.Of(GameManager.State, d).costMul;
        public float Cooldown(SkillDef d) => d.ability.cd * (Mod(d, "quick") ? 0.7f : 1f) * Mathf.Max(0.5f, 1f - S.Mods.cdr) * Scaling.Of(S, d).cdMul;

        // ================================================================ attribute scaling (2026-12-05)
        /// <summary>Every active skill grows with the attributes (PlayerState.Eff, so points past 12 and 24 count less):
        /// its MAIN attribute raises its damage (or healing, or the strength of its blessing) by 3.5% a point; then
        ///   Inteligencia widens the area of spells and elemental moves (+1.2% a point),
        ///   Voluntad makes blessings, shields, zones, auras and healing over time last longer (+2% a point) and cheaper (-1%, max -20%),
        ///   Agilidad shortens every cooldown (-1% a point, max -25%), more for the moves that travel (dash, leap, blink: -1.5%),
        ///   Defensa adds a hit to the shields (one per 6 points), Suerte adds critical chance to the skill's blows.
        /// The main attribute: what the move IS - a heal or a blessing of faith uses Voluntad, a guard Defensa, a battle cry
        /// Fuerza, focus Destreza; travelling moves Agilidad; the archer's volleys and rains Destreza; spells, elements and the
        /// casters' moves Inteligencia; the rest (whirls, slams, executions) Fuerza.</summary>
        public struct Scaling
        {
            public int attr;                       // 0 FUE .. 7 SUE (PlayerState.Get)
            public float dmgMul, areaMul, durMul, cdMul, costMul, crit;
            public int shieldHits;

            public static int MainAttr(PlayerState s, SkillDef d)
            {
                var a = d.ability;
                if (a == null) return 0;
                bool caster = s.Class.UsesMagic || s.classId == "paladin";
                bool elemental = a.element != Element.None;
                switch (a.prim)
                {
                    case Prim.Heal: return 6;
                    case Prim.Shield: return caster ? 6 : 4;
                    case Prim.Buff: return a.buff == "guard" ? 4 : a.buff == "focus" ? 3 : caster ? 6 : 0;
                    case Prim.Dash: case Prim.Leap: case Prim.Blink: return caster ? 5 : 2;
                    case Prim.Volley: case Prim.Rain: return s.Class.UsesBow ? 3 : caster || elemental ? 5 : 0;
                    case Prim.Nova: case Prim.Zone: case Prim.Aura: return s.Class.UsesBow ? 3 : caster || elemental ? 5 : 0;
                    default: return caster ? 5 : elemental && s.Class.UsesBow ? 3 : 0;        // whirl, slam, execute
                }
            }

            public static Scaling Of(PlayerState s, SkillDef d)
            {
                var sc = new Scaling { attr = MainAttr(s, d), dmgMul = 1, areaMul = 1, durMul = 1, cdMul = 1, costMul = 1 };
                if (s == null || d?.ability == null) return sc;
                float main = PlayerState.Eff(s.Get(sc.attr));
                float intl = PlayerState.Eff(s.Mag), wil = PlayerState.Eff(s.Wil), agi = PlayerState.Eff(s.agi), def = PlayerState.Eff(s.def), luk = PlayerState.Eff(s.Luk);
                var p = d.ability.prim;
                sc.dmgMul = 1f + 0.035f * main;
                bool spell = sc.attr == 5 || d.ability.element != Element.None;
                bool area = p == Prim.Whirl || p == Prim.Slam || p == Prim.Nova || p == Prim.Zone || p == Prim.Rain || p == Prim.Aura || p == Prim.Leap || d.ability.explode;
                if (spell && area) sc.areaMul = 1f + 0.012f * intl;
                if (p == Prim.Buff || p == Prim.Shield || p == Prim.Zone || p == Prim.Aura || p == Prim.Heal) sc.durMul = 1f + 0.02f * wil;
                bool travel = p == Prim.Dash || p == Prim.Leap || p == Prim.Blink;
                sc.cdMul = 1f - Mathf.Min(0.25f, (travel ? 0.015f : 0.01f) * agi);
                sc.costMul = 1f - Mathf.Min(0.2f, 0.01f * wil);
                sc.shieldHits = p == Prim.Shield ? Mathf.FloorToInt(def / 6f) : 0;
                sc.crit = 0.004f * luk;
                return sc;
            }

            /// <summary>For the skill tree: "ESCALA CON INTELIGENCIA 14: +49% DAÑO · +17% ÁREA · -12% ENFRIAMIENTO".</summary>
            public static string Describe(PlayerState s, SkillDef d)
            {
                if (d?.ability == null) return "";
                var sc = Of(s, d);
                var p = d.ability.prim;
                string what = p == Prim.Heal ? "CURACIÓN" : p == Prim.Buff ? "EFECTO" : p == Prim.Shield ? "PROTECCIÓN" : "DAÑO";
                var parts = new System.Collections.Generic.List<string> { $"+{Mathf.RoundToInt((sc.dmgMul - 1) * 100)}% {what}" };
                if (sc.areaMul > 1.005f) parts.Add($"+{Mathf.RoundToInt((sc.areaMul - 1) * 100)}% ÁREA");
                if (sc.durMul > 1.005f) parts.Add($"+{Mathf.RoundToInt((sc.durMul - 1) * 100)}% DURACIÓN");
                if (sc.shieldHits > 0) parts.Add($"+{sc.shieldHits} GOLPES");
                if (sc.cdMul < 0.995f) parts.Add($"-{Mathf.RoundToInt((1 - sc.cdMul) * 100)}% ENFRIAMIENTO");
                return $"ESCALA CON {KnightClass.AttrNames[sc.attr]} {s.Get(sc.attr)}: " + string.Join(" · ", parts);
            }
        }
        bool Mod(SkillDef d, string type) => SkillDB.HasMod(S, d.id, type);

        /// <summary>Key 1, 2 or 3: uses the active on that key. Returns true when the key was pressed (used or refused).</summary>
        public bool TryCastInput()
        {
            int slot = GameInput.AbilitySlot;
            if (slot < 0) return false;
            Cast(slot);
            return true;
        }

        public void Cast(int slot)
        {
            var s = S;
            string id = slot < s.abilitySlots.Count ? s.abilitySlots[slot] : "";
            var d = SkillDB.Get(id);
            if (d == null || d.kind != SkillKind.Active || s.SkillRank(id) == 0) { UIRoot.Toast("TECLA " + (slot + 1) + " VACÍA · APRENDE HABILIDADES ACTIVAS EN H", 2f); Sfx.Play("error"); return; }
            if (Remaining(id) > 0) { UIRoot.Popup(_p.Body + Vector2.up * 0.8f, $"{d.name.ToUpperInvariant()}: {Remaining(id):0.0} S", UIRoot.Red); return; }
            if (s.UsesMana) { if (!_p.SpendMana(ManaCost(d))) return; }
            else if (!_p.Spend(StaminaCost(d))) { UIRoot.Popup(_p.Body + Vector2.up * 0.8f, "SIN AGUANTE", UIRoot.Red); return; }
            _ready[id] = Time.time + Cooldown(d);
            StartCoroutine(Run(d));
        }

        // ================================================================ numbers
        int Power(SkillDef d, float extra = 1f)
        {
            var s = S;
            float baseDmg = s.Class.UsesBow ? s.ArrowDamage : s.Class.UsesMagic ? s.MagicDamage : s.SwordDamage;
            int rank = Mathf.Max(1, s.SkillRank(d.id));
            float m = d.ability.mult * (1f + 0.4f * (rank - 1)) * (Mod(d, "power") ? 1.35f : 1f) * (1f + s.Mods.abilityPct) * DamageMul * extra * Scaling.Of(s, d).dmgMul;   // attribute scaling
            return Mathf.Max(1, Mathf.RoundToInt(baseDmg * m));
        }

        Element El(SkillDef d)
        {
            foreach (var (t, e) in new[] { ("fire", Element.Fire), ("frost", Element.Frost), ("holy", Element.Holy), ("venom", Element.Venom) })
                if (Mod(d, t)) return e;
            return d.ability.element;
        }

        float Wide(SkillDef d) => (Mod(d, "wide") ? 1.4f : 1f) * Scaling.Of(S, d).areaMul;          // Inteligencia: wider spells
        float Long(SkillDef d) => (Mod(d, "long") ? 1.5f : 1f) * Scaling.Of(S, d).durMul;            // Voluntad: longer blessings
        int Count(SkillDef d) => Mod(d, "wide") ? Mathf.Max(d.ability.count + 1, Mathf.RoundToInt(d.ability.count * 1.4f)) : d.ability.count;

        Color Col(Element e) => e == Element.None ? new Color(0.75f, 0.85f, 1f, 0.95f) : WeaponFx.ElementColor(e);

        /// <summary>The burst of an ability; those of the archer never set the woods on fire.</summary>
        static void Burst(Vector2 at, Element e, float scale) => WeaponFx.ElementBurst(at, e, scale, !GameManager.State.Class.UsesBow);

        /// <summary>Hits every enemy (and breakable) in a circle once. Returns how many enemies it hit.</summary>
        int HitArea(SkillDef d, Vector2 c, float r, int dmg, Element el, float knock, HashSet<Health> done = null, bool execute = false)
        {
            int n = 0, healed = 0;
            bool leech = Mod(d, "leech");
            foreach (var col in Physics2D.OverlapCircleAll(c, r))
            {
                var h = col.GetComponentInParent<Health>();
                if (h != null)
                {
                    if (h.team == Team.Player || h.IsDead || (done != null && done.Contains(h))) continue;
                    var ec = h.GetComponent<EnemyController>();
                    if (ec != null && ec.ally) continue;
                    done?.Add(h);
                    bool crit = Random.value < S.CritChance + CritBonus + Scaling.Of(S, d).crit;
                    int a = execute && h.hp <= h.maxHP * 0.35f ? dmg * 2 : dmg;
                    if (crit) a *= 2;
                    h.Damage(new DamageInfo { amount = a, direction = ((Vector2)h.transform.position - c).normalized, knockback = knock, source = Team.Player,
                                              heavy = true, crit = crit, element = el, attacker = transform });
                    if (el != Element.None) Burst((Vector2)h.transform.position + Vector2.up * 0.5f, el, 0.8f);
                    else Fx.Spawn(FxKind.Hit, (Vector2)h.transform.position + Vector2.up * 0.5f, 120);
                    if (leech && healed < 3) { _p.health.Heal(1); healed++; }
                    n++;
                    continue;
                }
                var b = col.GetComponentInParent<Breakable>();
                if (b != null && !(b.Plant && S.Class.UsesBow)) b.Break();
            }
            if (healed > 0) Fx.Spawn(FxKind.Heal, _p.Body);
            return n;
        }

        Vector2 FreePoint(Vector2 from, Vector2 dir, float dist)
        {
            var wi = WorldInfo.Current;
            Vector2 best = from;
            for (float t = 0.25f; t <= dist; t += 0.25f)
            {
                Vector2 at = from + dir * t;
                if (wi != null && !wi.Walkable(at)) break;
                var hit = Physics2D.OverlapCircle(at, 0.2f);
                if (hit != null && !hit.isTrigger && hit.GetComponentInParent<Health>() == null) break;
                best = at;
            }
            return best;
        }

        void MoveTo(Vector2 at)
        {
            var rb = GetComponent<Rigidbody2D>();
            if (rb) rb.position = at;
            transform.position = at;
        }

        IEnumerator Invulnerable(float s)
        {
            _p.health.SetInvulnerable(true);
            yield return new WaitForSeconds(s);
            _p.health.SetInvulnerable(false);
        }

        // ================================================================ the moves
        IEnumerator Run(SkillDef d)
        {
            var a = d.ability;
            var el = El(d);
            UIRoot.Popup(_p.Body + Vector2.up * 1f, d.name.ToUpperInvariant(), Col(el));
            switch (a.prim)
            {
                case Prim.Dash: yield return DashRoutine(d, el); break;
                case Prim.Whirl: yield return WhirlRoutine(d, el); break;
                case Prim.Slam: yield return SlamRoutine(d, el, transform.position); break;
                case Prim.Leap: yield return LeapRoutine(d, el); break;
                case Prim.Volley: Volley(d, el, false); break;
                case Prim.Nova: Volley(d, el, true); break;
                case Prim.Zone: yield return ZoneRoutine(d, el); break;
                case Prim.Rain: yield return RainRoutine(d, el); break;
                case Prim.Aura: yield return AuraRoutine(d, el); break;
                case Prim.Buff: BuffStart(d); break;
                case Prim.Heal: HealNow(d, el); break;
                case Prim.Shield: ShieldStart(d); break;
                case Prim.Blink: yield return BlinkRoutine(d, el); break;
                case Prim.Execute: yield return ExecuteRoutine(d, el); break;
            }
        }

        IEnumerator DashRoutine(SkillDef d, Element el)
        {
            int dashes = Mathf.Max(1, d.ability.count);
            var done = new HashSet<Health>();
            for (int k = 0; k < dashes; k++)
            {
                Vector2 dir = _p.AimDir;
                if (k > 0)          // the next dashes look for the nearest enemy
                {
                    EnemyController best = null; float bd = 6f;
                    foreach (var e in EnemyController.Active) { if (e == null || e.ally || e.health.IsDead) continue; float dd = Vector2.Distance(e.transform.position, transform.position); if (dd < bd) { bd = dd; best = e; } }
                    if (best != null) dir = ((Vector2)best.transform.position - (Vector2)transform.position).normalized;
                    done.Clear();
                }
                _p.Face(dir);
                _p.AbilityLock(0.3f, "Roll");
                StartCoroutine(Invulnerable(0.3f));
                Vector2 from = transform.position, to = FreePoint(from, dir, d.ability.dist * Wide(d));
                Sfx.Play("roll"); Sfx.Play("heavy_swing", 0.7f);
                float t = 0, dur = 0.18f;
                int dmg = Power(d);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    Vector2 at = Vector2.Lerp(from, to, Mathf.Clamp01(t / dur));
                    MoveTo(at);
                    Fx.Spawn(FxKind.Dust, at, 5);
                    HitArea(d, at + Vector2.up * 0.4f, 0.95f, dmg, el, 9f, done);
                    yield return null;
                }
                WeaponFx.Swing("sword", (Vector2)transform.position + dir * 0.5f + Vector2.up * 0.4f, dir, 1.1f, S.Weapon, el);
                if (el != Element.None) Burst((Vector2)transform.position + Vector2.up * 0.4f, el, 1.2f);
                yield return new WaitForSeconds(0.08f);
            }
        }

        IEnumerator WhirlRoutine(SkillDef d, Element el)
        {
            int n = Mathf.Max(1, d.ability.count);
            float r = d.ability.radius * Wide(d);
            _p.AbilityLock(0.15f * n + 0.2f, "SpecialAttack");
            int dmg = Power(d);
            for (int k = 0; k < n; k++)
            {
                Vector2 c = _p.Body;
                float ang = k * 120f;
                WeaponFx.Swing(S.Weapon.Style.fx ?? "sword", c, Quaternion.Euler(0, 0, ang) * Vector2.right, r, S.Weapon, el);
                WeaponFx.Swing(S.Weapon.Style.fx ?? "sword", c, Quaternion.Euler(0, 0, ang + 180f) * Vector2.right, r, S.Weapon, el);
                Sfx.Play("heavy_swing", 0.6f);
                HitArea(d, c, r, dmg, el, 5f);
                yield return new WaitForSeconds(0.15f);
            }
            WeaponFx.Play("shockwave", transform.position, Col(el), r * 1.2f, 18f, 5);
        }

        IEnumerator SlamRoutine(SkillDef d, Element el, Vector2 at)
        {
            _p.AbilityLock(0.6f, "SpecialAttack");
            yield return new WaitForSeconds(0.25f);
            float r = d.ability.radius * Wide(d);
            Vector2 c = (Vector2)transform.position + _p.AimDir * 0.4f;
            HitArea(d, c, r, Power(d), el, 12f);
            WeaponFx.Play("shockwave", c, Col(el), Mathf.Clamp(r * 1.2f, 1f, 3.2f), 16f, 5);
            WeaponFx.Play("impact", c + Vector2.up * 0.3f, Col(el), 1.6f, 16f, 121);
            if (el != Element.None) Burst(c, el, 1.5f);
            Fx.Spawn(FxKind.Dust, c, 6);
            CameraFollow.Shake(0.3f, 0.14f);
            Sfx.Play("quake"); Sfx.Play("wave", 0.6f);
        }

        IEnumerator LeapRoutine(SkillDef d, Element el)
        {
            _p.AbilityLock(0.75f, "Roll");
            StartCoroutine(Invulnerable(0.45f));
            Vector2 from = transform.position, to = FreePoint(from, _p.DashDir, d.ability.dist * Wide(d));
            var spr = _p.BodyRenderer ? _p.BodyRenderer.transform : null;
            Vector3 baseLocal = spr ? spr.localPosition : Vector3.zero;
            float t = 0, dur = 0.35f;
            Sfx.Play("roll");
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                MoveTo(Vector2.Lerp(from, to, k));
                if (spr) spr.localPosition = baseLocal + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                yield return null;
            }
            if (spr) spr.localPosition = baseLocal;
            float r = d.ability.radius * Wide(d);
            HitArea(d, to, r, Power(d), el, 11f);
            WeaponFx.Play("shockwave", to, Col(el), Mathf.Clamp(r * 1.2f, 1f, 3f), 16f, 5);
            if (el != Element.None) Burst(to, el, 1.4f);
            Fx.Spawn(FxKind.Dust, to, 6);
            CameraFollow.Shake(0.3f, 0.14f);
            Sfx.Play("quake");
        }

        GameObject ProjPrefab(string kind, Element el)
        {
            var a = GameAssets.I;
            if (a == null) return null;
            if (kind == "fire" || (kind == "bolt" && el == Element.Fire)) return a.fireballPrefab;
            if (kind == "bolt") return a.magicBoltPrefab ? a.magicBoltPrefab : a.fireballPrefab;
            return a.arrowPrefab;
        }

        void Volley(SkillDef d, Element el, bool ring)
        {
            var a = d.ability;
            int n = Count(d);
            var prefab = ProjPrefab(a.proj, el);
            int dmg = Power(d);
            _p.AbilityLock(0.35f, a.proj == "arrow" ? "SpecialAttack" : "CastSpell");
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = ring ? (Vector2)(Quaternion.Euler(0, 0, i * 360f / n) * _p.AimDir)
                                   : (Vector2)(Quaternion.Euler(0, 0, n == 1 ? 0 : -a.spread / 2 + a.spread * i / (n - 1)) * _p.AimDir);
                float speed = a.proj == "arrow" || a.proj == "dagger" ? 13f : 9f;
                var p = Projectile.Fire(prefab, _p.Body + dir * 0.5f, dir, speed, dmg, Team.Player, transform);
                if (p == null) continue;
                p.element = el; p.pierce = a.pierce; p.life = 2.2f;
                p.impactFx = WeaponFx.ImpactOf(el);
                var sr = p.GetComponentInChildren<SpriteRenderer>();
                if (sr && !(prefab == GameAssets.I.fireballPrefab && el == Element.Fire)) sr.color = a.proj == "dagger" ? new Color(0.85f, 0.88f, 0.95f) : el != Element.None ? Col(el) : sr.color;
                if (a.explode || a.mult >= 2.5f) p.transform.localScale *= 1.4f;
                WeaponFx.Trail(p.gameObject, Col(el), a.explode ? 0.25f : 0.14f);
                if (a.explode) { var x = p.gameObject.AddComponent<AbilityBlast>(); x.radius = a.radius * Wide(d); x.damage = dmg; x.element = el; x.owner = this; x.def = d; }
            }
            Sfx.Play(a.proj == "arrow" || a.proj == "dagger" ? "bow_release" : el == Element.Fire ? "fireball" : "magic_burst", 0.8f);
            WeaponFx.Play("magic", _p.Body + _p.AimDir * 0.4f, Col(el), ring ? 1.8f : 1f, 22f, 121);
        }

        /// <summary>Used by AbilityBlast when an exploding shot lands.</summary>
        public void Blast(SkillDef d, Vector2 at, float r, int dmg, Element el)
        {
            HitArea(d, at, r, dmg, el, 8f);
            Fx.Spawn(FxKind.Explosion, at, 120);
            WeaponFx.Play("shockwave", at, Col(el), Mathf.Clamp(r * 1.2f, 1f, 3f), 16f, 5);
            CameraFollow.Shake(0.2f, 0.1f);
            Sfx.PlayAt("fireball", at, 0.8f);
        }

        IEnumerator ZoneRoutine(SkillDef d, Element el)
        {
            var a = d.ability;
            _p.AbilityLock(0.4f, "CastSpell");
            Vector2 at = a.dist > 0 ? FreePoint(transform.position, _p.AimDir, _p.AimReach(a.dist)) : (Vector2)transform.position;
            float r = a.radius * Wide(d);
            var mark = WeaponFx.Play("runes", at, Col(el), r * 1.1f, 10f, 6);
            Sfx.Play("summon", 0.6f);
            yield return new WaitForSeconds(a.delay);
            if (mark) Destroy(mark);
            HitArea(d, at, r, Power(d), el, 10f);
            Fx.Spawn(el == Element.Fire || el == Element.None ? FxKind.Explosion : WeaponFx.ImpactOf(el), at, 120);
            WeaponFx.Play("shockwave", at, Col(el), Mathf.Clamp(r * 1.2f, 1f, 3.2f), 16f, 5);
            if (el != Element.None) Burst(at, el, 1.6f);
            CameraFollow.Shake(0.3f, 0.15f);
            Sfx.Play(el == Element.Fire ? "fireball" : "quake");
        }

        IEnumerator RainRoutine(SkillDef d, Element el)
        {
            var a = d.ability;
            _p.AbilityLock(0.5f, "CastSpell");
            int n = Count(d);
            float r = a.radius * Wide(d);
            int dmg = Power(d);
            var targets = new List<Vector2>();
            foreach (var e in EnemyController.Active)
                if (e != null && !e.ally && !e.health.IsDead && Vector2.Distance(e.transform.position, transform.position) < 7.5f) targets.Add(e.transform.position);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = targets.Count > 0 ? targets[i % targets.Count] + Random.insideUnitCircle * 0.6f
                                               : (Vector2)transform.position + _p.AimDir * 3f + Random.insideUnitCircle * 2.5f;
                StartCoroutine(Strike(d, at, r, dmg, el));
                yield return new WaitForSeconds(0.11f);
            }
        }

        IEnumerator Strike(SkillDef d, Vector2 at, float r, int dmg, Element el)
        {
            var mark = WeaponFx.Play("runes", at, Col(el), r, 14f, 6);
            yield return new WaitForSeconds(0.4f);
            if (mark) Destroy(mark);
            HitArea(d, at, r, dmg, el, 4f);
            WeaponFx.Play("legend", at + Vector2.up * 0.4f, Col(el), 1.2f, 22f, 121);
            Fx.Spawn(WeaponFx.ImpactOf(el == Element.None ? Element.Holy : el), at, 120);
            Sfx.PlayAt(el == Element.Fire ? "fireball" : "hit", at, 0.5f);
        }

        IEnumerator AuraRoutine(SkillDef d, Element el)
        {
            int n = Mathf.RoundToInt(d.ability.count * Long(d));
            float r = d.ability.radius * Wide(d);
            _p.AbilityLock(0.3f, "CastSpell");
            for (int k = 0; k < n; k++)
            {
                HitArea(d, transform.position, r, Power(d), el, 3f);
                WeaponFx.Play("runes", transform.position, Col(el), r * 1.1f, 18f, 6);
                WeaponFx.Play("shockwave", transform.position, Col(el), r, 18f, 5);
                Sfx.Play("magic_burst", 0.4f);
                yield return new WaitForSeconds(0.6f);
            }
        }

        void Glow(Color c, float until)
        {
            if (_glow == null) _glow = LightGlow.Attach(transform, new Vector2(0, 0.5f), 2f, c, 0.8f, true);
        }

        void BuffStart(SkillDef d)
        {
            var a = d.ability;
            _buff = a.buff;
            _buffAmount = a.amount * (Mod(d, "power") ? 1.35f : 1f) * (1f + 0.4f * (Mathf.Max(1, S.SkillRank(d.id)) - 1))
                        * (a.buff == "guard" ? 1f + (Scaling.Of(S, d).dmgMul - 1f) : 1f + (Scaling.Of(S, d).dmgMul - 1f) * 0.5f);   // the blessing grows (half as fast for damage)
            _buffUntil = Time.time + a.seconds * Long(d);
            var c = a.buff == "guard" ? new Color(0.6f, 0.8f, 1f) : a.buff == "focus" ? new Color(0.7f, 1f, 0.8f) : new Color(1f, 0.4f, 0.25f);
            Glow(c, _buffUntil);
            if (a.buff == "focus") _p.Heal(3);
            _p.AbilityLock(0.4f, "CastSpell");
            WeaponFx.Play("legend", _p.Body, c, 1.8f, 20f, 121);
            WeaponFx.Play("runes", transform.position, c, 1.6f, 14f, 6);
            CameraFollow.Shake(0.2f, 0.08f);
            Sfx.Play("boss_phase", 0.5f);
        }

        void HealNow(SkillDef d, Element el)
        {
            var a = d.ability;
            int rank = Mathf.Max(1, S.SkillRank(d.id));
            int amount = Mathf.RoundToInt(S.HealPower(Mathf.RoundToInt(a.amount)) * (Mod(d, "power") ? 1.35f : 1f) * (1f + 0.3f * (rank - 1)) * Scaling.Of(S, d).dmgMul);   // Voluntad
            _p.AbilityLock(0.4f, "CastSpell");
            _p.Heal(amount);
            WeaponFx.Play("runes", transform.position, new Color(0.6f, 1f, 0.6f), 1.6f, 14f, 6);
            WeaponFx.Play("legend", _p.Body, new Color(0.7f, 1f, 0.7f), 1.4f, 20f, 121);
            if (a.seconds > 0) StartCoroutine(HealOverTime(Mathf.RoundToInt(a.seconds * Long(d))));
            if (a.count > 0) Volley(d, el == Element.None ? Element.Holy : el, true);       // Milagro: and a ring of light
        }

        IEnumerator HealOverTime(int ticks)
        {
            for (int i = 0; i < ticks && !_p.health.IsDead; i++) { yield return new WaitForSeconds(1f); _p.health.Heal(1); Fx.Spawn(FxKind.Heal, _p.Body); }
        }

        void ShieldStart(SkillDef d)
        {
            var a = d.ability;
            _shieldHits = Count(d) + (S.SkillRank(d.id) > 1 ? 1 : 0) + Scaling.Of(S, d).shieldHits;     // Defensa / Voluntad
            _shieldUntil = Time.time + a.seconds * Long(d);
            Glow(new Color(1f, 0.9f, 0.5f), _shieldUntil);
            _p.AbilityLock(0.3f, "CastSpell");
            WeaponFx.Play("runes", _p.Body, new Color(1f, 0.9f, 0.5f), 1.6f, 14f, 121);
            Sfx.Play("parry", 0.8f);
        }

        IEnumerator BlinkRoutine(SkillDef d, Element el)
        {
            var a = d.ability;
            Vector2 from = transform.position;
            Vector2 dir = a.dist < 0 ? -_p.facing : _p.DashDir;
            Vector2 to = FreePoint(from, dir, Mathf.Abs(a.dist) * Wide(d));
            _p.AbilityLock(0.25f, "Dodge");
            StartCoroutine(Invulnerable(0.4f));
            Fx.Spawn(FxKind.Poof, (Vector2)from + Vector2.up * 0.4f);
            Sfx.Play("blink", 0.8f);
            MoveTo(to);
            Fx.Spawn(FxKind.Summon, to, -1, 8f);
            if (a.mult > 0 && a.radius > 0 && el != Element.None && a.arrive <= 0)                 // Bomba de humo: a cloud where you were
            {
                float r = a.radius * Wide(d);
                for (int k = 0; k < Mathf.RoundToInt(3 * Long(d)); k++)
                {
                    HitArea(d, from, r, Power(d), el, 1f);
                    WeaponFx.Play("magic", from, Col(el), r * 1.3f, 12f, 6);
                    yield return new WaitForSeconds(0.5f);
                }
            }
            if (a.arrive > 0)                                                                        // Paso de sombra: strike on arrival
            {
                yield return new WaitForSeconds(0.08f);
                Vector2 c = to + _p.AimDir * 0.6f + Vector2.up * 0.4f;
                HitArea(d, c, 1.2f * Wide(d), Power(d, a.arrive), el, 6f);
                WeaponFx.Swing(S.Weapon.Style.fx ?? "sword", c, _p.AimDir, 1.2f, S.Weapon, el);
                Sfx.Play("heavy_swing");
            }
        }

        IEnumerator ExecuteRoutine(SkillDef d, Element el)
        {
            var a = d.ability;
            _p.AbilityLock(0.55f, "SpecialAttack");
            yield return new WaitForSeconds(0.2f);
            float reach = 0.9f + a.dist;
            Vector2 c = _p.Body + _p.AimDir * reach * 0.7f;
            float r = a.radius * Wide(d);
            HitArea(d, c, r, Power(d), el, 10f, null, true);
            WeaponFx.Swing("greatsword", c, _p.AimDir, r * 1.3f, S.Weapon, el);
            WeaponFx.Play("legend", c, Col(el), 1.6f, 22f, 122);
            if (el != Element.None) Burst(c, el, 1.3f);
            CameraFollow.Shake(0.25f, 0.12f);
            Sfx.Play("heavy_swing"); Sfx.Play("quake", 0.5f);
        }
    }

    /// <summary>An exploding ability shot (Bola de fuego, Flecha del cazador): bursts where it ends.</summary>
    public class AbilityBlast : MonoBehaviour
    {
        public float radius = 1.4f;
        public int damage;
        public Element element;
        public PlayerAbilities owner;
        public SkillDef def;
        bool _done;

        void OnDestroy()
        {
            if (_done || owner == null || !gameObject.scene.isLoaded) return;
            _done = true;
            owner.Blast(def, transform.position, radius, damage, element);
        }
    }
}
