using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>How the guards of a capital fight an outlaw (2026-12-29): as one squad, to kill. A captain gives the orders, the wall holds
    /// the hero from the front with its shields up, the flankers go for the back, the archers lead their shots, and a healer stays
    /// behind them mending whoever is worst (hit her while she prays and the prayer is lost). Every raised weapon is shown before
    /// it falls. CityLaw says who hunts; this says how.</summary>
    public class CitySquad : MonoBehaviour
    {
        public enum Role { Wall, Flank, Archer, Healer }
        public enum Plan { Surround, Pincer, Volley, Charge, Finish }
        public class Man { public Walker w; public Role role; public float ready, hit, aim, pray; public Health patient; public bool token; public int slot; public Health body; }

        readonly List<Man> _men = new List<Man>(); public IReadOnlyList<Man> Men => _men; public Plan Now { get; private set; } public int Healed { get; private set; } public int Shots { get; private set; } public int Strikes { get; private set; }
        float _change, _deal; Vector2 _was, _pace; int _life; bool _first;
        static PlayerController P => PlayerController.Current;

        public int Count(Role r) { int n = 0; foreach (var m in _men) if (m.role == r) n++; return n; }
        public bool Has(Walker w) => _men.Exists(m => m.w == w);
        public Man Of(Walker w) => _men.Find(m => m.w == w);
        Walker Captain => (_men.Find(m => m.role == Role.Wall) ?? _men.Find(m => m.role == Role.Flank) ?? _men.FirstOrDefault())?.w;

        public void Muster() { _men.Clear(); Now = Plan.Surround; _change = Time.time + 5f; _first = true; Healed = Shots = Strikes = 0; _life = P != null ? P.health.hp : 0; _was = P != null ? (Vector2)P.transform.position : Vector2.zero; }
        public void Join(Walker w, Health body)
        {
            if (w == null || Has(w)) return; string n = w.LookName; var r = n == "HeroPriestess" ? Role.Healer : n is "HeroRanger" or "HeroWizard" ? Role.Archer : Count(Role.Wall) <= Count(Role.Flank) ? Role.Wall : Role.Flank;
            _men.Add(new Man { w = w, role = r, body = body, ready = Time.time + Random.Range(0.3f, 1f) }); w.prey = P.transform; w.orders = Drive; w.busy = false;
        }
        public void Disband() { foreach (var m in _men) if (m.w) { m.w.orders = null; m.w.prey = null; } _men.Clear(); }
        static bool Gone(Man m) => !m.w || m.w.Down || !m.w.gameObject.activeSelf || m.w.prey == null;

        // ------------------------------------------------------------ the captain
        /// <summary>Every frame of the hunt: who is left, what to do, and who may strike now.</summary>
        public void Think()
        {
            var p = P; if (p == null) return; Vector2 me = p.transform.position; if (Time.deltaTime > 0) _pace = Vector2.Lerp(_pace, (me - _was) / Time.deltaTime, 0.15f); _was = me; _pace = Vector2.ClampMagnitude(_pace, 6f);
            foreach (var m in _men) if (Gone(m) && m.w && m.w.orders == Drive) m.w.orders = null; _men.RemoveAll(Gone); if (_men.Count == 0) return;
            float life = p.health.hp / (float)Mathf.Max(1, p.health.maxHP); int gain = p.health.hp - _life; _life = p.health.hp;
            if (_first && _men.Count > 1) { _first = false; Order(Plan.Surround, "¡En formación! ¡Rodeadlo!"); }
            else if (life < 0.35f && Now != Plan.Finish) Order(Plan.Finish, "¡Está herido! ¡Acabad con él!");
            else if (gain > p.health.maxHP * 0.08f && Now != Plan.Finish) Order(Plan.Charge, "¡Se está curando! ¡No le deis respiro!");
            else if (Time.time > _change)
            {
                bool bows = Count(Role.Archer) > 0, blades = Count(Role.Flank) > 0; var next = Now switch { Plan.Surround => blades ? Plan.Pincer : Plan.Charge, Plan.Pincer => bows ? Plan.Volley : Plan.Charge, Plan.Volley => Plan.Charge, Plan.Finish => life < 0.5f ? Plan.Finish : Plan.Surround, _ => Plan.Surround };
                Order(next, next == Now ? null : next switch { Plan.Pincer => "¡Por la espalda, ahora!", Plan.Volley => "¡Atrás! ¡Arqueras, tirad!", Plan.Charge => "¡Todos a una! ¡Cargad!", _ => "¡Cerrad el círculo!" });
            }
            if (Time.time < _deal) return; _deal = Time.time + 0.25f; Deal(me);
        }
        void Order(Plan plan, string say) { Now = plan; _change = Time.time + (plan == Plan.Volley ? 4f : plan == Plan.Charge ? 4.5f : 6f); if (say != null) Captain?.Say(say, 2f); }
        /// <summary>Places around the hero and leave to strike: a few at a time, all of them in a charge.</summary>
        void Deal(Vector2 me)
        {
            int leave = Now switch { Plan.Volley => 0, Plan.Surround => 3, Plan.Pincer => 4, _ => 99 }; foreach (Role r in new[] { Role.Wall, Role.Flank }) { int i = 0; foreach (var m in _men.Where(x => x.role == r)) m.slot = i++; }
            foreach (var m in _men.Where(x => x.role <= Role.Flank).OrderByDescending(x => Now == Plan.Pincer && x.role == Role.Flank).ThenBy(x => ((Vector2)x.w.transform.position - me).sqrMagnitude)) m.token = m.hit > 0 || leave-- > 0;
        }

        // ------------------------------------------------------------ each of them
        void Drive(Walker w)
        {
            var m = Of(w); var p = P; if (m == null || p == null || p.health.IsDead) { w.orders = null; w.prey = null; return; }
            Vector2 at = w.transform.position, me = p.transform.position, d = me - at; float far = d.magnitude;
            if (m.role == Role.Healer) Mend(m, at, me, d, far); else if (m.role == Role.Archer) Shoot(m, at, me, d, far); else Blade(m, at, me, d, far, p);
        }

        void Blade(Man m, Vector2 at, Vector2 me, Vector2 d, float far, PlayerController p)
        {
            if (m.hit > 0)
            {
                m.w.Hold(d); if (Time.time < m.hit) return; m.hit = 0; m.w.Swing(); Sfx.PlayAt("swing", at, 0.6f); if (far > 1.6f) return;
                bool back = Vector2.Dot(p.facing, -d.normalized) < -0.2f; Strikes++; Hurt(p, m.w, back ? 0.15f : Now >= Plan.Charge ? 0.12f : 0.1f, d.normalized, back ? 5f : 3f); return;
            }
            if (m.token && Time.time > m.ready) { if (far > 1.15f) { m.w.March(me, far > 5f ? 4.6f : 3.6f); return; } m.ready = Time.time + (Now >= Plan.Charge ? 0.9f : 1.3f) + Random.value * 0.3f; m.hit = Time.time + 0.32f; m.w.Hold(d); return; }
            // his place in the ring: the shields before the hero (and before whoever the hero goes for), the blades at the back
            Vector2 look = p.facing.sqrMagnitude > 0.01f ? p.facing.normalized : Vector2.down; var ward = _men.Find(x => x.role == Role.Healer); if (m.role == Role.Wall && ward != null && ((Vector2)ward.w.transform.position - me).sqrMagnitude < 25f) look = ((Vector2)ward.w.transform.position - me).normalized;
            float side = (m.slot % 2 == 0 ? 1 : -1) * (m.slot / 2 + 0.5f), turn = m.role == Role.Wall ? side * 50f : 180f + side * 55f, r = Now == Plan.Volley ? 3.6f : m.role == Role.Wall ? 1.9f : 2.3f;
            Go(m.w, at, me, me + (Vector2)(Quaternion.Euler(0, 0, turn) * look) * r, d, far > 6f ? 4.6f : 3.2f);
        }

        void Shoot(Man m, Vector2 at, Vector2 me, Vector2 d, float far)
        {
            if (m.aim > 0)
            {
                m.w.Hold(d); if (Time.time < m.aim) return; m.aim = 0; m.w.Swing(); Vector2 from = at + Vector2.up * 0.5f + d.normalized * 0.4f, to = me + Vector2.up * 0.4f + _pace * Mathf.Min(0.6f, far / 11f) * 0.8f; int n = Now is Plan.Volley or Plan.Finish ? 3 : 1;
                for (int i = 0; i < n; i++) Projectile.Fire(GameAssets.I.arrowPrefab, from, Quaternion.Euler(0, 0, (i + 1) / 2 * (i % 2 == 0 ? 9f : -9f)) * (to - from), 11f, Part(0.08f), Team.Neutral, m.w.transform); Shots += n; Sfx.PlayAt("arrow", at, 0.6f); return;
            }
            if (far < 3.4f) { Go(m.w, at, me, at - d.normalized * 2.5f + Vector2.Perpendicular(d.normalized) * (m.slot % 2 == 0 ? 1f : -1f), d, 3.4f); return; }
            bool clear = Walker.ClearWay(at, me); if (far > 7.5f || !clear) { m.w.March(me, 3.8f); return; }
            m.w.Hold(d); if (Time.time < m.ready) return; m.ready = Time.time + (Now == Plan.Volley ? 1.2f : 2f) + Random.value * 0.4f; m.aim = Time.time + 0.5f;
        }

        static readonly Color Light = new Color(1f, 0.93f, 0.55f);
        void Mend(Man m, Vector2 at, Vector2 me, Vector2 d, float far)
        {
            if (m.pray > 0)
            {
                if (!m.patient || m.patient.IsDead) { m.pray = 0; return; } Vector2 to = m.patient.transform.position; m.w.Hold(to - at);
                if (Random.value < Time.deltaTime * 22f) { Vector2 q = Vector2.Lerp(at, to, Random.value) + Vector2.up * 0.7f; Motes.One(q, (to - at).normalized * 1.2f, Light, 1.4f, 0.6f); }
                if (Time.time < m.pray) return; m.pray = 0; int n = m.patient.Heal(Mathf.CeilToInt(m.patient.maxHP * 0.35f)); if (n <= 0) return; Healed++; UIRoot.Popup(to + Vector2.up * 1.6f, "+" + n, new Color(0.55f, 1f, 0.5f)); Motes.Burst(to + Vector2.up * 0.6f, Light, 12, 2.2f); Sfx.PlayAt("heal", to, 0.6f); return;
            }
            if (far < 4.5f) { Go(m.w, at, me, at - d.normalized * 3f, d, 3.6f); return; }
            Man worst = null; float low = 0.85f; foreach (var x in _men) if (x != m && x.body) { float k = x.body.hp / (float)x.body.maxHP; if (k < low) { low = k; worst = x; } }
            if (worst != null && Time.time > m.ready)
            {
                if (((Vector2)worst.w.transform.position - at).sqrMagnitude > 64f) { m.w.March(worst.w.transform.position, 3.4f); return; }
                m.patient = worst.body; m.ready = Time.time + 2.6f; m.pray = Time.time + 1f; m.w.Swing(); if (Random.value < 0.4f) m.w.Say("¡En pie! ¡La luz te sostiene!", 1.6f); return;
            }
            if (far > 8.5f) m.w.March(me, 3.6f); else m.w.Hold(d);
        }
        /// <summary>A blow in the middle of the prayer: it is lost.</summary>
        public void Hit(Walker w) { var m = Of(w); if (m == null || m.pray <= 0) return; m.pray = 0; m.ready = Time.time + 2f; }
        /// <summary>Behind a shield that is not striking, a blow from the front does little.</summary>
        public bool Shielded(Walker w, Vector2 from) { var m = Of(w); return m != null && m.role == Role.Wall && m.hit <= 0 && !m.token && P != null && Vector2.Dot(((Vector2)P.transform.position - (Vector2)w.transform.position).normalized, (from - (Vector2)w.transform.position).normalized) > 0.3f; }

        static void Go(Walker w, Vector2 at, Vector2 me, Vector2 to, Vector2 d, float v)
        {
            if (!Walker.Open(to)) to = Vector2.Lerp(to, me, 0.4f); if ((to - at).sqrMagnitude < 0.12f) { w.Hold(d); return; }
            // around the hero, not through
            Vector2 a = at - me, b = to - me; if (a.sqrMagnitude < 12f && Vector2.Angle(a, b) > 60f) { float s = Mathf.Sign(a.x * b.y - a.y * b.x); Vector2 q = me + (Vector2)(Quaternion.Euler(0, 0, 45f * s) * a.normalized) * Mathf.Max(2f, b.magnitude); if (Walker.Open(q)) to = q; }
            w.March(to, v);
        }
        static int Part(float k) => Mathf.Max(1, Mathf.RoundToInt(P.health.maxHP * k));
        static void Hurt(PlayerController p, Walker w, float k, Vector2 dir, float push) => p.health.Damage(new DamageInfo { amount = Part(k), knockback = push, source = Team.Neutral, direction = dir, attacker = w.transform });
    }
}
