using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The bodies of the world (2026-12-25): the look of every townsperson and adventurer placed on the map, borrowed by
    /// the passers-by. Only the drawing and its animator are copied, never the routine.</summary>
    public static class Looks
    {
        public class Look { public string name; public GameObject art; public bool fighter, lady; }
        static readonly List<Look> _all = new List<Look>(); static WorldInfo _of;
        static readonly string[] Royal = { "ingrid", "aurelio" };

        public static List<Look> All
        {
            get
            {
                if (_of == WorldInfo.Current && _all.Count > 0 && _all[0].art != null) return _all;
                _of = WorldInfo.Current; _all.Clear();
                foreach (var v in UnityEngine.Object.FindObjectsByType<Villager>(FindObjectsInactive.Include)) if (v.Def != null && Array.IndexOf(Royal, v.npcId) < 0) Add(v.gameObject, v.Def.sprite);
                foreach (var a in UnityEngine.Object.FindObjectsByType<Adventurer>(FindObjectsInactive.Include)) Add(a.gameObject, a.heroId);
                return _all;
            }
        }
        static void Add(GameObject from, string name)
        {
            if (string.IsNullOrEmpty(name) || _all.Exists(l => l.name == name)) return;
            var an = from.GetComponentInChildren<Animator>(true); if (an == null || an.gameObject == from || an.runtimeAnimatorController == null) return;
            _all.Add(new Look { name = name, art = an.gameObject, fighter = name.StartsWith("Hero") && name != "HeroPriestess" && name != "HeroWizard" });
        }
        public static Look Get(string name) => All.Find(l => l.name == name) ?? Any(false);
        public static Look Any(bool fighter)
        {
            var l = All; if (l.Count == 0) return null; int s = Random.Range(0, l.Count);
            for (int i = 0; i < l.Count; i++) { var k = l[(s + i) % l.Count]; if (k.fighter == fighter) return k; }
            return l[s];
        }
        public static Look Kid => All.Find(l => l.name == (Random.value < 0.5f ? "NpcNico" : "NpcPip")) ?? Any(false);
    }

    /// <summary>Somebody on foot who is not in NpcDB: a traveller, a guard on patrol, a child, a merchant, a mercenary. It walks to
    /// a goal without physics (it feels its way around walls), looks at the hero, says things, flees or fights, and goes back to a
    /// pool when nobody needs it.</summary>
    public class Walker : Interactable
    {
        public static readonly List<Walker> Live = new List<Walker>();
        static readonly Dictionary<string, Stack<Walker>> _pool = new Dictionary<string, Stack<Walker>>();
        static readonly Collider2D[] Hits = new Collider2D[8]; static readonly RaycastHit2D[] Rays = new RaycastHit2D[8];

        public string who = "Viajero", role = ""; public string[] lines = new string[0]; public Action<Walker> talk;
        public bool fighter, coward = true, busy, ghost; public float speed = 1.4f, sight = 6f; public int damage = 3; public Vector2 face = Vector2.down;
        public Vector2? Goal; public Transform follow; public float followGap = 1.3f; public Vector2 home;
        public bool Arrived => Goal == null; public bool Stuck { get; private set; }
        public bool Afraid => Time.time < _fear; public bool Fighting => _foe != null;
        public string cry = ""; public float leash = 14f; public bool march; public GuardSoul soul; public bool law; public Transform prey; public Action<Walker> orders;      // guards (2026-12-26): their shout, how far they chase, keep step behind the one they follow

        Looks.Look _look; BodyLook _sheets; bool _dressed; Animator _anim; SpriteRenderer _sr; SpriteRenderer _torch; LightGlow _glow; float _baseScale = 1f;
        float _nextFeel, _nextLook, _nextSay, _stuck, _swing, _slideUntil, _fear, _nextTorch; Vector2 _slide, _was, _way; EnemyController _foe; Vector2 _from;
        bool _hasAttack, _hasMove, _hasSpeed, _hasSit; readonly Footprints.Walker _feet = new Footprints.Walker();
        static readonly int PX = Animator.StringToHash("MoveX"), PY = Animator.StringToHash("MoveY"), PM = Animator.StringToHash("IsMoving"), PS = Animator.StringToHash("Speed"), PA = Animator.StringToHash("Attack"), PSit = Animator.StringToHash("IsSitting");

        public static Walker Rent(Looks.Look look, Vector2 at, string who, string role)
        {
            if (look == null || look.art == null) return null;
            Walker w = null;
            if (_pool.TryGetValue(look.name, out var st)) while (st.Count > 0 && w == null) w = st.Pop();
            if (w == null)
            {
                var go = new GameObject("Walker_" + look.name); go.SetActive(false); w = go.AddComponent<Walker>(); w._look = look;
                var art = Instantiate(look.art, go.transform); art.name = "Sprite"; art.transform.localPosition = look.art.transform.localPosition;
                foreach (var b in art.GetComponents<MonoBehaviour>()) if (!(b is BodyLook)) Destroy(b); w._sheets = art.GetComponent<BodyLook>(); if (w._sheets) w._sheets.enabled = true;      // its sheets come and go with the hero: without BodyLook it would keep the empty animator for ever foreach (Transform c in art.transform) if (c.name.StartsWith("Adorno")) Destroy(c.gameObject);
                w._anim = art.GetComponent<Animator>(); w._anim.enabled = true; w._sr = art.GetComponent<SpriteRenderer>(); w._sr.enabled = true; w._cloth = w._sr.sharedMaterial; w._foot = art.transform.localPosition;
                var shadow = look.art.transform.parent ? look.art.transform.parent.Find("Shadow") : null;
                if (shadow) { var s = Instantiate(shadow.gameObject, go.transform); s.transform.localPosition = shadow.localPosition; }
            }
            w.transform.position = at; w._was = at; w.home = at; w.who = who; w.role = role; w.lines = new string[0]; w.talk = null; w.Goal = null; w.follow = null; w.busy = w.ghost = w.law = false; w.prey = null; w.orders = null; w.Rise();
            w.fighter = look.fighter; w.coward = !look.fighter; w.cry = ""; w.leash = 14f; w.march = false; w.soul = null; w.Plain(); w.speed = 1.4f; w.damage = 3 + (GameManager.State != null ? GameManager.State.level / 3 : 0); w.face = Vector2.down; w.sight = 6f;
            w._foe = null; w._fear = 0; w._stuck = 0; w.Stuck = false; w._sr.color = Color.white; w.Size(1f); w.promptHeight = 1.7f; w._nextSay = Time.time + Random.Range(4f, 16f); w._swing = 0;
            w.gameObject.SetActive(true); if (w._sheets) w._sheets.Load(); w.Params(); if (w._hasSit) w._anim.SetBool(PSit, false); Live.Add(w); return w;
        }
        public void Return()
        {
            if (!Live.Remove(this)) return; Torch(false); gameObject.SetActive(false);
            if (!_pool.TryGetValue(_look.name, out var st)) _pool[_look.name] = st = new Stack<Walker>(); st.Push(this);
        }
        void OnDestroy() { Live.Remove(this); }

        public void Size(float k) { _baseScale = k; transform.localScale = new Vector3(k, k, 1); }
        public void Tint(Color c) { _sr.color = c; }
        public Sprite Portrait => _sr != null ? _sr.sprite : null;
        public void Sit(bool on) { if (_hasSit) _anim.SetBool(PSit, on); }

        // ------------------------------------------------------------ uniform and saddle
        Material _cloth; Vector3 _foot; SpriteRenderer _horse; Sprite[] _gait; float _step, _side = 1f; SortingGroup _group; string _realm;
        public SpriteRenderer Body => _sr; public string Realm => _realm; public string LookName => _look.name; public bool Mounted => _horse != null && _horse.gameObject.activeSelf;
        /// <summary>The colours of a kingdom on this body (a knight's armour; anybody else only takes a tint of them).</summary>
        /// <summary>Dressed as one of the people of a capital ("mirasol_f1"); the body must be that of Looks.Folk.</summary>
        public void Dress(string who) { Folk = who; HeroSkin.Folk(_sr, who); } public string Folk { get; private set; }
        /// <summary>Somebody of this kingdom, in its clothes: the same person for the same number. who: f1 f2 f3 (noble) m1 m2 m3 (noble) a (old) k (child), or null.</summary>
        public static Walker RentFolk(string realm, int h, Vector2 at, string name, string role, string who = null)
        {
            var l = Looks.All.Find(x => x.name == HeroSkin.FolkBase); if (l == null) return null; who ??= new[] { "f1", "m1", "f2", "m2", "a", "f1", "m2", "f2", "m1", "f3", "m3" }[(h & 0x7fffffff) % 11]; var w = Rent(l, at, name, role); if (w != null) w.Dress(realm + "_" + who); return w;
        }
        public void Uniform(string realm) { _realm = realm; if (RealmUniform.Wear(_sr, _look.name, realm)) { Group(true); RealmGarb.Put(_sr, realm); } else Tint(Color.Lerp(Color.white, RealmUniform.Field(realm), 0.3f)); }
        /// <summary>Drawn as one piece: whoever carries something above or rides sorts by their feet.</summary>
        public void Group(bool on) { if (_group == null) { if (!on) return; _group = gameObject.AddComponent<SortingGroup>(); _group.sortingLayerID = _sr.sortingLayerID; _group.sortingOrder = _sr.sortingOrder; } _group.enabled = on; }
        void Plain() { _realm = null; if (Folk != null) Dress(null); _sr.sharedMaterial = _cloth; _sr.SetPropertyBlock(null); RealmGarb.Put(_sr, null); if (_horse) { _horse.gameObject.SetActive(false); _leg.gameObject.SetActive(false); } _sr.transform.localPosition = _foot; Group(false); }
        /// <summary>In the saddle, on a horse drawn like the knights and dressed in their colours (Tools/reinos/monturas.py): the horse behind the
        /// rider, the rider's leg and the cloth it rests on in front.</summary>
        public void Ride(string realm)
        {
            _gait = RealmUniform.Art(realm, "montura", 12); if (_gait.Length < 12) return;
            if (_horse == null) { _horse = Steed("Caballo", -3); _leg = Steed("Caballo_pierna", 3); }
            _horse.gameObject.SetActive(true); _leg.gameObject.SetActive(true); Group(true); _side = Random.value < 0.5f ? -1f : 1f; _step = Random.value * 4f; promptHeight = 2.7f; Saddle(false, false);
        }
        SpriteRenderer _leg; static readonly int[] Bob = { 0, 0, 0, 1, 0, 1 };      // the horse's back rises these pixels in each drawing
        SpriteRenderer Steed(string n, int over) { var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<SpriteRenderer>(); s.sortingLayerID = _sr.sortingLayerID; s.sortingOrder = _sr.sortingOrder + over; return s; }
        void Saddle(bool moving, bool run)
        {
            _step += Time.deltaTime * (moving ? run ? 11f : 7f : 1.2f); int f = moving ? 2 + (int)_step % 4 : (int)_step % 2; _horse.sprite = _gait[f]; _leg.sprite = _gait[f + 6]; _horse.flipX = _leg.flipX = _side < 0;
            _sr.transform.localPosition = _foot + new Vector3(-0.25f * _side, (17 + Bob[f]) / 16f, 0);
        }
        /// <summary>Caught on something: a moment through it (a bush, a barrel), so that a round never ends against a tree.</summary>
        public void Slip() { ghost = true; _slideUntil = Time.time + 0.9f; _stuck = 0; Stuck = false; }
        void Params()
        {
            _hasAttack = _hasMove = _hasSpeed = _hasSit = false; _dressed = _sheets && _sheets.Loaded;
            foreach (var p in _anim.parameters) { if (p.nameHash == PA && p.type == AnimatorControllerParameterType.Trigger) _hasAttack = true; if (p.nameHash == PM) _hasMove = true; if (p.nameHash == PS) _hasSpeed = true; if (p.nameHash == PSit) _hasSit = true; }
        }

        public override bool CanInteract => talk != null || lines.Length > 0;
        public override float NearBias => 0.25f;                                  // named people and things first
        public override void Interact(PlayerController p)
        {
            Look(p.transform.position - transform.position);
            if (talk != null) talk(this); else UIRoot.ShowDialog(who.ToUpperInvariant() + ": " + lines[Random.Range(0, lines.Length)]);
        }
        public void Say(string t, float secs = 2.6f) { if (!string.IsNullOrEmpty(t) && Near(10f)) UIRoot.Say(Mounted ? _sr.transform : transform, t, secs); }
        public bool Near(float r) { var p = PlayerController.Current; return p != null && ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < r * r; }
        public void Swing() { if (_hasAttack) _anim.SetTrigger(PA); }

        protected override void Update()
        {
            base.Update(); if (_sheets && _sheets.Loaded != _dressed) Params();
            if (GameManager.Paused) return;
            Vector2 me = transform.position; bool night = DayNight.IsNight;
            if (Time.time > _nextTorch) { _nextTorch = Time.time + 1f; Torch(night && (role == "patrulla" || role == "guardia" || role == "caravana") && Interior.At(me) == null); }
            if (Down) return; if (prey != null) { if (orders != null) orders(this); else Hunt(me); return; } if (!law) Danger(me);
            Vector2? to = null; float v = speed;
            if (Afraid) { to = me + (me - _from).normalized * 3f; v = speed * 1.9f; }
            else if (_foe != null) { Vector2 d = _foe.Body - me; if (d.magnitude > 1.05f) { to = _foe.transform.position; v = speed * 1.8f; } else { Look(d); Fight(); } }
            else if (follow != null && march) { Vector2 d = (Vector2)follow.position - me; float far = d.magnitude; if (far > followGap * 0.8f) { to = follow.position; v = Mathf.Min(6f, speed * Mathf.Min(2.4f, far / followGap)); } if (far > 16f && !OnScreen(me)) { transform.position = (Vector2)follow.position - d.normalized; return; } }
            else if (follow != null) { Vector2 d = (Vector2)follow.position - me; if (d.magnitude > followGap) { to = follow.position; v = Mathf.Min(6f, speed * (d.magnitude > 3.5f ? 2.6f : 1.6f)); if (d.magnitude > 16f) { transform.position = (Vector2)follow.position + Vector2.left; return; } } }
            else if (Goal != null) { if ((Goal.Value - me).sqrMagnitude < 0.05f) Goal = null; else to = Goal; }
            if (busy && !law && _foe == null && !Afraid) to = null;
            if (to == null) { Anim(false); Idle(); return; }
            Step(me, to.Value, v);
        }

        void Idle()
        {
            var p = PlayerController.Current;
            if (p != null && Near(2.1f)) { Look(p.transform.position - transform.position); if (Time.time > _nextSay && lines.Length > 0 && !(CityLaw.I && CityLaw.I.Hunting) && Random.value < 0.5f) Say(lines[Random.Range(0, lines.Length)]); if (Time.time > _nextSay) _nextSay = Time.time + Random.Range(18f, 34f); }
            else Look(face);
        }

        void Step(Vector2 me, Vector2 to, float v)
        {
            Vector2 dir = (to - me).normalized;
            if (!ghost && Time.time > _nextFeel)
            {
                _nextFeel = Time.time + 0.12f; _way = dir;
                if (!Open(me + dir * 0.5f)) { _way = Vector2.zero; float side = _slideUntil > Time.time && Vector2.Dot(_slide, Vector2.Perpendicular(dir)) < 0 ? -1 : 1; for (int i = 1; i <= 4 && _way == Vector2.zero; i++) for (int s = 0; s < 2; s++) { Vector2 q = Quaternion.Euler(0, 0, i * 35f * side * (s == 0 ? 1 : -1)) * dir; if (Open(me + q * 0.5f)) { _way = q; _slide = q; _slideUntil = Time.time + 0.7f; break; } } }
                else if (_slideUntil > Time.time && Open(me + _slide * 0.5f)) _way = (_slide + dir * 0.4f).normalized;
                float far = (me - _was).magnitude; _was = me; _stuck = far < v * 0.04f ? _stuck + 0.12f : Mathf.Max(0, _stuck - 0.2f); Stuck = _stuck > 1.6f;
                if (Stuck && !OnScreen(me)) { ghost = true; _slideUntil = Time.time + 1.2f; }
                if (Stuck && Goal != null && follow == null && OnScreen(me)) { Goal = null; _stuck = 0; }
            }
            else if (ghost) { _way = dir; if (Time.time > _slideUntil && role != "caravana" && Open(me)) { ghost = false; _stuck = 0; } }
            if (_way == Vector2.zero) { Anim(false); return; }
            transform.position = me + _way * (v * Time.deltaTime); Look(_way); Anim(true, v > 2.3f);
            Footprints.Walk(me, _way * v, _feet, 0.34f);
        }

        /// <summary>Can somebody stand here: firm ground and nothing solid (people do not count).</summary>
        public static bool Open(Vector2 at, float r = 0.2f)
        {
            var wi = WorldInfo.Current; if (wi == null) return false; bool room = Interior.At(at) != null; if (!room && !wi.Walkable(at) && !(RealmCity.Contains(at) && RealmCity.Walkable(at))) return false;   // the streets of a capital are not wilderness, but its people walk them
            int n = Physics2D.OverlapCircle(at + Vector2.up * 0.15f, r, ContactFilter2D.noFilter, Hits);
            for (int i = 0; i < n; i++) { var c = Hits[i]; if (c == null || c.isTrigger || c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue; return false; }
            return true;
        }
        /// <summary>A straight walk from a to b with nothing solid in between.</summary>
        public static bool ClearWay(Vector2 a, Vector2 b)
        {
            var wi = WorldInfo.Current; Vector2 d = b - a; float len = d.magnitude; if (len < 0.1f) return true;
            for (float s = 0.5f; s < len; s += 0.8f) { Vector2 q = a + d / len * s; if (Interior.At(a) == null && !wi.Walkable(q) && !(RealmCity.Contains(q) && RealmCity.Walkable(q))) return false; }
            int n = Physics2D.CircleCast(a + Vector2.up * 0.15f, 0.2f, d / len, ContactFilter2D.noFilter, Rays, len);
            for (int i = 0; i < n; i++) { var c = Rays[i].collider; if (c == null || c.isTrigger || c.attachedRigidbody != null && c.attachedRigidbody.bodyType != RigidbodyType2D.Static) continue; return false; }
            return true;
        }

        // ------------------------------------------------------------ danger
        void Danger(Vector2 me)
        {
            if (Time.time < _nextLook) { if (_foe != null && (_foe.health == null || _foe.health.IsDead)) _foe = null; return; }
            _nextLook = Time.time + 0.35f; if (!fighter && !coward) return;
            EnemyController near = null; float best = sight * sight;
            foreach (var e in EnemyController.Active) { if (e == null || e.ally || e.health == null || e.health.IsDead) continue; float d = ((Vector2)e.transform.position - me).sqrMagnitude; if (d < best) { best = d; near = e; } }
            if (fighter) { if (CastleGuard.Truce) near = null; if (near != null && _foe == null && role != "mercenario") Say(string.IsNullOrEmpty(cry) ? "¡A mí!" : cry, 1.4f); _foe = near; if (_foe != null && follow == null && (me - home).magnitude > leash && role != "caravana") _foe = null; }
            else if (near != null && best < 20f) { if (!Afraid) Say(Random.value < 0.5f ? "¡Socorro!" : "¡Corred!", 1.6f); _from = near.transform.position; _fear = Time.time + 2.2f; }
        }
        void Fight()
        {
            Anim(false); if (Time.time < _swing) return; _swing = Time.time + 1.15f; Swing();
            var d = new DamageInfo { amount = damage, knockback = 3f, source = Team.Player, direction = (_foe.Body - (Vector2)transform.position).normalized, attacker = transform };
            _foe.health.Damage(d); Fx.Spawn(FxKind.Hit, _foe.Body); Sfx.PlayAt("swing", transform.position, 0.5f);
        }

        // ------------------------------------------------------------ the law (CityLaw)
        public bool Down { get; private set; } float _hit;
        public void Point(Vector2 at) { face = at - (Vector2)transform.position; Look(face); }
        /// <summary>One step of a plan that somebody else thinks (CitySquad).</summary>
        public void March(Vector2 to, float v) => Step(transform.position, to, v);
        public void Hold(Vector2 look) { Anim(false); Look(look); }
        /// <summary>Runs away from here for a while.</summary>
        public void Scare(Vector2 from, float secs) { _from = from; _fear = Time.time + secs; }
        /// <summary>After the hero: runs, raises the weapon, and only then strikes; whoever steps back in time is not hit.</summary>
        void Hunt(Vector2 me)
        {
            var p = PlayerController.Current; if (p == null || p.health.IsDead) { prey = null; return; } Vector2 d = (Vector2)prey.position - me; float far = d.magnitude;
            if (_hit > 0) { Anim(false); if (Time.time < _hit) return; _hit = 0; Swing(); Sfx.PlayAt("swing", me, 0.6f); if (far < 1.45f) p.health.Damage(new DamageInfo { amount = Mathf.Max(1, Mathf.RoundToInt(p.health.maxHP * 0.05f)), knockback = 3.5f, source = Team.Neutral, direction = d.normalized, attacker = transform }); return; }
            if (far > 1.1f) { Step(me, prey.position, 2.9f); return; } Look(d); Anim(false); if (Time.time < _swing) return; _swing = Time.time + 1.7f; _hit = Time.time + 0.35f;
        }
        public void Drop() { if (Down) return; Down = true; prey = null; orders = null; law = false; Goal = null; follow = null; talk = null; lines = new string[0]; Anim(false); if (_anim) _anim.speed = 0; _sr.transform.localRotation = Quaternion.Euler(0, 0, 90f); Fx.Spawn(FxKind.Blood, (Vector2)transform.position + Vector2.up * 0.4f); Sfx.PlayAt("hit", transform.position, 0.8f); StartCoroutine(Fade()); }
        System.Collections.IEnumerator Fade() { yield return new WaitForSeconds(2.2f); for (float t = 1; t > 0; t -= Time.deltaTime) { _sr.color = new Color(1, 1, 1, t); yield return null; } Return(); }
        public void Rise() { _hit = 0; if (!Down) return; Down = false; if (_anim) _anim.speed = 1; _sr.transform.localRotation = Quaternion.identity; }

        // ------------------------------------------------------------ drawing
        void Look(Vector2 d) { if (d.sqrMagnitude < 0.0001f) return; if (Mounted) { if (Mathf.Abs(d.x) > 0.12f * d.magnitude) _side = Mathf.Sign(d.x); d = new Vector2(_side, 0); } var f = Combat.Snap4(d); _anim.SetFloat(PX, f.x); _anim.SetFloat(PY, f.y); }
        void Anim(bool moving, bool run = false) { if (Mounted) { Saddle(moving, run); moving = false; } if (_hasMove) _anim.SetBool(PM, moving); if (_hasSpeed) _anim.SetFloat(PS, moving ? run ? 1f : 0.5f : 0f); }
        void Torch(bool on)
        {
            if (on && _torch == null)
            {
                var g = new GameObject("Torch"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0.38f, 0.75f, 0); _torch = g.AddComponent<SpriteRenderer>(); _torch.sprite = TownLife.Pixels(new[] { "#", "#" }, new Color32(255, 190, 90, 255)); _torch.sortingOrder = 2;
                _glow = LightGlow.Attach(g.transform, Vector2.zero, 3.2f, new Color(1f, 0.72f, 0.38f), 0.7f);
            }
            if (_torch != null && _torch.gameObject.activeSelf != on) _torch.gameObject.SetActive(on);
        }
        static Camera _cam;
        public static bool OnScreen(Vector2 at, float margin = 0.12f)
        {
            if (!_cam) _cam = Camera.main; if (!_cam) return false; var v = _cam.WorldToViewportPoint(at); return v.x > -margin && v.x < 1 + margin && v.y > -margin && v.y < 1 + margin;
        }
        /// <summary>For tests: gives the pool back.</summary>
        public static void Clear() { foreach (var w in Live.ToArray()) w.Return(); }
    }

    /// <summary>Loose drawings of the living world: they breathe, wave or roll with a few frames.</summary>
    public static class Props
    {
        public static SpriteRenderer Put(Transform root, string art, Vector2 at, int frame = 0, bool solid = false, int order = 0)
        {
            var fr = SouthLands.Art(art); if (fr == null || fr.Length == 0) return null;
            var g = new GameObject(art); g.transform.SetParent(root, false); g.transform.position = at; var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = fr[Mathf.Clamp(frame, 0, fr.Length - 1)]; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (solid) { var c = g.AddComponent<BoxCollider2D>(); c.size = new Vector2(Mathf.Max(0.5f, sr.sprite.bounds.size.x * 0.7f), 0.45f); c.offset = new Vector2(0, 0.25f); }
            return sr;
        }
        public static SpriteRenderer Loop(Transform root, string art, Vector2 at, float fps, int order = 0) { var sr = Put(root, art, at, 0, false, order); if (sr) sr.gameObject.AddComponent<FrameLoop>().Init(SouthLands.Art(art), fps); return sr; }
        /// <summary>A lit campfire that is only a drawing with its light and its sparks.</summary>
        public static void Fire(Transform root, Vector2 at)
        {
            var a = GameAssets.I; if (a == null || a.buildCampfire == null || a.buildCampfire.Length == 0) return;
            var g = new GameObject("Fire"); g.transform.SetParent(root, false); g.transform.position = at; g.AddComponent<SpriteRenderer>().sprite = a.buildCampfire[0]; g.AddComponent<FrameLoop>().Init(a.buildCampfire, 7f);
            LightGlow.Attach(g.transform, new Vector2(0, 0.4f), 4.2f, new Color(1f, 0.68f, 0.34f), 0.85f, true);
        }
    }

    /// <summary>Something you use with E and that calls you back.</summary>
    public class Spot : Interactable
    {
        public Action use; public Func<bool> when;
        public override bool CanInteract => use != null && (when == null || when());
        public override void Interact(PlayerController p) => use?.Invoke();
        public static Spot Add(GameObject go, Action use, float height = 1.2f, Func<bool> when = null) { var s = go.AddComponent<Spot>(); s.use = use; s.when = when; s.promptHeight = height; return s; }
    }
}
