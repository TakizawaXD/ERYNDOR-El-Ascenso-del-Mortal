using System.Collections;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Farm and meadow animal (Cute Fantasy pack sheets: row 0 idle, row 1 walk, 2 frames each, facing left).
    /// Grazes and wanders around its home, turns to where it walks, startles and runs away when you sprint close or hit it,
    /// and can be hunted for crafting materials. Animals respawn when the map is loaded again.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class Animal : MonoBehaviour
    {
        public string species = "cow";
        public Sprite[] idle, walk;
        public float walkSpeed = 0.9f, fleeSpeed = 3.2f, roam = 3f;
        public int maxHP = 4;
        public string[] drops = { "carne" };
        public int dropCount = 1;
        public string sound = "step";
        [UnityEngine.Tooltip("pets (the kitten): cannot be hurt, can be stroked with E and then follow you around")]
        public bool friendly;
        [UnityEngine.Tooltip("shy cats never let you near: they hiss and run when you come close")]
        public bool shy;
        [UnityEngine.Tooltip("wild boars: they don't run, they charge (when hit or when you come too close)")]
        public bool aggressive;
        public int chargeDamage = 3;
        public float chargeSpeed = 6f;
        [UnityEngine.Tooltip("an extra drop with a chance (the boar's tusk)")]
        public string bonusDrop = "";
        [Range(0, 1)] public float bonusChance;
        public Sprite[] pet;                 // being stroked (sits, eyes shut)
        public Sprite heart;                 // little hearts while purring
        public bool Petting => _petting;
        bool _petting;
        float _nextHiss;
        public bool Following => Time.time < _followUntil;
        float _followUntil;

        Rigidbody2D _rb; SpriteRenderer _sr; Health _hp;
        Vector2 _home, _target, _vel;
        float _nextThink, _fleeUntil, _anim;
        bool _moving;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>(); _rb.gravityScale = 0; _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _sr = GetComponentInChildren<SpriteRenderer>();
            _hp = GetComponent<Health>(); _hp.team = Team.Neutral; _hp.invulnerableAfterHit = 0.3f; _hp.Init(maxHP);
            _hp.Damaged += OnHit; _hp.Died += OnDied;
            if (friendly) _hp.filter = d => { d.amount = 0; return d; };      // nobody hurts the kitten
            _home = _target = transform.position; HomeKey = $"{Mathf.RoundToInt(_home.x)}_{Mathf.RoundToInt(_home.y)}";
            transform.localScale = Vector3.one * AnimalSize.Scale(species);            // its real size beside a person
            if (!friendly && !shy && !aggressive) gameObject.AddComponent<FarmAnimal>();
            _anim = Random.value * 2f;
            _nextThink = Time.time + Random.Range(0.5f, 3f);
            CreatureSleep.Add(this);
        }

        /// <summary>CreatureSleep may switch it off when it is far, alone and calm.</summary>
        public bool CanSleep => !_hp.IsDead && !_petting && !Following && !Angry;
        public void Freeze() { _vel = Vector2.zero; if (_rb.simulated) { _rb.linearVelocity = Vector2.zero; _rb.simulated = false; } }

        /// <summary>Where it lives: tells one cow from the next in the save.</summary>
        public string HomeKey { get; private set; }
        float _nextCall;

        void Update()
        {
            if (_hp.IsDead || GameManager.Paused) return;
            var p = PlayerController.Current;
            float dPlayer = p ? Vector2.Distance(p.transform.position, transform.position) : 99f;
            // far away: stand still with its physics off (2026-11-30: before, every animal on the map kept its body
            // awake by setting a zero speed every physics step - ~600 bodies simulated for nothing)
            if (dPlayer > 18f) { Freeze(); return; }
            if (!_rb.simulated) _rb.simulated = true;
            if (dPlayer < 9f && Time.time > _nextCall)                                 // moo, oink, baa, cluck, meow now and then
            {
                if (_nextCall > 0 && !_petting) Sfx.PlayAt(Sfx.AnimalSound(species), transform.position, 0.45f);
                _nextCall = Time.time + Random.Range(species == "chicken" ? 5f : 9f, species == "chicken" ? 12f : 22f);
            }
            // a running knight (or a chicken's nerves) makes it bolt
            if (aggressive) { Boar(p, dPlayer); Animate(); return; }
            if (!friendly && p && dPlayer < (species == "chicken" ? 2.2f : 1.6f) && GameInput.Run && GameInput.Move.sqrMagnitude > 0.1f) Startle(p.transform.position);
            if (_petting) { _vel = Vector2.zero; return; }
            // shy cats keep their distance whatever you do
            if (shy && p && dPlayer < 2.6f && !Following)
            {
                if (Time.time >= _fleeUntil && Time.time > _nextHiss)
                {
                    _nextHiss = Time.time + 4f;
                    UIRoot.Popup((Vector2)transform.position + Vector2.up * 0.9f, "¡Fsss!", new Color(1f, 0.6f, 0.6f));
                }
                _fleeUntil = Time.time + 1.4f;
            }
            if (Following && p)
            {
                // trots after you and sits down at your feet
                Vector2 to = (Vector2)p.transform.position + new Vector2(_sideOffset, -0.4f) - (Vector2)transform.position;
                _vel = to.magnitude > 0.9f ? to.normalized * Mathf.Min(fleeSpeed, 1.2f + to.magnitude) : Vector2.zero;
                if (to.magnitude > 14f) { transform.position = (Vector2)p.transform.position + Vector2.left; _rb.position = transform.position; }
                _home = transform.position;
                Animate();
                return;
            }
            if (Time.time < _fleeUntil && p)
            {
                Vector2 away = ((Vector2)transform.position - (Vector2)p.transform.position).normalized;
                _vel = away * fleeSpeed;
            }
            else if (Time.time >= _nextThink)
            {
                _nextThink = Time.time + Random.Range(2f, 5f);
                _target = Random.value < 0.45f ? (Vector2)transform.position : _home + Random.insideUnitCircle * roam;   // graze or stroll
            }
            if (Time.time >= _fleeUntil)
            {
                Vector2 to = _target - (Vector2)transform.position;
                _vel = to.magnitude > 0.15f ? to.normalized * walkSpeed : Vector2.zero;
            }
            Animate();
        }

        float _sideOffset = 0.7f;
        readonly Footprints.Walker _feet = new Footprints.Walker();

        void Animate()
        {
            _moving = _vel.sqrMagnitude > 0.01f;
            if (Mathf.Abs(_vel.x) > 0.05f) _sr.flipX = _vel.x > 0;                    // sheets face left
            // animation: grazing idle is slow, walking quick
            _anim += Time.deltaTime * (_moving ? (Time.time < _fleeUntil ? 10f : 5f) : 1.6f);
            if (_moving && species != "chicken") Footprints.Walk(transform.position, _vel, _feet, Mathf.Clamp(0.5f / _vel.magnitude, 0.14f, 0.4f), 1.2f);
            var frames = _moving && walk != null && walk.Length > 0 ? walk : idle;
            if (frames != null && frames.Length > 0) _sr.sprite = frames[(int)_anim % frames.Length];
        }

        void FixedUpdate()
        {
            if (_hp.IsDead || !_rb.simulated) return;
            if (_rb.linearVelocity != _vel) _rb.linearVelocity = _vel;     // only when it changes: lets a still body sleep
        }

        /// <summary>Stroking the kitten: you kneel, it sits and purrs with its eyes shut while hearts float up,
        /// then it follows you for a while.</summary>
        public void Pet(PlayerController p)
        {
            if (_petting || shy) return;
            StartCoroutine(PetRoutine(p));
        }

        public const float PetSeconds = 1.6f;

        IEnumerator PetRoutine(PlayerController p)
        {
            _petting = true; _vel = Vector2.zero;
            Vector2 toCat = (Vector2)transform.position - (Vector2)p.transform.position;
            p.Face(toCat);
            p.HoldStill(PetSeconds);
            _sr.flipX = p.transform.position.x > transform.position.x;           // look at the knight
            Sfx.PlayAt("cat_purr", transform.position, 0.8f);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 0.9f, "Rrr...", new Color32(0xff, 0xc8, 0x5a, 0xff));
            float t = 0, nextHeart = 0;
            while (t < PetSeconds)
            {
                var frames = pet != null && pet.Length > 0 ? pet : idle;
                _sr.sprite = frames[(int)(t * 4f) % frames.Length];
                if (t >= nextHeart) { nextHeart = t + 0.45f; Heart(); }
                t += Time.deltaTime;
                yield return null;
            }
            Sfx.PlayAt("cat_meow", transform.position, 0.7f);
            UIRoot.Popup((Vector2)transform.position + Vector2.up * 0.9f, "¡Miau!", new Color32(0xff, 0xc8, 0x5a, 0xff));
            _petting = false;
            _followUntil = Time.time + 120f;
            _sideOffset = Random.value < 0.5f ? -0.7f : 0.7f;
        }

        void Heart()
        {
            if (heart == null) { Fx.Spawn(FxKind.Sparkle, (Vector2)transform.position + Vector2.up * 0.7f); return; }
            var go = new GameObject("heart");
            go.transform.position = (Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.8f);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = heart; sr.sortingOrder = 130;
            go.AddComponent<FloatAway>();
        }

        // ------------------------------------------------------------------ wild boar
        // Calm, it grazes like any animal. Hit it, or walk right up to it, and it gets angry: it snorts, paws the ground
        // for a moment (your chance to step aside or raise your shield) and charges in a straight line. Every hit while
        // charging is a heavy blow that can be blocked or parried. It calms down if you run far enough away.
        enum BoarState { Calm, Windup, Charge, Recover }
        BoarState _boar;
        float _angryUntil, _stateUntil, _nextNotice;
        Vector2 _chargeDir;
        bool _chargeHit;
        bool Angry => Time.time < _angryUntil;

        void Boar(PlayerController p, float dPlayer)
        {
            var ph = p ? p.GetComponent<Health>() : null;
            if (ph == null || ph.IsDead) { _angryUntil = 0; _boar = BoarState.Calm; }
            // too close for its liking: a warning snort, then it gets angry
            if (!Angry && p && dPlayer < 1.8f && Time.time > _nextNotice)
            {
                _nextNotice = Time.time + 6f;
                Anger(1.2f);
            }
            if (Angry && (dPlayer > 11f || Vector2.Distance(transform.position, _home) > 14f)) { _angryUntil = 0; _boar = BoarState.Calm; }
            switch (_boar)
            {
                case BoarState.Windup:
                    _vel = Vector2.zero;
                    _sr.flipX = p && p.transform.position.x > transform.position.x;
                    if (Time.time >= _stateUntil && p)
                    {
                        _chargeDir = ((Vector2)p.transform.position - (Vector2)transform.position).normalized;
                        _boar = BoarState.Charge; _stateUntil = Time.time + 0.75f; _chargeHit = false;
                        Sfx.PlayAt(species == "boar" ? "boar_charge" : species == "snowman" ? "step_snow" : "swing", transform.position, 0.85f);   // the charge
                    }
                    return;
                case BoarState.Charge:
                    _vel = _chargeDir * chargeSpeed;
                    if (!_chargeHit && p && Vector2.Distance((Vector2)p.transform.position, transform.position) < 0.7f)
                    {
                        _chargeHit = true;
                        ph.Damage(new DamageInfo
                        {
                            amount = chargeDamage, direction = _chargeDir, knockback = 7f, source = Team.Neutral,
                            heavy = true, attacker = transform,
                        });
                        _stateUntil = Mathf.Min(_stateUntil, Time.time + 0.15f);         // stops short after the hit
                    }
                    if (Time.time >= _stateUntil) { _boar = BoarState.Recover; _stateUntil = Time.time + Random.Range(1.1f, 1.7f); }
                    return;
                case BoarState.Recover:
                    _vel = Vector2.MoveTowards(_vel, Vector2.zero, 12f * Time.deltaTime);   // skids to a halt, catches its breath
                    if (Time.time >= _stateUntil) _boar = BoarState.Calm;
                    return;
            }
            if (Angry && p)
            {
                // trots towards you and, close enough, gets ready to charge again
                Vector2 to = (Vector2)p.transform.position - (Vector2)transform.position;
                if (to.magnitude < 4.5f) { Windup(0.55f); return; }
                _vel = to.normalized * walkSpeed * 2f;
                return;
            }
            // calm: graze and stroll like the others
            if (Time.time >= _nextThink)
            {
                _nextThink = Time.time + Random.Range(2f, 5f);
                _target = Random.value < 0.5f ? (Vector2)transform.position : _home + Random.insideUnitCircle * roam;
            }
            Vector2 tt = _target - (Vector2)transform.position;
            _vel = tt.magnitude > 0.15f ? tt.normalized * walkSpeed : Vector2.zero;
        }

        void Anger(float windup)
        {
            bool was = Angry;
            _angryUntil = Time.time + 12f;
            if (_boar == BoarState.Calm) Windup(windup);
            if (!was) UIRoot.Popup((Vector2)transform.position + Vector2.up * 0.9f, species == "snowman" ? "¡Brrr!" : "¡Grrr!", new Color(1f, 0.55f, 0.4f));
        }

        void Windup(float t)
        {
            _boar = BoarState.Windup; _stateUntil = Time.time + t; _vel = Vector2.zero;
            Sfx.PlayAt(species == "boar" ? "boar_snort" : species == "snowman" ? "ice" : "vox_orc_alert", transform.position, 0.8f);   // the warning
            Fx.Spawn(FxKind.Dust, (Vector2)transform.position + new Vector2(_sr.flipX ? -0.3f : 0.3f, 0.05f));      // pawing the ground
        }

        void Startle(Vector2 from)
        {
            if (Time.time < _fleeUntil) return;
            _fleeUntil = Time.time + 1.6f;
            Sfx.PlayAt(Sfx.AnimalSound(species), transform.position, 0.6f);
        }

        void OnHit(DamageInfo d)
        {
            if (!friendly) Blood.Hit((Vector2)transform.position + Vector2.up * 0.35f, transform.position, d,
                species == "snowman" ? new Color(0.9f, 0.94f, 1f) : Blood.Red, _hp.maxHP, _hp.IsDead);     // a snowman sheds snow
            if (aggressive) { StartCoroutine(Flash()); if (!_hp.IsDead && _boar != BoarState.Charge) Anger(0.45f); return; }
            var p = PlayerController.Current;
            Startle(p ? (Vector2)p.transform.position : (Vector2)transform.position);
            _fleeUntil = Time.time + 2.5f;
            StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            _sr.color = new Color(1f, 0.6f, 0.6f);
            yield return new WaitForSeconds(0.12f);
            if (_sr) _sr.color = Color.white;
        }

        string SpeciesName
        {
            get
            {
                switch (species)
                {
                    case "boar": return "Jabalí";
                    case "cow": return "Vaca";
                    case "pig": return "Cerdo";
                    case "sheep": return "Oveja";
                    case "chicken": return "Gallina";
                    case "penguin": return "Pingüino";
                    case "wolfwhite": return "Lobo blanco";
                    case "snowman": return "Muñeco de nieve";
                    default: return "Animal";
                }
            }
        }

        void OnDied()
        {
            _vel = Vector2.zero; _rb.linearVelocity = Vector2.zero; _rb.simulated = false;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            // what it carried stays in its body (like the enemies): walk up and press E
            var loot = new System.Collections.Generic.List<Corpse.Loot>();
            void Add(string id) { var same = loot.Find(l => l.id == id); if (same != null) same.n++; else loot.Add(new Corpse.Loot { kind = PickupKind.Material, id = id, n = 1 }); }
            for (int i = 0; i < dropCount; i++) foreach (var id in drops) Add(id);
            if (!string.IsNullOrEmpty(bonusDrop) && Random.value < bonusChance) Add(bonusDrop);
            if (Corpse.Leave(this, _sr, SpeciesName, loot, null, false, true) == null)
                foreach (var l in loot) Pickup.DropMat(l.id, transform.position, l.n);
            Fx.Spawn(FxKind.Poof, (Vector2)transform.position + Vector2.up * 0.4f);
            Destroy(gameObject, 0.05f);
        }
    }
}
