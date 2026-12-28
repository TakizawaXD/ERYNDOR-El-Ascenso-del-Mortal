using UnityEngine;

namespace WoodsGame
{
    /// <summary>The exotic companion that walks (or flies) with you: follows, fights and helps as ExoticPets says.</summary>
    public class ExoticPet : MonoBehaviour
    {
        public static ExoticPet Current { get; private set; }
        public ExoticPets.Def def;
        SpriteRenderer _sr; Sprite[] _art; float _t, _nextBite, _nextGift, _nextLook, _anim; EnemyController _foe; float _y;

        /// <summary>Called by CatDirector: keeps the right companion next to the hero.</summary>
        public static void Tend(PlayerController p, PlayerState s)
        {
            if (Current != null && Current.def.id != s.pet) { Fx.Spawn(FxKind.Poof, Current.transform.position); Destroy(Current.gameObject); Current = null; }
            if (Current != null || string.IsNullOrEmpty(s.pet) || p.health.IsDead) return;
            var d = ExoticPets.Get(s.pet); if (d == null) return;
            var go = new GameObject("ExoticPet_" + d.id);
            go.transform.position = p.transform.position + new Vector3(0.9f, -0.2f);
            var e = go.AddComponent<ExoticPet>(); e.def = d; e.Build(); Current = e;
        }

        void Build()
        {
            _art = SouthLands.Art("Pets/" + def.id + "_anim_24x24");
            var body = new GameObject("Body"); body.transform.SetParent(transform, false); body.transform.localScale = Vector3.one * AnimalSize.Scale(def.id);
            _sr = body.AddComponent<SpriteRenderer>(); _sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var hero = PlayerController.Current.BodyRenderer; _sr.sortingLayerID = hero.sortingLayerID; _sr.sortingOrder = hero.sortingOrder;
            _nextGift = Time.time + 20f;
            if (def.id == "buho") LightGlow.Attach(transform, new Vector2(0, 1f), 4.2f, new Color(1f, 0.9f, 0.65f), 0.7f);
            if (def.id == "hada") LightGlow.Attach(transform, new Vector2(0, 1f), 2.4f, new Color(0.6f, 0.95f, 1f), 0.7f);
            if (def.id == "dragoncito") LightGlow.Attach(transform, new Vector2(0, 0.8f), 2f, new Color(1f, 0.55f, 0.2f), 0.5f);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Update()
        {
            var p = PlayerController.Current; if (p == null || GameManager.Paused || _art == null || _art.Length == 0) return;
            Vector2 me = transform.position, hero = p.transform.position;
            if (Vector2.Distance(me, hero) > 16f) { transform.position = hero; return; }
            bool fights = def.id == "perro" || def.id == "lobo_blanco" || def.id == "dragoncito";
            float reach = def.id == "dragoncito" ? 4.5f : 0.8f;
            if (fights && Time.time > _nextLook)
            {
                _nextLook = Time.time + 0.3f; _foe = null; float best = 6.5f;
                foreach (var e in EnemyController.Active)
                {
                    if (e == null || e.ally || e.health.IsDead) continue;
                    float d = Vector2.Distance(e.transform.position, hero); if (d < best) { best = d; _foe = e; }
                }
            }
            if (_foe != null && (_foe.health == null || _foe.health.IsDead)) _foe = null;
            Vector2 want = _foe != null ? (Vector2)_foe.transform.position : hero + new Vector2(0.95f, -0.15f);
            float far = Vector2.Distance(me, want), stop = _foe != null ? reach * 0.85f : 0.45f;
            bool moving = far > stop;
            if (moving)
            {
                me = Vector2.MoveTowards(me, want, def.speed * (far > 4f ? 1.4f : 1f) * Time.deltaTime);
                transform.position = me;
            }
            if (Mathf.Abs(want.x - me.x) > 0.05f) _sr.flipX = want.x < me.x;
            _anim += Time.deltaTime * (moving ? 10f : def.flies ? 7f : 2f);
            _sr.sprite = moving || def.flies ? _art[2 + (int)_anim % 4] : _art[(int)_anim % 2];
            _sr.transform.localPosition = new Vector3(0, def.flies ? 0.45f + 0.08f * Mathf.Sin(Time.time * 3f) : 0f);
            if (_foe != null && !moving && Time.time > _nextBite) Bite();
            Gift(p, me);
        }

        void Bite()
        {
            var s = GameManager.State; bool dragon = def.id == "dragoncito";
            _nextBite = Time.time + (dragon ? 2.6f : 1f);
            int dmg = Mathf.Max(1, Mathf.RoundToInt((1 + s.level / 6f) * (def.id == "perro" ? 1f : dragon ? 4f : 3f)));
            Vector2 at = _foe.Body, dir = (at - (Vector2)transform.position).normalized;
            _foe.health.Damage(new DamageInfo { amount = dmg, direction = dir, knockback = 1.5f, source = Team.Player, attacker = transform });
            if (dragon) { WeaponFx.ElementBurst(at, Element.Fire, 0.8f); Burning.Apply(_foe.health, 3); }
            else { Fx.Spawn(FxKind.Sparkle, at); Sfx.PlayAt("swing_light", at, 0.4f); }
        }

        void Gift(PlayerController p, Vector2 me)
        {
            if (Time.time < _nextGift) return;
            var s = GameManager.State;
            switch (def.id)
            {
                case "hada": _nextGift = Time.time + 12f; if (s.hp < s.maxHP && !p.health.IsDead) { p.Heal(1); Fx.Spawn(FxKind.Sparkle, p.Body); } break;
                case "zorro":
                    _nextGift = Time.time + 90f; int c = Random.Range(4, 10) + s.level / 4; s.coins += c;
                    UIRoot.Popup(me + Vector2.up, "+" + c, UIRoot.Gold); Sfx.Play("coin", 0.5f); break;
                case "cerdito":
                    _nextGift = Time.time + 70f; if (Interior.Current == null) { string[] found = { "bayas", "bayas", "seta_azul", "seta_roja" }; Pickup.DropMat(found[Random.Range(0, found.Length)], me, 1); Fx.Spawn(FxKind.Dust, me); } break;
                case "perro":
                    _nextGift = Time.time + 150f; if (Interior.Current == null) Pickup.DropMat("carne", me, 1); break;
                default: _nextGift = Time.time + 999f; break;
            }
        }
    }
}
