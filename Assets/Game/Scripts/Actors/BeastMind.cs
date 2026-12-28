using UnityEngine;

namespace WoodsGame
{
    /// <summary>How the beasts of the bestiary live (2026-12-25), on top of the way they fight: some stalk you before they strike, some guard a nest, some own a piece of land and
    /// will not leave it, some lie still until you are close, and the pack hunters run for help when it goes badly.</summary>
    public class BeastMind : MonoBehaviour
    {
        public BeastDB.Row row; EnemyController _e; Vector2 _home; float _next, _calm, _speed; bool _called, _stalking; GameObject _nest; float _aggro;
        /// <summary>It came to help: it does not call another one.</summary>
        public void Called() => _called = true;
        const float Territory = 13f;
        void Start()
        {
            _e = GetComponent<EnemyController>(); row = row ?? BeastDB.Get(_e.typeId); if (row == null) { Destroy(this); return; } _home = transform.position; _speed = _e.chaseSpeed; _aggro = _e.aggroRange;
            _e.health.Damaged += OnHurt; if (Has(BeastDB.Way.Nest) && _e.spawned && !_e.isBoss && Random.value < 0.55f) Nest(); if (Has(BeastDB.Way.Still)) _e.aggroRange *= 0.75f;
        }
        void OnDestroy() { if (_e && _e.health) _e.health.Damaged -= OnHurt; if (_nest) Destroy(_nest); }
        bool Has(BeastDB.Way w) => (row.way & w) != 0;

        void Update()
        {
            if (Time.time < _next || _e.health.IsDead || _e.ally || GameManager.Paused) return; _next = Time.time + 0.25f; var p = PlayerController.Current; if (p == null) return;
            Vector2 me = transform.position, him = p.transform.position; float d = Vector2.Distance(me, him);
            if (Has(BeastDB.Way.Stalk))
            {
                // creeps while you look the other way or are fresh; the moment you turn your back, or it is close enough, it comes
                bool seen = Vector2.Dot(p.facing, (me - him).normalized) > 0.3f; bool stalk = _e.Engaged && d > 4.2f && d < 10f && _calm < Time.time && seen && _e.health.hp >= _e.health.maxHP;
                if (stalk != _stalking) { _stalking = stalk; _e.chaseSpeed = _speed * (stalk ? 0.42f : 1.12f); if (!stalk && d < 6f) Motes.Burst(me, new Color(0.7f, 0.6f, 0.45f), 8, 2.5f, false); }
            }
            if (Has(BeastDB.Way.Land) && !_e.isBoss && (him - _home).sqrMagnitude > Territory * Territory && d > 5f && _e.Engaged) { _e.aggroRange = 2.5f; _e.GiveUp(_home); }      // its land ends here
            else if (_e.aggroRange < _aggro * 0.7f && d < Territory) _e.aggroRange = _aggro;
            if (_nest != null && d < 9f && (him - (Vector2)_nest.transform.position).sqrMagnitude < 9f && !_e.Engaged) { _e.aggroRange = _aggro * 1.6f; _e.Alert(); }
        }
        void OnHurt(DamageInfo d)
        {
            _calm = Time.time + 12f; if (_e.health.IsDead) return;
            if (!Has(BeastDB.Way.Help) || _called || _e.health.hp * 10 > _e.health.maxHP * 3) return; _called = true;
            Sfx.Voice(_e, "alert", 1f); Motes.Ring(transform.position, new Color(1f, 0.9f, 0.6f), 20, 6f); Vector2 me = transform.position; int came = 0;
            foreach (var o in EnemyController.Active.ToArray()) if (o != null && o != _e && !o.ally && !o.isBoss && !o.health.IsDead && o.kind == _e.kind && ((Vector2)o.transform.position - me).sqrMagnitude < 14f * 14f) { o.Alert(); came++; }
            if (came == 0 && _e.spawned && SpawnDirector.Current != null) SpawnDirector.Current.Answer(_e);       // nobody near: one more comes from the woods
        }

        /// <summary>A nest beside it: breaking it feeds you, and brings everything that heard.</summary>
        void Nest()
        {
            var wi = WorldInfo.Current; Vector2 at = _home + Random.insideUnitCircle.normalized * 1.8f; if (wi == null || !wi.Walkable(at) || !Walker.Open(at)) return; var art = SouthLands.Art("Mutations/nido_anim_32x32"); if (art == null || art.Length == 0) return;
            _nest = new GameObject("Nest"); _nest.transform.position = at; var sr = _nest.AddComponent<SpriteRenderer>(); sr.sprite = art[(int)row.tier % art.Length]; sr.spriteSortPoint = SpriteSortPoint.Pivot; if (_e.BodySprite) { sr.sortingLayerID = _e.BodySprite.sortingLayerID; sr.sharedMaterial = _e.BodySprite.sharedMaterial; }
            var n = _nest; Spot.Add(_nest, () => { if (n == null) return; _e.Alert(); foreach (var o in EnemyController.Active) if (o != null && !o.isBoss && !o.ally && o.typeId == _e.typeId) { o.Alert(); o.Frenzy(8f); } Pickup.GrantOrDrop("huevo", 1 + row.tier / 2, n.transform.position); foreach (var (id, c) in row.loot) if (Random.value < c * 0.6f) Pickup.GrantOrDrop(id, 1, n.transform.position); Motes.Burst(n.transform.position, new Color(0.8f, 0.7f, 0.5f), 16, 3f, false); Sfx.Play("break", 0.7f); Destroy(n); }, 0.9f);
        }
    }
}
