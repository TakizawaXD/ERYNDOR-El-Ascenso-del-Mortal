using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The fight of the Mother of Blood (2026-12-25). Art: Tools/CharAnim/madre.py -> Resources/GiantFx/madre_*.
    /// Everything she does is made of blood, and all of it feeds her:
    ///   scythe    sweeps that let go of waves of blood          thorns  lines of blood spikes that chase you
    ///   rain      drops that leave pools on the floor           claws   three lunges in a row; the last leaves her open
    ///   harvest   a vein tied to your chest: she drinks until you get far enough to break it
    ///   brood     eggs that hatch her children; while one is whole she is protected
    ///   sink      she melts into a pool that hunts you and bursts out from under your feet
    ///   heart     her heart beats and every beat is a ring that crosses the room
    /// She never says what comes next: her body shows it.</summary>
    public partial class BossBrain
    {
        readonly List<BloodEgg> _eggs = new List<BloodEgg>();
        readonly List<BloodPool> _pools = new List<BloodPool>();
        public bool Mother => _kind == "madre";
        public IReadOnlyList<BloodEgg> Eggs { get { _eggs.RemoveAll(e => e == null); return _eggs; } }
        public int Pools { get { _pools.RemoveAll(x => x == null); return _pools.Count; } }
        /// <summary>The vein is tied to the hero right now.</summary>
        public bool Drinking { get; private set; }

        void MotherMoves(PlayerController p, List<System.Func<IEnumerator>> m)
        {
            m.Add(() => Scythe(p)); m.Add(() => Thorns(p)); m.Add(() => BloodRain(p, 4 + Phase * 2)); m.Add(() => Claws(p));
            if (Phase >= 2) { m.Add(() => Harvest(p)); m.Add(() => Brood(p)); m.Add(() => Sink(p)); }
            if (Phase >= 3) m.Add(() => Heart(p));
        }
        IEnumerator MotherMove(string move, PlayerController p) =>
            move == "scythe" ? Scythe(p) : move == "thorns" ? Thorns(p) : move == "rain" ? BloodRain(p, 8) : move == "claws" ? Claws(p) : move == "harvest" ? Harvest(p) : move == "brood" ? Brood(p) : move == "sink" ? Sink(p) : move == "heart" ? Heart(p) : null;

        IEnumerator Scythe(PlayerController p)
        {
            Say("", "scythe", 1.4f + Phase * 0.45f, p, "strike", 9f); yield return new WaitForSeconds(0.42f);
            for (int k = 0; k < Phase + 1 && p != null && !_e.health.IsDead; k++)
            {
                Vector2 aim = To(p); _e.Face(aim); if (k > 0) _pose.Play("strike", 13f); Sfx.PlayAt("heavy_swing", transform.position, 1f); Strike(_e.Body + aim * 1.5f, 1.9f, Dmg(2));
                if (Phase < 3) Fire("crescent", _e.Body + aim * 1.4f, aim, 7.5f); else for (int i = -1; i <= 1; i++) Fire("crescent", _e.Body + aim * 1.4f, Rot(aim, i * 24f), 7f, 0.85f);
                yield return new WaitForSeconds(0.45f);
            }
            _pose.Stop();
        }

        IEnumerator Thorns(PlayerController p)
        {
            Say("", "thorns", 1.7f, p); _e.PlayAnim("HeavyAttack"); yield return new WaitForSeconds(0.4f); CameraFollow.Shake(0.3f, 0.1f); Sfx.Play("quake", 0.7f);
            for (int l = 0; l < Phase && p != null; l++)
            {
                Vector2 at = transform.position, aim = To(p);                       // each line turns a little toward you as it grows
                for (int i = 0; i < 9; i++) { at += aim * 1.02f; if (p != null) aim = Vector3.RotateTowards(aim, (Feet(p) - at).normalized, 0.22f, 0f); Mark(at, 0.68f, 0.32f + i * 0.09f, Dmg(2), "spike", 0.9f + (i % 3) * 0.12f); }
                yield return new WaitForSeconds(0.38f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator BloodRain(PlayerController p, int n)
        {
            Say("", "rain", 1.5f, p, "roar", 8f); Sfx.Play("boss_roar", 0.7f); yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < n && p != null; i++) { StartCoroutine(Drop(i % 3 == 0 ? Feet(p) : Feet(p) + Random.insideUnitCircle * 4f, i % 2 == 0)); yield return new WaitForSeconds(0.17f); }
            yield return new WaitForSeconds(0.7f);
        }
        IEnumerator Drop(Vector2 at, bool stays)
        {
            Mark(at, 0.95f, 0.85f, Dmg(1), ""); yield return new WaitForSeconds(0.55f); Put("fall", at + Vector2.down * 0.2f, 1f, 13f, 92); yield return new WaitForSeconds(0.32f); Sfx.PlayAt("spit", at, 0.6f);
            if (stays) Spill(at);
        }
        void Spill(Vector2 at)
        {
            if (Pools >= 7 || !Room(at)) return; var g = Put("pool", at, 0.8f, 9f, -24, true); if (g == null) return; g.name = "BloodPool"; var b = g.AddComponent<BloodPool>(); b.owner = _e; b.damage = Mathf.Max(1, Dmg(0)); _pools.Add(b);
        }

        IEnumerator Claws(PlayerController p)
        {
            Say("", "claws", 2.6f, p, "strike", 10f); yield return new WaitForSeconds(0.3f); bool hit = false;
            for (int k = 0; k < 3 && p != null && !_e.health.IsDead; k++)
            {
                Vector2 aim = To(p), from = transform.position, to = from; _e.Face(aim); _pose.Play("strike", 14f);
                for (float d = 2.6f; d > 0.4f; d -= 0.4f) if (Room(from + aim * d)) { to = from + aim * Mathf.Min(d, Mathf.Max(0.2f, Vector2.Distance(from, Feet(p)) - 1.3f)); break; }
                for (float t = 0; t < 0.16f; t += Time.deltaTime) { _e.PlaceAt(Vector2.Lerp(from, to, t / 0.16f)); yield return null; }
                int hp = p ? p.health.hp : 0; var s = Put("slash", _e.Body + aim * 1.7f, 1.25f, 18f, 96); if (s) s.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
                Sfx.PlayAt("heavy_swing", transform.position, 0.9f); Strike(_e.Body + aim * 1.5f, 1.7f, Dmg(1), 4f); if (p && p.health.hp < hp) hit = true; yield return new WaitForSeconds(k == 1 ? 0.5f : 0.3f);
            }
            _pose.Stop(); if (!hit) yield return Kneel(2.2f, "");
        }

        /// <summary>A vein ties you to her: she drinks a little of you, over and over, until you stretch it too far.</summary>
        IEnumerator Harvest(PlayerController p)
        {
            Say("", "harvest", 5f, p, "roar", 6f, true); Sfx.Play("dng_whisper"); Motes.Gather(_e.Body, fxColor, 26, 3f, 0.6f); yield return new WaitForSeconds(0.55f); if (p == null) yield break;
            var links = new List<Transform>(); var f = PackFx.Frames(G + "madre_vein"); float reach = Mathf.Max(5.4f, Vector2.Distance(_e.Body, p.Body) + 1.6f), bite = Time.time + 0.5f; bool broken = false; var rb = p.GetComponent<Rigidbody2D>();
            for (int i = 0; i < 18 && f.Length > 0; i++) { var l = new GameObject("vein"); l.transform.SetParent(Groot); var sr = l.AddComponent<SpriteRenderer>(); sr.sprite = f[i % f.Length]; sr.sortingOrder = 40; links.Add(l.transform); }
            Drinking = true;
            for (float t = 0; t < 4.2f && p != null && !p.health.IsDead && !_e.health.IsDead; t += Time.deltaTime)
            {
                _e.Hold(0.3f); Vector2 me = _e.Body + Vector2.up * 0.4f, d = me - p.Body; if (d.magnitude > reach) { broken = true; break; }
                if (rb && d.magnitude > 2f) rb.position += d.normalized * 1.1f * Time.deltaTime; Vector2 side = Vector2.Perpendicular(d.normalized);
                for (int i = 0; i < links.Count; i++) if (links[i]) { float q = (i + 1f) / (links.Count + 1f); links[i].position = Vector2.Lerp(me, p.Body, q) + side * Mathf.Sin(q * 9f - Time.time * 9f) * 0.16f; links[i].rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
                if (Time.time > bite)
                {
                    bite = Time.time + 0.55f;
                    if (p.health.Damage(new DamageInfo { amount = Mathf.Max(1, Dmg(0)), direction = d.normalized, knockback = 0f, source = _e.health.team, ranged = true, attacker = transform }))
                    { int got = _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 45)); if (got > 0) UIRoot.Popup(_e.Body + Vector2.up * 2.6f, "+" + got, fxColor); Sfx.PlayAt("spit", p.transform.position, 0.5f); }
                }
                yield return null;
            }
            Drinking = false; foreach (var l in links) if (l) { if (broken) Motes.Burst(l.position, fxColor, 3, 2f); Destroy(l.gameObject); }
            _pose.Stop(); if (broken) yield return Kneel(3.2f, "");
        }

        IEnumerator Brood(PlayerController p)
        {
            if (Eggs.Count > 0) { yield return Thorns(p); yield break; }
            Say("", "brood", 1.5f, p, "guard", 7f); yield return new WaitForSeconds(0.6f); Vector2 me = transform.position; float a = Random.value * 360f;
            for (int i = 0; i < Phase; i++)
                for (int k = 0; k < 12; k++)
                {
                    Vector2 at = me + Rot(Vector2.right, a + i * 360f / Phase + k * 17f) * Random.Range(2.8f, 4.2f); if (!Room(at)) continue;
                    var g = Put("egg", at, 1f, 6f, 0, true); if (g == null) break; g.name = "BloodEgg"; var e = g.AddComponent<BloodEgg>(); e.Set(_e, Mathf.Max(5, _e.health.maxHP / 14), 7f, () => Hatch(at)); _eggs.Add(e); Motes.Burst(at, fxColor, 16, 3f); break;
                }
            Sfx.Play("summon"); yield return new WaitForSeconds(0.6f); _pose.Stop();
        }
        void Hatch(Vector2 at)
        {
            _spawned.RemoveAll(x => x == null || x.health.IsDead); if (minions.Length == 0 || _spawned.Count >= maxMinions) return; var pf = GameAssets.I ? GameAssets.I.EnemyPrefab(minions[Random.Range(0, minions.Length)]) : null; if (pf == null) return;
            var m = Instantiate(pf, at, Quaternion.identity).GetComponent<EnemyController>(); m.spawned = true; m.summoner = _e; m.activeAt = ActiveTime.Always; m.Setup(EnemyRank.Normal, Mathf.Max(2, GameManager.State.Threat), false); m.aggroRange = 12f; _spawned.Add(m);
        }

        /// <summary>She melts: the pool comes for you, and what comes out of it is her.</summary>
        IEnumerator Sink(PlayerController p)
        {
            Say("", "sink", 4.4f, p, "guard", 8f); yield return new WaitForSeconds(0.45f); var c = GetComponent<Collider2D>(); var sr = _art ? _art.GetComponent<SpriteRenderer>() : null; Vector2 back = transform.position, at = back; _e.health.SetInvulnerable(true); if (c) c.enabled = false;
            Put("geyser", at, 1f, 16f, 92); Sfx.PlayAt("spit", at, 1f); yield return new WaitForSeconds(0.2f); if (sr) sr.enabled = false; var pool = Put("pool", at, 1.15f, 9f, -23, true); float drip = 0f;
            for (float t = 0; t < 1.9f && p != null && !_e.health.IsDead; t += Time.deltaTime)
            {
                Vector2 to = Vector2.MoveTowards(at, Feet(p), (4.6f + Phase * 0.5f) * Time.deltaTime); if (WorldInfo.Current == null || WorldInfo.Current.Walkable(to)) at = to; if (pool) pool.transform.position = at; _e.Hold(0.3f);
                if (Time.time > drip) { drip = Time.time + 0.09f; Motes.One(at + Random.insideUnitCircle * 0.9f, Vector2.up * 1.3f, fxColor, 0.5f, 2f, false); }
                yield return null;
            }
            Vector2 up = at; for (int i = 0; i < 12 && !Room(up); i++) up = Vector2.Lerp(up, back, 0.2f); if (!Room(up)) up = back; if (pool) pool.transform.position = up; Mark(up, 2f, 0.55f, Dmg(4), "geyser", 1.25f); yield return new WaitForSeconds(0.55f);
            _e.PlaceAt(up); if (sr) sr.enabled = true; if (c) c.enabled = true; _e.health.SetInvulnerable(false); if (pool) Destroy(pool); CameraFollow.Shake(0.4f, 0.2f); Sfx.Play("hammer_slam"); _pose.Play("roar", 11f);
            int n = 6 + Phase * 2; for (int i = 0; i < n; i++) Fire("bolt", up + Vector2.up * 0.8f, Rot(Vector2.right, i * 360f / n), 6f); if (Phase >= 3) Spill(up); yield return new WaitForSeconds(0.6f); _pose.Stop();
        }

        /// <summary>Three beats: every one sends a ring of blood across the floor. Roll through it.</summary>
        IEnumerator Heart(PlayerController p)
        {
            Say("", "heart", 4.6f, p, "rage", 8f, true); Sfx.Play("boss_phase", 0.7f); CameraFollow.Shake(0.5f, 0.06f); yield return new WaitForSeconds(0.8f); Vector2 c = transform.position;
            for (int k = 0; k < 4 && p != null && !_e.health.IsDead; k++)
            {
                Put("nova", c, 1.35f, 8.5f, -10); Sfx.Play("quake", 0.8f); CameraFollow.Shake(0.15f, 0.12f); Motes.Ring(c, fxColor, 30, 6f); bool hit = false;
                for (float t = 0; t < 0.8f; t += Time.deltaTime)
                {
                    _e.Hold(0.3f); float r = Mathf.Lerp(1.6f, 6.1f, t / 0.8f);
                    if (!hit && p != null) { Vector2 d = Feet(p) - c; if (Mathf.Abs(new Vector2(d.x, d.y * 1.45f).magnitude - r) < 0.5f && !p.health.Invulnerable) { hit = true; p.health.Damage(new DamageInfo { amount = Dmg(2), direction = d.normalized, knockback = 6f, source = _e.health.team, heavy = true, ranged = true, attacker = transform }); } }
                    yield return null;
                }
                yield return new WaitForSeconds(0.12f);
            }
            yield return Kneel(3.4f, "");
        }
    }

    /// <summary>Blood left on the floor: it bites once a second whoever of the other side stands in it.</summary>
    public class BloodPool : MonoBehaviour
    {
        public EnemyController owner; public int damage = 1; public float life = 8f; float _next; SpriteRenderer _sr;
        void Awake() { _sr = GetComponent<SpriteRenderer>(); _next = Time.time + 0.5f; }
        void Update()
        {
            if (GameManager.Paused) return; life -= Time.deltaTime; if (life <= 0f || owner == null || owner.health.IsDead) { Destroy(gameObject); return; }
            if (_sr) _sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(life)); if (Time.time < _next) return; _next = Time.time + 0.9f;
            Combat.Hit(transform.position, 0.95f, new DamageInfo { amount = damage, source = owner.health.team, ranged = true }, owner.transform);
        }
    }

    /// <summary>An egg of the Mother: break it before it hatches. While one is whole, blows barely reach her.</summary>
    public class BloodEgg : MonoBehaviour
    {
        EnemyController _o; float _until, _beat; System.Action _hatch; Health _h; bool _gone;
        public Health Health => _h;
        public void Set(EnemyController o, int hp, float seconds, System.Action hatch)
        {
            _o = o; _until = Time.time + seconds; _hatch = hatch; gameObject.layer = o.gameObject.layer; GetComponent<SpriteRenderer>().spriteSortPoint = SpriteSortPoint.Pivot;
            var c = gameObject.AddComponent<BoxCollider2D>(); c.size = new Vector2(1.7f, 1.3f); c.offset = new Vector2(0, 0.7f); _h = gameObject.AddComponent<Health>(); _h.team = o.health.team; _h.Init(hp); _h.Died += () => Burst(false);
            LightGlow.Attach(transform, new Vector2(0, 0.9f), 2.6f, new Color(1f, 0.2f, 0.28f), 0.7f, true);
        }
        void Burst(bool born)
        {
            if (_gone) return; _gone = true; Vector2 at = transform.position; Motes.Burst(at + Vector2.up * 0.7f, new Color(0.9f, 0.1f, 0.2f), 28, 4f, false); PackFx.Play("GiantFx/madre_geyser", at, Color.white, 0.6f, 18f, 92); Sfx.PlayAt("spit", at, 0.9f); if (born) _hatch?.Invoke(); Destroy(gameObject);
        }
        void Update()
        {
            if (GameManager.Paused || _gone) return; if (_o == null || _o.health.IsDead) { Burst(false); return; } if (Time.time > _until) { Burst(true); return; }
            if (Time.time > _beat) { _beat = Time.time + Mathf.Lerp(0.2f, 0.7f, (_until - Time.time) / 7f); Motes.Burst((Vector2)transform.position + Vector2.up * 0.8f, new Color(1f, 0.25f, 0.3f), 3, 1.4f, false); }
        }
    }
}
