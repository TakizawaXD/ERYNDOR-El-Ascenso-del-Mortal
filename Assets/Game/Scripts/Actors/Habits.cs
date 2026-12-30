using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The life of a creature when nobody bothers it (user, 2026-12-26). It rests, eats what it finds, hunts the animals of its land, patrols, weaves, plants its spores, waits under
    /// the ground, lands to sleep if it flies; it wakes by night if that is its hour, stays near its den, defends its young, and runs home when it is badly hurt and alone. EnemyController.Wander asks it
    /// what to do; the moment it sees you, everything of this is dropped and it fights.</summary>
    public class Habits : MonoBehaviour
    {
        public enum Doing { Nothing, Rest, Eat, Hunt, Patrol, Weave, Spore, Buried, Flee, Guard, Graze }
        public Doing Now { get; private set; }
        /// <summary>Where its home is: the den it was born in, or where it stood.</summary>
        public Vector2 den; public bool hasDen;
        EnemyController _e; SpeciesDB.Info _s; Posture _pose; float _until, _next, _fled, _bred, _aggro; Vector2 _goal; Animal _prey; Corpse _food; bool _buried, _hurt; int _step;
        static readonly Collider2D[] Buf = new Collider2D[128]; public static int Bred;

        public static Habits On(EnemyController e) { if (e == null || e.isBoss || e.ally || e.GetComponent<Habits>() != null) return e ? e.GetComponent<Habits>() : null; var h = e.gameObject.AddComponent<Habits>(); h._e = e; h._s = SpeciesDB.Of(e.typeId); h._pose = Posture.On(e); h.den = e.transform.position; h._aggro = e.aggroRange; h._next = Time.time + Random.Range(0.5f, 4f); h._bred = Time.time + Random.Range(90f, 200f); e.health.Damaged += h.OnHurt; return h; }
        void OnDestroy() { if (_e && _e.health) _e.health.Damaged -= OnHurt; }
        Vector2 Me => transform.position; static bool Night => DayNight.IsNight; bool Awake_ => !_s.night || Night || WorldInfo.Current != null && WorldInfo.Current.Underground(Me);
        static bool Walk(Vector2 at) { var w = WorldInfo.Current; return w == null || !w.IsWorld || w.Walkable(at); }

        /// <summary>Tests: do this now.</summary>
        public void Do(Doing d, float secs = 6f) { Leave(); Begin(d, secs); }

        /// <summary>One step of its calm life. False = it has nothing in mind: let it walk about as always.</summary>
        public bool Tick(out Vector2 go, out float pace)
        {
            go = Vector2.zero; pace = 0.5f; if (_e == null || _e.net != null) return false;
            if (Time.time > _until && Time.time > _next) Choose();
            switch (Now)
            {
                case Doing.Rest: case Doing.Guard:
                    if (Now == Doing.Rest && _pose != null && _pose.Current != "descansa") _pose.Play("descansa", 3f, true);
                    if (Now == Doing.Rest && Random.value < Time.deltaTime * 0.5f) Motes.One(_e.Body + Vector2.up * 0.4f * _e.Scale, new Vector2(0.15f, 0.35f), new Color(0.8f, 0.85f, 1f, 0.7f), 1.2f, 1f, false); return true;
                case Doing.Graze: if (_pose != null && _pose.Current != "come") _pose.Play("come", 5f, true); if (Random.value < Time.deltaTime * 1.5f) Motes.One(Me + new Vector2(_e.Side * 0.4f, 0.1f), new Vector2(Random.Range(-0.3f, 0.3f), 0.5f), new Color(0.45f, 0.7f, 0.3f), 0.4f, 1f, false); return true;
                case Doing.Eat:
                    if (_food == null) { End(); return false; } _goal = _food.transform.position; if (Far(0.55f + 0.3f * _e.Scale)) { go = Dir(); pace = 0.7f; return true; }
                    if (_pose != null) { if (_pose.Current != "come") _pose.Play("come", 6f, true); } else if (Time.time > _next) { _next = Time.time + 1.1f; _e.PlayAnim("Attack"); }
                    if (Random.value < Time.deltaTime * 4f) Motes.One(_goal + Vector2.up * 0.15f, new Vector2(Random.Range(-0.8f, 0.8f), 0.7f), new Color(0.7f, 0.08f, 0.1f), 0.4f, 1f, false); return true;
                case Doing.Hunt:
                {
                    if (_prey == null || Dead(_prey)) { if (_step == 1) { _step = 2; _food = Corpse.Near(Me, 5f, false); if (_food != null) { Begin(Doing.Eat, 7f); return true; } } End(); return false; }
                    _goal = _prey.transform.position; float d = (_goal - Me).magnitude; if (d > 11f) { End(); return false; }
                    if (!Far(0.75f + 0.3f * _e.Scale)) { if (Time.time > _next) { _next = Time.time + 1f; _step = 1; _e.PlayAnim("Attack"); Sfx.Voice(_e, "attack", 0.5f); var hp = _prey.GetComponent<Health>(); if (hp) hp.Damage(new DamageInfo { amount = Mathf.Max(1, _e.damage), source = Team.Enemy, direction = Dir(), knockback = 2f, attacker = transform }); } _e.Face(_goal - Me); return true; }
                    go = Dir(); pace = d > 4f ? 0.45f : 1.9f; return true;                     // it creeps, then it runs
                }
                case Doing.Patrol: if (!Far(0.5f)) { _step++; if (_step > 3) { End(); return false; } _goal = Around(_s.nature == SpeciesDB.Nature.Flyer ? 6f : 4f); } go = Dir(); pace = _s.nature == SpeciesDB.Nature.Flyer ? 0.9f : 0.55f; return true;
                case Doing.Weave: if (Far(0.4f)) { go = Dir(); return true; } if (_step == 0) { _step = 1; _e.PlayAnim("SpecialAttack"); LiveGround.Put(LiveGround.Kind.Web, Me + Random.insideUnitCircle * 0.5f, 1.2f, 45f, 0, _e); } return true;
                case Doing.Spore: if (_step == 0) { _step = 1; _e.PlayAnim("CastSpell"); LiveGround.Put(LiveGround.Kind.Spores, Me + Random.insideUnitCircle, 0.9f, 9f, 0, _e); Motes.Burst(_e.Body, new Color(0.75f, 0.95f, 0.35f), 10, 1.4f, false); } return true;
                case Doing.Buried:
                    if (!_buried) { if (_pose != null && _step == 0) { _step = 1; _pose.Play("excava", 12f); _next = Time.time + _pose.Seconds; return true; } if (Time.time < _next) return true; Bury(true); }
                    if (Random.value < Time.deltaTime * 2f) Motes.One(Me + Random.insideUnitCircle * 0.3f, Vector2.up * 0.6f, new Color(0.6f, 0.5f, 0.36f), 0.4f, 2f, false);
                    var p = PlayerController.Current; if (p != null && ((Vector2)p.transform.position - Me).sqrMagnitude < 9f) { Rise(); } return true;
                case Doing.Flee: if (!Far(0.8f)) { _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 5)); Begin(Doing.Rest, 8f); return true; } go = Dir(); pace = 2f; return true;
            }
            return false;
        }
        bool Far(float r) => (_goal - Me).sqrMagnitude > r * r; Vector2 Dir() => (_goal - Me).normalized;
        static bool Dead(Animal a) { var h = a.GetComponent<Health>(); return h == null || h.IsDead || !a.isActiveAndEnabled; }
        Vector2 Around(float r) { for (int i = 0; i < 6; i++) { var q = den + Random.insideUnitCircle * r; if (Walk(q)) return q; } return den; }

        void Begin(Doing d, float secs)
        {
            if (d != Doing.Nothing && _e.Hidden) _e.Hide(false);                    // what waits in ambush does not live: first it shows itself (the worm digs instead)
            Now = d; _until = Time.time + secs; _step = 0; _goal = Me; if (_pose != null) _pose.Stop();
            _e.aggroRange = d == Doing.Rest ? _aggro * 0.6f : d == Doing.Guard ? _aggro * 1.25f : d == Doing.Buried ? 3f : _aggro;           // asleep it notices less; by its young, more
            if (d == Doing.Patrol) _goal = Around(5f); if (d == Doing.Weave) _goal = Around(2.5f); if (d == Doing.Flee) _goal = den; if (d == Doing.Eat && _food == null) _food = Corpse.Near(Me, 7f, false); if (d == Doing.Hunt && _prey == null) _prey = Prey(); if (d == Doing.Hunt || d == Doing.Eat) _next = 0f;
        }
        void End() { Leave(); _until = 0f; _next = Time.time + Random.Range(1.5f, 5f); }
        /// <summary>Drops whatever it was doing (it saw you, it was hit).</summary>
        public void Leave()
        {
            if (_pose != null && _pose.Current != "" && Now != Doing.Nothing) _pose.Stop(); if (_buried) Out(); if (Now == Doing.Eat && _food != null && _until > 0f && Time.time > _until - 3f) { _food.eaten = true; _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 6)); }
            if (Now != Doing.Nothing) _e.aggroRange = _aggro; Now = Doing.Nothing; _prey = null; _food = null;
        }
        void Bury(bool on) { _buried = on; _e.health.SetInvulnerable(on); if (_e.BodySprite) _e.BodySprite.enabled = !on; if (on) LiveGround.Put(LiveGround.Kind.Hole, Me, 0.6f, 25f); }
        /// <summary>It comes out of the ground at your feet.</summary>
        void Rise() { Leave(); _e.Alert(); }
        void Out() { Bury(false); if (_e.health.IsDead) return; Motes.Burst(Me, new Color(0.66f, 0.55f, 0.4f), 24, 3.6f, false, 2f); Sfx.PlayAt("quake", Me, 0.6f); if (_pose != null) _pose.Play("emerge", 16f); _e.HoldStill(0.35f); }

        void Choose()
        {
            Leave(); _next = Time.time + Random.Range(2f, 5f); var n = _s.nature; float r = Random.value; bool up = Awake_;
            // little ones of its kind near: it does not go far
            if (_hurt && _e.health.hp * 3 < _e.health.maxHP) { _hurt = false; Begin(Doing.Flee, 10f); return; }
            foreach (var o in EnemyController.Active) if (o != null && o != _e && o.young && !o.health.IsDead && !_e.young && o.typeId == _e.typeId && ((Vector2)o.transform.position - Me).sqrMagnitude < 36f && r < 0.5f) { Begin(Doing.Guard, 6f); return; }
            if (!up && r < 0.75f) { Begin(n == SpeciesDB.Nature.Burrower ? Doing.Buried : Doing.Rest, Random.Range(12f, 25f)); return; }
            if (_s.hunts || n == SpeciesDB.Nature.Flesh) { _food = Corpse.Near(Me, 7f, true); if (_food != null && r < 0.7f) { var f = _food; Begin(Doing.Eat, 7f); _food = f; return; } _food = null; if (_s.hunts && r < 0.6f) { _prey = Prey(); if (_prey != null) { var a = _prey; Begin(Doing.Hunt, 14f); _prey = a; return; } } }
            if (Breed()) return; r = Random.value;
            switch (n)
            {
                case SpeciesDB.Nature.Spider: if (r < 0.4f) Begin(Doing.Weave, 5f); else if (r < 0.7f) Begin(Doing.Guard, 8f); break;
                case SpeciesDB.Nature.Fungus: if (r < 0.4f) Begin(Doing.Spore, 3f); else Begin(Doing.Rest, 10f); break;
                case SpeciesDB.Nature.Burrower: if (r < 0.65f) Begin(Doing.Buried, Random.Range(10f, 20f)); break;
                case SpeciesDB.Nature.Flyer: Begin(r < 0.6f ? Doing.Patrol : Doing.Rest, r < 0.6f ? 14f : 8f); break;
                case SpeciesDB.Nature.Herd: if (r < 0.55f) Begin(Doing.Graze, Random.Range(5f, 10f)); else if (r < 0.75f) Begin(Doing.Rest, 10f); break;
                case SpeciesDB.Nature.Insect: if (r < 0.35f) Begin(Doing.Graze, 6f); else if (r < 0.7f) Begin(Doing.Patrol, 10f); break;
                case SpeciesDB.Nature.Swamp: case SpeciesDB.Nature.Ooze: if (r < 0.6f) Begin(Doing.Rest, Random.Range(6f, 14f)); break;
                case SpeciesDB.Nature.Stone: Begin(Doing.Guard, Random.Range(10f, 20f)); break;
                case SpeciesDB.Nature.Pack: case SpeciesDB.Nature.Hunter: if (r < 0.4f) Begin(Doing.Patrol, 14f); else if (r < 0.6f) Begin(Doing.Rest, 9f); break;
                case SpeciesDB.Nature.Folk: if (r < 0.35f) Begin(Doing.Patrol, 12f); else if (r < 0.5f) Begin(Doing.Guard, 7f); else if (r < 0.65f) Begin(Doing.Rest, 9f); break;
                default: if (r < 0.45f) Begin(Doing.Patrol, 12f); else if (r < 0.6f) Begin(Doing.Guard, 6f); break;
            }
        }

        Animal Prey()
        {
            int n = Physics2D.OverlapCircle(Me, 8f, ContactFilter2D.noFilter, Buf); Animal best = null; float bd = 99f;
            for (int i = 0; i < n; i++) { var a = Buf[i] ? Buf[i].GetComponentInParent<Animal>() : null; if (a == null || a.friendly || a.species == "cat" || a.species == "dog" || Dead(a)) continue; var w = WorldInfo.Current; if (w != null && w.TownAt(a.transform.position) != null) continue; float d = ((Vector2)a.transform.position - Me).sqrMagnitude; if (d < bd) { bd = d; best = a; } }
            return best;
        }
        /// <summary>Two of a kind at peace in their den have a young one, now and then; never a crowd.</summary>
        bool Breed()
        {
            if (Time.time < _bred || !hasDen || _e.young || _s.egg == "") return false; _bred = Time.time + Random.Range(150f, 300f); int kin = 0, small = 0;
            foreach (var o in EnemyController.Active) if (o != null && o.typeId == _e.typeId && !o.health.IsDead && ((Vector2)o.transform.position - den).sqrMagnitude < 100f) { if (o.young) small++; else kin++; }
            if (kin < 2 || small > 0) return false; Bred++; BroodEgg.Lay(_e, _s.Young(_e.typeId), Around(1.8f), 14f, _s.egg, new Color(0.9f, 0.9f, 0.7f)); Begin(Doing.Guard, 14f); return true;
        }
        void OnHurt(DamageInfo d)
        {
            Leave(); if (d.amount <= 0 || _e.health.IsDead) return; _hurt = true;
            if (_e.young) foreach (var o in EnemyController.Active) if (o != null && !o.young && o.typeId == _e.typeId && ((Vector2)o.transform.position - Me).sqrMagnitude < 100f) { o.Alert(); o.Frenzy(8f); }           // you touched its child
            if (_e.Clever && !_e.young && Time.time > _fled && _e.rank == EnemyRank.Normal && _e.health.hp * 5 < _e.health.maxHP && _s.nature != SpeciesDB.Nature.Undead && _s.nature != SpeciesDB.Nature.Stone && _s.nature != SpeciesDB.Nature.Demon && _s.nature != SpeciesDB.Nature.Shadow && Alone() && Random.value < 0.35f)
            { _fled = Time.time + 40f; _e.GiveUp(den); _e.aggroRange = 2f; Begin(Doing.Flee, 7f); _e.aggroRange = 1.5f; }
        }
        bool Alone() { foreach (var o in EnemyController.Active) if (o != null && o != _e && !o.health.IsDead && !o.ally && ((Vector2)o.transform.position - Me).sqrMagnitude < 49f) return false; return true; }
    }
}
