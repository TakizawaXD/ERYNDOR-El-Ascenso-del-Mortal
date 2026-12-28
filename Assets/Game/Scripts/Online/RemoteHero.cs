using UnityEngine;

namespace WoodsGame
{
    /// <summary>Smooth movement and pose of something that arrives a few times a second.</summary>
    public class Glider
    {
        static readonly int P_Speed = Animator.StringToHash("Speed"), P_Moving = Animator.StringToHash("IsMoving");
        readonly Transform _t; readonly Animator _a; Vector2 _from, _to; float _at, _gap = 0.15f, _last; int _state, _norm; bool _any;
        public Vector2 Target => _to;
        public Glider(Transform t, Animator a) { _t = t; _a = a; }

        public void Got(Vector2 to, int v, int state, int norm)
        {
            float now = Time.unscaledTime; if (_any) _gap = Mathf.Lerp(_gap, Mathf.Clamp(now - _last, 0.05f, 1.1f), 0.4f);
            _last = _at = now; _from = _t.position; _to = to; if (!_any || Vector2.Distance(_from, to) > 7f) { _from = to; _t.position = to; } _any = true;
            if (_a == null || !_a.isActiveAndEnabled || _a.runtimeAnimatorController == null) return;
            _a.SetBool(P_Moving, v > 0); _a.SetFloat(P_Speed, v / 100f);
            if (state != 0 && (state != _state || norm + 5 < _norm) && _a.HasState(0, state)) _a.Play(state, 0, Mathf.Min(0.9f, norm / 100f));
            _state = state; _norm = norm;
        }

        public void Move(Rigidbody2D rb)
        {
            if (!_any) return;
            Vector2 p = Vector2.Lerp(_from, _to, (Time.unscaledTime - _at) / (_gap * 1.15f)); _t.position = p;
            if (rb) { rb.position = p; if (rb.bodyType != RigidbodyType2D.Static) rb.linearVelocity = Vector2.zero; }
        }
    }

    /// <summary>The hero of another player: his class, his weapon, his movements. Creatures can go for him; the blows he takes
    /// travel to his machine, where his own shield, dodge and armour decide.</summary>
    public class RemoteHero : Actor
    {
        LiveCoop.Mate _m; Glider _g; WeaponAnimationController _w; string _class = "", _weapon = ""; float _until;
        public LiveCoop.Mate Mate => _m;
        public static readonly System.Collections.Generic.List<RemoteHero> All = new System.Collections.Generic.List<RemoteHero>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static RemoteHero Make(LiveCoop.Mate m)
        {
            var p = PlayerController.Current; if (p == null || p.BodySprite == null) return null;
            var go = new GameObject("Aventurero " + m.name); go.SetActive(false); go.transform.position = m.at; go.transform.localScale = p.transform.localScale; go.layer = p.gameObject.layer;
            var src = p.BodySprite; var art = new GameObject("Art"); art.layer = src.gameObject.layer; art.transform.SetParent(go.transform, false);
            if (src.transform != p.transform) { art.transform.localPosition = src.transform.localPosition; art.transform.localScale = src.transform.localScale; }
            var sr = art.AddComponent<SpriteRenderer>(); sr.sprite = src.sprite; sr.sharedMaterial = GameAssets.I && src.sharedMaterial ? src.sharedMaterial : sr.sharedMaterial;
            sr.sortingLayerID = src.sortingLayerID; sr.sortingOrder = src.sortingOrder; sr.spriteSortPoint = src.spriteSortPoint;
            var an = art.AddComponent<Animator>(); if (GameAssets.I) an.runtimeAnimatorController = GameAssets.I.ClassController(string.IsNullOrEmpty(m.cls) ? KnightClass.Default : m.cls);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0f;
            var c = go.AddComponent<CapsuleCollider2D>(); c.isTrigger = true; c.size = new Vector2(0.5f, 0.9f); c.offset = new Vector2(0f, 0.45f);
            go.AddComponent<Health>(); go.AddComponent<WeaponAnimationController>();
            var h = go.AddComponent<RemoteHero>(); h._m = m; h.bodyHeight = p.bodyHeight; go.SetActive(true); h.Dress(m); return h;
        }

        protected override void Awake()
        {
            base.Awake(); health.team = Team.Player; health.intercept = Struck; rb.interpolation = RigidbodyInterpolation2D.None; _w = AnimCtrl as WeaponAnimationController; _g = new Glider(transform, anim);
        }

        public void Dress(LiveCoop.Mate m)
        {
            if (_w == null || anim == null || GameAssets.I == null || !isActiveAndEnabled) return;
            if (m.cls == _class && m.weapon == _weapon) return;
            var k = KnightClass.Get(m.cls); var ctrl = GameAssets.I.ClassController(m.cls); if (k == null || ctrl == null) return;
            if (m.cls != _class) { anim.runtimeAnimatorController = ctrl; _w.SetClass(ctrl, k.sprite); HeroSkin.Wear(sr, m.cls); }
            _class = m.cls; _weapon = m.weapon; var w = ItemDB.Get(m.weapon) ?? ItemDB.Get(k.startWeapon); if (w != null) _w.Equip(w, ItemDB.Get(m.bow), facing);
        }

        public void Got(CoopMsg m)
        {
            health.Sync(Mathf.Max(0, m.hp), Mathf.Max(1, m.mh)); if (!isActiveAndEnabled) { transform.position = _m.at; return; }
            Dress(_m); Face(new Vector2(m.fx, m.fy)); _g.Got(_m.at, m.v, m.a, m.r); Combo(m);
        }

        ComboPose _pose; int _combo, _comboAt;
        /// <summary>He is finishing a combo: the same drawings on his figure, with its effect.</summary>
        void Combo(CoopMsg m)
        {
            var c = ComboDB.ByHash(m.a); if (c == null) { _combo = 0; return; } if (_combo == m.a && m.r >= _comboAt) { _comboAt = m.r; return; }
            _combo = m.a; _comboAt = m.r; if (_w == null || sr == null) return; var k = KnightClass.Get(_class); if (k == null) return;
            _pose = ComboPose.On(gameObject, sr); var f = ComboArt.Frames(k.Skin, _w.CurrentSet, c, facing, anim ? anim.GetFloat("MoveX") : 1f, out bool flip); if (f == null) return;
            _pose.Play(c, f, flip, 1f, m.r / 100f); ComboArt.Effect(c, Body + facing * 0.6f, facing, 0.75f);
        }

        void Update() { _g.Move(rb); }
        protected override void FixedUpdate() { }
        protected override void OnDied() { }

        /// <summary>A blow from a creature that this machine moves: it is sent to him. Traps are each one's own business.</summary>
        bool Struck(DamageInfo d)
        {
            if (d.source != Team.Enemy || d.amount <= 0 || health.IsDead || Time.time < _until || LiveCoop.I == null) return false;
            _until = Time.time + 0.5f; LiveCoop.I.HitMate(_m.key, d); return true;
        }
    }
}
