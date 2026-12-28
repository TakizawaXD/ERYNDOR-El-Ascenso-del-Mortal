using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Passives that act by themselves (2026-12-07). Every class has four: blows that release something (a cutting
    /// wave every few hits, a lightning bolt on a critical), reactions (a burst of fire when you are hit, daggers when you
    /// roll, a shield or rage when you kill, a last stand when you are about to die) and an aura you can see around the hero
    /// (one that hurts whatever comes close, or one that protects and heals). Their damage grows like an active's (rank,
    /// attributes, ability bonuses), and what they deal never sets off another one.</summary>
    public partial class PlayerAbilities
    {
        /// <summary>Extra damage of a rage (Ejecutor, Sed de matanza...) while it lasts.</summary>
        public static float ProcFury => Current != null && Time.time < Current._furyUntil ? Current._furyAmount : 0f;
        /// <summary>Armour of the protecting auras.</summary>
        public static int ProcArmor => Current != null ? Current._wardArmor : 0;

        readonly List<SkillDef> _procs = new List<SkillDef>();
        readonly Dictionary<string, int> _hits = new Dictionary<string, int>();
        readonly Dictionary<string, float> _procReady = new Dictionary<string, float>();
        readonly Dictionary<string, GameObject> _rings = new Dictionary<string, GameObject>();
        int _procSig = -1;
        float _furyUntil, _furyAmount;
        int _wardArmor;
        static Sprite _ringSprite;

        /// <summary>The learned passives with an effect (rebuilt when the skills change).</summary>
        void RefreshProcs()
        {
            var s = S;
            if (s == null) return;
            int sig = s.skills.Count * 31 + (s.classId?.GetHashCode() ?? 0);
            if (sig == _procSig) return;
            _procSig = sig;
            _procs.Clear();
            foreach (var d in SkillDB.For(s.classId))
                if (d.proc != null && s.SkillRank(d.id) > 0) _procs.Add(d);
            // the rings of the auras: one per aura learned
            var keep = new HashSet<string>();
            foreach (var d in _procs)
                if (d.proc.when == ProcWhen.Aura) { keep.Add(d.id); if (!_rings.ContainsKey(d.id)) _rings[d.id] = MakeRing(d); }
            var drop = new List<string>();
            foreach (var kv in _rings) if (!keep.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var k in drop) { if (_rings[k]) Destroy(_rings[k]); _rings.Remove(k); }
            _wardArmor = 0;
            foreach (var d in _procs) if (d.proc.act == ProcDo.Ward) _wardArmor += Mathf.RoundToInt(d.proc.amount);
        }

        bool Ready(SkillDef d)
        {
            if (_procReady.TryGetValue(d.id, out var t) && Time.time < t) return false;
            if (d.proc.chance < 1f && Random.value > d.proc.chance) return false;
            _procReady[d.id] = Time.time + d.proc.cd;
            return true;
        }

        bool Alive => _p != null && _p.health != null && !_p.health.IsDead && Interior.Current == null;

        // ================================================================ triggers
        /// <summary>The hero (a blow, a shot, a skill) hurt an enemy.</summary>
        public void OnDealt(Health target, DamageInfo info)
        {
            if (!Alive || target == null) return;
            RefreshProcs();
            foreach (var d in _procs)
            {
                var p = d.proc;
                if (p.when == ProcWhen.Hit)
                {
                    _hits.TryGetValue(d.id, out int n); n++;
                    if (n >= Mathf.Max(1, p.every)) { n = 0; if (Ready(d)) Fire(d, target); }
                    _hits[d.id] = n;
                }
                else if (p.when == ProcWhen.Crit && info.crit && Ready(d)) Fire(d, target);
            }
        }

        public void OnKill(EnemyController e)
        { ContractKill(e);
            if (!Alive) return;
            RefreshProcs();
            foreach (var d in _procs) if (d.proc.when == ProcWhen.Kill && Ready(d)) Fire(d, e != null ? e.health : null);
        }

        public void OnRoll()
        {
            if (!Alive) return;
            RefreshProcs();
            foreach (var d in _procs) if (d.proc.when == ProcWhen.Roll && Ready(d)) Fire(d, null);
        }

        public void OnHurt()
        {
            if (!Alive) return;
            RefreshProcs();
            var h = _p.health;
            foreach (var d in _procs)
            {
                if (d.proc.when == ProcWhen.Hurt && Ready(d)) Fire(d, null);
                else if (d.proc.when == ProcWhen.LowHp && h.hp > 0 && h.hp <= h.maxHP * 0.3f && Ready(d)) Fire(d, null);
            }
        }

        float _nextAura;
        void ProcTick()
        {
            if (_p == null) return;
            RefreshProcs();
            bool show = Alive;
            foreach (var kv in _rings) if (kv.Value) { kv.Value.SetActive(show); if (show) SpinRing(kv.Value); }
            if (!show || Time.time < _nextAura) return;
            _nextAura = Time.time + 0.1f;
            foreach (var d in _procs)
            {
                if (d.proc.when != ProcWhen.Aura) continue;
                if (_procReady.TryGetValue(d.id, out var t) && Time.time < t) continue;
                _procReady[d.id] = Time.time + d.proc.interval;
                Fire(d, null);
            }
        }

        // ================================================================ effects
        int ProcRank(SkillDef d) => Mathf.Max(1, S.SkillRank(d.id));

        void Fire(SkillDef d, Health target)
        {
            var p = d.proc;
            Vector2 at = target != null ? (Vector2)target.transform.position + Vector2.up * 0.4f : _p.Body;
            var el = d.ability.element;
            Color c = p.color;
            int rank = ProcRank(d);
            switch (p.act)
            {
                case ProcDo.Burst:
                    if (target == null) at = _p.Body;
                    ProcHit(d, at, d.ability.radius, Power(d), el, 6f);
                    WeaponFx.Play("shockwave", at, c, Mathf.Clamp(d.ability.radius * 1.2f, 0.8f, 2.6f), 18f, 5);
                    if (el != Element.None) Burst(at, el, 1f); else WeaponFx.Play("impact", at, c, 1.2f, 18f, 121);
                    Sfx.PlayAt(el == Element.Fire ? "fireball" : "heavy_swing", at, 0.45f);
                    break;
                case ProcDo.Wave:
                {
                    Vector2 dir = target != null ? ((Vector2)target.transform.position - _p.Body).normalized : _p.AimDir;
                    if (dir.sqrMagnitude < 0.01f) dir = _p.AimDir;
                    ProcShots(d, dir, Mathf.Max(1, d.ability.count), 16f, false);
                    break;
                }
                case ProcDo.Ring:
                    ProcShots(d, _p.AimDir, Mathf.Max(3, d.ability.count), 360f, true);
                    if (p.amount > 0) { _p.health.Heal(Mathf.RoundToInt(p.amount * rank)); Fx.Spawn(FxKind.Heal, _p.Body); }
                    break;
                case ProcDo.Strike:
                {
                    int n = Mathf.Max(1, d.ability.count);
                    var spots = new List<Vector2>();
                    if (target != null && !target.IsDead) spots.Add(target.transform.position);
                    foreach (var e in EnemyController.Active)
                    {
                        if (spots.Count >= n) break;
                        if (e == null || e.ally || e.health.IsDead || (target != null && e.health == target)) continue;
                        if (Vector2.Distance(e.transform.position, transform.position) < 6.5f) spots.Add(e.transform.position);
                    }
                    if (spots.Count == 0 && target != null) spots.Add(target.transform.position);
                    foreach (var s in spots) StartCoroutine(ProcStrike(d, s, c));
                    break;
                }
                case ProcDo.Heal:
                    if (_p.health.Heal(Mathf.RoundToInt(Mathf.Max(1, p.amount) * rank)) > 0) { Fx.Spawn(FxKind.Heal, _p.Body); UIRoot.Popup(_p.Body + Vector2.up * 0.8f, d.name.ToUpperInvariant(), c); }
                    break;
                case ProcDo.Shield:
                    _shieldHits = Mathf.Max(_shieldHits, Mathf.RoundToInt(p.amount) + rank - 1);
                    _shieldUntil = Mathf.Max(_shieldUntil, Time.time + Mathf.Max(4f, p.seconds));
                    Glow(c, _shieldUntil);
                    if (d.proc.when == ProcWhen.LowHp) { _p.health.Heal(5 * rank); Fx.Spawn(FxKind.Heal, _p.Body); }
                    UIRoot.Popup(_p.Body + Vector2.up * 0.9f, d.name.ToUpperInvariant(), c);
                    Sfx.Play("parry", 0.5f);
                    break;
                case ProcDo.Fury:
                    _furyAmount = p.amount * (1f + 0.5f * (rank - 1));
                    _furyUntil = Time.time + p.seconds;
                    WeaponFx.Play("legend", _p.Body, c, 1.2f, 22f, 121);
                    break;
                case ProcDo.Pulse:
                {
                    float r = d.ability.radius * (1f + 0.15f * (rank - 1));
                    int hit = ProcHit(d, transform.position, r, Power(d), el, 1.5f);
                    if (hit > 0) WeaponFx.Play("shockwave", transform.position, new Color(c.r, c.g, c.b, 0.55f), r, 20f, 5);
                    break;
                }
                case ProcDo.Ward:
                    if (_p.health.hp < _p.health.maxHP) { _p.health.Heal(rank); Fx.Spawn(FxKind.Heal, _p.Body); }
                    break;
            }
        }

        void ProcShots(SkillDef d, Vector2 dir, int n, float spread, bool ring)
        {
            var a = d.ability;
            var el = a.element;
            var prefab = ProjPrefab(a.proj, el);
            if (prefab == null) return;
            int dmg = Power(d);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = ring ? (Vector2)(Quaternion.Euler(0, 0, i * 360f / n) * dir)
                                 : (Vector2)(Quaternion.Euler(0, 0, n == 1 ? 0 : -spread / 2 + spread * i / (n - 1)) * dir);
                float speed = a.proj == "arrow" || a.proj == "dagger" ? 13f : 10f;
                var p = Projectile.Fire(prefab, _p.Body + v * 0.5f, v, speed, dmg, Team.Player, transform);
                if (p == null) continue;
                p.proc = true; p.element = el; p.pierce = a.pierce; p.life = 1.4f;
                p.impactFx = WeaponFx.ImpactOf(el);
                var sr = p.GetComponentInChildren<SpriteRenderer>();
                if (sr) sr.color = d.proc.color;
                WeaponFx.Trail(p.gameObject, d.proc.color, 0.12f);
            }
            Sfx.Play(a.proj == "arrow" || a.proj == "dagger" ? "bow_release" : "magic_burst", 0.45f);
        }

        IEnumerator ProcStrike(SkillDef d, Vector2 at, Color c)
        {
            var mark = WeaponFx.Play("runes", at, c, d.ability.radius, 16f, 6);
            yield return new WaitForSeconds(0.25f);
            if (mark) Destroy(mark);
            ProcHit(d, at, d.ability.radius, Power(d), d.ability.element, 3f);
            WeaponFx.Play("legend", at + Vector2.up * 0.4f, c, 1.1f, 22f, 121);
            Fx.Spawn(WeaponFx.ImpactOf(d.ability.element == Element.None ? Element.Holy : d.ability.element), at, 120);
            Sfx.PlayAt("hit", at, 0.4f);
        }

        /// <summary>Like HitArea, but its blows are marked: they never set off another passive.</summary>
        int ProcHit(SkillDef d, Vector2 c, float r, int dmg, Element el, float knock)
        {
            int n = 0;
            foreach (var col in Physics2D.OverlapCircleAll(c, r))
            {
                var h = col.GetComponentInParent<Health>();
                if (h == null || h.team == Team.Player || h.IsDead) continue;
                var ec = h.GetComponent<EnemyController>();
                if (ec != null && ec.ally) continue;
                bool crit = Random.value < S.CritChance + CritBonus;
                h.Damage(new DamageInfo { amount = crit ? dmg * 2 : dmg, direction = ((Vector2)h.transform.position - c).normalized, knockback = knock,
                                          source = Team.Player, crit = crit, element = el, attacker = transform, proc = true });
                n++;
            }
            return n;
        }

        // ================================================================ the aura rings
        static Sprite RingSprite()
        {
            if (_ringSprite) return _ringSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(d - (n / 2f - 3f)) / 1.6f);                 // the rim
                    float dash = Mathf.Repeat(ang * 8f / Mathf.PI, 2f) < 1.3f ? 1f : 0.35f;                     // dashed, so it can turn
                    float inner = d < n / 2f - 4f ? Mathf.Clamp01((d - n * 0.2f) / (n * 0.3f)) * 0.18f : 0f;    // a faint glow inside
                    float a = Mathf.Max(edge * dash, inner);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 2f);   // 2 units across at scale 1
            return _ringSprite;
        }

        GameObject MakeRing(SkillDef d)
        {
            var go = new GameObject("Aura_" + d.id);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            float r = d.ability.radius;
            go.transform.localScale = new Vector3(r, r * 0.6f, 1f);      // flattened: it lies on the ground
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RingSprite();
            var c = d.proc.color; c.a = 0.5f;
            sr.color = c;
            sr.sortingOrder = -9;
            return go;
        }

        void SpinRing(GameObject g)
        {
            var sr = g.GetComponent<SpriteRenderer>();
            float k = 0.38f + 0.14f * Mathf.Sin(Time.time * 2.4f);
            if (sr) { var c = sr.color; c.a = k; sr.color = c; }
            g.transform.localRotation = Quaternion.identity;               // the flattened ring cannot rotate: the dashes pulse instead
        }
    }
}
