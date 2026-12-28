using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What a land does to its beasts (2026-12-25). A mutation is seen (drawn on the body: Resources/Mutations, by Tools/CharAnim/mutaciones.py), named and
    /// felt: each one changes how the fight has to be fought. Elites wear bone armour, champions always carry a mutation, the golden ones blind.</summary>
    public class Mutation : MonoBehaviour
    {
        public enum Kind { Corrupto, Alfa, Ancestral, Colosal, Voraz, Sanguinario, Volcanico, Glacial }
        public static readonly string[] Names = { "CORRUPTO", "ALFA", "ANCESTRAL", "COLOSAL", "VORAZ", "SANGUINARIO", "VOLCÁNICO", "GLACIAL" };
        static readonly Color[] Glow = { new Color(0.6f, 1f, 0.25f), new Color(1f, 0.85f, 0.35f), new Color(0.75f, 0.8f, 0.7f), new Color(0.9f, 0.75f, 0.55f), new Color(1f, 0.5f, 0.35f), new Color(0.95f, 0.1f, 0.2f), new Color(1f, 0.5f, 0.12f), new Color(0.55f, 0.88f, 1f) };
        static readonly Color[] Skin = { new Color(0.82f, 1f, 0.7f), new Color(1f, 0.95f, 0.82f), new Color(0.82f, 0.86f, 0.82f), Color.white, new Color(1f, 0.88f, 0.82f), new Color(1f, 0.74f, 0.74f), new Color(1f, 0.82f, 0.7f), new Color(0.76f, 0.92f, 1f) };
        static readonly string[] Art = { "corrupto", "alfa", "ancestral", "colosal", "voraz", "sanguinario", "volcanico", "glacial" };
        public Kind kind; EnemyController _e; Health _hero; float _next, _mote; bool _broke; int _base; float _cool; float _k = 1f;

        /// <summary>Where each one is born: only the kinds a beast admits, and the ones its land gives.</summary>
        static bool Land(Kind k, char r) => k == Kind.Volcanico ? "g>A".IndexOf(r) >= 0 : k == Kind.Glacial ? "e56Ty".IndexOf(r) >= 0 : k == Kind.Corrupto ? "d$!VW+hM".IndexOf(r) >= 0 : true;
        public static void Maybe(EnemyController e, char region, bool sure)
        {
            var row = BeastDB.Get(e.typeId); int lvl = Nature.Of(e); if (e.isBoss || e.ally || e.TryGetComponent<Mutation>(out _)) return;
            if (!sure && (lvl < 11 || Random.value > Mathf.Lerp(0.05f, 0.2f, Mathf.InverseLerp(11, 60, lvl)))) return;
            var l = new List<Kind>(); if (row != null) { foreach (var k in row.mutations) if (Land(k, region)) l.Add(k); } else { l.Add(Kind.Alfa); l.Add(Kind.Sanguinario); if (Land(Kind.Corrupto, region)) l.Add(Kind.Corrupto); if (Land(Kind.Glacial, region)) l.Add(Kind.Glacial); if (Land(Kind.Volcanico, region)) l.Add(Kind.Volcanico); }
            if (l.Count > 0) Make(e, l[Random.Range(0, l.Count)]);
        }

        public static Mutation Make(EnemyController e, Kind k)
        {
            var m = e.gameObject.AddComponent<Mutation>(); m.kind = k; m._e = e; e.displayName += " " + Names[(int)k]; e.xpReward = Mathf.RoundToInt(e.xpReward * 1.6f); e.coins += e.coins / 2 + 2; e.tint = Skin[(int)k];
            float life = k == Kind.Colosal ? 1.8f : k == Kind.Ancestral ? 1.35f : k == Kind.Alfa ? 1.4f : 1.2f; e.maxHP = Mathf.RoundToInt(e.maxHP * life);
            if (k == Kind.Colosal) { e.transform.localScale *= 1.25f; e.chaseSpeed *= 0.88f; e.damage += 1 + e.damage / 4; e.knockbackResist = Mathf.Max(e.knockbackResist, 0.85f); }
            if (k == Kind.Alfa) { e.transform.localScale *= 1.12f; e.aggroRange += 2f; }
            if (k == Kind.Voraz) e.chaseSpeed *= 1.12f; if (k == Kind.Ancestral) e.knockbackResist = Mathf.Max(e.knockbackResist, 0.7f);
            m.Dress(Art[(int)k]); LightGlow.Attach(e.transform, new Vector2(0, 0.3f), 1.5f, Glow[(int)k], 0.6f, true); return m;
        }
        /// <summary>Bone plates for an elite that has no mutation.</summary>
        public static void Armour(EnemyController e) { if (e.isBoss || e.TryGetComponent<Mutation>(out _) || BeastDB.Get(e.typeId) == null) return; var w = e.gameObject.AddComponent<Worn>(); w.Put(e, "coraza"); }

        void Dress(string art) { var w = gameObject.AddComponent<Worn>(); w.Put(_e, art); }

        void Start() { _base = _e.damage; _cool = _e.attackCooldown; _e.health.Damaged += OnHurt; _e.health.Died += OnDied; if (_e.health.hp >= _e.health.maxHP) _e.health.Init(_e.maxHP); }
        void OnDestroy() { if (_e && _e.health) { _e.health.Damaged -= OnHurt; _e.health.Died -= OnDied; } if (_hero) _hero.Damaged -= OnHero; }

        void Update()
        {
            if (_hero == null && PlayerController.Current != null) { _hero = PlayerController.Current.health; _hero.Damaged += OnHero; }
            if (_e.health.IsDead || _e.Asleep || _e.Hidden || GameManager.Paused) return;
            if (Time.time > _mote && GfxSettings.ParticleMul > 0f) { _mote = Time.time + 0.22f / GfxSettings.ParticleMul; Vector2 at = (Vector2)transform.position + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 1.1f)) * _e.Scale; Motes.One(at, new Vector2(0, kind == Kind.Glacial || kind == Kind.Sanguinario || kind == Kind.Corrupto ? -0.5f : 0.7f), Glow[(int)kind], 0.8f, 1f); }
            if (Time.time < _next) return; _next = Time.time + 1.2f; Vector2 me = transform.position; var p = PlayerController.Current; float d = p ? Vector2.Distance(me, p.transform.position) : 99f;
            if (kind == Kind.Alfa && _e.Engaged) { foreach (var o in EnemyController.Active) if (o != null && o != _e && !o.ally && !o.isBoss && ((Vector2)o.transform.position - me).sqrMagnitude < 49f && !o.health.IsDead) { o.Frenzy(2f); if (!o.Engaged) o.Alert(); } }
            if (kind == Kind.Volcanico && _e.Engaged && d < 9f) GroundPool.Put(me, 0.7f, 2.4f, Mathf.Max(1, _e.damage / 3), Element.Fire, Glow[6]);
            if (kind == Kind.Glacial && d < 2.6f * _e.Scale && p != null) { StatusFx.Apply(p.health, "congelacion", 2f, true); }
        }
        void OnHurt(DamageInfo d)
        {
            if (_e.health.IsDead) return; float k = _e.health.hp / (float)Mathf.Max(1, _e.health.maxHP);
            if (kind == Kind.Sanguinario) { _e.attackCooldown = _cool * Mathf.Lerp(0.5f, 1f, k); _e.damage = _base + Mathf.RoundToInt(_base * 0.4f * (1f - k)); }
            if (kind == Kind.Ancestral && !_broke) { if (k > 0.5f) _e.health.Heal(Mathf.RoundToInt(d.amount * 0.35f)); else { _broke = true; Motes.Burst(_e.Body, Glow[2], 24, 4f, false); Sfx.Play("break", 0.8f); GetComponent<Worn>()?.Off(); _e.chaseSpeed *= 1.2f; } }
        }
        void OnHero(DamageInfo d)
        {
            if (!_e || _e.health.IsDead || d.attacker == null || d.attacker.GetComponentInParent<EnemyController>() != _e) return;
            if (kind == Kind.Voraz) { _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 9)); _k = Mathf.Min(1.25f, _k * 1.06f); if (_k < 1.25f) _e.transform.localScale *= 1.06f; Motes.Burst(_e.Body, Glow[4], 10, 2f); }
            if (kind == Kind.Corrupto) StatusFx.Apply(_hero, "corrosion", 4f);
        }
        void OnDied()
        {
            Vector2 at = transform.position; int dmg = Mathf.Max(1, _e.damage / 2);
            if (kind == Kind.Corrupto) GroundPool.Put(at, 1.5f, 5f, dmg, Element.Venom, Glow[0]); if (kind == Kind.Volcanico) GroundPool.Put(at, 1.7f, 4f, dmg, Element.Fire, Glow[6]);
            if (kind == Kind.Glacial) { Motes.Ring(at, Glow[7], 28, 5f); var p = PlayerController.Current; if (p && Vector2.Distance(at, p.transform.position) < 2.6f) StatusFx.Apply(p.health, "congelacion", 2f, true); }
            if (_hero) { _hero.Damaged -= OnHero; _hero = null; }
        }
    }

    /// <summary>A drawing worn on the back of a creature: follows its frame, its side and its colour, just over or under the body.</summary>
    public class Worn : MonoBehaviour
    {
        SpriteRenderer _b, _o; Sprite[] _f; Sprite _seen; float _phase; static readonly Dictionary<Sprite, Vector4> _box = new Dictionary<Sprite, Vector4>();
        public void Put(EnemyController e, string art)
        {
            _phase = Random.value * 4f; _b = e.GetComponentInChildren<SpriteRenderer>(); _f = SouthLands.Art("Mutations/" + art + "_anim_32x32"); if (_b == null || _f == null || _f.Length == 0) return;
            var g = new GameObject("Worn"); g.transform.SetParent(_b.transform, false); _o = g.AddComponent<SpriteRenderer>(); _o.sharedMaterial = _b.sharedMaterial; _o.sortingLayerID = _b.sortingLayerID; _o.spriteSortPoint = SpriteSortPoint.Pivot;
        }
        public void Off() { if (_o) Destroy(_o.gameObject); }
        /// <summary>The painted box of a frame, from its mesh: x centre, top, width, height in units from the pivot.</summary>
        static Vector4 Box(Sprite s)
        {
            if (_box.TryGetValue(s, out var v)) return v; float x0 = 99, x1 = -99, y0 = 99, y1 = -99; foreach (var p in s.vertices) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            v = new Vector4((x0 + x1) / 2, y1, x1 - x0, y1 - y0); _box[s] = v; return v;
        }
        void LateUpdate()
        {
            if (_o == null || _b == null || _b.sprite == null) return; _o.enabled = _b.enabled; bool left = _b.sprite.name.IndexOf("_Left") >= 0 != _b.flipX;
            if (_b.sprite != _seen) { _seen = _b.sprite; var q = Box(_seen); float k = Mathf.Clamp(q.z * 0.45f, 0.8f, 2.4f); _o.transform.localScale = new Vector3(k / 2f * (left ? -1 : 1), k / 2f, 1); _o.transform.localPosition = new Vector3(q.x + (left ? 1 : -1) * q.z * 0.14f, q.y - k * 0.42f, 0); }
            _o.sprite = _f[(int)(Time.time * 7f + _phase) % _f.Length]; _o.sortingOrder = _b.sortingOrder - 1; var c = _b.color; _o.color = new Color(1, 1, 1, c.a);
        }
    }
}
