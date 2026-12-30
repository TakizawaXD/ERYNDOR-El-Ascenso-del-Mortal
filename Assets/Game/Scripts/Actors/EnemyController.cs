using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    public enum EnemyKind { Orc, Demon, BloodMonster }
    public enum EnemyRank { Normal, Elite, Champion }
    public enum ActiveTime { Always, Day, Night }

    /// <summary>How an enemy fights. Every regional enemy type uses one of these.</summary>
    public enum AIProfile
    {
        Brute,       // walks straight in, heavy swings, hard to push (frost orcs)
        Pack,        // calls nearby allies and flanks from the sides (orcs, corsairs)
        Skirmisher,  // hit and run, circles while its attack recharges, flees when hurt (desert orcs)
        Kiter,       // keeps its distance and spits from range (blood monsters)
        Caster,      // teleports around the player and throws fire volleys (demons)
        Ambusher,    // hides almost invisible and lunges when you pass by (toxic slimes)
        Charger,     // winds up and rams in a straight line (berserkers)
        Wraith,      // night ghost: floats through walls, fades out after striking, burns at dawn
        Duelist,     // fallen knight: blocks, sidesteps your swings and counter-attacks
        Bomber,      // magma spawn: keeps distance, explodes when it dies
    }

    /// <summary>Regional enemy with its own AI profile, rank scaling and day/night activity. Bosses get a rage phase below 50% HP.</summary>
    public class EnemyController : Actor
    {
        public static readonly List<EnemyController> Active = new List<EnemyController>();

        public EnemyKind kind = EnemyKind.Orc;
        public string typeId = "Orc";
        public string displayName = "ORCO";
        public AIProfile ai = AIProfile.Brute;
        public ActiveTime activeAt = ActiveTime.Always;
        public int maxHP = 6;
        public int damage = 2;
        [HideInInspector] public bool noLoot;          // the hero's soul: gives back what you lost instead of loot, leaves no body
        [HideInInspector] public bool fixedStats;      // not scaled to the hero's level (the soul copies your own stats)
        [HideInInspector] public bool shootsArrows;    // its ranged attack is an arrow (the soul of an archer)
        [HideInInspector] public Color tint = Color.white;
        /// <summary>More loot on top of what DropLoot rolled (a cave boss's reward, see CaveBoss).</summary>
        public event System.Action<List<Corpse.Loot>> extraLoot;
        public float chaseSpeed = 2.2f;
        public float aggroRange = 5f;
        public float attackRange = 0.9f;
        public float attackCooldown = 1.2f;
        [Range(0, 1)] public float heavyChance = 0.3f;
        [Range(0, 1)] public float knockbackResist;
        public int xpReward = 3;
        [Header("Ranged (Demon fireball / Blood spit)")]
        public bool ranged;
        public float rangedMin = 2.5f, rangedMax = 6f, rangedCooldown = 3f;
        public int rangedDamage = 2;
        [Header("Loot")]
        public int coins = 2;
        [Range(0, 1)] public float potionChance = 0.15f;
        [Range(0, 1)] public float arrowChance = 0.25f;
        [Header("Boss")]
        public bool isBoss;
        [Tooltip("world flag set when this boss dies (boss_K, boss_Q, boss_B)")]
        public string bossFlag = "";

        [HideInInspector] public EnemyRank rank = EnemyRank.Normal;
        [System.NonSerialized] public bool young;       // born in front of you (BroodEgg): small, and its elders look after it
        [HideInInspector] public bool spawned;          // created by the SpawnDirector (not a map resident)
        [Header("Allies (the Summoner's curse) and summoned minions")]
        [HideInInspector] public bool ally;             // raised by the player: fights for them
        [HideInInspector] public string allyTask = Summoning.Follow;
        [HideInInspector] public Vector2 guardPoint;
        [HideInInspector] public EnemyController summoner;   // minion raised by a boss (no loot)
        [HideInInspector] public bool shielded;         // immune (the Summoner while his minions live)
        float _stunUntil;
        Coroutine _stunFx;

        /// <summary>Not null = the reflection of a creature that another player moves (co-op, LiveCoop.Foes).</summary>
        [System.NonSerialized] public NetPuppet net;
        public void BeReflection()
        {
            CancelAction(); ReleaseToken(); health.SetInvulnerable(false); moveVel = Vector2.zero; lockUntil = 0f; _asleep = false; _hidden = false; _wasChasing = false;
            if (anim) anim.enabled = true; rb.simulated = true; rb.interpolation = RigidbodyInterpolation2D.None; ApplyLook();
        }
        public bool Stunned => Time.time < _stunUntil && !health.IsDead;
        public bool Asleep => _asleep;
        /// <summary>Asleep far from the hero and not an ally: CreatureSleep may switch the whole script off.</summary>
        public bool Dormant => _asleep && !ally;
        public float DiedAt { get; private set; } = -1f;

        Vector2 _home, _wanderTarget;
        float _nextAttack, _nextRanged, _nextWander, _stuckTimer, _nextSpecial, _retreatUntil, _fleeUntil, _hideAt;
        bool _enraged, _fled, _hidden, _alerted;
        Vector2 _lastPos;
        Collider2D _col;
        float _speedMul = 1f;

        public bool Enraged => _enraged;
        public bool Hidden => _hidden;
        public Vector2 Home => _home;
        public bool ShowsBar => isBoss || rank == EnemyRank.Champion;
        public bool Engaged => _wasChasing;
        public const float ActiveRange = 16f;      // beyond this the enemy sleeps (open-world performance)
        bool _bossBarShown;
        float _nextCull;
        bool _asleep;

        protected override void Awake()
        {
            base.Awake(); BornXp = xpReward;
            _col = GetComponent<Collider2D>();
            if (BeastDB.Is(typeId)) { float k = BeastDB.SizeOf(typeId); transform.localScale *= k; attackRange = Mathf.Max(attackRange, 0.85f / k); }     // small, but it still reaches you
            health.team = Team.Enemy;
            health.invulnerableAfterHit = isBoss ? 0.15f : 0.25f;
            health.Init(maxHP);
            health.filter = Filter;
            health.Avoided += OnAvoided;
            _home = transform.position;
            _sideSign = Random.value < 0.5f ? 1f : -1f;
            _wanderTarget = _home;
            _nextRanged = Time.time + Random.Range(1f, rangedCooldown);
            _nextSpecial = Time.time + Random.Range(1.5f, 4f);
            if (ai == AIProfile.Wraith && _col) _col.isTrigger = true;     // drifts through walls and trees
            if (ai == AIProfile.Ambusher) Hide(true);
            Face(Vector2.down);
        }

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() { Active.Remove(this); ReleaseToken(); }

        void Start()
        {
            // bosses already beaten in this save stay beaten
            if (isBoss && !string.IsNullOrEmpty(bossFlag) && GameManager.State.Has(bossFlag)) { gameObject.SetActive(false); return; }
            GameManager.RegisterEnemy(this);
            CreatureSleep.Add(this);
            if (!ally && BeastDB.Is(typeId) && !TryGetComponent<BeastMind>(out _)) gameObject.AddComponent<BeastMind>();
            _shape = EnemyBody.Attach(this);             // the body that is hit is the one that is drawn (2026-12-26)
            if (!isBoss && !ally) _habits = Habits.On(this);     // what it does when nobody bothers it (2026-12-26)
            _skill = EnemySkill.Attach(this);            // its signature ability and its particles (2026-12-25)
            SkeletonRevive.Attach(this);                 // skeletons fall to bones and rise again (2026-12-07)
            GrowUp();
            ApplyLook();
        }

        EnemyBody _shape; Habits _habits;
        public override Vector2 StrikeFrom => (Vector2)transform.position + Vector2.up * Mathf.Min(bodyHeight * Scale, 0.7f);
        /// <summary>From how far it strikes: a wide one starts from the edge of its body, not from its middle.</summary>
        public float StrikeRange => _shape ? Mathf.Clamp(Mathf.Max(attackRange * Scale, _shape.Half + 0.5f), 0f, Mathf.Max(_shape.Reach, 0.85f)) : attackRange * Scale;
        float Girth => _shape ? Mathf.Max(0f, _shape.Half - 0.6f) : 0f;

        bool _heroScaled;

        /// <summary>How much more life a boss has than its base (on top of the scaling with the hero's level).</summary>
        public const float BossLifeMul = 4.5f;       // v2.0: harder bosses (it was 3)

        /// <summary>Its strength (Nature): it follows the hero and never passes him. Balance reads it.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>What its kind is worth, before ranks and mutations.</summary>
        public int BornXp { get; private set; }

        /// <summary>Its life and its blows (2026-12-26): it grows with the hero, whatever the land, and is never harder than him.</summary>
        void GrowUp()
        {
            if (_heroScaled || ally || fixedStats) return;
            _heroScaled = true;
            int lvl = Nature.Of(this);
            Level = lvl; int born = maxHP;
            if (lvl > 30) lvl = 30 + (lvl - 30) / 2;          // level cap 80: past 30 the enemies grow at half the pace
            float hpMul = isBoss ? 1.1f + 0.07f * (lvl - 1) : 1.2f + 0.08f * (lvl - 1);
            int dmgAdd = isBoss ? 2 + lvl / 4 : lvl / 4;
            maxHP = Mathf.Max(1, Mathf.RoundToInt(maxHP * hpMul));
            damage += dmgAdd; rangedDamage += dmgAdd;
            if (!isBoss) attackCooldown *= 0.9f;
            else
            {
                // bosses are a real fight (2026-11-30): three times the life, they shrug off knockback and stagger,
                // and they swing a little faster
                maxHP = Mathf.RoundToInt(maxHP * BossLifeMul);
                knockbackResist = Mathf.Max(knockbackResist, 0.95f);
                attackCooldown *= 0.75f; chaseSpeed *= 1.08f;
            }
            xpReward = Mathf.RoundToInt(xpReward * 1.15f * (1f + 0.06f * (lvl - 1)));      // tougher foes, more experience
            maxHP = Mathf.RoundToInt(maxHP * WorldEvents.FoeLife(isBoss)); xpReward = Mathf.RoundToInt(xpReward * WorldEvents.FoeXp(isBoss));
            maxHP = Mathf.RoundToInt(maxHP * Ascension.Life); damage += Ascension.Blow; rangedDamage += Ascension.Blow; xpReward = Mathf.RoundToInt(xpReward * Ascension.Xp);   // new game +
            if (Seasons.Current == Season.Winter && Survival.ColdRegion(WorldInfo.Current != null ? WorldInfo.Current.RegionAt(transform.position) : '\0')) maxHP = Mathf.RoundToInt(maxHP * 1.15f);   // the snow lands in winter
            int floor = Balance.LifeFloor(Level, isBoss, rank, born);                 // never at a couple of blows
            if (floor > maxHP) { xpReward = Mathf.RoundToInt(xpReward * Mathf.Min(1.6f, Mathf.Sqrt(floor / (float)maxHP))); maxHP = floor; }
            maxHP = Mathf.Max(1, Mathf.RoundToInt(maxHP * (isBoss ? Balance.BossLife : Balance.FoeLife)));
            Veteran.Maybe(this, Level);
            maxHP = Mathf.Min(maxHP, Mathf.RoundToInt(Balance.LifeCap(isBoss, rank) * Ascension.Life)); int most = Balance.BlowCap(isBoss, rank) + Ascension.Blow; damage = Mathf.Min(damage, most); rangedDamage = Mathf.Min(rangedDamage, most);     // the ceiling
            health.Init(maxHP);
        }

        // ------------------------------------------------------------ rank + scaling
        /// <summary>Called by the SpawnDirector: elites and champions are far tougher.</summary>
        public void Setup(EnemyRank r, int threat, bool night)
        {
            rank = r;
            float hpMul = 1f; int dmgAdd = 0;            // the threat brings more of them and more elites, not stronger ones (2026-12-26)
            _speedMul = night ? 1.1f : 1f;
            switch (r)
            {
                case EnemyRank.Elite:
                    hpMul *= 2.5f; dmgAdd += 1 + damage / 2; xpReward *= 3; coins = coins * 3 + 3; potionChance = Mathf.Max(potionChance, 0.5f);
                    displayName = displayName + " PODEROSO"; transform.localScale *= BeastDB.Is(typeId) ? 1.12f : 1.25f; knockbackResist = Mathf.Max(knockbackResist, 0.5f);
                    break;
                case EnemyRank.Champion:
                    hpMul *= 5f; dmgAdd += 2 + damage / 2; xpReward *= 8; coins = coins * 6 + 10; potionChance = 1f;
                    displayName = "CAMPEÓN: " + displayName; transform.localScale *= BeastDB.Is(typeId) ? 1.25f : 1.5f; knockbackResist = 0.8f;
                    aggroRange *= 1.3f; attackCooldown *= 0.8f;
                    break;
            }
            maxHP = Mathf.RoundToInt(maxHP * hpMul);
            damage += dmgAdd; rangedDamage += dmgAdd;
            health.Init(maxHP);
            if (r != EnemyRank.Normal && WorldInfo.Current != null) { Mutation.Maybe(this, WorldInfo.Current.RegionAt(transform.position), r == EnemyRank.Champion); }
            ApplyLook();
        }

        void ApplyLook()
        {
            if (!sr) return;
            var c = Color.white;
            if (rank == EnemyRank.Elite) c = new Color(1f, 0.82f, 0.7f);
            if (rank == EnemyRank.Champion) c = new Color(1f, 0.7f, 0.55f);
            if (ally) c = new Color(0.78f, 0.62f, 1f);
            if (ai == AIProfile.Wraith) c.a = 0.85f;
            if (_hidden) c.a = 0.18f;
            if (tint != Color.white) c = new Color(tint.r, tint.g, tint.b, tint.a * c.a);    // the hero's soul: pale blue, see-through
            sr.color = c;
            if (ally && GetComponentInChildren<LightGlow>() == null)
                LightGlow.Attach(transform, new Vector2(0, 0.4f), 1.6f, new Color(0.7f, 0.4f, 1f), 0.7f, true);
            if (rank != EnemyRank.Normal && GetComponentInChildren<LightGlow>() == null)
                LightGlow.Attach(transform, new Vector2(0, 0.5f), rank == EnemyRank.Champion ? 2.2f : 1.4f,
                                 rank == EnemyRank.Champion ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.75f, 0.3f), 0.7f, true);
            // the ghosts (2026-12-07): at night, in fog or on snow their pale bodies vanished and the hero was hit by
            // something he could not see; now each carries its own ghost-light and an outline drawn under it
            if (!ally && Ghostly && GetComponentInChildren<LightGlow>() == null)
            {
                LightGlow.Attach(transform, new Vector2(0, 0.6f), 1.8f, typeId == "WispWraith" || typeId == EspectroFx.TypeId ? new Color(0.45f, 1f, 0.5f) : new Color(0.7f, 0.8f, 1f), 0.85f, true);
                GhostOutline();
            }
        }

        bool Ghostly
        {
            get
            {
                string id = typeId ?? "";
                return ai == AIProfile.Wraith || id.Contains("Wraith") || id.Contains("Wisp") || id.Contains("Shade") || id.StartsWith("Reaper") || id.Contains("Ghost") || id.Contains("Spirit");
            }
        }

        /// <summary>A dark copy of the body one pixel bigger, drawn just behind it: the ghost's edge always reads.</summary>
        void GhostOutline()
        {
            if (!sr || transform.Find("GhostEdge") != null) return;
            var go = new GameObject("GhostEdge");
            go.transform.SetParent(sr.transform, false);
            go.transform.localScale = new Vector3(1.08f, 1.08f, 1);
            var e = go.AddComponent<SpriteRenderer>();
            e.sortingLayerID = sr.sortingLayerID; e.sortingOrder = sr.sortingOrder - 1;
            e.color = new Color(0.05f, 0.02f, 0.1f, 0.55f);
            go.AddComponent<GhostEdge>().src = sr;
        }

        // ------------------------------------------------------------ main loop
        void Update()
        {
            if (health.IsDead) TrackBody();
            if (health.IsDead || GameManager.Paused) { moveVel = Vector2.zero; return; }
            var p = PlayerController.Current;
            // sleep when far from the player: no AI, no animation, no physics work
            if (Time.time >= _nextCull)
            {
                _nextCull = Time.time + 0.4f + Random.value * 0.2f;
                bool far = p == null || Vector2.Distance(p.transform.position, transform.position) > ActiveRange * Mathf.Max(1f, Scale);
                if (far != _asleep)
                {
                    _asleep = far;
                    if (anim) anim.enabled = !far;
                    rb.simulated = !far;
                    if (far) { ReleaseToken(); moveVel = Vector2.zero; if (!spawned) transform.position = _home; _wasChasing = false; _alerted = false; if (_bossBarShown) { _bossBarShown = false; UIRoot.HideBoss(); } }
                }
            }
            if (_asleep) return;
            if (ShowsBar && p != null)
            {
                bool near = Vector2.Distance(p.transform.position, transform.position) < aggroRange * 1.6f;
                if (near != _bossBarShown) { _bossBarShown = near; if (near) UIRoot.ShowBoss(this); else UIRoot.HideBoss(); }
            }
            if (net != null) { moveVel = Vector2.zero; return; }
            if (Locked) { if (action == null) moveVel = Vector2.zero; SetLocomotion(0); return; }
            if (ally) { AllyThink(p); Unpile(); Prints(); return; }

            Actor tgt = ChooseTarget(p);
            _curTarget = tgt;
            bool playerAlive = tgt != null;
            float dist = playerAlive ? Vector2.Distance(StrikeFrom, tgt.Body) : 999f;
            float leash = aggroRange * (ShowsBar ? 3f : 1.8f);
            // a boss in its sealed room hunts you anywhere in it, however big the room is (2026-11-30)
            if (isBoss && BossArena.Fighting != null && BossArena.Fighting.boss == this) { leash = 999f; _wasChasing = true; }

            if (_hidden)
            {
                if (playerAlive && dist < 2.8f) { Run(Lunge(tgt)); return; }
                if (_habits != null && SpeciesDB.Of(typeId).nature == SpeciesDB.Nature.Burrower) { _habits.Do(Habits.Doing.Buried, 9999f); return; }      // the ones that dig wait under the ground, not half transparent
                moveVel = Vector2.zero; SetLocomotion(0); return;
            }

            if (playerAlive && (dist < aggroRange * Mount.Stealth || (dist < leash && _wasChasing)))
            {
                if (!_wasChasing && !ally && !isBoss) { Sfx.Voice(this, "alert", 0.55f); EnemyBarks.Say(this, EnemyBarks.Moment.Spot, 0.7f); }
                if (_habits != null && _habits.Now != Habits.Doing.Nothing) _habits.Leave();
                _wasChasing = true;
                Vector2 to = tgt.Body - StrikeFrom;
                Face(to);
                if (UsesTokens) TacticsTick(tgt, dist);
                if (Decide(tgt, dist)) return;
                Chase(tgt, dist, to);
                Unpile();
                Prints();
            }
            else
            {
                _wasChasing = false; _alerted = false; ReleaseToken();
                Wander();
                Prints();
                if (ai == AIProfile.Ambusher && !_hidden && (_habits == null || _habits.Now == Habits.Doing.Nothing) && Vector2.Distance(transform.position, _home) < 0.6f)
                {
                    if (_hideAt == 0) _hideAt = Time.time + 3f;
                    else if (Time.time > _hideAt) Hide(true);
                }
            }
        }

        /// <summary>Starts an attack or special move if one is ready. Returns true when it did.</summary>
        bool Decide(Actor p, float dist)
        {
            if (Time.time < _fleeUntil) return false;
            bool keepsAway = ai == AIProfile.Kiter || ai == AIProfile.Bomber;
            if (Wits(p, dist)) return true;
            if (_skill != null && _skill.Wants(p, dist)) { Run(Skill(p)); return true; }
            if (ranged && dist >= rangedMin && dist <= rangedMax && Time.time >= _nextRanged && EnemyWits.Sees(Body, p.Body)) { Run(Ranged(p)); return true; }
            if (ai == AIProfile.Caster && Time.time >= _nextSpecial && dist > 1.4f && dist < aggroRange * 1.5f) { Run(Blink(p)); return true; }
            if (ai == AIProfile.Charger && Time.time >= _nextSpecial && dist > 2.2f && dist < 6.5f && HasTurn(dist)) { Run(Charge(p)); return true; }
            if (ai == AIProfile.Duelist && p is PlayerController && Time.time >= _nextSpecial && dist < 2.2f && Time.time - PlayerController.LastSwing < 0.2f && Random.value < 0.5f)
            { Run(Sidestep(p)); return true; }
            float early = Clever && EnemyWits.OpenTo(p, Body) ? 0.35f : 0f;                     // spent, or busy with another: now
            if (dist <= StrikeRange && Time.time >= _nextAttack - early && (!keepsAway || _stuckTimer > 0.3f || dist < 0.8f) && HasTurn(dist))
            {
                // the guard is up: go around it for a moment instead of hitting the shield; after that, the heavy blow that breaks it
                if (Clever && _patience < 2 && EnemyWits.GuardUp(p, Body)) { _patience++; _nextAttack = Time.time + 0.45f; _aroundUntil = Time.time + 0.45f; return false; }
                Run(Melee()); return true;
            }
            return false;
        }

        void Chase(Actor p, float dist, Vector2 to)
        {
            Vector2 dir = to.normalized;
            float sp = (_enraged ? 1.35f : 1f) * (Frenzied ? 1.3f : 1f) * chaseSpeed * _speedMul * (Time.time < _slowUntil ? 0.5f : 1f);
            if (Time.time < _fleeUntil) { Move(-dir, sp * 1.1f); return; }
            if (UsesTokens && !_hasToken && p is PlayerController) { WaitTurn(p, dist, dir, sp); return; }
            if (Time.time < _aroundUntil) { Move(Strafe(dir, 0.15f), sp * 1.1f); return; }
            switch (ai)
            {
                case AIProfile.Pack:
                    if (!_alerted) AlertPack();
                    if (dist > 2.3f)
                    {
                        Vector2 flank = p.Body + (Vector2)(Quaternion.Euler(0, 0, _sideSign * 55f) * -dir) * 1.7f;
                        Move((flank - Body).normalized, sp);
                    }
                    else Move(dir, sp);
                    break;
                case AIProfile.Skirmisher:
                    if (Time.time < _retreatUntil) Move(-dir, sp * 1.05f);
                    else if (Time.time < _nextAttack && dist < 3f) Move(Strafe(dir, 0.35f), sp * 0.7f);
                    else Move(dir, sp * 1.15f);
                    break;
                case AIProfile.Kiter:
                case AIProfile.Bomber:
                case AIProfile.Caster:
                    if (dist < rangedMin * 0.85f && _stuckTimer < 0.3f) Move(-dir, sp);
                    else if (dist <= rangedMax && !(ranged && !EnemyWits.Sees(Body, p.Body)))
                    {
                        // spread out around the player so the shots come from different sides
                        Vector2 spot = EnemyTactics.RingPoint(this, p, (rangedMin + rangedMax) * 0.5f);
                        Vector2 go = spot - Body;
                        if (go.magnitude > 0.6f) Move(go.normalized, walkSpeed * 0.75f); else Move(Strafe(dir, 0f), walkSpeed * 0.4f);
                    }
                    else Move(dir, sp);
                    break;
                case AIProfile.Wraith:
                    Move((dir + Vector2.Perpendicular(dir) * Mathf.Sin(Time.time * 3f + _sideSign) * 0.6f).normalized, sp);
                    break;
                case AIProfile.Duelist:
                    if (dist < 1.6f && Time.time < _nextAttack) Move(Strafe(dir, -0.2f), sp * 0.6f);
                    else Move(dir, sp);
                    break;
                default:
                    Move(dir, sp);
                    break;
            }
        }

        void Move(Vector2 dir, float speed)
        {
            moveVel = (ai == AIProfile.Wraith ? dir : Steer(dir)) * speed;
            SetLocomotion(speed > walkSpeed ? 1f : 0.5f);
        }

        /// <summary>Sideways around the player (bias &gt; 0 closes in, &lt; 0 backs off).</summary>
        Vector2 Strafe(Vector2 dir, float bias)
        {
            if (Random.value < 0.01f) _sideSign = -_sideSign;
            return (Vector2.Perpendicular(dir) * _sideSign + dir * bias).normalized;
        }

        bool _wasChasing;
        float _sideSign = 1f;

        // ------------------------------------------------------------ not piling up (2026-12-05)
        Vector2 _crowd; float _nextCrowd, _crowdA = -1f;

        /// <summary>A push away from the creatures of the same side standing too close: each one keeps a little room of
        /// its own (bigger for big ones), so a pack spreads around you instead of melting into one heap.</summary>
        Vector2 Crowd()
        {
            if (Time.time < _nextCrowd) return _crowd;
            _nextCrowd = Time.time + 0.1f + Random.value * 0.05f;
            Vector2 me = transform.position, sum = Vector2.zero;
            float myR = 0.5f * Scale;
            foreach (var o in Active)
            {
                if (o == null || o == this || o.ally != ally || o._asleep || o.health.IsDead) continue;
                Vector2 d = me - (Vector2)o.transform.position;
                float r = myR + 0.5f * o.Scale, sq = d.sqrMagnitude;
                if (sq >= r * r) continue;
                float dist = Mathf.Sqrt(sq);
                if (dist < 0.01f) { if (_crowdA < 0f) _crowdA = Random.value * 6.28f; float a = _crowdA; d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); dist = 0.01f; }
                sum += d / dist * (1f - dist / r) * (o.Scale > Scale * 1.3f ? 1.6f : 1f);
            }
            return _crowd = Vector2.ClampMagnitude(sum, 1f);
        }

        // ------------------------------------------------------------ footprints (2026-12-05)
        readonly Footprints.Walker _feet = new Footprints.Walker();
        int _floats = -1;

        /// <summary>Bats, eyes, skulls, spirits and wraiths hover: they leave no prints.</summary>
        bool Floats
        {
            get
            {
                if (_floats < 0)
                {
                    string id = CaveForms.Base(typeId) ?? "";
                    _floats = ai == AIProfile.Wraith || id == HeroSoul.TypeId || id.Contains("Bat") || id == "FlameSkull" ||
                              id == "DemonWraith" || id == "WispWraith" || id == EspectroFx.TypeId || id == "CryptShade" || id == "HellBloodFlyer" ? 1 : 0;
                }
                return _floats == 1;
            }
        }

        void Prints()
        {
            if (Floats) return;
            float sp = moveVel.magnitude;
            if (sp < 0.3f) return;
            Footprints.Walk(transform.position, moveVel, _feet, Mathf.Clamp(0.7f / sp, 0.16f, 0.45f) * Mathf.Max(1f, Scale), Mathf.Max(1f, Scale));
        }

        /// <summary>Standing still next to another creature: drift apart slowly.</summary>
        void Unpile()
        {
            if (moveVel.sqrMagnitude > 0.01f || action != null) return;
            var c = Crowd();
            if (c.sqrMagnitude > 0.04f) { moveVel = c * walkSpeed * 0.6f; SetLocomotion(0.5f); }
        }

        Vector2 Steer(Vector2 dir)
        {
            var push = Crowd();
            if (push.sqrMagnitude > 0.0001f)
            {
                var v = dir + push * 1.3f;
                if (v.sqrMagnitude > 0.0001f) dir = v.normalized;
            }
            // tiny anti-stuck: if we barely moved while trying to, slide sideways for a moment
            if (((Vector2)transform.position - _lastPos).sqrMagnitude < 0.0004f) _stuckTimer += Time.deltaTime;
            else _stuckTimer = 0;
            _lastPos = transform.position;
            if (_stuckTimer > 0.35f) return (dir + Vector2.Perpendicular(dir) * _sideSign).normalized;
            return Around(dir);
        }

        /// <summary>A wall, water or a cliff ahead: takes the nearest open way instead of walking into it.</summary>
        Vector2 Around(Vector2 dir)
        {
            var w = WorldInfo.Current; if (w == null || !w.IsWorld || dir.sqrMagnitude < 0.01f) return dir;
            Vector2 at = transform.position; float look = 0.75f + 0.2f * Scale; if (w.Walkable(at + dir * look) || !w.Walkable(at)) return dir;
            for (int i = 1; i <= 3; i++)
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? _sideSign : -_sideSign; Vector2 d = Quaternion.Euler(0, 0, side * i * 38f) * dir;
                    if (w.Walkable(at + d * look)) { _sideSign = side; return d; }
                }
            return dir;
        }

        // ------------------------------------------------------------ wits (2026-12-25)
        int _patience, _dull = -1; float _aroundUntil, _nextWit, _nextDodge;
        /// <summary>Thinks while it fights. Slimes, slugs and tentacles do not; bosses have a mind of their own.</summary>
        public bool Clever { get { if (_dull < 0) { string id = typeId ?? ""; _dull = isBoss || id.StartsWith("Slime") || id.StartsWith("Tentacle") || id.StartsWith("FireSlug") || id == "LavaSlime" ? 1 : 0; } return _dull == 0; } }
        public int Dodges { get; private set; }

        /// <summary>Steps out of the way of an arrow or of a swing it sees coming.</summary>
        bool Wits(Actor p, float dist)
        {
            if (!Clever || Time.time < _nextWit) return false; _nextWit = Time.time + 0.1f; if (Time.time < _nextDodge) return false;
            float quick = ai == AIProfile.Brute || ai == AIProfile.Charger ? 0.25f : 0.6f; if (CaveForms.Is(typeId)) quick += 0.15f;
            if (EnemyWits.Incoming(Body, 0.6f * Scale, out var side)) { _nextDodge = Time.time + Random.Range(1.2f, 2.4f); if (Random.value < quick) { Run(Dodge(side)); return true; } }
            else if (ai != AIProfile.Duelist && p is PlayerController h && dist < 1.9f * Scale && Time.time - PlayerController.LastSwing < 0.12f && Vector2.Dot(h.facing, (Body - h.Body).normalized) > 0.3f)
            { _nextDodge = Time.time + Random.Range(2f, 3.5f); if (Random.value < quick * 0.6f) { Vector2 back = (Body - h.Body).normalized; Run(Dodge((back + Vector2.Perpendicular(back) * _sideSign * 0.7f).normalized)); return true; } }
            return false;
        }
        IEnumerator Dodge(Vector2 dir)
        {
            var w = WorldInfo.Current; if (w != null && w.IsWorld && !w.Walkable((Vector2)transform.position + dir * 1.2f)) dir = -dir;
            Dodges++; Lock(0.32f); SetLocomotion(1f); Fx.Spawn(FxKind.Dust, transform.position, -1);
            for (float t = 0; t < 0.22f; t += Time.deltaTime) { moveVel = dir * 6f; yield return null; }
            moveVel = Vector2.zero; action = null;
        }

        void Wander()
        {
            if (_habits != null && _habits.Tick(out var go, out float pace))
            {
                if (go == Vector2.zero) { moveVel = Vector2.zero; SetLocomotion(0); }
                else { moveVel = (ai == AIProfile.Wraith ? go : Steer(go)) * walkSpeed * pace; Face(go); SetLocomotion(pace > 1f ? 1f : 0.5f); }
                return;
            }
            if (Time.time > _nextWander)
            {
                _nextWander = Time.time + Random.Range(1.5f, 3.5f);
                _wanderTarget = Random.value < 0.35f ? (Vector2)transform.position : _home + Random.insideUnitCircle * 2.5f;
            }
            Vector2 to = _wanderTarget - (Vector2)transform.position;
            if (to.magnitude > 0.2f)
            {
                moveVel = (ai == AIProfile.Wraith ? to.normalized : Steer(to.normalized)) * walkSpeed * 0.5f;
                Face(to);
                SetLocomotion(0.5f);
            }
            else { moveVel = Vector2.zero; SetLocomotion(0); }
        }

        /// <summary>Lets the prey go and walks home (the beasts with a territory).</summary>
        public void GiveUp(Vector2 home) { ReleaseToken(); _wasChasing = false; _alerted = false; _wanderTarget = home; _nextWander = Time.time + 6f; }

        /// <summary>Joins the fight at once (a legion of Hell called it).</summary>
        public void Alert()
        {
            if (ally || health.IsDead) return;
            _wasChasing = true; _alerted = true;
            CreatureSleep.Wake(this);
            if (_asleep) { _asleep = false; if (anim) anim.enabled = true; rb.simulated = true; }
        }

        void AlertPack()
        {
            _alerted = true;
            foreach (var e in Active)
                if (e != this && !e._wasChasing && e.ai == AIProfile.Pack && Vector2.Distance(e.transform.position, transform.position) < 8f)
                { e._wasChasing = true; e._alerted = true; }
            Sfx.Voice(this, "alert", 0.7f);
            EnemyBarks.Say(this, EnemyBarks.Moment.CallPack, 1f, true);
        }

        // ------------------------------------------------------------ group tactics (EnemyTactics)
        bool _hasToken;
        float _tokenAt, _tokenRetryAt;
        static int _tacticSeq;
        /// <summary>Stable number for this enemy: its slot on the ring and the timing of its feints.</summary>
        public int TacticId { get; } = ++_tacticSeq;

        /// <summary>Melee fighters take turns to attack the player; ranged, ghosts, ambushers, bosses and allies do not.</summary>
        public bool UsesTokens => !ally && !isBoss && !ranged &&
            (ai == AIProfile.Brute || ai == AIProfile.Pack || ai == AIProfile.Skirmisher || ai == AIProfile.Charger || ai == AIProfile.Duelist);
        /// <summary>Takes a slot on the ring around the player (melee waiting their turn, and ranged spreading out).</summary>
        public bool InRing => UsesTokens || ai == AIProfile.Kiter || ai == AIProfile.Caster || ai == AIProfile.Bomber;
        public bool HasToken => _hasToken;

        /// <summary>May strike now: has a turn, or is pressed right against the target, or is fighting someone else (an ally).</summary>
        bool HasTurn(float dist) => !UsesTokens || _hasToken || dist < 0.55f + Girth || !(_curTarget is PlayerController);
        Actor _curTarget;

        void ReleaseToken() { if (_hasToken) { _hasToken = false; EnemyTactics.Release(this); } }

        void TacticsTick(Actor p, float dist)
        {
            if (_hasToken)
            {
                if (dist > 7f || Time.time - _tokenAt > 5f) { ReleaseToken(); _tokenRetryAt = Time.time + 1f; }    // gave up: let another try
                return;
            }
            if (Time.time < _tokenRetryAt || dist > 5.5f || Time.time < _fleeUntil) return;
            _tokenRetryAt = Time.time + 0.25f;
            TalkTactics(p);
            // an opportunist behind the player may cut in while the player is busy swinging at someone else
            bool behind = p is PlayerController pc && Vector2.Dot(pc.facing, (Body - p.Body).normalized) < -0.25f;
            bool busy = Time.time - PlayerController.LastSwing < 0.45f;
            if (EnemyTactics.Request(this, behind && busy))
            {
                _hasToken = true; _tokenAt = Time.time;
                if (behind && busy) EnemyBarks.Say(this, EnemyBarks.Moment.Opportunist, 0.8f);
            }
        }

        static float _nextPlan;

        /// <summary>Talking while they circle: a leader's plan answered by another, and the cry when the player is nearly done.</summary>
        void TalkTactics(Actor p)
        {
            if (p is PlayerController pc && pc.health.hp <= pc.health.maxHP * 0.35f) { EnemyBarks.Say(this, EnemyBarks.Moment.Finish, 0.08f); return; }
            if (Time.time < _nextPlan) return;
            // the toughest of a group of three or more gives the plan (an elite or champion when there is one)
            EnemyController best = null, other = null; int n = 0;
            foreach (var e in Active)
            {
                if (e == null || e.ally || !e._wasChasing || e.health.IsDead || e.isBoss) continue;
                if (Vector2.Distance(e.transform.position, transform.position) > 9f) continue;
                n++;
                if (best == null || e.rank > best.rank || (e.rank == best.rank && e.health.maxHP > best.health.maxHP)) { other = best ?? other; best = e; }
                else if (other == null) other = e;
            }
            if (n < 3 || best != this || other == null) return;
            _nextPlan = Time.time + Random.Range(12f, 18f);
            EnemyBarks.Plan(this, other, this);
        }

        /// <summary>No turn yet: circle on the ring around the player (behind first), feint, and back off when they swing.</summary>
        void WaitTurn(Actor p, float dist, Vector2 dir, float sp)
        {
            float r = (2.6f + (TacticId & 3) * 0.25f) * Scale + Girth * 0.6f;
            if (Time.time - PlayerController.LastSwing < 0.35f && dist < r * 0.95f) { Move(-dir, sp); Face(dir); return; }   // dodge the swing
            Vector2 spot = EnemyTactics.RingPoint(this, p, r);
            Vector2 go = spot - Body;
            EnemyBarks.Say(this, EnemyBarks.Moment.Wait, 0.004f);
            if (dist < r * 0.7f) Move(-dir, sp * 0.8f);                                          // too close without a turn
            else if (go.magnitude > 0.5f) Move(go.normalized, go.magnitude > 2f ? sp : sp * 0.7f);
            else
            {
                // on the spot: shuffle sideways and now and then a feint step forward
                bool feint = Mathf.Sin(Time.time * 2.3f + TacticId) > 0.85f;
                Move(feint ? (dir + Strafe(dir, 0f)).normalized : Strafe(dir, -0.1f), walkSpeed * (feint ? 0.9f : 0.45f));
            }
            Face(dir);
        }

        void MournComrade()
        {
            EnemyController near = null; float best = 6f;
            foreach (var e in Active)
            {
                if (!e || e == this || e.ally || e.health.IsDead || !e._wasChasing) continue;
                float d = Vector2.Distance(e.transform.position, transform.position);
                if (d < best) { best = d; near = e; }
            }
            if (near != null) EnemyBarks.Say(near, EnemyBarks.Moment.AllyDown, 0.55f);
        }

        /// <summary>An elite or champion fell: the common enemies around lose heart and fall back for a moment.</summary>
        void BreakMorale()
        {
            int n = 0;
            foreach (var e in Active)
            {
                if (!e || e == this || e.ally || e.isBoss || e.rank != EnemyRank.Normal || e.health.IsDead || !e._wasChasing) continue;
                if (Vector2.Distance(e.transform.position, transform.position) > 8f) continue;
                e._fleeUntil = Time.time + Random.Range(1.6f, 2.8f); e.ReleaseToken(); n++;
                if (n == 1) EnemyBarks.Say(e, EnemyBarks.Moment.Panic, 1f, true);
            }
            if (n > 0) UIRoot.Toast("¡SUS SEGUIDORES VACILAN!", 1.4f);
        }

        // ------------------------------------------------------------ attacks
        protected override CharacterAnimationController CreateAnimController() => gameObject.AddComponent<EnemyAnimationController>();

        /// <summary>Wears another character's animations (the hero's soul looks like the hero). Before Awake is best.</summary>
        public void UseAnimations(RuntimeAnimatorController ctrl)
        {
            var a = anim ? anim : GetComponentInChildren<Animator>();
            if (a && ctrl) { BodyLook.Forget(a); a.runtimeAnimatorController = ctrl; }
        }

        EnemyAnimationController EAnim => AnimCtrl as EnemyAnimationController;
        /// <summary>Last attack played (tests): Attack / HeavyAttack / SpecialAttack.</summary>
        public string LastMove { get; private set; } = "";

        /// <summary>Melee blow: the "Attack" trigger plays PrepareAttack (telegraph) -> Attack -> AttackRecovery; the
        /// weapon hitbox is open only between the HitOn and HitOff events of the strike frames.</summary>
        IEnumerator Melee()
        {
            bool heavy = Random.value < (_enraged ? heavyChance + 0.3f : heavyChance) + (_patience >= 2 ? 0.6f : 0f); _patience = 0;
            moveVel = Vector2.zero;
            SetLocomotion(0);
            float windup = (heavy ? 0.42f : 0.3f) * (_enraged ? 0.8f : 1f) * (Clever ? Random.Range(0.9f, 1.3f) : 1f);      // never the same beat twice
            _nextAttack = Time.time + attackCooldown * (_enraged ? 0.7f : 1f);
            string move = heavy ? "HeavyAttack" : "Attack";
            LastMove = move;
            float defReach = attackRange * 0.7f, defRadius = heavy ? 0.9f : 0.7f;
            var d = EAnim ? EAnim.Data(move, defReach, defRadius) : AttackAnimationData.Make("Enemy", move, windup, windup + 0.1f, windup + 0.45f, defReach, defRadius);
            float speed = d.SpeedFor(windup);
            Lock(d.end / speed + 0.1f);
            Sfx.PlayAt(heavy ? "heavy_swing" : "swing", transform.position, 0.7f); if (Random.value < 0.5f) Sfx.Voice(this, "attack", 0.6f);
            int hits = 0;
            var cb = new CharacterAnimationController.Callbacks
            {
                // tell: parry now (the PrepareAttack frames raise the weapon while the body glows)
                telegraph = () => { if (sr && !ally) sr.color = heavy ? new Color(1f, 0.55f, 0.45f) : new Color(1f, 0.95f, 0.75f); },
                hitOn = () =>
                {
                    ApplyLook(); if (_skill != null) _skill.Swing(heavy); if (TryGetComponent<JefeLook>(out var jefe)) jefe.Cut(heavy);
                    float reach = Mathf.Max(d.reach, defReach * 0.8f), radius = Mathf.Max(d.radius, defRadius * 0.8f);
                    if (_shape) { reach = Mathf.Max(StrikeRange, _shape.Reach) / Scale * (facing.x == 0f ? 0.8f : 1f); radius = Mathf.Max(0.45f / Scale, reach * (heavy ? 0.55f : 0.45f)); }     // as far as the drawn weapon goes
                    Hitbox.Open(d, new DamageInfo { amount = heavy ? damage + 1 : damage, knockback = heavy ? 8f : 5f, source = health.team, heavy = heavy },
                                reach, radius, null, false);
                },
                hitOff = () =>
                {
                    hits = Hitbox.Close();
                    if (hits == 0) Sfx.PlayAt("wpn_whiff", transform.position, 0.35f);
                    if (heavy && d.shake > 0 && hits > 0) CameraFollow.Shake(d.shake, 0.08f);
                },
            };
            yield return AnimCtrl.RunAttack(d, speed, cb);
            ApplyLook();
            if (ai == AIProfile.Skirmisher) _retreatUntil = Time.time + 0.9f;
            if (ai == AIProfile.Wraith && hits > 0) StartCoroutine(Fade(1.2f));
            if (UsesTokens) { ReleaseToken(); _tokenRetryAt = Time.time + Random.Range(0.7f, 1.5f) * (rank == EnemyRank.Normal ? 1f : 0.6f); }
            action = null;
        }

        EnemySkill _skill; float _frenzyUntil;
        IEnumerator Skill(Actor p)
        {
            yield return _skill.Use(p);
            moveVel = Vector2.zero; _nextAttack = Mathf.Max(_nextAttack, Time.time + 0.5f); action = null;
        }
        /// <summary>For EnemySkill: moves it while its ability lasts, keeps it from thinking, makes it furious for a while.</summary>
        public void Glide(Vector2 v) { moveVel = v; }
        public void Freeze(float seconds) { SetLocomotion(0); Lock(seconds); }
        public void Frenzy(float seconds) { _frenzyUntil = Time.time + seconds; }
        public bool Frenzied => Time.time < _frenzyUntil;

        IEnumerator Ranged(Actor p)
        {
            moveVel = Vector2.zero;
            SetLocomotion(0);
            _nextRanged = Time.time + rangedCooldown * (_enraged ? 0.6f : 1f);
            LastMove = "SpecialAttack";
            var d = EAnim ? EAnim.Data("SpecialAttack", attackRange * 0.7f, 0.7f) : AttackAnimationData.Make("Enemy", "SpecialAttack", -1f, -1f, 0.75f, 0.5f, 0.5f, HitShape.Arc, 0.45f);
            float speed = d.SpeedFor(0.45f);
            Lock(d.end / speed + 0.05f);
            bool fired = false;
            // the bolt / fireball / spit leaves on the Projectile frame of the animation
            var cb = new CharacterAnimationController.Callbacks { projectile = () => { fired = true; FireRanged(p); } };
            yield return AnimCtrl.RunAttack(d, speed, cb);
            if (!fired) FireRanged(p);
            action = null;
        }

        void FireRanged(Actor p)
        {
            if (p == null || health.IsDead) return;
            Vector2 dir = EnemyWits.Lead(Body, p, 6.5f);
            if (typeId == "LichPlague")                                          // its own plague skull, not a fireball
            {
                Sfx.PlayAt("magic", transform.position, 0.7f);
                LichFx.Shoot(LichFx.Kind.Plague, Body + dir * 0.8f, dir, 6.5f, rangedDamage, health.team, transform);
                return;
            }
            if (typeId == EspectroFx.TypeId)                                    // the comets of his own drawing, three at once when enraged
            {
                Sfx.PlayAt("magic", transform.position, 0.7f); int n = _enraged ? 3 : 1;
                for (int i = 0; i < n; i++) EspectroFx.Comet(Body + dir * 1.2f, Quaternion.Euler(0, 0, (i - (n - 1) / 2f) * 16f) * dir, 6f, rangedDamage, transform);
                return;
            }
            if (typeId == "WispWraith")                                          // its green ghost-fire, one ball (three when enraged)
            {
                Sfx.PlayAt("magic", transform.position, 0.7f);
                int n = _enraged || rank == EnemyRank.Champion ? 3 : 1;
                for (int i = 0; i < n; i++)
                    LichFx.Shoot(LichFx.Kind.Wisp, Body + dir * 0.6f, Quaternion.Euler(0, 0, (i - (n - 1) / 2f) * 16f) * dir, 6f, rangedDamage, health.team, transform);
                return;
            }
            bool bolt = typeId == "ImpCrossbow" || CaveForms.Base(typeId) == "SkeletonAxe" || shootsArrows;     // crossbow imps (and an archer's soul) shoot bolts, not fire
            var prefab = bolt ? GameAssets.I.arrowPrefab : kind == EnemyKind.Demon ? GameAssets.I.fireballPrefab : GameAssets.I.spitPrefab;
            Sfx.PlayAt(bolt ? "crossbow_shot" : kind == EnemyKind.Demon ? "fireball" : "spit", transform.position);
            int shots = _enraged || rank == EnemyRank.Champion ? 3 : (typeId == "DemonAsh" ? 2 : 1);
            for (int i = 0; i < shots; i++)
            {
                float ang = (i - (shots - 1) / 2f) * 18f;
                Vector2 d = Quaternion.Euler(0, 0, ang) * dir;
                var pr = Projectile.Fire(prefab, Body + d * 0.5f * Scale, d, kind == EnemyKind.Demon ? 6f : 7f, rangedDamage, health.team, transform);
                if (_skill != null) _skill.Dress(pr);
                if (pr && (ally || typeId == "Summoner")) pr.GetComponentInChildren<SpriteRenderer>().color = new Color(0.8f, 0.5f, 1f);
            }
        }

        IEnumerator Blink(Actor p)
        {
            _nextSpecial = Time.time + Random.Range(4.5f, 7f);
            Lock(0.6f); moveVel = Vector2.zero;
            Trigger("CastSpell");
            if (TryGetComponent<SummonerPose>(out var smoke)) smoke.Play("teleport", 15f);      // he comes apart into smoke
            Fx.Spawn(FxKind.Poof, Body);
            Sfx.PlayAt("blink", transform.position, 0.8f);
            yield return new WaitForSeconds(0.2f);
            for (int i = 0; i < 8 && p != null; i++)
            {
                Vector2 t = p.Body + Random.insideUnitCircle.normalized * Random.Range(2.4f, 3.6f);
                if (Physics2D.OverlapCircle(t, 0.35f, ~0) is Collider2D c && !c.isTrigger) continue;
                rb.position = t - Vector2.up * bodyHeight * Scale; transform.position = rb.position;
                break;
            }
            Fx.Spawn(FxKind.Summon, transform.position);
            _nextRanged = Mathf.Min(_nextRanged, Time.time + 0.35f);
            yield return new WaitForSeconds(0.2f);
            action = null;
        }

        IEnumerator Charge(Actor p)
        {
            _nextSpecial = Time.time + Random.Range(4f, 6f);
            moveVel = Vector2.zero; SetLocomotion(0);
            Vector2 dir = ((Vector2)p.Body - StrikeFrom).normalized;
            Face(dir);
            Lock(1.4f);
            Trigger("HeavyAttack");
            Sfx.Voice(this, "alert", 0.9f);
            for (float t = 0; t < 0.5f; t += Time.deltaTime)                      // wind-up tremble
            {
                if (sr) sr.transform.localPosition = new Vector3(Mathf.Sin(t * 80f) * 0.04f, 0, 0);
                yield return null;
            }
            if (sr) sr.transform.localPosition = Vector3.zero;
            bool hit = false; float stuck = 0; Vector2 last = rb.position;
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                moveVel = dir * 11f;
                SetLocomotion(1f);
                if (!hit && p != null && Vector2.Distance(p.Body, StrikeFrom) < (_shape ? Mathf.Max(0.7f, _shape.Half * 0.85f) : 0.8f * Scale))
                {
                    hit = p.health.Damage(new DamageInfo { amount = damage + 2, knockback = 11f, direction = dir, source = health.team, heavy = true, attacker = transform });
                    if (hit) CameraFollow.Shake(0.2f, 0.12f);
                }
                if ((rb.position - last).sqrMagnitude < 0.0009f) stuck += Time.deltaTime; else stuck = 0;
                last = rb.position;
                if (stuck > 0.08f) { Fx.Spawn(FxKind.Dust, transform.position, 6); CameraFollow.Shake(0.15f, 0.08f); Lock(0.9f); break; }   // hit a wall: dazed
                yield return null;
            }
            moveVel = Vector2.zero; SetLocomotion(0);
            _nextAttack = Time.time + attackCooldown;
            action = null;
        }

        IEnumerator Lunge(Actor p)
        {
            Hide(false);
            Trigger("Attack");
            Sfx.PlayAt("spit", transform.position);
            Fx.Spawn(FxKind.Splash, transform.position);
            Vector2 dir = ((Vector2)p.Body - Body).normalized;
            Face(dir);
            Lock(0.8f);
            _wasChasing = true;
            bool hit = false;
            for (float t = 0; t < 0.28f; t += Time.deltaTime)
            {
                moveVel = dir * 8.5f;
                if (!hit && p != null && Vector2.Distance(p.Body, StrikeFrom) < (_shape ? Mathf.Max(0.7f, _shape.Half * 0.9f) : 0.8f))
                    hit = p.health.Damage(new DamageInfo { amount = damage + 1, knockback = 6f, direction = dir, source = health.team, attacker = transform });
                yield return null;
            }
            moveVel = Vector2.zero;
            _nextAttack = Time.time + attackCooldown;
            action = null;
        }

        IEnumerator Sidestep(Actor p)
        {
            _nextSpecial = Time.time + Random.Range(2.2f, 3.5f);
            Vector2 away = ((Vector2)Body - p.Body).normalized;
            Vector2 dir = (Vector2.Perpendicular(away) * _sideSign + away * 0.6f).normalized;
            Lock(0.5f);
            Trigger("Roll");
            health.SetInvulnerable(true);
            for (float t = 0; t < 0.3f; t += Time.deltaTime) { moveVel = dir * 6.5f; yield return null; }
            health.SetInvulnerable(false);
            moveVel = Vector2.zero;
            _nextAttack = Time.time;                    // counter-attack right away
            action = null;
        }

        IEnumerator Fade(float seconds)
        {
            health.SetInvulnerable(true);
            if (_col) _col.enabled = false;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (sr) { var c = sr.color; c.a = Mathf.Lerp(0.72f, 0.08f, Mathf.PingPong(t * 2f / seconds, 1f) * 2f); sr.color = c; }
                yield return null;
            }
            if (_col) _col.enabled = true;
            health.SetInvulnerable(false);
            ApplyLook();
        }

        internal void Hide(bool on)
        {
            _hidden = on; _hideAt = 0;
            ApplyLook();
        }

        // ------------------------------------------------------------ damage
        DamageInfo Filter(DamageInfo d)
        {
            if (shielded) { _immuneHit = true; d.amount = 0; return d; }
            _immuneHit = false;
            // the fallen knight raises its shield against frontal hits it sees coming
            if (ai == AIProfile.Duelist && !Locked && Vector2.Dot(d.direction, facing) < -0.3f && Random.value < (rank == EnemyRank.Normal ? 0.3f : 0.45f))
                d.amount = 0;
            if (knockbackResist > 0) d.knockback *= 1f - knockbackResist;
            if (isBoss && d.amount > 0 && !d.sure && TryGetComponent<BossBrain>(out var giant) && giant.IsGiant) d.amount = Mathf.Max(1, Mathf.RoundToInt(d.amount * giant.Taken));   // open, armoured or by his banner
            if (d.element == Element.Holy && kind == EnemyKind.Demon) d.amount = Mathf.CeilToInt(d.amount * 1.5f);
            if (d.source == Team.Player && d.amount > 0 && (isBoss || rank == EnemyRank.Champion) && GameManager.State.Skill("bosshunter"))
                d.amount = Mathf.CeilToInt(d.amount * 1.2f);                                // skill: Cazador de jefes
            return d;
        }

        bool _immuneHit;

        void OnAvoided(DamageInfo d)
        {
            if (_immuneHit) { Sfx.Play("block", 0.6f); UIRoot.Popup(Body + Vector2.up * 0.7f * Scale, "INMUNE", new Color(0.8f, 0.55f, 1f)); return; }
            Trigger("BlockHit");
            Sfx.PlayAt("block", transform.position);
            UIRoot.Popup(Body + Vector2.up * 0.5f, "BLOQUEO", UIRoot.Cream);
            _nextAttack = Time.time + 0.15f;
        }

        protected override void OnDamaged(DamageInfo d)
        {
            base.OnDamaged(d);
            var blood = Blood.ColorOf(this);
            if (blood.HasValue) Blood.Hit(Body, transform.position, d, blood.Value, health.maxHP, health.IsDead);
            UIRoot.Popup(Body + Vector2.up * 0.45f * Scale, d.crit ? d.amount + "!" : d.amount.ToString(), d.crit ? UIRoot.Gold : Color.white);
            if (_hidden) Hide(false);
            if (health.IsDead) return;
            if (d.element != Element.None) ApplyElement(d.element);
            _wasChasing = true;   // getting shot from afar wakes them up
            if (Random.value < 0.6f) Sfx.Voice(this, "hurt", 0.7f);
            bool stagger = (!isBoss && rank != EnemyRank.Champion) || d.heavy;
            if (stagger && knockbackResist < 0.7f) { CancelAction(); health.SetInvulnerable(false); Lock(isBoss ? 0.15f : 0.3f); }
            bool retreats = ai == AIProfile.Skirmisher || ai == AIProfile.Kiter ||
                            (rank == EnemyRank.Normal && (ai == AIProfile.Pack || ai == AIProfile.Duelist || ai == AIProfile.Caster));
            if (!_fled && !ShowsBar && retreats && health.hp <= health.maxHP * 0.3f)
            { _fled = true; _fleeUntil = Time.time + 2.5f; ReleaseToken(); EnemyBarks.Say(this, EnemyBarks.Moment.Retreat, 0.85f, true); }
            else if (!isBoss) EnemyBarks.Say(this, EnemyBarks.Moment.Hurt, 0.12f);
            if (ShowsBar && !_enraged && health.hp <= health.maxHP / 2)
            {
                _enraged = true;
                MonsterVoices.Roar(this);
                Fx.Spawn(FxKind.Summon, transform.position, -1, 10f);
                CameraFollow.Shake(0.4f, 0.15f);
                UIRoot.Toast("¡" + displayName + " SE ENFURECE!");
            }
        }

        protected override void OnDied()
        {
            DiedAt = Time.time;
            _stunUntil = 0;
            _bodySprite = null; _deathFirst = 0;
            Sfx.PlayAt("enemy_die", transform.position); Sfx.Voice(this, "die", 0.9f);
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            if (ally) { Summoning.OnAllyDied(this); StartCoroutine(FadeOut()); return; }
            if (summoner == null) DropLoot();
            ReleaseToken();
            if (rank != EnemyRank.Normal && !isBoss) BreakMorale();
            else if (!ally) MournComrade();
            GameManager.EnemyKilled(this);
            if (summoner != null) summoner.GetComponent<SummonerBoss>()?.MinionDied(this);
            if (ai == AIProfile.Bomber) StartCoroutine(Explode());
            StartCoroutine(FadeOut());
        }

        // ------------------------------------------------------------ elements (weapon effects)
        Coroutine _dot;
        float _slowUntil;
        /// <summary>Its feet are caught (webs, ice).</summary>
        public void Bog(float seconds) => _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);

        void ApplyElement(Element e)
        {
            switch (e)
            {
                case Element.Fire: if (_dot != null) StopCoroutine(_dot); _dot = StartCoroutine(Dot(3, new Color(1f, 0.55f, 0.3f), FxKind.Explosion)); break;
                case Element.Venom: if (_dot != null) StopCoroutine(_dot); _dot = StartCoroutine(Dot(4, new Color(0.6f, 1f, 0.4f), FxKind.Splash)); break;
                case Element.Frost: _slowUntil = Time.time + 2f; StartCoroutine(Tint(new Color(0.6f, 0.85f, 1f), 2f)); break;
            }
        }

        IEnumerator Dot(int ticks, Color c, FxKind fx)
        {
            for (int i = 0; i < ticks && !health.IsDead; i++)
            {
                yield return new WaitForSeconds(1f);
                if (health.IsDead) break;
                if (sr) sr.color = c;
                health.hp = Mathf.Max(1, health.hp - 1);           // damage over time never steals the kill
                UIRoot.Popup(Body + Vector2.up * 0.45f, "1", c);
                yield return new WaitForSeconds(0.12f);
                ApplyLook();
            }
            _dot = null;
        }

        IEnumerator Tint(Color c, float seconds)
        {
            if (sr) sr.color = c;
            yield return new WaitForSeconds(seconds);
            ApplyLook();
        }

        IEnumerator Explode()
        {
            yield return new WaitForSeconds(0.45f);
            Fx.Spawn(FxKind.Explosion, Body);
            Sfx.Play("fireball");
            CameraFollow.Shake(0.2f, 0.1f);
            Combat.Hit(Body, 1.5f * Scale, new DamageInfo { amount = Mathf.Max(2, damage + 1), knockback = 9f, source = health.team, heavy = true }, transform);
        }

        /// <summary>What this enemy carried: rolled when it dies and left inside its body (see Corpse).</summary>
        List<Corpse.Loot> _loot;

        void DropLoot()
        {
            var s = GameManager.State;
            if (noLoot) { _loot = null; return; }
            var l = new List<Corpse.Loot>();
            void Add(PickupKind k, string id, int n)
            {
                var same = l.Find(x => x.kind == k && x.id == id);
                if (same != null) same.n += n; else l.Add(new Corpse.Loot { kind = k, id = id, n = n });
            }
            if (coins > 0) Add(PickupKind.Coin, "", GameManager.State != null ? Mathf.RoundToInt(coins * GameManager.State.LootLuck) : coins);   // Suerte
            if (Random.value < potionChance) Add(PickupKind.Material, Random.value < 0.25f ? "venda" : "hierba", 1);
            if (Beyond.Contains(transform.position) && Random.value < (rank == EnemyRank.Normal ? 0.25f : 0.7f))
                Add(PickupKind.Material, "brasa", 1);                                // Hell's embers
            foreach (var (id, chance) in CraftDB.Drops(typeId, kind))
                if (Random.value < chance * (rank == EnemyRank.Normal ? 1f : 1.6f)) Add(PickupKind.Material, id, rank == EnemyRank.Champion ? 2 : 1);
            float ac = arrowChance + (s.classId == "ranger" ? 0.3f : 0f);
            if (Random.value < ac) Add(PickupKind.Arrows, "", 5);
            // equipment: rare from normal enemies, likely from elites, always from champions and bosses
            float itemChance = isBoss ? 1f : rank == EnemyRank.Champion ? 1f : rank == EnemyRank.Elite ? 0.35f : 0.04f;
            itemChance = Mathf.Min(1f, itemChance * s.LootLuck);                                   // Suerte (2026-12-05)
            if (s.Skill("treasure")) { itemChance = Mathf.Min(1f, itemChance * 2f); if (coins > 0) Add(PickupKind.Coin, "", 1); }   // skill: Olfato de tesoro
            if (Random.value < itemChance)
            {
                var floor = isBoss ? Rarity.Epic : rank == EnemyRank.Champion ? Rarity.Rare : Rarity.Common;
                var item = ItemDB.Roll(ItemDB.RollRarity(s.Threat, floor), isBoss ? Rarity.Legendary : rank == EnemyRank.Normal ? Rarity.Epic : Rarity.Legendary);
                if (item != null) Add(PickupKind.Item, item.id, 1);
            }
            extraLoot?.Invoke(l);
            _loot = l;
        }

        // the body for the corpse: the last frame of the death animation that still shows most of the creature
        // (31 of the death animations end on an empty frame: it fades away, and the corpse came out invisible)
        Sprite _bodySprite; bool _bodyFlip; int _deathFirst;

        void TrackBody()
        {
            if (sr == null || !sr.enabled || sr.sprite == null) return;
            int a = SpriteOpacity.Count(sr.sprite);
            if (_deathFirst == 0 && a > 0) _deathFirst = a;
            if (a < 0 || (a > 0 && a >= _deathFirst * 0.35f)) { _bodySprite = sr.sprite; _bodyFlip = sr.flipX; }
        }

        /// <summary>Leaves the body (with the loot, if any). If the body can't be drawn (no sprite) the loot falls to the ground as before.</summary>
        void LeaveCorpse()
        {
            var l = _loot; _loot = null;
            if (ally || noLoot) return;                                          // your own summons and your soul just vanish
            TrackBody();
            if (Corpse.Leave(this, sr, displayName, l ?? new List<Corpse.Loot>(), _bodySprite, _bodyFlip) != null) return;
            if (l == null) return;
            var a = GameAssets.I;
            foreach (var e in l)
                switch (e.kind)
                {
                    case PickupKind.Coin: for (int i = 0; i < e.n; i++) Pickup.Drop(a.coinPrefab, transform.position); break;
                    case PickupKind.Arrows: Pickup.Drop(a.arrowsPickupPrefab, transform.position); break;
                    case PickupKind.Item: { var it = ItemDB.Get(e.id); if (it != null) Pickup.DropItem(it, transform.position); break; }
                    default: Pickup.DropMat(e.id, transform.position, e.n); break;
                }
        }

        IEnumerator FadeOut()
        {
            // with the Summoner's curse the body lingers a few seconds so it can be raised (V)
            yield return new WaitForSeconds(ShowsBar ? 2.5f : !ally && summoner == null && Summoning.Cursed ? Summoning.CorpseSeconds : 1.1f);
            if (this == null) yield break;
            LeaveCorpse();
            Fx.Spawn(FxKind.Poof, Body);
            if (ShowsBar) UIRoot.HideBoss();
            if (isBoss || spawned || ally)
            {
                if (ShowsBar) { Fx.Spawn(FxKind.Explosion, Body); CameraFollow.Shake(0.5f, 0.2f); }
                Destroy(gameObject, 0.1f); yield break;
            }
            gameObject.SetActive(false);
            GameManager.ScheduleRespawn(this);
        }

        /// <summary>A night creature caught by the sunrise: burns away without loot.</summary>
        public void Burn()
        {
            if (health.IsDead) return;
            Fx.Spawn(FxKind.Poof, Body);
            Fx.Spawn(FxKind.Sparkle, Body);
            if (_bossBarShown) UIRoot.HideBoss();
            Destroy(gameObject);
        }

        /// <summary>Back to life at home (called by GameManager after the respawn delay).</summary>
        public void Respawn()
        {
            transform.position = _home;
            gameObject.SetActive(true);
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = true;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = true;
            if (ai == AIProfile.Wraith && _col) _col.isTrigger = true;
            rb.simulated = true;
            health.Init(maxHP);
            if (anim) { anim.enabled = true; anim.SetBool("IsDead", false); anim.Rebind(); }
            _enraged = false; _wasChasing = false; _asleep = false; _fled = false; DiedAt = -1f; _stunUntil = 0;
            if (ai == AIProfile.Ambusher) Hide(true); else ApplyLook();
            Face(Vector2.down);
            GameManager.RegisterEnemy(this);
        }

        // ------------------------------------------------------------ parry stun
        /// <summary>The player parried this enemy's blow: it reels, open to a critical riposte.</summary>
        public void Parried(PlayerController by)
        {
            if (health.IsDead) return;
            float secs = isBoss ? 1.3f : rank == EnemyRank.Champion ? 1.7f : 2.4f;
            Stun(secs);
            knockVel = ((Vector2)transform.position - (Vector2)by.transform.position).normalized * 3f;
        }

        public void Stun(float seconds)
        {
            LiveCoop.Stunned(this, seconds);
            CancelAction();
            health.SetInvulnerable(false);
            moveVel = Vector2.zero;
            _stunUntil = Time.time + seconds;
            Lock(seconds);
            Trigger("Knockback");
            UIRoot.Popup(Body + Vector2.up * 0.6f * Scale, "ATURDIDO", UIRoot.Gold);
            if (_stunFx != null) StopCoroutine(_stunFx);
            _stunFx = StartCoroutine(StunFx());
        }

        /// <summary>A combo breaks its guard: it reels for a moment, without being open to a riposte. Bosses only lose the shield.</summary>
        public void Stagger(float seconds)
        {
            if (health.IsDead || shielded || net != null) return;
            if (isBoss) { if (!Locked) Lock(0.12f); return; }
            if (rank == EnemyRank.Champion) seconds *= 0.6f;
            CancelAction(); moveVel = Vector2.zero; Lock(seconds); Trigger("Knockback");
        }

        public void EndStun()
        {
            _stunUntil = 0;
            lockUntil = Time.time + 0.35f;
        }

        IEnumerator StunFx()
        {
            float next = 0;
            while (Stunned)
            {
                if (sr) sr.color = Color.Lerp(Color.white, new Color(1f, 0.9f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 18f));
                if (Time.time > next) { next = Time.time + 0.35f; Fx.Spawn(FxKind.Sparkle, Body + Vector2.up * (0.55f * Scale) + Random.insideUnitCircle * 0.2f, 110); }
                yield return null;
            }
            ApplyLook();
            _stunFx = null;
        }

        // ------------------------------------------------------------ targets: the player, or the player's raised allies
        static readonly List<EnemyController> _allies = new List<EnemyController>(); static int _alliesFrame = -1;
        /// <summary>The hero's summoned ones, gathered once a frame for everybody.</summary>
        static List<EnemyController> Allies()
        {
            if (_alliesFrame == Time.frameCount) return _allies; _alliesFrame = Time.frameCount; _allies.Clear(); foreach (var e in Active) if (e != null && e.ally) _allies.Add(e); return _allies;
        }
        Actor ChooseTarget(PlayerController p)
        {
            Actor best = null; float bd = 999f;
            if (p != null && !p.health.IsDead && Interior.Current == null) { best = p; bd = Vector2.Distance(Body, p.Body); }
            foreach (var h in RemoteHero.All)                              // co-op: the other heroes too
            {
                if (h == null || h.health.IsDead) continue;
                float d = Vector2.Distance(Body, h.Body); if (d < bd) { bd = d; best = h; }
            }
            foreach (var e in Allies())
            {
                if (e == null || !e.ally || e.health.IsDead) continue;
                float d = Vector2.Distance(Body, e.Body) * 1.25f;          // prefers the player at equal distance
                if (d < bd && d < aggroRange * 1.5f) { bd = d; best = e; }
            }
            return best;
        }

        // ------------------------------------------------------------ ally brain (the Summoner's curse)
        void AllyThink(PlayerController p)
        {
            if (p == null || p.health.IsDead) { moveVel = Vector2.zero; SetLocomotion(0); return; }
            Vector2 anchor = allyTask == Summoning.Guard ? guardPoint : (Vector2)p.transform.position;
            float radius = allyTask == Summoning.Attack ? 9f : allyTask == Summoning.Guard ? 5f : 6f;
            EnemyController foe = null; float bd = radius;
            foreach (var e in Active)
            {
                if (e == null || e == this || e.ally || e.health.IsDead || e._asleep || e.Hidden || !e.isActiveAndEnabled) continue;
                float d = Vector2.Distance(e.Body, anchor);
                if (d < bd) { bd = d; foe = e; }
            }
            if (foe != null && (allyTask != Summoning.Guard || Vector2.Distance(foe.Body, guardPoint) < radius))
            {
                Vector2 to = foe.Body - Body;
                float dist = to.magnitude;
                Face(to);
                if (ranged && dist >= rangedMin && dist <= rangedMax && Time.time >= _nextRanged) { Run(Ranged(foe)); return; }
                if (dist <= attackRange * Scale && Time.time >= _nextAttack) { Run(Melee()); return; }
                Move(to.normalized, chaseSpeed);
                return;
            }
            Vector2 back = anchor - (Vector2)transform.position;
            float far = back.magnitude;
            if (far > 15f && allyTask != Summoning.Guard) { rb.position = anchor + Random.insideUnitCircle.normalized * 1.2f; Fx.Spawn(FxKind.Summon, rb.position); return; }
            if (far > (allyTask == Summoning.Guard ? 0.4f : 1.8f)) { Face(back); Move(back.normalized, far > 4f ? chaseSpeed * 1.2f : walkSpeed); }
            else { moveVel = Vector2.zero; SetLocomotion(0); if (allyTask != Summoning.Guard) Face(p.Body - Body); }
        }

        /// <summary>The body was raised by the player: hide it (the resident still respawns later as usual).</summary>
        public void ConsumeCorpse()
        {
            DiedAt = -1f;
            foreach (var r in GetComponentsInChildren<SpriteRenderer>()) r.enabled = false;
            Fx.Spawn(FxKind.Summon, transform.position, -1, 12f);
        }

        /// <summary>Turns this (freshly spawned) enemy into one of the player's raised allies.</summary>
        public void MakeAlly(string task)
        {
            ally = true; spawned = true; allyTask = task;
            health.team = Team.Player;
            displayName = "ALIADO: " + displayName;
            coins = 0; potionChance = 0; arrowChance = 0; xpReward = 0;
            if (ai == AIProfile.Ambusher) Hide(false);
            if (ai == AIProfile.Wraith && _col) _col.isTrigger = false;
            ApplyLook();
        }

        // ------------------------------------------------------------ boss patterns (BossBrain)
        /// <summary>Stops the normal AI for a while so a scripted boss move can play.</summary>
        public void Hold(float seconds) { CancelAction(); moveVel = Vector2.zero; SetLocomotion(0); Lock(seconds); }
        public void PlayAnim(string trigger) => Trigger(trigger);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, aggroRange);
            Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
